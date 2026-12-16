// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
// PlayMode tests for K1-K8. Each test builds a tiny world (floor + NavMesh) and drives the real player
// through PlayerInputReader.Bot, so movement, noise, gadgets, hiding, relics and the GameManager run for real.
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;
using Vaultlight.AI;
using Vaultlight.Core;
using Vaultlight.Player;
using Vaultlight.Presentation;

public class PlayerAndRunTests
{
    GameObject _world;
    PlayerConfig _cfg;
    readonly List<NoiseEvent> _noises = new List<NoiseEvent>();
    readonly List<Object> _cleanup = new List<Object>();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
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

    GameManager SpawnGameManager(Transform start, RunConfig rc = null)
    {
        var go = Track(new GameObject("GameSystems"));
        go.SetActive(false);
        var gm = go.AddComponent<GameManager>();
        if (rc == null) rc = Track(ScriptableObject.CreateInstance<RunConfig>());
        gm.Setup(rc, start, null, null, null, fallbackUI: false, askDifficulty: false);
        go.SetActive(true);
        return gm;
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

        Bot(pc).interact = true; yield return new WaitForSeconds(0.4f); Bot(pc).interact = false; yield return null;
        Assert.IsFalse(target.IsHidden, "press again = leave");
        Assert.IsFalse(pc.IsHiding);

        Bot(pc).interact = true; yield return new WaitForSeconds(0.8f); Bot(pc).interact = false; yield return null;
        Assert.IsTrue(target.IsHidden);
        spot.OpenBy(null);   // a searching guard opens it
        Assert.IsFalse(target.IsHidden, "searching guard pulls the player out");
        Assert.IsFalse(spot.Occupied);
    }

    // ---------------- K6 + K7 run ----------------

    RelicPickup SpawnRelic(Vector3 pos, int index)
    {
        var go = Track(RelicVisual.Build(index, pos));
        return RelicPickup.EnsureOn(go, index);
    }

