using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for CartoonCat.fbx. Clip filtering is done in Setup
/// (more reliable on Tuanjie / async import) — here we only set rig defaults.
/// </summary>
public class CartoonCatImportProcessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.Contains("/CartoonCat/") || !path.EndsWith("CartoonCat.fbx"))
            return;

        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        importer.resampleCurves = true;
    }
}
