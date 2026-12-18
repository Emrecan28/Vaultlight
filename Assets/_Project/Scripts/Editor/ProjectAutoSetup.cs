// AI-assisted: Claude, 2026-12-11; reviewed by Emrecan Garip
using UnityEditor;
using UnityEngine;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Runs on every editor load so every teammate gets the same project setup after cloning:
    /// text serialization (mergeable scenes), visible .meta files, and the Occluders layer.
    /// </summary>
    [InitializeOnLoad]
    static class ProjectAutoSetup
    {
        static ProjectAutoSetup()
        {
            EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            if (EditorSettings.serializationMode != SerializationMode.ForceText)
            {
                EditorSettings.serializationMode = SerializationMode.ForceText;
                Debug.Log("[Vaultlight] Asset serialization set to Force Text (git friendly).");
            }
            if (VersionControlSettings.mode != "Visible Meta Files")
                VersionControlSettings.mode = "Visible Meta Files";
            GuardTestSceneBuilder.EnsureLayer("Occluders");
            VaultlightLook.EnsurePipeline();
            WindowsBuild.EnsureBuildScenes();
            OpenTestSceneIfEmpty();
        }

        const string TestScene = "Assets/_Project/Scenes/Test_Emrecan.unity";

        /// <summary>A fresh clone opens on an empty "Untitled" scene. Open (or build) the test scene instead.</summary>
        static void OpenTestSceneIfEmpty()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var active = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path)) return; // user already has a saved scene open
            if (System.IO.File.Exists(WindowsBuild.MainScene))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(WindowsBuild.MainScene);
            else if (System.IO.File.Exists(TestScene))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(TestScene);
            else
                GuardTestSceneBuilder.Build();
        }
    }
}