    [UnityTest]
    public IEnumerator K6_K7_StealRelic_Escape_RankScreen()
    {
        var start = Track(new GameObject("Start")).transform;
        var pc = SpawnPlayer(Vector3.zero);
        var gm = SpawnGameManager(start);
        var exit = Track(new GameObject("Exit")).AddComponent<ExitZone>();
        exit.transform.position = new Vector3(0, 0, 8);
        exit.Setup(new Vector3(3, 3, 2), false);
        var relic = SpawnRelic(new Vector3(0, 1.35f, 1.2f), 0);
        int ended = 0; GameEvents.RunEnded += _ => ended++;
        yield return null;
        Assert.AreEqual(RunState.Playing, gm.State);
        int coins = pc.GetComponent<PlayerGadgets>().Coins;

        Bot(pc).interact = true;
        yield return new WaitForSeconds(1.3f);
        Bot(pc).interact = false;
        yield return null;
        Assert.AreEqual(1, gm.Relics);
        Assert.IsTrue(relic == null || relic.Taken);
        Assert.IsTrue(_noises.Exists(n => n.Type == NoiseType.Pickup && n.Radius == 2f), "pick-up noise 2 m");
        Assert.AreEqual(coins + 1, pc.GetComponent<PlayerGadgets>().Coins, "+1 coin per relic");
        Assert.AreEqual(1, pc.GetComponent<PlayerCarry>().Carried.Count, "relic carried");

        Bot(pc).move = Vector2.up;
        for (float t = 0; t < 5f && gm.State == RunState.Playing; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(RunState.Won, gm.State);
        Assert.AreEqual(1, ended);
        Assert.IsTrue(gm.LastResult.escaped);
        Assert.AreEqual(1, gm.LastResult.relics);
        Assert.AreNotEqual("-", gm.LastResult.rank);
        Assert.Greater(gm.LastResult.score, 0);
    }

    [UnityTest]
    public IEnumerator K7_ExitClosedWithoutRelic()
    {
        var start = Track(new GameObject("Start")).transform;
        var pc = SpawnPlayer(Vector3.zero);
        var gm = SpawnGameManager(start);
        var exit = Track(new GameObject("Exit")).AddComponent<ExitZone>();
        exit.transform.position = new Vector3(0, 0, 3);
        exit.Setup(new Vector3(3, 3, 2), false);
        yield return null;
        Bot(pc).move = Vector2.up;
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(RunState.Playing, gm.State, "no relic = no escape");
    }

    [UnityTest]
    public IEnumerator K7_Caught_Checkpoint_ThenThirdCatchEndsRun()
    {
        var start = Track(new GameObject("Start")).transform;
        start.position = new Vector3(-5, 0, -5);
        var pc = SpawnPlayer(Vector3.zero);
        var gm = SpawnGameManager(start);
        yield return null;
        // relic taken at (3, 0, 3): checkpoint moves there
        pc.TeleportTo(new Vector3(3, 1, 3));
        GameEvents.RaiseRelicCollected(new RelicInfo("Test", 1000, 0, Vector3.zero));
        pc.TeleportTo(new Vector3(10, 1, 10));
        yield return null;

        gm.NotifyCaught("Ilse");
        yield return null;
        Assert.AreEqual(1, gm.Catches);
        Assert.Less(Vector3.Distance(new Vector3(pc.transform.position.x, 0, pc.transform.position.z), new Vector3(3, 0, 3)), 0.5f, "back to the last relic pick-up");
        Assert.IsFalse(pc.ControlsEnabled, "short freeze after a catch");
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(pc.ControlsEnabled);

        gm.NotifyCaught("Tomas");
        Assert.AreEqual(RunState.Playing, gm.State);
        gm.NotifyCaught("Brann");
        Assert.AreEqual(RunState.Lost, gm.State);
        Assert.AreEqual(3, gm.LastResult.catches);
        Assert.IsFalse(gm.LastResult.escaped);
    }

    [UnityTest]
    public IEnumerator K7_Lockdown_SealsMainExit_DockStaysOpen()
    {
        var start = Track(new GameObject("Start")).transform;
        SpawnPlayer(Vector3.zero);
        var gm = SpawnGameManager(start);
        var main = Track(new GameObject("Main")).AddComponent<ExitZone>();
        main.transform.position = new Vector3(0, 0, 20); main.Setup(new Vector3(3, 3, 2), true);
        var dock = Track(new GameObject("Dock")).AddComponent<ExitZone>();
        dock.transform.position = new Vector3(20, 0, 0); dock.Setup(new Vector3(3, 3, 2), false);
        yield return null;
        GameEvents.RaiseRelicCollected(new RelicInfo("Test", 1000, 0, Vector3.zero));

        gm.OnHeatChanged(AlertLevel.Alarmed, AlertLevel.Lockdown);
        Assert.IsTrue(main.Locked); Assert.IsFalse(dock.Locked);
        Assert.AreEqual(20f, main.LockedFor, 0.1f);
        Assert.IsFalse(gm.TryExit(main), "main exit sealed");
        Assert.AreEqual(RunState.Playing, gm.State);
        Assert.IsTrue(gm.TryExit(dock), "loading dock open");
        Assert.AreEqual(RunState.Won, gm.State);
    }

    [UnityTest]
    public IEnumerator K7_Restart_ResetsRun_AndPauseStopsTime()
    {
        var start = Track(new GameObject("Start")).transform;
        var pc = SpawnPlayer(Vector3.zero);
        var gm = SpawnGameManager(start);
        yield return null;
        GameEvents.RaiseRelicCollected(new RelicInfo("Test", 1000, 0, Vector3.zero));
        gm.NotifyCaught("Ilse");
        gm.Pause();
        Assert.AreEqual(RunState.Paused, gm.State); Assert.AreEqual(0f, Time.timeScale);
        gm.Resume();
        Assert.AreEqual(RunState.Playing, gm.State); Assert.AreEqual(1f, Time.timeScale);
        gm.EndRun(false, "Test");
        gm.RestartRun();
        yield return null;
        Assert.AreEqual(RunState.Playing, gm.State);
        Assert.AreEqual(0, gm.Relics); Assert.AreEqual(0, gm.Catches);
        Assert.AreEqual(0, pc.GetComponent<PlayerCarry>().Carried.Count);
        Assert.Less(gm.Elapsed, 0.5f);
    }

    [UnityTest]
    public IEnumerator K7_DawnTimer_DawnPhaseThenRunLost()
    {
        var start = Track(new GameObject("Start")).transform;
        SpawnPlayer(Vector3.zero);
        var rc = Track(ScriptableObject.CreateInstance<RunConfig>());
        rc.runSeconds = 1.5f; rc.dawnWarningSeconds = 1f;
        var gm = SpawnGameManager(start, rc);
        bool dawn = false; GameEvents.DawnStarted += () => dawn = true;
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(dawn, "dawn phase starts in the last part of the night");
        Assert.Greater(DawnTimer.PlayerLightBonus, 0f, "shadows shrink");
        yield return Seconds(1.0f);   // unscaled: the rank screen sets timeScale to 0
        Assert.AreEqual(RunState.Lost, gm.State);
        Assert.AreEqual("Dawn broke", gm.LastResult.reason);
    }

    // ---------------- K8 difficulty ----------------

    [UnityTest]
    public IEnumerator K8_Difficulty_SwapsGuardConfig_Gadgets_HeatCooldown()
    {
        int saved = DifficultySelection.Index;
        var normal = Track(ScriptableObject.CreateInstance<GuardConfig>());
        var hard = Track(ScriptableObject.CreateInstance<GuardConfig>()); hard.chaseSpeed = 7.5f;
        normal.occluderMask = hard.occluderMask = 1;

        var heat = Track(new GameObject("Heat")).AddComponent<AlertDirector>();
        var guardGo = Track(new GameObject("Guard"));
        guardGo.SetActive(false);
        guardGo.AddComponent<UnityEngine.AI.NavMeshAgent>();
        var guard = guardGo.AddComponent<GuardBrain>();
        guard.Configure(normal, new Transform[0], "TestGuard");
        guardGo.SetActive(true);
        yield return null;
        Assert.AreSame(normal, guard.Config);

        var presets = new DifficultyPreset[3];
        for (int i = 0; i < 3; i++) presets[i] = Track(ScriptableObject.CreateInstance<DifficultyPreset>());
        presets[1].guardConfig = normal;
        presets[2].displayName = "Hard"; presets[2].guardConfig = hard; presets[2].coins = 2; presets[2].emps = 1; presets[2].heatCooldownSeconds = 70f;
        var applierGo = Track(new GameObject("Difficulty"));
        applierGo.SetActive(false);
        var applier = applierGo.AddComponent<DifficultyApplier>();
        applier.SetPresets(presets);
        applierGo.SetActive(true);

        applier.Apply(2);
        Assert.AreSame(hard, guard.Config, "GuardConfig swapped on the guard");
        Assert.AreEqual(70f, AIBridge.GetHeatCooldown(heat), 1e-3f);
        Assert.AreEqual(2, DifficultySelection.Index, "choice remembered");

        // GameManager gives the player the preset's gadgets
        var start = Track(new GameObject("Start")).transform;
        var pc = SpawnPlayer(new Vector3(5, 0, 5));
        var gmGo = Track(new GameObject("GM")); gmGo.SetActive(false);
        var gm = gmGo.AddComponent<GameManager>();
        gm.Setup(Track(ScriptableObject.CreateInstance<RunConfig>()), start, null, null, applier, false, false);
        gmGo.SetActive(true);
        yield return null;
        Assert.AreEqual(2, pc.GetComponent<PlayerGadgets>().Coins);
        Assert.AreEqual(1, pc.GetComponent<PlayerGadgets>().Emps);
        Assert.AreEqual("Hard", gm.DifficultyName);
        DifficultySelection.Index = saved;
    }
}
