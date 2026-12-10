using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProCommVR.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using TextureKind = ProCommVR.Editor.NurseLodVariantsSetup.TextureKind;

namespace ProCommVR.Editor
{
    /// <summary>
    /// lod-doctors: the doctors with three levels of detail, a man and a woman without the mask, made by
    /// Tools/Blender/doctor_lod.py from the downloaded Mixamo surgeon (Ch16) in Assets/_Project/Art/Generated/Characters/DoctorLOD:
    /// <list type="number">
    /// <item>Textures at the size of the download: the body texture (4096: scrubs, eyes and his skin), her skin texture
    /// (4096: the same atlas with her face, her hair and the bun), their normal map and specular-gloss map, the cap and
    /// shoes texture (2048) with its maps, and the eyelashes (512, alpha).</item>
    /// <item>URP Lit materials in Assets/_Project/Materials/Characters/DoctorLOD in the specular workflow, as the LOD
    /// nurse (<see cref="NurseLodVariantsSetup"/>): DoctorLOD_Clothes (scrubs and eyes), DoctorLOD_Male_Skin and
    /// DoctorLOD_Female_Skin, DoctorLOD_Gear (cap and shoes) and DoctorLOD_Lashes (cutout, LOD0 only). The slot for
    /// <see cref="CharacterVariation"/> colours: Skin (Clothes also holds the eyes: not recoloured).</item>
    /// <item>Both FBX as Humanoid with the bone mapping of Liam's Nurse_Female_Scrubs (the same 25 Mixamo bones) and their
    /// own T-pose, turned to face +Z, with the 14 face blend shapes of LOD0 (Tools/Blender/nurse_face.py).</item>
    /// <item>The prefabs Assets/_Project/Prefabs/Characters/DoctorLOD/DoctorLOD_Male.prefab and DoctorLOD_Female.prefab
    /// with Liam's doctor Animator Controllers (Doctor_Male, Doctor_Female: Idle, Talking, ...), a LODGroup as the LOD
    /// nurse (LOD0 up to about 3 m, LOD1 up to about 8 m, LOD2 beyond, not drawn beyond about 80 m) and Liam's face
    /// components baked from their own face (FaceController on LOD0, FaceFromAnimator, HeadLookAt, TearDrops), so the
    /// head doctor's mouth moves with her voice.</item>
    /// <item>The catalog again (<see cref="CharacterVariationsSetup.SetupVariations"/>): its LOD_Doctor_* variations give
    /// the doctors skin colours and heights.</item>
    /// </list>
    /// Safe to run again (assets updated in place). Batchmode:
    ///   -executeMethod ProCommVR.Editor.DoctorLodSetup.Run -quit
    /// Previews (needs graphics, no -nographics): -executeMethod ProCommVR.Editor.DoctorLodSetup.RenderPreviews -quit
    /// </summary>
    public static class DoctorLodSetup
    {
        internal const string GeneratedFolder = "Assets/_Project/Art/Generated/Characters/DoctorLOD";
        private const string MaterialFolder = "Assets/_Project/Materials/Characters/DoctorLOD";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Characters/DoctorLOD";
        private const string LiamNurseFbxPath = "Assets/Character/Nurse_Female_Scrubs/Nurse_Female_Scrubs.fbx";
        private const string PreviewFolder = "docs/Screenshots/lod_doctors";
        internal const string VariationPrefix = "LOD_Doctor_";
        private const string LogPrefix = "[DoctorLOD] ";

        /// <summary>The two looks (the file names of the Blender script).</summary>
        internal static readonly string[] Looks = { "Male", "Female" };

        /// <summary>Screen height (fraction) below which the next LOD shows: the same as the LOD nurse.</summary>
        private static readonly float[] Transitions = { 0.26f, 0.10f, 0.01f };

