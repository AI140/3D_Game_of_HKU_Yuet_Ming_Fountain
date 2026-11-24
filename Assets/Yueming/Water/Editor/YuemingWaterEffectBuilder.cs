using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Yueming.Water
{
    public static class YuemingWaterEffectBuilder
    {
        private const string AssetRoot = "Assets/Yueming/Water";
        private const string MeshRoot = AssetRoot + "/Meshes";
        private const string MaterialRoot = AssetRoot + "/Materials";
        private const string ShaderPath = AssetRoot + "/Shaders/YuemingPortableWater.shader";
        private const string PrefabPath = AssetRoot + "/Yueming_WaterEffects.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.scene";
        private const string PackagePath = "Yueming_WaterEffects.unitypackage";
        private const string ReportPath = AssetRoot + "/WaterEffectReport.txt";
        private const string PreviewPath = "Assets/Screenshots/yueming_water_effects.png";
        private const string RequestPath = AssetRoot + "/BuildWaterEffects.request.txt";
        private const string RootName = "Yueming_WaterEffects";

        private const float UpperPoolY = 2.795f;
        private const float LowerPoolY = 0.445f;
        private const float UpperPoolCenterZ = -0.355f;
        private const float LowerPoolCenterZ = 1.858f;
        private const float UpperPoolRadius = 2.73f;
        private const float UpperSpillRadius = 2.84f;
        // WB_PondBottom half-extents after local -90° X rotation.
        private const float LowerPoolRadiusX = 7.4360266f;
        private const float LowerPoolRadiusZ = 2.2214198f;

        [InitializeOnLoadMethod]
        private static void RunRequestedBuild()
        {
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.LoadAssetAtPath<TextAsset>(RequestPath) == null)
                    return;

                AssetDatabase.DeleteAsset(RequestPath);
                try
                {
                    Build(true);
                }
                catch (Exception exception)
                {
                    Directory.CreateDirectory(AssetRoot);
                    File.WriteAllText(
                        ReportPath,
                        "FAILED" + Environment.NewLine + exception);
                    Debug.LogException(exception);
                    AssetDatabase.Refresh();
                }
            };
        }

        [MenuItem("Tools/Yueming/Water/Build Portable Water Effects")]
        public static void BuildFromMenu()
        {
            Build(true);
        }

        public static void Build()
        {
            Build(false);
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build(true);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Directory.CreateDirectory(AssetRoot);
                File.WriteAllText(
                    ReportPath,
                    "FAILED" + Environment.NewLine + exception);
                Debug.LogException(exception);
                AssetDatabase.Refresh();
                EditorApplication.Exit(1);
            }
        }

        private static void Build(bool saveScene)
        {
            EnsureFolders();
            AssetDatabase.ImportAsset(
                ShaderPath,
                ImportAssetOptions.ForceUpdate |
                ImportAssetOptions.ForceSynchronousImport);

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException("Water shader failed to import: " + ShaderPath);

            Mesh upperMesh = CreateHalfDiscMesh(
                "Yueming_UpperPool_HalfDisc",
                UpperPoolRadius,
                UpperPoolRadius,
                128,
                20);
            // Use a filled ellipse with centered UVs so pool waves/ripples shade correctly.
            // Size matches WB_PondBottom half-extents (see LowerPoolRadiusX/Z).
            Mesh lowerMesh = CreateEllipseMesh(
                "Yueming_LowerPool_Ellipse",
                LowerPoolRadiusX,
                LowerPoolRadiusZ,
                192,
                24);
            Mesh waterfallMesh = CreateWaterfallMesh(
                "Yueming_Waterfall_Main",
                160,
                48,
                -Mathf.PI * 0.51f,
                Mathf.PI * 0.51f,
                2.812f,
                LowerPoolY + 0.015f,
                UpperSpillRadius,
                3.22f);
            Mesh crestMesh = CreateArcBandMesh(
                "Yueming_Upper_Overflow_Crest",
                128,
                -Mathf.PI * 0.5f,
                Mathf.PI * 0.5f,
                2.62f,
                UpperSpillRadius);
            Mesh impactFoamMesh = CreateArcBandMesh(
                "Yueming_Impact_Foam_Arc",
                128,
                -Mathf.PI * 0.5f,
                Mathf.PI * 0.5f,
                3.00f,
                3.72f);

            Material upperMaterial = CreateMaterial(
                "M_UpperPool_Water",
                shader,
                0f,
                new Color(0.03f, 0.09f, 0.11f, 1f),
                new Color(0.14f, 0.35f, 0.37f, 1f),
                new Color(0.62f, 0.80f, 0.82f, 1f),
                0.40f,
                0.42f,
                0.10f,
                0.025f,
                0.18f,
                0.12f,
                0.05f,
                0f,
                0f,
                3001);
            Material lowerMaterial = CreateMaterial(
                "M_LowerPool_Water",
                shader,
                0f,
                new Color(0.015f, 0.07f, 0.09f, 1f),
                new Color(0.10f, 0.31f, 0.34f, 1f),
                new Color(0.65f, 0.82f, 0.82f, 1f),
                0.56f,
                0.58f,
                0.62f,
                0.28f,
                0.58f,
                0.18f,
                0.05f,
                0.90f,
                1.05f,
                3000);
            lowerMaterial.SetFloat("_RippleSpacing", 5.2f);
            lowerMaterial.SetFloat("_RippleSpeed", 0.58f);
            lowerMaterial.SetFloat("_RippleFade", 9.5f);
            EditorUtility.SetDirty(lowerMaterial);
            Material waterfallMaterial = CreateMaterial(
                "M_Waterfall_Main",
                shader,
                1f,
                new Color(0.012f, 0.07f, 0.11f, 1f),
                new Color(0.22f, 0.55f, 0.66f, 1f),
                new Color(0.78f, 0.92f, 0.94f, 1f),
                0.78f,
                0f,
                0f,
                0f,
                0f,
                0f,
                0f,
                0.92f,
                0f,
                3004);
            ConfigureWaterfallMaterial(
                waterfallMaterial,
                0.72f,
                3.40f,
                12.5f,
                3.6f,
                0.92f,
                0.85f);
            Material waterfallCoreMaterial = CreateMaterial(
                "M_Waterfall_Core",
                shader,
                1f,
                new Color(0.018f, 0.09f, 0.13f, 1f),
                new Color(0.26f, 0.58f, 0.64f, 1f),
                new Color(0.74f, 0.90f, 0.92f, 1f),
                0.88f,
                0f,
                0f,
                0f,
                0f,
                0f,
                0f,
                0.80f,
                0f,
                3005);
            ConfigureWaterfallMaterial(
                waterfallCoreMaterial,
                0.62f,
                2.80f,
                8.5f,
                2.2f,
                0.80f,
                0.70f);

            Material crestMaterial = CreateMaterial(
                "M_Upper_Overflow_Crest",
                shader,
                0f,
                new Color(0.03f, 0.12f, 0.14f, 1f),
                new Color(0.25f, 0.48f, 0.50f, 1f),
                new Color(0.72f, 0.88f, 0.88f, 1f),
                0.46f,
                0.50f,
                0.15f,
                0.03f,
                0.20f,
                0.10f,
                0.28f,
                0f,
                0f,
                3003);
            Material impactFoamMaterial = CreateRippleMaterial(
                "M_Impact_Foam",
                shader,
                0.28f,
                0.42f,
                0.50f,
                6.8f,
                6.3f,
                0.32f,
                3006);
            Material outwardRipplesMaterial = CreateRippleMaterial(
                "M_Lower_Outward_Ripples",
                shader,
                0.36f,
                0.85f,
                0.08f,
                10.5f,
                4.8f,
                0.48f,
                3005);
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            RemoveExistingEffects(scene);

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            root.AddComponent<YuemingWaterFrameRate>();
            YuemingWaterRippleDriver rippleDriver = root.AddComponent<YuemingWaterRippleDriver>();

            GameObject upper = CreateRenderer(
                "01_UpperPool_Water",
                root.transform,
                upperMesh,
                upperMaterial,
                new Vector3(0f, UpperPoolY, UpperPoolCenterZ));
            GameObject lower = CreateRenderer(
                "02_LowerPool_Water",
                root.transform,
                lowerMesh,
                lowerMaterial,
                new Vector3(0f, LowerPoolY, LowerPoolCenterZ));
            GameObject outwardRipples = CreateRenderer(
                "06_Lower_Outward_Ripples",
                root.transform,
                lowerMesh,
                outwardRipplesMaterial,
                new Vector3(0f, LowerPoolY + 0.007f, LowerPoolCenterZ));
            GameObject crest = CreateRenderer(
                "03_Upper_Overflow_Crest",
                root.transform,
                crestMesh,
                crestMaterial,
                new Vector3(0f, 2.825f, UpperPoolCenterZ));
            GameObject waterfall = CreateRenderer(
                "04_UpperToLower_Waterfall",
                root.transform,
                waterfallMesh,
                waterfallMaterial,
                new Vector3(0f, 0f, UpperPoolCenterZ));
            GameObject waterfallCore = CreateRenderer(
                "04b_UpperToLower_Waterfall_Core",
                root.transform,
                waterfallMesh,
                waterfallCoreMaterial,
                new Vector3(0f, 0.01f, UpperPoolCenterZ));
            waterfallCore.transform.localScale = new Vector3(0.94f, 1f, 0.94f);
            GameObject impactFoam = CreateRenderer(
                "05_LowerPool_Impact_Foam",
                root.transform,
                impactFoamMesh,
                impactFoamMaterial,
                new Vector3(0f, LowerPoolY + 0.012f, UpperPoolCenterZ));

            ConfigureRenderer(upper);
            ConfigureRenderer(lower);
            ConfigureRenderer(outwardRipples);
            ConfigureRenderer(crest);
            ConfigureRenderer(waterfall);
            ConfigureRenderer(waterfallCore);
            ConfigureRenderer(impactFoam);

            SerializedObject rippleSo = new SerializedObject(rippleDriver);
            rippleSo.FindProperty("impactSource").objectReferenceValue = impactFoam.transform;
            rippleSo.ApplyModifiedPropertiesWithoutUndo();

            Camera camera = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            if (camera != null)
                RestoreAccidentalPreviewCamera(camera);

            PrefabUtility.SaveAsPrefabAssetAndConnect(
                root,
                PrefabPath,
                InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene)
                EditorSceneManager.SaveScene(scene, ScenePath);

            string packageFullPath = Path.GetFullPath(PackagePath);
            AssetDatabase.ExportPackage(
                new[]
                {
                    PrefabPath,
                    ShaderPath,
                    AssetRoot + "/README_CN.txt",
                },
                packageFullPath,
                ExportPackageOptions.Recurse |
                ExportPackageOptions.IncludeDependencies);

            CapturePreview();

            var report = new List<string>
            {
                "Yueming portable water effects built successfully.",
                "Scene: " + ScenePath,
                "Root: " + RootName,
                "Prefab: " + PrefabPath,
                "Unity package: " + packageFullPath,
                "Upper pool water: " + upper.transform.position,
                "Lower pool water: " + lower.transform.position,
                "Waterfall mesh vertices: " + waterfallMesh.vertexCount,
                "Upper mesh vertices: " + upperMesh.vertexCount,
                "Lower mesh vertices: " + lowerMesh.vertexCount,
                "Impact foam vertices: " + impactFoamMesh.vertexCount,
                "Transparent water renderers: 5",
                "Runtime target frame rate: 60",
                "Preview: " + PreviewPath,
                "Runtime script included: YuemingWaterFrameRate",
                "External textures required: none",
                "Render pipeline: built-in ShaderLab",
            };

            File.WriteAllLines(ReportPath, report);
            AssetDatabase.Refresh();
            Debug.Log(string.Join(Environment.NewLine, report));
        }

        private static void RemoveExistingEffects(Scene scene)
        {
            string[] obsoleteNames =
            {
                RootName,
                "Waterfall_FrontArc_Effect",
                "Waterfall_FrontArc_Effect_OLD",
            };

            var obsoleteObjects = new HashSet<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects().ToArray())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true).ToArray())
                {
                    if (obsoleteNames.Contains(child.name, StringComparer.Ordinal))
                        obsoleteObjects.Add(child.gameObject);
                }
            }

            foreach (GameObject obsolete in obsoleteObjects)
            {
                if (obsolete != null)
                    UnityEngine.Object.DestroyImmediate(obsolete);
            }
        }

        private static void ConfigureWaterfallMaterial(
            Material material,
            float waterfallOpacity,
            float speed,
            float scale,
            float contrast,
            float topFoam,
            float impactFoam)
        {
            material.SetFloat("_WaterfallOpacity", waterfallOpacity);
            material.SetFloat("_FlowSpeed", speed);
            material.SetFloat("_FlowScale", scale);
            material.SetFloat("_FlowContrast", contrast);
            material.SetFloat("_TopFoam", topFoam);
            material.SetFloat("_ImpactFoam", impactFoam);
            EditorUtility.SetDirty(material);
        }

        private static Material CreateMaterial(
            string name,
            Shader shader,
            float mode,
            Color deep,
            Color shallow,
            Color foam,
            float opacity,
            float waveScale,
            float waveSpeed,
            float waveStrength,
            float waveWeight,
            float specular,
            float edgeFoam,
            float impactFoam,
            float rippleStrength,
            int renderQueue)
        {
            Material material = LoadOrCreateMaterial(name, shader);
            material.SetFloat("_Mode", mode);
            material.SetColor("_DeepColor", deep);
            material.SetColor("_ShallowColor", shallow);
            material.SetColor("_FoamColor", foam);
            material.SetColor("_RippleColor", new Color(0.45f, 0.68f, 0.72f, 1f));
            material.SetFloat("_Opacity", opacity);
            material.SetFloat("_WaveScale", waveScale);
            material.SetFloat("_WaveSpeed", waveSpeed);
            material.SetFloat("_WaveStrength", waveStrength);
            material.SetFloat("_WaveWeight", waveWeight);
            material.SetFloat("_Specular", specular);
            material.SetFloat("_EdgeFoam", edgeFoam);
            material.SetFloat("_ImpactFoam", impactFoam);
            material.SetFloat("_RippleStrength", rippleStrength);
            material.SetVector("_ImpactCenter", new Vector4(0f, 0f, UpperPoolCenterZ, 0f));
            material.SetFloat("_ImpactRadius", UpperSpillRadius - 0.12f);
            material.SetFloat("_RippleSpacing", 6.4f);
            material.SetFloat("_RippleSpeed", 0.40f);
            material.SetFloat("_RippleFade", 6.5f);
            material.renderQueue = renderQueue;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateRippleMaterial(
            string name,
            Shader shader,
            float opacity,
            float strength,
            float impactFoam,
            float fade,
            float spacing,
            float speed,
            int renderQueue)
        {
            Material material = LoadOrCreateMaterial(name, shader);
            material.SetFloat("_Mode", 2f);
            material.SetColor("_DeepColor", new Color(0.012f, 0.065f, 0.085f, 1f));
            material.SetColor("_ShallowColor", new Color(0.12f, 0.34f, 0.37f, 1f));
            material.SetColor("_FoamColor", new Color(0.66f, 0.83f, 0.83f, 1f));
            material.SetColor("_RippleColor", new Color(0.45f, 0.68f, 0.72f, 1f));
            material.SetFloat("_Opacity", opacity);
            material.SetFloat("_RippleStrength", strength);
            material.SetFloat("_ImpactFoam", impactFoam);
            material.SetFloat("_RippleFade", fade);
            material.SetFloat("_RippleSpacing", spacing);
            material.SetFloat("_RippleSpeed", speed);
            material.SetVector("_ImpactCenter", new Vector4(0f, 0f, UpperPoolCenterZ, 0f));
            material.SetFloat("_ImpactRadius", UpperSpillRadius - 0.10f);
            material.renderQueue = renderQueue;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string name, Shader shader)
        {
            string path = MaterialRoot + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }
            return material;
        }

        private static GameObject CreateRenderer(
            string name,
            Transform parent,
            Mesh mesh,
            Material material,
            Vector3 position)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = position;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return gameObject;
        }

        private static void ConfigureRenderer(GameObject gameObject)
        {
            MeshRenderer renderer = gameObject.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        private static Mesh CreateHalfDiscMesh(
            string name,
            float radiusX,
            float radiusZ,
            int angularSegments,
            int rings)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { Vector2.zero };
            var normals = new List<Vector3> { Vector3.up };
            var triangles = new List<int>();
            int stride = angularSegments + 1;

            for (int ring = 1; ring <= rings; ring++)
            {
                float rho = ring / (float)rings;
                for (int segment = 0; segment <= angularSegments; segment++)
                {
                    float angle = Mathf.PI * segment / angularSegments;
                    float x = Mathf.Cos(angle) * radiusX * rho;
                    float z = Mathf.Sin(angle) * radiusZ * rho;
                    vertices.Add(new Vector3(x, 0f, z));
                    uvs.Add(new Vector2(x / radiusX, z / radiusZ));
                    normals.Add(Vector3.up);
                }
            }

            for (int segment = 0; segment < angularSegments; segment++)
            {
                triangles.Add(0);
                triangles.Add(2 + segment);
                triangles.Add(1 + segment);
            }

            for (int ring = 1; ring < rings; ring++)
            {
                int inner = 1 + (ring - 1) * stride;
                int outer = 1 + ring * stride;
                for (int segment = 0; segment < angularSegments; segment++)
                {
                    int a = inner + segment;
                    int b = inner + segment + 1;
                    int c = outer + segment;
                    int d = outer + segment + 1;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            return SaveMesh(name, vertices, uvs, normals, triangles);
        }

        private static Mesh CreateEllipseMesh(
            string name,
            float radiusX,
            float radiusZ,
            int angularSegments,
            int rings)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { Vector2.zero };
            var normals = new List<Vector3> { Vector3.up };
            var triangles = new List<int>();

            for (int ring = 1; ring <= rings; ring++)
            {
                float rho = ring / (float)rings;
                for (int segment = 0; segment < angularSegments; segment++)
                {
                    float angle = Mathf.PI * 2f * segment / angularSegments;
                    float x = Mathf.Cos(angle) * radiusX * rho;
                    float z = Mathf.Sin(angle) * radiusZ * rho;
                    vertices.Add(new Vector3(x, 0f, z));
                    uvs.Add(new Vector2(x / radiusX, z / radiusZ));
                    normals.Add(Vector3.up);
                }
            }

            for (int segment = 0; segment < angularSegments; segment++)
            {
                int next = (segment + 1) % angularSegments;
                triangles.Add(0);
                triangles.Add(1 + next);
                triangles.Add(1 + segment);
            }

            for (int ring = 1; ring < rings; ring++)
            {
                int inner = 1 + (ring - 1) * angularSegments;
                int outer = 1 + ring * angularSegments;
                for (int segment = 0; segment < angularSegments; segment++)
                {
                    int next = (segment + 1) % angularSegments;
                    int a = inner + segment;
                    int b = inner + next;
                    int c = outer + segment;
                    int d = outer + next;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            return SaveMesh(name, vertices, uvs, normals, triangles);
        }

        private static Mesh CreateWaterfallMesh(
            string name,
            int columns,
            int rows,
            float startAngle,
            float endAngle,
            float topY,
            float bottomY,
            float topRadius,
            float bottomRadius)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int row = 0; row < rows; row++)
            {
                float v = row / (float)(rows - 1);
                float y = Mathf.Lerp(topY, bottomY, v);
                float radius = Mathf.Lerp(topRadius, bottomRadius, v) +
                    Mathf.Sin(v * Mathf.PI) * 0.025f;

                for (int column = 0; column < columns; column++)
                {
                    float u = column / (float)(columns - 1);
                    float angle = Mathf.Lerp(startAngle, endAngle, u);
                    float sin = Mathf.Sin(angle);
                    float cos = Mathf.Cos(angle);
                    float x = sin * radius;
                    float z = cos * radius;
                    vertices.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                    normals.Add(new Vector3(sin, 0f, cos).normalized);
                }
            }

            for (int row = 0; row < rows - 1; row++)
            {
                for (int column = 0; column < columns - 1; column++)
                {
                    int a = row * columns + column;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            return SaveMesh(name, vertices, uvs, normals, triangles);
        }

        private static Mesh CreateArcBandMesh(
            string name,
            int segments,
            float startAngle,
            float endAngle,
            float innerRadius,
            float outerRadius)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int segment = 0; segment <= segments; segment++)
            {
                float u = segment / (float)segments;
                float angle = Mathf.Lerp(startAngle, endAngle, u);
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                AddArcBandVertex(
                    vertices,
                    uvs,
                    normals,
                    sin * innerRadius,
                    cos * innerRadius);
                AddArcBandVertex(
                    vertices,
                    uvs,
                    normals,
                    sin * outerRadius,
                    cos * outerRadius);
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int innerA = segment * 2;
                int outerA = innerA + 1;
                int innerB = innerA + 2;
                int outerB = innerA + 3;
                triangles.Add(innerA);
                triangles.Add(innerB);
                triangles.Add(outerA);
                triangles.Add(innerB);
                triangles.Add(outerB);
                triangles.Add(outerA);
            }

            return SaveMesh(name, vertices, uvs, normals, triangles);
        }

        private static void AddArcBandVertex(
            List<Vector3> vertices,
            List<Vector2> uvs,
            List<Vector3> normals,
            float x,
            float z)
        {
            vertices.Add(new Vector3(x, 0f, z));
            uvs.Add(new Vector2(
                x / LowerPoolRadiusX,
                (z + UpperPoolCenterZ - LowerPoolCenterZ) / LowerPoolRadiusZ));
            normals.Add(Vector3.up);
        }

        private static Mesh SaveMesh(
            string name,
            List<Vector3> vertices,
            List<Vector2> uvs,
            List<Vector3> normals,
            List<int> triangles)
        {
            string path = MeshRoot + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                mesh.Clear();
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void RestoreAccidentalPreviewCamera(Camera camera)
        {
            bool matchesOldPreview =
                Vector3.Distance(
                    camera.transform.position,
                    new Vector3(0f, 4.25f, 9.65f)) < 0.02f &&
                Mathf.Abs(camera.fieldOfView - 42f) < 0.2f;
            if (!matchesOldPreview)
                return;

            camera.transform.position = new Vector3(0f, 3.35f, 7.3f);
            camera.transform.rotation = new Quaternion(
                0f,
                0.9916414f,
                -0.12902477f,
                0f);
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(
                0.19215687f,
                0.3019608f,
                0.4745098f,
                0f);
        }

        private static void CapturePreview()
        {
            const int width = 1600;
            const int height = 900;
            GameObject cameraObject = new GameObject("__YuemingWaterPreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.23f, 0.28f, 0.34f, 1f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;
            camera.allowHDR = true;

            CaptureCameraView(
                camera,
                PreviewPath,
                width,
                height,
                new Vector3(0f, 5.0f, 11.0f),
                new Vector3(0f, 1.4f, 1.2f),
                45f);
            CaptureCameraView(
                camera,
                AssetRoot + "/Preview_Top.png",
                width,
                height,
                new Vector3(0f, 11.5f, 6.8f),
                new Vector3(0f, 0.5f, 1.0f),
                44f);
            CaptureCameraView(
                camera,
                AssetRoot + "/Preview_Front_Close.png",
                width,
                height,
                new Vector3(0f, 3.35f, 6.4f),
                new Vector3(0f, 1.75f, 1.1f),
                40f);

            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static void CaptureCameraView(
            Camera camera,
            string outputPath,
            int width,
            int height,
            Vector3 position,
            Vector3 lookAt,
            float fieldOfView)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(
                lookAt - position,
                Vector3.up);
            camera.fieldOfView = fieldOfView;

            RenderTexture target = RenderTexture.GetTemporary(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;

            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(
                    width,
                    height,
                    TextureFormat.RGB24,
                    false,
                    false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(
                    Path.GetFullPath(outputPath),
                    texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Yueming");
            EnsureFolder("Assets/Yueming", "Water");
            EnsureFolder(AssetRoot, "Editor");
            EnsureFolder(AssetRoot, "Meshes");
            EnsureFolder(AssetRoot, "Materials");
            EnsureFolder(AssetRoot, "Shaders");
            EnsureFolder("Assets", "Screenshots");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
