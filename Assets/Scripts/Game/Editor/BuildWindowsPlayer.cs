using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindowsPlayer
{
    public static void Build()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string windowsRoot = Path.Combine(projectRoot, "Builds", "Windows");
        string outDir = Path.Combine(windowsRoot, "Meow's Fountain Scanvenger - Windows");
        string exePath = Path.Combine(outDir, "Meow's Fountain Scavenger.exe");

        if (Directory.Exists(outDir))
            Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        string library = Path.Combine(projectRoot, "Library");
        string[] cacheDirs =
        {
            Path.Combine(library, "PlayerDataCache"),
            Path.Combine(library, "BuildPlayerData"),
            Path.Combine(library, "Bee", "artifacts")
        };
        foreach (string dir in cacheDirs)
        {
            try
            {
                if (Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BuildWindowsPlayer] Cache clean skipped for " + dir + ": " + e.Message);
            }
        }

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;

        EditorUserBuildSettings.SwitchActiveBuildTarget(
            BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                scenes.Add(s.path);
        }

        if (scenes.Count == 0)
        {
            Debug.LogError("[BuildWindowsPlayer] No enabled scenes in Build Settings.");
            EditorApplication.Exit(1);
            return;
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CleanBuildCache
        };

        Debug.Log("[BuildWindowsPlayer] Building scenes: " + string.Join(", ", scenes));
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log(string.Format(
            "[BuildWindowsPlayer] result={0} errors={1} warnings={2} sizeMB={3:F1} path={4}",
            summary.result, summary.totalErrors, summary.totalWarnings,
            summary.totalSize / (1024.0 * 1024.0), summary.outputPath));

        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
