// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;
using Vaultlight.AI.EditorTools;
using Vaultlight.Player;

namespace Vaultlight.Core.EditorTools
{
    /// <summary>
    /// Builds Test_Kartal.unity: Emrecan's dressed test museum with the REAL player and game systems
    /// (PlayerController, PlayerVisibility, noise, gadgets, hiding spots, relic pickup, GameManager,
    /// dawn timer, difficulty) instead of the debug player and the temporary DemoHeistLoop.
    /// Also creates the config assets (player, run, difficulty Easy/Normal/Hard).
    /// </summary>
    public static class KartalSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test_Kartal.unity";
        const string EmrecanScene = "Assets/_Project/Scenes/Test_Emrecan.unity";
        const string ConfigDir = "Assets/_Project/Config";
        const string GeneratedDir = "Assets/_Project/Art/Generated";

        public const string PlayerConfigPath = ConfigDir + "/PlayerConfig_Default.asset";
        public const string RunConfigPath = ConfigDir + "/RunConfig_Default.asset";
        public const string GuardNormalPath = ConfigDir + "/GuardConfig_Default.asset";
        public const string GuardEasyPath = ConfigDir + "/GuardConfig_Easy.asset";
        public const string GuardHardPath = ConfigDir + "/GuardConfig_Hard.asset";
        public static readonly string[] DifficultyPaths =
        {
            ConfigDir + "/Difficulty_Easy.asset", ConfigDir + "/Difficulty_Normal.asset", ConfigDir + "/Difficulty_Hard.asset"
        };

        // ======================= menu =======================

        [MenuItem("Vaultlight/Build Kartal Test Scene (real player + GameManager)", priority = 1)]
        public static void Build()
        {
            EnsureAssets();
            GuardTestSceneBuilder.Build();   // Emrecan's museum, guards, cameras, relic spawner
            var scene = SceneManager.GetActiveScene();
            if (scene.path != EmrecanScene)
            {
                Debug.LogError("[Kartal] Guard test scene was not built (save dialog cancelled?).");
                return;
            }
            Convert();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(EmrecanScene, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Kartal] Built {ScenePath}. Press Play.");
        }

        /// <summary>Batch mode entry: -executeMethod Vaultlight.Core.EditorTools.KartalSceneBuilder.BuildBatch</summary>
        public static void BuildBatch()
        {
            Build();
            Debug.Log(File.Exists(ScenePath) ? "#KARTAL_BUILD_OK" : "#KARTAL_BUILD_FAILED");
        }

        [MenuItem("Vaultlight/Create Kartal Config Assets", priority = 2)]
        public static void EnsureAssets()
        {
            Directory.CreateDirectory(ConfigDir);
            AssetDatabase.Refresh();

            LoadOrCreate<PlayerConfig>(PlayerConfigPath, _ => { });
            LoadOrCreate<RunConfig>(RunConfigPath, _ => { });

            var normal = AssetDatabase.LoadAssetAtPath<GuardConfig>(GuardNormalPath);
            if (normal == null)
            {
                normal = ScriptableObject.CreateInstance<GuardConfig>();
                int occ = LayerMask.NameToLayer("Occluders");
                if (occ >= 0) normal.occluderMask = 1 << occ;
                AssetDatabase.CreateAsset(normal, GuardNormalPath);
            }
            var easy = GuardVariant(normal, GuardEasyPath, 0.85f);
            var hard = GuardVariant(normal, GuardHardPath, 1.15f);

            Preset(DifficultyPaths[0], "Easy", "Slower guards (x0.85), 5 coins, 3 EMPs, heat cools down after 30 s.", easy, 5, 3, 30f);
            Preset(DifficultyPaths[1], "Normal", "The intended night: 3 coins, 2 EMPs, heat cools down after 45 s.", normal, 3, 2, 45f);
            Preset(DifficultyPaths[2], "Hard", "Faster guards (x1.15), 2 coins, 1 EMP, heat stays for 70 s.", hard, 2, 1, 70f);
            AssetDatabase.SaveAssets();
        }

        static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            init(a);
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static GuardConfig GuardVariant(GuardConfig normal, string path, float speed)
        {
            var g = AssetDatabase.LoadAssetAtPath<GuardConfig>(path);
            if (g != null) return g;
            g = Object.Instantiate(normal);
            g.patrolSpeed = normal.patrolSpeed * speed;
            g.investigateSpeed = normal.investigateSpeed * speed;
            g.chaseSpeed = normal.chaseSpeed * speed;
            AssetDatabase.CreateAsset(g, path);
            return g;
        }

        static void Preset(string path, string name, string desc, GuardConfig cfg, int coins, int emps, float cooldown)
        {
            var p = AssetDatabase.LoadAssetAtPath<DifficultyPreset>(path);
            bool create = p == null;
            if (create) p = ScriptableObject.CreateInstance<DifficultyPreset>();
            if (!create) return;   // keep tuning done in the inspector
            p.displayName = name; p.description = desc; p.guardConfig = cfg;
            p.coins = coins; p.emps = emps; p.heatCooldownSeconds = cooldown;
            AssetDatabase.CreateAsset(p, path);
        }

