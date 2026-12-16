using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProCommVR.Hospital.PatientPov;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using TextureKind = ProCommVR.Editor.NurseLodVariantsSetup.TextureKind;

namespace ProCommVR.Editor
{
    /// <summary>
    /// lod-patient: Patient X of Scenario 1 (Mr. X, 51, the infected knee replacement) with three levels of detail, made by
    /// Tools/Blender/patient_lod.py from the generated LOD nurse (the older man, without cap, mask and hair cards; short
    /// brown-grey hair and stubble painted in his skin, pale blue hospital pyjamas, grey socks, the right leg bandaged,
    /// Liam's 14 face shapes):
    /// <list type="number">
    /// <item>URP Lit materials in Assets/_Project/Materials/Characters/PatientLOD in the specular workflow, as the LOD
    /// nurse: PatientLOD_Clothes, PatientLOD_Skin and PatientLOD_Lashes (cutout, LOD0 only).</item>
    /// <item>The FBX as Humanoid with the bone mapping of Liam's Nurse_Female_Scrubs (the same 25 Mixamo bones), its own
    /// T-pose turned to face +Z, with the face blend shapes of LOD0.</item>
    /// <item>The prefab Assets/_Project/Prefabs/Characters/PatientLOD/PatientX_LOD.prefab with Liam's patient Animator
    /// Controller (Patient_Male_Old: Laying, Sitting, Idle, ...), a LODGroup as the LOD nurse, Liam's face components on
    /// LOD0 and his bandaged right leg (in the model: the trouser leg rolled up, crepe bandage from above the knee into the
    /// sock with a stain of wound fluid and blood on the knee) at every LOD.</item>
    /// </list>
    /// Prototype1 uses it in place of PatientX_Scenario1 (LiamPrototype1Setup asks <see cref="ScenarioOnePatient"/>).
    /// Safe to run again (assets updated in place). Batchmode:
    ///   -executeMethod ProCommVR.Editor.PatientLodSetup.Run -quit
    /// Previews (needs graphics, no -nographics): -executeMethod ProCommVR.Editor.PatientLodSetup.RenderPreviews -quit
    /// </summary>
    public static class PatientLodSetup
    {
        private const string GeneratedFolder = "Assets/_Project/Art/Generated/Characters/PatientLOD";
        private const string MaterialFolder = "Assets/_Project/Materials/Characters/PatientLOD";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Characters/PatientLOD";
        internal const string PrefabPath = PrefabFolder + "/PatientX_LOD.prefab";
        private const string FbxPath = GeneratedFolder + "/PatientLOD.fbx";
        /// <summary>The bandaged right leg in the FBX (patient_lod.py), drawn at every LOD.</summary>
        internal const string BandageName = "Bandage (infected knee)";
        private const string ControllerPath = "Assets/Character/Patient_Male_Old/Patient_Male_Old.controller";
        private const string LiamNurseFbxPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.fbx";
        private const string PreviewFolder = "docs/Screenshots/patient_lod";
        private const string LogPrefix = "[PatientLOD] ";

        /// <summary>Screen height (fraction) below which the next LOD shows: the same as the LOD nurse.</summary>
        private static readonly float[] Transitions = { 0.26f, 0.10f, 0.01f };

        private static string Generated(string file) => $"{GeneratedFolder}/{file}";

        /// <summary>
        /// The patient of Scenario 1 for Prototype1: the LOD patient when its FBX is there (the prefab made or updated
        /// first), else Liam's PatientX_Scenario1.
        /// </summary>
        public static GameObject ScenarioOnePatient()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
            {
                Debug.LogWarning($"{LogPrefix}{FbxPath} not found (Tools/Blender/patient_lod.py): Prototype1 keeps PatientX_Scenario1.");
                return PatientPovSetup.EnsurePatientPrefab();
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            return prefab != null ? prefab : Run();
        }

        [MenuItem("ProCommVR/Setup/Patient LOD")]
        public static GameObject Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
                throw new InvalidOperationException($"{LogPrefix}{FbxPath} not found: run Tools/Blender/patient_lod.py first (Tools/Blender/README.md).");
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);

