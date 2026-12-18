// AI-assisted: Claude, 2026-12-11; reviewed by Emrecan Garip
using System;
using UnityEngine;

namespace Vaultlight.AI
{
    public enum AlertLevel { Calm = 0, Wary = 1, Alarmed = 2, Lockdown = 3 }

    /// <summary>
    /// Museum "heat" (final design §3). Every alert raises the level; quiet time lowers it.
    /// Higher levels make ALL guards faster, see further and forget slower, so mistakes stack up.
    /// Lockdown: GameManager closes the main exit for 20 s (event), loading dock stays open.
    /// Optional: if no AlertDirector is in the scene, multipliers stay at 1.
    /// </summary>
    public class AlertDirector : MonoBehaviour
    {
        public static AlertDirector Instance { get; private set; }
        public static AlertLevel Level => Instance != null ? Instance._level : AlertLevel.Calm;
        public static float SpeedMultiplier => Instance != null ? Instance._speed[(int)Instance._level] : 1f;
        public static float ViewMultiplier => Instance != null ? Instance._view[(int)Instance._level] : 1f;
        public static float DrainMultiplier => Instance != null ? Instance._drain[(int)Instance._level] : 1f;

        /// <summary>(old, new). UI: alert bar · Audio: music layers · GameManager: lockdown.</summary>
        public static event Action<AlertLevel, AlertLevel> LevelChanged;

        [Tooltip("Per level: Calm, Wary, Alarmed, Lockdown")]
        [SerializeField] float[] _speed = { 1f, 1.05f, 1.15f, 1.25f };
        [SerializeField] float[] _view = { 1f, 1.1f, 1.2f, 1.3f };
        [SerializeField] float[] _drain = { 1f, 0.8f, 0.6f, 0.4f };
        [Tooltip("Seconds without a new alert before the level drops by one")]
        [SerializeField] float _cooldown = 45f;
        [Tooltip("Once Alarmed, the museum never goes back to fully Calm")]
        [SerializeField] bool _rememberAlarm = true;

        AlertLevel _level;
        AlertLevel _floor;
        float _quietTimer;

        public float CooldownProgress => Mathf.Clamp01(_quietTimer / _cooldown);

        void OnEnable()
        {
            Instance = this;
            GuardEvents.AlertRaised += OnGuardAlert;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            GuardEvents.AlertRaised -= OnGuardAlert;
        }

        void OnGuardAlert(GuardBrain g) => Raise(1);

        /// <summary>Raise heat. Cameras, alarms and dropped relics call this too.</summary>
        public void Raise(int steps)
        {
            _quietTimer = 0f;
            SetLevel((AlertLevel)Mathf.Min((int)_level + steps, (int)AlertLevel.Lockdown));
        }

        public void ResetForNewRun() { _floor = AlertLevel.Calm; _quietTimer = 0f; SetLevel(AlertLevel.Calm); }

        void Update()
        {
            if (_level <= _floor) return;
            if (AnyGuardChasing()) { _quietTimer = 0f; return; }
            _quietTimer += Time.deltaTime;
            if (_quietTimer < _cooldown) return;
            _quietTimer = 0f;
            SetLevel(_level - 1);
        }

        void SetLevel(AlertLevel next)
        {
            if (_rememberAlarm && next >= AlertLevel.Alarmed) _floor = AlertLevel.Wary;
            if (next < _floor) next = _floor;
            if (next == _level) return;
            var old = _level;
            _level = next;
            Debug.Log($"[AlertDirector] {old} -> {next}");
            LevelChanged?.Invoke(old, next);
        }

        static bool AnyGuardChasing()
        {
            foreach (var g in AlertManager.Guards)
                if (g != null && g.StateId == GuardStateId.Chase) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LevelChanged = null; Instance = null; }
    }
}
