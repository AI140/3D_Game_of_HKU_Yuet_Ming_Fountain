using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Animator Controller, material, prefab, and drops a playable cat into the scene.
/// Menu: Tools / Cat / Setup Cartoon Cat Player
/// </summary>
public static class CartoonCatSetup
{
    const string ModelPath = "Assets/CartoonCat/CartoonCat.fbx";
    const string TexturePath = "Assets/CartoonCat/Textures/CartoonCat_Albedo1.png";
    const string MaterialPath = "Assets/CartoonCat/CartoonCat.mat";
    const string ControllerPath = "Assets/CartoonCat/CatAnimator.controller";
    const string PrefabPath = "Assets/CartoonCat/CartoonCatPlayer.prefab";
    const string ClipsFolder = "Assets/CartoonCat/Clips";

    const string ClipIdle = "Idle_1";
    const string ClipWalkF = "Walk_F_IP";
    const string ClipWalkB = "Walk_B_IP";
    const string ClipCaress = "Caress_idle"; // Space
    const string ClipAttack = "Attack_F";    // Q
    const string ClipScratch = "Scratching"; // E

    static readonly string[] NeededClips =
    {
        ClipIdle, ClipWalkF, ClipWalkB, ClipCaress, ClipAttack, ClipScratch
    };

    static readonly string[] OneShotClips = { ClipCaress, ClipAttack, ClipScratch };

    static bool IsOneShotClip(string clipName)
    {
        return OneShotClips.Any(n => n == clipName);
    }

