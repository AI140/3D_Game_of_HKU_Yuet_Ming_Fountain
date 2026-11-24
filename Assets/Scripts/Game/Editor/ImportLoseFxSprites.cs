using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures Resources/UI/LoseFx PNGs import as sprites with alpha (Time's Up clip).
/// </summary>
public static class ImportLoseFxSprites
{
    const string Root = "Assets/Resources/UI/LoseFx";

    [MenuItem("Tools/Cat/Configure Lose FX Sprites")]
    public static void Configure()
    {
        if (!AssetDatabase.IsValidFolder(Root))
        {
            EditorUtility.DisplayDialog("Lose FX", "Missing folder:\n" + Root, "OK");
            return;
        }

        int n = ConfigureQuiet();
        EditorUtility.DisplayDialog("Lose FX", "Configured " + n + " frames under\n" + Root, "OK");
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

    static int ConfigureQuiet()
    {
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
        return n;
    }
}
