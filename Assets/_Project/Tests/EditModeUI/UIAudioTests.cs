// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
// EditMode tests for the UI / audio rules (scoring, subtitles, guard widget, music layers, heartbeat).
using System.Collections.Generic;
using NUnit.Framework;
using Vaultlight.AI;
using Vaultlight.Audio;
using Vaultlight.UI;

public class UIAudioTests
{
    // ---------------- scoring (final design §7) ----------------

    [Test]
    public void Score_PerfectGhostRun_MatchesDesignTable()
    {
        // 3 relics, no alerts, 5:00, 2 unused gadgets: 3000 + 1500 + 300*5 + 200 = 6200
        Assert.AreEqual(6200, ScoreRules.Compute(3, 0, 0, 300f, 2));
    }

    [Test]
    public void Score_AlertRemovesGhostBonusAndCosts200()
    {
        int ghost = ScoreRules.Compute(1, 0, 0, 600f, 0);
        int spotted = ScoreRules.Compute(1, 1, 0, 600f, 0);
        Assert.AreEqual(ScoreRules.GhostBonus - ScoreRules.AlertPenalty, ghost - spotted);
    }

    [Test]
    public void Score_NeverNegative() => Assert.AreEqual(0, ScoreRules.Compute(0, 10, 10, 900f, 0));

    [Test]
    public void Score_BreakdownAddsUpToTotal()
    {
        var lines = new List<ScoreLine>();
        int total = ScoreRules.Compute(2, 1, 1, 420f, 3, lines);
        int sum = 0;
        foreach (var l in lines) sum += l.Points;
        Assert.AreEqual(total, sum);
        Assert.AreEqual(6, lines.Count);
    }

    [TestCase(4500, "S")] [TestCase(4499, "A")] [TestCase(3500, "A")] [TestCase(2500, "B")] [TestCase(2499, "C")] [TestCase(0, "C")]
    public void Rank_Thresholds(int score, string rank) => Assert.AreEqual(rank, ScoreRules.Rank(score));

    [TestCase(0f, "00:00")] [TestCase(59.2f, "01:00")] [TestCase(342f, "05:42")] [TestCase(-3f, "00:00")]
    public void Clock_Formats(float seconds, string text) => Assert.AreEqual(text, ScoreRules.Clock(seconds));

    // ---------------- subtitles (N3: max 2 lines, 3 s) ----------------

    [Test]
    public void Subtitles_KeepAtMostTwoNewestLines()
    {
        var q = new SubtitleQueue(2, 3f);
        q.Push("Ilse", "Hm?", false, 0f);
        q.Push("Brann", "What was that?", false, 0.5f);
        q.Push("Tomas", "Intruder!", true, 1f);
        Assert.AreEqual(2, q.Lines.Count);
        Assert.AreEqual("Brann", q.Lines[0].Speaker);
        Assert.AreEqual("Tomas", q.Lines[1].Speaker);
    }

    [Test]
    public void Subtitles_ExpireAfterDuration()
    {
        var q = new SubtitleQueue(2, 3f);
        q.Push("Ilse", "Hm?", false, 0f);
        Assert.IsFalse(q.Expire(2.9f));
        Assert.IsTrue(q.Expire(3f));
        Assert.AreEqual(0, q.Lines.Count);
    }

    [Test]
    public void Subtitles_SameLineWithinOneSecond_IsIgnored()
    {
        var q = new SubtitleQueue(2, 3f);
        Assert.IsTrue(q.Push("Ilse", "Hm?", false, 0f));
        Assert.IsFalse(q.Push("Ilse", "Hm?", false, 0.5f));
        Assert.IsTrue(q.Push("Ilse", "Hm?", false, 1.5f));
    }

    // ---------------- guard widget (N2) ----------------

    [Test]
    public void Widget_PulsesOnlyWhenCrossingSuspiciousMarkUpwards()
    {
        Assert.IsTrue(GuardWidgets.CrossedUp(0.39f, 0.41f));
        Assert.IsFalse(GuardWidgets.CrossedUp(0.41f, 0.5f));
        Assert.IsFalse(GuardWidgets.CrossedUp(0.5f, 0.3f));
    }

    [Test]
    public void Widget_IconsFollowGdd()
    {
        Assert.AreEqual("", GuardWidgets.StateIcon(GuardStateId.Patrol));
        Assert.AreEqual("?", GuardWidgets.StateIcon(GuardStateId.Suspicious));
        Assert.AreEqual("!", GuardWidgets.StateIcon(GuardStateId.Chase));
        Assert.AreNotEqual(GuardWidgets.StateColor(GuardStateId.Patrol), GuardWidgets.StateColor(GuardStateId.Chase));
    }

    // ---------------- music (N4) ----------------

    [Test]
    public void Music_LayersStackWithHeat()
    {
        for (int level = 0; level < 4; level++)
            for (int layer = 0; layer < 4; layer++)
                Assert.AreEqual(layer <= level ? 1f : 0f, MusicDirector.LayerTarget(layer, level), $"layer {layer} at level {level}");
    }

    [Test]
    public void Music_ChaseKeepsAtLeastAlarmedLayers()
    {
        Assert.AreEqual(0, MusicDirector.Intensity(AlertLevel.Calm, false));
        Assert.AreEqual(2, MusicDirector.Intensity(AlertLevel.Calm, true));
        Assert.AreEqual(3, MusicDirector.Intensity(AlertLevel.Lockdown, true));
    }

    [Test]
    public void Music_AllLayersHaveTheSameLength()
    {
        int n = ProceduralAudio.MusicLayer(0).samples;
        Assert.AreEqual(UnityEngine.Mathf.RoundToInt(ProceduralAudio.LoopSeconds * ProceduralAudio.Rate), n);
        for (int i = 1; i < 4; i++) Assert.AreEqual(n, ProceduralAudio.MusicLayer(i).samples, $"layer {i} would drift out of sync");
    }

    // ---------------- sfx (N5) ----------------

    [Test]
    public void Heartbeat_StartsAboveThresholdAndSpeedsUp()
    {
        Assert.IsNull(SfxDirector.HeartbeatInterval(0.6f));
        float? slow = SfxDirector.HeartbeatInterval(0.65f), fast = SfxDirector.HeartbeatInterval(1f);
        Assert.IsNotNull(slow);
        Assert.IsNotNull(fast);
        Assert.Less(fast.Value, slow.Value);
    }

    [TestCase("M_Marble", Surface.Marble)] [TestCase("M_Parquet (Instance)", Surface.Wood)]
    [TestCase("CarpetRunner", Surface.Carpet)] [TestCase("M_Concrete", Surface.Concrete)] [TestCase(null, Surface.Concrete)]
    public void Footsteps_SurfaceFromName(string name, Surface expected) => Assert.AreEqual(expected, SfxDirector.SurfaceFromName(name));

    // ---------------- menus (N6) ----------------

    [Test]
    public void Difficulty_CyclesThroughAllThree()
    {
        Assert.AreEqual(Difficulty.Normal, GameSettings.Next(Difficulty.Easy));
        Assert.AreEqual(Difficulty.Hard, GameSettings.Next(Difficulty.Normal));
        Assert.AreEqual(Difficulty.Easy, GameSettings.Next(Difficulty.Hard));
    }
}