    [MenuItem("Tools/Cat/Setup Cartoon Cat Player")]
    public static void Setup()
    {
        if (!File.Exists(ModelPath))
        {
            EditorUtility.DisplayDialog("Missing model", "Expected " + ModelPath, "OK");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Cartoon Cat Setup", "Importing FBX (sync)...", 0.1f);
            ImportModelSync();

            EditorUtility.DisplayProgressBar("Cartoon Cat Setup", "Configuring animation clips...", 0.35f);
            if (!ConfigureImporterClips())
            {
                ShowClipDebugDialog("Could not read animation takes from the FBX importer.");
                return;
            }

            EditorUtility.DisplayProgressBar("Cartoon Cat Setup", "Resolving clips...", 0.55f);
            Dictionary<string, AnimationClip> clips = ResolveGameplayClips();
            if (!HasAllNeeded(clips))
            {
                ImportModelSync();
                ConfigureImporterClips();
                clips = ResolveGameplayClips();
            }

            if (!HasAllNeeded(clips))
            {
                ShowClipDebugDialog("Still missing required clips after sync import.");
                return;
            }

            EditorUtility.DisplayProgressBar("Cartoon Cat Setup", "Building controller & prefab...", 0.75f);
            Material mat = EnsureMaterial();
            AnimatorController controller = BuildAnimatorController(clips);
            GameObject prefabRoot = BuildPrefab(controller, mat);

            EnsureGroundPlane();

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabRoot);
            Undo.RegisterCreatedObjectUndo(instance, "Setup Cartoon Cat Player");
            instance.name = "CartoonCatPlayer";
            instance.transform.localScale = Vector3.one * 8f;
            instance.transform.position = Vector3.zero;

            Renderer rend = instance.GetComponentInChildren<Renderer>();
            if (rend != null)
                instance.transform.position = new Vector3(0f, -rend.bounds.min.y + 0.02f, 0f);

            CatPlayerController player = instance.GetComponent<CatPlayerController>();
            if (player != null)
            {
                player.useGravity = false;
                player.walkSpeed = 1.4f;
                player.turnSpeed = 540f;
                player.cameraRelative = false;
            }

            Animator animator = instance.GetComponent<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            SetupGameCamera(instance.transform);

            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(instance.scene);

            EditorUtility.DisplayDialog(
                "Cartoon Cat Ready",
                "IMPORTANT: Click the Game tab (not Scene) before testing.\n\n" +
                "Controls:\n" +
                "• Up / W — walk forward\n" +
                "• Down / S — walk back\n" +
                "• Left / A — walk left\n" +
                "• Right / D — walk right\n" +
                "• Space — Caress\n" +
                "• Q — Attack\n" +
                "• E — Scratching\n\n" +
                "Scale is 8. Test in the Game tab.",
                "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("Tools/Cat/Reimport Cartoon Cat (sync)")]
    public static void ReimportModel()
    {
        if (!File.Exists(ModelPath))
        {
            EditorUtility.DisplayDialog("Missing model", "Expected " + ModelPath, "OK");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Reimport", "Sync importing CartoonCat.fbx...", 0.4f);
            ImportModelSync();
            ConfigureImporterClips();
            Dictionary<string, AnimationClip> found = ListEmbeddedClips();
            EditorUtility.ClearProgressBar();

            var sb = new StringBuilder();
            sb.AppendLine("Sync reimport complete.");
            sb.AppendLine("Embedded AnimationClips: " + found.Count);
            foreach (string name in found.Keys.OrderBy(n => n).Take(30))
                sb.AppendLine(" • " + name);
            if (found.Count > 30)
                sb.AppendLine(" • ...");

            bool ready = NeededClips.All(n => found.ContainsKey(n) || found.Keys.Any(k => ClipNamesMatch(k, n)));
            sb.AppendLine();
            sb.AppendLine(ready
                ? "Required clips are present. Run Setup Cartoon Cat Player next."
                : "Required clips still missing. Check the FBX Animation tab in Inspector.");

            EditorUtility.DisplayDialog("Reimport", sb.ToString(), "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("Tools/Cat/List Cartoon Cat Clips")]
    public static void ListClipsMenu()
    {
        Dictionary<string, AnimationClip> found = ListEmbeddedClips();
        var sb = new StringBuilder();
        sb.AppendLine("Clips inside " + ModelPath + ": " + found.Count);
        foreach (string name in found.Keys.OrderBy(n => n))
            sb.AppendLine(" • " + name);
        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Cartoon Cat Clips", sb.Length > 1500 ? sb.ToString().Substring(0, 1500) + "\n..." : sb.ToString(), "OK");
    }

    [MenuItem("Tools/Cat/Restore Animations")]
    public static void RestoreAnimationsMenu()
    {
        RestoreAnimations(showDialog: true);
    }

    [MenuItem("Tools/Cat/Fix Play Issues (animation + camera)")]
    public static void FixPlayIssues()
    {
        RestoreAnimations(showDialog: true);
    }

    static void RestoreAnimations(bool showDialog)
    {
        try
        {
            EditorUtility.DisplayProgressBar("Restore Animations", "Configuring FBX import...", 0.15f);
            if (!ConfigureImporterClips())
            {
                ShowClipDebugDialog("FBX importer has no takes.");
                return;
            }

            // Always bake standalone .anim files with valid Mecanim bindings.
            // Referencing FBX sub-clip fileIDs often breaks after reimport → static mesh.
            EditorUtility.DisplayProgressBar("Restore Animations", "Extracting clips...", 0.4f);
            Dictionary<string, AnimationClip> clips = ExtractNeededClips();
            if (!HasAllNeeded(clips))
                clips = ResolveGameplayClips();
            if (!HasAllNeeded(clips))
            {
                ShowClipDebugDialog("Could not extract required clips.");
                return;
            }

            EditorUtility.DisplayProgressBar("Restore Animations", "Rebuilding Animator Controller...", 0.65f);
            AnimatorController controller = BuildAnimatorController(clips);

            EditorUtility.DisplayProgressBar("Restore Animations", "Applying to cat + camera...", 0.85f);
            EnsureGroundPlane();
            int patched = PatchSceneCats(controller);

            CatPlayerController cat = Object.FindObjectOfType<CatPlayerController>();
            if (cat != null)
                SetupGameCamera(cat.transform);

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Animations Restored",
                    "已用独立动画文件重建控制器并挂回猫咪。\n\n" +
                    "1) 点 Game 标签\n" +
                    "2) Play\n" +
                    "3) 方向键走路\n" +
                    "   Space 轻抚 / Q 攻击 / E 抓挠\n\n" +
                    "Patched cats: " + patched,
                    "OK");
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static Dictionary<string, AnimationClip> ResolveGameplayClips()
    {
        // Prefer stable standalone clips; fall back to FBX embedded / on-disk .anim.
        Dictionary<string, AnimationClip> extracted = ExtractNeededClips();
        if (HasAllNeeded(extracted))
            return extracted;

        Dictionary<string, AnimationClip> embedded = ListEmbeddedClips();
        var result = new Dictionary<string, AnimationClip>(extracted);
        foreach (string needed in NeededClips)
        {
            if (result.ContainsKey(needed))
                continue;
            AnimationClip clip = FindNamedClip(embedded, needed);
            if (clip == null)
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipsFolder + "/" + needed + ".anim");
            if (clip == null && needed == ClipScratch)
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipsFolder + "/" + ClipAttack + ".anim");
            if (clip != null)
                result[needed] = clip;
        }

        return result;
    }

    static void SetupGameCamera(Transform cat)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            cam = Object.FindObjectOfType<Camera>();
            if (cam != null)
                cam.tag = "MainCamera";
        }

        if (cam == null)
            return;

        CatGameCamera follow = cam.GetComponent<CatGameCamera>();
        if (follow == null)
            follow = Undo.AddComponent<CatGameCamera>(cam.gameObject);

        follow.target = cat;
        // Slight overhead chase; arrow keys orbit, WASD moves relative to camera.
        follow.offset = new Vector3(0f, 2.1f, -5f);
        follow.lookHeight = 0.55f;
        follow.followSpeed = 12f;
        follow.lookSpeed = 16f;
        follow.allowOrbitInput = true;
        follow.yawSpeed = 90f;
        follow.pitchSpeed = 60f;

        Undo.RecordObject(cam.transform, "Place Cat Camera");
        cam.transform.position = cat.position + follow.offset;
        cam.transform.rotation = Quaternion.LookRotation(
            (cat.position + Vector3.up * follow.lookHeight) - cam.transform.position,
            Vector3.up);

        EditorUtility.SetDirty(follow);
        EditorUtility.SetDirty(cam.gameObject);
    }

    static Avatar FindModelAvatar()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
        if (assets == null)
            return null;
        foreach (Object asset in assets)
        {
            if (asset is Avatar avatar)
                return avatar;
        }
        return null;
    }

    static void WireAnimator(GameObject root, AnimatorController controller, Avatar avatar)
    {
        // Keep a single authoritative Animator on the root (clip paths are root-relative).
        Animator[] animators = root.GetComponentsInChildren<Animator>(true);
        Animator rootAnimator = root.GetComponent<Animator>();
        if (rootAnimator == null)
            rootAnimator = root.AddComponent<Animator>();

        foreach (Animator a in animators)
        {
            if (a == rootAnimator)
                continue;
            a.runtimeAnimatorController = null;
            a.enabled = false;
        }

        if (avatar != null)
            rootAnimator.avatar = avatar;
        rootAnimator.applyRootMotion = false;
        rootAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        rootAnimator.runtimeAnimatorController = controller;
        rootAnimator.enabled = true;
        EditorUtility.SetDirty(rootAnimator);
    }

    static int PatchSceneCats(AnimatorController controller)
    {
        Avatar avatar = FindModelAvatar();
        int count = 0;
        CatPlayerController[] cats = Object.FindObjectsOfType<CatPlayerController>();
        foreach (CatPlayerController cat in cats)
        {
            Undo.RecordObject(cat, "Fix Cat Player");
            cat.enabled = true;
            cat.useGravity = false;
            cat.walkSpeed = 1.4f;
            cat.turnSpeed = 540f;
            cat.cameraRelative = false;
            Undo.RecordObject(cat.transform, "Scale Cat");
            if (cat.transform.localScale.x < 2f)
                cat.transform.localScale = Vector3.one * 8f;
            Renderer rend = cat.GetComponentInChildren<Renderer>();
            if (rend != null)
                cat.transform.position += new Vector3(0f, -rend.bounds.min.y + 0.02f, 0f);

            WireAnimator(cat.gameObject, controller, avatar);

            if (cat.characterController == null)
                cat.characterController = cat.GetComponent<CharacterController>();
            if (cat.characterController != null)
                cat.characterController.enabled = true;

            EditorUtility.SetDirty(cat);
            count++;
        }

        // Also patch prefab asset.
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab != null)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = Vector3.one * 8f;
                CatPlayerController player = root.GetComponent<CatPlayerController>();
                if (player != null)
                {
                    player.useGravity = false;
                    player.walkSpeed = 1.4f;
                    player.turnSpeed = 540f;
                    player.cameraRelative = false;
                }

                WireAnimator(root, controller, avatar);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        EditorSceneManager.MarkAllScenesDirty();
        return count;
    }

