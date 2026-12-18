// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.UI
{
    /// <summary>
    /// Fallback <see cref="IRunInfo"/> built only from events, so the HUD shows real numbers in any scene
    /// even before Kartal's GameManager exists. It never ends the run (Phase stays Playing) and does not
    /// know coins/EMPs. As soon as a GameManager registers with RunInfo, the UI uses that instead.
    /// </summary>
    public class RunTracker : MonoBehaviour, IRunInfo
    {
        [SerializeField] int _relicsTotal = 3;
        [Tooltip("GDD dawn timer in seconds. 0 = no dawn timer (HUD shows elapsed time).")]
        [SerializeField] float _dawnSeconds = 0f;

        int _relics, _alerts, _catches;
        float _elapsed;
        RelicSpawner _spawner;
        readonly List<ScoreLine> _breakdown = new List<ScoreLine>();

        public int RelicsCollected => _relics;
        public int RelicsTotal => _relicsTotal;
        public int Coins => -1;
        public int Emps => -1;
        public int Catches => _catches;
        public int MaxCatches => 0;
        public int Alerts => _alerts;
        public float Elapsed => _elapsed;
        public float TimeLeft => _dawnSeconds > 0f ? Mathf.Max(0f, _dawnSeconds - _elapsed) : -1f;
        public int Seed => _spawner != null ? _spawner.LastSeed : 0;
        public RunPhase Phase => RunPhase.Playing;
        public int Score => ScoreRules.Compute(_relics, _alerts, _catches, _elapsed, 0, _breakdown);
        public string Rank => ScoreRules.Rank(Score);
        public IReadOnlyList<ScoreLine> ScoreBreakdown { get { ScoreRules.Compute(_relics, _alerts, _catches, _elapsed, 0, _breakdown); return _breakdown; } }

        void OnEnable()
        {
            RunInfo.RegisterFallback(this);
            GuardEvents.AlertRaised += OnAlert;
            GuardEvents.PlayerCaught += OnCaught;
            RelicVisual.Collected += OnRelic;
        }

        void OnDisable()
        {
            RunInfo.UnregisterFallback(this);
            GuardEvents.AlertRaised -= OnAlert;
            GuardEvents.PlayerCaught -= OnCaught;
            RelicVisual.Collected -= OnRelic;
        }

        void Start() => _spawner = FindAnyObjectByType<RelicSpawner>();

        void Update() => _elapsed += Time.deltaTime;

        void OnAlert(GuardBrain g) => _alerts++;
        void OnCaught(GuardBrain g) => _catches++;
        void OnRelic(RelicVisual r) => _relics++;
    }
}
