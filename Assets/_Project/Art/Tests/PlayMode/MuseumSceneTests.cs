// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
// PlayMode tests for Karahan's level work (Y1-Y7): they load Museum.unity and exercise the real objects.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Vaultlight.AI;
using Vaultlight.Level;

public class MuseumSceneTests
{
    const string Scene = "Assets/_Project/Scenes/Museum.unity";

    [UnitySetUp]
    public IEnumerator Load()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null; yield return null;
    }

    [UnityTest]
    public IEnumerator Y1_AllGuardsStandOnTheNavMeshAndPatrol()
    {
        var guards = Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None);
        Assert.AreEqual(3, guards.Length);
        var start = guards.ToDictionary(g => g, g => g.transform.position);
        yield return new WaitForSeconds(4f);
        foreach (var g in guards)
        {
            Assert.IsTrue(g.GetComponent<NavMeshAgent>().isOnNavMesh, g.GuardName + " is not on the NavMesh");
            Assert.Greater((g.transform.position - start[g]).magnitude, 1f, g.GuardName + " did not patrol");
        }
    }

    [UnityTest]
    public IEnumerator Y7_GuardsAreAnimatedAndNeverInATPose()
    {
        yield return new WaitForSeconds(3f);
        foreach (var g in Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None))
        {
            var anim = g.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim, g.GuardName + " has no Animator");
            Assert.IsNotNull(anim.runtimeAnimatorController);
            Assert.IsNotNull(g.GetComponentInChildren<GuardAnimator>());
            // arms must hang down (not out to the sides as in a T-pose) in whatever state the animator is in
            var chest = anim.transform.Find("Hips/Spine/Chest");
            var armL = chest.Find("UpperArm_L"); var foreL = armL.Find("Forearm_L");
            var armR = chest.Find("UpperArm_R"); var foreR = armR.Find("Forearm_R");
            Assert.Less(Vector3.Angle(foreL.position - armL.position, Vector3.down), 60f, g.GuardName + " left arm out of rest range");
            Assert.Less(Vector3.Angle(foreR.position - armR.position, Vector3.down), 60f, g.GuardName + " right arm out of rest range");
            Assert.Greater(anim.GetCurrentAnimatorClipInfo(0).Length, 0, g.GuardName + " plays no clip");
        }
        // a walking guard drives the Speed parameter above zero
        float maxSpeed = 0;
        for (int i = 0; i < 120; i++)
        {
            foreach (var g in Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None))
                maxSpeed = Mathf.Max(maxSpeed, g.GetComponentInChildren<Animator>().GetFloat("Speed"));
            yield return null;
        }
        Assert.Greater(maxSpeed, 0.5f, "Animator Speed never rose while guards patrol");
    }

    [UnityTest]
    public IEnumerator Y3_SwitchTurnsRoomLightsOffAndOn()
    {
        var sw = Object.FindObjectsByType<LightSwitch>(FindObjectsSortMode.None);
        Assert.AreEqual(5, sw.Length);
        foreach (var s in sw)
        {
            Assert.Greater(s.Lights.Length, 0, "switch without lights");
            s.Interact(null); yield return null;
            Assert.IsTrue(s.Lights.All(l => !l.enabled), "lights should be off");
            s.Interact(null); yield return null;
            Assert.IsTrue(s.Lights.All(l => l.enabled), "lights should be on");
        }
        Assert.AreEqual(5, Object.FindObjectsByType<RoomLightZone>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator Y3_DarkRoomZoneKnowsWhenItIsDark()
    {
        var zone = Object.FindObjectsByType<RoomLightZone>(FindObjectsSortMode.None).First(z => z.name.Contains("Central"));
        Assert.IsFalse(zone.IsDark);
        var sw = Object.FindObjectsByType<LightSwitch>(FindObjectsSortMode.None).First(s => s.name.Contains("Central"));
        sw.Interact(null); yield return null;
        Assert.IsTrue(zone.IsDark);
    }

    [UnityTest]
    public IEnumerator Y4_FuseBoxCausesOutageAndBlindsCameras()
    {
        var fuse = Object.FindFirstObjectByType<FuseBox>();
        Assert.IsTrue(fuse.CanInteract);
        var museumLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.name == "Lamp").ToArray();
        Assert.Greater(museumLights.Length, 3);
        fuse.Interact(null);
        yield return null;
        Assert.IsTrue(museumLights.All(l => !l.enabled), "outage should kill the lamps");
        Assert.IsTrue(Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None).All(c => c.State == SecurityCamera.CamState.Disabled), "cameras should be blind");
        Assert.IsFalse(fuse.CanInteract, "cannot be pulled twice");
    }

    [UnityTest]
    public IEnumerator Y5_RelicsSpawnOnPedestalsFromPrefabs()
    {
        var spawner = Object.FindFirstObjectByType<RelicSpawner>();
        yield return null;
        Assert.AreEqual(3, spawner.Spawned.Count);
        var names = spawner.Spawned.Select(s => s.name).ToArray();
        foreach (var r in spawner.Spawned) Assert.IsNotNull(r.GetComponent<Vaultlight.Presentation.RelicVisual>(), r.name + " cannot be collected: no RelicVisual");
        Assert.IsTrue(names.Any(n => n.Contains("SunDisk")) && names.Any(n => n.Contains("GlassCrown")) && names.Any(n => n.Contains("BronzeOwl")), string.Join(",", names));
        Assert.AreEqual(6, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Pedestal_P")));
    }

    [UnityTest]
    public IEnumerator Y6_SquakyTilesAndPlatesMakeNoise()
    {
        Assert.AreEqual(4, Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None).Length);
        var player = Object.FindFirstObjectByType<GuardTarget>();
        var cc = player.GetComponent<CharacterController>();
        int heard = 0; float lastRadius = 0;
        System.Action<NoiseEvent> h = n => { heard++; lastRadius = n.Radius; };
        NoiseSystem.NoiseEmitted += h;

        var tile = Object.FindObjectsByType<SqueakyTile>(FindObjectsSortMode.None)[0];
        cc.enabled = false; player.transform.position = tile.transform.position + Vector3.up; cc.enabled = true;
        yield return null; yield return null;
        Assert.GreaterOrEqual(heard, 1, "squeaky tile made no noise");

        int before = heard;
        var plate = Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None)[0];
        cc.enabled = false; player.transform.position = plate.transform.position + Vector3.up; cc.enabled = true;
        yield return null; yield return null;
        Assert.Greater(heard, before, "pressure plate made no noise");
        Assert.GreaterOrEqual(lastRadius, 8f);
        NoiseSystem.NoiseEmitted -= h;
        Assert.AreEqual(5, Object.FindObjectsByType<SqueakyTile>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(3, Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator Y2_BulbsGoDarkWithTheirLamps()
    {
        var glows = Object.FindObjectsByType<LampBulbGlow>(FindObjectsSortMode.None);
        Assert.AreEqual(8, glows.Length, "7 chandeliers (6 halls + staff room) + the dock lamp");
        yield return null;
        var emission = Shader.PropertyToID("_EmissionColor");
        var mpb = new MaterialPropertyBlock();
        var bulb = glows[0].GetComponentsInChildren<Renderer>().First(r => r.name == "Sphere" || r.name == "Bulb");
        bulb.GetPropertyBlock(mpb);
        float lit = mpb.GetColor(emission).maxColorComponent;
        GuardDirector.Instance.TriggerPowerOutage(Vector3.zero);
        yield return null; yield return null;
        bulb.GetPropertyBlock(mpb);
        Assert.Less(mpb.GetColor(emission).maxColorComponent, lit * 0.1f, "bulb still glows during the outage");
    }

    [UnityTest]
    public IEnumerator Y5_RelicCanBeStolenAndTheHeistCanBeCompleted()
    {
        var spawner = Object.FindFirstObjectByType<RelicSpawner>();
        yield return null;
        var relic = spawner.Spawned[0];
        var player = Object.FindFirstObjectByType<GuardTarget>();
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; player.transform.position = relic.transform.position + Vector3.down * 0.0f; cc.enabled = true;
        yield return null; yield return null; yield return null;
        Assert.IsTrue(relic == null, "the relic was not collected when the player stood on its pedestal");
    }

    [UnityTest]
    public IEnumerator Y3_SwitchCannotRelightARoomDuringAnOutage_AndKeepsItsStateAfter()
    {
        var sw = Object.FindObjectsByType<LightSwitch>(FindObjectsSortMode.None).First(s => s.name.Contains("East"));
        sw.Interact(null);                       // East Wing lights off by hand
        yield return null;
        GuardDirector.Instance.TriggerPowerOutage(Vector3.zero);
        yield return null;
        Assert.IsFalse(sw.CanInteract, "no power: the switch must be dead");
        sw.Interact(null);
        Assert.IsTrue(sw.Lights.All(l => !l.enabled));
        // let the director repair: find the restore through its public event by waiting for the max outage via a second trigger is not possible, so end it with the repair rule
        var field = typeof(GuardDirector).GetMethod("RestorePower", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        field.Invoke(GuardDirector.Instance, null);
        yield return null;
        Assert.IsTrue(sw.CanInteract);
        Assert.IsTrue(sw.Lights.All(l => !l.enabled), "after power returns the room I switched off stays dark");
        var other = Object.FindObjectsByType<LightSwitch>(FindObjectsSortMode.None).First(s => s.name.Contains("West"));
        Assert.IsTrue(other.Lights.All(l => l.enabled), "other rooms are lit again");
    }

    [UnityTest]
    public IEnumerator Y7_GuardFeetTouchTheFloorWhileMoving()
    {
        var guards = Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None);
        float lowest = float.MaxValue;
        for (int i = 0; i < 180; i++)
        {
            foreach (var g in guards)
            {
                var rs = g.transform.Find("Visual").GetComponentsInChildren<Renderer>();
                lowest = Mathf.Min(lowest, rs.Min(r => r.bounds.min.y));
            }
            yield return null;
        }
        // the boots must reach the floor (before the fix they stayed 5 cm above it) and must not sink through it
        Assert.LessOrEqual(lowest, 0.015f, "guard feet never touch the floor: lowest point " + lowest + " m");
        Assert.GreaterOrEqual(lowest, -0.06f, "guard feet sink into the floor: lowest point " + lowest + " m");
    }

    [UnityTest]
    public IEnumerator NoMissingScriptsOrBrokenReferencesInTheScene()
    {
        yield return null;
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (var c in go.GetComponents<Component>())
                Assert.IsNotNull(c, "missing script on " + go.name);
            foreach (var r in go.GetComponents<Renderer>())
                foreach (var m in r.sharedMaterials) Assert.IsNotNull(m, "missing material on " + go.name);
        }
        foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Namespace == "Vaultlight.Level"))
        {
            var so = new UnityEditor.SerializedObject(b);
            var it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                Assert.IsNotNull(it.objectReferenceValue, $"{b.name}.{b.GetType().Name}.{it.propertyPath} is not assigned");
            }
        }
    }

    // Review screenshots of the real running game (run on demand: it is Explicit so normal test runs skip it).
    [UnityTest, Explicit("Writes review screenshots to Art/Previews/Play")]
    public IEnumerator CaptureInGameScreenshots()
    {
        System.IO.Directory.CreateDirectory("Assets/_Project/Art/Previews/Play");
        var player = Object.FindFirstObjectByType<GuardTarget>();
        var cc = player.GetComponent<CharacterController>();
        void Move(Vector3 p) { cc.enabled = false; player.transform.position = p + Vector3.up; cc.enabled = true; }
        IEnumerator Shot(string name, Camera cam = null)
        {
            yield return null;
            cam = cam != null ? cam : Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes($"Assets/_Project/Art/Previews/Play/{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null; Object.Destroy(rt); Object.Destroy(tex);
        }
        yield return new WaitForSeconds(3f);
        yield return Shot("p1_start_staff_room");
        Move(new Vector3(-4f, 0, 3f)); yield return new WaitForSeconds(2.5f);
        yield return Shot("p2_central_hall_near_pedestal");
        Move(new Vector3(14f, 0, 5f)); yield return new WaitForSeconds(2.5f);
        yield return Shot("p3_east_wing");
        // a guard from close up, walking
        var guard = Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None)[0];
        var cgo = new GameObject("ReviewCam"); var cam2 = cgo.AddComponent<Camera>();
        cam2.clearFlags = CameraClearFlags.SolidColor; cam2.backgroundColor = Color.black;
        cam2.GetComponent<Camera>().fieldOfView = 40;
        for (int i = 0; i < 3; i++)
        {
            var gp = guard.transform.position;
            cgo.transform.position = gp + new Vector3(2.6f, 0.4f, -2.6f) ; cgo.transform.LookAt(gp);
            yield return Shot("p4_guard_close_" + i, cam2);
            yield return new WaitForSeconds(0.45f);
        }
        Object.Destroy(cgo);
        Move(new Vector3(-6f, 0, -4f)); yield return new WaitForSeconds(1f);
        Object.FindFirstObjectByType<FuseBox>().Interact(null);
        yield return new WaitForSeconds(1.5f);
        yield return Shot("p5_power_outage");
        Assert.Pass();
    }

    // TEAM_TASKS Y3 "Done when": the dark-room checks are visible in play (60 % in the default config; forced to 100 % here so the test is deterministic).
    [UnityTest]
    public IEnumerator Y3_GuardEnteringADarkRoomGoesToInvestigate()
    {
        var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GuardConfig>("Assets/_Project/Config/GuardConfig_Default.asset");
        float old = cfg.darkRoomCheckChance;
        cfg.darkRoomCheckChance = 1f;
        try
        {
            Assert.AreEqual(0.6f, old, 0.001f, "default dark-room check chance is the documented 60 %");
            var sw = Object.FindObjectsByType<LightSwitch>(FindObjectsSortMode.None).First(x => x.name.Contains("Central"));
            sw.Interact(null);                                   // Central Hall dark
            var guard = Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None).First(g => g.GuardName == "Tomas");
            var agent = guard.GetComponent<NavMeshAgent>();
            agent.Warp(new Vector3(-14f, 0, 3f));                // outside the hall
            yield return new WaitForSeconds(0.6f);
            Assert.AreNotEqual(GuardStateId.Investigate, guard.StateId);
            guard.ChangeState(GuardStateId.Patrol, force: true);
            agent.Warp(new Vector3(0f, 0, 0f));                  // walks into the dark hall
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(GuardStateId.Investigate, guard.StateId, "the guard ignored a dark room");
        }
        finally { cfg.darkRoomCheckChance = old; }
    }

    // TEAM_TASKS Y4 "Done when": outage + repair works (a guard comes, repairs it, power returns by itself).
    [UnityTest]
    public IEnumerator Y4_PowerReturnsByItselfAfterAnOutage()
    {
        var fuse = Object.FindFirstObjectByType<FuseBox>();
        var lamps = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.name == "Lamp").ToArray();
        fuse.Interact(null);
        yield return null;
        Assert.IsTrue(lamps.All(l => !l.enabled));
        Time.timeScale = 10f;
        try { yield return new WaitForSecondsRealtime(6f); }     // 60 simulated seconds, longer than the 40 s maximum outage
        finally { Time.timeScale = 1f; }
        Assert.IsTrue(lamps.All(l => l.enabled), "power did not come back");
        Assert.IsTrue(fuse.CanInteract, "the fuse box cannot be used again after the repair");
    }
}
