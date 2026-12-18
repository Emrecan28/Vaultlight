// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
// PlayMode tests for FSM transitions (AI Tool Plan: "a test is only kept if it fails when we break the code").
using System.Collections;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;
using Vaultlight.AI;

public class GuardFsmTests
{
    GameObject _world;
    GuardConfig _cfg;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _world = new GameObject("TestWorld");
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.SetParent(_world.transform);
        floor.transform.localScale = new Vector3(40, 0.2f, 40);
        floor.transform.position = new Vector3(0, -0.1f, 0);
        var surface = _world.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.BuildNavMesh();

        _cfg = ScriptableObject.CreateInstance<GuardConfig>();
        _cfg.occluderMask = 1 << 0; // Default layer in tests
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(_world);
        Object.Destroy(_cfg);
        yield return null;
    }

    GuardBrain SpawnGuard(Vector3 pos, Vector3 forward, params Vector3[] waypoints)
    {
        var go = new GameObject("Guard");
        go.SetActive(false);
        go.transform.SetParent(_world.transform);
        go.transform.position = pos;
        go.transform.forward = forward;
        go.AddComponent<UnityEngine.AI.NavMeshAgent>();
        var brain = go.AddComponent<GuardBrain>();
        var wps = new Transform[waypoints.Length];
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i].y < -100f) continue; // marker for "null waypoint"
            wps[i] = new GameObject("WP" + i).transform;
            wps[i].SetParent(_world.transform);
            wps[i].position = waypoints[i];
        }
        brain.Configure(_cfg, wps, "TestGuard");
        go.SetActive(true);
        return brain;
    }

    GuardTarget SpawnPlayer(Vector3 pos, float light)
    {
        var go = new GameObject("Player");
        go.transform.SetParent(_world.transform);
        go.transform.position = pos;
        var t = go.AddComponent<GuardTarget>();
        t.LightValue = light;
        return t;
    }

    [UnityTest]
    public IEnumerator Noise_InHearingRange_SendsGuardToInvestigate()
    {
        var g = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        yield return new WaitForSeconds(_cfg.minStateTime + 0.1f);
        NoiseSystem.Emit(new Vector3(5, 0, 0), 7f, NoiseType.Coin);
        yield return null;
        Assert.AreEqual(GuardStateId.Investigate, g.StateId);
    }

    [UnityTest]
    public IEnumerator Noise_OutOfRange_IsIgnored()
    {
        var g = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        yield return new WaitForSeconds(_cfg.minStateTime + 0.1f);
        NoiseSystem.Emit(new Vector3(15, 0, 0), 3f, NoiseType.Footstep);
        yield return null;
        Assert.AreEqual(GuardStateId.Patrol, g.StateId);
    }

    [UnityTest]
    public IEnumerator LitPlayer_InCone_RaisesAlertAndIsCaught()
    {
        bool alert = false, caught = false;
        System.Action<GuardBrain> onAlert = _ => alert = true, onCaught = _ => caught = true;
        GuardEvents.AlertRaised += onAlert; GuardEvents.PlayerCaught += onCaught;
        try
        {
            SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
            SpawnPlayer(new Vector3(0, 0, 3), 1f);
            float t = 0f;
            while (!caught && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(alert, "guard never entered Chase");
            Assert.IsTrue(caught, "guard never caught the player");
        }
        finally { GuardEvents.AlertRaised -= onAlert; GuardEvents.PlayerCaught -= onCaught; }
    }

    [UnityTest]
    public IEnumerator Player_BehindWall_IsNotSeen()
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetParent(_world.transform);
        wall.transform.position = new Vector3(0, 1.5f, 2);
        wall.transform.localScale = new Vector3(4, 3, 0.3f);
        var g = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        SpawnPlayer(new Vector3(0, 0, 4), 1f);
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(0f, g.Meter, 1e-4f);
    }

    [UnityTest]
    public IEnumerator DarkPlayer_FillsSlowerThanLitPlayer()
    {
        var g = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        var p = SpawnPlayer(new Vector3(0, 0, 8), 0f);
        yield return new WaitForSeconds(0.5f);
        float dark = g.Meter;
        Assert.Less(dark, _cfg.suspiciousThreshold, "dark player should not make the guard suspicious in 0.5 s");
        p.LightValue = 1f;
        g.Perception.SetMeter(0f);
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(g.Meter, dark * 2f);
    }

    [UnityTest]
    public IEnumerator NullWaypoint_DoesNotFreezeGuard()
    {
        var nullMarker = new Vector3(0, -999, 0);
        var g = SpawnGuard(new Vector3(-5, 0, 0), Vector3.forward,
            new Vector3(-5, 0, 0), nullMarker, new Vector3(5, 0, 0));
        Vector3 start = g.transform.position;
        yield return new WaitForSeconds(5f);
        Assert.Greater(Vector3.Distance(start, g.transform.position), 2f);
    }

    [UnityTest]
    public IEnumerator UnreachableNoise_GuardLooksThenReturns()
    {
        var g = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        yield return new WaitForSeconds(_cfg.minStateTime + 0.1f);
        NoiseSystem.Emit(new Vector3(0, 6, 5), 10f, NoiseType.Coin); // coin "on a shelf", 6 m up
        yield return null;
        Assert.AreEqual(GuardStateId.Investigate, g.StateId);
        yield return new WaitForSeconds(_cfg.investigateLookTime);
        Assert.AreNotEqual(GuardStateId.Investigate, g.StateId);
    }

    [UnityTest]
    public IEnumerator RadioCall_ReachesOnlyNearbyGuards()
    {
        var caller = SpawnGuard(Vector3.zero, Vector3.forward, Vector3.zero);
        var near = SpawnGuard(new Vector3(10, 0, 0), Vector3.forward, new Vector3(10, 0, 0));
        var far = SpawnGuard(new Vector3(-19, 0, -19), Vector3.forward, new Vector3(-19, 0, -19));
        yield return new WaitForSeconds(_cfg.minStateTime + 0.1f);
        AlertManager.RadioCall(caller, new Vector3(2, 0, 2));
        yield return null;
        Assert.AreEqual(GuardStateId.Investigate, near.StateId);
        Assert.AreEqual(GuardStateId.Patrol, far.StateId);
    }
}
