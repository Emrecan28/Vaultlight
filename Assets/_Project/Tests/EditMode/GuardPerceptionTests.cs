// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using NUnit.Framework;
using UnityEngine;
using Vaultlight.AI;

public class GuardPerceptionTests
{
    GuardConfig _cfg;

    [SetUp] public void SetUp() => _cfg = ScriptableObject.CreateInstance<GuardConfig>();
    [TearDown] public void TearDown() => Object.DestroyImmediate(_cfg);

    [Test] public void FullLight_Far_FillsAtOnePerSecond() =>
        Assert.AreEqual(1.0f, GuardPerception.ComputeFillRate(1f, 8f, _cfg), 1e-4f);

    [Test] public void Shadow_Far_FillsAtQuarterSpeed() =>
        Assert.AreEqual(0.25f, GuardPerception.ComputeFillRate(0f, 8f, _cfg), 1e-4f);

    [Test] public void FullLight_Close_GetsBonus() =>
        Assert.AreEqual(1.5f, GuardPerception.ComputeFillRate(1f, 2f, _cfg), 1e-4f);

    [Test] public void LightValue_IsClamped() =>
        Assert.AreEqual(1.0f, GuardPerception.ComputeFillRate(5f, 8f, _cfg), 1e-4f);
}
