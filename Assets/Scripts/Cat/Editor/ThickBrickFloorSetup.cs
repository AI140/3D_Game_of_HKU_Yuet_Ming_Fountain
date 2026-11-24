using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Replaces thin WB_Ground with a true rounded-rectangle brick prism (1m thick).
/// </summary>
public static class ThickBrickFloorSetup
{
    const string ThickName = "ThickRedBrickFloor";
    const string BrickMatPath = "Assets/Environments/YuetMingFountain/Materials/Ground_Brick_Red_2m.mat";
    const string MeshPath = "Assets/Environments/YuetMingFountain/ThickRedBrickRounded.asset";
    const string LegacyMeshPath = "Assets/Environments/YuetMingFountain/ThickRedBrickFloor.asset";
    const float Thickness = 1f;
    /// <summary>Corner radius as fraction of shorter half-extent. ~0.38 reads as a clear rounded rect.</summary>
    const float CornerRadiusRatio = 0.38f;
    const int CornerSegments = 16;

    [MenuItem("Tools/Cat/Build 1m Thick Red Brick Floor")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Thick Brick", "请先退出 Play Mode。", "OK");
            return;
        }
        EditorUtility.DisplayDialog("Thick Brick", Build(), "OK");
    }

    [MenuItem("Tools/Cat/Revert Thick Red Brick Floor")]
    public static void RevertMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Thick Brick", "请先退出 Play Mode。", "OK");
            return;
        }
        EditorUtility.DisplayDialog("Thick Brick", Revert(), "OK");
    }

    public static string Revert()
    {
        GameObject thick = GameObject.Find(ThickName);
        if (thick != null)
            Undo.DestroyObjectImmediate(thick);

        Transform groundXf = FindWbGround();
        if (groundXf != null)
        {
            foreach (Renderer r in groundXf.GetComponentsInChildren<Renderer>(true))
            {
                Undo.RecordObject(r, "Restore thin brick");
                r.enabled = true;
            }
            foreach (Collider c in groundXf.GetComponentsInChildren<Collider>(true))
            {
                Undo.RecordObject(c, "Restore thin brick collider");
                c.enabled = true;
            }
        }

        if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null)
            AssetDatabase.DeleteAsset(MeshPath);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(LegacyMeshPath) != null)
            AssetDatabase.DeleteAsset(LegacyMeshPath);

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        return "已还原薄红砖 WB_Ground。";
    }

    public static string Build()
    {
        Transform groundXf = FindWbGround();
        if (groundXf == null)
            return "找不到 WB_Ground。";

        Bounds b = GetWorldBounds(groundXf.gameObject);
        Vector3 center = b.center;
        float halfW = b.extents.x;
        float halfH = b.extents.z;
        float topY = b.max.y;
        if (halfW < 0.5f || halfH < 0.5f)
            return "WB_Ground bounds 太小: " + b;

        float cornerR = Mathf.Min(halfW, halfH) * CornerRadiusRatio;

        // Nuke any previous thick floor + old rectangular mesh assets.
        GameObject old = GameObject.Find(ThickName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(LegacyMeshPath) != null)
            AssetDatabase.DeleteAsset(LegacyMeshPath);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null)
            AssetDatabase.DeleteAsset(MeshPath);

        foreach (Renderer r in groundXf.GetComponentsInChildren<Renderer>(true))
        {
            Undo.RecordObject(r, "Hide thin brick");
            r.enabled = false;
        }
        foreach (Collider c in groundXf.GetComponentsInChildren<Collider>(true))
        {
            Undo.RecordObject(c, "Disable thin brick collider");
            c.enabled = false;
        }

        Mesh mesh = BuildRoundedRectPrism(halfW, halfH, cornerR, Thickness, CornerSegments);
        AssetDatabase.CreateAsset(mesh, MeshPath);
        AssetDatabase.SaveAssets();
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);

        // Sanity: rounded mesh must NOT place a top vertex on the AABB corner.
        float sharpDist = MinDistToSharpCorner(mesh, halfW, halfH);
        if (sharpDist < cornerR * 0.35f)
            return "圆角网格生成失败（仍碰到直角点）。sharpDist=" + sharpDist;

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(BrickMatPath);
        GameObject go = new GameObject(ThickName);
        Undo.RegisterCreatedObjectUndo(go, "Thick rounded brick");
        go.transform.position = new Vector3(center.x, topY, center.z);

        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        if (mat != null)
            mr.sharedMaterial = mat;
        MeshCollider col = go.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;
        col.convex = false;

        foreach (CatPlayerController cat in Object.FindObjectsOfType<CatPlayerController>())
        {
            Undo.RecordObject(cat, "Thick brick bounds");
            cat.boundsMinXZ = new Vector2(center.x - halfW, center.z - halfH);
            cat.boundsMaxXZ = new Vector2(center.x + halfW, center.z + halfH);
            EditorUtility.SetDirty(cat);
        }

        Selection.activeGameObject = go;
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            // Top-down full silhouette so rounding is obvious.
            view.orthographic = true;
            view.LookAt(go.transform.position, Quaternion.Euler(90f, 0f, 0f), Mathf.Max(halfW, halfH) * 1.6f);
            view.Repaint();
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        return string.Format(
            "已重建为圆角矩形厚板（非长方体）。\n厚度 {0:0.##}m，圆角 R={1:0.##}m\n顶面 y={2:0.##}，平面 {3:0.##}x{4:0.##}\n校验: 距直角点最近顶点 {5:0.##}m（应明显大于0）",
            Thickness, cornerR, topY, halfW * 2f, halfH * 2f, sharpDist);
    }

    static float MinDistToSharpCorner(Mesh mesh, float halfW, float halfH)
    {
        float min = float.MaxValue;
        Vector3[] verts = mesh.vertices;
        Vector2 sharp = new Vector2(halfW, halfH);
        for (int i = 0; i < verts.Length; i++)
        {
            if (verts[i].y > -0.01f)
            {
                float d = Vector2.Distance(new Vector2(Mathf.Abs(verts[i].x), Mathf.Abs(verts[i].z)), sharp);
                if (d < min)
                    min = d;
            }
        }
        return min;
    }

    /// <summary>
    /// Solid rounded-rect prism: top y=0, bottom y=-thickness.
    /// Outline = straight edges + quarter-circle corners.
    /// </summary>
    static Mesh BuildRoundedRectPrism(
        float halfW,
        float halfH,
        float cornerR,
        float thickness,
        int cornerSegments)
    {
        cornerR = Mathf.Clamp(cornerR, 0.05f, Mathf.Min(halfW, halfH) - 0.01f);
        List<Vector2> outline = BuildRoundedRectOutline(halfW, halfH, cornerR, cornerSegments);
        int n = outline.Count;

        var verts = new List<Vector3>(n * 4 + 2);
        var norms = new List<Vector3>(n * 4 + 2);
        var uvs = new List<Vector2>(n * 4 + 2);
        var tris = new List<int>(n * 12);

        // ---- Top face (y = 0), fan from center ----
        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, 0f, 0f));
        norms.Add(Vector3.up);
        uvs.Add(new Vector2(0.5f, 0.5f));

        int topRim = verts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 p = outline[i];
            verts.Add(new Vector3(p.x, 0f, p.y));
            norms.Add(Vector3.up);
            // World-metre UVs for Ground_Brick_Red_2m (~2m tile)
            uvs.Add(new Vector2(0.5f + p.x / 4f, 0.5f + p.y / 4f));
        }
        for (int i = 0; i < n; i++)
        {
            // Unity front faces are clockwise when looking along the normal.
            // Outline is CCW from +Y, so reverse for upward normal: center → i+1 → i.
            tris.Add(topCenter);
            tris.Add(topRim + ((i + 1) % n));
            tris.Add(topRim + i);
        }

        // ---- Bottom face (y = -thickness), fan, downward normal ----
        int botCenter = verts.Count;
        verts.Add(new Vector3(0f, -thickness, 0f));
        norms.Add(Vector3.down);
        uvs.Add(new Vector2(0.5f, 0.5f));

        int botRim = verts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 p = outline[i];
            verts.Add(new Vector3(p.x, -thickness, p.y));
            norms.Add(Vector3.down);
            uvs.Add(new Vector2(0.5f + p.x / 4f, 0.5f + p.y / 4f));
        }
        for (int i = 0; i < n; i++)
        {
            // From below, CCW-from-above outline reads CW → center → i → i+1 for -Y.
            tris.Add(botCenter);
            tris.Add(botRim + i);
            tris.Add(botRim + ((i + 1) % n));
        }

        // ---- Side walls ----
        int side = verts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 p = outline[i];
            Vector2 prev = outline[(i - 1 + n) % n];
            Vector2 next = outline[(i + 1) % n];
            Vector2 tangent = (next - prev);
            if (tangent.sqrMagnitude < 1e-8f)
                tangent = next - p;
            tangent.Normalize();
            // Outward normal in XZ (rotate tangent by -90° in XZ for CCW outline)
            Vector3 outward = new Vector3(tangent.y, 0f, -tangent.x);
            if (Vector3.Dot(outward, new Vector3(p.x, 0f, p.y)) < 0f)
                outward = -outward;
            outward.Normalize();

            verts.Add(new Vector3(p.x, 0f, p.y));
            norms.Add(outward);
            uvs.Add(new Vector2(i / (float)n * 10f, 1f));

            verts.Add(new Vector3(p.x, -thickness, p.y));
            norms.Add(outward);
            uvs.Add(new Vector2(i / (float)n * 10f, 0f));
        }
        for (int i = 0; i < n; i++)
        {
            int a = side + i * 2;
            int b = a + 1;
            int c = side + ((i + 1) % n) * 2;
            int d = c + 1;
            tris.Add(a);
            tris.Add(c);
            tris.Add(d);
            tris.Add(a);
            tris.Add(d);
            tris.Add(b);
        }

        Mesh mesh = new Mesh { name = "ThickRedBrickRounded" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        // Keep authored side normals; only fix if needed:
        // mesh.RecalculateNormals(); // would soften corners; skip
        return mesh;
    }

    /// <summary>
    /// CCW outline in XZ: start bottom-right arc, then top-right, top-left, bottom-left.
    /// </summary>
    static List<Vector2> BuildRoundedRectOutline(
        float halfW,
        float halfH,
        float cornerR,
        int segs)
    {
        var pts = new List<Vector2>(segs * 4 + 4);

        // Bottom-right: center (halfW-R, -halfH+R), -90° → 0°
        AppendArc(pts, halfW - cornerR, -halfH + cornerR, cornerR, -90f, 0f, segs);
        // Top-right: center (halfW-R, halfH-R), 0° → 90°
        AppendArc(pts, halfW - cornerR, halfH - cornerR, cornerR, 0f, 90f, segs);
        // Top-left: center (-halfW+R, halfH-R), 90° → 180°
        AppendArc(pts, -halfW + cornerR, halfH - cornerR, cornerR, 90f, 180f, segs);
        // Bottom-left: center (-halfW+R, -halfH+R), 180° → 270°
        AppendArc(pts, -halfW + cornerR, -halfH + cornerR, cornerR, 180f, 270f, segs);

        return pts;
    }

    static void AppendArc(
        List<Vector2> pts,
        float cx,
        float cz,
        float r,
        float deg0,
        float deg1,
        int segs)
    {
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float deg = Mathf.Lerp(deg0, deg1, t);
            float rad = deg * Mathf.Deg2Rad;
            pts.Add(new Vector2(cx + Mathf.Cos(rad) * r, cz + Mathf.Sin(rad) * r));
        }
    }

    static Transform FindWbGround()
    {
        GameObject fountain = GameObject.Find("Yuet_Ming_Fountain");
        if (fountain != null)
        {
            foreach (Transform t in fountain.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "WB_Ground")
                    return t;
            }
        }
        GameObject direct = GameObject.Find("WB_Ground");
        return direct != null ? direct.transform : null;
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
        return b;
    }
}
