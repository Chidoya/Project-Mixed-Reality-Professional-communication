using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// The surgical nurse with three levels of detail, made by Tools/Blender/nurse_surgical_lod.py
    /// (Assets/_Project/Art/Generated/Characters/NurseSurgicalLOD):
    /// <list type="number">
    /// <item>Textures: the base colour atlas (2048), the normal map atlas (1024) and the cutout atlas of hair and
    /// eyelashes (1024, alpha).</item>
    /// <item>Two URP Lit materials in Assets/_Project/Materials/Characters/NurseSurgicalLOD: Opaque (base colour and
    /// normal map) and Cutout (alpha clipped, both faces). Every LOD is one skinned mesh with these two materials.</item>
    /// <item>The FBX as Humanoid with the bone mapping of Liam's Nurse_Female_Scrubs (same bone names), like the first
    /// nurse (CharacterVariationsSetup).</item>
    /// <item>The prefab Assets/_Project/Prefabs/Characters/NurseSurgical_LOD.prefab with Liam's Animator Controller and a
    /// LODGroup: LOD0 up to about 3 m, LOD1 up to about 8 m, LOD2 beyond.</item>
    /// </list>
    /// Not used in any scene yet: Jalil reviews it first. Safe to run again. Batchmode:
    ///   -executeMethod ProCommVR.Editor.NurseSurgicalLodSetup.Run -quit
    /// Previews (needs graphics, no -nographics): -executeMethod ProCommVR.Editor.NurseSurgicalLodSetup.RenderPreviews -quit
    /// </summary>
    public static class NurseSurgicalLodSetup
    {
        private const string GeneratedFolder = "Assets/_Project/Art/Generated/Characters/NurseSurgicalLOD";
        private const string FbxPath = GeneratedFolder + "/NurseSurgical_LOD.fbx";
        private const string AlbedoPath = GeneratedFolder + "/NurseSurgical_LOD_Albedo.jpg";
        private const string NormalPath = GeneratedFolder + "/NurseSurgical_LOD_Normal.jpg";
        private const string CutoutPath = GeneratedFolder + "/NurseSurgical_LOD_Cutout.png";
        private const string MaterialFolder = "Assets/_Project/Materials/Characters/NurseSurgicalLOD";
        private const string OpaqueMaterialPath = MaterialFolder + "/NurseSurgical_LOD_Opaque.mat";
        private const string CutoutMaterialPath = MaterialFolder + "/NurseSurgical_LOD_Cutout.mat";
        internal const string PrefabPath = "Assets/_Project/Prefabs/Characters/NurseSurgical_LOD.prefab";
        private const string LiamNurseFbxPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.fbx";
        private const string PreviewFolder = "docs/Screenshots/nurse_lod";
        private const string LogPrefix = "[NurseSurgicalLOD] ";

        /// <summary>
        /// Screen height (fraction) below which the next LOD shows. With the Quest 3 field of view (about 96 degrees
        /// vertical) a 1.75 m person fills 1.75 / (2 * d * tan 48) of the screen: 0.26 at 3 m, 0.10 at 8 m.
        /// Below 0.01 (about 80 m) she is not drawn.
        /// </summary>
        private static readonly float[] Transitions = { 0.26f, 0.10f, 0.01f };

        [MenuItem("ProCommVR/Setup/Nurse Surgical LOD")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
                throw new InvalidOperationException($"{LogPrefix}{FbxPath} not found: run Tools/Blender/nurse_surgical_lod.py first.");
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);
            var albedo = SetupTexture(AlbedoPath, 2048, TextureImporterType.Default, alpha: false);
            var normal = SetupTexture(NormalPath, 1024, TextureImporterType.NormalMap, alpha: false);
            var cutout = SetupTexture(CutoutPath, 1024, TextureImporterType.Default, alpha: true);
            var opaque = SetupMaterial(OpaqueMaterialPath, albedo, normal, clip: false);
            var clipped = SetupMaterial(CutoutMaterialPath, cutout, null, clip: true);
            SetupModel(opaque, clipped);
            var prefab = SetupPrefab();
            AssetDatabase.SaveAssets();
            var group = prefab.GetComponent<LODGroup>();
            var lods = group.GetLODs();
            Debug.Log($"{LogPrefix}prefab '{PrefabPath}': {lods.Length} LODs, " + string.Join(", ", lods.Select((l, i) =>
                $"LOD{i} {l.renderers.OfType<SkinnedMeshRenderer>().Sum(r => r.sharedMesh.triangles.Length / 3)} triangles " +
                $"{l.renderers.Sum(r => r.sharedMaterials.Length)} materials until {l.screenRelativeTransitionHeight:0.00}")));
        }

        private static Texture2D SetupTexture(string path, int size, TextureImporterType type, bool alpha)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                throw new InvalidOperationException($"{LogPrefix}texture {path} not found.");
            importer.textureType = type;
            importer.maxTextureSize = size;
            importer.mipmapEnabled = true;
            if (type == TextureImporterType.Default)
                importer.sRGBTexture = true;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            // Cutout: keep the coverage of thin hair and lashes in the lower mipmaps (else they vanish at a distance).
            importer.mipMapsPreserveCoverage = alpha;
            importer.alphaTestReferenceValue = 0.5f;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material SetupMaterial(string path, Texture2D baseMap, Texture2D normalMap, bool clip)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", baseMap);
            material.SetTexture("_MainTex", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f); // as Liam's character materials: cloth and skin, little shine
            material.SetFloat("_Metallic", 0f);
            if (normalMap != null)
            {
                material.SetTexture("_BumpMap", normalMap);
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }
            material.SetFloat("_AlphaClip", clip ? 1f : 0f);
            material.SetFloat("_Cutoff", 0.5f);
            material.SetFloat("_Cull", clip ? (float)CullMode.Off : (float)CullMode.Back);
            if (clip)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.SetOverrideTag("RenderType", "TransparentCutout");
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = -1;
                material.SetOverrideTag("RenderType", "Opaque");
            }
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>As the first nurse: meters, Blender's axes baked, no animations, no blend shapes, the two materials
        /// remapped, Humanoid with the mapping of Liam's nurse and the T-pose of this model, turned to face +Z.</summary>
        private static void SetupModel(Material opaque, Material cutout)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "NurseSurgical_LOD_Opaque"), opaque);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "NurseSurgical_LOD_Cutout"), cutout);
            if (importer.animationType != ModelImporterAnimationType.Human)
                importer.animationType = ModelImporterAnimationType.Generic;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var liam = (ModelImporter)AssetImporter.GetAtPath(LiamNurseFbxPath);
            var description = liam.humanDescription;
            var names = model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            var missing = description.human.Where(h => !names.Contains(h.boneName)).Select(h => h.boneName).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}the nurse misses bones of Liam's mapping: {string.Join(", ", missing)}.");
            description.skeleton = model.GetComponentsInChildren<Transform>(true)
                .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale })
                .ToArray();
            CharacterVariationsSetup.TurnSkeletonToFaceForward(description, model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException($"{LogPrefix}the humanoid avatar of {FbxPath} is not valid.");
        }

        private static GameObject SetupPrefab()
        {
            XRTestSceneBuilder.EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterVariationsSetup.NurseControllerPath);
            if (controller == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's controller {CharacterVariationsSetup.NurseControllerPath} not found.");
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(PrefabPath)
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath));
            try
            {
                root.name = "NurseSurgical_LOD";
                var animator = root.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var skin in skins)
                {
                    skin.shadowCastingMode = ShadowCastingMode.Off;
                    skin.receiveShadows = false;
                    skin.updateWhenOffscreen = false;
                    skin.skinnedMotionVectors = false;
                }
                var group = root.GetComponent<LODGroup>() ?? root.AddComponent<LODGroup>();
                var lods = new LOD[Transitions.Length];
                for (var i = 0; i < lods.Length; i++)
                {
                    var renderer = skins.FirstOrDefault(s => s.name.EndsWith($"_LOD{i}", StringComparison.Ordinal));
                    if (renderer == null)
                        throw new InvalidOperationException($"{LogPrefix}no mesh named *_LOD{i} in {FbxPath}.");
                    lods[i] = new LOD(Transitions[i], new Renderer[] { renderer });
                }
                group.SetLODs(lods);
                group.fadeMode = LODFadeMode.None;
                group.RecalculateBounds();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                if (exists)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    Object.DestroyImmediate(root);
            }
        }

        // ---- Previews (for review, not a test) --------------------------------------------------------------------------

        /// <summary>
        /// Renders the prefab in Unity (URP, the real materials) into docs/Screenshots/nurse_lod: each LOD forced, from
        /// the front and the face, and the LODGroup choosing by itself at 1.5, 5 and 12 m with a 96 degree camera.
        /// </summary>
        public static void RenderPreviews()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException($"{LogPrefix}run Run() first.");
            Directory.CreateDirectory(PreviewFolder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
            var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMaterial.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.82f));
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            var nurse = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            // The mesh faces -Z (Blender's front, like Liam's characters): turned to the cameras on +Z.
            nurse.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var group = nurse.GetComponent<LODGroup>();
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.6f, 0.63f, 0.67f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;

            for (var i = 0; i < 3; i++)
            {
                group.ForceLOD(i);
                Shot(camera, $"unity_lod{i}_front", new Vector3(0f, 1.0f, 3.2f), new Vector3(0f, 0.9f, 0f), 40f, 720, 1000);
                Shot(camera, $"unity_lod{i}_face", new Vector3(0.25f, 1.6f, 0.75f), new Vector3(0f, 1.57f, 0f), 40f, 800, 800);
            }
            group.ForceLOD(-1);
            foreach (var distance in new[] { 1.5f, 5f, 12f })
                Shot(camera, $"unity_auto_{distance:0.#}m".Replace('.', '_'), new Vector3(0f, 1.6f, distance), new Vector3(0f, 1.0f, 0f), 96f, 900, 900);
            Debug.Log($"{LogPrefix}previews in {PreviewFolder}");
        }

        private static void Shot(Camera camera, string name, Vector3 position, Vector3 target, float fov, int width, int height)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.fieldOfView = fov;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(PreviewFolder, name + ".jpg"), texture.EncodeToJPG(85));
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
        }
    }
}
