// Written with Claude; edited by Emrecan Garip: integration step that joins every member's systems.
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;
using Vaultlight.Presentation;
using Vaultlight.UI;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Integration pass, run for every game scene (any scene with guards) when it enters Play Mode or a build.
    /// It adds whatever runtime system the scene is missing, so Museum.unity (Karahan), the UI (Nebil) and the
    /// AI (Emrecan) always run together without anyone editing another member's scene by hand:
    /// directors, adaptive difficulty, LLM dispatcher, AI overlay, game manager and the UI root.
    /// The old RadioChatter is removed because the dispatcher now owns radio lines.
    /// </summary>
    public class GameSceneSetup : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report) => Apply(scene, verbose: report != null);

        [MenuItem("Vaultlight/Check Game Scene", priority = 20)]
        static void CheckOpenScene() => Apply(SceneManager.GetActiveScene(), verbose: true, dryRun: true);

        static void Apply(Scene scene, bool verbose, bool dryRun = false)
        {
            if (Object.FindAnyObjectByType<GuardBrain>() == null) return; // menus, empty scenes

            foreach (var rc in Object.FindObjectsByType<RadioChatter>(FindObjectsSortMode.None))
            {
                if (dryRun) { Debug.Log("[Setup] would remove RadioChatter (replaced by LLMDispatcher)"); continue; }
                Object.DestroyImmediate(rc);
            }

            GameObject systems = null;
            T Ensure<T>(string label) where T : Component
            {
                var existing = Object.FindAnyObjectByType<T>();
                if (existing != null) return existing;
                if (dryRun) { Debug.Log($"[Setup] missing {label} (added automatically at play/build)"); return null; }
                if (systems == null) systems = new GameObject("Runtime Systems (auto)");
                if (verbose) Debug.Log($"[Setup] added {label}");
                return systems.AddComponent<T>();
            }

            Ensure<NavMeshBootstrap>("NavMeshBootstrap");
            Ensure<AlertDirector>("AlertDirector");
            Ensure<AdaptiveDifficulty>("AdaptiveDifficulty");
            Ensure<GuardDirector>("GuardDirector");
            Ensure<NoiseRingFX>("NoiseRingFX");
            Ensure<AIDebugOverlay>("AIDebugOverlay");
            Ensure<LLMDispatcher>("LLMDispatcher (AI mode)");
            Ensure<VaultlightUI>("VaultlightUI");

            var gm = Ensure<HeistGameManager>("HeistGameManager");
            if (gm != null)
            {
                if (gm.playerStart == null) gm.playerStart = Find("PlayerStart");
                if (gm.exitZone == null) gm.exitZone = Find("ExitZone") ?? Find("Exit");
                if (gm.playerStart == null || gm.exitZone == null)
                    Debug.LogWarning("[Setup] HeistGameManager needs objects named PlayerStart and ExitZone in the scene.");
            }
            if (GuardTarget.Current == null && Object.FindAnyObjectByType<GuardTarget>() == null)
                Debug.LogWarning("[Setup] No player (GuardTarget) in the scene.");
            if (dryRun) Debug.Log("[Setup] check done.");
        }

        static Transform Find(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }
    }
}
