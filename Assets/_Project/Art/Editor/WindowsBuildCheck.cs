// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Vaultlight.Level.EditorTools
{
    /// <summary>Checks that the game builds as a Windows player (guide requirement G1). Output goes outside the repository.
    /// Run: Unity -batchmode -executeMethod Vaultlight.Level.EditorTools.WindowsBuildCheck.Build -buildOutput C:/path/Vaultlight.exe</summary>
    public static class WindowsBuildCheck
    {
        public static void Build()
        {
            string output = "Builds/VaultlightCheck/Vaultlight.exe";
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-buildOutput");
            if (i >= 0 && i + 1 < args.Length) output = args[i + 1];
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            Debug.Log($"[Vaultlight/Karahan] Build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
