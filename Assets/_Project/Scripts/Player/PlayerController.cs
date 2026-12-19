// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.Player
{
    public enum Gait { Sneak, Walk, Run }

    /// <summary>
    /// K1: the player. CharacterController movement at sneak 1.8 / walk 3.5 / run 6 m/s (GDD 4), sneaking also
    /// crouches. Camera-relative (W is always "up the screen" for the isometric camera). The run manager reaches it
    /// through <see cref="Current"/> (teleport, controls, gadget reset); a teleport done by moving the transform
    /// directly is also detected (no fake landing noise, leaves a hiding spot).
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(GuardTarget), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerConfig _config;
        [Tooltip("Child that holds the body meshes (squashed while crouched, hidden inside hiding spots)")]
        [SerializeField] Transform _visual;

        CharacterController _cc;
        GuardTarget _target;
        PlayerInputReader _input;
        PlayerGadgets _gadgets;
        Vector3 _velocity;          // horizontal
        float _verticalSpeed;
        float _airborneMaxFall;
        bool _controls = true;
        bool _crouchToggle;
        bool _crouched;
        float _visualBaseY = 1f;

        /// <summary>(fall speed m/s) when the player touches the ground again.</summary>
        public event Action<float> Landed;

        public PlayerConfig Config => _config;
        public PlayerInputReader Input => _input;
        public Gait Gait { get; private set; } = Gait.Walk;
        public Vector3 Velocity => _velocity;
        public float HorizontalSpeed => new Vector3(_velocity.x, 0f, _velocity.z).magnitude;
        public bool IsGrounded { get; private set; } = true;
        public bool IsCrouched => _crouched;
        public bool ControlsEnabled => _controls;
        public HidingSpot HidingIn { get; private set; }
        public bool IsHiding => HidingIn != null;
        public Transform Visual => _visual;

        /// <summary>The active player, or null.</summary>
        public static PlayerController Current { get; private set; }

        /// <summary>False while the game is paused or a menu / results screen stopped time.</summary>
        public static bool GameRunning => Time.timeScale > 0f;

        Vector3 _lastPos;

        // ---------------- run manager API ----------------
        public int UnusedGadgets => _gadgets != null ? _gadgets.Coins + _gadgets.Emps : 0;
        public void AddCoins(int count) { if (_gadgets != null) _gadgets.AddCoins(count); }

        public void TeleportTo(Vector3 position)
        {
            if (HidingIn != null) HidingIn.ForceExit(this, false);
            _cc.enabled = false;
            transform.position = SnapToGround(position);   // no drop = no fake landing noise at the checkpoint
            _cc.enabled = true;
            Settle();
            _velocity = Vector3.zero;
            _verticalSpeed = 0f;
            _airborneMaxFall = 0f;
            _target.IsHidden = false;
            _lastPos = transform.position;
        }

        public void SetControlsEnabled(bool enabled)
        {
            _controls = enabled;
            if (!enabled) _velocity = Vector3.zero;
        }

        public void ResetForNewRun(int coins, int emps)
        {
            if (_gadgets != null) _gadgets.SetCounts(coins, emps);
            _crouchToggle = false;
            SetCrouched(false, force: true);
            var carry = GetComponent<PlayerCarry>();
            if (carry != null) carry.Clear();
        }

        // ---------------- setup ----------------

        public void Setup(PlayerConfig config, Transform visual)
        {
            _config = config;
            _visual = visual;
        }

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _target = GetComponent<GuardTarget>();
            _input = GetComponent<PlayerInputReader>();
            _gadgets = GetComponent<PlayerGadgets>();
            if (_config == null)
            {
                Debug.LogWarning("[PlayerController] PlayerConfig missing, using defaults.", this);
                _config = ScriptableObject.CreateInstance<PlayerConfig>();
            }
            if (_visual == null) _visual = transform.Find("Visual");
            if (_visual != null) _visualBaseY = _visual.localScale.y;
            // 0 = every move counts (Unity's recommended value; the default 0.001 ignores the tiny gravity moves of
            // very high frame rates).
            _cc.minMoveDistance = 0f;
        }

        void Start()
        {
            // Start standing on the floor (feet + skin width), so the first frame is never a fall.
            _cc.enabled = false;
            transform.position = SnapToGround(transform.position);
            _cc.enabled = true;
            Settle();
        }

        /// <summary>Sweep the controller down onto the floor without a landing event (spawn, teleport).</summary>
        void Settle()
        {
            _cc.Move(Vector3.down * 2f);
            _verticalSpeed = 0f;
            _airborneMaxFall = 0f;
            IsGrounded = true;
        }

        void OnEnable() { Current = this; _lastPos = transform.position; }
        void OnDisable() { if (Current == this) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>
        /// Another script moved us far in one frame (e.g. HeistGameManager sends the player back to the staff
        /// room after a catch, 1 m above the floor). Treat it as a teleport: leave any hiding spot and settle on
        /// the floor without a landing noise.
        /// </summary>
        void DetectExternalTeleport()
        {
            if ((transform.position - _lastPos).sqrMagnitude < 9f) return;
            Vector3 destination = transform.position;
            if (HidingIn != null) HidingIn.ForceExit(this, false);   // (puts us at the locker's front)
            _cc.enabled = false;
            transform.position = SnapToGround(destination);
            _cc.enabled = true;
            Settle();
            _velocity = Vector3.zero;
        }

        // ---------------- movement ----------------

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            DetectExternalTeleport();
            if (IsHiding) { _velocity = Vector3.zero; _lastPos = transform.position; return; }

            Vector2 move = _controls ? _input.Move : Vector2.zero;
            if (_controls && _input.CrouchPressed) _crouchToggle = !_crouchToggle;
            bool run = _controls && _input.Run;
            if (run) _crouchToggle = false;
            bool sneak = _controls && (_input.Sneak || _crouchToggle) && !run;

            // Crouch posture follows sneaking.
            SetCrouched(sneak, force: false);
            Gait = _crouched ? Gait.Sneak : run ? Gait.Run : Gait.Walk;
            float speed = Gait == Gait.Sneak ? _config.sneakSpeed : Gait == Gait.Run ? _config.runSpeed : _config.walkSpeed;

            Vector3 dir = new Vector3(move.x, 0f, move.y);
            dir = Quaternion.Euler(0f, CameraYaw(), 0f) * dir;
            Vector3 targetVel = Vector3.ClampMagnitude(dir, 1f) * speed;
            _velocity = Vector3.MoveTowards(_velocity, targetVel, _config.acceleration * dt);

            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-_config.turnSharpness * dt));

            // Gravity
            if (IsGrounded && _verticalSpeed < 0f) _verticalSpeed = -2f;
            else _verticalSpeed += _config.gravity * dt;

            var flags = _cc.Move((_velocity + Vector3.up * _verticalSpeed) * dt);
            // A short probe under the feet backs up isGrounded, so one missed contact is not a "fall".
            bool grounded = (flags & CollisionFlags.Below) != 0 || _cc.isGrounded || (_verticalSpeed <= 0f && GroundBelow(0.06f));
            if (!grounded) _airborneMaxFall = Mathf.Max(_airborneMaxFall, -_verticalSpeed);
            if (grounded && !IsGrounded)
            {
                Landed?.Invoke(_airborneMaxFall);
                _airborneMaxFall = 0f;
            }
            IsGrounded = grounded;

            // Walls stop us: keep the stored velocity honest so footsteps do not tick against a wall.
            if ((flags & CollisionFlags.Sides) != 0) { var v = _cc.velocity; v.y = 0f; _velocity = v; }
            _lastPos = transform.position;
        }

        float FeetOffset => -(_cc.center.y - _cc.height * 0.5f);

        /// <summary>Is there ground within 'distance' under the capsule (own collider and triggers ignored)?</summary>
        bool GroundBelow(float distance)
        {
            float r = _cc.radius * 0.9f;
            Vector3 origin = transform.position + _cc.center + Vector3.down * (_cc.height * 0.5f - _cc.radius);
            foreach (var hit in Physics.SphereCastAll(origin, r, Vector3.down, _cc.radius - r + _cc.skinWidth + distance, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != _cc && !hit.collider.transform.IsChildOf(transform)) return true;
            return false;
        }

        Vector3 SnapToGround(Vector3 p)
        {
            float best = float.MaxValue; Vector3 result = p;
            foreach (var hit in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == _cc || hit.collider.transform.IsChildOf(transform) || hit.distance >= best) continue;
                best = hit.distance;
                result = new Vector3(p.x, hit.point.y + FeetOffset + _cc.skinWidth, p.z);
            }
            return result;
        }

        static float CameraYaw()
        {
            if (IsoCameraRig.Instance != null) return IsoCameraRig.Instance.Yaw;
            var cam = Camera.main;
            return cam != null ? cam.transform.eulerAngles.y : 0f;
        }

        /// <summary>
        /// Crouch is a posture: lower, squashed body and sneak speed. The capsule keeps its size on purpose:
        /// resizing a CharacterController at runtime made it pop 0.6 m into the air (debug.md #3), and the
        /// museum has nothing to crawl under.
        /// </summary>
        void SetCrouched(bool crouch, bool force)
        {
            if (crouch == _crouched && !force) return;
            _crouched = crouch;
            if (_visual != null)
            {
                var s = _visual.localScale;
                s.y = _visualBaseY * (crouch ? _config.crouchVisualScale : 1f);
                _visual.localScale = s;
            }
        }

        // ---------------- hiding (called by HidingSpot) ----------------

        internal void EnterHiding(HidingSpot spot, Vector3 inside)
        {
            HidingIn = spot;
            _velocity = Vector3.zero;
            _cc.enabled = false;
            transform.position = inside;
            _target.IsHidden = true;
            if (_visual != null) _visual.gameObject.SetActive(false);
        }

        internal void ExitHiding(Vector3 outside)
        {
            HidingIn = null;
            transform.position = SnapToGround(outside);   // step out onto the floor, no 1 m drop (debug.md #5)
            _cc.enabled = true;
            Settle();
            _lastPos = transform.position;
            _target.IsHidden = false;
            if (_visual != null) _visual.gameObject.SetActive(true);
        }
    }
}
