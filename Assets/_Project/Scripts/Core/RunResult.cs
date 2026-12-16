// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;

namespace Vaultlight.Core
{
    /// <summary>Everything the rank screen needs (Nebil N6).</summary>
    [System.Serializable]
    public struct RunResult
    {
        public bool escaped;
        public string reason;
        public int relics;
        public int alerts;
        public int catches;
        public float seconds;
        public int unusedGadgets;
        public int seed;
        public string difficulty;
        public int score;
        public string rank;

        // Breakdown lines for the rank screen.
        public int relicPoints, ghostPoints, timePoints, gadgetPoints, alertPoints, caughtPoints;
    }

    /// <summary>Pure score math (unit tested in ScoreCalculatorTests).</summary>
    public static class ScoreCalculator
    {
        public static void Fill(ref RunResult r, ScoreRules rules)
        {
            r.relicPoints = r.relics * rules.relicPoints;
            r.ghostPoints = r.escaped && r.alerts == 0 ? rules.ghostBonus : 0;
            r.timePoints = r.escaped ? Mathf.Max(0, Mathf.FloorToInt(rules.timeBonusLimitSeconds - r.seconds)) * rules.timeBonusPerSecond : 0;
            r.gadgetPoints = r.unusedGadgets * rules.unusedGadgetPoints;
            r.alertPoints = -r.alerts * rules.alertPenalty;
            r.caughtPoints = -r.catches * rules.caughtPenalty;
            r.score = Mathf.Max(0, r.relicPoints + r.ghostPoints + r.timePoints + r.gadgetPoints + r.alertPoints + r.caughtPoints);
            r.rank = r.escaped ? Rank(r.score, rules) : "-";
        }

        public static string Rank(int score, ScoreRules rules) =>
            score >= rules.rankS ? "S" : score >= rules.rankA ? "A" : score >= rules.rankB ? "B" : "C";
    }
}
