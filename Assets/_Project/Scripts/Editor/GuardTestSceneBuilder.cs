// AI-assisted: Claude, 2026-12-10; reviewed by <member>
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Menu: Vaultlight > Build Guard Test Scene.
    /// One click builds Test_Emrecan.unity: 40×30 m museum blockout with 3 wings (GDD §7 map),
    /// Occluders layer, baked NavMesh, 3 guards with personalities, lamps, 6 pedestals + RelicSpawner,
    /// debug player, camera and HUD. Nothing in Museum.unity is touched.
    /// </summary>
    public static class GuardTestSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Test_Emrecan.unity";
        const string ConfigPath = "Assets/_Project/Config/GuardConfig_Default.asset";
        const float WallH = 3f, WallT = 0.3f;

        [MenuItem("Vaultlight/Build Guard Test Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            int occ = EnsureLayer("Occluders");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load AFTER NewScene: NewScene unloads unused assets, which nulls a config loaded before it.
            var cfg = EnsureConfig(occ);

            // Lighting: dark blue night
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.1f, 0.18f);
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional; moon.intensity = 0.15f; moon.color = new Color(0.55f, 0.65f, 1f);
            moon.transform.rotation = Quaternion.Euler(60f, -30f, 0f);

            // Level (doors not drawn in the GDD map; here 3 m gaps)
            var level = new GameObject("Level").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor"; floor.transform.SetParent(level);
            floor.transform.localScale = new Vector3(40f, 0.2f, 30f);
            floor.transform.position = new Vector3(0f, -0.1f, 0f);

            // Outer walls
            Wall(level, occ, new Vector3(0, 0, 15), new Vector3(40, 0, 0));
            Wall(level, occ, new Vector3(0, 0, -15), new Vector3(40, 0, 0));
            Wall(level, occ, new Vector3(-20, 0, 0), new Vector3(0, 0, 30));
            Wall(level, occ, new Vector3(20, 0, 0), new Vector3(0, 0, 30));
            // Wing dividers x = -8 and x = 8 with two doors each
            foreach (float x in new[] { -8f, 8f })
            {
                Wall(level, occ, new Vector3(x, 0, -11.5f), new Vector3(0, 0, 7));
                Wall(level, occ, new Vector3(x, 0, 2f), new Vector3(0, 0, 14));
                Wall(level, occ, new Vector3(x, 0, 13.5f), new Vector3(0, 0, 3));
            }
            // West: staff room / gallery B / gallery A
            Wall(level, occ, new Vector3(-16.5f, 0, -8), new Vector3(7, 0, 0));
            Wall(level, occ, new Vector3(-16.5f, 0, 3), new Vector3(7, 0, 0));
            Wall(level, occ, new Vector3(-9.5f, 0, 3), new Vector3(3, 0, 0));
            // Central: storage at the top
            Wall(level, occ, new Vector3(-4f, 0, 10), new Vector3(8, 0, 0));
            Wall(level, occ, new Vector3(5.5f, 0, 10), new Vector3(5, 0, 0));
            // East: gallery A / B, loading dock
            Wall(level, occ, new Vector3(11.5f, 0, -2), new Vector3(7, 0, 0));
            Wall(level, occ, new Vector3(18.5f, 0, -2), new Vector3(3, 0, 0));
            Wall(level, occ, new Vector3(11.5f, 0, 10), new Vector3(7, 0, 0));

            var surface = level.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();

            lamps.Clear();
            // Lamps (one dark corner per room so shadows matter)
            Lamp(level, new Vector3(-14, 2.6f, 8));   Lamp(level, new Vector3(-12, 2.6f, -3));
            Lamp(level, new Vector3(0, 2.6f, 4));     Lamp(level, new Vector3(2, 2.6f, -9));
            Lamp(level, new Vector3(14, 2.6f, 4));    Lamp(level, new Vector3(15, 2.6f, -9));
            Lamp(level, new Vector3(14, 2.6f, 12.5f), new Color(1f, 0.95f, 0.85f));

            // Security cameras (final design §4)
            Cam(level, occ, new Vector3(-0.5f, 2.8f, -14.3f), 0f);
            Cam(level, occ, new Vector3(19.3f, 2.8f, 3f), -90f);

            // Directors: heat + night events
            var directors = new GameObject("Directors");
            directors.AddComponent<AlertDirector>();
            var gd = directors.AddComponent<GuardDirector>();
            var staff = new GameObject("StaffRoom").transform;
            staff.position = new Vector3(-16, 0, -12);
            var fuse = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fuse.name = "FuseBox";
            fuse.transform.position = new Vector3(6.5f, 1.2f, 13.5f);
            fuse.transform.localScale = new Vector3(0.6f, 0.8f, 0.2f);
            Tint(fuse, new Color(0.9f, 0.6f, 0.1f));
            var gso = new SerializedObject(gd);
            gso.FindProperty("_staffRoom").objectReferenceValue = staff;
            var la = gso.FindProperty("_museumLights");
            la.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) la.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            gso.ApplyModifiedPropertiesWithoutUndo();

            // Guards (GDD §6 personalities)
            var guards = new GameObject("Guards").transform;
            Guard(guards, cfg, "Ilse", new Color(1f, .45f, .2f), 1.2f, 0.6f, false,
                new[] { new Vector3(-17, 0, 12), new Vector3(-11, 0, 12), new Vector3(-11, 0, -6), new Vector3(-17, 0, -6) });
            Guard(guards, cfg, "Tomas", new Color(.2f, .8f, .6f), 1.0f, 1.0f, true,
                new[] { new Vector3(-5, 0, 7), new Vector3(5, 0, 7), new Vector3(5, 0, -12), new Vector3(-5, 0, -12) });
            Guard(guards, cfg, "Brann", new Color(.25f, .4f, 1f), 0.8f, 1.5f, false,
                new[] { new Vector3(11, 0, 7), new Vector3(17, 0, 7), new Vector3(17, 0, -12), new Vector3(11, 0, -12) });

            // Pedestals + spawner (P1..P6 from the GDD map)
            var start = new GameObject("PlayerStart").transform;
            start.position = new Vector3(-14, 0, -12);
            Pedestals(level, start);

            // Exit marker
            var exit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            exit.name = "LoadingDock_EXIT (placeholder)";
            exit.transform.position = new Vector3(14, 0.05f, 12.5f);
            exit.transform.localScale = new Vector3(4, 0.1f, 3);
            Object.DestroyImmediate(exit.GetComponent<Collider>());

            // Player
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "DebugPlayer";
            player.transform.position = start.position + Vector3.up;
            Object.DestroyImmediate(player.GetComponent<Collider>());
            var cc = player.AddComponent<CharacterController>(); cc.radius = 0.35f;
            player.AddComponent<GuardTarget>();
            var sampler = new SerializedObject(player.AddComponent<SimpleLightSampler>());
            sampler.FindProperty("_occluders").intValue = 1 << occ;
            sampler.ApplyModifiedPropertiesWithoutUndo();
            player.AddComponent<DebugPlayerMover>();
            Tint(player, new Color(0.3f, 0.6f, 1f));

            // Camera + HUD
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.AddComponent<Camera>().backgroundColor = Color.black;
            cam.AddComponent<AudioListener>();
            cam.AddComponent<DebugCameraFollow>().target = player.transform;
            cam.transform.position = player.transform.position + new Vector3(0, 18, -12);
            new GameObject("GuardDebugHUD").AddComponent<GuardDebugHUD>();
            new GameObject("RadioChatter").AddComponent<RadioChatter>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[Vaultlight] Built {ScenePath}. Press Play. Controls: WASD, Ctrl, Shift, Click, H, R, F1.");
        }

        // ---------------- helpers ----------------

        static void Wall(Transform parent, int layer, Vector3 center, Vector3 span)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "Wall"; w.layer = layer; w.isStatic = true;
            w.transform.SetParent(parent);
            w.transform.position = center + Vector3.up * WallH * 0.5f;
            w.transform.localScale = new Vector3(Mathf.Max(span.x, WallT), WallH, Mathf.Max(span.z, WallT));
            Tint(w, new Color(0.75f, 0.72f, 0.65f));
        }

        static Light Lamp(Transform parent, Vector3 pos, Color? color = null)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(parent);
            l.transform.position = pos;
            l.type = LightType.Point; l.range = 7f; l.intensity = 2.5f;
            l.color = color ?? new Color(1f, 0.82f, 0.5f);
            l.shadows = LightShadows.Soft;
            lamps.Add(l);
            return l;
        }

        static readonly System.Collections.Generic.List<Light> lamps = new System.Collections.Generic.List<Light>();

        static void Cam(Transform parent, int occ, Vector3 pos, float yaw)
        {
            var root = new GameObject("SecurityCamera").transform;
            root.SetParent(parent);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(root, false);
            head.transform.localScale = new Vector3(0.3f, 0.25f, 0.5f);
            head.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Tint(head, new Color(0.15f, 0.15f, 0.18f));
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(head.transform, false);
            lamp.type = LightType.Point; lamp.range = 1.2f; lamp.intensity = 2f;
            var cam = root.gameObject.AddComponent<SecurityCamera>();
            var so = new SerializedObject(cam);
            so.FindProperty("_head").objectReferenceValue = head.transform;
            so.FindProperty("_lamp").objectReferenceValue = lamp;
            so.FindProperty("_occluders").intValue = 1 << occ;
            so.ApplyModifiedPropertiesWithoutUndo();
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

            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = gName;
            g.transform.SetParent(root);
            g.transform.position = pts[0] + Vector3.up;
            Tint(g, c);
            var agent = g.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.4f; agent.angularSpeed = 360f; agent.acceleration = 16f;

            var fl = new GameObject("Flashlight").AddComponent<Light>();
            fl.transform.SetParent(g.transform, false);
            fl.transform.localPosition = new Vector3(0, 0.5f, 0.3f);
            fl.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            fl.type = LightType.Spot; fl.range = 10f; fl.spotAngle = 70f; fl.intensity = 3f;

            var brain = g.AddComponent<GuardBrain>();
            g.AddComponent<GuardBarks>();
            g.AddComponent<GuardStateIndicator>();

            var so = new SerializedObject(brain);
            so.FindProperty("_config").objectReferenceValue = cfg;
            so.FindProperty("_guardName").stringValue = gName;
            so.FindProperty("_speedMultiplier").floatValue = speed;
            so.FindProperty("_pauseMultiplier").floatValue = pause;
            so.FindProperty("_hearsAllRadio").boolValue = hearsAll;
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
            var spawnerGo = new GameObject("RelicSpawner");
            var spawner = spawnerGo.AddComponent<RelicSpawner>();
            var so = new SerializedObject(spawner);
            var arr = so.FindProperty("_pedestals");
            arr.arraySize = pos.Length;
            for (int i = 0; i < pos.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = $"Pedestal_P{i + 1}";
                p.transform.SetParent(parent);
                p.transform.position = pos[i] + Vector3.up * 0.5f;
                p.transform.localScale = new Vector3(0.6f, 0.5f, 0.6f);
                Tint(p, new Color(0.9f, 0.9f, 0.95f));
                var point = new GameObject("RelicPoint").transform;
                point.SetParent(p.transform, false);
                point.localPosition = Vector3.up * 1.2f;
                var el = arr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("point").objectReferenceValue = point;
                el.FindPropertyRelative("wing").intValue = wing[i];
            }
            so.FindProperty("_playerStart").objectReferenceValue = start;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Tint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            var shader = (urp ? Shader.Find("Universal Render Pipeline/Lit") : null) ?? Shader.Find("Standard");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); else m.color = c;
            r.sharedMaterial = m;
        }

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
