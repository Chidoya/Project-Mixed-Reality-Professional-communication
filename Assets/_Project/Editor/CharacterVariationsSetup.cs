using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProCommVR.Characters;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// character-variations: the new surgical nurse in Unity and the first set of character variations.
    /// <list type="number">
    /// <item>The nurse that Tools/Blender/nurse_surgical.py made (Assets/_Project/Art/Generated/Characters/NurseSurgical):
    /// textures at most 1024/512, URP Lit materials in Assets/_Project/Materials/Characters/NurseSurgical (base map plus
    /// the default colour from NurseSurgical.json), the FBX as Humanoid with the bone mapping of Liam's
    /// Nurse_Female_Scrubs (same bone names), and the prefab Assets/_Project/Prefabs/Characters/NurseSurgical.prefab with
    /// Liam's Animator Controller of Nurse_Female_Scrubs (referenced), no root motion, no shadows.</item>
    /// <item>The variation assets (Assets/_Project/Settings/Characters/Variations), the catalog
    /// (Assets/_Project/Settings/Characters/CharacterVariations.asset) and their material assets
    /// (Assets/_Project/Materials/Characters/Variations, one per variation and slot, reused on a rerun).</item>
    /// </list>
    /// Safe to run again: existing assets are updated in place (same GUIDs and file IDs). Batchmode:
    ///   -executeMethod ProCommVR.Editor.CharacterVariationsSetup.Run -quit
    /// Also registers the material source the applier uses outside Play mode (<see cref="VariationMaterial"/>).
    /// </summary>
    [InitializeOnLoad]
    public static class CharacterVariationsSetup
    {
        internal const string GeneratedFolder = "Assets/_Project/Art/Generated/Characters/NurseSurgical";
        internal const string FbxPath = GeneratedFolder + "/NurseSurgical.fbx";
        private const string JsonPath = GeneratedFolder + "/NurseSurgical.json";
        private const string MaterialFolder = "Assets/_Project/Materials/Characters/NurseSurgical";
        internal const string NursePrefabPath = "Assets/_Project/Prefabs/Characters/NurseSurgical.prefab";
        private const string LiamNurseFbxPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.fbx";
        internal const string NurseControllerPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.controller";
        internal const string CatalogPath = "Assets/_Project/Settings/Characters/CharacterVariations.asset";
        private const string VariationFolder = "Assets/_Project/Settings/Characters/Variations";
        internal const string VariationMaterialFolder = "Assets/_Project/Materials/Characters/Variations";
        private const string LogPrefix = "[CharacterVariations] ";

        /// <summary>Max texture size per slot (the body with the face 1024, the rest 512).</summary>
        private static readonly Dictionary<string, int> TextureSize = new Dictionary<string, int>
        {
            ["Skin"] = 1024, ["Top"] = 512, ["Bottom"] = 512, ["Shoes"] = 512, ["Hat"] = 512, ["Mask"] = 512,
            ["Gloves"] = 512, ["Hair"] = 256,
        };

        static CharacterVariationsSetup()
        {
            CharacterVariationApplier.EditModeMaterials = VariationMaterial;
        }

        [MenuItem("ProCommVR/Setup/Character Variations")]
        public static void Run()
        {
            var nurse = SetupNurse();
            GeneratedCharactersSetup.Setup();
            var catalog = SetupVariations(nurse);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}nurse prefab '{NursePrefabPath}', {catalog.Variations.Count} variations in '{CatalogPath}'.");
        }

        /// <summary>The catalog asset (null before the setup ran).</summary>
        public static CharacterVariationCatalog LoadCatalog() => AssetDatabase.LoadAssetAtPath<CharacterVariationCatalog>(CatalogPath);

        // ---- 1. The new nurse -------------------------------------------------------------------------------------------

        internal static GameObject SetupNurse()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
                throw new InvalidOperationException($"{LogPrefix}{FbxPath} not found: run Tools/Blender/nurse_surgical.py first (see Tools/Blender/README.md).");
            var defaults = ReadDefaults();
            var materials = new Dictionary<string, Material>();
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);
            foreach (var entry in defaults)
            {
                var texture = SetupTexture($"{GeneratedFolder}/{entry.Texture}", entry.Slot);
                materials[entry.Material] = SetupMaterial($"{MaterialFolder}/{entry.Material}.mat", texture, entry.Color);
            }
            SetupModel(materials);
            return SetupPrefab();
        }

        private struct MaterialDefault
        {
            public string Material;
            public string Slot;
            public string Texture;
            public Color Color;
        }

        /// <summary>The materials of NurseSurgical.json: name, texture and default colour (the mean of the original).</summary>
        private static List<MaterialDefault> ReadDefaults()
        {
            var json = File.ReadAllText(JsonPath);
            var pattern = new Regex("\"(NurseSurgical_(\\w+))\":\\s*\\{\\s*\"texture\":\\s*\"([^\"]+)\",\\s*\"color\":\\s*\\[\\s*([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)\\s*\\]");
            var result = new List<MaterialDefault>();
            foreach (Match m in pattern.Matches(json))
            {
                float F(int group) => float.Parse(m.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);
                result.Add(new MaterialDefault
                {
                    Material = m.Groups[1].Value,
                    Slot = m.Groups[2].Value,
                    Texture = m.Groups[3].Value,
                    Color = new Color(F(4), F(5), F(6), 1f),
                });
            }
            if (result.Count == 0)
                throw new InvalidOperationException($"{LogPrefix}no materials in {JsonPath}.");
            return result;
        }

        private static Texture2D SetupTexture(string path, string slot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
                throw new InvalidOperationException($"{LogPrefix}texture {path} not found.");
            var size = TextureSize.TryGetValue(slot, out var s) ? s : 512;
            if (importer.maxTextureSize != size || !importer.sRGBTexture || !importer.mipmapEnabled ||
                importer.alphaSource != TextureImporterAlphaSource.None)
            {
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = size;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material SetupMaterial(string path, Texture2D texture, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            CharacterVariationApplier.SetBaseColor(material, color);
            material.SetFloat("_Smoothness", 0.2f); // as Liam's character materials: cloth and skin, no shine
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// FBX import: meters (file units), Blender's axes baked like Liam's characters, no animations, the materials
        /// remapped to the URP materials, Humanoid with the mapping of Liam's nurse (same bone names) and the T-pose of
        /// this model as the skeleton.
        /// </summary>
        private static void SetupModel(Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            // The face shape keys of Liam's FaceController (Tools/Blender/nurse_face.py, blender-variation-assets);
            // without their own normals, like Liam's characters.
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.optimizeGameObjects = false; // (4 bone weights per vertex: the default, the script made at most 4)
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var pair in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            // First Generic, so the hierarchy (with the axis conversion) is there to read the T-pose from.
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
            }
            else
            {
                importer.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var liam = (ModelImporter)AssetImporter.GetAtPath(LiamNurseFbxPath);
            var description = liam.humanDescription;
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var missing = description.human.Where(h => !names.Contains(h.boneName)).Select(h => h.boneName).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}the nurse misses bones of Liam's mapping: {string.Join(", ", missing)}.");
            description.skeleton = model.GetComponentsInChildren<Transform>(true)
                .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale })
                .ToArray();
            TurnSkeletonToFaceForward(description, model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException($"{LogPrefix}the humanoid avatar of {FbxPath} is not valid.");
            Debug.Log($"{LogPrefix}{FbxPath}: humanoid avatar valid, {description.human.Length} bones mapped as Liam's nurse.");
        }

        /// <summary>
        /// Mecanim reads the skeleton of the Humanoid description as a T-pose that faces +Z. The bind pose of the FBX
        /// faces -Z (Blender's front, -Y, after the axis conversion), like Liam's characters; Unity's own avatar setup
        /// turned his skeletons around (his Hips entry is turned 180 degrees about the vertical axis). Without this turn
        /// the retargeting mirrors the body: she faced backwards with her arms up in Idle. Only the hips entry changes:
        /// the other bones are local to it and turn along.
        /// </summary>
        internal static void TurnSkeletonToFaceForward(HumanDescription description, GameObject model)
        {
            var hipsName = description.human.First(h => h.humanName == "Hips").boneName;
            var hips = model.GetComponentsInChildren<Transform>(true).First(t => t.name == hipsName);
            var index = Array.FindIndex(description.skeleton, b => b.name == hipsName);
            // On the model asset the root is at the origin and unrotated: world here means relative to the model root.
            var parentRotation = hips.parent != null ? hips.parent.rotation : Quaternion.identity;
            var parentPosition = hips.parent != null ? hips.parent.position : Vector3.zero;
            var turn = Quaternion.Euler(0f, 180f, 0f);
            var bone = description.skeleton[index];
            bone.rotation = Quaternion.Inverse(parentRotation) * (turn * hips.rotation);
            bone.position = Quaternion.Inverse(parentRotation) * (turn * hips.position - parentPosition);
            description.skeleton[index] = bone;
        }

        /// <summary>The nurse prefab (a variant of the model), updated in place when it exists.</summary>
        private static GameObject SetupPrefab()
        {
            XRTestSceneBuilder.EnsureFolder(Path.GetDirectoryName(NursePrefabPath));
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NurseControllerPath);
            if (controller == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's controller {NurseControllerPath} not found.");
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(NursePrefabPath) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(NursePrefabPath)
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath));
            try
            {
                root.name = "NurseSurgical";
                var animator = root.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    if (renderer is SkinnedMeshRenderer skin)
                    {
                        skin.updateWhenOffscreen = false;
                        skin.skinnedMotionVectors = false;
                    }
                }
                AddFaceComponents(root);
                return PrefabUtility.SaveAsPrefabAsset(root, NursePrefabPath);
            }
            finally
            {
                if (exists)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    Object.DestroyImmediate(root);
            }
        }

        private const string FacePresetsPath = "Assets/Hospital/Data/FacePresets.asset";
        private const string TearDropMaterialPath = "Assets/Character/Face/TearDrop.mat";

        /// <summary>
        /// The face components Liam's CharacterSetup puts on his characters (his components and assets, referenced, not
        /// changed): FaceController with his FacePresets, FaceFromAnimator, HeadLookAt and TearDrops, both baked from the
        /// nurse's own face shape keys (Blink: the eyes, Tears: the tear path). Liam's PerceivedNurse finds the
        /// FaceController on the player's avatar (a variant of this prefab) and makes her smile or look stern. Also used
        /// for the LOD doctors (<see cref="DoctorLodSetup"/>: the face of LOD0).
        /// </summary>
        internal static void AddFaceComponents(GameObject root)
        {
            var face = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(s => s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
            if (face == null)
                throw new InvalidOperationException($"{LogPrefix}{root.name} has no face blend shapes: run its Blender script (with nurse_face.py) again.");
            var presets = AssetDatabase.LoadAssetAtPath<ProCommVR.Hospital.Face.FacePresets>(FacePresetsPath);
            if (presets == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's {FacePresetsPath} not found.");
            var controller = root.GetComponent<ProCommVR.Hospital.Face.FaceController>() ?? root.AddComponent<ProCommVR.Hospital.Face.FaceController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("_presets").objectReferenceValue = presets;
            serialized.FindProperty("_renderer").objectReferenceValue = face;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (root.GetComponent<ProCommVR.Hospital.Face.FaceFromAnimator>() == null)
                root.AddComponent<ProCommVR.Hospital.Face.FaceFromAnimator>();
            var look = root.GetComponent<ProCommVR.Hospital.Face.HeadLookAt>() ?? root.AddComponent<ProCommVR.Hospital.Face.HeadLookAt>();
            if (!look.Bake())
                throw new InvalidOperationException($"{LogPrefix}HeadLookAt could not bake the eyes of {root.name} (blend shape Blink).");
            var tears = root.GetComponent<ProCommVR.Hospital.Face.TearDrops>() ?? root.AddComponent<ProCommVR.Hospital.Face.TearDrops>();
            if (!tears.Bake(face))
                Debug.LogWarning($"{LogPrefix}TearDrops could not bake the tear path of {root.name} (blend shape Tears).");
            var tearsSerialized = new SerializedObject(tears);
            tearsSerialized.FindProperty("_size").floatValue = 0.011f;
            tearsSerialized.FindProperty("_material").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(TearDropMaterialPath);
            tearsSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- 2. Variations -------------------------------------------------------------------------------------------

        private const string PatientXPrefabPath = "Assets/Hospital/Prefabs/PatientPov/PatientX_Scenario1.prefab";

        private static GameObject Liam(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Character/{name}/{name}.prefab")
            ?? throw new InvalidOperationException($"{LogPrefix}Liam's character {name} not found.");

        private static Color Rgb(float r, float g, float b) => new Color(r, g, b, 1f);

        private static readonly string[] NoCapMaskGloves = { "Hat", "Mask", "Gloves" };

        internal static CharacterVariationCatalog SetupVariations(GameObject nurse)
        {
            XRTestSceneBuilder.EnsureFolder(VariationFolder);
            var patientX = AssetDatabase.LoadAssetAtPath<GameObject>(PatientXPrefabPath);
            if (patientX == null)
                throw new InvalidOperationException($"{LogPrefix}{PatientXPrefabPath} not found (Liam's PatientPovSetup makes it).");
            const CharacterPoses staff = CharacterPoses.Standing | CharacterPoses.Sitting;
            const CharacterPoses patient = CharacterPoses.Standing | CharacterPoses.Sitting | CharacterPoses.Lying;
            var greyingDark = Rgb(0.30f, 0.28f, 0.26f);
            // lod-patient (2026-12-16): Mr. X is the LOD patient (PatientLodSetup) when it is there. His greying hair is
            // painted in his skin texture: no Hair slot to colour.
            var lodPatient = AssetDatabase.LoadAssetAtPath<GameObject>(PatientLodSetup.PrefabPath);
            var mrX = lodPatient != null ? lodPatient : patientX;
            SlotColor[] MrXHair() => lodPatient != null ? new SlotColor[0] : new[] { new SlotColor("Hair", greyingDark) };

            var variations = new List<CharacterVariation>
            {
                // The new surgical nurse. Hair and Hands sit under the cap and the gloves: a look with the cap hides the
                // hair (the cap covers it), a look with gloves hides the bare hands, a look without gloves hides Gloves.
                Variation("Nurse_CapMask_Blue", "Surgical nurse as in the download: cap, mask and gloves, blue scrubs.",
                    nurse, CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 1f, 1f,
                    new SlotColor[0], new[] { "Hair", "Hands" }, staff, false),
                Variation("Nurse_Cap_Green", "Nurse with a cap but without mask and gloves, green scrubs, dark hair (under the cap).",
                    nurse, CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 1f, 1f,
                    new[] { new SlotColor("Top", Rgb(0.24f, 0.52f, 0.42f)), new SlotColor("Bottom", Rgb(0.22f, 0.48f, 0.39f)),
                        new SlotColor("Hat", Rgb(0.26f, 0.55f, 0.45f)), new SlotColor("Hair", Rgb(0.16f, 0.10f, 0.07f)) },
                    new[] { "Hair", "Mask", "Gloves" }, staff, false),
                Variation("Nurse_NoCap_Blond", "Ward nurse without cap, mask or gloves, blond hair in a bun, light blue scrubs. " +
                          "The player's own body (PlayerAvatar_Nurse).",
                    nurse, CharacterCategory.Staff, CharacterAgeGroup.Young, CharacterGender.Female, 1f, 1f,
                    new[] { new SlotColor("Top", Rgb(0.50f, 0.68f, 0.86f)), new SlotColor("Bottom", Rgb(0.42f, 0.58f, 0.78f)),
                        new SlotColor("Hair", Rgb(0.82f, 0.68f, 0.42f)) },
                    NoCapMaskGloves, staff, false),
                Variation("Nurse_Tall_Teal", "Taller ward nurse without cap, mask or gloves, teal scrubs, dark brown hair.",
                    nurse, CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 1.06f, 1f,
                    new[] { new SlotColor("Top", Rgb(0.12f, 0.50f, 0.52f)), new SlotColor("Bottom", Rgb(0.10f, 0.42f, 0.45f)),
                        new SlotColor("Hair", Rgb(0.22f, 0.13f, 0.08f)) },
                    NoCapMaskGloves, staff, false),

                // Liam's male staff in other colours.
                Variation("MaleNurse_Navy", "Liam's male nurse in navy scrubs, brown hair.",
                    Liam("Nurse_Male_White"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1f,
                    new[] { new SlotColor("Top", Rgb(0.16f, 0.22f, 0.42f)), new SlotColor("Bottom", Rgb(0.14f, 0.19f, 0.36f)),
                        new SlotColor("Hair", Rgb(0.25f, 0.17f, 0.10f)) },
                    new string[0], staff, false),
                Variation("Surgeon_Male_Green", "Liam's male surgeon in a green gown, cap and trousers.",
                    Liam("Surgeon_Male"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1f,
                    new[] { new SlotColor("Gown", Rgb(0.27f, 0.55f, 0.45f)), new SlotColor("Cap", Rgb(0.30f, 0.58f, 0.48f)),
                        new SlotColor("Bottom", Rgb(0.24f, 0.50f, 0.41f)) },
                    new string[0], staff, false),

                // Mr. X (51) in room 1A: the LOD patient (or else Liam's PatientX_Scenario1, the old man with the bandaged
                // leg, made younger with greying dark hair) with a heavier build. Height stays within 5% so he fits the bed.
                Variation("MrX_51", "Mr. X, 51, Scenario 1 (infected leg). Greying dark hair, a little heavier than the base.",
                    mrX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.05f,
                    MrXHair(), new string[0], patient, true),
                Variation("MrX_51_Heavier", "Mr. X, 51, a heavier build.",
                    mrX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.12f,
                    MrXHair(), new string[0], patient, true),
                Variation("MrX_51_Taller", "Mr. X, 51, taller.",
                    mrX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1.05f, 1f,
                    MrXHair(), new string[0], patient, true),

                // Two patients that may not be Mr. X (other age and gender): the catalog filters them out of room 1A.
                Variation("Patient_OlderWoman", "An older woman (about 75), grey-white hair, lilac top. Not Mr. X.",
                    Liam("Patient_Female_Old"), CharacterCategory.Patient, CharacterAgeGroup.Older, CharacterGender.Female, 1f, 1f,
                    new[] { new SlotColor("Hair", Rgb(0.80f, 0.80f, 0.82f)), new SlotColor("Top", Rgb(0.62f, 0.52f, 0.70f)) },
                    new string[0], patient, false),
                Variation("Patient_YoungerMan", "A younger man (about 25), black hair, olive top. Not Mr. X.",
                    Liam("Patient_Male"), CharacterCategory.Patient, CharacterAgeGroup.Young, CharacterGender.Male, 1f, 0.95f,
                    new[] { new SlotColor("Hair", Rgb(0.08f, 0.06f, 0.05f)), new SlotColor("Top", Rgb(0.45f, 0.52f, 0.32f)) },
                    new string[0], patient, false),
            };
            variations.AddRange(GeneratedVariations(patient, staff));
            variations.AddRange(LodVariations(staff));
            variations.AddRange(DoctorLodVariations(staff));

            var catalog = LoadCatalog();
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterVariationCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.SetVariations(variations.ToArray());
            EditorUtility.SetDirty(catalog);

            // The material assets of every variation (one per variation and slot), so builders only reuse them.
            foreach (var variation in variations)
                foreach (var material in BaseMaterials(variation.BasePrefab))
                {
                    var slot = CharacterVariationApplier.SlotOf(material);
                    if (variation.TryGetColor(slot, out var color))
                        VariationMaterial(material, slot, color, variation);
                }
            return catalog;
        }

        /// <summary>
        /// blender-variation-assets: the variations of the generated models (Liam's characters with the blend shapes
        /// Body_Heavy, Body_Thin, Hair_Short, Hair_Full, and two with short sleeves). Every generated model is used at
        /// least once. None may be Mr. X in room 1A: he keeps Liam's PatientX_Scenario1 (with the bandage on his leg).
        /// </summary>
        private static IEnumerable<CharacterVariation> GeneratedVariations(CharacterPoses patient, CharacterPoses staff)
        {
            GameObject Gen(string model) =>
                AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedCharactersSetup.PrefabPath(model))
                ?? throw new InvalidOperationException($"{LogPrefix}{GeneratedCharactersSetup.PrefabPath(model)} not found (GeneratedCharactersSetup).");
            BlendShapeWeight Shape(string name, float weight) => new BlendShapeWeight(name, weight);
            var none = new string[0];
            // Bald: the hair pulled onto the skull (Hair_Short) in the colour of his skin.
            var oldMan = Gen("Patient_Male_Old_Gen");
            var skin = BaseMaterials(oldMan).First(m => CharacterVariationApplier.SlotOf(m) == "Skin").GetColor("_BaseColor");
            return new[]
            {
                Variation("Gen_OldMan_Heavy", "Generated: an older man with a heavy build (Body_Heavy from the weight 1.16), grey hair.",
                    oldMan, CharacterCategory.Patient, CharacterAgeGroup.Older, CharacterGender.Male, 1f, 1.16f,
                    new[] { new SlotColor("Hair", Rgb(0.72f, 0.72f, 0.72f)), new SlotColor("Top", Rgb(0.55f, 0.62f, 0.72f)) },
                    none, patient, false),
                Variation("Gen_OldMan_Bald", "Generated: an older, bald man (Hair_Short 100 and the hair in his skin colour), thinner (0.92).",
                    oldMan, CharacterCategory.Patient, CharacterAgeGroup.Older, CharacterGender.Male, 1f, 0.92f,
                    new[] { new SlotColor("Hair", skin), new SlotColor("Top", Rgb(0.70f, 0.66f, 0.55f)) },
                    none, patient, false, new[] { Shape(CharacterVariationApplier.HairShortShape, 100f) }),
                Variation("Gen_Man_Thin_FullHair", "Generated: a thin young man (Body_Thin from the weight 0.87) with fuller dark hair.",
                    Gen("Patient_Male_Gen"), CharacterCategory.Patient, CharacterAgeGroup.Young, CharacterGender.Male, 1f, 0.87f,
                    new[] { new SlotColor("Hair", Rgb(0.10f, 0.07f, 0.05f)), new SlotColor("Top", Rgb(0.36f, 0.42f, 0.58f)) },
                    none, patient, false, new[] { Shape(CharacterVariationApplier.HairFullShape, 100f) }),
                Variation("Gen_Man_ShortSleeves", "Generated: a man in a short-sleeved shirt (the forearms are skin), a little heavier (1.06).",
                    Gen("Patient_Male_ShortSleeves"), CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.06f,
                    new[] { new SlotColor("Top", Rgb(0.78f, 0.42f, 0.30f)), new SlotColor("Hair", Rgb(0.30f, 0.20f, 0.12f)) },
                    none, patient, false),
                Variation("Gen_Woman_ShortHair", "Generated: a woman with short hair (Hair_Short 100), light brown.",
                    Gen("Patient_Female_Gen"), CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Female, 1f, 1f,
                    new[] { new SlotColor("Hair", Rgb(0.45f, 0.32f, 0.20f)), new SlotColor("Top", Rgb(0.42f, 0.60f, 0.55f)) },
                    none, patient, false, new[] { Shape(CharacterVariationApplier.HairShortShape, 100f) }),
                Variation("Gen_Woman_ShortSleeves_Heavy", "Generated: a heavier woman (1.12) in a short-sleeved top.",
                    Gen("Patient_Female_ShortSleeves"), CharacterCategory.Visitor, CharacterAgeGroup.Adult, CharacterGender.Female, 1f, 1.12f,
                    new[] { new SlotColor("Top", Rgb(0.85f, 0.75f, 0.40f)), new SlotColor("Hair", Rgb(0.12f, 0.09f, 0.07f)) },
                    none, staff, false),
                Variation("Gen_OldWoman_FullHair", "Generated: an older woman with fuller grey hair (Hair_Full 70: at 100 the curls look spiky), a little heavier (1.06).",
                    Gen("Patient_Female_Old_Gen"), CharacterCategory.Patient, CharacterAgeGroup.Older, CharacterGender.Female, 1f, 1.06f,
                    new[] { new SlotColor("Hair", Rgb(0.80f, 0.80f, 0.82f)) },
                    none, patient, false, new[] { Shape(CharacterVariationApplier.HairFullShape, 70f) }),
                Variation("Gen_MaleNurse_Heavy_ShortHair", "Generated: a heavier male nurse (1.10) with short hair (Hair_Short 60), blue scrubs.",
                    Gen("Nurse_Male_Scrubs_Gen"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.10f,
                    new[] { new SlotColor("Top", Rgb(0.20f, 0.36f, 0.62f)), new SlotColor("Bottom", Rgb(0.18f, 0.32f, 0.56f)) },
                    none, staff, false, new[] { Shape(CharacterVariationApplier.HairShortShape, 60f) }),
            };
        }

        /// <summary>
        /// nurse-lod-variants: the surgical nurse with three levels of detail in six looks (NurseLodVariantsSetup, made by
        /// Tools/Blender/nurse_lod_variants.py). Gender and age are in the model; skin and hair are colours here (the skin
        /// texture and the grey hair texture are multiplied with them), height is the root scale. The scrubs, cap, mask
        /// and gloves stay as in the download (one mesh per LOD: nothing to hide). Left out, with a warning, when the
        /// prefabs do not exist yet.
        /// </summary>
        private static IEnumerable<CharacterVariation> LodVariations(CharacterPoses staff)
        {
            var missing = NurseLodVariantsSetup.Looks.Where(look => AssetDatabase.LoadAssetAtPath<GameObject>(NurseLodVariantsSetup.PrefabPath(look)) == null).ToList();
            if (missing.Count > 0)
            {
                Debug.LogWarning($"{LogPrefix}no LOD nurse prefabs ({string.Join(", ", missing)}): run 'ProCommVR > Setup > Nurse LOD Variants'. " +
                                 $"The {NurseLodVariantsSetup.VariationPrefix}* variations are left out.");
                return new CharacterVariation[0];
            }
            GameObject Lod(string look) => AssetDatabase.LoadAssetAtPath<GameObject>(NurseLodVariantsSetup.PrefabPath(look));
            SlotColor Skin(Color c) => new SlotColor("Skin", c);
            SlotColor Hair(Color c) => new SlotColor("Hair", c);
            // Skin: multiplies the light skin texture (white keeps it). Hair: multiplies the grey hair texture.
            var medium = Rgb(0.95f, 0.86f, 0.78f);
            var tan = Rgb(0.85f, 0.70f, 0.56f);
            var dark = Rgb(0.50f, 0.36f, 0.28f);
            var black = Rgb(0.10f, 0.08f, 0.07f);
            var darkBrown = Rgb(0.32f, 0.21f, 0.14f);
            var blond = Rgb(0.95f, 0.80f, 0.52f);
            var grey = Rgb(0.80f, 0.79f, 0.77f);
            var greying = Rgb(0.56f, 0.52f, 0.48f);
            var none = new string[0];
            const string Lod3 = " Three levels of detail (17.7k, 7.2k, 2.7k triangles).";
            return new[]
            {
                Variation(NurseLodVariantsSetup.VariationPrefix + "F_Young", "Young woman, light skin, blond hair (under the cap), 1.70 m." + Lod3,
                    Lod("Female_Young"), CharacterCategory.Staff, CharacterAgeGroup.Young, CharacterGender.Female, 0.97f, 1f,
                    new[] { Hair(blond) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "F_Young_Dark", "Young woman, dark skin, black hair, 1.68 m." + Lod3,
                    Lod("Female_Young"), CharacterCategory.Staff, CharacterAgeGroup.Young, CharacterGender.Female, 0.96f, 1f,
                    new[] { Skin(dark), Hair(black) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "F_Adult", "Woman of about 45, medium skin, dark brown hair, 1.75 m." + Lod3,
                    Lod("Female_Adult"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 1f, 1f,
                    new[] { Skin(medium), Hair(darkBrown) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "F_Older", "Woman of about 60, light skin, grey hair, 1.68 m." + Lod3,
                    Lod("Female_Older"), CharacterCategory.Staff, CharacterAgeGroup.Older, CharacterGender.Female, 0.96f, 1f,
                    new[] { Hair(grey) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "M_Young", "Young man, tanned skin, black hair, 1.84 m." + Lod3,
                    Lod("Male_Young"), CharacterCategory.Staff, CharacterAgeGroup.Young, CharacterGender.Male, 1.05f, 1f,
                    new[] { Skin(tan), Hair(black) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "M_Adult", "Man of about 45, light skin, dark brown hair, 1.85 m." + Lod3,
                    Lod("Male_Adult"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1.06f, 1f,
                    new[] { Hair(darkBrown) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "M_Adult_Dark", "Man of about 45, dark skin, black hair, 1.87 m." + Lod3,
                    Lod("Male_Adult"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1.07f, 1f,
                    new[] { Skin(dark), Hair(black) }, none, staff, false),
                Variation(NurseLodVariantsSetup.VariationPrefix + "M_Older", "Man of about 60, light skin, greying hair, 1.82 m." + Lod3,
                    Lod("Male_Older"), CharacterCategory.Staff, CharacterAgeGroup.Older, CharacterGender.Male, 1.04f, 1f,
                    new[] { Hair(greying) }, none, staff, false),
            };
        }

        /// <summary>
        /// lod-doctors: the doctors with three levels of detail (DoctorLodSetup, made by Tools/Blender/doctor_lod.py from
        /// the downloaded surgeon): a man and a woman in teal scrubs and cap, without the mask, with face shapes on LOD0.
        /// Skin is a colour here (it multiplies the skin texture, her painted hair and bun too: darker skin, darker hair),
        /// height is the root scale (the model is 1.78 m with the cap). Scrubs, eyes, cap and shoes keep their colours.
        /// Left out, with a warning, when the prefabs do not exist yet.
        /// </summary>
        private static IEnumerable<CharacterVariation> DoctorLodVariations(CharacterPoses staff)
        {
            var missing = DoctorLodSetup.Looks.Where(look => AssetDatabase.LoadAssetAtPath<GameObject>(DoctorLodSetup.PrefabPath(look)) == null).ToList();
            if (missing.Count > 0)
            {
                Debug.LogWarning($"{LogPrefix}no LOD doctor prefabs ({string.Join(", ", missing)}): run 'ProCommVR > Setup > Doctor LOD'. " +
                                 $"The {DoctorLodSetup.VariationPrefix}* variations are left out.");
                return new CharacterVariation[0];
            }
            GameObject Lod(string look) => AssetDatabase.LoadAssetAtPath<GameObject>(DoctorLodSetup.PrefabPath(look));
            SlotColor[] Skin(Color c) => new[] { new SlotColor("Skin", c) };
            var light = new SlotColor[0];
            var medium = Rgb(0.95f, 0.86f, 0.78f);
            var tan = Rgb(0.85f, 0.70f, 0.56f);
            var dark = Rgb(0.50f, 0.36f, 0.28f);
            var none = new string[0];
            const string Man = " Three levels of detail (17.4k, 6.6k, 2.4k triangles), face shapes on LOD0.";
            const string Woman = " Brown hair in a bun under the cap. Three levels of detail (17.7k, 6.7k, 2.5k triangles), face shapes on LOD0.";
            return new[]
            {
                Variation(DoctorLodSetup.VariationPrefix + "M", "Doctor, man of about 30, light skin, 1.80 m with the cap." + Man,
                    Lod("Male"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1.01f, 1f,
                    light, none, staff, false),
                Variation(DoctorLodSetup.VariationPrefix + "M_Tan", "Doctor, man of about 30, tanned skin, 1.78 m with the cap." + Man,
                    Lod("Male"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1f,
                    Skin(tan), none, staff, false),
                Variation(DoctorLodSetup.VariationPrefix + "M_Dark", "Doctor, man of about 30, dark skin, 1.85 m with the cap." + Man,
                    Lod("Male"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Male, 1.04f, 1f,
                    Skin(dark), none, staff, false),
                Variation(DoctorLodSetup.VariationPrefix + "F", "Doctor, woman of about 30, light skin, 1.71 m with the cap. The head doctor." + Woman,
                    Lod("Female"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 0.96f, 1f,
                    light, none, staff, false),
                Variation(DoctorLodSetup.VariationPrefix + "F_Medium", "Doctor, woman of about 30, medium skin, 1.74 m with the cap." + Woman,
                    Lod("Female"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 0.98f, 1f,
                    Skin(medium), none, staff, false),
                Variation(DoctorLodSetup.VariationPrefix + "F_Dark", "Doctor, woman of about 30, dark skin, 1.69 m with the cap." + Woman,
                    Lod("Female"), CharacterCategory.Staff, CharacterAgeGroup.Adult, CharacterGender.Female, 0.95f, 1f,
                    Skin(dark), none, staff, false),
            };
        }

        private static CharacterVariation Variation(string id, string notes, GameObject basePrefab, CharacterCategory category,
            CharacterAgeGroup age, CharacterGender gender, float height, float weight, SlotColor[] colors, string[] hidden,
            CharacterPoses poses, bool room1A, BlendShapeWeight[] blendShapes = null)
        {
            blendShapes ??= new BlendShapeWeight[0];
            var path = $"{VariationFolder}/{id}.asset";
            var variation = AssetDatabase.LoadAssetAtPath<CharacterVariation>(path);
            if (variation == null)
            {
                variation = ScriptableObject.CreateInstance<CharacterVariation>();
                AssetDatabase.CreateAsset(variation, path);
            }
            variation.Configure(id, notes, basePrefab, category, age, gender, height, weight, colors, hidden, poses, room1A, blendShapes);
            EditorUtility.SetDirty(variation);

            // Every blend shape must exist on the base prefab.
            var meshes = basePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh).Where(m => m != null).ToList();
            foreach (var shape in blendShapes)
                if (!meshes.Any(m => m.GetBlendShapeIndex(shape.Shape) >= 0))
                    throw new InvalidOperationException($"{LogPrefix}{id}: {basePrefab.name} has no blend shape '{shape.Shape}'.");

            // Every colour slot and hidden part must exist on the base prefab.
            var slots = new HashSet<string>(BaseMaterials(basePrefab).Select(CharacterVariationApplier.SlotOf), StringComparer.OrdinalIgnoreCase);
            foreach (var color in colors)
                if (!slots.Contains(color.Slot))
                    throw new InvalidOperationException($"{LogPrefix}{id}: {basePrefab.name} has no material slot '{color.Slot}' ({string.Join(", ", slots)}).");
            var parts = new HashSet<string>(basePrefab.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (var part in hidden)
                if (!parts.Contains(part))
                    throw new InvalidOperationException($"{LogPrefix}{id}: {basePrefab.name} has no part '{part}'.");
            return variation;
        }

        private static IEnumerable<Material> BaseMaterials(GameObject prefab) =>
            prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct();

        /// <summary>
        /// The material asset for a variation and slot: Assets/_Project/Materials/Characters/Variations/&lt;id&gt;_&lt;source
        /// material&gt;.mat, a copy of the source material with the slot colour. Created once; a rerun only updates it.
        /// </summary>
        internal static Material VariationMaterial(Material original, string slot, Color color, CharacterVariation variation)
        {
            if (original == null)
                return null;
            XRTestSceneBuilder.EnsureFolder(VariationMaterialFolder);
            var path = $"{VariationMaterialFolder}/{variation.Id}_{original.name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(original) { name = $"{variation.Id}_{original.name}" };
                CharacterVariationApplier.SetBaseColor(material, color);
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
            // Follow the source material (texture, shader) and the colour of the variation.
            material.shader = original.shader;
            material.CopyPropertiesFromMaterial(original);
            CharacterVariationApplier.SetBaseColor(material, color);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
