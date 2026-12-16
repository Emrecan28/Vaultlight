// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
// EditMode tests for the pure gameplay rules: score, rank, light math, coin arc, config defaults, difficulty assets.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Core;
using Vaultlight.Player;

public class GameplayRulesTests
{
    static RunResult Run(bool escaped, int relics, int alerts, int catches, float seconds, int gadgets)
    {
        var r = new RunResult { escaped = escaped, relics = relics, alerts = alerts, catches = catches, seconds = seconds, unusedGadgets = gadgets };
        ScoreCalculator.Fill(ref r, new ScoreRules());
        return r;
    }

    [Test]
    public void Score_GhostRun_MatchesDesignTable()
    {
        // 3 relics 3000 + ghost 1500 + (600-300)*5 1500 + 2 gadgets 200 = 6200
        var r = Run(true, 3, 0, 0, 300f, 2);
        Assert.AreEqual(6200, r.score);
        Assert.AreEqual("S", r.rank);
    }

    [Test]
    public void Score_AlertsAndCatchesCost_AndNoGhostBonus()
    {
        // 2000 + 0 + 0 (over 10 min) + 0 - 2*200 - 1*500 = 1100
        var r = Run(true, 2, 2, 1, 700f, 0);
        Assert.AreEqual(1100, r.score);
        Assert.AreEqual(0, r.ghostPoints);
        Assert.AreEqual("C", r.rank);
    }

    [Test]
    public void Score_NeverNegative_AndFailedRunHasNoRank()
    {
        var r = Run(false, 0, 5, 3, 100f, 0);
        Assert.AreEqual(0, r.score);
        Assert.AreEqual("-", r.rank);
        Assert.AreEqual(0, r.timePoints, "time bonus only for an escape");
        Assert.AreEqual(0, r.ghostPoints, "ghost bonus only for an escape");
    }

    [TestCase(4500, "S")]
    [TestCase(4499, "A")]
    [TestCase(3500, "A")]
    [TestCase(2500, "B")]
    [TestCase(2499, "C")]
    public void Rank_Thresholds(int score, string rank) => Assert.AreEqual(rank, ScoreCalculator.Rank(score, new ScoreRules()));

    [Test]
    public void Light_UnderLamp_IsBright_FarAway_IsZero()
    {
        // Museum lamp: intensity 2.8, range 7.5, about 1 m above the player's head.
        float under = PlayerVisibility.PointContribution(2.8f, 7.5f, 1.0f, 2.5f);
        float edge = PlayerVisibility.PointContribution(2.8f, 7.5f, 7.4f, 2.5f);
        float outside = PlayerVisibility.PointContribution(2.8f, 7.5f, 8f, 2.5f);
        Assert.GreaterOrEqual(under, 0.85f, "under a lamp should be about 0.9");
        Assert.Less(edge, 0.01f);
        Assert.AreEqual(0f, outside);
    }

    [Test]
    public void Light_FallsOffWithDistance()
    {
        float prev = 2f;
        for (float d = 0f; d < 7.5f; d += 0.5f)
        {
            float v = PlayerVisibility.PointContribution(2.8f, 7.5f, d, 2.5f);
            Assert.LessOrEqual(v, prev + 1e-5f, $"not monotonic at {d}");
            prev = v;
        }
    }

    [Test]
    public void Light_SpotCone_InnerFullOuterZero()
    {
        Assert.AreEqual(1f, PlayerVisibility.SpotFactor(5f, 30f, 60f), 1e-4f);
        Assert.AreEqual(0f, PlayerVisibility.SpotFactor(31f, 30f, 60f), 1e-4f);
        float mid = PlayerVisibility.SpotFactor(22.5f, 30f, 60f);
        Assert.That(mid, Is.GreaterThan(0f).And.LessThan(1f));
    }

