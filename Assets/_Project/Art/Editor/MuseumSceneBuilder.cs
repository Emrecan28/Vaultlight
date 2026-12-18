// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Vaultlight.AI;
using Vaultlight.AI.EditorTools;
using Vaultlight.Presentation;
using L = Vaultlight.AI.EditorTools.VaultlightLook;

namespace Vaultlight.Level.EditorTools
{
    /// <summary>Karahan's level pass (Y1–Y7). Menu: Vaultlight > Karahan > Build Museum Scene.
    /// Starts from the proven blockout (Test_Emrecan.unity, same layout) and produces Museum.unity with: final lighting pass,
    /// light switches + room zones, fuse box, six dressed pedestals + three relics, camera props, squeaky tiles, pressure plates
    /// and animated guards. Re-runnable: it always rebuilds Museum.unity from scratch. Ends with a safe-path (dark pocket) report.</summary>
    public static class MuseumSceneBuilder
    {
        public const string TestScene = "Assets/_Project/Scenes/Test_Emrecan.unity";
        public const string MuseumScene = "Assets/_Project/Scenes/Museum.unity";

        struct Room
        {
            public string name; public float x, z, w, d;
            public Room(string n, float x, float z, float w, float d) { name = n; this.x = x; this.z = z; this.w = w; this.d = d; }
            public bool Contains(Vector3 p) => Mathf.Abs(p.x - x) <= w * 0.5f && Mathf.Abs(p.z - z) <= d * 0.5f;
        }

        // Matches the FloorZone layout of the blockout (west, staff, central, east, dock)
        static readonly Room[] Rooms =
        {
            new Room("West Wing",   -14f,   3.5f, 12f, 23f),
            new Room("Staff Room",  -14f, -11.5f, 12f,  7f),
            new Room("Central Hall",  0f,    0f,  16f, 30f),
            new Room("East Wing",    14f,  -2.5f, 12f, 25f),
            new Room("Loading Dock", 14f,  12.5f, 12f,  5f),
        };

        static int RoomOf(Vector3 p)
        {
            for (int i = 0; i < Rooms.Length; i++) if (Rooms[i].Contains(p)) return i;
            return -1;
        }

