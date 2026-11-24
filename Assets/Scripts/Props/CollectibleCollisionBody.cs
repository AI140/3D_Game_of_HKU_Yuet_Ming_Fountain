using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Gives collectible props a solid primitive collider fitted to their rendered bounds.
/// This is intentionally independent of imported FBX collider settings so it survives
/// reimports and works with irregularly scaled model children.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("Game/Collectible Collision Body")]
public sealed class CollectibleCollisionBody : MonoBehaviour
{
    public enum Approximation
    {
        Box,
        Capsule
    }

    [SerializeField] Approximation collisionShape = Approximation.Box;
    [SerializeField, Min(0f)] float padding = 0.035f;
    [SerializeField] bool fitInEditMode = true;
    [Tooltip("Toy/Plug: raise collision height above the cat stepOffset (scene uses 0.35; beverage uses ~0.85).")]
    [SerializeField, Min(0f)] float minBlockWorldHeight = 0.9f;

    public Approximation CollisionShape => collisionShape;
    public float Padding => padding;

    public bool Configure(Approximation shape, float extraPadding)
    {
        float safePadding = Mathf.Max(0f, extraPadding);
        bool changed =
            collisionShape != shape ||
            !Mathf.Approximately(padding, safePadding);

        collisionShape = shape;
        padding = safePadding;
        return FitNow() || changed;
    }

    /// <summary>
    /// Fits the configured collider to the combined local renderer bounds.
    /// Returns true when a collider or one of its fitted values changed.
    /// </summary>
    public bool FitNow()
    {
        if (!TryGetRendererBounds(out Bounds bounds))
            return false;

        // Imported MeshColliders have climbable tops; beverage uses a clean box instead.
        bool changed = DisableImportedMeshColliders();
        changed |= collisionShape == Approximation.Capsule
            ? FitCapsule(bounds)
            : FitBox(bounds);
        return changed;
    }

    bool IsToyOrPlug()
    {
        FindableItem item = GetComponent<FindableItem>();
        string key = ((gameObject != null ? gameObject.name : "") + " " +
                      (item != null ? item.displayName : "")).ToLowerInvariant();
        return key.Contains("toy") || key.Contains("plug");
    }

    bool DisableImportedMeshColliders()
    {
        bool changed = false;
        MeshCollider[] meshes = GetComponentsInChildren<MeshCollider>(true);
        for (int i = 0; i < meshes.Length; i++)
        {
            MeshCollider mesh = meshes[i];
            if (mesh == null)
                continue;
            if (mesh.enabled)
            {
                mesh.enabled = false;
                changed = true;
            }
            if (Application.isPlaying)
                Destroy(mesh);
            else
                MarkEdited(mesh);
        }
        return changed;
    }

    static bool IsSolidCollider(Collider collider)
    {
        return collider != null &&
               collider.enabled &&
               !collider.isTrigger;
    }

