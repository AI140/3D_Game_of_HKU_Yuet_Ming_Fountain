using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures Resources/UI/WinFx PNGs import as sprites with alpha (transparent black-keyed win clip).
/// </summary>
public static class ImportWinFxSprites
{
    const string Root = "Assets/Resources/UI/WinFx";

    [MenuItem("Tools/Cat/Configure Win FX Sprites")]
    public static void Configure()
    {
        if (!AssetDatabase.IsValidFolder(Root))
        {
            EditorUtility.DisplayDialog("Win FX", "Missing folder:\n" + Root, "OK");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Root });
        int n = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            n++;
        }

        EditorUtility.DisplayDialog("Win FX", "Configured " + n + " frames under\n" + Root, "OK");
    }

    [InitializeOnLoadMethod]
    static void AutoConfigureOnce()
    {
        if (!AssetDatabase.IsValidFolder(Root))
            return;
        string marker = Root + "/import_done.txt";
        if (System.IO.File.Exists(marker))
            return;

        ConfigureQuiet();
        System.IO.File.WriteAllText(marker, "ok");
        AssetDatabase.ImportAsset(marker);
    }

    static void ConfigureQuiet()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Root });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;
            bool dirty =
                importer.textureType != TextureImporterType.Sprite ||
                !importer.alphaIsTransparency ||
                importer.mipmapEnabled;
            if (!dirty)
                continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