    [MenuItem("Tools/Cat/Remove Infinite Ground")]
    public static void RemoveInfiniteGroundMenu()
    {
        EnsureGroundPlane();
        EditorUtility.DisplayDialog(
            "Ground",
            "Removed CatGround. Walkable floor is only the fountain red brick.",
            "OK");
    }

    [MenuItem("Tools/Cat/Setup Fountain Colliders")]
    public static void SetupFountainCollidersMenu()
    {
        GameObject fountain = GameObject.Find("Yuet_Ming_Fountain");
        if (fountain == null)
        {
            EditorUtility.DisplayDialog("Fountain", "Scene 里没有 Yuet_Ming_Fountain。", "OK");
            return;
        }

        int added = 0;
        foreach (MeshFilter mf in fountain.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null)
                continue;
            string n = mf.name;
            if (n.IndexOf("Fern", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Decal", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            MeshCollider col = mf.GetComponent<MeshCollider>();
            if (col == null)
            {
                col = Undo.AddComponent<MeshCollider>(mf.gameObject);
                added++;
            }
            col.sharedMesh = mf.sharedMesh;
            col.convex = false;
            col.isTrigger = false;
        }

        foreach (CatPlayerController cat in Object.FindObjectsOfType<CatPlayerController>())
        {
            Undo.RecordObject(cat, "Fountain walk setup");
            cat.useGravity = true;
            if (cat.characterController != null)
            {
                Undo.RecordObject(cat.characterController, "Climb stairs");
                cat.characterController.stepOffset = 0.35f;
                cat.characterController.slopeLimit = 50f;
            }
            EditorUtility.SetDirty(cat);
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog(
            "Fountain Colliders",
            "Added/refreshed colliders (" + added + " new). Cat can block on rocks/walls and climb stairs.",
            "OK");
    }

    [MenuItem("Tools/Cat/Fix Follow Camera")]
    public static void FixFollowCameraMenu()
    {
        CatPlayerController cat = Object.FindObjectOfType<CatPlayerController>();
        if (cat == null)
        {
            EditorUtility.DisplayDialog("No cat", "Scene 里没有 CartoonCatPlayer。", "OK");
            return;
        }

        // Also repair movement — follow-camera angle used to break camera-relative controls.
        Undo.RecordObject(cat, "Repair Cat Movement");
        cat.enabled = true;
        cat.useGravity = false;
        cat.cameraRelative = false;
        cat.walkSpeed = 1.4f;
        cat.turnSpeed = 540f;
        if (cat.characterController == null)
            cat.characterController = cat.GetComponent<CharacterController>();
        if (cat.characterController != null)
            cat.characterController.enabled = true;

        Animator animator = cat.GetComponent<Animator>();
        if (animator == null)
            animator = cat.GetComponentInChildren<Animator>(true);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null)
            WireAnimator(cat.gameObject, controller, FindModelAvatar());
        else if (animator != null)
        {
            Undo.RecordObject(animator, "Repair Cat Animator");
            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        SetupGameCamera(cat.transform);
        EditorUtility.SetDirty(cat);
        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog(
            "Follow Camera",
            "镜头跟随已修好，并恢复了猫咪移动。\n\n" +
            "请到 Game 窗口点一下，再 Play，用方向键测试。",
            "OK");
    }

    [MenuItem("Tools/Cat/Scale Cat x8")]
    public static void ScaleCatX8()
    {
        int count = 0;
        foreach (CatPlayerController cat in Object.FindObjectsOfType<CatPlayerController>())
        {
            Undo.RecordObject(cat.transform, "Scale Cat x8");
            cat.transform.localScale = Vector3.one * 8f;
            Renderer rend = cat.GetComponentInChildren<Renderer>();
            if (rend != null)
                cat.transform.position += new Vector3(0f, -rend.bounds.min.y + 0.02f, 0f);
            count++;
        }

        if (count == 0 && Selection.activeGameObject != null)
        {
            Undo.RecordObject(Selection.activeGameObject.transform, "Scale Cat x8");
            Selection.activeGameObject.transform.localScale = Vector3.one * 8f;
            count = 1;
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Scale", count > 0 ? "Cat scale set to 8." : "No cat found. Select the cat first.", "OK");
    }

    /// <summary>
    /// Finite plaza look: delete the endless CatGround plane so only the
    /// fountain red brick (WB_Ground) is visible as floor.
    /// </summary>
    static void EnsureGroundPlane()
    {
        GameObject ground = GameObject.Find("CatGround");
        if (ground != null)
            Undo.DestroyObjectImmediate(ground);

        EditorSceneManager.MarkAllScenesDirty();
    }

    static void ImportModelSync()
    {
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    static bool ConfigureImporterClips()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
            return false;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] source = importer.defaultClipAnimations;
        if (source == null || source.Length == 0)
            source = importer.clipAnimations;

        if (source == null || source.Length == 0)
        {
            Debug.LogWarning("[CartoonCatSetup] ModelImporter has no defaultClipAnimations yet.");
            importer.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            source = importer != null ? importer.defaultClipAnimations : null;
            if (source == null || source.Length == 0)
                source = importer != null ? importer.clipAnimations : null;
        }

        if (source == null || source.Length == 0)
            return false;

        Debug.Log("[CartoonCatSetup] Importer reports " + source.Length + " takes. First: " +
                  string.Join(", ", source.Take(8).Select(c => c.name)));

        var selected = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation clip in source)
        {
            if (!NeededClips.Any(n => ClipNamesMatch(clip.name, n) || ClipNamesMatch(clip.takeName, n)))
                continue;

            // Normalize to exact gameplay names.
            foreach (string needed in NeededClips)
            {
                if (ClipNamesMatch(clip.name, needed) || ClipNamesMatch(clip.takeName, needed))
                {
                    clip.name = needed;
                    break;
                }
            }

            clip.loopTime = !IsOneShotClip(clip.name);
            clip.loopPose = clip.loopTime;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            selected.Add(clip);
        }

        if (selected.Count == 0)
        {
            // Keep all takes so Setup can still extract by name.
            Debug.LogWarning("[CartoonCatSetup] Name filter matched 0 takes — keeping all importer takes.");
        }
        else if (selected.Count < NeededClips.Length)
        {
            // Partial match (e.g. only Idle/Walk) would drop Attack_F / Scratching from the FBX.
            // Keep every take so Restore can still extract one-shots when present.
            Debug.LogWarning(
                "[CartoonCatSetup] Name filter matched " + selected.Count + "/" + NeededClips.Length +
                " — keeping all importer takes to avoid dropping Attack/Scratch.");
        }
        else
        {
            importer.clipAnimations = selected.ToArray();
        }

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return true;
    }

    static Dictionary<string, AnimationClip> ExtractNeededClips()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CartoonCat"))
            AssetDatabase.CreateFolder("Assets", "CartoonCat");
        if (!AssetDatabase.IsValidFolder(ClipsFolder))
            AssetDatabase.CreateFolder("Assets/CartoonCat", "Clips");

        Dictionary<string, AnimationClip> embedded = ListEmbeddedClips();
        var result = new Dictionary<string, AnimationClip>();

        foreach (string needed in NeededClips)
        {
            string outPath = ClipsFolder + "/" + needed + ".anim";
            AnimationClip source = FindNamedClip(embedded, needed);
            if (source != null)
            {
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath) != null)
                    AssetDatabase.DeleteAsset(outPath);

                // Object.Instantiate(clip) drops Mecanim bindings (genericBindings empty)
                // and animations won't play. Copy curves via AnimationUtility instead.
                AnimationClip copy = CopyClipWithBindings(source, needed);
                AssetDatabase.CreateAsset(copy, outPath);
                result[needed] = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                continue;
            }

