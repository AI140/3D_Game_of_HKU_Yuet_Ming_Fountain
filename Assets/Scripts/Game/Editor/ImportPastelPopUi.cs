using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports Pastel Pop UI Kit (https://nibstudio.itch.io/pastel-pop-ui-kit)
/// into Assets/Resources/UI/PastelPop for GameHUD.
/// </summary>
public static class ImportPastelPopUi
{
    const string DestRoot = "Assets/Resources/UI/PastelPop";

    [MenuItem("Tools/Cat/Import Pastel Pop UI (from Downloads)")]
    public static void ImportFromDownloads()
    {
        string downloads = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        downloads = Path.Combine(downloads, "Downloads");

        string zip = Directory.Exists(downloads)
            ? Directory.GetFiles(downloads, "*PastelPop*.zip")
                .Concat(Directory.GetFiles(downloads, "*pastel*pop*.zip"))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault()
            : null;

        if (string.IsNullOrEmpty(zip) || !File.Exists(zip))
        {
            EditorUtility.DisplayDialog(
                "Pastel Pop UI",
                "在 Downloads 里没找到 PastelPop*.zip。\n\n" +
                "1) 打开 https://nibstudio.itch.io/pastel-pop-ui-kit\n" +
                "2) Download Now，价格填 0\n" +
                "3) 下载完成后再次运行本菜单",
                "OK");
            return;
        }

        ImportZip(zip);
    }

    [MenuItem("Tools/Cat/Import Pastel Pop UI (pick zip)")]
    public static void ImportPickZip()
    {
        string zip = EditorUtility.OpenFilePanel("Select PastelPop_UI_Kit zip", "", "zip");
        if (string.IsNullOrEmpty(zip))
            return;
        ImportZip(zip);
    }

    [MenuItem("Tools/Cat/Configure Pastel Pop Sprites")]
    public static void ConfigureExisting()
    {
        if (!AssetDatabase.IsValidFolder(DestRoot))
        {
            EditorUtility.DisplayDialog("Pastel Pop UI", "Folder missing:\n" + DestRoot, "OK");
            return;
        }

        EnsureFolder(DestRoot + "/HUD");
        ConfigureSprites(DestRoot);
        EditorUtility.DisplayDialog("Pastel Pop UI", "Configured sprites under\n" + DestRoot, "OK");
    }

    static void ImportZip(string zipPath)
    {
        string temp = Path.Combine(Path.GetTempPath(), "PastelPopImport_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);

        try
        {
            ZipFile.ExtractToDirectory(zipPath, temp);

            EnsureFolder(DestRoot);
            EnsureFolder(DestRoot + "/Panels");
            EnsureFolder(DestRoot + "/Buttons");
            EnsureFolder(DestRoot + "/Popups");
            EnsureFolder(DestRoot + "/HUD");

            int copied = 0;
            foreach (string file in Directory.GetFiles(temp, "*.png", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(file).ToLowerInvariant();
                string rel = file.Replace('\\', '/').ToLowerInvariant();

                // Prefer 2x assets when available.
                bool is2x = rel.Contains("/2x/") || rel.Contains("_2x") || rel.Contains("@2x");
                bool is3x = rel.Contains("/3x/") || rel.Contains("_3x") || rel.Contains("@3x");
                if (is3x)
                    continue; // keep pack smaller; 2x is enough

                string bucket = null;
                if (rel.Contains("/panel") || name.Contains("panel") || name.Contains("card") || name.Contains("modal"))
                    bucket = "Panels";
                else if (rel.Contains("/popup") || name.Contains("popup") || name.Contains("dialog") || name.Contains("toast"))
                    bucket = "Popups";
                else if (rel.Contains("/hud") || name.StartsWith("hud_"))
                    bucket = "HUD";
                else if (rel.Contains("/button") || name.StartsWith("button") || name.Contains("btn_") || name.Contains("cta"))
                    bucket = "Buttons";
                else
                    continue;

                // Skip 1x if a same-named 2x will also exist — still copy all matching; GameHUD picks best.
                if (!is2x && (rel.Contains("/1x/") || rel.Contains("_1x")))
                {
                    // still allow if no scale folder
                }

                string destName = Path.GetFileName(file);
                // Prefix with scale hint for easier picking
                if (is2x && !destName.Contains("2x"))
                    destName = "2x_" + destName;

                string dest = Path.Combine(DestRoot, bucket, destName).Replace('\\', '/');
                File.Copy(file, dest, true);
                copied++;
            }

            AssetDatabase.Refresh();
            ConfigureSprites(DestRoot);

            EditorUtility.DisplayDialog(
                "Pastel Pop UI",
                "Imported from:\n" + zipPath + "\n\nCopied " + copied + " PNGs into\n" + DestRoot,
                "OK");
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { /* ignore */ }
        }
    }

    static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
            return;
        string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        string name = Path.GetFileName(assetPath);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void ConfigureSprites(string root)
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { root });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;

            string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            // Unity border = (L, B, R, T); Pastel metadata nine_slice is [L, T, R, B].
            Vector4 border = new Vector4(32f, 32f, 32f, 32f);
            if (file.Contains("panel_modal"))
                border = new Vector4(26f, 26f, 26f, 60f);
            else if (file.Contains("button_cta_yellow"))
                border = new Vector4(40f, 42f, 40f, 40f);
            else if (file.Contains("button_primary_") && file.Contains("_lg_"))
                border = new Vector4(32f, 34f, 32f, 32f);
            else if (file.StartsWith("toast_") || file.StartsWith("hud_"))
                border = new Vector4(24f, 24f, 24f, 24f);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
    }
}