        // ======================= scene conversion =======================

        static void Convert()
        {
            var playerCfg = AssetDatabase.LoadAssetAtPath<PlayerConfig>(PlayerConfigPath);
            var runCfg = AssetDatabase.LoadAssetAtPath<RunConfig>(RunConfigPath);
            var presets = new DifficultyPreset[3];
            for (int i = 0; i < 3; i++) presets[i] = AssetDatabase.LoadAssetAtPath<DifficultyPreset>(DifficultyPaths[i]);
            int occ = LayerMask.NameToLayer("Occluders");

            // ---------- player: debug mover out, real player in ----------
            var player = GameObject.Find("Player");
            Object.DestroyImmediate(player.GetComponent<DebugPlayerMover>());
            Object.DestroyImmediate(player.GetComponent<SimpleLightSampler>());
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerGadgets>();
            var pc = player.AddComponent<PlayerController>();
            pc.Setup(playerCfg, player.transform.Find("Visual"));
            player.AddComponent<PlayerVisibility>().Setup(playerCfg, occ >= 0 ? 1 << occ : 1);
            player.AddComponent<PlayerNoise>();
            player.AddComponent<Interactor>();
            player.AddComponent<CoinThrower>();
            player.AddComponent<EmpGadget>();
            player.AddComponent<PlayerCarry>();

            // ---------- temporary demo loop out, GameManager in ----------
            var demo = GameObject.Find("DemoHeistLoop");
            if (demo != null) Object.DestroyImmediate(demo);

            var exitGo = GameObject.Find("ExitZone");
            var exit = exitGo.AddComponent<ExitZone>();
            exit.Setup(new Vector3(5f, 3f, 3.6f), mainExit: false);

            var systems = new GameObject("GameSystems");
            var applier = systems.AddComponent<DifficultyApplier>();
            applier.SetPresets(presets);
            var dawn = systems.AddComponent<DawnTimer>();
            var gm = systems.AddComponent<GameManager>();
            gm.Setup(runCfg, GameObject.Find("PlayerStart").transform, Object.FindAnyObjectByType<RelicSpawner>(), dawn, applier, fallbackUI: true, askDifficulty: true);

            // ---------- fuse box (temporary until Karahan's Y4 prop) ----------
            var fuse = GameObject.Find("FuseBox");
            if (fuse != null) fuse.AddComponent<FuseBoxInteractable>();

            // ---------- hiding spots (max 6, GDD 4) ----------
            Spot("HidingSpot_StaffLockers", "locker", new Vector3(-19.4f, 1f, -11f), 90f, 1.0f);
            Spot("HidingSpot_WestCase", "display case", new Vector3(-18.8f, 1f, -2f), 90f, 1.0f);
            Spot("HidingSpot_EastCase", "display case", new Vector3(18.8f, 1f, -6f), -90f, 1.0f);
            Spot("HidingSpot_SouthCase", "display case", new Vector3(12.5f, 1f, -13.8f), 0f, 1.0f);
            Spot("HidingSpot_StorageCrates", "crate stack", new Vector3(-6f, 1f, 13.6f), 180f, 1.2f);
            Spot("HidingSpot_DockCrate", "crate", new Vector3(18.6f, 1f, 11.4f), -90f, 1.0f);

            // ---------- squeaky tiles in the doorways ----------
            var tileMat = TileMaterial();
            Tile("SqueakyTile_WestDoor", new Vector3(-8f, 0f, -6.5f), tileMat);
            Tile("SqueakyTile_EastDoor", new Vector3(16f, 0f, -2f), tileMat);
            Tile("SqueakyTile_Storage", new Vector3(1.5f, 0f, 10f), tileMat);
            Tile("SqueakyTile_DockDoor", new Vector3(8f, 0f, 10.5f), tileMat);
        }

        static void Spot(string name, string label, Vector3 pos, float yaw, float front)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            root.AddComponent<HidingSpot>().Setup(label, new Vector3(0f, 0f, front), Vector3.zero);
        }

        static void Tile(string name, Vector3 pos, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.position = pos + Vector3.up * 0.012f;
            g.transform.localScale = new Vector3(1.2f, 0.02f, 1.2f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.AddComponent<SqueakyTile>().Setup(new Vector2(1.2f, 1.2f), 6f);
        }

        static Material TileMaterial()
        {
            const string path = GeneratedDir + "/M_SqueakyTile.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Directory.CreateDirectory(GeneratedDir);
            AssetDatabase.Refresh();
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(lit);
            var c = new Color(0.55f, 0.38f, 0.22f);
            m.color = c;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
