// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using NUnit.Framework;
using UnityEngine;
using Vaultlight.AI;

public class AdvancedAITests
{
    static NoiseContext Coin(float dist, int falseAlarms = 0, bool mateCloser = false, float heat = 0f) => new NoiseContext
    {
        distance = dist, radius = 7f, type = NoiseType.Coin, recentFalseAlarms = falseAlarms,
        heat01 = heat, otherGuardCloser = mateCloser
    };

    [Test] public void Utility_FirstCoin_IsInvestigated() =>
        Assert.AreEqual(NoiseResponse.Investigate, NoiseResponseUtility.Decide(Coin(5f), GuardPersonality.Default).choice);

    [Test] public void Utility_CoinSpam_IsIgnored() =>
        Assert.AreEqual(NoiseResponse.Ignore, NoiseResponseUtility.Decide(Coin(5f, falseAlarms: 3), GuardPersonality.Default).choice);

    [Test] public void Utility_FarNoise_ColleagueCloser_IsRadioed() =>
        Assert.AreEqual(NoiseResponse.RadioIt, NoiseResponseUtility.Decide(Coin(6.5f, mateCloser: true), GuardPersonality.Default).choice);

    [Test] public void Utility_RelicPickup_IsNeverIgnored()
    {
        var c = new NoiseContext { distance = 2f, radius = 2.5f, type = NoiseType.Pickup, recentFalseAlarms = 10 };
        var lazy = new GuardPersonality { curiosity = 0.5f, laziness = 2f, teamwork = 0.5f };
        Assert.AreNotEqual(NoiseResponse.Ignore, NoiseResponseUtility.Decide(c, lazy).choice);
    }

    [Test] public void Utility_LazyGuard_IgnoresMoreThanCurious()
    {
        var c = Coin(6.5f);
        var lazy = new GuardPersonality { curiosity = 0.8f, laziness = 1.4f, teamwork = 1f };
        var curious = new GuardPersonality { curiosity = 1.3f, laziness = 0.7f, teamwork = 0.8f };
        Assert.AreEqual(NoiseResponse.Ignore, NoiseResponseUtility.Decide(c, lazy).choice);
        Assert.AreEqual(NoiseResponse.Investigate, NoiseResponseUtility.Decide(c, curious).choice);
    }

    [Test] public void Memory_MergesNearbySightings_AndFades()
    {
        var m = new GuardMemory();
        m.RememberSighting(new Vector3(0, 0, 0), 0.5f, 0f);
        m.RememberSighting(new Vector3(1, 0, 0), 0.3f, 0f);
        Assert.AreEqual(1, m.Hotspots.Count);
        Assert.AreEqual(0.8f, m.Hotspots[0].strength, 1e-4f);
        m.Tick(100f);
        Assert.AreEqual(0, m.Hotspots.Count);
    }

    [Test] public void Memory_HunchRespectsCooldown()
    {
        var m = new GuardMemory();
        m.RememberSighting(Vector3.one, 1f, 0f);
        Assert.IsFalse(m.TryGetHunch(10f, 45f, out _, out _));
        Assert.IsTrue(m.TryGetHunch(50f, 45f, out _, out _));
        Assert.IsFalse(m.TryGetHunch(60f, 45f, out _, out _));
    }

    [Test] public void Memory_FalseAlarmsExpire()
    {
        var m = new GuardMemory();
        m.RegisterFalseAlarm(0f); m.RegisterFalseAlarm(30f);
        Assert.AreEqual(2, m.RecentFalseAlarms(40f));
        Assert.AreEqual(1, m.RecentFalseAlarms(80f));
    }

    [Test] public void DDA_EasesTowardTarget_NeverJumps() =>
        Assert.AreEqual(0.95f, AdaptiveDifficulty.Step(1f, 0.85f, 0.05f, 1f), 1e-4f);

    [Test] public void DDA_IsClamped()
    {
        var go = new GameObject("dda");
        var d = go.AddComponent<AdaptiveDifficulty>();
        for (int i = 0; i < 20; i++) d.Nudge(-0.07f);
        Assert.AreEqual(0.85f, d.Target, 1e-4f);
        for (int i = 0; i < 40; i++) d.Nudge(0.03f);
        Assert.AreEqual(1.15f, d.Target, 1e-4f);
        Object.DestroyImmediate(go);
    }
}
