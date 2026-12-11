// AI-assisted: Claude, 2026-12-11; reviewed by <member>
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
        }
    }
}
