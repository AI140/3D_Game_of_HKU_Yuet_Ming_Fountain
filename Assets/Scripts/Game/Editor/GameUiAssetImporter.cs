using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures Kenney PNG UI assets import as Sprites for GameHUD.
/// </summary>
public static class GameUiAssetImporter
{
    const string KenneyRoot = "Assets/Resources/UI/Kenney";

    [MenuItem("Tools/Cat/Import Game UI Sprites")]
    public static void ImportAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { KenneyRoot });
        int n = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }
            // 9-slice friendly borders for rectangle buttons
            if (path.Contains("button_rectangle") || path.Contains("input_rectangle"))
            {
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    dirty = true;
                }
                Vector4 border = new Vector4(24, 24, 24, 24);
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    dirty = true;
                }
            }

            if (dirty)
            {
                importer.SaveAndReimport();
                n++;
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Game UI", "Configured " + n + " Kenney sprites for UI.", "OK");
    }

    [InitializeOnLoadMethod]
    static void AutoImportOnce()
    {
        // Quietly ensure sprites exist after assets land in the project.
        EditorApplication.delayCall += () =>
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/UI/Kenney"))
                return;
            string marker = "Assets/Resources/UI/Kenney/import_done.txt";
            if (System.IO.File.Exists(marker))
                return;
            ImportAllQuiet();
            System.IO.File.WriteAllText(marker, "Kenney sprites imported as UI sprites.");
            AssetDatabase.ImportAsset(marker);
        };
    }

    static void ImportAllQuiet()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { KenneyRoot });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            if (path.Contains("button_rectangle") || path.Contains("input_rectangle"))
                importer.spriteBorder = new Vector4(24, 24, 24, 24);
            importer.SaveAndReimport();
        }
    }
}