        internal static string PrefabPath(string look) => $"{PrefabFolder}/DoctorLOD_{look}.prefab";
        private static string FbxPath(string look) => $"{GeneratedFolder}/DoctorLOD_{look}.fbx";
        private static string ControllerPath(string look) => $"Assets/Character/Doctor_{look}/Doctor_{look}.controller";
        private static string Generated(string file) => $"{GeneratedFolder}/{file}";

        [MenuItem("ProCommVR/Setup/Doctor LOD")]
        public static void Run()
        {
            var missing = Looks.Where(look => AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(look)) == null).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}{string.Join(", ", missing.Select(FbxPath))} not found: run Tools/Blender/doctor_lod.py first (Tools/Blender/README.md).");
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);

            var body = NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Male_Albedo.jpg"), 4096, TextureKind.Colour);
            var bodyNormal = NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Body_Normal.jpg"), 4096, TextureKind.Normal);
            var bodySpecGloss = NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Body_SpecGloss.png"), 2048, TextureKind.SpecGloss);
            var clothes = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/DoctorLOD_Clothes.mat", body, bodyNormal, bodySpecGloss, Color.white, false);
            var gear = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/DoctorLOD_Gear.mat",
                NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Gear_Albedo.jpg"), 2048, TextureKind.Colour),
                NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Gear_Normal.jpg"), 2048, TextureKind.Normal),
                NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Gear_SpecGloss.png"), 1024, TextureKind.SpecGloss), Color.white, false);
            var lashes = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/DoctorLOD_Lashes.mat",
                NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Lashes.png"), 512, TextureKind.Cutout), null, null, Color.white, true);
            // His skin is the body texture itself (a second material, so a variation can tint the skin and not the
            // scrubs); hers is her own texture, with the same normal and specular-gloss maps.
            var skins = new Dictionary<string, Material>
            {
                ["Male"] = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/DoctorLOD_Male_Skin.mat", body, bodyNormal, bodySpecGloss, Color.white, false),
                ["Female"] = NurseLodVariantsSetup.SetupMaterial($"{MaterialFolder}/DoctorLOD_Female_Skin.mat",
                    NurseLodVariantsSetup.SetupTexture(Generated("DoctorLOD_Female_Skin.jpg"), 4096, TextureKind.Colour), bodyNormal, bodySpecGloss, Color.white, false),
            };

            foreach (var look in Looks)
            {
                SetupModel(look, clothes, skins[look], gear, lashes);
                var prefab = SetupPrefab(look);
                var lods = prefab.GetComponent<LODGroup>().GetLODs();
                var face = prefab.GetComponent<ProCommVR.Hospital.Face.FaceController>();
                Debug.Log($"{LogPrefix}{PrefabPath(look)}: " + string.Join(", ", lods.Select((l, i) =>
                    $"LOD{i} {l.renderers.OfType<SkinnedMeshRenderer>().Sum(r => r.sharedMesh.triangles.Length / 3)} triangles " +
                    $"{l.renderers.Sum(r => r.sharedMaterials.Length)} materials until {l.screenRelativeTransitionHeight:0.00}")) +
                    $"; face shapes {FaceShapeCount(prefab)} on {(face != null ? FaceRendererName(face) : "nothing")}");
            }

            // The catalog with the LOD_Doctor_* variations (the whole catalog is written again, as its own setup does).
            var nurse = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterVariationsSetup.NursePrefabPath);
            if (nurse == null)
                throw new InvalidOperationException($"{LogPrefix}{CharacterVariationsSetup.NursePrefabPath} not found: run 'ProCommVR > Setup > Character Variations' first.");
            var catalog = CharacterVariationsSetup.SetupVariations(nurse);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{Looks.Length} prefabs; the catalog has {catalog.Variations.Count(v => v != null && v.Id.StartsWith(VariationPrefix, StringComparison.Ordinal))} " +
                      $"{VariationPrefix}* variations ({catalog.Variations.Count} in all).");
        }

        private static int FaceShapeCount(GameObject prefab) =>
            prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh != null ? s.sharedMesh.blendShapeCount : 0).DefaultIfEmpty(0).Max();

        private static string FaceRendererName(ProCommVR.Hospital.Face.FaceController face)
        {
            var renderer = new SerializedObject(face).FindProperty("_renderer").objectReferenceValue;
            return renderer != null ? renderer.name : "no renderer";
        }

        /// <summary>As the LOD nurse, with the face blend shapes of LOD0 (without their own normals, as Liam's
        /// characters): meters, Blender's axes baked, no animations, the four materials remapped, Humanoid with the mapping
        /// of Liam's nurse (the same Mixamo bones) and the T-pose of this model, turned to face +Z.</summary>
        private static void SetupModel(string look, Material clothes, Material skin, Material gear, Material lashes)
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
            importer.importBlendShapes = true;
            // The face shapes with normals calculated from the moved face: without them the closed lid kept the normals
            // of the lid's rim (they point into the eye socket) and Blink looked like a dark smudge.
            importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "DoctorLOD_Clothes"), clothes);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "DoctorLOD_Skin"), skin);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "DoctorLOD_Gear"), gear);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "DoctorLOD_Lashes"), lashes);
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
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath(look));
            if (controller == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's controller {ControllerPath(look)} not found.");
            var path = PrefabPath(look);
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(path)
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(look)));
            try
            {
                root.name = $"DoctorLOD_{look}";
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
                var group = root.GetComponent<LODGroup>();
                if (group == null)
                    group = root.AddComponent<LODGroup>();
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
                // Liam's face components on the face of LOD0 (beyond about 3 m the face is too small to see it move).
                CharacterVariationsSetup.AddFaceComponents(root);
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
        /// Renders the LOD_Doctor_* variations of the catalog in Unity (URP, the real materials, Idle sampled) into
        /// docs/Screenshots/lod_doctors: the row from the front, their faces in a grid, the woman with each LOD forced,
        /// her face with some of the face shapes (Smile, MouthOpen, BrowsSad, Blink) and the LODGroup choosing by itself at
        /// 1.5, 5 and 12 m with a 96 degree camera.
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

            // With the quality level the Quest uses (Mobile): the PC level's renderer adds SSAO, which darkened the neck
            // next to the collar in the previews while the headset does not have it.
            var quality = QualitySettings.GetQualityLevel();
            var mobile = Array.IndexOf(QualitySettings.names, "Mobile");
            if (mobile >= 0)
                QualitySettings.SetQualityLevel(mobile, true);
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
                Save(Shot(camera, new Vector3(0f, 1.0f, width * 0.95f), new Vector3(0f, 0.95f, 0f), 30f, 2400, 1000), "unity_variants_row");

                const int cell = 560;
                var columns = Mathf.Min(3, variations.Count);
                var rows = (variations.Count + columns - 1) / columns;
                var faces = new Texture2D(cell * columns, cell * rows, TextureFormat.RGB24, false);
                for (var i = 0; i < people.Count; i++)
                {
                    var head = HeadOf(people[i]);
                    var shot = Shot(camera, head + new Vector3(0.12f, 0.02f, 0.55f), head, 35f, cell, cell);
                    faces.SetPixels(cell * (i % columns), cell * (rows - 1 - i / columns), cell, cell, shot.GetPixels());
                    Object.DestroyImmediate(shot);
                }
                faces.Apply();
                Save(faces, "unity_variants_faces");

                // The head doctor's look alone: each LOD forced, then the face shapes on LOD0 (also the man's).
                var one = people.FirstOrDefault(p => p.name.StartsWith("DoctorLOD_Female", StringComparison.Ordinal)) ?? people[0];
                var center = one.transform.position;
                var oneHead = HeadOf(one);
                var group = one.GetComponent<LODGroup>();
                foreach (var person in people.Where(p => p != one))
                    person.SetActive(false);
                for (var i = 0; i < 3; i++)
                {
                    group.ForceLOD(i);
                    Save(Shot(camera, center + new Vector3(0f, 1.0f, 3.2f), center + new Vector3(0f, 0.95f, 0f), 40f, 720, 1000), $"unity_lod{i}_front");
                    Save(Shot(camera, oneHead + new Vector3(0.12f, 0.02f, 0.55f), oneHead, 35f, 700, 700), $"unity_lod{i}_face");
                }
                group.ForceLOD(0);
                one.SetActive(false);
                foreach (var look in Looks)
                {
                    var person = people.FirstOrDefault(p => p.name.StartsWith($"DoctorLOD_{look}", StringComparison.Ordinal));
                    if (person == null)
                        continue;
                    person.SetActive(true);
                    person.GetComponent<LODGroup>().ForceLOD(0);
                    ShapeStrip(camera, person, $"unity_face_shapes_{look.ToLowerInvariant()}");
                    person.SetActive(false);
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
                QualitySettings.SetQualityLevel(quality, true);
                // (Back as it was, so not saved: Unity would rewrite QualitySettings.asset in its newer format.)
                foreach (var settings in AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset"))
                    EditorUtility.ClearDirty(settings);
            }
            Debug.Log($"{LogPrefix}previews of {variations.Count} variations in {PreviewFolder}" +
                (mobile >= 0 ? " (quality level Mobile, as on the Quest)" : " (no quality level Mobile: the current one)"));
        }

        /// <summary>
        /// The face from the front, neutral and with some of Liam's face shapes (Smile, MouthOpen, BrowsSad, Blink). Unity
        /// skins a character once per editor frame, so every shape is baked into a mesh of its own (pose and blend shapes)
        /// and drawn in place of the skinned LOD0.
        /// </summary>
        private static void ShapeStrip(Camera camera, GameObject person, string name)
        {
            var head = HeadOf(person);
            var face = person.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(s => s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
            var shapes = new[] { ("", 0f), ("Smile", 70f), ("MouthOpen", 80f), ("BrowsSad", 80f), ("Blink", 100f) };
            const int cell = 480;
            var strip = new Texture2D(cell * shapes.Length, cell, TextureFormat.RGB24, false);
            var baked = new Mesh();
            var stand = new GameObject("Baked Face");
            var filter = stand.AddComponent<MeshFilter>();
            stand.AddComponent<MeshRenderer>().sharedMaterials = face.sharedMaterials;
            face.enabled = false;
            try
            {
                for (var i = 0; i < shapes.Length; i++)
                {
                    for (var s = 0; s < face.sharedMesh.blendShapeCount; s++)
                        face.SetBlendShapeWeight(s, 0f);
                    if (shapes[i].Item1.Length > 0)
                        face.SetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex(shapes[i].Item1), shapes[i].Item2);
                    face.BakeMesh(baked, true);
                    baked.RecalculateBounds();
                    filter.sharedMesh = null; // (assigned again: the renderer takes the new bounds)
                    filter.sharedMesh = baked;
                    stand.transform.SetPositionAndRotation(face.transform.position, face.transform.rotation);
                    var shot = Shot(camera, head + new Vector3(0f, 0.0f, 0.5f), head, 30f, cell, cell);
                    strip.SetPixels(cell * i, 0, cell, cell, shot.GetPixels());
                    Object.DestroyImmediate(shot);
                }
                strip.Apply();
                Save(strip, name);
            }
            finally
            {
                for (var s = 0; s < face.sharedMesh.blendShapeCount; s++)
                    face.SetBlendShapeWeight(s, 0f);
                face.enabled = true;
                Object.DestroyImmediate(stand);
                Object.DestroyImmediate(baked);
            }
        }

        /// <summary>A point between the eyes: the head bone plus 7 cm up.</summary>
        private static Vector3 HeadOf(GameObject person) =>
            person.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;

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
