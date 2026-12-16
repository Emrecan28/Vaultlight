// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
// Full-run bot in the real test museum (Test_Kartal.unity, built by Vaultlight > Build Kartal Test Scene):
// start -> pick difficulty -> steal every relic -> escape -> rank screen. Prints #BOT PASS / #BOT FAIL lines.
#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Vaultlight.AI;
using Vaultlight.Core;
using Vaultlight.Player;

public class MuseumRunBotTest
{
    const string ScenePath = "Assets/_Project/Scenes/Test_Kartal.unity";

    Scene _museum;

    /// <summary>Saves what the main camera sees to Logs/BotShots (proof for the report). Skipped without a GPU.</summary>
    static void Shot(string name)
    {
        var cam = Camera.main;
        if (cam == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var rt = new RenderTexture(1280, 720, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        string dir = System.IO.Path.Combine(Application.dataPath, "../Logs/BotShots");
        System.IO.Directory.CreateDirectory(dir);
        string path = System.IO.Path.Combine(dir, name + ".png");
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
        Debug.Log("#BOT shot " + path);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        // Unload the museum so the other PlayMode tests run in a clean scene.
        Time.timeScale = 1f;
        if (_museum.IsValid() && _museum.isLoaded) yield return SceneManager.UnloadSceneAsync(_museum);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator Bot_FullRun_StartToRank()
    {
        if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Build the scene first: Vaultlight > Build Kartal Test Scene");
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
        _museum = SceneManager.GetSceneByPath(ScenePath);
        SceneManager.SetActiveScene(_museum);
        yield return null; yield return null;

        var gm = GameManager.Instance;
        Assert.NotNull(gm, "GameManager in scene");
        Assert.IsNull(Object.FindAnyObjectByType<Vaultlight.AI.DebugTools.DebugPlayerMover>(), "debug player removed");
        Assert.IsNull(Object.FindAnyObjectByType<Vaultlight.AI.DebugTools.DemoHeistLoop>(), "demo loop replaced");
        Assert.IsTrue(gm.ChoosingDifficulty, "difficulty picker first");

        gm.ChooseDifficultyAndStart(DifficultySelection.Normal);
        yield return null;
        Assert.AreEqual(RunState.Playing, gm.State);
        Debug.Log("#BOT PASS start (Normal)");

        var pc = Object.FindAnyObjectByType<PlayerController>();
        var input = pc.GetComponent<PlayerInputReader>();
        input.Bot = new PlayerInputReader.BotInput();
        var spawner = Object.FindAnyObjectByType<RelicSpawner>();
        Assert.AreEqual(3, spawner.Spawned.Count, "3 relics spawned");
        float light = pc.GetComponent<GuardTarget>().LightValue;
        Debug.Log($"#BOT light at start {light:0.00} (dark staff-room corner)");
        Assert.Less(light, 0.2f, "start corner should be dark (about 0.1)");
        yield return new WaitForSeconds(0.5f);
        Shot("01_start_dark_corner");

        // Let the guards be: the bot only teleports next to each relic and holds Interact.
        for (int attempt = 0; attempt < 4 && gm.Relics < 3; attempt++)
        {
            foreach (var go in spawner.Spawned)
            {
                if (go == null) continue;
                var relic = go.GetComponent<RelicPickup>();
                if (relic == null || relic.Taken) continue;
                Vector3 p = relic.Position;
                pc.TeleportTo(new Vector3(p.x + 0.9f, 1.05f, p.z));
                yield return new WaitForSeconds(0.1f);
                input.Bot.interact = true;
                yield return new WaitForSeconds(1.25f);
                input.Bot.interact = false;
                yield return null;
                if (gm.Relics == 1 && attempt == 0) { yield return new WaitForSeconds(0.3f); Shot("02_relic_stolen_carry"); }
            }
        }
        Assert.AreEqual(3, gm.Relics, "bot stole every relic");
        Debug.Log($"#BOT PASS relics {gm.Relics}/3, catches {gm.Catches}, alerts {gm.Alerts}");

        var exit = Object.FindAnyObjectByType<ExitZone>();
        pc.TeleportTo(exit.transform.position + Vector3.up * 1.05f);
        for (float t = 0; t < 2f && gm.State == RunState.Playing; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(RunState.Won, gm.State, "escape through the loading dock");
        var r = gm.LastResult;
        Assert.IsTrue(r.escaped);
        Assert.AreNotEqual(0, r.seed);
        Assert.IsFalse(string.IsNullOrEmpty(r.rank));
        Debug.Log($"#BOT PASS rank {r.rank} score {r.score} seed {r.seed} time {r.seconds:0.0}s");

        gm.RestartRun();
        yield return null; yield return null;
        Assert.AreEqual(RunState.Playing, gm.State);
        Assert.AreEqual(0, gm.Relics);
        Assert.AreEqual(3, spawner.Spawned.Count, "relics respawned on restart");
        Debug.Log("#BOT PASS restart");
        Time.timeScale = 1f;
    }
}
#endif
