using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Turns the rectangular red-brick WB_Ground into the largest inscribed ellipse,
/// surrounds it with CampusGrass lawn, and plants tree billboards on the rim.
/// Prefers Casual GUI (WiWi Cat) tree sprites when that pack is imported:
/// https://assetstore.unity.com/packages/2d/gui/casual-gui-wiwi-cat-327331
/// </summary>
public static class EllipsePlazaSetup
{
    const string RootName = "EllipsePlaza";
    const string BrickName = "EllipseBrickFloor";
    const string GrassName = "EllipseGrassLawn";
    const string TreesName = "EllipseBoundaryTrees";
    const string BrickMatPath = "Assets/Environments/YuetMingFountain/Materials/Ground_Brick_Red_2m.mat";
    const string GrassMatPath = "Assets/Environments/Ground/CampusGrass.mat";
    const int EllipseSegments = 64;
    const float BrickLift = 0.02f;
    const float GrassSink = 0.03f;
    const float GrassScale = 2.4f; // times brick AABB size
    const int TreeCount = 28;
    const float TreeHeight = 3.2f;
    const float TreeOutset = 1.15f; // multiply ellipse radii so trees sit just outside brick

    [MenuItem("Tools/Cat/Revert Ellipse Plaza (restore brick)")]
    public static void RevertMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Ellipse Plaza",
                "请先退出 Play Mode，再还原场景。",
                "OK");
            return;
        }

        string report = Revert();
        FocusSceneOnPlaza();
        EditorUtility.DisplayDialog("Ellipse Plaza", report, "OK");
    }

    public static string Revert()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return "请先退出 Play Mode。";

        int removed = 0;
        GameObject root = GameObject.Find(RootName);
        if (root != null)
        {
            Undo.DestroyObjectImmediate(root);
            removed++;
        }

        // Also remove orphans if renamed / leftover
        string[] orphanNames = { BrickName, GrassName, TreesName };
        for (int i = 0; i < orphanNames.Length; i++)
        {
            GameObject go = GameObject.Find(orphanNames[i]);
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }

        Transform groundXf = FindWbGround();
        if (groundXf != null)
        {
            foreach (Renderer r in groundXf.GetComponentsInChildren<Renderer>(true))
            {
                Undo.RecordObject(r, "Restore rect brick");
                r.enabled = true;
            }
            foreach (Collider c in groundXf.GetComponentsInChildren<Collider>(true))
            {
                Undo.RecordObject(c, "Restore rect brick collider");
                c.enabled = true;
            }
        }

        string meshPath = "Assets/Environments/YuetMingFountain/EllipseBrickFloor.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            AssetDatabase.DeleteAsset(meshPath);

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();

        return removed > 0 || groundXf != null
            ? "已还原：删除椭圆广场/草坪/树，并重新启用原来的矩形红砖 WB_Ground。\n请确认 Scene 已保存。"
            : "未找到 EllipsePlaza；已尽量恢复 WB_Ground 显示。";
    }

    [MenuItem("Tools/Cat/Build Ellipse Plaza + Grass + Trees")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            bool stop = EditorUtility.DisplayDialog(
                "Ellipse Plaza",
                "当前在 Play Mode，无法写入场景。\n要先停止 Play 再生成椭圆广场吗？",
                "停止并生成",
                "取消");
            if (!stop)
                return;
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () =>
            {
                string delayedReport = Build();
                FocusSceneOnPlaza();
                EditorUtility.DisplayDialog("Ellipse Plaza", delayedReport, "OK");
            };
            return;
        }

        string report = Build();
        FocusSceneOnPlaza();
        EditorUtility.DisplayDialog("Ellipse Plaza", report, "OK");
    }

    [MenuItem("Tools/Cat/Focus Scene on Plaza (Origin)")]
    public static void FocusSceneOnPlaza()
    {
        GameObject target =
            GameObject.Find(RootName) ??
            GameObject.Find(BrickName) ??
            GameObject.Find("Yuet_Ming_Fountain") ??
            GameObject.Find("WB_Ground");

        Vector3 pivot = Vector3.zero;
        float size = 40f;

        if (target != null)
        {
            Selection.activeGameObject = target;
            Bounds b = GetWorldBounds(target);
            if (b.size.sqrMagnitude > 0.01f)
            {
                pivot = b.center;
                size = Mathf.Max(b.size.x, b.size.z, b.size.y) * 1.35f;
            }
            else
            {
                pivot = target.transform.position;
            }
        }

        SceneView view = SceneView.lastActiveSceneView;
        if (view == null && SceneView.sceneViews.Count > 0)
            view = SceneView.sceneViews[0] as SceneView;
        if (view == null)
        {
            EditorUtility.DisplayDialog(
                "Scene View",
                "没有打开的 Scene 窗口。\n请先打开 Window → General → Scene，再运行本菜单。",
                "OK");
            return;
        }

        view.LookAt(pivot, Quaternion.Euler(55f, -35f, 0f), size);
        view.orthographic = false;
        view.Repaint();
        EditorGUIUtility.PingObject(target);
        Debug.Log("[EllipsePlaza] Scene view focused at " + pivot + " size=" + size +
                  (target != null ? (" target=" + target.name) : " (world origin)"));
    }

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return "请先退出 Play Mode，再运行 Tools/Cat/Build Ellipse Plaza + Grass + Trees。";

        Transform groundXf = FindWbGround();
        if (groundXf == null)
            return "找不到 WB_Ground。请确认场景里有 Yuet_Ming_Fountain / WB_Ground。";

        Bounds b = GetWorldBounds(groundXf.gameObject);
        Vector3 center = b.center;
        float radiusX = b.extents.x;
        float radiusZ = b.extents.z;
        float y = b.max.y;

        if (radiusX < 0.5f || radiusZ < 0.5f)
            return "WB_Ground bounds 太小: " + b;

        // Hide rectangular brick visual + collider (keep Transform for reference).
        foreach (Renderer r in groundXf.GetComponentsInChildren<Renderer>(true))
        {
            Undo.RecordObject(r, "Hide rect brick");
            r.enabled = false;
        }
        foreach (Collider c in groundXf.GetComponentsInChildren<Collider>(true))
        {
            Undo.RecordObject(c, "Disable rect brick collider");
            c.enabled = false;
        }

        GameObject root = GameObject.Find(RootName);
        if (root != null)
            Undo.DestroyObjectImmediate(root);
        root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Ellipse Plaza");
        root.transform.position = new Vector3(center.x, 0f, center.z);

        Material brickMat = AssetDatabase.LoadAssetAtPath<Material>(BrickMatPath);
        Material grassMat = AssetDatabase.LoadAssetAtPath<Material>(GrassMatPath);

        CreateGrassLawn(root.transform, center, radiusX, radiusZ, y - GrassSink, grassMat);
        CreateEllipseBrick(root.transform, center, radiusX, radiusZ, y + BrickLift, brickMat);
        int trees = CreateBoundaryTrees(root.transform, center, radiusX * TreeOutset, radiusZ * TreeOutset, y);

        // Keep rectangular playable AABB (same as WB_Ground bounds).
        foreach (CatPlayerController cat in Object.FindObjectsOfType<CatPlayerController>())
        {
            Undo.RecordObject(cat, "Ellipse playable bounds");
            cat.boundsMinXZ = new Vector2(center.x - radiusX, center.z - radiusZ);
            cat.boundsMaxXZ = new Vector2(center.x + radiusX, center.z + radiusZ);
            EditorUtility.SetDirty(cat);
        }

        EditorSceneManager.MarkAllScenesDirty();
        return string.Format(
            "椭圆红砖已按 WB_Ground 内切最大椭圆生成。\n" +
            "中心 ({0:0.##}, {1:0.##}) 半径 X={2:0.##} Z={3:0.##}\n" +
            "外围草坪: CampusGrass\n" +
            "边界树: {4} 棵\n\n" +
            "若要用 WiWi Cat 树：把资源包导入工程后，再跑一次本菜单。\n" +
            "https://assetstore.unity.com/packages/2d/gui/casual-gui-wiwi-cat-327331",
            center.x, center.z, radiusX, radiusZ, trees);
    }

    static Transform FindWbGround()
    {
        GameObject fountain = GameObject.Find("Yuet_Ming_Fountain");
        if (fountain != null)
        {
            Transform t = FindChildRecursive(fountain.transform, "WB_Ground");
            if (t != null)
                return t;
        }

        GameObject direct = GameObject.Find("WB_Ground");
        return direct != null ? direct.transform : null;
    }

    static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    static Bounds GetWorldBounds(GameObject go)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        bool any = false;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in rends)
        {
            if (!any)
            {
                b = r.bounds;
                any = true;
            }
            else
                b.Encapsulate(r.bounds);
        }

        if (!any)
        {
            MeshFilter mf = go.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null)
            {
                b = mf.sharedMesh.bounds;
                b.center = go.transform.TransformPoint(b.center);
                b.size = Vector3.Scale(b.size, go.transform.lossyScale);
                any = true;
            }
        }

        return b;
    }

    static void CreateGrassLawn(
        Transform parent,
        Vector3 center,
        float radiusX,
        float radiusZ,
        float y,
        Material mat)
    {
        GameObject grass = GameObject.CreatePrimitive(PrimitiveType.Plane);
        grass.name = GrassName;
        Undo.RegisterCreatedObjectUndo(grass, "Grass lawn");
        grass.transform.SetParent(parent, true);
        // Unity Plane is 10x10 units.
        float worldW = Mathf.Max(radiusX, radiusZ) * 2f * GrassScale;
        float scale = worldW / 10f;
        grass.transform.position = new Vector3(center.x, y, center.z);
        grass.transform.localScale = new Vector3(scale, 1f, scale);

        MeshRenderer mr = grass.GetComponent<MeshRenderer>();
        if (mat != null)
            mr.sharedMaterial = mat;

        // Keep collider so cat doesn't fall through outside brick (still clamped to ellipse).
        MeshCollider mc = grass.GetComponent<MeshCollider>();
        if (mc != null)
            mc.convex = false;
    }

    static void CreateEllipseBrick(
        Transform parent,
        Vector3 center,
        float radiusX,
        float radiusZ,
        float y,
        Material mat)
    {
        Mesh mesh = BuildEllipseMesh(radiusX, radiusZ, EllipseSegments);
        string meshPath = "Assets/Environments/YuetMingFountain/EllipseBrickFloor.asset";
        EnsureFolder("Assets/Environments/YuetMingFountain");
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            mesh = existing;
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        AssetDatabase.SaveAssets();
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        GameObject brick = new GameObject(BrickName);
        Undo.RegisterCreatedObjectUndo(brick, "Ellipse brick");
        brick.transform.SetParent(parent, true);
        brick.transform.position = new Vector3(center.x, y, center.z);

        MeshFilter mf = brick.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = brick.AddComponent<MeshRenderer>();
        if (mat != null)
            mr.sharedMaterial = mat;
        MeshCollider col = brick.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;
        col.convex = false;
    }

    static Mesh BuildEllipseMesh(float radiusX, float radiusZ, int segments)
    {
        var verts = new List<Vector3>(segments + 1);
        var normals = new List<Vector3>(segments + 1);
        var uvs = new List<Vector2>(segments + 1);
        var tris = new List<int>(segments * 3);

        verts.Add(Vector3.zero);
        normals.Add(Vector3.up);
        // UV: map world metres ≈ 2m brick tile (texture name Ground_Brick_Red_2m)
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int i = 0; i < segments; i++)
        {
            float t = (i / (float)segments) * Mathf.PI * 2f;
            float x = Mathf.Cos(t) * radiusX;
            float z = Mathf.Sin(t) * radiusZ;
            verts.Add(new Vector3(x, 0f, z));
            normals.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f + x / 4f, 0.5f + z / 4f));
        }

        for (int i = 0; i < segments; i++)
        {
            int a = 0;
            int b = 1 + i;
            int c = 1 + ((i + 1) % segments);
            tris.Add(a);
            tris.Add(c);
            tris.Add(b);
        }

        Mesh mesh = new Mesh { name = "EllipseBrickFloor" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static int CreateBoundaryTrees(
        Transform parent,
        Vector3 center,
        float radiusX,
        float radiusZ,
        float groundY)
    {
        GameObject folder = new GameObject(TreesName);
        Undo.RegisterCreatedObjectUndo(folder, "Boundary trees");
        folder.transform.SetParent(parent, true);

        Sprite[] sprites = CollectTreeSprites();
        if (sprites.Length == 0)
            return 0;

        for (int i = 0; i < TreeCount; i++)
        {
            float t = (i / (float)TreeCount) * Mathf.PI * 2f;
            // Slight jitter so rim doesn't look mechanical
            float jitter = 0.92f + (Mathf.PerlinNoise(i * 0.37f, 0.2f) * 0.16f);
            float x = center.x + Mathf.Cos(t) * radiusX * jitter;
            float z = center.z + Mathf.Sin(t) * radiusZ * jitter;

            Sprite sp = sprites[i % sprites.Length];
            GameObject tree = new GameObject("Tree_" + i, typeof(SpriteRenderer));
            Undo.RegisterCreatedObjectUndo(tree, "Tree");
            tree.transform.SetParent(folder.transform, true);
            tree.transform.position = new Vector3(x, groundY, z);

            SpriteRenderer sr = tree.GetComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 10;

            // Fit height in world units.
            float spriteH = sp.bounds.size.y;
            tree.transform.localScale = Vector3.one * (TreeHeight / Mathf.Max(0.001f, spriteH));

            // Face outward from plaza center (billboard-ish yaw)
            Vector3 outward = new Vector3(x - center.x, 0f, z - center.z).normalized;
            if (outward.sqrMagnitude > 0.001f)
                tree.transform.rotation = Quaternion.LookRotation(outward, Vector3.up);

            // Lift so sprite sits on ground (pivot often center)
            float halfH = TreeHeight * 0.5f;
            Vector3 p = tree.transform.position;
            p.y = groundY + halfH;
            tree.transform.position = p;
        }

        return TreeCount;
    }

    static Sprite[] CollectTreeSprites()
    {
        var list = new List<Sprite>();

        // 1) Casual GUI (WiWi Cat) — prefer these when imported
        string[] wiwiFolders = AssetDatabase.FindAssets("t:Folder WiWi")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Concat(AssetDatabase.FindAssets("t:Folder Casual GUI")
                .Select(AssetDatabase.GUIDToAssetPath))
            .Concat(new[]
            {
                "Assets/Casual GUI (WiWi Cat)",
                "Assets/WiWi Cat",
                "Assets/CasualGUI_WiWiCat",
                "Assets/SGSky Den Games"
            })
            .Where(AssetDatabase.IsValidFolder)
            .Distinct()
            .ToArray();

        foreach (string folder in wiwiFolders)
            CollectSpritesInFolder(folder, list, preferTreeKeyword: true);

        if (list.Count == 0)
        {
            // Broader WiWi search by asset name
            string[] guids = AssetDatabase.FindAssets("tree t:Sprite");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = path.ToLowerInvariant();
                if (lower.Contains("wiwi") || lower.Contains("casual") && lower.Contains("cat"))
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sp != null)
                        list.Add(sp);
                }
            }
        }

        // 2) Fallback Resources trees
        if (list.Count == 0)
        {
            CollectSpritesInFolder("Assets/Resources/Environments/Trees", list, preferTreeKeyword: false);
            // Also load via Resources at edit time as Texture→Sprite
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Environments/Trees" });
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                EnsureSpriteImport(path);
                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (Object o in assets)
                {
                    Sprite sp = o as Sprite;
                    if (sp != null)
                        list.Add(sp);
                }
                if (list.Count == 0)
                {
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (tex != null)
                    {
                        // Runtime-style fallback not persistable; force sprite import instead.
                    }
                }
            }
        }

        return list.Distinct().ToArray();
    }

    static void CollectSpritesInFolder(string folder, List<Sprite> list, bool preferTreeKeyword)
    {
        if (!AssetDatabase.IsValidFolder(folder))
            return;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            string lowerPath = path.ToLowerInvariant();
            if (preferTreeKeyword)
            {
                if (!(name.Contains("tree") || name.Contains("plant") || name.Contains("bush") ||
                      name.Contains("pine") || name.Contains("oak") || name.Contains("decor") ||
                      lowerPath.Contains("tree") || lowerPath.Contains("nature") || lowerPath.Contains("plant")))
                    continue;
            }

            EnsureSpriteImport(path);
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            bool got = false;
            foreach (Object o in assets)
            {
                Sprite sp = o as Sprite;
                if (sp != null)
                {
                    list.Add(sp);
                    got = true;
                }
            }
            if (!got)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                    list.Add(sp);
            }
        }
    }

    static void EnsureSpriteImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;
        if (importer.textureType == TextureImporterType.Sprite &&
            importer.spriteImportMode == SpriteImportMode.Single)
            return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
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
}
