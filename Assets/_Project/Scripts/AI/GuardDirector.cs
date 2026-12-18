// AI-assisted: Claude, 2026-12-11; reviewed by Emrecan Garip
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Dynamic night events (final design §5) so no two runs feel the same:
    ///  • Shift change (every ~3 min): one calm guard walks to the staff room, leaving a 25 s gap.
    ///  • Power outage (fuse box): lights die, the nearest guard goes to fix the box; other guards'
    ///    flashlights get wider (they compensate). Lights come back when fixed or after the timeout.
    ///  • Relic taken: the guard of that wing is told to check the empty pedestal 30 s later.
    /// Karahan's FuseBox calls TriggerPowerOutage; Kartal's RelicPickup calls ReportRelicTaken.
    /// </summary>
    public class GuardDirector : MonoBehaviour
    {
        public static GuardDirector Instance { get; private set; }
        public static event Action<string> NightEvent; // UI toast / radio subtitle

        [Header("Shift change")]
        [SerializeField] bool _shiftChanges = true;
        [SerializeField] Vector2 _shiftInterval = new Vector2(150f, 210f);
        [SerializeField] Transform _staffRoom;
        [SerializeField] float _breakDuration = 25f;

        [Header("Power outage")]
        [SerializeField] Light[] _museumLights;
        [SerializeField] float _outageMaxDuration = 40f;
        [SerializeField] float _repairTime = 6f;

        [Header("Relic check")]
        [SerializeField] float _relicCheckDelay = 30f;

        float _shiftTimer;
        bool _outage;
        Vector3 _fuseBox;
        float _outageTimer;
        readonly List<(float time, Vector3 pos)> _pendingChecks = new List<(float, Vector3)>();

        public bool PowerOut => _outage;

        void OnEnable() => Instance = this;
        void OnDisable() { if (Instance == this) Instance = null; }
        void Start() => ResetShiftTimer();

        void Update()
        {
            float dt = Time.deltaTime;

            if (_shiftChanges && _staffRoom != null)
            {
                _shiftTimer -= dt;
                if (_shiftTimer <= 0f) { ResetShiftTimer(); DoShiftChange(); }
            }

            if (_outage)
            {
                _outageTimer -= dt;
                bool repaired = false;
                foreach (var g in AlertManager.Guards)
                    if (g != null && g.StateId == GuardStateId.Investigate &&
                        (g.transform.position - _fuseBox).sqrMagnitude < 4f && g.StateTime > _repairTime)
                        repaired = true;
                if (repaired || _outageTimer <= 0f) RestorePower();
            }

            for (int i = _pendingChecks.Count - 1; i >= 0; i--)
            {
                if (Time.time < _pendingChecks[i].time) continue;
                var g = Nearest(_pendingChecks[i].pos, calmOnly: true);
                if (g != null) { g.Investigate(_pendingChecks[i].pos); g.Say("Wait... where's the piece?"); }
                _pendingChecks.RemoveAt(i);
            }
        }

        // ---------- shift change ----------

        void ResetShiftTimer() => _shiftTimer = UnityEngine.Random.Range(_shiftInterval.x, _shiftInterval.y);

        void DoShiftChange()
        {
            var g = Nearest(_staffRoom.position, calmOnly: true);
            if (g == null) return;
            g.TakeBreak(_staffRoom.position, _breakDuration);
            g.Say("Coffee break. Five minutes.");
            NightEvent?.Invoke($"{g.GuardName} is on a coffee break.");
        }

        // ---------- power outage ----------

        public void TriggerPowerOutage(Vector3 fuseBoxPosition)
        {
            if (_outage) return;
            _outage = true;
            _fuseBox = fuseBoxPosition;
            _outageTimer = _outageMaxDuration;
            foreach (var l in _museumLights) if (l) l.enabled = false;
            var g = Nearest(fuseBoxPosition, calmOnly: false);
            if (g != null) { g.Investigate(fuseBoxPosition); g.Say("Great, the fuses again."); }
            NightEvent?.Invoke("Power outage!");
        }

        void RestorePower()
        {
            _outage = false;
            foreach (var l in _museumLights) if (l) l.enabled = true;
            NightEvent?.Invoke("Power restored.");
        }

        // ---------- relics ----------

        public void ReportRelicTaken(Vector3 pedestal) =>
            _pendingChecks.Add((Time.time + _relicCheckDelay, pedestal));

        static GuardBrain Nearest(Vector3 p, bool calmOnly)
        {
            GuardBrain best = null; float bestSqr = float.MaxValue;
            foreach (var g in AlertManager.Guards)
            {
                if (g == null) continue;
                if (calmOnly && g.StateId != GuardStateId.Patrol) continue;
                float d = (g.transform.position - p).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = g; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { NightEvent = null; Instance = null; }
    }
}
