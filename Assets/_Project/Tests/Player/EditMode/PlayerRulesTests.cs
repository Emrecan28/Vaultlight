// AI-assisted: Claude (Claude Code), 2026-12-16 / 2026-12-19; reviewed by Kartal Yavuz
// EditMode tests for the player's pure rules: light math, coin arc, PlayerConfig defaults.
using NUnit.Framework;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Player;

public class PlayerRulesTests
{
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
}
