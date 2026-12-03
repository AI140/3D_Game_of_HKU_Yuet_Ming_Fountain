using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildMacOSPlayer
{
    const string LogoPath = "Assets/UI/Icons/GameLogo.png";

    // Exact ambient-probe + indirect-specular floats from the known-good
    // Nov 24 Desktop "Meow's Fountain Scanvenger.app" level0 RenderSettings.
    static readonly float[] Nov24ProbeAndSpecular =
    {
        // 27 SH coeffs (R9, G9, B9)
        0.4510842263698578f, 0.1279294490814209f, 0.059688203036785126f,
        0.2640652358531952f, 0.07213269919157028f, 0.01280338317155838f,
        -0.01694326288998127f, 0.06585293263196945f, 0.12156958878040314f,
        0.4340701997280121f, 0.13747042417526245f, 0.038083940744400024f,
        0.17471925914287567f, 0.058063801378011703f, 0.008358493447303772f,
        -0.013017866760492325f, 0.0421362966299057f, 0.09375180304050446f,
        0.6566132307052612f, 0.23470374941825867f, 0.022943243384361267f,
        0.1417517364025116f, 0.06029369682073593f, 0.005327682942152023f,
        -0.015601985156536102f, 0.027653275057673454f, 0.10012748837471008f,
        // IndirectSpecularColor RGB + A
        0.4510842263698578f, 0.4340701997280121f, 0.6566132307052612f, 1f,
    };

    public static void Build()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outDir = Path.Combine(projectRoot, "Builds", "macOS");
        string appPath = Path.Combine(outDir, "Meow's Fountain Scavenger.app");

        if (!Directory.Exists(outDir))
            Directory.CreateDirectory(outDir);
        if (Directory.Exists(appPath))
            Directory.Delete(appPath, true);

        AssetDatabase.Refresh();
        EnsureLogoImported();
        AssignPlayerIcon();

        // Match the known-good Nov 24 macOS pack display path (Editor/native fullscreen).
        // Windowed 1280x720 was added for Windows quit/minimize and changed Mac look.
        PlayerSettings.productName = "Meow's Fountain Scavenger";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;

        EditorUserBuildSettings.SwitchActiveBuildTarget(
            BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);

        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                scenes.Add(s.path);
        }

        if (scenes.Count == 0)
        {
            Debug.LogError("[BuildMacOSPlayer] No enabled scenes in Build Settings.");
            EditorApplication.Exit(1);
            return;
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = appPath,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.CleanBuildCache
        };

        // Best-effort: open the main scene so skybox ambient/reflections can be
        // generated before packaging (batchmode -nographics often leaves them zero).
        try
        {
            if (scenes.Count > 0)
            {
                var setup = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    scenes[0], UnityEditor.SceneManagement.OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(setup);
                Debug.Log("[BuildMacOSPlayer] Updated environment lighting for " + scenes[0]);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BuildMacOSPlayer] Environment update skipped: " + e.Message);
        }

        Debug.Log("[BuildMacOSPlayer] Building scenes: " + string.Join(", ", scenes));
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        bool hasIcon = File.Exists(Path.Combine(appPath, "Contents/Resources/PlayerIcon.icns"));
        bool probePatched = false;
        if (summary.result == BuildResult.Succeeded)
            probePatched = PatchLevel0AmbientProbe(appPath);

        Debug.Log(string.Format(
            "[BuildMacOSPlayer] result={0} errors={1} warnings={2} sizeMB={3:F1} path={4} hasIcon={5} probePatched={6}",
            summary.result, summary.totalErrors, summary.totalWarnings,
            summary.totalSize / (1024.0 * 1024.0), summary.outputPath, hasIcon, probePatched));

        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>
    /// batchmode -nographics leaves RenderSettings.ambientProbe / IndirectSpecular
    /// at zero in level0. Inject the Nov 24 known-good values after BuildPlayer.
    /// </summary>
    static bool PatchLevel0AmbientProbe(string appPath)
    {
        string level0 = Path.Combine(appPath, "Contents/Resources/Data/level0");
        if (!File.Exists(level0))
        {
            Debug.LogError("[BuildMacOSPlayer] level0 missing, cannot patch ambient probe.");
            return false;
        }

        byte[] data = File.ReadAllBytes(level0);
        // Anchor on unique fog color from MainScene RenderSettings.
        byte[] fog = ConcatFloats(0.72f, 0.82f, 0.9f, 1f);
        int fogAt = IndexOf(data, fog);
        if (fogAt < 0)
        {
            Debug.LogError("[BuildMacOSPlayer] Could not locate RenderSettings fog color in level0.");
            return false;
        }

        // In the serialized RenderSettings blob, fog RGBA starts at float index 1,
        // ambient probe at float index 46, indirect specular at float index 79.
        int probeAt = fogAt + (46 - 1) * 4;
        int specularAt = fogAt + (79 - 1) * 4;
        if (specularAt + 16 > data.Length)
        {
            Debug.LogError("[BuildMacOSPlayer] level0 too small for ambient probe patch.");
            return false;
        }

        WriteFloats(data, probeAt, Nov24ProbeAndSpecular, 0, 27);
        WriteFloats(data, specularAt, Nov24ProbeAndSpecular, 27, 4);
        File.WriteAllBytes(level0, data);
        Debug.Log("[BuildMacOSPlayer] Patched Nov24 ambient probe into level0.");
        return true;
    }

    static byte[] ConcatFloats(params float[] values)
    {
        byte[] bytes = new byte[values.Length * 4];
        for (int i = 0; i < values.Length; i++)
        {
            byte[] part = BitConverter.GetBytes(values[i]);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(part);
            Buffer.BlockCopy(part, 0, bytes, i * 4, 4);
        }
        return bytes;
    }

    static void WriteFloats(byte[] data, int offset, float[] src, int srcIndex, int count)
    {
        for (int i = 0; i < count; i++)
        {
            byte[] part = BitConverter.GetBytes(src[srcIndex + i]);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(part);
            Buffer.BlockCopy(part, 0, data, offset + i * 4, 4);
        }
    }

    static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (int i = 0; i <= haystack.Length - needle.Length; i++)
        {
            bool ok = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    ok = false;
                    break;
                }
            }
            if (ok)
                return i;
        }
        return -1;
    }

    static void EnsureLogoImported()
    {
        if (!File.Exists(LogoPath))
        {
            Debug.LogError("[BuildMacOSPlayer] Missing logo at " + LogoPath);
            return;
        }

        var importer = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(LogoPath, ImportAssetOptions.ForceUpdate);
            importer = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
        }

        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
    }

    static void AssignPlayerIcon()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
        if (tex == null)
        {
            Debug.LogError("[BuildMacOSPlayer] Failed to load GameLogo texture.");
            return;
        }

        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { tex });
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { tex });
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildMacOSPlayer] Assigned player icon: " + LogoPath);
    }
}