        [MenuItem("Vaultlight/Karahan/Build Museum Scene (Y1-Y7)", priority = 10)]
        public static void Build()
        {
            GuardRigBuilder.Build();
            RelicModelBuilder.Build();

            if (AssetDatabase.LoadMainAssetAtPath(TestScene) == null) GuardTestSceneBuilder.Build();
            AssetDatabase.DeleteAsset(MuseumScene);
            if (!AssetDatabase.CopyAsset(TestScene, MuseumScene)) { Debug.LogError("[Karahan] Could not copy the blockout scene."); return; }
            EditorSceneManager.OpenScene(MuseumScene, OpenSceneMode.Single);

            int occ = LayerMask.NameToLayer("Occluders");
            var root = new GameObject("Karahan_Level").transform;
            Transform Group(string n) { var t = new GameObject(n).transform; t.SetParent(root, false); return t; }
            var gSwitch = Group("LightSwitches"); var gZone = Group("RoomZones"); var gTrap = Group("Traps");
            var gProp = Group("Props"); var gFx = Group("Atmosphere");

            var director = Object.FindFirstObjectByType<GuardDirector>();
            var dso = new SerializedObject(director);
            var lampsProp = dso.FindProperty("_museumLights");
            var lamps = new List<Light>();
            for (int i = 0; i < lampsProp.arraySize; i++) { var l = lampsProp.GetArrayElementAtIndex(i).objectReferenceValue as Light; if (l) lamps.Add(l); }

            // ---------- Y5: pedestals + relics ----------
            DressPedestals(lamps);
            var spawner = Object.FindFirstObjectByType<RelicSpawner>();
            var sso = new SerializedObject(spawner);
            var prefabs = sso.FindProperty("_relicPrefabs");
            prefabs.arraySize = 3;
            for (int i = 0; i < 3; i++) prefabs.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(RelicModelBuilder.Paths[i]);
            sso.ApplyModifiedPropertiesWithoutUndo();

            AddDockLamp(gProp, lamps);

            // ---------- Y3: switches + zones (after pedestal spots joined the lamp list) ----------
            var byRoom = new List<Light>[Rooms.Length];
            for (int i = 0; i < byRoom.Length; i++) byRoom[i] = new List<Light>();
            foreach (var l in lamps) { int r = RoomOf(l.transform.position); if (r >= 0) byRoom[r].Add(l); }
            (Vector3 pos, Vector3 normal)[] switchSpots =
            {
                (new Vector3(-8.16f, 1.3f, -3.8f), Vector3.left),     // West Wing, beside the door to the hall
                (new Vector3(-14f, 1.3f, -8.16f), Vector3.back),      // Staff Room, beside its door
                (new Vector3(-7.84f, 1.3f, -9.2f), Vector3.right),    // Central Hall
                (new Vector3(8.16f, 1.3f, -3.8f), Vector3.right),     // East Wing
                (new Vector3(9.2f, 1.3f, 10.16f), Vector3.forward),   // Loading Dock
            };
            for (int i = 0; i < Rooms.Length; i++)
            {
                MakeSwitch(gSwitch, Rooms[i].name, switchSpots[i].pos, switchSpots[i].normal, byRoom[i].ToArray());
                var z = new GameObject("Zone_" + Rooms[i].name);
                z.transform.SetParent(gZone, false);
                z.transform.position = new Vector3(Rooms[i].x, 1.2f, Rooms[i].z);
                var bc = z.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(Rooms[i].w - 0.8f, 2.4f, Rooms[i].d - 0.8f);
                var zc = z.AddComponent<RoomLightZone>();
                var zso = new SerializedObject(zc);
                var arr = zso.FindProperty("_lamps"); arr.arraySize = byRoom[i].Count;
                for (int k = 0; k < byRoom[i].Count; k++) arr.GetArrayElementAtIndex(k).objectReferenceValue = byRoom[i][k];
                zso.ApplyModifiedPropertiesWithoutUndo();
            }
            dso.FindProperty("_museumLights").arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) dso.FindProperty("_museumLights").GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            dso.ApplyModifiedPropertiesWithoutUndo();

            // chandeliers from the blockout: the bulb mesh follows its lamp (dark during outages and when switched off)
            foreach (var chand in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (chand.name != "Chandelier") continue;
                var lamp = chand.Find("Lamp")?.GetComponent<Light>();
                var bulb = chand.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == "Sphere");
                if (lamp && bulb) AttachBulbGlow(chand, lamp, bulb);
            }

            // ---------- Y4: fuse box ----------
            BuildFuseBox(gProp);

            // ---------- Y6: cameras, squeaky tiles, pressure plates ----------
            AddFourthCamera(gProp);
            foreach (var p in new[] { new Vector3(-8f, 0, -6.5f), new Vector3(8f, 0, 10.5f), new Vector3(0f, 0, -3.2f), new Vector3(-14f, 0, 5f), new Vector3(14f, 0, -6f) })
                MakeSqueakyTile(gTrap, p);
            foreach (var p in new[] { new Vector3(-11f, 0, -3.4f), new Vector3(4f, 0, -6.3f), new Vector3(16f, 0, 5.3f) })
                MakePressurePlate(gTrap, p);

            // ---------- Y7: guards ----------
            SwapGuards();

            // ---------- player + atmosphere ----------
            var player = GameObject.Find("Player");
            if (player && player.GetComponent<LevelInteractor>() == null) player.AddComponent<LevelInteractor>();
            MakeDust(gFx);

