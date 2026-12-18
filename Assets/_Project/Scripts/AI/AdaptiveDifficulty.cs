// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Dynamic difficulty adjustment (DDA). Watches how the run is going and slowly nudges a single
    /// scalar that guards apply to speed and detection:
    ///  • every catch      → target −0.07 (the player is struggling)
    ///  • every alert      → target −0.02
    ///  • 90 s with no alert → target +0.03 (the player is cruising)
    /// The value eases toward the target (never jumps) and stays in [min, max] so the rules stay fair.
    /// Optional: without this component in the scene the scale is 1.
    /// </summary>
    public class AdaptiveDifficulty : MonoBehaviour
    {
        public static AdaptiveDifficulty Instance { get; private set; }
        public static float Scale => Instance != null && Instance.isActiveAndEnabled ? Instance._value : 1f;
        public static event Action<float> Changed;

        [SerializeField] float _min = 0.85f, _max = 1.15f;
        [SerializeField] float _onCatch = -0.07f, _onAlert = -0.02f, _onCalmStreak = 0.03f, _calmStreakSeconds = 90f;
        [SerializeField] float _easeSpeed = 0.05f; // units per second toward target

        float _value = 1f, _target = 1f, _calm;
        public float Value => _value;
        public float Target => _target;

        void OnEnable()
        {
            Instance = this;
            GuardEvents.PlayerCaught += OnCaught;
            GuardEvents.AlertRaised += OnAlert;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            GuardEvents.PlayerCaught -= OnCaught;
            GuardEvents.AlertRaised -= OnAlert;
        }

        void OnCaught(GuardBrain g) { Nudge(_onCatch); _calm = 0f; }
        void OnAlert(GuardBrain g) { Nudge(_onAlert); _calm = 0f; }

        /// <summary>Public for tests and for a GameManager that wants to feed other signals.</summary>
        public void Nudge(float delta) => _target = Mathf.Clamp(_target + delta, _min, _max);

        public static float Step(float value, float target, float speed, float dt) => Mathf.MoveTowards(value, target, speed * dt);

        void Update()
        {
            _calm += Time.deltaTime;
            if (_calm >= _calmStreakSeconds) { _calm = 0f; Nudge(_onCalmStreak); }
            float before = _value;
            _value = Step(_value, _target, _easeSpeed, Time.deltaTime);
            if (!Mathf.Approximately(before, _value)) Changed?.Invoke(_value);
        }

        public void ResetForNewRun() { _value = _target = 1f; _calm = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Changed = null; }
    }
}
