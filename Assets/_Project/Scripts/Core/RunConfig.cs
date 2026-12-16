// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;

namespace Vaultlight.Core
{
    /// <summary>Score values (FINAL_DESIGN 7). Plain class so tests can build one without an asset.</summary>
    [System.Serializable]
    public class ScoreRules
    {
        public int relicPoints = 1000;
        public int ghostBonus = 1500;
        [Tooltip("Points per second left under the time limit")]
        public int timeBonusPerSecond = 5;
        public float timeBonusLimitSeconds = 600f;
        public int unusedGadgetPoints = 100;
        public int alertPenalty = 200;
        public int caughtPenalty = 500;

        [Header("Rank thresholds")]
        public int rankS = 4500;
        public int rankA = 3500;
        public int rankB = 2500;
    }

    /// <summary>All run tuning (GDD 3-4, FINAL_DESIGN 5-7). Create via Assets > Create > Vaultlight > Run Config.</summary>
    [CreateAssetMenu(menuName = "Vaultlight/Run Config", fileName = "RunConfig")]
    public class RunConfig : ScriptableObject
    {
        [Header("Run")]
        [Tooltip("Dawn timer length in seconds (GDD: 8:00)")]
        public float runSeconds = 480f;
        [Tooltip("Dawn phase starts when this many seconds are left (GDD: 2:00)")]
        public float dawnWarningSeconds = 120f;
        [Tooltip("The run ends on this catch (GDD: third catch ends the run)")]
        public int maxCatches = 3;
        [Tooltip("Relics needed before the exit opens (FINAL_DESIGN: at least one)")]
        public int relicsToExit = 1;
        public int relicsTotal = 3;
        [Tooltip("Extra coins per stolen relic (GDD 4: +1 per relic)")]
        public int coinsPerRelic = 1;
        [Tooltip("Seconds the player cannot move after being caught")]
        public float caughtFreezeSeconds = 1.0f;

        [Header("Lockdown")]
        [Tooltip("Main exit is sealed this long when heat reaches Lockdown (loading dock stays open)")]
        public float lockdownExitSeconds = 20f;

        [Header("Dawn")]
        [Tooltip("Ambient light multiplier at the very end of the night")]
        public float dawnAmbientMultiplier = 2.2f;
        [Tooltip("Lamp intensity multiplier at the very end of the night")]
        public float dawnLampMultiplier = 1.3f;
        [Tooltip("Extra light value on the player at the very end of the night (shadows shrink)")]
        public float dawnPlayerLightBonus = 0.25f;

        [Header("Score")]
        public ScoreRules score = new ScoreRules();
    }
}