    static bool HasSolidCollider(GameObject root)
    {
        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (IsSolidCollider(colliders[i]))
                return true;
        }
        return false;
    }

    static Approximation? PreferredShapeFor(FindableItem item)
    {
        if (item == null)
            return null;

        string objectName = item.gameObject.name ?? string.Empty;
        string displayName = item.displayName ?? string.Empty;

        // Toy uses a box (like beverage) — capsule-on-side is easy to step onto.
        if (objectName.IndexOf("Toy", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            displayName.IndexOf("Toy", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            objectName.IndexOf("Plug", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            displayName.IndexOf("Plug", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            objectName.IndexOf("Bag", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            displayName.IndexOf("Bag", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return Approximation.Box;
        }

        return null;
    }

    /// <summary>
    /// Ensures the three known collectible shapes are solid even if an older scene was
    /// opened without the editor setup pass. Other collider-less findables get a box.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureCollectibleBodies()
    {
        FindableItem[] items = Object.FindObjectsOfType<FindableItem>(true);
        for (int i = 0; i < items.Length; i++)
        {
            FindableItem item = items[i];
            if (item == null)
                continue;

            Approximation? preferred = PreferredShapeFor(item);
            if (preferred == null && HasSolidCollider(item.gameObject))
                continue;

            CollectibleCollisionBody body = item.GetComponent<CollectibleCollisionBody>();
            if (body == null)
                body = item.gameObject.AddComponent<CollectibleCollisionBody>();

            Approximation shape = preferred ?? Approximation.Box;
            body.Configure(shape, 0.035f);
        }
    }

    void OnEnable()
    {
        ScheduleFit();
    }

    void OnValidate()
    {
        padding = Mathf.Max(0f, padding);
        minBlockWorldHeight = Mathf.Max(0f, minBlockWorldHeight);
        ScheduleFit();
    }

    void ScheduleFit()
    {
        if (Application.isPlaying)
        {
            FitNow();
            return;
        }

#if UNITY_EDITOR
        if (!fitInEditMode || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        EditorApplication.delayCall -= FitDelayed;
        EditorApplication.delayCall += FitDelayed;
#endif
    }

#if UNITY_EDITOR
    void FitDelayed()
    {
        if (this == null || Application.isPlaying)
            return;
        FitNow();
    }
#endif

    bool TryGetRendererBounds(out Bounds bounds)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        bounds = default;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled)
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds;
    }

    bool FitBox(Bounds bounds)
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            box = gameObject.AddComponent<BoxCollider>();

        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
            capsule.enabled = false;

        Vector3 lossyScale = AbsVector(transform.lossyScale);
        Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
        Vector3 localSize = new Vector3(
            (bounds.size.x + padding * 2f) / Mathf.Max(0.0001f, lossyScale.x),
            (bounds.size.y + padding * 2f) / Mathf.Max(0.0001f, lossyScale.y),
            (bounds.size.z + padding * 2f) / Mathf.Max(0.0001f, lossyScale.z));

        // Expand upward only (object pose unchanged) so CC cannot step onto short props.
        if (IsToyOrPlug() && minBlockWorldHeight > 0f)
        {
            float worldH = localSize.y * Mathf.Max(0.0001f, lossyScale.y);
            if (worldH < minBlockWorldHeight)
            {
                float extraLocal = (minBlockWorldHeight - worldH) / Mathf.Max(0.0001f, lossyScale.y);
                localSize.y += extraLocal;
                localCenter.y += extraLocal * 0.5f;
            }
        }

        bool changed =
            !Approximately(box.center, localCenter) ||
            !Approximately(box.size, localSize) ||
            box.isTrigger ||
            !box.enabled;

        box.center = localCenter;
        box.size = Vector3.Max(localSize, Vector3.one * 0.02f);
        box.isTrigger = false;
        box.enabled = true;

        MarkEdited(box);
        return changed;
    }

    bool FitCapsule(Bounds bounds)
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = gameObject.AddComponent<CapsuleCollider>();

        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
            box.enabled = false;

        Vector3 extents = bounds.size;
        int direction = 1;
        if (extents.x >= extents.y && extents.x >= extents.z)
            direction = 0;
        else if (extents.z >= extents.x && extents.z >= extents.y)
            direction = 2;

        float minorA;
        float minorB;
        if (direction == 0)
        {
            minorA = extents.y;
            minorB = extents.z;
        }
        else if (direction == 1)
        {
            minorA = extents.x;
            minorB = extents.z;
        }
        else
        {
            minorA = extents.x;
            minorB = extents.y;
        }

        float worldRadius = Mathf.Max(minorA, minorB) * 0.5f + padding;
        float worldHeight = Mathf.Max(extents[direction] + padding * 2f, worldRadius * 2f);

        Vector3 lossyScale = AbsVector(transform.lossyScale);
        float axisScale = Mathf.Max(0.0001f, lossyScale[direction]);
        float minorScale = Mathf.Max(
            0.0001f,
            Mathf.Max(
                direction == 0 ? lossyScale.y : lossyScale.x,
                direction == 2 ? lossyScale.y : lossyScale.z));

        float localRadius = worldRadius / minorScale;
        float localHeight = Mathf.Max(worldHeight / axisScale, localRadius * 2f);
        Vector3 localCenter = transform.InverseTransformPoint(bounds.center);

        bool changed =
            capsule.direction != direction ||
            !Approximately(capsule.center, localCenter) ||
            !Mathf.Approximately(capsule.radius, localRadius) ||
            !Mathf.Approximately(capsule.height, localHeight) ||
            capsule.isTrigger ||
            !capsule.enabled;

        capsule.direction = direction;
        capsule.center = localCenter;
        capsule.radius = Mathf.Max(0.01f, localRadius);
        capsule.height = Mathf.Max(capsule.radius * 2f, localHeight);
        capsule.isTrigger = false;
        capsule.enabled = true;

        MarkEdited(capsule);
        return changed;
    }

    static Vector3 AbsVector(Vector3 value)
    {
        return new Vector3(
            Mathf.Abs(value.x),
            Mathf.Abs(value.y),
            Mathf.Abs(value.z));
    }

    static bool Approximately(Vector3 a, Vector3 b)
    {
        Vector3 delta = a - b;
        return Mathf.Abs(delta.x) <= 0.0001f &&
               Mathf.Abs(delta.y) <= 0.0001f &&
               Mathf.Abs(delta.z) <= 0.0001f;
    }

    void MarkEdited(Object target)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
