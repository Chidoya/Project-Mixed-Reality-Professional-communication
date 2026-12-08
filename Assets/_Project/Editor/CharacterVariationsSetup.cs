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
            importer.importBlendShapes = false;
            importer.importVisibility = false;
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
        private static void TurnSkeletonToFaceForward(HumanDescription description, GameObject model)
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

                // Mr. X (51) in room 1A: Liam's PatientX_Scenario1 (the old man with the bandaged leg) made younger with
                // greying dark hair and a heavier build. Height stays within 5% so he fits the bed.
                Variation("MrX_51", "Mr. X, 51, Scenario 1 (infected leg). Greying dark hair, a little heavier than Liam's base.",
                    patientX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.05f,
                    new[] { new SlotColor("Hair", greyingDark) }, new string[0], patient, true),
                Variation("MrX_51_Heavier", "Mr. X, 51, a heavier build.",
                    patientX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1f, 1.12f,
                    new[] { new SlotColor("Hair", greyingDark) }, new string[0], patient, true),
                Variation("MrX_51_Taller", "Mr. X, 51, taller.",
                    patientX, CharacterCategory.Patient, CharacterAgeGroup.Adult, CharacterGender.Male, 1.05f, 1f,
                    new[] { new SlotColor("Hair", greyingDark) }, new string[0], patient, true),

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

        private static CharacterVariation Variation(string id, string notes, GameObject basePrefab, CharacterCategory category,
            CharacterAgeGroup age, CharacterGender gender, float height, float weight, SlotColor[] colors, string[] hidden,
            CharacterPoses poses, bool room1A)
        {
            var path = $"{VariationFolder}/{id}.asset";
            var variation = AssetDatabase.LoadAssetAtPath<CharacterVariation>(path);
            if (variation == null)
            {
                variation = ScriptableObject.CreateInstance<CharacterVariation>();
                AssetDatabase.CreateAsset(variation, path);
            }
            variation.Configure(id, notes, basePrefab, category, age, gender, height, weight, colors, hidden, poses, room1A);
            EditorUtility.SetDirty(variation);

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
