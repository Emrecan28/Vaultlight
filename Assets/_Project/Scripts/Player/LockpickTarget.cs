// AI-assisted: Claude (Claude Code), 2026-12-19; reviewed by Kartal Yavuz
using System;
using UnityEngine;
using UnityEngine.Events;
using Vaultlight.AI;

namespace Vaultlight.Player
{
    /// <summary>
    /// Lockpicking minigame for display cases and doors (Issue #4). Interact (E / gamepad A) starts it; the
    /// player stops moving. A pick sweeps left and right; press Interact while it is inside the gold window to
    /// set a pin. Set every pin to open the lock. A press outside the window is a slip: a small noise guards can
    /// hear. Too many slips jam the lock for a few seconds. Moving, being caught or being teleported cancels.
    /// On success the blockers (e.g. the case's glass collider, a door) are switched off and onUnlocked fires.
    /// The minigame state is public so Nebil's UI can draw it; a simple built-in bar is drawn until then.
    /// </summary>
    public class LockpickTarget : MonoBehaviour, IInteractable
    {
        [Header("Lock")]
        [SerializeField] string _label = "display case";
        [Tooltip("Pins to set (more = harder)")]
        [SerializeField, Range(1, 6)] int _pins = 3;
        [Tooltip("Sweeps of the pick per second (left to right and back = 2)")]
        [SerializeField] float _sweepsPerSecond = 1.05f;
        [Tooltip("Width of the gold window, 0..1 of the bar")]
        [SerializeField, Range(0.05f, 0.5f)] float _windowWidth = 0.22f; // playtest: first pick felt too strict at 0.18
        [Tooltip("Each set pin shrinks the window by this factor")]
        [SerializeField, Range(0.5f, 1f)] float _windowShrink = 0.85f;

        [Header("Failure")]
        [SerializeField] int _maxSlips = 3;
        [Tooltip("Noise radius of a slip (m). Walking is 3 m.")]
        [SerializeField] float _slipNoise = 3f;
        [SerializeField] float _jamSeconds = 5f;

        [Header("On success")]
        [Tooltip("Switched off when the lock opens (glass, door collider, bars)")]
        [SerializeField] GameObject[] _blockers = Array.Empty<GameObject>();
        [SerializeField] UnityEvent _onUnlocked = new UnityEvent();
        [Tooltip("Built-in IMGUI bar while picking. Turn off when the final UI draws the minigame.")]
        [SerializeField] bool _drawFallbackUI = true;
        [SerializeField] float _cancelDistance = 2.5f;

        PlayerController _picker;
        int _startFrame;
        float _t;
        System.Random _rng;

        /// <summary>The lock opened (fires once).</summary>
        public event Action Unlocked;

        public bool IsOpen { get; private set; }
        public bool IsPicking => _picker != null;
        public bool IsJammed => Time.time < JammedUntil;
        public float JammedUntil { get; private set; } = -1f;
        public int Pins => _pins;
        public int PinsSet { get; private set; }
        public int Slips { get; private set; }
        public int MaxSlips => _maxSlips;
        /// <summary>Pick position on the bar, 0..1.</summary>
        public float Needle { get; private set; }
        /// <summary>Centre of the gold window on the bar, 0..1.</summary>
        public float WindowCenter { get; private set; }
        public float WindowWidth { get; private set; }
        public bool NeedleInWindow => Mathf.Abs(Needle - WindowCenter) <= WindowWidth * 0.5f;

        // ---------------- IInteractable ----------------
        public string Prompt => IsJammed ? $"Lock jammed ({JammedUntil - Time.time:0} s)" : $"Pick the {_label} lock";
        public float HoldTime => 0f;
        public Vector3 Position => transform.position;
        public bool CanInteract(GameObject who) => !IsOpen && !IsPicking && !IsJammed;

        public void Interact(GameObject who)
        {
            var pc = who != null ? who.GetComponent<PlayerController>() : null;
            if (pc == null || !CanInteract(who)) return;
            _picker = pc;
            _picker.SetControlsEnabled(false);
            _startFrame = Time.frameCount;
            _t = 0f;
            PinsSet = 0;
            Slips = 0;
            WindowWidth = _windowWidth;
            _rng ??= new System.Random(GetInstanceID());
            PlaceWindow();
            Needle = 0f;
            GuardEvents.PlayerCaught += OnCaught;
            PlayerEvents.RaiseLockpickStarted(this);
        }

