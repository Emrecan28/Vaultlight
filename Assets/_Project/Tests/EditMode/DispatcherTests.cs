// Written with Claude; edited by Emrecan Garip: cases chosen from real bad replies.
using NUnit.Framework;
using Vaultlight.AI;

public class DispatcherTests
{
    static readonly string[] Guards = { "Ilse", "Tomas" };
    static readonly string[] Blocked = { "kill", "gun" };

    static LLMDispatcher.Plan V(string raw, out string why) => LLMDispatcher.ValidateReply(raw, Guards, 12, Blocked, out why);

    [Test] public void ValidReply_IsAccepted()
    {
        var p = V("{\"guard\":\"ilse\",\"action\":\"search_room\",\"room\":\"west_gallery_a\",\"radio\":\"Ilse, sweep gallery A.\"}", out _);
        Assert.IsNotNull(p);
        Assert.AreEqual("Ilse", p.guard);
    }

    [Test] public void ReplyWrappedInProse_IsStillParsed() =>
        Assert.IsNotNull(V("Sure! {\"guard\":\"Tomas\",\"action\":\"guard_exit\",\"room\":\"x\",\"radio\":\"Dock.\"} hope it helps", out _));

    [Test] public void GuardExit_ForcesTheDockRoom() =>
        Assert.AreEqual(MuseumRooms.ExitRoom, V("{\"guard\":\"Tomas\",\"action\":\"guard_exit\",\"room\":\"storage\",\"radio\":\"\"}", out _).room);

    [TestCase("{\"guard\":\"Brann\",\"action\":\"search_room\",\"room\":\"storage\",\"radio\":\"go\"}", "unknown guard")]
    [TestCase("{\"guard\":\"Ilse\",\"action\":\"shoot\",\"room\":\"storage\",\"radio\":\"go\"}", "unknown action")]
    [TestCase("{\"guard\":\"Ilse\",\"action\":\"search_room\",\"room\":\"roof\",\"radio\":\"go\"}", "unknown room")]
    [TestCase("{\"guard\":\"Ilse\",\"action\":\"search_room\",\"room\":\"storage\",\"radio\":\"get the gun\"}", "blocked word")]
    [TestCase("no json here", "no JSON")]
    [TestCase("", "empty")]
    public void BadReplies_AreRejected(string raw, string expected)
    {
        Assert.IsNull(V(raw, out var why));
        StringAssert.StartsWith(expected, why);
    }

    [Test] public void LongRadioLine_IsCut()
    {
        var p = V("{\"guard\":\"Ilse\",\"action\":\"search_room\",\"room\":\"storage\",\"radio\":\"a b c d e f g h i j k l m n o\"}", out _);
        Assert.AreEqual(12, p.radio.Replace("...", "").Split(' ').Length);
    }

    [Test] public void Rooms_CoverTheWholeMap() =>
        Assert.AreEqual("central_hall", MuseumRooms.IdAt(new UnityEngine.Vector3(0, 0, 0)));
}
