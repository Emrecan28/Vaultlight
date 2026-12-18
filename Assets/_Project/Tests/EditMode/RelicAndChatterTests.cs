// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Vaultlight.AI;

public class RelicAndChatterTests
{
    static readonly int[] Ids = { 0, 1, 2, 3, 4, 5 };
    static readonly int[] Wings = { 0, 0, 1, 1, 2, 2 };

    [Test]
    public void RelicSpawner_NeverPutsTwoRelicsInOneWing([NUnit.Framework.Range(1, 200)] int seed)
    {
        var pick = RelicSpawner.ChooseFrom(Ids, Wings, 3, seed);
        Assert.IsNotNull(pick);
        var wings = new HashSet<int>();
        foreach (var i in pick) Assert.IsTrue(wings.Add(Wings[i]), $"seed {seed} reused a wing");
    }

    [Test]
    public void RelicSpawner_SameSeed_SameLayout() =>
        CollectionAssert.AreEqual(RelicSpawner.ChooseFrom(Ids, Wings, 3, 42), RelicSpawner.ChooseFrom(Ids, Wings, 3, 42));

    [Test]
    public void RelicSpawner_ImpossibleLayout_ReturnsNull() =>
        Assert.IsNull(RelicSpawner.ChooseFrom(new[] { 0, 1 }, new[] { 0, 0 }, 3, 1));

    [Test]
    public void Chatter_FiltersBlockedWordsAndLength()
    {
        var go = new GameObject("chatter");
        var c = go.AddComponent<RadioChatter>();
        Assert.IsNull(c.Sanitize("I will kill him"));
        Assert.IsNull(c.Sanitize("   "));
        var longLine = c.Sanitize("one two three four five six seven eight nine ten eleven twelve thirteen");
        Assert.AreEqual(12, longLine.Replace("...", "").Split(' ').Length);
        Assert.AreEqual("Movement in the west wing.", c.Sanitize("\"Movement in the west wing.\""));
        Object.DestroyImmediate(go);
    }
}
