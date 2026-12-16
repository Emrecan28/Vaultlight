// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Core
{
    /// <summary>
    /// K8: applies the selected DifficultyPreset to every guard (GuardConfig swap), the heat cooldown and
    /// the player's gadget counts. Runs before the guards' Awake so they start with the right config.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class DifficultyApplier : MonoBehaviour
    {
        public static DifficultyApplier Instance { get; private set; }
        public static event Action<DifficultyPreset> Applied;

        [Tooltip("Easy, Normal, Hard")]
        [SerializeField] DifficultyPreset[] _presets = new DifficultyPreset[3];

        public DifficultyPreset Current { get; private set; }
        public int CurrentIndex { get; private set; } = -1;
        public int Count => _presets != null ? _presets.Length : 0;
        public DifficultyPreset Get(int i) => _presets != null && i >= 0 && i < _presets.Length ? _presets[i] : null;

        void Awake()
        {
            Instance = this;
            Apply(DifficultySelection.Index);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Used by tests and the scene builder.</summary>
        public void SetPresets(DifficultyPreset[] presets) => _presets = presets;

        /// <summary>Apply a mode now. The GameManager restarts the run after a change during play.</summary>
        public void Apply(int index)
        {
            var p = Get(index);
            if (p == null)
            {
                Debug.LogWarning($"[Difficulty] No preset at index {index}; guards keep their own configs.", this);
                return;
            }
            DifficultySelection.Index = index;
            Current = p;
            CurrentIndex = index;

            int count = 0;
            if (p.guardConfig != null)
                foreach (var g in FindObjectsByType<GuardBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (AIBridge.SetGuardConfig(g, p.guardConfig)) count++;

            var heat = AlertDirector.Instance != null ? AlertDirector.Instance : FindAnyObjectByType<AlertDirector>(FindObjectsInactive.Include);
            AIBridge.SetHeatCooldown(heat, p.heatCooldownSeconds);

            Debug.Log($"[Difficulty] {p.displayName}: {count} guards, coins {p.coins}, EMP {p.emps}, heat cooldown {p.heatCooldownSeconds}s");
            Applied?.Invoke(p);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Applied = null; Instance = null; }
    }
}
