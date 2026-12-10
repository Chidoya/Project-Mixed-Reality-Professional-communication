using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProCommVR.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// nurse-lod-variants: the surgical nurse with three levels of detail in six looks (woman and man; young, adult,
    /// older), made by Tools/Blender/nurse_lod_variants.py in Assets/_Project/Art/Generated/Characters/NurseLOD:
    /// <list type="number">
    /// <item>Textures at the size of the download: the clothes atlas (4096 x 2048, with the eyes), its normal map and its
    /// specular-gloss map, one skin texture per look (2048), the skin normal map per age, the skin specular-gloss map and
    /// the grey hair texture (alpha).</item>
    /// <item>URP Lit materials in Assets/_Project/Materials/Characters/NurseLOD, in the specular workflow of the download
    /// (RGB the specular colour, A the gloss): that is where the shine of the original comes from. NurseLOD_Clothes,
    /// NurseLOD_Hair (cutout, the hair colour of NurseLOD.json) and NurseLOD_&lt;look&gt;_Skin. The slots for
    /// <see cref="CharacterVariation"/> colours: Skin and Hair (Clothes also holds the eyes: not recoloured).</item>
    /// <item>Every FBX as Humanoid with the bone mapping of Liam's Nurse_Female_Scrubs and its own T-pose, as the
    /// first nurse (<see cref="CharacterVariationsSetup"/>).</item>
    /// <item>The prefabs Assets/_Project/Prefabs/Characters/NurseLOD/NurseLOD_&lt;look&gt;.prefab with Liam's Animator
    /// Controller (Nurse_Female_Scrubs, the men Nurse_Male_Scrubs) and a LODGroup: LOD0 (about 17,700 triangles) up to
    /// about 3 m, LOD1 (about 7,200) up to about 8 m, LOD2 (about 2,700) beyond, not drawn beyond about 80 m.</item>
    /// <item>The catalog again (<see cref="CharacterVariationsSetup.SetupVariations"/>): its LOD_Nurse_* variations give
    /// the looks skin and hair colours and heights.</item>
    /// </list>
    /// Safe to run again (assets updated in place). Batchmode:
    ///   -executeMethod ProCommVR.Editor.NurseLodVariantsSetup.Run -quit
    /// Previews (needs graphics, no -nographics): -executeMethod ProCommVR.Editor.NurseLodVariantsSetup.RenderPreviews -quit
    /// </summary>
    public static class NurseLodVariantsSetup
    {
        internal const string GeneratedFolder = "Assets/_Project/Art/Generated/Characters/NurseLOD";
        private const string JsonPath = GeneratedFolder + "/NurseLOD.json";
        private const string MaterialFolder = "Assets/_Project/Materials/Characters/NurseLOD";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Characters/NurseLOD";
        private const string MaleControllerPath = "Assets/Character/Nurse_Male_Scrubs/Nurse_Male_Scrubs.controller";
        private const string LiamNurseFbxPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.fbx";
        private const string PreviewFolder = "docs/Screenshots/nurse_lod_variants";
        internal const string VariationPrefix = "LOD_Nurse_";
        private const string LogPrefix = "[NurseLOD] ";

        /// <summary>The six looks (the file names of the Blender script).</summary>
        internal static readonly string[] Looks = { "Female_Young", "Female_Adult", "Female_Older", "Male_Young", "Male_Adult", "Male_Older" };

        /// <summary>
        /// Screen height (fraction) below which the next LOD shows. With the Quest 3 field of view (about 96 degrees
        /// vertical) a 1.75 m person fills 1.75 / (2 * d * tan 48) of the screen: 0.26 at 3 m, 0.10 at 8 m, 0.01 at
        /// about 80 m (not drawn beyond). The LOD bias of the Mobile quality level (Android) is 1; in the editor (PC, LOD
        /// bias 2) every switch happens at twice the distance.
        /// </summary>
        private static readonly float[] Transitions = { 0.26f, 0.10f, 0.01f };

        internal static string PrefabPath(string look) => $"{PrefabFolder}/NurseLOD_{look}.prefab";
        private static string FbxPath(string look) => $"{GeneratedFolder}/NurseLOD_{look}.fbx";
        private static string Generated(string file) => $"{GeneratedFolder}/{file}";
        private static string AgeOf(string look) => look.Substring(look.IndexOf('_') + 1);
        private static bool IsMale(string look) => look.StartsWith("Male", StringComparison.Ordinal);

        /// <summary>How a texture is imported (also used by <see cref="DoctorLodSetup"/>).</summary>
        internal enum TextureKind
        {
            Colour,
            Normal,
            SpecGloss,
            Cutout,
        }

        [MenuItem("ProCommVR/Setup/Nurse LOD Variants")]
        public static void Run()
        {
            var missing = Looks.Where(look => AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(look)) == null).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}{string.Join(", ", missing.Select(FbxPath))} not found: run Tools/Blender/nurse_lod_variants.py first (Tools/Blender/README.md).");
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);
            var json = File.ReadAllText(JsonPath);

            var clothes = SetupMaterial($"{MaterialFolder}/NurseLOD_Clothes.mat",
                SetupTexture(Generated("NurseLOD_Clothes_Albedo.jpg"), 4096, TextureKind.Colour),
                SetupTexture(Generated("NurseLOD_Clothes_Normal.jpg"), 4096, TextureKind.Normal),
                SetupTexture(Generated("NurseLOD_Clothes_SpecGloss.png"), 2048, TextureKind.SpecGloss), Color.white, false);
            var hair = SetupMaterial($"{MaterialFolder}/NurseLOD_Hair.mat",
                SetupTexture(Generated("NurseLOD_Hair.png"), 1024, TextureKind.Cutout), null, null, HairColour(json), true);
            var skinSpecGloss = SetupTexture(Generated("NurseLOD_Skin_SpecGloss.png"), 1024, TextureKind.SpecGloss);
            var normals = new Dictionary<string, Texture2D>();
            foreach (var look in Looks)
            {
                var age = AgeOf(look);
                if (!normals.TryGetValue(age, out var normal))
                    normals[age] = normal = SetupTexture(Generated($"NurseLOD_Skin_Normal_{age}.jpg"), 2048, TextureKind.Normal);
                var skin = SetupMaterial($"{MaterialFolder}/NurseLOD_{look}_Skin.mat",
                    SetupTexture(Generated($"NurseLOD_{look}_Skin.jpg"), 2048, TextureKind.Colour), normal, skinSpecGloss, Color.white, false);
                SetupModel(look, clothes, skin, hair);
                var prefab = SetupPrefab(look);
                var lods = prefab.GetComponent<LODGroup>().GetLODs();
                Debug.Log($"{LogPrefix}{PrefabPath(look)}: " + string.Join(", ", lods.Select((l, i) =>
                    $"LOD{i} {l.renderers.OfType<SkinnedMeshRenderer>().Sum(r => r.sharedMesh.triangles.Length / 3)} triangles " +
                    $"{l.renderers.Sum(r => r.sharedMaterials.Length)} materials until {l.screenRelativeTransitionHeight:0.00}")));
            }

            // The catalog with the LOD_Nurse_* variations (the whole catalog is written again, as its own setup does).
            var nurse = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterVariationsSetup.NursePrefabPath);
            if (nurse == null)
                throw new InvalidOperationException($"{LogPrefix}{CharacterVariationsSetup.NursePrefabPath} not found: run 'ProCommVR > Setup > Character Variations' first.");
            var catalog = CharacterVariationsSetup.SetupVariations(nurse);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{Looks.Length} prefabs; the catalog has {catalog.Variations.Count(v => v != null && v.Id.StartsWith(VariationPrefix, StringComparison.Ordinal))} " +
                      $"{VariationPrefix}* variations ({catalog.Variations.Count} in all).");
        }

        /// <summary>The hair colour of NurseLOD.json. Blender multiplies it in linear space: Unity takes material colours
        /// in sRGB, so the same colour is its gamma value.</summary>
        private static Color HairColour(string json)
        {
            var m = Regex.Match(json, "\"hair\":\\s*\\{[^}]*\"color\":\\s*\\[\\s*([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)");
            if (!m.Success)
                throw new InvalidOperationException($"{LogPrefix}no hair colour in {JsonPath}.");
            float F(int group) => float.Parse(m.Groups[group].Value, CultureInfo.InvariantCulture);
            return new Color(F(1), F(2), F(3), 1f).gamma;
        }

        internal static Texture2D SetupTexture(string path, int size, TextureKind kind)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                throw new InvalidOperationException($"texture {path} not found.");
            importer.textureType = kind == TextureKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.maxTextureSize = size;
            importer.mipmapEnabled = true;
            // The specular colour is a colour (sRGB, as Unity expects it); its alpha, the gloss, is read as it is.
            importer.sRGBTexture = kind != TextureKind.Normal;
            var alpha = kind == TextureKind.SpecGloss || kind == TextureKind.Cutout;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = kind == TextureKind.Cutout;
            // Cutout: keep the coverage of thin hair and lashes in the lower mipmaps (else they vanish at a distance).
            importer.mipMapsPreserveCoverage = kind == TextureKind.Cutout;
            importer.alphaTestReferenceValue = 0.5f;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// URP Lit in the specular workflow. With a specular-gloss map: its RGB is the specular colour, its alpha the
        /// smoothness (times _Smoothness 1), as the download's specular and gloss maps. Without one (the hair): the
        /// reflectance of skin and cloth (4%) and smoothness 0.5, as the Blender previews.
        /// </summary>
        internal static Material SetupMaterial(string path, Texture2D baseMap, Texture2D normalMap, Texture2D specGloss, Color color, bool clip)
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
            CharacterVariationApplier.SetBaseColor(material, color);

            material.SetFloat("_WorkflowMode", 0f);
            material.EnableKeyword("_SPECULAR_SETUP");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            if (specGloss != null)
            {
                material.SetTexture("_SpecGlossMap", specGloss);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetColor("_SpecColor", Color.white);
                material.SetFloat("_Smoothness", 1f);
                material.SetFloat("_GlossMapScale", 1f);
            }
            else
            {
                material.SetTexture("_SpecGlossMap", null);
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetColor("_SpecColor", new Color(0.22f, 0.22f, 0.22f, 1f)); // 0.04 linear
                material.SetFloat("_Smoothness", 0.5f);
            }
            material.SetFloat("_SpecularHighlights", 1f);
            material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.SetFloat("_EnvironmentReflections", 1f);
            material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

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
            // As the other characters: no shadows (cost on the Quest).
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>As the first nurse: meters, Blender's axes baked, no animations, no blend shapes, the three materials
        /// remapped, Humanoid with the mapping of Liam's nurse and the T-pose of this model, turned to face +Z.</summary>
        private static void SetupModel(string look, Material clothes, Material skin, Material hair)
        {
            var path = FbxPath(look);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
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
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "NurseLOD_Clothes"), clothes);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "NurseLOD_Skin"), skin);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "NurseLOD_Hair"), hair);
            // First Generic, so the hierarchy (with the axis conversion) is there to read the T-pose from.
            if (importer.animationType != ModelImporterAnimationType.Human)
                importer.animationType = ModelImporterAnimationType.Generic;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var liam = (ModelImporter)AssetImporter.GetAtPath(LiamNurseFbxPath);
            var description = liam.humanDescription;
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var missing = description.human.Where(h => !names.Contains(h.boneName)).Select(h => h.boneName).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}{look} misses bones of Liam's mapping: {string.Join(", ", missing)}.");
            description.skeleton = model.GetComponentsInChildren<Transform>(true)
                .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale })
                .ToArray();
            CharacterVariationsSetup.TurnSkeletonToFaceForward(description, model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException($"{LogPrefix}the humanoid avatar of {path} is not valid.");
        }

        private static GameObject SetupPrefab(string look)
        {
            XRTestSceneBuilder.EnsureFolder(PrefabFolder);
            var controllerPath = IsMale(look) ? MaleControllerPath : CharacterVariationsSetup.NurseControllerPath;
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            if (controller == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's controller {controllerPath} not found.");
            var path = PrefabPath(look);
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(path)
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(look)));
            try
            {
                root.name = $"NurseLOD_{look}";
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
                        throw new InvalidOperationException($"{LogPrefix}no mesh named *_LOD{i} in {FbxPath(look)}.");
                    lods[i] = new LOD(Transitions[i], new Renderer[] { renderer });
                }
                group.SetLODs(lods);
                group.fadeMode = LODFadeMode.None;
                group.RecalculateBounds();
                return PrefabUtility.SaveAsPrefabAsset(root, path);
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
        /// Renders the LOD_Nurse_* variations of the catalog in Unity (URP, the real materials, Idle sampled) into
        /// docs/Screenshots/nurse_lod_variants: the row from the front, their faces in a grid, one look with each LOD
        /// forced, and the LODGroup choosing by itself at 1.5, 5 and 12 m with a 96 degree camera.
        /// </summary>
        public static void RenderPreviews()
        {
            // (The new scene first: opening it unloads assets loaded before, the variations too.)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = CharacterVariationsSetup.LoadCatalog();
            var variations = catalog != null
                ? catalog.Variations.Where(v => v != null && v.Id.StartsWith(VariationPrefix, StringComparison.Ordinal)).ToList()
                : new List<CharacterVariation>();
            if (variations.Count == 0)
                throw new InvalidOperationException($"{LogPrefix}no {VariationPrefix}* variations: run Run() first.");
            Directory.CreateDirectory(PreviewFolder);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = new Vector3(6f, 1f, 6f);
            var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMaterial.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.82f));
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            const float spacing = 0.9f;
            var start = -spacing * (variations.Count - 1) / 2f;
            var people = new List<GameObject>();
            for (var i = 0; i < variations.Count; i++)
            {
                var person = (GameObject)PrefabUtility.InstantiatePrefab(variations[i].BasePrefab);
                // Sampled in Idle, the Humanoid body faces the root's forward (+Z, the cameras). The first on the left.
                person.transform.SetPositionAndRotation(new Vector3(-(start + i * spacing), 0f, 0f), Quaternion.identity);
                CharacterVariationApplier.Apply(person, variations[i]);
                people.Add(person);
            }
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.6f, 0.63f, 0.67f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;

            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                foreach (var person in people)
                {
                    var controller = person.GetComponent<Animator>().runtimeAnimatorController;
                    var idle = controller.animationClips.FirstOrDefault(c => c.name == "Idle");
                    if (idle != null)
                        AnimationMode.SampleAnimationClip(person, idle, idle.length * 0.3f);
                }
                AnimationMode.EndSampling();
                foreach (var person in people)
                    person.GetComponent<LODGroup>().ForceLOD(0);

                var width = spacing * variations.Count + 0.6f;
                Save(Shot(camera, new Vector3(0f, 1.0f, width * 0.95f), new Vector3(0f, 0.95f, 0f), 30f, 2600, 1000), "unity_variants_row");

                const int cell = 560;
                var columns = Mathf.Min(4, variations.Count);
                var rows = (variations.Count + columns - 1) / columns;
                var faces = new Texture2D(cell * columns, cell * rows, TextureFormat.RGB24, false);
                for (var i = 0; i < people.Count; i++)
                {
                    var head = people[i].GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;
                    var shot = Shot(camera, head + new Vector3(0.12f, 0.02f, 0.55f), head, 35f, cell, cell);
                    faces.SetPixels(cell * (i % columns), cell * (rows - 1 - i / columns), cell, cell, shot.GetPixels());
                    Object.DestroyImmediate(shot);
                }
                faces.Apply();
                Save(faces, "unity_variants_faces");

                // One look, each LOD forced (the oldest man: the most changed from the download).
                var one = people[people.Count - 1];
                var center = one.transform.position;
                var oneHead = one.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;
                var group = one.GetComponent<LODGroup>();
                foreach (var person in people.Where(p => p != one))
                    person.SetActive(false);
                for (var i = 0; i < 3; i++)
                {
                    group.ForceLOD(i);
                    Save(Shot(camera, center + new Vector3(0f, 1.0f, 3.2f), center + new Vector3(0f, 0.95f, 0f), 40f, 720, 1000), $"unity_lod{i}_front");
                    Save(Shot(camera, oneHead + new Vector3(0.12f, 0.02f, 0.55f), oneHead, 35f, 700, 700), $"unity_lod{i}_face");
                }
                foreach (var person in people)
                {
                    person.SetActive(true);
                    person.GetComponent<LODGroup>().ForceLOD(-1);
                }
                foreach (var distance in new[] { 1.5f, 5f, 12f })
                    Save(Shot(camera, new Vector3(0f, 1.6f, distance), new Vector3(0f, 1.0f, 0f), 96f, 900, 900), $"unity_auto_{distance:0.#}m".Replace('.', '_'));
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                    AnimationMode.StopAnimationMode();
            }
            Debug.Log($"{LogPrefix}previews of {variations.Count} variations in {PreviewFolder}");
        }

        private static Texture2D Shot(Camera camera, Vector3 position, Vector3 target, float fov, int width, int height)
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
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(rt);
            return texture;
        }

        private static void Save(Texture2D texture, string name)
        {
            File.WriteAllBytes(Path.Combine(PreviewFolder, name + ".jpg"), texture.EncodeToJPG(85));
            Object.DestroyImmediate(texture);
        }
    }
}