            // FBX may no longer list Attack_F / Scratching (importer filter wiped them).
            // Reuse previously baked standalone clips so Q/E still work.
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (existing != null)
            {
                result[needed] = existing;
                continue;
            }

            // Scratching: synthesize from Attack_F if the pack take is missing.
            if (needed == ClipScratch)
            {
                AnimationClip attackSource =
                    FindNamedClip(embedded, ClipAttack) ??
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipsFolder + "/" + ClipAttack + ".anim");
                if (attackSource != null)
                {
                    AnimationClip scratchCopy = CopyClipWithBindings(attackSource, ClipScratch);
                    AssetDatabase.CreateAsset(scratchCopy, outPath);
                    result[needed] = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return result;
    }

    static AnimationClip FindNamedClip(Dictionary<string, AnimationClip> embedded, string needed)
    {
        if (embedded.TryGetValue(needed, out AnimationClip exact))
            return exact;

        foreach (var kv in embedded)
        {
            if (ClipNamesMatch(kv.Key, needed))
                return kv.Value;
        }

        return null;
    }

    static AnimationClip CopyClipWithBindings(AnimationClip source, string newName)
    {
        var copy = new AnimationClip
        {
            name = newName,
            frameRate = source.frameRate,
            legacy = false,
            wrapMode = source.wrapMode
        };

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
        settings.loopTime = !IsOneShotClip(newName);
        settings.loopBlend = settings.loopTime;
        AnimationUtility.SetAnimationClipSettings(copy, settings);

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
            if (curve != null)
                AnimationUtility.SetEditorCurve(copy, binding, curve);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
            if (keys != null)
                AnimationUtility.SetObjectReferenceCurve(copy, binding, keys);
        }

