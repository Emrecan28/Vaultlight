// AI-assisted: Claude, 2026-12-11/13; reviewed by Emrecan Garip
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;
using Vaultlight.Presentation;
using L = Vaultlight.AI.EditorTools.VaultlightLook;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Menu: Vaultlight > Build Guard Test Scene.
    /// Builds a dressed, lit, playable night museum (40×30 m, 3 wings, GDD §7 map) with URP post-processing,
    /// iso camera, vision cones, noise rings, stealth feedback, relics, exit and a full demo run.
    /// Readability first (Clint Hocking's warning): dark tops on walls, clear light pools, cold shadows.
    /// </summary>
    public static class GuardTestSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Test_Emrecan.unity";
        const string ConfigPath = "Assets/_Project/Config/GuardConfig_Default.asset";
        const float WallH = 2.6f, WallT = 0.3f;

        static readonly List<Light> s_lamps = new List<Light>();
        static Material mPlaster, mWallTop, mWood, mBrass, mMarble, mParquet, mCarpet, mConcrete, mStone, mGlass, mDark, mFabric, mPlant, mHazard;
        static int s_occ;

        [MenuItem("Vaultlight/Build Guard Test Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            s_occ = EnsureLayer("Occluders");
            var profile = L.EnsurePipeline();
            Materials();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load AFTER NewScene: NewScene unloads unused assets, which nulls a config loaded before it.
            var cfg = EnsureConfig(s_occ);
            s_lamps.Clear();

            // ---------- atmosphere ----------
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.13f, 0.16f, 0.27f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.08f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.05f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.08f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.skybox = null;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional; moon.intensity = 0.35f; moon.color = new Color(0.5f, 0.62f, 1f);
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(58f, -35f, 0f);

            var vol = new GameObject("PostProcess").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;

            // ---------- architecture ----------
            var level = new GameObject("Level").transform;
            Box(level, "Ground", new Vector3(0, -0.17f, 0), new Vector3(48, 0.3f, 38), mStone, false);
            FloorZone(level, "Floor_West", new Vector3(-14, 0, 3.5f), new Vector2(12, 23), mParquet, new Vector2(3, 6));
            FloorZone(level, "Floor_StaffRoom", new Vector3(-14, 0, -11.5f), new Vector2(12, 7), mConcrete, new Vector2(3, 2));
            FloorZone(level, "Floor_Central", new Vector3(0, 0, 0), new Vector2(16, 30), mMarble, new Vector2(4, 7.5f));
            FloorZone(level, "Floor_East", new Vector3(14, 0, -2.5f), new Vector2(12, 25), mParquet, new Vector2(3, 6));
            FloorZone(level, "Floor_Dock", new Vector3(14, 0, 12.5f), new Vector2(12, 5), mConcrete, new Vector2(3, 1.5f));
            Decal(level, "Carpet_Runner", new Vector3(0, 0.015f, -2f), new Vector2(3f, 20f), mCarpet);

            // Outer walls
            Wall(level, new Vector3(0, 0, 15), new Vector3(40, 0, 0));
            Wall(level, new Vector3(0, 0, -15), new Vector3(40, 0, 0));
            Wall(level, new Vector3(-20, 0, 0), new Vector3(0, 0, 30));
            Wall(level, new Vector3(20, 0, 0), new Vector3(0, 0, 30));
            // Wing dividers (two doors each)
            foreach (float x in new[] { -8f, 8f })
            {
                Wall(level, new Vector3(x, 0, -11.5f), new Vector3(0, 0, 7));
                Wall(level, new Vector3(x, 0, 2f), new Vector3(0, 0, 14));
                Wall(level, new Vector3(x, 0, 13.5f), new Vector3(0, 0, 3));
            }
            Wall(level, new Vector3(-16.5f, 0, -8), new Vector3(7, 0, 0));
            Wall(level, new Vector3(-16.5f, 0, 3), new Vector3(7, 0, 0));
            Wall(level, new Vector3(-9.5f, 0, 3), new Vector3(3, 0, 0));
            Wall(level, new Vector3(-4f, 0, 10), new Vector3(8, 0, 0));
            Wall(level, new Vector3(5.5f, 0, 10), new Vector3(5, 0, 0));
            Wall(level, new Vector3(11.5f, 0, -2), new Vector3(7, 0, 0));
            Wall(level, new Vector3(18.5f, 0, -2), new Vector3(3, 0, 0));
            Wall(level, new Vector3(11.5f, 0, 10), new Vector3(7, 0, 0));

            // ---------- dressing (before the NavMesh bake so props are obstacles) ----------
            var props = new GameObject("Props").transform;
            props.SetParent(level);
            foreach (var p in new[] { new Vector3(-6.6f, 0, 7.5f), new Vector3(6.6f, 0, 7.5f), new Vector3(-6.6f, 0, -1), new Vector3(6.6f, 0, -1), new Vector3(-6.6f, 0, -9), new Vector3(6.6f, 0, -9) })
                Column(props, p);
            Bench(props, new Vector3(0, 0, 2.5f), 90f);
            Bench(props, new Vector3(0, 0, -6f), 90f);
            RopeBarrier(props, new Vector3(-4, 0, 5), 1.7f);
            foreach (var (pos, yaw) in new[] { (new Vector3(-18.8f, 0, 6), 90f), (new Vector3(-18.8f, 0, 11), 90f), (new Vector3(-12, 0, 13.8f), 0f),
                                                (new Vector3(18.8f, 0, 3), -90f), (new Vector3(18.8f, 0, -6), -90f), (new Vector3(12.5f, 0, -13.8f), 0f),
                                                (new Vector3(-18.8f, 0, -2), 90f) })
                DisplayCase(props, pos, yaw);
            // Paintings with picture lights: deliberate light pools along the walls
            int seed = 0;
            foreach (var (pos, yaw) in new[] { (new Vector3(-14, 1.55f, 14.8f), 180f), (new Vector3(-17, 1.55f, 14.8f), 180f), (new Vector3(-19.8f, 1.55f, -1), 90f),
                                                (new Vector3(3, 1.55f, -14.8f), 0f), (new Vector3(-3, 1.55f, -14.8f), 0f), (new Vector3(19.8f, 1.55f, 0), -90f),
                                                (new Vector3(14, 1.55f, -14.8f), 0f), (new Vector3(-7.8f, 1.55f, 5), 90f), (new Vector3(7.8f, 1.55f, 3), -90f),
                                                (new Vector3(-10.5f, 1.55f, 3.2f), 0f) })
                Painting(props, pos, yaw, seed++);
            foreach (var p in new[] { new Vector3(-19, 0, 14), new Vector3(-9, 0, 14), new Vector3(7.2f, 0, -14.2f), new Vector3(-7.2f, 0, -14.2f), new Vector3(19, 0, -14), new Vector3(9, 0, 4) })
                Plant(props, p);
            StaffRoom(props);
            Storage(props);
            LoadingDock(props);

            var surface = level.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();

            // ---------- lighting: warm pools, dark gaps ----------
            Lamp(level, new Vector3(-14, 2.3f, 8)); Lamp(level, new Vector3(-12, 2.3f, -3));
            Lamp(level, new Vector3(0, 2.3f, 4)); Lamp(level, new Vector3(2, 2.3f, -9));
            Lamp(level, new Vector3(14, 2.3f, 4)); Lamp(level, new Vector3(15, 2.3f, -9));
            Lamp(level, new Vector3(-11.2f, 2.3f, -13f), new Color(1f, 0.97f, 0.9f), 1.4f);
            MoonWindow(level, new Vector3(-19.7f, 0, 0), 90f);
            MoonWindow(level, new Vector3(19.7f, 0, -10), -90f);
            MoonWindow(level, new Vector3(-2, 0, 14.7f), 180f);

            // ---------- security ----------
            Cam(level, new Vector3(-0.5f, 2.5f, -14.6f), 0f);
            Cam(level, new Vector3(19.6f, 2.5f, 3f), -90f);
            Cam(level, new Vector3(-19.6f, 2.5f, 12f), 90f);

            // ---------- systems ----------
            var directors = new GameObject("Directors");
            directors.AddComponent<AlertDirector>();
            directors.AddComponent<AdaptiveDifficulty>();
            directors.AddComponent<AIDebugOverlay>();
            var gd = directors.AddComponent<GuardDirector>();
            directors.AddComponent<NoiseRingFX>();
            new GameObject("LLMDispatcher").AddComponent<LLMDispatcher>();
            new GameObject("GuardDebugHUD").AddComponent<GuardDebugHUD>();
            var staff = new GameObject("StaffRoom").transform;
            staff.position = new Vector3(-16, 0, -12);
            var fuse = Box(null, "FuseBox", new Vector3(6.5f, 1.2f, 9.75f), new Vector3(0.7f, 0.9f, 0.2f), L.Lit("Fuse", new Color(0.8f, 0.45f, 0.1f), 0.5f, 0.6f), true);
            AddLight(fuse.transform, new Vector3(0, 0, -0.6f), LightType.Point, 2f, 1.2f, new Color(1f, 0.5f, 0.1f));
            var gso = new SerializedObject(gd);
            gso.FindProperty("_staffRoom").objectReferenceValue = staff;
            var la = gso.FindProperty("_museumLights");
            la.arraySize = s_lamps.Count;
            for (int i = 0; i < s_lamps.Count; i++) la.GetArrayElementAtIndex(i).objectReferenceValue = s_lamps[i];
            gso.ApplyModifiedPropertiesWithoutUndo();

            // ---------- guards (GDD §6 personalities) ----------
            var guards = new GameObject("Guards").transform;
            Guard(guards, cfg, "Ilse", new Color(1f, .45f, .2f), 1.2f, 0.6f, false,
                new[] { new Vector3(-17, 0, 12), new Vector3(-11, 0, 12), new Vector3(-11, 0, 0), new Vector3(-17, 0, 0) });
            Guard(guards, cfg, "Tomas", new Color(.2f, .8f, .6f), 1.0f, 1.0f, true,
                new[] { new Vector3(-5, 0, 7), new Vector3(5, 0, 7), new Vector3(5, 0, -12), new Vector3(-5, 0, -12) });
            Guard(guards, cfg, "Brann", new Color(.3f, .5f, 1f), 0.8f, 1.5f, false,
                new[] { new Vector3(11, 0, 7), new Vector3(17, 0, 7), new Vector3(17, 0, -12), new Vector3(11, 0, -12) });

            // ---------- relics ----------
            var start = new GameObject("PlayerStart").transform;
            start.position = new Vector3(-16.8f, 0, -13.4f); // dark corner of the staff room
            Pedestals(props, start);

            // ---------- player ----------
            var player = new GameObject("Player");
            player.transform.position = start.position + Vector3.up;
            var cc = player.AddComponent<CharacterController>(); cc.radius = 0.35f; cc.height = 1.8f; cc.center = new Vector3(0, -0.1f, 0);
            player.AddComponent<GuardTarget>();
            var sampler = new SerializedObject(player.AddComponent<SimpleLightSampler>());
            sampler.FindProperty("_occluders").intValue = 1 << s_occ;
            sampler.ApplyModifiedPropertiesWithoutUndo();
            player.AddComponent<DebugPlayerMover>();
            var visor = PlayerVisual(player.transform);
            player.AddComponent<CharacterBob>().Setup(player.transform.Find("Visual"));

            // ---------- camera ----------
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camRot = Quaternion.Euler(52f, 45f, 0f); // same framing as IsoCameraRig, so the edit-mode Game view is right too
            camGo.transform.SetPositionAndRotation(player.transform.position - camRot * Vector3.forward * 24f, camRot);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.02f, 0.04f);
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<IsoCameraRig>().target = player.transform;

            var fb = new GameObject("StealthFeedback").AddComponent<StealthFeedback>();
            fb.Setup(player.GetComponent<GuardTarget>(), new[] { visor }, vol);

            var loop = new GameObject("GameManager").AddComponent<HeistGameManager>();
            loop.playerStart = start;
            var exit = new GameObject("ExitZone").transform;
            exit.position = new Vector3(14, 0, 12.6f);
            loop.exitZone = exit;
            loop.exitSize = new Vector3(5f, 3f, 3.6f);

            // ---------- UI + audio (Nebil: HUD, guard widgets, subtitles, menus, rank screen, music, SFX) ----------
            new GameObject("VaultlightUI").AddComponent<Vaultlight.UI.VaultlightUI>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            // Build Settings are owned by WindowsBuild (Museum.unity ships); the test scene is not added.
            Debug.Log($"[Vaultlight] Built {ScenePath}. Press Play.");
        }

        // ======================= materials =======================

        static void Materials()
        {
            mPlaster = L.Lit("Plaster", Color.white, 0.15f, 0f, L.Plaster(), new Vector2(2, 1));
            mWallTop = L.Lit("WallTop", new Color(0.07f, 0.07f, 0.09f), 0.1f);
            mWood = L.Lit("DarkWood", new Color(0.22f, 0.12f, 0.06f), 0.45f);
            mBrass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            mMarble = L.Lit("Marble", Color.white, 0.75f, 0f, L.Marble());
            mParquet = L.Lit("Parquet", Color.white, 0.55f, 0f, L.Parquet());
            mCarpet = L.Lit("Carpet", Color.white, 0.05f, 0f, L.Carpet());
            mConcrete = L.Lit("Concrete", Color.white, 0.2f, 0f, L.Concrete());
            mStone = L.Lit("Stone", new Color(0.12f, 0.12f, 0.14f), 0.2f);
            mGlass = L.Glass();
            mDark = L.Lit("DarkMetal", new Color(0.08f, 0.08f, 0.1f), 0.6f, 0.8f);
            mFabric = L.Lit("Fabric", new Color(0.18f, 0.2f, 0.28f), 0.1f);
            mPlant = L.Lit("Plant", new Color(0.12f, 0.3f, 0.14f), 0.25f);
            mHazard = L.Lit("Hazard", Color.white, 0.3f, 0f, L.Hazard(), new Vector2(4, 1));
        }

        // ======================= primitives =======================

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider, float yaw = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            if (parent) g.transform.SetParent(parent);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.isStatic = true;
            return g;
        }

        static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            g.transform.SetParent(parent);
            g.transform.position = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.isStatic = true;
            return g;
        }

        static void FloorZone(Transform parent, string name, Vector3 center, Vector2 size, Material m, Vector2 tiling)
        {
            var g = Box(parent, name, center + Vector3.down * 0.05f, new Vector3(size.x, 0.1f, size.y), m, true);
            string path = $"Assets/_Project/Art/Generated/M_{name}.mat";
            var inst = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (inst == null) { inst = new Material(m); AssetDatabase.CreateAsset(inst, path); }
            else inst.CopyPropertiesFromMaterial(m);
            inst.SetTextureScale("_BaseMap", tiling); // per-zone tiling
            EditorUtility.SetDirty(inst);
            g.GetComponent<Renderer>().sharedMaterial = inst;
        }

        static void Decal(Transform parent, string name, Vector3 pos, Vector2 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.name = name;
            g.transform.SetParent(parent);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(90, 0, 0);
            g.transform.localScale = new Vector3(size.x, size.y, 1);
            g.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(g.GetComponent<Collider>());
        }

        static void Wall(Transform parent, Vector3 center, Vector3 span)
        {
            Vector3 size = new Vector3(Mathf.Max(span.x, WallT), WallH, Mathf.Max(span.z, WallT));
            var w = Box(parent, "Wall", center + Vector3.up * WallH * 0.5f, size, mPlaster, true);
            w.layer = s_occ;
            // dark cap reads as "solid wall" from above; brass trim + wood skirting add scale
            Box(parent, "WallCap", center + Vector3.up * (WallH + 0.02f), new Vector3(size.x + 0.02f, 0.05f, size.z + 0.02f), mWallTop, false);
            Box(parent, "Skirting", center + Vector3.up * 0.12f, new Vector3(size.x + 0.04f, 0.24f, size.z + 0.04f), mWood, false);
            Box(parent, "Trim", center + Vector3.up * (WallH - 0.15f), new Vector3(size.x + 0.04f, 0.06f, size.z + 0.04f), mBrass, false);
        }

        static void Column(Transform p, Vector3 pos)
        {
            Cyl(p, "Column", pos + Vector3.up * 1.3f, new Vector3(0.6f, 1.3f, 0.6f), mMarble, true);
            Box(p, "ColumnBase", pos + Vector3.up * 0.15f, new Vector3(0.85f, 0.3f, 0.85f), mMarble, false);
            Box(p, "ColumnCap", pos + Vector3.up * 2.5f, new Vector3(0.85f, 0.2f, 0.85f), mBrass, false);
        }

        static void Bench(Transform p, Vector3 pos, float yaw)
        {
            Box(p, "Bench", pos + Vector3.up * 0.42f, new Vector3(2.2f, 0.12f, 0.6f), mFabric, true, yaw);
            Box(p, "BenchLegs", pos + Vector3.up * 0.18f, new Vector3(2.0f, 0.36f, 0.45f), mWood, false, yaw);
        }

        static void RopeBarrier(Transform p, Vector3 c, float r)
        {
            var rope = L.Lit("Rope", new Color(0.55f, 0.05f, 0.08f), 0.2f);
            Vector3[] pts = { c + new Vector3(-r, 0, -r), c + new Vector3(r, 0, -r), c + new Vector3(r, 0, r), c + new Vector3(-r, 0, r) };
            for (int i = 0; i < 4; i++)
            {
                Cyl(p, "Post", pts[i] + Vector3.up * 0.5f, new Vector3(0.08f, 0.5f, 0.08f), mBrass, true);
                Vector3 a = pts[i], b = pts[(i + 1) % 4];
                if (i == 3) continue; // open side = the way in
                var mid = (a + b) * 0.5f + Vector3.up * 0.82f;
                var g = Box(p, "Rope", mid, new Vector3(0.05f, 0.05f, Vector3.Distance(a, b)), rope, false);
                g.transform.rotation = Quaternion.LookRotation(b - a);
            }
        }

        static void DisplayCase(Transform p, Vector3 pos, float yaw)
        {
            var root = new GameObject("DisplayCase").transform;
            root.SetParent(p); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            var b = Box(root, "Base", pos + Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 0.7f), mWood, true, yaw);
            var g = Box(root, "Glass", pos + Vector3.up * 1.25f, new Vector3(1.5f, 0.7f, 0.6f), mGlass, false, yaw);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var art = L.Lit("Artifact", new Color(0.7f, 0.55f, 0.35f), 0.6f, 0.4f, null, null, new Color(0.25f, 0.18f, 0.08f));
            var v = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(v.GetComponent<Collider>());
            v.transform.SetParent(root); v.transform.position = pos + Vector3.up * 1.18f; v.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            v.GetComponent<Renderer>().sharedMaterial = art;
            AddLight(root, root.InverseTransformPoint(pos + Vector3.up * 1.5f), LightType.Point, 1.2f, 1.6f, new Color(1f, 0.85f, 0.6f));
        }

        static void Painting(Transform p, Vector3 pos, float yaw, int seed)
        {
            var root = new GameObject("Painting").transform;
            root.SetParent(p); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            bool tall = seed % 3 == 0;
            Vector2 sz = tall ? new Vector2(1.0f, 1.3f) : new Vector2(1.6f, 1.0f);
            var frame = Box(root, "Frame", pos, new Vector3(sz.x + 0.16f, sz.y + 0.16f, 0.06f), mBrass, false, yaw);
            var canvasMat = L.Lit("Painting" + seed, Color.white, 0.25f, 0f, L.Painting(seed), null, new Color(0.08f, 0.07f, 0.06f));
            var c = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(root);
            c.transform.position = pos + root.forward * 0.035f;
            c.transform.rotation = Quaternion.LookRotation(-root.forward);
            c.transform.localScale = new Vector3(sz.x, sz.y, 1);
            c.GetComponent<Renderer>().sharedMaterial = canvasMat;
            // picture light
            var l = new GameObject("PictureLight").AddComponent<Light>();
            l.transform.SetParent(root);
            l.transform.position = pos + root.forward * 0.9f + Vector3.up * 0.9f;
            l.transform.rotation = Quaternion.LookRotation((pos - l.transform.position).normalized + Vector3.down * 0.6f);
            l.type = LightType.Spot; l.range = 4.5f; l.spotAngle = 75f; l.intensity = 2.4f; l.color = new Color(1f, 0.88f, 0.68f);
            l.shadows = LightShadows.None; // shadow budget goes to lamps + flashlights
            s_lamps.Add(l);
        }

        static void Plant(Transform p, Vector3 pos)
        {
            Cyl(p, "Pot", pos + Vector3.up * 0.3f, new Vector3(0.55f, 0.3f, 0.55f), mDark, true);
            for (int i = 0; i < 3; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.transform.SetParent(p);
                s.transform.position = pos + new Vector3(Mathf.Sin(i * 2.1f) * 0.15f, 0.8f + i * 0.18f, Mathf.Cos(i * 2.1f) * 0.15f);
                s.transform.localScale = Vector3.one * (0.7f - i * 0.15f);
                s.GetComponent<Renderer>().sharedMaterial = mPlant;
            }
        }

        static void StaffRoom(Transform p)
        {
            Box(p, "Table", new Vector3(-13, 0.75f, -12), new Vector3(2.2f, 0.08f, 1.1f), mWood, true);
            Box(p, "TableLegs", new Vector3(-13, 0.37f, -12), new Vector3(2.0f, 0.74f, 0.9f), mDark, false);
            Box(p, "Lockers", new Vector3(-19.4f, 1f, -11), new Vector3(0.6f, 2f, 3f), L.Lit("Lockers", new Color(0.3f, 0.36f, 0.42f), 0.5f, 0.7f), true);
            var cm = Box(p, "CoffeeMachine", new Vector3(-10.5f, 0.9f, -14.5f), new Vector3(0.6f, 1.8f, 0.5f), mDark, true);
            AddLight(cm.transform, new Vector3(0, 0.1f, -0.7f), LightType.Point, 0.9f, 1.2f, new Color(1f, 0.25f, 0.2f));
        }

        static void Storage(Transform p)
        {
            var crate = L.Lit("Crate", new Color(0.45f, 0.32f, 0.18f), 0.25f);
            Vector3[] c = { new(-6.5f, 0, 13.5f), new(-5.3f, 0, 13.6f), new(-6.4f, 1.1f, 13.5f), new(2.5f, 0, 13.2f), new(3.6f, 0, 13.8f) };
            foreach (var v in c) Box(p, "Crate", v + Vector3.up * 0.5f, Vector3.one * 1.0f, crate, true, Random.Range(-15f, 15f));
            Box(p, "Shelf", new Vector3(0, 1.1f, 14.5f), new Vector3(4f, 2.2f, 0.6f), mDark, true);
        }

        static void LoadingDock(Transform p)
        {
            Decal(p, "HazardStripe", new Vector3(14, 0.016f, 10.6f), new Vector2(11.5f, 0.5f), mHazard);
            var door = Box(p, "GarageDoor", new Vector3(14, 1.3f, 14.8f), new Vector3(5f, 2.6f, 0.15f), L.Lit("GarageDoor", new Color(0.35f, 0.37f, 0.4f), 0.5f, 0.6f), false);
            var exitMat = L.Lit("ExitSign", new Color(0.1f, 1f, 0.4f), 0.5f, 0f, null, null, new Color(0.2f, 3.5f, 0.8f));
            Box(p, "ExitSign", new Vector3(14, 2.45f, 14.6f), new Vector3(1.2f, 0.35f, 0.08f), exitMat, false);
            AddLight(door.transform, new Vector3(0, 0.5f, -6f), LightType.Point, 1.6f, 4f, new Color(0.3f, 1f, 0.5f));
            var crate = L.Lit("Crate", new Color(0.45f, 0.32f, 0.18f), 0.25f);
            Box(p, "Crate", new Vector3(9.3f, 0.5f, 13.8f), Vector3.one, crate, true, 10f);
            Box(p, "Crate", new Vector3(18.6f, 0.5f, 11.4f), Vector3.one, crate, true, -8f);
            var exitPad = L.Lit("ExitPad", new Color(0.1f, 0.8f, 0.3f, 1f), 0.2f, 0f, null, null, new Color(0.05f, 0.6f, 0.2f));
            Decal(p, "ExitPad", new Vector3(14, 0.02f, 12.6f), new Vector2(4.6f, 3.2f), exitPad);
        }

        static Light AddLight(Transform parent, Vector3 local, LightType t, float intensity, float range, Color c)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = local;
            l.type = t; l.intensity = intensity; l.range = range; l.color = c;
            return l;
        }

        static void Lamp(Transform parent, Vector3 pos, Color? color = null, float intensity = 2.8f)
        {
            var bulbMat = L.Lit("Bulb", Color.white, 0.5f, 0f, null, null, new Color(4f, 3.2f, 2f));
            var root = new GameObject("Chandelier").transform;
            root.SetParent(parent); root.position = pos;
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(root, false); b.transform.localScale = Vector3.one * 0.3f;
            b.GetComponent<Renderer>().sharedMaterial = bulbMat;
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(root, false); ring.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
            ring.GetComponent<Renderer>().sharedMaterial = mBrass;
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = Vector3.down * 0.2f;
            l.type = LightType.Point; l.range = 7.5f; l.intensity = intensity;
            l.color = color ?? new Color(1f, 0.8f, 0.52f);
            l.shadows = LightShadows.None; // shadow budget goes to the guards' flashlights (the readable ones)
            s_lamps.Add(l);
        }

        static void MoonWindow(Transform parent, Vector3 wallPos, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var winMat = L.Lit("Window", new Color(0.4f, 0.55f, 0.9f), 0.9f, 0f, null, null, new Color(0.35f, 0.5f, 1.1f));
            var w = Box(parent, "Window", wallPos + Vector3.up * 1.6f + rot * Vector3.forward * 0.17f, new Vector3(2.2f, 1.6f, 0.04f), winMat, false, yaw);
            w.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var l = new GameObject("MoonBeam").AddComponent<Light>();
            l.transform.SetParent(parent);
            l.transform.position = wallPos + Vector3.up * 2.4f + rot * Vector3.forward * 0.5f;
            l.transform.rotation = Quaternion.LookRotation(rot * Vector3.forward + Vector3.down * 1.1f);
            l.type = LightType.Spot; l.range = 8f; l.spotAngle = 55f; l.intensity = 1.8f; l.color = new Color(0.55f, 0.68f, 1f);
            l.shadows = LightShadows.None;
        }

        static void Cam(Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject("SecurityCamera").transform;
            root.SetParent(parent);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            Box(root, "Mount", pos + Vector3.up * 0.15f, new Vector3(0.12f, 0.3f, 0.12f), mDark, false).transform.SetParent(root, true);
            var head = new GameObject("Head").transform;
            head.SetParent(root, false);
            head.localRotation = Quaternion.Euler(28f, 0f, 0f);
            var body = Box(head, "Body", Vector3.zero, new Vector3(0.28f, 0.22f, 0.5f), L.Lit("CamBody", new Color(0.85f, 0.85f, 0.88f), 0.6f, 0.2f), false);
            body.transform.SetParent(head, false); body.transform.localPosition = new Vector3(0, 0, 0.15f); body.transform.localRotation = Quaternion.identity;
            var lens = Box(head, "Lens", Vector3.zero, new Vector3(0.12f, 0.12f, 0.06f), mDark, false);
            lens.transform.SetParent(head, false); lens.transform.localPosition = new Vector3(0, 0, 0.42f); lens.transform.localRotation = Quaternion.identity;
            var lamp = AddLight(head, new Vector3(0, 0.15f, 0.3f), LightType.Point, 2f, 1.2f, Color.green);
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false; // the head moves
            var cam = root.gameObject.AddComponent<SecurityCamera>();
            var so = new SerializedObject(cam);
            so.FindProperty("_head").objectReferenceValue = head;
            so.FindProperty("_lamp").objectReferenceValue = lamp;
            so.FindProperty("_occluders").intValue = 1 << s_occ;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= characters =======================

        static GameObject Part(Transform parent, PrimitiveType t, Vector3 lp, Vector3 ls, Material m, Vector3? le = null)
        {
            var g = GameObject.CreatePrimitive(t);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localScale = ls;
            if (le.HasValue) g.transform.localEulerAngles = le.Value;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void GuardVisual(Transform root, Color accent, string gName)
        {
            var v = new GameObject("Visual").transform;
            v.SetParent(root, false);
            v.localPosition = Vector3.down * 1f; // feet at y=0 of the visual
            var uniform = L.Lit("Uniform", new Color(0.12f, 0.15f, 0.24f), 0.3f);
            var pants = L.Lit("Pants", new Color(0.07f, 0.08f, 0.11f), 0.3f);
            var skin = L.Lit("Skin_" + gName, gName == "Brann" ? new Color(0.55f, 0.38f, 0.28f) : new Color(0.85f, 0.66f, 0.52f), 0.35f);
            var acc = L.Lit("Accent_" + gName, accent, 0.4f, 0f, null, null, accent * 0.6f);
            Part(v, PrimitiveType.Cube, new Vector3(-0.13f, 0.42f, 0), new Vector3(0.2f, 0.84f, 0.24f), pants);
            Part(v, PrimitiveType.Cube, new Vector3(0.13f, 0.42f, 0), new Vector3(0.2f, 0.84f, 0.24f), pants);
            Part(v, PrimitiveType.Capsule, new Vector3(0, 1.18f, 0), new Vector3(0.62f, 0.45f, 0.42f), uniform);
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.88f, 0), new Vector3(0.6f, 0.08f, 0.42f), mDark);         // belt
            Part(v, PrimitiveType.Cube, new Vector3(-0.32f, 1.35f, 0), new Vector3(0.08f, 0.14f, 0.3f), acc);       // shoulder stripe
            Part(v, PrimitiveType.Cube, new Vector3(0.32f, 1.35f, 0), new Vector3(0.08f, 0.14f, 0.3f), acc);
            Part(v, PrimitiveType.Cube, new Vector3(0.12f, 1.3f, 0.21f), new Vector3(0.09f, 0.09f, 0.02f), mBrass); // badge
            Part(v, PrimitiveType.Sphere, new Vector3(0, 1.68f, 0), Vector3.one * 0.34f, skin);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 1.86f, 0), new Vector3(0.36f, 0.06f, 0.36f), uniform);   // cap
            Part(v, PrimitiveType.Cube, new Vector3(0, 1.82f, 0.18f), new Vector3(0.3f, 0.03f, 0.16f), mDark);      // visor
            Part(v, PrimitiveType.Cylinder, new Vector3(0.3f, 1.12f, 0.28f), new Vector3(0.07f, 0.12f, 0.07f), mDark, new Vector3(90, 0, 0)); // torch
        }

        static Renderer PlayerVisual(Transform root)
        {
            var v = new GameObject("Visual").transform;
            v.SetParent(root, false);
            v.localPosition = Vector3.down * 1f;
            var suit = L.Lit("ThiefSuit", new Color(0.06f, 0.06f, 0.08f), 0.25f);
            var hood = L.Lit("ThiefHood", new Color(0.1f, 0.09f, 0.12f), 0.2f);
            var bag = L.Lit("ThiefBag", new Color(0.22f, 0.14f, 0.08f), 0.3f);
            var visor = L.Lit("ThiefVisor", new Color(0.2f, 0.9f, 1f), 0.9f, 0f, null, null, new Color(0.4f, 1.8f, 2.2f));
            Part(v, PrimitiveType.Cube, new Vector3(-0.11f, 0.4f, 0), new Vector3(0.17f, 0.8f, 0.2f), suit);
            Part(v, PrimitiveType.Cube, new Vector3(0.11f, 0.4f, 0), new Vector3(0.17f, 0.8f, 0.2f), suit);
            Part(v, PrimitiveType.Capsule, new Vector3(0, 1.1f, 0), new Vector3(0.52f, 0.42f, 0.36f), suit);
            Part(v, PrimitiveType.Cube, new Vector3(0, 1.12f, -0.24f), new Vector3(0.36f, 0.42f, 0.18f), bag);
            Part(v, PrimitiveType.Sphere, new Vector3(0, 1.58f, 0), new Vector3(0.36f, 0.38f, 0.36f), hood);
            var vis = Part(v, PrimitiveType.Cube, new Vector3(0, 1.6f, 0.16f), new Vector3(0.26f, 0.06f, 0.06f), visor);
            return vis.GetComponent<Renderer>();
        }

        static void Guard(Transform parent, GuardConfig cfg, string gName, Color c, float speed, float pause,
                          bool hearsAll, Vector3[] pts)
        {
            var root = new GameObject($"Guard_{gName}").transform;
            root.SetParent(parent);
            var wps = new Transform[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                wps[i] = new GameObject($"WP_{gName}_{i}").transform;
                wps[i].SetParent(root);
                wps[i].position = pts[i];
            }

            var g = new GameObject(gName);
            g.transform.SetParent(root);
            g.transform.position = pts[0] + Vector3.up;
            var col = g.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 2f;
            var agent = g.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.4f; agent.angularSpeed = 420f; agent.acceleration = 18f; agent.baseOffset = 1f;
            GuardVisual(g.transform, c, gName);

            var fl = new GameObject("Flashlight").AddComponent<Light>();
            fl.transform.SetParent(g.transform, false);
            fl.transform.localPosition = new Vector3(0.3f, 0.15f, 0.35f);
            fl.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            fl.type = LightType.Spot; fl.range = 11f; fl.spotAngle = 62f; fl.innerSpotAngle = 30f; fl.intensity = 3.2f;
            fl.shadows = LightShadows.Soft;

            var brain = g.AddComponent<GuardBrain>();
            g.AddComponent<GuardBarks>();
            g.AddComponent<GuardStateIndicator>();
            g.AddComponent<VisionConeRenderer>();
            g.AddComponent<CharacterBob>().Setup(g.transform.Find("Visual"));

            var so = new SerializedObject(brain);
            so.FindProperty("_config").objectReferenceValue = cfg;
            so.FindProperty("_guardName").stringValue = gName;
            so.FindProperty("_speedMultiplier").floatValue = speed;
            so.FindProperty("_pauseMultiplier").floatValue = pause;
            so.FindProperty("_hearsAllRadio").boolValue = hearsAll;
            var pers = so.FindProperty("_personality");
            // Ilse: curious and restless · Tomas: team player · Brann: lazy, ignores small noises
            float cur = gName == "Ilse" ? 1.3f : gName == "Brann" ? 0.8f : 1f;
            float laz = gName == "Brann" ? 1.4f : gName == "Ilse" ? 0.7f : 0.8f;
            float team = gName == "Tomas" ? 1.4f : gName == "Ilse" ? 0.8f : 1f;
            pers.FindPropertyRelative("curiosity").floatValue = cur;
            pers.FindPropertyRelative("laziness").floatValue = laz;
            pers.FindPropertyRelative("teamwork").floatValue = team;
            so.FindProperty("_flashlight").objectReferenceValue = fl;
            var arr = so.FindProperty("_waypoints");
            arr.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Pedestals(Transform parent, Transform start)
        {
            Vector3[] pos = { new(-15, 0, 9), new(-11, 0, -5), new(-4, 0, 5), new(4, 0, -8), new(16, 0, 7), new(15, 0, -9) };
            int[] wing = { 0, 0, 1, 1, 2, 2 };
            var spawner = new GameObject("RelicSpawner").AddComponent<RelicSpawner>();
            var so = new SerializedObject(spawner);
            var arr = so.FindProperty("_pedestals");
            arr.arraySize = pos.Length;
            for (int i = 0; i < pos.Length; i++)
            {
                var root = new GameObject($"Pedestal_P{i + 1}").transform;
                root.SetParent(parent); root.position = pos[i];
                Cyl(root, "Plinth", pos[i] + Vector3.up * 0.5f, new Vector3(0.75f, 0.5f, 0.75f), mMarble, true);
                Cyl(root, "Ring", pos[i] + Vector3.up * 1.0f, new Vector3(0.82f, 0.03f, 0.82f), mBrass, false);
                Cyl(root, "Foot", pos[i] + Vector3.up * 0.05f, new Vector3(0.95f, 0.05f, 0.95f), mBrass, false);
                var point = new GameObject("RelicPoint").transform;
                point.SetParent(root, false);
                point.localPosition = Vector3.up * 1.35f;
                var el = arr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("point").objectReferenceValue = point;
                el.FindPropertyRelative("wing").intValue = wing[i];
            }
            so.FindProperty("_playerStart").objectReferenceValue = start;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= project setup =======================

        static GuardConfig EnsureConfig(int occLayer)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GuardConfig>(ConfigPath);
            if (cfg != null) return cfg;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            AssetDatabase.Refresh();
            cfg = ScriptableObject.CreateInstance<GuardConfig>();
            cfg.occluderMask = 1 << occLayer;
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        public static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(p.stringValue)) continue;
                p.stringValue = layerName;
                tm.ApplyModifiedProperties();
                Debug.Log($"[Vaultlight] Added layer '{layerName}' at index {i}.");
                return i;
            }
            Debug.LogError("[Vaultlight] No free layer slot for Occluders; using Default.");
            return 0;
        }
    }
}
