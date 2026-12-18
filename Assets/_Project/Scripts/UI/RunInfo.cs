// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.UI
{
    public enum RunPhase { Playing, Escaped, Failed }

    public readonly struct ScoreLine
    {
        public readonly string Label;
        public readonly string Detail;
        public readonly int Points;
        public ScoreLine(string label, string detail, int points) { Label = label; Detail = detail; Points = points; }
    }

    /// <summary>
    /// What the HUD, results screen and menus read about the current run. Kartal's GameManager implements
    /// this and calls <see cref="RunInfo.Register"/> in OnEnable (the temporary DemoHeistLoop already does).
    /// The UI never writes game state; it only reads this and the AI events.
    /// </summary>
    public interface IRunInfo
    {
        int RelicsCollected { get; }
        int RelicsTotal { get; }
        /// <summary>-1 hides the counter.</summary>
        int Coins { get; }
        /// <summary>-1 hides the counter.</summary>
        int Emps { get; }
        int Catches { get; }
        /// <summary>Catches allowed before game over (GDD: 3). 0 = no limit, shown as a plain count.</summary>
        int MaxCatches { get; }
        int Alerts { get; }
        float Elapsed { get; }
        /// <summary>Dawn timer in seconds. Negative = no dawn timer, the HUD shows elapsed time instead.</summary>
        float TimeLeft { get; }
        /// <summary>Relic layout seed shown on the rank screen (final design §2). 0 = unknown.</summary>
        int Seed { get; }
        RunPhase Phase { get; }
        int Score { get; }
        string Rank { get; }
        IReadOnlyList<ScoreLine> ScoreBreakdown { get; }
    }

    public static class RunInfo
    {
        static IRunInfo s_primary, s_fallback;

        /// <summary>The GameManager (or the demo loop) if present, else the UI's own event-based tracker.</summary>
        public static IRunInfo Current => s_primary ?? s_fallback;

        public static void Register(IRunInfo info) => s_primary = info;
        public static void Unregister(IRunInfo info) { if (s_primary == info) s_primary = null; }

        internal static void RegisterFallback(IRunInfo info) => s_fallback = info;
        internal static void UnregisterFallback(IRunInfo info) { if (s_fallback == info) s_fallback = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_primary = null; s_fallback = null; }
    }

    /// <summary>
    /// Scoring and rank from the final design §7, shared so the HUD fallback, the demo loop and the
    /// GameManager can all show the same breakdown. Pure functions, covered by EditMode tests.
    /// </summary>
    public static class ScoreRules
    {
        public const int RelicPoints = 1000, GhostBonus = 1500, TimeBonusPerSecond = 5, GadgetPoints = 100,
                         AlertPenalty = -200, CatchPenalty = -500;
        public const float TimeBonusLimit = 600f;

        public static int Compute(int relics, int alerts, int catches, float elapsed, int unusedGadgets,
                                  List<ScoreLine> breakdown = null)
        {
            breakdown?.Clear();
            int timeBonus = Mathf.Max(0, (int)(TimeBonusLimit - elapsed)) * TimeBonusPerSecond;
            int total = 0;
            total += Add(breakdown, "Relics", $"{relics} × {RelicPoints}", relics * RelicPoints);
            total += Add(breakdown, "Ghost bonus", alerts == 0 ? "no alerts" : "—", alerts == 0 ? GhostBonus : 0);
            total += Add(breakdown, "Time bonus", Clock(elapsed), timeBonus);
            total += Add(breakdown, "Unused gadgets", $"{unusedGadgets} × {GadgetPoints}", Mathf.Max(0, unusedGadgets) * GadgetPoints);
            total += Add(breakdown, "Alerts", $"{alerts} × {AlertPenalty}", alerts * AlertPenalty);
            total += Add(breakdown, "Caught", $"{catches} × {CatchPenalty}", catches * CatchPenalty);
            return Mathf.Max(0, total);
        }

        /// <summary>S ≥ 4500 · A ≥ 3500 · B ≥ 2500 · C otherwise.</summary>
        public static string Rank(int score) => score >= 4500 ? "S" : score >= 3500 ? "A" : score >= 2500 ? "B" : "C";

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds - 0.001f));
            return $"{s / 60:00}:{s % 60:00}";
        }

        static int Add(List<ScoreLine> list, string label, string detail, int points)
        {
            list?.Add(new ScoreLine(label, detail, points));
            return points;
        }
    }
}