        /// <summary>Test / designer setup.</summary>
        public void Setup(string label, int pins, float sweepsPerSecond, float windowWidth, int maxSlips, float jamSeconds, params GameObject[] blockers)
        {
            _label = label; _pins = pins; _sweepsPerSecond = sweepsPerSecond; _windowWidth = windowWidth;
            _maxSlips = maxSlips; _jamSeconds = jamSeconds; _blockers = blockers ?? Array.Empty<GameObject>();
        }

        void OnEnable() => InteractableRegistry.Register(this);

        void OnDisable()
        {
            InteractableRegistry.Unregister(this);
            if (IsPicking) End(false, null);
        }

        void PlaceWindow()
        {
            float half = WindowWidth * 0.5f;
            WindowCenter = Mathf.Lerp(half + 0.05f, 1f - half - 0.05f, (float)_rng.NextDouble());
        }

        void Update()
        {
            if (!IsPicking) return;
            if (!PlayerController.GameRunning) return;   // paused: the pick waits

            var input = _picker.Input;
            Vector3 d = _picker.transform.position - transform.position; d.y = 0f;
            if (_picker == null || !_picker.isActiveAndEnabled || d.magnitude > _cancelDistance) { End(false, null); return; }
            if (input.Move.sqrMagnitude > 0.25f) { End(false, "You stepped away from the lock."); return; }

            _t += Time.deltaTime;
            Needle = Mathf.PingPong(_t * _sweepsPerSecond, 1f);

            // The press that opened the minigame is not a pin attempt.
            if (Time.frameCount <= _startFrame || !input.InteractPressed) return;

            if (NeedleInWindow)
            {
                PinsSet++;
                if (PinsSet >= _pins) { Open(); return; }
                WindowWidth *= _windowShrink;
                PlaceWindow();
                PlayerEvents.RaiseToast($"Pin {PinsSet}/{_pins} set.");
            }
            else
            {
                Slips++;
                NoiseSystem.Emit(transform.position, _slipNoise, NoiseType.Other, _picker.gameObject);
                if (Slips >= _maxSlips)
                {
                    JammedUntil = Time.time + _jamSeconds;
                    End(false, $"The pick slipped. The lock is jammed for {_jamSeconds:0} s.");
                }
                else PlayerEvents.RaiseToast($"Slip! ({Slips}/{_maxSlips})");
            }
        }

        void Open()
        {
            IsOpen = true;
            foreach (var b in _blockers) if (b != null) b.SetActive(false);
            End(true, $"The {_label} is open.");
            Unlocked?.Invoke();
            _onUnlocked.Invoke();
        }

        void OnCaught(GuardBrain g) { if (IsPicking) End(false, null); }

        void End(bool success, string toast)
        {
            GuardEvents.PlayerCaught -= OnCaught;
            if (_picker != null) _picker.SetControlsEnabled(true);
            _picker = null;
            if (toast != null) PlayerEvents.RaiseToast(toast);
            PlayerEvents.RaiseLockpickEnded(this, success);
        }

        // ---------------- fallback UI ----------------

        static Texture2D s_white;

        void OnGUI()
        {
            if (!_drawFallbackUI || !IsPicking) return;
            if (s_white == null) { s_white = new Texture2D(1, 1); s_white.SetPixel(0, 0, Color.white); s_white.Apply(); }
            float w = Mathf.Min(520f, Screen.width * 0.6f), h = 22f;
            var bar = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.72f, w, h);
            Box(new Rect(bar.x - 10, bar.y - 34, bar.width + 20, bar.height + 64), new Color(0.02f, 0.03f, 0.06f, 0.8f));
            GUI.Label(new Rect(bar.x, bar.y - 28, bar.width, 22),
                $"Lockpick  {PinsSet}/{_pins} pins   slips {Slips}/{_maxSlips}   [E] set pin   [move] cancel");
            Box(bar, new Color(0.15f, 0.17f, 0.22f));
            Box(new Rect(bar.x + (WindowCenter - WindowWidth * 0.5f) * w, bar.y, WindowWidth * w, h), new Color(0.95f, 0.75f, 0.25f));
            Box(new Rect(bar.x + Needle * w - 2f, bar.y - 4f, 4f, h + 8f), NeedleInWindow ? Color.white : new Color(0.6f, 0.85f, 1f));
        }

        static void Box(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, s_white); GUI.color = old;
        }
    }
}