        // Keep root motion off for gameplay locomotion.
        AnimationClipSettings locked = AnimationUtility.GetAnimationClipSettings(copy);
        locked.loopBlendOrientation = true;
        locked.loopBlendPositionY = true;
        locked.loopBlendPositionXZ = true;
        locked.keepOriginalOrientation = true;
        locked.keepOriginalPositionY = true;
        locked.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(copy, locked);

        return copy;
    }

    static Dictionary<string, AnimationClip> ListEmbeddedClips()
    {
        var map = new Dictionary<string, AnimationClip>();
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
        if (assets == null)
            return map;

        foreach (Object asset in assets)
        {
            var clip = asset as AnimationClip;
            if (clip == null)
                continue;
            if (clip.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                continue;
            map[clip.name] = clip;
        }

        return map;
    }

    static bool HasAllNeeded(Dictionary<string, AnimationClip> clips)
    {
        return NeededClips.All(n => clips != null && clips.ContainsKey(n) && clips[n] != null);
    }

    static bool ClipNamesMatch(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
            return false;
        if (a == b)
            return true;
        return string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase)
               || a.EndsWith("|" + b, System.StringComparison.OrdinalIgnoreCase)
               || a.EndsWith("@" + b, System.StringComparison.OrdinalIgnoreCase)
               || a.EndsWith("_" + b, System.StringComparison.OrdinalIgnoreCase);
    }

    static void ShowClipDebugDialog(string reason)
    {
        Dictionary<string, AnimationClip> found = ListEmbeddedClips();
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        int takeCount = 0;
        string takeSample = "(none)";
        if (importer != null)
        {
            ModelImporterClipAnimation[] takes = importer.defaultClipAnimations;
            if (takes == null || takes.Length == 0)
                takes = importer.clipAnimations;
            if (takes != null)
            {
                takeCount = takes.Length;
                takeSample = string.Join(", ", takes.Take(12).Select(t => t.name));
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine(reason);
        sb.AppendLine();
        sb.AppendLine("Need: " + string.Join(", ", NeededClips));
        sb.AppendLine("Embedded clips found: " + found.Count);
        foreach (string name in found.Keys.OrderBy(n => n).Take(25))
            sb.AppendLine(" • " + name);
        sb.AppendLine();
        sb.AppendLine("Importer takes: " + takeCount);
        sb.AppendLine(takeSample);
        sb.AppendLine();
        sb.AppendLine("Tip: wait until the Importing progress bar disappears, then run Setup again.");

        Debug.LogError(sb.ToString());
        EditorUtility.DisplayDialog("Clips not ready", sb.ToString(), "OK");
    }

    static Material EnsureMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);

        if (mat == null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Legacy Shaders/Diffuse");

            mat = new Material(shader) { name = "CartoonCat" };
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }

        if (albedo != null)
        {
            if (mat.HasProperty("_MainTex"))
                mat.mainTexture = albedo;
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", albedo);
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    static AnimatorController BuildAnimatorController(Dictionary<string, AnimationClip> clips)
    {
        AnimationClip idle = clips[ClipIdle];
        AnimationClip walkF = clips[ClipWalkF];
        AnimationClip walkB = clips[ClipWalkB];
        AnimationClip caress = clips[ClipCaress];
        AnimationClip attack = clips[ClipAttack];
        AnimationClip scratch = clips[ClipScratch];

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
        controller.AddParameter("Push", AnimatorControllerParameterType.Trigger);   // Space / Caress
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger); // Q
        controller.AddParameter("Scratch", AnimatorControllerParameterType.Trigger); // E

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle", new Vector3(300, 0, 0));
        idleState.motion = idle;

        AnimatorState walkFState = sm.AddState("WalkForward", new Vector3(300, 120, 0));
        walkFState.motion = walkF;

        AnimatorState walkBState = sm.AddState("WalkBackward", new Vector3(300, -120, 0));
        walkBState.motion = walkB;

        AnimatorState caressState = sm.AddState("Caress", new Vector3(560, 0, 0));
        caressState.motion = caress;
        caressState.tag = "Action";

        AnimatorState attackState = sm.AddState("Attack", new Vector3(560, 120, 0));
        attackState.motion = attack;
        attackState.tag = "Action";

        AnimatorState scratchState = sm.AddState("Scratch", new Vector3(560, -120, 0));
        scratchState.motion = scratch;
        scratchState.tag = "Action";

        sm.defaultState = idleState;

        AddFloatTransition(idleState, walkFState, "MoveZ", AnimatorConditionMode.Greater, 0.1f);
        AddFloatTransition(walkFState, idleState, "MoveZ", AnimatorConditionMode.Less, 0.1f);
        AddFloatTransition(idleState, walkBState, "MoveZ", AnimatorConditionMode.Less, -0.1f);
        AddFloatTransition(walkBState, idleState, "MoveZ", AnimatorConditionMode.Greater, -0.1f);
        AddFloatTransition(walkFState, walkBState, "MoveZ", AnimatorConditionMode.Less, -0.1f);
        AddFloatTransition(walkBState, walkFState, "MoveZ", AnimatorConditionMode.Greater, 0.1f);

        AnimatorState[] loco = { idleState, walkFState, walkBState };
        foreach (AnimatorState from in loco)
        {
            AddTriggerTransition(from, caressState, "Push");
            AddTriggerTransition(from, attackState, "Attack");
            AddTriggerTransition(from, scratchState, "Scratch");
        }

        AddExitToIdle(caressState, idleState);
        AddExitToIdle(attackState, idleState);
        AddExitToIdle(scratchState, idleState);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static void AddExitToIdle(AnimatorState from, AnimatorState idleState)
    {
        AnimatorStateTransition t = from.AddTransition(idleState);
        t.hasExitTime = true;
        t.exitTime = 0.9f;
        t.hasFixedDuration = true;
        t.duration = 0.1f;
        t.canTransitionToSelf = false;
    }

    static void AddFloatTransition(
        AnimatorState from,
        AnimatorState to,
        string param,
        AnimatorConditionMode mode,
        float threshold)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.15f;
        t.canTransitionToSelf = false;
        t.AddCondition(mode, threshold, param);
    }

    static void AddTriggerTransition(AnimatorState from, AnimatorState to, string param)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.05f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, param);
    }

    static GameObject BuildPrefab(AnimatorController controller, Material mat)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(model);
        root.name = "CartoonCatPlayer";

        ApplyMaterial(root, mat);
        WireAnimator(root, controller, FindModelAvatar());

        CatPlayerController player = root.GetComponent<CatPlayerController>();
        if (player == null)
            player = root.AddComponent<CatPlayerController>();

        CharacterController cc = root.GetComponent<CharacterController>();
        if (cc == null)
            cc = root.AddComponent<CharacterController>();

        // Prefab authored at scale 1; scene instances use scale 8.
        Bounds world = GetWorldBounds(root);
        float height = Mathf.Max(0.6f, world.size.y);
        float radius = Mathf.Clamp(Mathf.Max(world.size.x, world.size.z) * 0.22f, 0.12f, height * 0.45f);
        cc.height = height;
        cc.radius = radius;
        cc.center = new Vector3(0f, height * 0.5f, 0f);
        cc.slopeLimit = 45f;
        cc.stepOffset = Mathf.Min(0.35f, height * 0.25f);
        cc.skinWidth = 0.08f;
        player.characterController = cc;
        player.useGravity = false;
        player.walkSpeed = 1.4f;
        player.turnSpeed = 540f;
        player.cameraRelative = false;

        if (File.Exists(PrefabPath))
            AssetDatabase.DeleteAsset(PrefabPath);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    }

    static void ApplyMaterial(GameObject root, Material mat)
    {
        if (mat == null)
            return;

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    static Bounds GetWorldBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.one);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }
}