            EditorSceneManager.MarkAllScenesDirty();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), MuseumScene);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MuseumScene, true) };
            if (File.Exists(TestScene)) scenes.Add(new EditorBuildSettingsScene(TestScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Vaultlight/Karahan] Built " + MuseumScene);
            Debug.Log(SafePathReport());
        }

        // ======================= helpers =======================

        static GameObject Prim(Transform parent, string name, PrimitiveType t, Vector3 lp, Vector3 ls, Material m, Vector3? euler = null, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = name;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp; g.transform.localScale = ls;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= Y5 =======================

        static void DressPedestals(List<Light> lamps)
        {
            var brass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            var plaqueMat = L.Lit("Plaque", new Color(0.1f, 0.09f, 0.08f), 0.5f, 0.6f);
            for (int i = 1; i <= 6; i++)
            {
                var ped = GameObject.Find($"Pedestal_P{i}");
                if (ped == null) { Debug.LogWarning($"[Karahan] Pedestal_P{i} missing."); continue; }
                var t = ped.transform;
                var point = t.Find("RelicPoint");
                if (point) point.localPosition = new Vector3(0, 1.04f, 0); // relic prefabs have their origin at the bottom
                Prim(t, "PlaqueFrame", PrimitiveType.Cube, new Vector3(0, 0.55f, 0.385f), new Vector3(0.34f, 0.15f, 0.03f), brass);
                Prim(t, "Plaque", PrimitiveType.Cube, new Vector3(0, 0.55f, 0.402f), new Vector3(0.3f, 0.11f, 0.01f), plaqueMat);
                Prim(t, "TopPlate", PrimitiveType.Cylinder, new Vector3(0, 1.035f, 0), new Vector3(0.7f, 0.012f, 0.7f), brass);
                var spot = new GameObject("PedestalSpot").AddComponent<Light>();
                spot.transform.SetParent(t, false);
                spot.transform.localPosition = new Vector3(0, 2.3f, 0);
                spot.transform.localRotation = Quaternion.Euler(90, 0, 0);
                spot.type = LightType.Spot; spot.range = 3.4f; spot.spotAngle = 42f; spot.intensity = 3.2f;
                spot.color = new Color(1f, 0.9f, 0.72f); spot.shadows = LightShadows.None;
                lamps.Add(spot);
            }
        }

        // ======================= Y2 (loading dock lamp) =======================

        /// <summary>The dock had only the green exit glow, so its switch had nothing to control: an industrial caged lamp over the crates.
        /// It sits off-centre so the far side of the dock stays a dark pocket.</summary>
        static void AddDockLamp(Transform parent, List<Light> lamps)
        {
            var metal = L.Lit("DarkMetal", new Color(0.08f, 0.08f, 0.1f), 0.6f, 0.8f);
            var bulb = L.Lit("DockBulb", Color.white, 0.5f, 0f, null, null, new Color(3.2f, 3.0f, 2.4f));
            var root = new GameObject("DockLamp").transform; root.SetParent(parent, false); root.position = new Vector3(11.3f, 2.45f, 12.6f);
            Prim(root, "Hood", PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.03f, 0.5f), metal);
            Prim(root, "Stem", PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.05f, 0.12f, 0.05f), metal);
            var b = Prim(root, "Bulb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, bulb);
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 6; i++)
                Prim(root, "Cage" + i, PrimitiveType.Cylinder, new Vector3(Mathf.Sin(i * 1.047f) * 0.15f, 0, Mathf.Cos(i * 1.047f) * 0.15f), new Vector3(0.012f, 0.14f, 0.012f), metal);
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.localPosition = Vector3.down * 0.15f;
            l.type = LightType.Point; l.range = 5.6f; l.intensity = 2.4f; l.color = new Color(1f, 0.93f, 0.78f); l.shadows = LightShadows.None;
            lamps.Add(l);
            AttachBulbGlow(root, l, b.GetComponent<Renderer>());
        }

        static void AttachBulbGlow(Transform root, Light light, Renderer bulb)
        {
            var g = root.gameObject.AddComponent<LampBulbGlow>();
            var so = new SerializedObject(g);
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_bulb").objectReferenceValue = bulb;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= Y3 =======================

        static void MakeSwitch(Transform parent, string room, Vector3 pos, Vector3 normal, Light[] lights)
        {
            var plate = L.Lit("SwitchPlate", new Color(0.09f, 0.09f, 0.11f), 0.45f, 0.5f);
            var brass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            var ledMat = L.Lit("SwitchLED", new Color(0.1f, 0.1f, 0.1f), 0.5f, 0f, null, null, new Color(0.2f, 2.2f, 0.5f));
            var root = new GameObject("LightSwitch_" + room).transform;
            root.SetParent(parent, false);
            root.position = pos; root.rotation = Quaternion.LookRotation(normal); root.localScale = Vector3.one * 1.4f; // big enough to read from the isometric camera
            Prim(root, "Frame", PrimitiveType.Cube, new Vector3(0, 0, 0.004f), new Vector3(0.21f, 0.31f, 0.012f), brass);
            Prim(root, "Plate", PrimitiveType.Cube, new Vector3(0, 0, 0.012f), new Vector3(0.18f, 0.28f, 0.012f), plate);
            var lever = new GameObject("LeverPivot").transform; lever.SetParent(root, false); lever.localPosition = new Vector3(0, -0.02f, 0.03f);
            Prim(lever, "Lever", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.012f), new Vector3(0.03f, 0.1f, 0.03f), brass);
            Prim(lever, "Knob", PrimitiveType.Sphere, new Vector3(0, 0.105f, 0.012f), Vector3.one * 0.05f, brass);
            var led = Prim(root, "LED", PrimitiveType.Cube, new Vector3(0.055f, 0.105f, 0.022f), new Vector3(0.035f, 0.035f, 0.012f), ledMat);
            var sw = root.gameObject.AddComponent<LightSwitch>();
            var so = new SerializedObject(sw);
            so.FindProperty("_roomName").stringValue = room;
            so.FindProperty("_indicator").objectReferenceValue = led.GetComponent<Renderer>();
            so.FindProperty("_lever").objectReferenceValue = lever;
            var arr = so.FindProperty("_lights"); arr.arraySize = lights.Length;
            for (int i = 0; i < lights.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= Y4 =======================

        static void BuildFuseBox(Transform parent)
        {
            var old = GameObject.Find("FuseBox");
            Vector3 pos = old ? old.transform.position : new Vector3(6.5f, 1.2f, 9.75f);
            if (old) Object.DestroyImmediate(old);

            var steel = L.Lit("FuseSteel", new Color(0.22f, 0.25f, 0.28f), 0.55f, 0.8f);
            var door = L.Lit("FuseDoor", new Color(0.3f, 0.33f, 0.36f), 0.5f, 0.7f);
            var hazard = L.Lit("Hazard", Color.white, 0.3f, 0f, L.Hazard(), new Vector2(4, 1));
            var brass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            var dark = L.Lit("DarkMetal", new Color(0.08f, 0.08f, 0.1f), 0.6f, 0.8f);
            var ledMat = L.Lit("FuseLED", new Color(0.1f, 0.1f, 0.1f), 0.5f, 0f, null, null, new Color(2.4f, 1.1f, 0.2f));

            var root = new GameObject("FuseBox").transform;
            root.SetParent(parent, false);
            root.position = pos; root.rotation = Quaternion.LookRotation(Vector3.back); // faces the hall (-Z)
            Prim(root, "Housing", PrimitiveType.Cube, Vector3.zero, new Vector3(0.82f, 1.05f, 0.24f), steel, null, true);
            Prim(root, "Door", PrimitiveType.Cube, new Vector3(0, 0, 0.13f), new Vector3(0.72f, 0.95f, 0.025f), door);
            Prim(root, "Warning", PrimitiveType.Cube, new Vector3(0, 0.36f, 0.147f), new Vector3(0.64f, 0.14f, 0.008f), hazard);
            Prim(root, "Hinge1", PrimitiveType.Cylinder, new Vector3(-0.37f, 0.3f, 0.13f), new Vector3(0.03f, 0.06f, 0.03f), dark);
            Prim(root, "Hinge2", PrimitiveType.Cylinder, new Vector3(-0.37f, -0.3f, 0.13f), new Vector3(0.03f, 0.06f, 0.03f), dark);
            Prim(root, "SlotPlate", PrimitiveType.Cube, new Vector3(0, -0.05f, 0.15f), new Vector3(0.1f, 0.4f, 0.01f), dark);
            var pivot = new GameObject("LeverPivot").transform; pivot.SetParent(root, false); pivot.localPosition = new Vector3(0, -0.05f, 0.17f);
            Prim(pivot, "Lever", PrimitiveType.Cube, new Vector3(0, 0.12f, 0.0f), new Vector3(0.035f, 0.24f, 0.035f), brass);
            Prim(pivot, "Handle", PrimitiveType.Sphere, new Vector3(0, 0.25f, 0), Vector3.one * 0.07f, new Material(L.Lit("FuseHandle", new Color(0.8f, 0.1f, 0.08f), 0.5f)));
            var led = Prim(root, "LED", PrimitiveType.Cylinder, new Vector3(0.27f, 0.2f, 0.15f), new Vector3(0.05f, 0.008f, 0.05f), ledMat, new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++) Prim(root, "Cable" + i, PrimitiveType.Cylinder, new Vector3(-0.2f + i * 0.2f, 0.62f, 0), new Vector3(0.04f, 0.1f, 0.04f), dark);
            var lg = new GameObject("StatusLight").AddComponent<Light>();
            lg.transform.SetParent(root, false); lg.transform.localPosition = new Vector3(0.27f, 0.2f, 0.45f);
            lg.type = LightType.Point; lg.range = 2.2f; lg.intensity = 1.1f; lg.color = new Color(1f, 0.55f, 0.1f); lg.shadows = LightShadows.None;

            var fb = root.gameObject.AddComponent<FuseBox>();
            var so = new SerializedObject(fb);
            so.FindProperty("_lever").objectReferenceValue = pivot;
            so.FindProperty("_led").objectReferenceValue = led.GetComponent<Renderer>();
            so.FindProperty("_ledLight").objectReferenceValue = lg;
            so.FindProperty("_range").floatValue = 2.4f;
            so.ApplyModifiedPropertiesWithoutUndo();
            // interaction point sits in front of the door so the prompt appears when the player stands at it
            var pt = new GameObject("InteractPoint").transform; pt.SetParent(root, false);
        }

        // ======================= Y6 =======================

        static void AddFourthCamera(Transform parent)
        {
            var src = GameObject.Find("SecurityCamera");
            if (src == null) return;
            var c = Object.Instantiate(src, parent);
            c.name = "SecurityCamera";
            c.transform.SetPositionAndRotation(new Vector3(7.7f, 2.5f, -11f), Quaternion.Euler(0, -90f, 0)); // east wall of the hall, covers the south half
            foreach (var t in c.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
        }

        static void MakeSqueakyTile(Transform parent, Vector3 pos)
        {
            var wood = L.Lit("SqueakyBoard", new Color(0.4f, 0.24f, 0.11f), 0.5f);
            var seam = L.Lit("SqueakySeam", new Color(0.02f, 0.015f, 0.01f), 0.2f);
            var root = new GameObject("SqueakyTile").transform;
            root.SetParent(parent, false); root.position = pos;
            var board = new GameObject("Board").transform; board.SetParent(root, false);
            Prim(board, "Planks", PrimitiveType.Cube, new Vector3(0, 0.012f, 0), new Vector3(1.0f, 0.016f, 1.0f), wood);
            for (int i = 0; i < 3; i++) Prim(board, "Seam" + i, PrimitiveType.Cube, new Vector3(-0.33f + i * 0.33f, 0.021f, 0), new Vector3(0.012f, 0.004f, 1.0f), seam);
            var bc = root.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(1f, 1f, 1f);
            var t = root.gameObject.AddComponent<SqueakyTile>();
            SetRef(t, "_board", board);
        }

        static void MakePressurePlate(Transform parent, Vector3 pos)
        {
            var steel = L.Lit("PlateSteel", new Color(0.18f, 0.2f, 0.23f), 0.6f, 0.9f);
            var brass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            var ledMat = L.Lit("PlateLED", new Color(0.1f, 0.1f, 0.1f), 0.5f, 0f, null, null, new Color(0.15f, 1.6f, 0.4f));
            var root = new GameObject("PressurePlate").transform;
            root.SetParent(parent, false); root.position = pos;
            Prim(root, "Frame", PrimitiveType.Cube, new Vector3(0, 0.006f, 0), new Vector3(1.12f, 0.012f, 1.12f), brass);
            var plate = new GameObject("Plate").transform; plate.SetParent(root, false);
            Prim(plate, "Top", PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(1.0f, 0.024f, 1.0f), steel);
            Prim(plate, "Inset", PrimitiveType.Cube, new Vector3(0, 0.034f, 0), new Vector3(0.8f, 0.004f, 0.8f), brass);
            var led = Prim(plate, "LED", PrimitiveType.Cube, new Vector3(0.38f, 0.037f, 0.38f), new Vector3(0.08f, 0.006f, 0.08f), ledMat);
            var bc = root.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(1.1f, 1f, 1.1f);
            var pp = root.gameObject.AddComponent<PressurePlate>();
            var so = new SerializedObject(pp);
            so.FindProperty("_plate").objectReferenceValue = plate;
            so.FindProperty("_led").objectReferenceValue = led.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ======================= Y7 =======================

        static void SwapGuards()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardRigBuilder.PrefabPath);
            foreach (var brain in Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.None))
            {
                var g = brain.transform;
                var old = g.Find("Visual"); if (old) Object.DestroyImmediate(old.gameObject);
                var bob = g.GetComponent<CharacterBob>(); if (bob) Object.DestroyImmediate(bob);
                var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                rig.name = "Visual";
                rig.transform.localPosition = new Vector3(0, -1f, 0);
                rig.transform.localRotation = Quaternion.identity;

                Color accent = brain.GuardName == "Ilse" ? new Color(1f, .45f, .2f) : brain.GuardName == "Tomas" ? new Color(.2f, .8f, .6f) : new Color(.3f, .5f, 1f);
                var skin = L.Lit("Skin_" + brain.GuardName, brain.GuardName == "Brann" ? new Color(0.55f, 0.38f, 0.28f) : new Color(0.85f, 0.66f, 0.52f), 0.35f);
                var acc = L.Lit("Accent_" + brain.GuardName, accent, 0.4f, 0f, null, null, accent * 0.6f);
                foreach (var r in rig.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.StartsWith("Skin")) r.sharedMaterial = skin;
                    else if (r.name.StartsWith("Accent")) r.sharedMaterial = acc;
                }
            }
        }

        // ======================= atmosphere =======================

        static void MakeDust(Transform parent)
        {
            var tex = L.Tex("DustDot", 64, (u, v) => { float d = Mathf.Clamp01(1f - 2f * Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f))); d *= d; return new Color(1, 1, 1, d); });
            string path = "Assets/_Project/Art/Materials/M_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(1f, 0.88f, 0.65f, 0.28f));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);

            foreach (var (name, pos, size) in new[] { ("Dust_Central", new Vector3(0, 1.4f, 0), new Vector3(14, 2.4f, 28)), ("Dust_West", new Vector3(-14, 1.4f, 3.5f), new Vector3(10, 2.4f, 20)), ("Dust_East", new Vector3(14, 1.4f, -2.5f), new Vector3(10, 2.4f, 22)) })
            {
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main; main.startLifetime = 14f; main.startSpeed = 0.03f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.maxParticles = 140; main.loop = true; main.prewarm = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = ps.emission; em.rateOverTime = 10f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f); vel.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.04f); vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                             new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.8f), new GradientAlphaKey(0, 1) });
                col.color = grad;
                var rend = go.GetComponent<ParticleSystemRenderer>(); rend.sharedMaterial = m; rend.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ======================= Y2 validator =======================

        const float Ambient = 0.05f, FullIntensity = 2f, DarkThreshold = 0.22f;

        /// <summary>Same light model as SimpleLightSampler (the stand-in for Kartal's PlayerVisibility).</summary>
        static float LightAt(Vector3 aim, Light[] lights, int occMask)
        {
            float v = Ambient;
            foreach (var l in lights)
            {
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.type == LightType.Directional) continue;
                if (l.transform.IsChildOf(GameObject.Find("Guards")?.transform ?? l.transform) && l.name == "Flashlight") continue;
                Vector3 to = aim - l.transform.position; float dist = to.magnitude;
                if (dist > l.range) continue;
                if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, to) > l.spotAngle * 0.5f) continue;
                if (Physics.Linecast(l.transform.position, aim, occMask, QueryTriggerInteraction.Ignore)) continue;
                float a = 1f - dist / l.range;
                v += Mathf.Clamp01(l.intensity / FullIntensity) * a * a;
            }
            return Mathf.Clamp01(v);
        }

        /// <summary>For every room: share of walkable floor that is dark, and the largest connected dark pocket (m²).
        /// A room passes when a dark pocket of at least 2 m² exists and spans at least 2.5 m, i.e. a route a sneaking thief can use.</summary>
        public static string SafePathReport()
        {
            Physics.SyncTransforms();
            int occ = LayerMask.NameToLayer("Occluders"); int mask = 1 << occ;
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var sb = new StringBuilder("[Vaultlight/Karahan] Safe-path report (dark = light value < " + DarkThreshold + ")\n");
            const float step = 0.5f;
            bool all = true;
            foreach (var r in Rooms)
            {
                int nx = Mathf.FloorToInt((r.w - 1.2f) / step), nz = Mathf.FloorToInt((r.d - 1.2f) / step);
                var dark = new bool[nx, nz]; var walk = new bool[nx, nz];
                int walkable = 0, darkCount = 0;
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < nz; k++)
                    {
                        var p = new Vector3(r.x - r.w * 0.5f + 0.6f + i * step, 0, r.z - r.d * 0.5f + 0.6f + k * step);
                        if (!NavMesh.SamplePosition(p, out var hit, 0.2f, NavMesh.AllAreas)) continue;
                        walk[i, k] = true; walkable++;
                        if (LightAt(hit.position + Vector3.up * 1f, lights, mask) < DarkThreshold) { dark[i, k] = true; darkCount++; }
                    }
                // flood fill dark cells
                var seen = new bool[nx, nz]; int bestCells = 0; float bestSpan = 0;
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < nz; k++)
                    {
                        if (!dark[i, k] || seen[i, k]) continue;
                        int cells = 0, minI = i, maxI = i, minK = k, maxK = k;
                        var q = new Queue<Vector2Int>(); q.Enqueue(new Vector2Int(i, k)); seen[i, k] = true;
                        while (q.Count > 0)
                        {
                            var c = q.Dequeue(); cells++;
                            minI = Mathf.Min(minI, c.x); maxI = Mathf.Max(maxI, c.x); minK = Mathf.Min(minK, c.y); maxK = Mathf.Max(maxK, c.y);
                            foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                            {
                                int a = c.x + d.x, b = c.y + d.y;
                                if (a < 0 || b < 0 || a >= nx || b >= nz || !dark[a, b] || seen[a, b]) continue;
                                seen[a, b] = true; q.Enqueue(new Vector2Int(a, b));
                            }
                        }
                        float span = Mathf.Max(maxI - minI + 1, maxK - minK + 1) * step;
                        if (cells > bestCells) { bestCells = cells; bestSpan = span; }
                    }
                float area = bestCells * step * step;
                bool ok = area >= 2f && bestSpan >= 2.5f;
                all &= ok;
                sb.AppendLine($"  {(ok ? "PASS" : "FAIL")}  {r.name,-13} walkable {walkable * step * step,6:F0} m²  dark {100f * darkCount / Mathf.Max(1, walkable),4:F0}%  largest dark pocket {area,5:F1} m² (span {bestSpan:F1} m)");
            }
            sb.Append(all ? "  => every room has a safe path." : "  => at least one room has no usable dark pocket.");
            return sb.ToString();
        }

        [MenuItem("Vaultlight/Karahan/Safe-Path Report (Y2)", priority = 11)]
        public static void ReportMenu() => Debug.Log(SafePathReport());
    }
}
