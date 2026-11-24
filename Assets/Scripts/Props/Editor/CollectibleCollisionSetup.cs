#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds fitted collision bodies to collectibles through the editor API, then saves the
/// active SampleScene. The menu command can be used again after scene/prefab edits.
/// </summary>
[InitializeOnLoad]
public static class CollectibleCollisionSetup
{
    const string SampleScenePath = "Assets/Scenes/SampleScene.scene";
    const float ColliderPadding = 0.035f;

    static CollectibleCollisionSetup()
    {
        EditorApplication.delayCall += RepairWhenEditorIsReady;
    }

    [MenuItem("Tools/Game/Setup Collectible Collision Bodies")]
    public static void SetupFromMenu()
    {
        Repair(false);
        EditorUtility.DisplayDialog(
            "Collectible Colliders",
            "已为 Plug、Toy 与 Yellow Bag 校准碰撞包，并检查其他可收集物。",
            "OK");
    }

    static void RepairWhenEditorIsReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += RepairWhenEditorIsReady;
            return;
        }

        Repair(true);
    }

    static void Repair(bool automatic)
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, SampleScenePath))
            return;

        FindableItem[] items = Object.FindObjectsOfType<FindableItem>(true);
        int fitted = 0;
        int addedBodies = 0;
        bool changed = false;

        for (int i = 0; i < items.Length; i++)
        {
            FindableItem item = items[i];
            if (item == null || item.gameObject.scene != scene)
                continue;

            CollectibleCollisionBody.Approximation? preferred = PreferredShape(item);
            if (preferred == null && HasSolidCollider(item.gameObject))
                continue;

            CollectibleCollisionBody body = item.GetComponent<CollectibleCollisionBody>();
            if (body == null)
            {
                body = Undo.AddComponent<CollectibleCollisionBody>(item.gameObject);
                addedBodies++;
                changed = true;
            }

            CollectibleCollisionBody.Approximation shape =
                preferred ?? CollectibleCollisionBody.Approximation.Box;
            if (body.Configure(shape, ColliderPadding))
                changed = true;
            EditorUtility.SetDirty(body);
            fitted++;
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(
                "[CollectibleCollisionSetup] Fitted " + fitted +
                " collectible(s); added " + addedBodies +
                " collision body component(s).");
        }

        if (automatic && !changed)
            return;

        LogAudit(scene);
    }

    static CollectibleCollisionBody.Approximation? PreferredShape(FindableItem item)
    {
        string objectName = item.gameObject.name ?? string.Empty;
        string displayName = item.displayName ?? string.Empty;

        // Toy/Plug/Bag use boxes (beverage-style) so the cat cannot climb MeshCollider tops.
        if (ContainsIgnoreCase(objectName, "Toy") ||
            ContainsIgnoreCase(displayName, "Toy") ||
            ContainsIgnoreCase(objectName, "Plug") ||
            ContainsIgnoreCase(displayName, "Plug") ||
            ContainsIgnoreCase(objectName, "YellowBag") ||
            ContainsIgnoreCase(displayName, "Yellow Bag"))
        {
            return CollectibleCollisionBody.Approximation.Box;
        }

        return null;
    }

    static bool ContainsIgnoreCase(string value, string expected)
    {
        return !string.IsNullOrEmpty(value) &&
               value.IndexOf(expected, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static bool HasSolidCollider(GameObject root)
    {
        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider collider = colliders[i];
            if (collider != null && collider.enabled && !collider.isTrigger)
                return true;
        }
        return false;
    }

    static void LogAudit(Scene scene)
    {
        FindableItem[] items = Object.FindObjectsOfType<FindableItem>(true);
        for (int i = 0; i < items.Length; i++)
        {
            FindableItem item = items[i];
            if (item == null || item.gameObject.scene != scene)
                continue;

            Collider[] colliders = item.GetComponentsInChildren<Collider>(true);
            string colliderSummary = string.Empty;
            for (int c = 0; c < colliders.Length; c++)
            {
                Collider collider = colliders[c];
                if (collider == null)
                    continue;
                colliderSummary += collider.GetType().Name +
                    "(enabled=" + collider.enabled +
                    ", trigger=" + collider.isTrigger +
                    ", bounds=" + collider.bounds.size.ToString("F3") + ") ";
            }

            string bodyShape = "none";
            CollectibleCollisionBody body = item.GetComponent<CollectibleCollisionBody>();
            if (body != null)
                bodyShape = body.CollisionShape.ToString();

            Debug.Log(
                "[CollectibleCollisionAudit] " + item.name +
                " shape=" + bodyShape +
                " colliders=" + colliderSummary);
        }
    }
}
#endif
