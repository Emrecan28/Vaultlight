// Written with Claude; edited by Emrecan Garip: one-click release build for the Uzem submission.
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Vaultlight → Build Windows (Release): ships Museum.unity only, writes Builds/Windows/Vaultlight.exe
    /// and copies README + CREDITS next to it. The API key is never copied; the build folder is git-ignored.
    /// </summary>
    public static class WindowsBuild
    {
        public const string MainScene = "Assets/_Project/Scenes/Museum.unity";
        const string OutDir = "Builds/Windows";

        [MenuItem("Vaultlight/Build Windows (Release)", priority = 40)]
        public static void Build()
        {
            EnsureBuildScenes();
            PlayerSettings.companyName = "Pixel Forge";
            PlayerSettings.productName = "Vaultlight";
            Directory.CreateDirectory(OutDir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = Path.Combine(OutDir, "Vaultlight.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Build] failed: {report.summary.result}, {report.summary.totalErrors} errors");
                return;
            }
            foreach (var f in new[] { "README.md", "CREDITS.md" })
                if (File.Exists(f)) File.Copy(f, Path.Combine(OutDir, f), true);
            string key = Path.Combine(OutDir, LLMDispatcher.KeyFileName);
            if (File.Exists(key)) File.Delete(key); // never ship a key by accident
            Debug.Log($"[Build] OK: {Path.GetFullPath(OutDir)} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime.TotalSeconds:0}s)");
            PackageZip();
            EditorUtility.RevealInFinder(Path.Combine(OutDir, "Vaultlight.exe"));
        }

        /// <summary>Museum.unity first and only; called on editor load too.</summary>
        /// <summary>Uzem deliverable 1: PixelForge_Final_Build.zip next to the build folder, without the
        /// Burst debug folder and without any API key file (the key goes only in the private upload).</summary>
        [MenuItem("Vaultlight/Package Submission Zip", priority = 41)]
        public static void PackageZip()
        {
            string src = Path.GetFullPath(OutDir);
            if (!File.Exists(Path.Combine(src, "Vaultlight.exe"))) { Debug.LogError("[Zip] Build first: Vaultlight → Build Windows (Release)."); return; }
            string zip = Path.GetFullPath("Builds/PixelForge_Final_Build.zip");
            if (File.Exists(zip)) File.Delete(zip);
            int n = 0;
            using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            foreach (var f in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(src.Length + 1).Replace('\\', '/');
                if (rel.Contains("DoNotShip") || rel.EndsWith(LLMDispatcherKeyFile)) continue;
                System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(archive, f, "PixelForge_Vaultlight/" + rel);
                n++;
            }
            Debug.Log($"[Zip] {zip} ({n} files, {new FileInfo(zip).Length / (1024 * 1024)} MB)");
            EditorUtility.RevealInFinder(zip);
        }

        const string LLMDispatcherKeyFile = "vaultlight_api_key.txt";

        public static void EnsureBuildScenes()
        {
            var s = EditorBuildSettings.scenes;
            if (s.Length == 1 && s[0].path == MainScene && s[0].enabled) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        }
    }
}