            var clothesNormal = NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Clothes_Normal.jpg"), 4096, TextureKind.Normal);
            var clothes = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/PatientLOD_Clothes.mat",
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Clothes_Albedo.jpg"), 4096, TextureKind.Colour), clothesNormal,
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Clothes_SpecGloss.png"), 2048, TextureKind.SpecGloss), Color.white, false);
            var skin = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/PatientLOD_Skin.mat",
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Skin.jpg"), 2048, TextureKind.Colour),
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Skin_Normal.jpg"), 2048, TextureKind.Normal),
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Skin_SpecGloss.png"), 2048, TextureKind.SpecGloss), Color.white, false);
            var lashes = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/PatientLOD_Lashes.mat",
                NurseLodVariantsSetup.SetupTexture(Generated("PatientLOD_Lashes.png"), 512, TextureKind.Cutout), null, null, Color.white, true);

            SetupModel(clothes, skin, lashes);
            var prefab = SetupPrefab();
            var lods = prefab.GetComponent<LODGroup>().GetLODs();
            var faceShapes = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Select(s => s.sharedMesh != null ? s.sharedMesh.blendShapeCount : 0).DefaultIfEmpty(0).Max();
            Debug.Log($"{LogPrefix}{PrefabPath}: " + string.Join(", ", lods.Select((l, i) =>
                $"LOD{i} {l.renderers.OfType<SkinnedMeshRenderer>().Sum(r => r.sharedMesh.triangles.Length / 3)} triangles until {l.screenRelativeTransitionHeight:0.00}")) +
                $"; face shapes {faceShapes}; bandage {(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.name == BandageName) ? "yes" : "no")}");

            // The catalog again: its MrX_51* variations are made for this prefab now (the whole catalog is written again,
            // as its own setup does).
            var nurse = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterVariationsSetup.NursePrefabPath);
            if (nurse == null)
                throw new InvalidOperationException($"{LogPrefix}{CharacterVariationsSetup.NursePrefabPath} not found: run 'ProCommVR > Setup > Character Variations' first.");
            var catalog = CharacterVariationsSetup.SetupVariations(nurse);
            AssetDatabase.SaveAssets();
            var mrX = catalog.Variations.FirstOrDefault(v => v != null && v.Id == Prototype1CharacterSetup.PatientVariationId);
            Debug.Log($"{LogPrefix}catalog: {Prototype1CharacterSetup.PatientVariationId} is made for {(mrX != null && mrX.BasePrefab != null ? mrX.BasePrefab.name : "nothing")}.");
            return prefab;
        }

        /// <summary>As the LOD doctors: meters, Blender's axes baked, no animations, the materials remapped, the face shapes
        /// with calculated normals, Humanoid with the mapping of Liam's nurse and this model's T-pose turned to face +Z.</summary>
        private static void SetupModel(Material clothes, Material skin, Material lashes)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PatientLOD_Clothes"), clothes);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PatientLOD_Skin"), skin);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PatientLOD_Lashes"), lashes);
            if (importer.animationType != ModelImporterAnimationType.Human)
                importer.animationType = ModelImporterAnimationType.Generic;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var liam = (ModelImporter)AssetImporter.GetAtPath(LiamNurseFbxPath);
            var description = liam.humanDescription;
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var missing = description.human.Where(h => !names.Contains(h.boneName)).Select(h => h.boneName).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}the patient misses bones of Liam's mapping: {string.Join(", ", missing)}.");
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
            XRTestSceneBuilder.EnsureFolder(PrefabFolder);
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (controller == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's controller {ControllerPath} not found.");
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(PrefabPath)
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath));
            try
            {
                root.name = "PatientX_LOD";
                var animator = root.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                // Always animated (as Liam's patient): the bedside actions, his presence and the patient view measure his
                // bones (sitting up, the cup at his mouth, his eyes) also while he is not on screen. One character.
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var skin in skins)
                {
                    skin.shadowCastingMode = ShadowCastingMode.Off;
                    skin.receiveShadows = false;
                    skin.updateWhenOffscreen = false;
                    skin.skinnedMotionVectors = false;
                }
                var group = root.GetComponent<LODGroup>();
                if (group == null)
                    group = root.AddComponent<LODGroup>();
                var bandage = skins.FirstOrDefault(s => s.name == BandageName)
                              ?? throw new InvalidOperationException($"{LogPrefix}no mesh '{BandageName}' in {FbxPath}: run Tools/Blender/patient_lod.py again.");
                var lods = new LOD[Transitions.Length];
                for (var i = 0; i < lods.Length; i++)
                {
                    var renderer = skins.FirstOrDefault(s => s.name.EndsWith($"_LOD{i}", StringComparison.Ordinal));
                    if (renderer == null)
                        throw new InvalidOperationException($"{LogPrefix}no mesh named *_LOD{i} in {FbxPath}.");
                    lods[i] = new LOD(Transitions[i], new Renderer[] { renderer, bandage });
                }
                group.SetLODs(lods);
                group.fadeMode = LODFadeMode.None;
                group.RecalculateBounds();
                CharacterVariationsSetup.AddFaceComponents(root);
                // (An earlier version added Liam's bandage tube here: the bandaged leg is in the model now.)
                foreach (var old in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Bandage (", StringComparison.Ordinal)
                             && PrefabUtility.IsAddedGameObjectOverride(t.gameObject)).ToArray())
                    Object.DestroyImmediate(old.gameObject);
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
        /// Renders the patient in Unity (URP, the real materials, quality level Mobile) into docs/Screenshots/patient_lod:
        /// standing in Idle with each LOD forced, the face from the front and three quarters, a hand, and lying (Laying)
        /// from the side and at the bandaged knee.
        /// </summary>
        public static void RenderPreviews()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException($"{LogPrefix}{PrefabPath} not found: run Run() first.");
            Directory.CreateDirectory(PreviewFolder);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.6f, 0.63f, 0.67f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;

            var standing = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            standing.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var lying = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            lying.transform.SetPositionAndRotation(new Vector3(4f, 0.7f, 0f), Quaternion.identity);

            var quality = QualitySettings.GetQualityLevel();
            var mobile = Array.IndexOf(QualitySettings.names, "Mobile");
            if (mobile >= 0)
                QualitySettings.SetQualityLevel(mobile, true);
            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                Sample(standing, "Idle");
                Sample(lying, "Laying");
                AnimationMode.EndSampling();

                var group = standing.GetComponent<LODGroup>();
                var head = standing.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;
                lying.SetActive(false);
                for (var i = 0; i < 3; i++)
                {
                    group.ForceLOD(i);
                    Save(Shot(camera, new Vector3(0f, 1.0f, 3.2f), new Vector3(0f, 0.92f, 0f), 40f, 720, 1000), $"unity_lod{i}_front");
                }
                group.ForceLOD(0);
                Save(Shot(camera, head + new Vector3(0f, 0.0f, 0.55f), head, 35f, 700, 700), "unity_face_front");
                Save(Shot(camera, head + new Vector3(0.32f, 0.04f, 0.45f), head, 35f, 700, 700), "unity_face_three_quarter");
                var hand = standing.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand).position;
                Save(Shot(camera, hand + new Vector3(0.1f, 0.05f, 0.5f), hand, 35f, 700, 700), "unity_hand");

                standing.SetActive(false);
                lying.SetActive(true);
                lying.GetComponent<LODGroup>().ForceLOD(0);
                var hips = lying.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position;
                Save(Shot(camera, hips + new Vector3(1.6f, 0.9f, 0.4f), hips, 45f, 1200, 800), "unity_lying");
                var knee = lying.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightLowerLeg).position;
                Save(Shot(camera, knee + new Vector3(0.5f, 0.35f, 0.2f), knee, 40f, 700, 700), "unity_lying_knee");
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                    AnimationMode.StopAnimationMode();
                QualitySettings.SetQualityLevel(quality, true);
                foreach (var settings in AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset"))
                    EditorUtility.ClearDirty(settings);
            }
            Debug.Log($"{LogPrefix}previews in {PreviewFolder}");
        }

        private static void Sample(GameObject person, string state)
        {
            var controller = person.GetComponent<Animator>().runtimeAnimatorController;
            var clip = controller.animationClips.FirstOrDefault(c => c.name == state)
                       ?? controller.animationClips.FirstOrDefault(c => c.name.IndexOf(state, StringComparison.OrdinalIgnoreCase) >= 0);
            if (clip == null)
            {
                Debug.LogWarning($"{LogPrefix}no clip '{state}' in {controller.name}: {string.Join(", ", controller.animationClips.Select(c => c.name))}");
                return;
            }
            AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.3f);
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
