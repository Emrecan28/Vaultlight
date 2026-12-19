// AI-assisted: Claude (Claude Code), 2026-12-16 / 2026-12-19; reviewed by Kartal Yavuz
// PlayMode tests for the player systems. Each test builds a tiny world (floor + NavMesh) and drives the real
// player through PlayerInputReader.Bot, so movement, noise, gadgets, hiding, carry and lockpicking run for real.
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Vaultlight.AI;
using Vaultlight.Player;
using Vaultlight.Presentation;

public class PlayerSystemsTests
{
    static int s_sceneCount;
    GameObject _world;
    PlayerConfig _cfg;
    readonly List<NoiseEvent> _noises = new List<NoiseEvent>();
    readonly List<Object> _cleanup = new List<Object>();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        // Start from an empty scene. Other fixtures (e.g. MuseumSceneTests) load Museum.unity and leave it
        // loaded; its lamps, moon and squeaky tiles would change these numbers (debug.md #6).
        var fresh = SceneManager.CreateScene("PlayerTests_" + (++s_sceneCount));
        SceneManager.SetActiveScene(fresh);
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var sc = SceneManager.GetSceneAt(i);
            if (sc != fresh && sc.isLoaded) yield return SceneManager.UnloadSceneAsync(sc);
        }
        _world = new GameObject("TestWorld");
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(_world.transform);
        floor.transform.localScale = new Vector3(60, 0.2f, 60);
        floor.transform.position = new Vector3(0, -0.1f, 0);
        var surface = _world.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.BuildNavMesh();
        // New colliders keep their creation transform until the next physics step. At very high test frame
        // rates that step may not have run yet, and the player would land on a 1 m cube at the origin (debug.md #4).
        Physics.SyncTransforms();
        _cfg = ScriptableObject.CreateInstance<PlayerConfig>();
        _noises.Clear();
        NoiseSystem.NoiseEmitted += OnNoise;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        NoiseSystem.NoiseEmitted -= OnNoise;
        Time.timeScale = 1f;
        foreach (var o in _cleanup) if (o != null) Object.Destroy(o);
        _cleanup.Clear();
        Object.Destroy(_world);
        Object.Destroy(_cfg);
        yield return null;
    }

    void OnNoise(NoiseEvent n) => _noises.Add(n);

    T Track<T>(T o) where T : Object { _cleanup.Add(o); return o; }

    PlayerController SpawnPlayer(Vector3 feet)
    {
        var go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.transform.position = feet + Vector3.up;
        var cc = go.AddComponent<CharacterController>();
        cc.radius = 0.35f; cc.height = 1.8f; cc.center = new Vector3(0, -0.1f, 0);
        go.AddComponent<GuardTarget>();
        go.AddComponent<PlayerInputReader>();
        go.AddComponent<PlayerGadgets>();
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);
        var pc = go.AddComponent<PlayerController>();
        pc.Setup(_cfg, visual);
        go.AddComponent<PlayerVisibility>().Setup(_cfg, 1);
        go.AddComponent<PlayerNoise>();
        go.AddComponent<Interactor>();
        go.AddComponent<CoinThrower>();
        go.AddComponent<EmpGadget>();
        go.AddComponent<PlayerCarry>();
        go.SetActive(true);
        go.GetComponent<PlayerInputReader>().Bot = new PlayerInputReader.BotInput();
        return pc;
    }

    static PlayerInputReader.BotInput Bot(PlayerController pc) => pc.Input.Bot;

    static IEnumerator Seconds(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

    // ---------------- K1 movement ----------------

    [UnityTest]
    public IEnumerator K1_Speeds_SneakWalkRun()
    {
        var pc = SpawnPlayer(Vector3.zero);
        yield return null;
        float[] expect = { 1.8f, 3.5f, 6f };
        for (int mode = 0; mode < 3; mode++)
        {
            pc.TeleportTo(new Vector3(-20 + mode * 15, 1, -20));
            var b = Bot(pc);
            b.move = Vector2.up; b.sneak = mode == 0; b.run = mode == 2;
            yield return new WaitForSeconds(0.5f);   // accelerate
            Vector3 a = pc.transform.position; float t0 = Time.time;
            yield return new WaitForSeconds(1f);
            float speed = (pc.transform.position - a).magnitude / (Time.time - t0);
            Assert.AreEqual(expect[mode], speed, 0.25f, $"mode {mode}");
            Assert.AreEqual(mode == 0, pc.IsCrouched, "sneaking = crouched");
            b.move = Vector2.zero; b.sneak = b.run = false;
            yield return new WaitForSeconds(0.3f);
        }
    }

    [UnityTest]
    public IEnumerator K1_CrouchToggle_LowersBody_NoPop()
    {
        var pc = SpawnPlayer(Vector3.zero);
        yield return new WaitForSeconds(0.2f);
        float y = pc.transform.position.y;
        Assert.AreEqual(1f, pc.Visual.localScale.y, 1e-3f);
        Bot(pc).crouchToggle = true; yield return null; Bot(pc).crouchToggle = false;
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(pc.IsCrouched);
        Assert.AreEqual(_cfg.crouchVisualScale, pc.Visual.localScale.y, 1e-3f);
        Assert.AreEqual(Gait.Sneak, pc.Gait);
        Assert.AreEqual(y, pc.transform.position.y, 0.05f, "crouching must not pop the player up");
        Assert.IsTrue(pc.IsGrounded);
        Bot(pc).run = true; yield return null;   // running stands up
        Assert.IsFalse(pc.IsCrouched);
    }

    // ---------------- K2 visibility ----------------

    [UnityTest]
    public IEnumerator K2_LightValue_LampVsShadow_AndWallBlocks()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var target = pc.GetComponent<GuardTarget>();
        var vis = pc.GetComponent<PlayerVisibility>();
        var lamp = Track(new GameObject("Lamp")).AddComponent<Light>();
        lamp.type = LightType.Point; lamp.range = 7.5f; lamp.intensity = 2.8f;
        lamp.transform.position = new Vector3(0, 2.3f, 0);
        vis.RefreshLights();
        yield return Seconds(0.6f);
        Assert.GreaterOrEqual(target.LightValue, 0.8f, "under a lamp ~0.9");

        lamp.enabled = false;
        yield return Seconds(0.6f);
        Assert.LessOrEqual(target.LightValue, 0.15f, "dark ~0.1");

        lamp.enabled = true;
        lamp.transform.position = new Vector3(4, 1.5f, 0);
        var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        wall.transform.position = new Vector3(2, 1.5f, 0); wall.transform.localScale = new Vector3(0.3f, 4f, 4f);
        yield return Seconds(0.6f);
        Assert.LessOrEqual(target.LightValue, 0.15f, "a wall between lamp and player = shadow");
    }

    // ---------------- K3 noise ----------------

    [UnityTest]
    public IEnumerator K3_Footsteps_WalkRunSneakRadii()
    {
        var pc = SpawnPlayer(Vector3.zero);
        yield return null;
        var b = Bot(pc);

        b.move = Vector2.up; b.sneak = true;
        yield return new WaitForSeconds(1.5f);
        var loud = _noises.FindAll(n => n.Source == pc.gameObject);
        Assert.IsEmpty(loud, "sneaking is silent: " + string.Join(", ", loud.ConvertAll(n => $"{n.Type} {n.Radius} m at {n.Position}")));

        b.sneak = false; _noises.Clear();
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(_noises.Exists(n => n.Radius == 3f && n.Type == NoiseType.Footstep), "walk = 3 m");

        pc.TeleportTo(new Vector3(10, 1, -20));
        b.run = true; _noises.Clear();
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(_noises.Exists(n => n.Radius == 8f && n.Type == NoiseType.Run), "run = 8 m");
    }

    [UnityTest]
    public IEnumerator K3_Landing_Makes6mNoise()
    {
        var pc = SpawnPlayer(Vector3.zero);
        yield return null;
        // Teleports snap to the ground (no fake landing)...
        _noises.Clear();
        pc.TeleportTo(new Vector3(0, 4f, 0));
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(_noises.Exists(n => n.Source == pc.gameObject), "teleport must not make a landing noise");
        Assert.AreEqual(1f, pc.transform.position.y, 0.15f, "snapped to the floor");
        // ...a real fall from 3 m does.
        var cc = pc.GetComponent<CharacterController>();
        cc.enabled = false; pc.transform.position = new Vector3(0, 4f, 0); cc.enabled = true;
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(_noises.Exists(n => n.Radius == 6f && n.Source == pc.gameObject), "landing = 6 m");
    }

    [UnityTest]
    public IEnumerator K3_SqueakyTile_Makes6mNoise()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var tile = Track(new GameObject("Tile")).AddComponent<SqueakyTile>();
        tile.transform.position = new Vector3(0, 0, 2.5f);
        yield return null;
        _noises.Clear();
        Bot(pc).move = Vector2.up;
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(_noises.Exists(n => n.Radius == 6f && n.Type == NoiseType.Other), "squeaky tile = 6 m");
    }

    // ---------------- K4 gadgets ----------------

    [UnityTest]
    public IEnumerator K4_Coin_LandsAtTarget_With7mNoise()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var gadgets = pc.GetComponent<PlayerGadgets>();
        yield return null;
        gadgets.SetCounts(3, 2);
        var b = Bot(pc);
        b.aimWorld = new Vector3(0, 0, 6);
        b.throwHeld = true;
        yield return null; yield return null;
        Assert.IsTrue(pc.GetComponent<CoinThrower>().IsAiming, "preview shown while aiming");
        b.throwHeld = false;
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(2, gadgets.Coins);
        var coin = _noises.Find(n => n.Type == NoiseType.Coin);
        Assert.AreEqual(7f, coin.Radius, "coin = 7 m");
        Assert.Less(Vector3.Distance(new Vector3(coin.Position.x, 0, coin.Position.z), new Vector3(0, 0, 6)), 0.6f);
    }

    [UnityTest]
    public IEnumerator K4_Coin_RangeClampedTo10m()
    {
        var pc = SpawnPlayer(Vector3.zero);
        yield return null;
        var b = Bot(pc);
        b.aimWorld = new Vector3(0, 0, 25);
        b.throwHeld = true; yield return null; yield return null; b.throwHeld = false;
        yield return new WaitForSeconds(1.2f);
        var coin = _noises.Find(n => n.Type == NoiseType.Coin);
        Assert.AreEqual(10f, coin.Position.z, 0.5f);
    }

    [UnityTest]
    public IEnumerator K4_Emp_DisablesCameraInRange_Only()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var gadgets = pc.GetComponent<PlayerGadgets>();
        var far = Track(new GameObject("FarCam")).AddComponent<SecurityCamera>();
        far.transform.position = new Vector3(0, 2.5f, 20f);
        yield return null;
        gadgets.SetCounts(3, 2);

        Bot(pc).emp = true; yield return null; Bot(pc).emp = false; yield return null;
        Assert.AreEqual(2, gadgets.Emps, "no camera within 6 m: charge kept");
        Assert.AreNotEqual(SecurityCamera.CamState.Disabled, far.State);

        var near = Track(new GameObject("NearCam")).AddComponent<SecurityCamera>();
        near.transform.position = new Vector3(0, 2.5f, 4f);
        yield return null;
        Bot(pc).emp = true; yield return null; Bot(pc).emp = false; yield return null;
        Assert.AreEqual(1, gadgets.Emps);
        Assert.AreEqual(SecurityCamera.CamState.Disabled, near.State);
        Assert.AreNotEqual(SecurityCamera.CamState.Disabled, far.State);
    }

    // ---------------- K5 hiding ----------------

    [UnityTest]
    public IEnumerator K5_HidingSpot_EnterExit_AndGuardSearchPullsOut()
    {
        var pc = SpawnPlayer(new Vector3(0, 0, 1.5f));
        var target = pc.GetComponent<GuardTarget>();
        var spotGo = Track(new GameObject("Locker"));
        spotGo.transform.SetPositionAndRotation(new Vector3(0, 1, 3), Quaternion.Euler(0, 180, 0)); // front faces -z
        var spot = spotGo.AddComponent<HidingSpot>();
        spot.Setup("locker", new Vector3(0, 0, 1f), Vector3.zero);
        yield return null;

        Assert.AreSame(spot, HidingSpotRegistry.FindNearest(new Vector3(0, 0, 3), 8f), "guards can find it");

        Bot(pc).interact = true;
        yield return new WaitForSeconds(0.3f);
        Assert.IsFalse(target.IsHidden, "needs the 0.6 s hold");
        yield return new WaitForSeconds(0.5f);
        Bot(pc).interact = false;
        yield return null;
        Assert.IsTrue(target.IsHidden); Assert.IsTrue(pc.IsHiding); Assert.IsTrue(spot.Occupied);

        _noises.Clear();
        Bot(pc).interact = true; yield return new WaitForSeconds(0.4f); Bot(pc).interact = false; yield return null;
        Assert.IsFalse(target.IsHidden, "press again = leave");
        Assert.IsFalse(pc.IsHiding);
        yield return new WaitForSeconds(0.6f);
        Assert.IsEmpty(_noises.FindAll(n => n.Source == pc.gameObject), "stepping out of the locker is silent");
        Assert.IsTrue(pc.IsGrounded);

        Bot(pc).interact = true; yield return new WaitForSeconds(0.8f); Bot(pc).interact = false; yield return null;
        Assert.IsTrue(target.IsHidden);
        spot.OpenBy(null);   // a searching guard opens it
        Assert.IsFalse(target.IsHidden, "searching guard pulls the player out");
        Assert.IsFalse(spot.Occupied);
    }

    // ---------------- teleports by other scripts (HeistGameManager) ----------------

    static void MoveLikeHeistGameManager(PlayerController pc, Vector3 feet)
    {
        var cc = pc.GetComponent<CharacterController>();
        cc.enabled = false;
        pc.transform.position = feet + Vector3.up;   // HeistGameManager: playerStart + 1 m
        cc.enabled = true;
    }

    [UnityTest]
    public IEnumerator ExternalTeleport_NoLandingNoise_LeavesHidingSpot()
    {
        var pc = SpawnPlayer(new Vector3(0, 0, 1.5f));
        var target = pc.GetComponent<GuardTarget>();
        var spotGo = Track(new GameObject("Locker"));
        spotGo.transform.SetPositionAndRotation(new Vector3(0, 1, 3), Quaternion.Euler(0, 180, 0));
        var spot = spotGo.AddComponent<HidingSpot>();
        spot.Setup("locker", new Vector3(0, 0, 1f), Vector3.zero);
        yield return new WaitForSeconds(0.2f);
        Bot(pc).interact = true; yield return new WaitForSeconds(0.8f); Bot(pc).interact = false; yield return null;
        Assert.IsTrue(pc.IsHiding);

        _noises.Clear();
        MoveLikeHeistGameManager(pc, new Vector3(-12, 0, -10));
        yield return new WaitForSeconds(0.8f);
        Assert.IsFalse(pc.IsHiding, "a catch teleport takes the player out of the locker");
        Assert.IsFalse(spot.Occupied);
        Assert.IsFalse(target.IsHidden);
        Assert.IsEmpty(_noises.FindAll(n => n.Source == pc.gameObject), "no landing noise after a catch teleport");
        Assert.AreEqual(1f, pc.transform.position.y, 0.15f, "standing on the floor");
        Assert.Less(Vector3.Distance(new Vector3(-12, 1, -10), pc.transform.position), 0.2f);
    }

    // ---------------- carry ----------------

    [UnityTest]
    public IEnumerator Carry_ShowsCharm_WhenARelicIsCollected()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var carry = pc.GetComponent<PlayerCarry>();
        var relic = RelicVisual.Build(1, new Vector3(0, 1, 1));
        yield return null;
        relic.GetComponent<RelicVisual>().Collect();   // HeistGameManager collects relics this way
        yield return null;
        Assert.AreEqual(1, carry.Carried.Count);
        Assert.IsNotNull(pc.transform.Find("Carried_" + carry.Carried[0]), "charm on the player's back");
    }

    // ---------------- lockpick ----------------

    LockpickTarget SpawnLock(Vector3 pos, int pins, int maxSlips, float jam, out GameObject glass)
    {
        var go = Track(new GameObject("Case"));
        go.transform.position = pos;
        glass = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        glass.transform.position = pos + Vector3.up;
        var lp = go.AddComponent<LockpickTarget>();
        lp.Setup("case", pins, 1.0f, 0.3f, maxSlips, jam, glass);
        return lp;
    }

    static IEnumerator Press(PlayerController pc)
    {
        Bot(pc).interact = true; yield return null;
        Bot(pc).interact = false; yield return null;
    }

    static IEnumerator WaitNeedle(LockpickTarget lp, bool inWindow)
    {
        for (float t = 0; t < 3f && lp.NeedleInWindow != inWindow; t += Time.deltaTime) yield return null;
        Assert.AreEqual(inWindow, lp.NeedleInWindow, "needle never reached the wanted spot");
    }

    [UnityTest]
    public IEnumerator Lockpick_SetEveryPin_OpensCase_Silently()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var lp = SpawnLock(new Vector3(0, 0, 1.2f), 3, 3, 1f, out var glass);
        bool unlocked = false; lp.Unlocked += () => unlocked = true;
        var ended = new List<bool>();
        System.Action<LockpickTarget, bool> onEnd = (l, ok) => ended.Add(ok);
        PlayerEvents.LockpickEnded += onEnd;
        yield return new WaitForSeconds(0.2f);
        _noises.Clear();

        yield return Press(pc);
        Assert.IsTrue(lp.IsPicking, "Interact starts the minigame");
        Assert.IsFalse(pc.ControlsEnabled, "player holds still while picking");
        Assert.AreEqual(0, lp.PinsSet, "the opening press is not a pin attempt");

        for (int pin = 0; pin < 3 && !lp.IsOpen; pin++)
        {
            yield return WaitNeedle(lp, true);
            yield return Press(pc);
        }
        PlayerEvents.LockpickEnded -= onEnd;
        Assert.IsTrue(lp.IsOpen); Assert.IsTrue(unlocked);
        Assert.AreEqual(0, lp.Slips);
        Assert.IsFalse(glass.activeSelf, "the case's glass is gone");
        Assert.IsFalse(lp.IsPicking); Assert.IsTrue(pc.ControlsEnabled);
        Assert.IsFalse(lp.CanInteract(pc.gameObject), "an open lock cannot be picked again");
        CollectionAssert.AreEqual(new[] { true }, ended);
        Assert.IsEmpty(_noises.FindAll(n => n.Source == pc.gameObject), "clean picking is silent");
    }

    [UnityTest]
    public IEnumerator Lockpick_Slips_Make3mNoise_ThenJam()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var lp = SpawnLock(new Vector3(0, 0, 1.2f), 3, 2, 1f, out var glass);
        yield return new WaitForSeconds(0.2f);
        _noises.Clear();
        yield return Press(pc);
        for (int i = 0; i < 2; i++)
        {
            yield return WaitNeedle(lp, false);
            yield return Press(pc);
        }
        var slips = _noises.FindAll(n => n.Source == pc.gameObject);
        Assert.AreEqual(2, slips.Count, "one noise per slip");
        Assert.AreEqual(3f, slips[0].Radius);
        Assert.IsTrue(lp.IsJammed); Assert.IsFalse(lp.IsPicking); Assert.IsFalse(lp.IsOpen);
        Assert.IsTrue(glass.activeSelf);
        Assert.IsTrue(pc.ControlsEnabled);
        Assert.IsFalse(lp.CanInteract(pc.gameObject), "jammed");
        yield return new WaitForSeconds(1.1f);
        Assert.IsTrue(lp.CanInteract(pc.gameObject), "unjams after the jam time");
    }

    [UnityTest]
    public IEnumerator Lockpick_MovingCancels()
    {
        var pc = SpawnPlayer(Vector3.zero);
        var lp = SpawnLock(new Vector3(0, 0, 1.2f), 3, 3, 1f, out _);
        yield return new WaitForSeconds(0.2f);
        yield return Press(pc);
        Assert.IsTrue(lp.IsPicking);
        Bot(pc).move = Vector2.left;
        yield return null; yield return null;
        Bot(pc).move = Vector2.zero;
        Assert.IsFalse(lp.IsPicking); Assert.IsFalse(lp.IsOpen); Assert.IsFalse(lp.IsJammed);
        Assert.IsTrue(pc.ControlsEnabled);
        Assert.IsTrue(lp.CanInteract(pc.gameObject), "can try again");
    }
}