    [Test]
    public void Light_DarkCorner_IsAboutPointOne()
    {
        var c = ScriptableObject.CreateInstance<PlayerConfig>();
        // Darkness = ambient + moonlight (directional 0.35) when the sky is open.
        float dark = c.ambient + 0.35f * c.directionalWeight;
        Assert.That(dark, Is.InRange(0.05f, 0.15f));
        // Staff-room start corner: dim lamp (1.4) 5.6 m away adds almost nothing.
        dark += PlayerVisibility.PointContribution(1.4f, 7.5f, 5.6f, c.fullIntensity);
        Assert.That(dark, Is.InRange(0.05f, 0.15f));
        Object.DestroyImmediate(c);
    }

    [Test]
    public void CoinArc_StartsAndEndsOnTarget_ApexAbove()
    {
        var a = new Vector3(0, 1, 0); var b = new Vector3(8, 0, 0);
        var arc = CoinThrower.ComputeArc(a, b, 1.5f, 21);
        Assert.AreEqual(21, arc.Length);
        Assert.Less(Vector3.Distance(arc[0], a), 1e-4f);
        Assert.Less(Vector3.Distance(arc[20], b), 1e-4f);
        Assert.Greater(arc[10].y, Mathf.Max(a.y, b.y));
    }

    [Test]
    public void PlayerConfig_Defaults_MatchGdd()
    {
        var c = ScriptableObject.CreateInstance<PlayerConfig>();
        Assert.AreEqual(1.8f, c.sneakSpeed); Assert.AreEqual(3.5f, c.walkSpeed); Assert.AreEqual(6f, c.runSpeed);
        Assert.AreEqual(0f, PlayerNoise.RadiusFor(Gait.Sneak, c));
        Assert.AreEqual(3f, PlayerNoise.RadiusFor(Gait.Walk, c));
        Assert.AreEqual(8f, PlayerNoise.RadiusFor(Gait.Run, c));
        Assert.AreEqual(6f, c.landingNoise);
        Assert.AreEqual(10f, c.coinRange); Assert.AreEqual(7f, c.coinNoise);
        Assert.AreEqual(6f, c.empRadius); Assert.AreEqual(12f, c.empDuration);
        Object.DestroyImmediate(c);
    }

    [Test]
    public void RunConfig_Defaults_MatchGdd()
    {
        var c = ScriptableObject.CreateInstance<RunConfig>();
        Assert.AreEqual(480f, c.runSeconds);
        Assert.AreEqual(120f, c.dawnWarningSeconds);
        Assert.AreEqual(3, c.maxCatches);
        Assert.AreEqual(20f, c.lockdownExitSeconds);
        Object.DestroyImmediate(c);
    }

    [Test]
    public void DifficultyAssets_AreOrdered_EasyNormalHard()
    {
        string[] paths = { "Assets/_Project/Config/Difficulty_Easy.asset", "Assets/_Project/Config/Difficulty_Normal.asset", "Assets/_Project/Config/Difficulty_Hard.asset" };
        var p = new DifficultyPreset[3];
        for (int i = 0; i < 3; i++)
        {
            p[i] = AssetDatabase.LoadAssetAtPath<DifficultyPreset>(paths[i]);
            Assert.NotNull(p[i], paths[i] + " missing (menu: Vaultlight > Create Kartal Config Assets)");
            Assert.NotNull(p[i].guardConfig, paths[i] + " has no GuardConfig");
        }
        Assert.Less(p[0].guardConfig.chaseSpeed, p[1].guardConfig.chaseSpeed);
        Assert.Less(p[1].guardConfig.chaseSpeed, p[2].guardConfig.chaseSpeed);
        Assert.AreEqual(0.85f, p[0].guardConfig.patrolSpeed / p[1].guardConfig.patrolSpeed, 1e-3f);
        Assert.AreEqual(1.15f, p[2].guardConfig.patrolSpeed / p[1].guardConfig.patrolSpeed, 1e-3f);
        Assert.Greater(p[0].coins, p[1].coins); Assert.Greater(p[1].coins, p[2].coins);
        Assert.Less(p[0].heatCooldownSeconds, p[1].heatCooldownSeconds); Assert.Less(p[1].heatCooldownSeconds, p[2].heatCooldownSeconds);
        Assert.AreEqual(p[1].guardConfig.occluderMask, p[2].guardConfig.occluderMask, "Hard must keep the Occluders mask");
    }
}
