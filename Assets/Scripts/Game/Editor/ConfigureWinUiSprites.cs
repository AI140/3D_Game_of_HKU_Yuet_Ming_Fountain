using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports WinItems + PastelPop Cards as UI sprites for the victory screen.
/// Runs once after domain reload if new textures still need Sprite import settings.
/// </summary>
[InitializeOnLoad]
public static class ConfigureWinUiSprites
{
    const string WinItemsRoot = "Assets/Resources/UI/WinItems";
    const string CardsRoot = "Assets/Resources/UI/PastelPop/Cards";
    const string VictoryPanel = "Assets/Resources/UI/PastelPop/Panels/panel_victory.png";
    const string PrefKey = "ConfigureWinUiSprites.Done.v1";

    static ConfigureWinUiSprites()
    {
        EditorApplication.delayCall += AutoConfigureIfNeeded;
    }

    [MenuItem("Tools/Cat/Configure Win UI Sprites")]
    public static void Configure()
    {
        int n = ConfigureAll();
        EditorPrefs.SetBool(PrefKey, true);
        EditorUtility.DisplayDialog(
            "Win UI Sprites",
            "Configured " + n + " textures as sprites.\n\n" + WinItemsRoot + "\n" + CardsRoot,
            "OK");
    }

    static void AutoConfigureIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        // Always ensure WinItems are sprites — cheap if already correct.
        ConfigureAll();
        EditorPrefs.SetBool(PrefKey, true);
    }

    static int ConfigureAll()
    {
        int n = 0;
        n += ConfigureFolder(WinItemsRoot);
        n += ConfigureFolder(CardsRoot);
        if (ConfigureTexture(VictoryPanel))
            n++;
        AssetDatabase.SaveAssets();
        return n;
    }

    static int ConfigureFolder(string root)
    {
        if (!AssetDatabase.IsValidFolder(root))
            return 0;

        int count = 0;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { root });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (ConfigureTexture(path))
                count++;
        }
        return count;
    }

    static bool ConfigureTexture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return false;

        bool needs =
            importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            importer.mipmapEnabled ||
            !importer.alphaIsTransparency;

        if (!needs)
            return false;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = Vector4.zero;
        importer.SaveAndReimport();
        return true;
    }
}
