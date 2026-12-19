// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Vaultlight.AI
{
    public enum GuardStateId { Patrol, Suspicious, Investigate, Chase, Search, Return }

    /// <summary>
    /// 6-state guard FSM (GDD §5). One class per state in States/.
    /// Also owns the fallbacks: stuck detection, unreachable targets, state-flicker cooldown.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(GuardPerception))]
    public class GuardBrain : MonoBehaviour
    {
        [SerializeField] GuardConfig _config;
        [SerializeField] string _guardName = "Guard";
        [SerializeField] Transform[] _waypoints;

        [Header("Personality")]
        [SerializeField] float _speedMultiplier = 1f;
        [SerializeField] float _pauseMultiplier = 1f;
        [Tooltip("Tomas: answers every radio call, not only within radioRadius")]
        [SerializeField] bool _hearsAllRadio;

        [Header("Utility AI (noise decisions)")]
        [Tooltip("Off = classic FSM: every heard noise is investigated")]
        [SerializeField] bool _useUtilityAI = true;
        [SerializeField] GuardPersonality _personality = GuardPersonality.Default;
        [Tooltip("Chance scale for a hunch detour to a remembered hotspot at each waypoint")]
        [SerializeField, Range(0, 1)] float _hunchChance = 0.6f;

        [Header("Flashlight (optional)")]
        [SerializeField] Light _flashlight;
        [SerializeField] Color _calmColor = Color.white;
        [SerializeField] Color _suspiciousColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] Color _chaseColor = new Color(1f, 0.15f, 0.15f);

        [Header("Debug")]
        [SerializeField] bool _logStates;

        readonly Dictionary<GuardStateId, GuardState> _states = new Dictionary<GuardStateId, GuardState>();
        readonly List<Vector3> _waypointPositions = new List<Vector3>();
        GuardState _current;
        float _stateTime;
        float _alertUntil;
        bool _pendingInvestigate;

        Vector3 _stuckAnchor;
        float _stuckTimer;
        int _stuckTries;

        public GuardConfig Config => _config;
        /// <summary>Swap in a runtime copy (night difficulty). Never pass the shared asset you plan to edit.</summary>
        public void OverrideConfig(GuardConfig config) { if (config != null) _config = config; }
        public string GuardName => _guardName;
        public NavMeshAgent Agent { get; private set; }
        public GuardPerception Perception { get; private set; }
        public GuardStateId StateId => _current != null ? _current.Id : GuardStateId.Patrol;
        public float StateTime => _stateTime;
        public float Meter => Perception.Meter;
        public bool HearsAllRadio => _hearsAllRadio;
        public GuardMemory Memory { get; } = new GuardMemory();
        public GuardPersonality Personality { get => _personality; set => _personality = value; }
        public bool UseUtilityAI { get => _useUtilityAI; set => _useUtilityAI = value; }
        /// <summary>Last utility decision, for the debug overlay and the report.</summary>
        public NoiseResponseUtility.Result LastNoiseDecision { get; private set; }
        public float LastNoiseDecisionTime { get; private set; } = -999f;
        public float PauseMultiplier => _pauseMultiplier;
        public IReadOnlyList<Vector3> Waypoints => _waypointPositions;
        public int WaypointIndex { get; set; }
        /// <summary>Point the current state cares about (noise, radio call, last seen).</summary>
        public Vector3 InterestPoint { get; set; }

        public float PatrolSpeed =>
            _config.patrolSpeed * (Time.time < _alertUntil ? _config.alertPatrolMultiplier : 1f);

        // ---------------- setup from code (tests, scene builder) ----------------

        /// <summary>Call on an INACTIVE GameObject before SetActive(true), so Awake sees the values.</summary>
        public void Configure(GuardConfig config, Transform[] waypoints, string guardName = null)
        {
            _config = config;
            _waypoints = waypoints;
            if (!string.IsNullOrEmpty(guardName)) _guardName = guardName;
        }

        /// <summary>GameManager restart: back to the first waypoint, forget the player, Patrol.</summary>
        public void ResetToStart()
        {
            if (!enabled) return;
            WaypointIndex = 0;
            _pendingInvestigate = false;
            _alertUntil = 0f;
            Agent.Warp(_waypointPositions[0]);
            Perception.ForgetTarget();
            Memory.Clear();
            ChangeState(GuardStateId.Patrol, force: true);
        }

        // ---------------- lifecycle ----------------

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Perception = GetComponent<GuardPerception>();

            if (_config == null)
            {
                Debug.LogWarning($"[{name}] GuardConfig missing, using default values.", this);
                _config = ScriptableObject.CreateInstance<GuardConfig>();
                int occ = LayerMask.NameToLayer("Occluders");
                if (occ >= 0) _config.occluderMask = 1 << occ;
            }

            // Fallback: skip null waypoints (Test 2 froze on one).
            if (_waypoints != null)
                foreach (var w in _waypoints) if (w != null) _waypointPositions.Add(w.position);
            if (_waypointPositions.Count == 0)
            {
                Debug.LogWarning($"[{name}] No waypoints, guard will stand at its spawn.", this);
                _waypointPositions.Add(transform.position);
            }

            if (!Agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out var hit, _config.navSampleRadius, NavMesh.AllAreas))
                    Agent.Warp(hit.position);
                else
                {
                    Debug.LogError($"[{name}] No NavMesh under guard, guard disabled.", this);
                    enabled = false; return;
                }
            }

            Perception.Init(_config);
            _states[GuardStateId.Patrol] = new PatrolState(this);
            _states[GuardStateId.Suspicious] = new SuspiciousState(this);
            _states[GuardStateId.Investigate] = new InvestigateState(this);
            _states[GuardStateId.Chase] = new ChaseState(this);
            _states[GuardStateId.Search] = new SearchState(this);
            _states[GuardStateId.Return] = new ReturnState(this);
        }

        void OnEnable()
        {
            NoiseSystem.NoiseEmitted += HandleNoise;
            AlertManager.Register(this);
        }

        void OnDisable()
        {
            NoiseSystem.NoiseEmitted -= HandleNoise;
            AlertManager.Unregister(this);
        }

        void Start()
        {
            WaypointIndex = 0;
            ChangeState(GuardStateId.Patrol, force: true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Perception.Tick(dt);
            Memory.Tick(dt);
            if (Perception.CanSeeTarget) Memory.RememberSighting(Perception.LastSeenPosition, dt * 0.8f, Time.time);
            _stateTime += dt;

            // Global rule: a full meter always means Chase.
            if (Perception.Meter >= _config.chaseThreshold && StateId != GuardStateId.Chase)
                ChangeState(GuardStateId.Chase);

            if (_pendingInvestigate && ChangeState(GuardStateId.Investigate))
                _pendingInvestigate = false;

            _current.Tick(dt);
            CheckStuck(dt);
        }

        // ---------------- state machine ----------------

        /// <summary>Returns false if blocked by the 0.5 s flicker cooldown.</summary>
        public bool ChangeState(GuardStateId id, bool force = false)
        {
            if (_current != null && _current.Id == id) return false;
            if (!force && _current != null && _stateTime < _config.minStateTime) return false;

            var from = StateId;
            _current?.Exit();
            _current = _states[id];
            _stateTime = 0f;
            ResetStuckTimer();
            _current.Enter();

            UpdateFlashlight();
            if (_logStates) Debug.Log($"[{_guardName}] {from} -> {id}", this);
            GuardEvents.RaiseState(this, from, id);
            return true;
        }

        /// <summary>Go look at a point (noise, radio call, dark room).</summary>
        public void Investigate(Vector3 point)
        {
            InterestPoint = point;
            _pendingInvestigate = false;
            if (StateId == GuardStateId.Investigate) { ((InvestigateState)_current).Restart(); return; }
            if (!ChangeState(GuardStateId.Investigate)) _pendingInvestigate = true;
        }

        /// <summary>Utility AI entry point: decide how to react to a heard noise.</summary>
        public void OnNoiseHeard(NoiseEvent n)
        {
            if (!_useUtilityAI) { Investigate(n.Position); return; }

            var ctx = new NoiseContext
            {
                distance = Vector3.Distance(transform.position, n.Position),
                radius = n.Radius * _config.hearingMultiplier,
                type = n.Type,
                recentFalseAlarms = Memory.RecentFalseAlarms(Time.time),
                heat01 = (int)AlertDirector.Level / 3f,
                otherGuardCloser = NearestCalmColleague(n.Position) != null
            };
            var r = NoiseResponseUtility.Decide(ctx, _personality);
            LastNoiseDecision = r;
            LastNoiseDecisionTime = Time.time;
            if (_logStates) Debug.Log($"[{_guardName}] noise {n.Type} → {r}", this);

            switch (r.choice)
            {
                case NoiseResponse.Investigate:
                    Investigate(n.Position);
                    break;
                case NoiseResponse.Ignore:
                    if (Random.value < 0.35f) Say(ctx.recentFalseAlarms > 1 ? "Not again. Probably nothing." : "Just the building settling.");
                    break;
                case NoiseResponse.RadioIt:
                    var mate = NearestCalmColleague(n.Position);
                    if (mate != null) { mate.ReceiveRadio(n.Position); Say($"{mate.GuardName}, noise near you. Check it."); }
                    else Investigate(n.Position);
                    break;
            }
        }

        GuardBrain NearestCalmColleague(Vector3 p)
        {
            GuardBrain best = null;
            float bestSqr = (transform.position - p).sqrMagnitude;
            foreach (var g in AlertManager.Guards)
            {
                if (g == null || g == this || !g.enabled) continue;
                if (g.StateId != GuardStateId.Patrol && g.StateId != GuardStateId.Return) continue;
                float d = (g.transform.position - p).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = g; }
            }
            return best;
        }

        /// <summary>Patrol hook: maybe take a detour to the strongest remembered hotspot.</summary>
        public bool TryHunch()
        {
            if (!Memory.TryGetHunch(Time.time, 45f, out var pos, out var strength)) return false;
            if (Random.value > strength * _hunchChance) return false;
            Say("Let me check over there again.");
            Investigate(pos);
            return true;
        }

        void HandleNoise(NoiseEvent n)
        {
            if (!enabled || n.Source == gameObject) return;
            float r = n.Radius * _config.hearingMultiplier;
            if ((n.Position - transform.position).sqrMagnitude > r * r) return;
            _current?.OnNoise(n);
        }

        public void ReceiveRadio(Vector3 point)
        {
            if (!enabled) return;
            _current?.OnRadio(point);
        }

        /// <summary>Call from a room trigger when this guard passes a room that should be lit but is dark.</summary>
        public void NotifyDarkRoom(Vector3 roomCenter)
        {
            if (StateId != GuardStateId.Patrol && StateId != GuardStateId.Return) return;
            if (Random.value < _config.darkRoomCheckChance) Investigate(roomCenter);
        }

        float _lookOverride = -1f;

        /// <summary>Shift change: walk to a point and idle there (no look-around sweep).</summary>
        public void TakeBreak(Vector3 point, float seconds)
        {
            _lookOverride = seconds;
            Investigate(point);
        }

        /// <summary>Used by InvestigateState: returns the break length once, else the default.</summary>
        public float ConsumeLookTime(float fallback)
        {
            if (_lookOverride < 0f) return fallback;
            float v = _lookOverride; _lookOverride = -1f; return v;
        }

        public void StartAlertPatrol() => _alertUntil = Time.time + _config.alertPatrolDuration;

        public void OnCaughtPlayer()
        {
            GuardEvents.RaiseCaught(this);
            Memory.RememberSighting(transform.position, 1f, Time.time);
            Perception.ForgetTarget();
            ChangeState(GuardStateId.Return, force: true);
        }

        public void Say(string line) => GuardEvents.RaiseBark(this, line);

        // ---------------- movement helpers ----------------

        /// <summary>Move along a full path only. False if off-NavMesh or partial (fixes Test 2 "island" bug).</summary>
        public bool TryMoveTo(Vector3 target, float speed)
        {
            if (!NavMesh.SamplePosition(target, out var hit, _config.navSampleRadius, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            Agent.speed = speed * _speedMultiplier * AlertDirector.SpeedMultiplier * AdaptiveDifficulty.Scale;
            Agent.isStopped = false;
            Agent.SetPath(path);
            return true;
        }

        /// <summary>Chase: cheaper, accepts partial paths (gets as close as it can).</summary>
        public void ChaseTowards(Vector3 target, float speed)
        {
            Agent.speed = speed * _speedMultiplier * AlertDirector.SpeedMultiplier * AdaptiveDifficulty.Scale;
            Agent.isStopped = false;
            if (NavMesh.SamplePosition(target, out var hit, _config.navSampleRadius, NavMesh.AllAreas))
                Agent.SetDestination(hit.position);
        }

        public bool HasArrived =>
            !Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= Agent.stoppingDistance + 0.1f);

        public void StopMoving()
        {
            if (!Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.ResetPath();
        }

        public void TurnTowards(Vector3 point, float degPerSec = 240f)
        {
            Vector3 dir = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(dir), degPerSec * Time.deltaTime);
        }

        public int NearestWaypointIndex()
        {
            int best = 0; float bestSqr = float.MaxValue;
            for (int i = 0; i < _waypointPositions.Count; i++)
            {
                float d = (_waypointPositions[i] - transform.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = i; }
            }
            return best;
        }

        // ---------------- stuck fallback ----------------

        void ResetStuckTimer() { _stuckTimer = 0f; _stuckAnchor = transform.position; }
        public void ClearStuckTries() => _stuckTries = 0;

        void CheckStuck(float dt)
        {
            bool shouldMove = Agent.hasPath && !Agent.isStopped && Agent.remainingDistance > Agent.stoppingDistance + 0.1f;
            if (!shouldMove) { ResetStuckTimer(); return; }

            _stuckTimer += dt;
            if (_stuckTimer < _config.stuckTime) return;

            bool moved = (transform.position - _stuckAnchor).magnitude >= _config.stuckDistance;
            ResetStuckTimer();
            if (moved) return;

            _stuckTries++;
            Debug.LogWarning($"[{_guardName}] stuck in {StateId} (try {_stuckTries}).", this);
            if (_stuckTries >= _config.stuckRetries)
            {
                _stuckTries = 0;
                WaypointIndex = NearestWaypointIndex();
                Agent.Warp(_waypointPositions[WaypointIndex]);
                ChangeState(GuardStateId.Patrol, force: true);
                return;
            }
            _current.OnStuck();
        }

        void UpdateFlashlight()
        {
            if (_flashlight == null) return;
            switch (StateId)
            {
                case GuardStateId.Chase: _flashlight.color = _chaseColor; break;
                case GuardStateId.Suspicious:
                case GuardStateId.Investigate:
                case GuardStateId.Search: _flashlight.color = _suspiciousColor; break;
                default: _flashlight.color = _calmColor; break;
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            if (_waypoints == null) return;
            for (int i = 0; i < _waypoints.Length; i++)
            {
                var a = _waypoints[i]; var b = _waypoints[(i + 1) % _waypoints.Length];
                if (a == null) continue;
                Gizmos.DrawWireSphere(a.position, 0.25f);
                if (b != null) Gizmos.DrawLine(a.position, b.position);
            }
        }
#endif
    }
}
