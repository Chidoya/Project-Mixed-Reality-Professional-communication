using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// blender-variation-assets: the shape variations that Tools/Blender/character_variants.py made from Liam's characters
    /// (Assets/_Project/Art/Generated/Characters/Variants/&lt;Base&gt;_Gen.fbx and &lt;Base&gt;_ShortSleeves.fbx) in Unity.
    /// <list type="number">
    /// <item>Import settings as Liam's own models (Liam's CharacterSetup): meters, axes baked, no animations, his normals
    /// (flat), the blend shapes without their normals, Humanoid with Liam's avatar of the base (Copy From Other Avatar: the
    /// bone hierarchy must be his), and his materials (the same remaps as his FBX: his URP Lit slot materials and the
    /// shared Face material). Nothing of Liam's is written.</item>
    /// <item>Checks against Liam's model: the same bones (names and rest pose), the bind poses, the height within 1 cm.</item>
    /// <item>A prefab variant of Liam's character prefab per model
    /// (Assets/_Project/Prefabs/Characters/Generated/&lt;Base&gt;_Gen.prefab): only the mesh of his skinned renderer
    /// changes. His Animator (controller and avatar), face components (FaceController, FaceFromAnimator, HeadLookAt,
    /// TearDrops, baked on the same face) and materials stay, so the generated character plays his animations exactly
    /// as his model does.</item>
    /// </list>
    /// Called by CharacterVariationsSetup.Run before the variations. Safe to run again (prefabs updated in place).
    /// </summary>
    public static class GeneratedCharactersSetup
    {
        internal const string ModelFolder = "Assets/_Project/Art/Generated/Characters/Variants";
        internal const string PrefabFolder = "Assets/_Project/Prefabs/Characters/Generated";
        private const string LogPrefix = "[GeneratedCharacters] ";

        /// <summary>The generated models: file name (without .fbx) and Liam's base character.</summary>
        internal static readonly (string Model, string Base)[] Models =
        {
            ("Patient_Male_Old_Gen", "Patient_Male_Old"),
            ("Patient_Male_Gen", "Patient_Male"),
            ("Patient_Male_ShortSleeves", "Patient_Male"),
            ("Patient_Female_Gen", "Patient_Female"),
            ("Patient_Female_ShortSleeves", "Patient_Female"),
            ("Patient_Female_Old_Gen", "Patient_Female_Old"),
            ("Nurse_Male_Scrubs_Gen", "Nurse_Male_Scrubs"),
        };

        internal static string LiamFbx(string baseName) => $"Assets/Character/{baseName}/{baseName}.fbx";
        internal static string LiamPrefab(string baseName) => $"Assets/Character/{baseName}/{baseName}.prefab";
        internal static string PrefabPath(string model) => $"{PrefabFolder}/{model}.prefab";

        [MenuItem("ProCommVR/Setup/Generated Characters")]
        public static void Run()
        {
            var prefabs = Setup();
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{prefabs.Count} generated characters in {PrefabFolder}.");
        }

        /// <summary>Imports and checks every generated model and makes its prefab. Returns prefab per model name.</summary>
        internal static Dictionary<string, GameObject> Setup()
        {
            var result = new Dictionary<string, GameObject>();
            XRTestSceneBuilder.EnsureFolder(PrefabFolder);
            foreach (var (model, baseName) in Models)
            {
                var path = $"{ModelFolder}/{model}.fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    throw new InvalidOperationException($"{LogPrefix}{path} not found: run Tools/Blender/character_variants.py first (see Tools/Blender/README.md).");
                ConfigureImport(path, baseName);
                Compare(path, baseName);
                result[model] = MakePrefab(model, path, baseName);
            }
            return result;
        }

        private static void ConfigureImport(string path, string baseName)
        {
            var liam = (ModelImporter)AssetImporter.GetAtPath(LiamFbx(baseName));
            var liamAvatar = AssetDatabase.LoadAllAssetsAtPath(LiamFbx(baseName)).OfType<Avatar>().FirstOrDefault();
            if (liam == null || liamAvatar == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's {baseName} (model and avatar) not found.");
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = liam.globalScale;
            importer.useFileScale = liam.useFileScale;
            importer.bakeAxisConversion = liam.bakeAxisConversion;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.importVisibility = false;
            importer.importNormals = liam.importNormals;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = liam.importBlendShapeNormals;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.materialImportMode = liam.materialImportMode;
            importer.materialLocation = liam.materialLocation;
            foreach (var pair in liam.GetExternalObjectMap())
                if (pair.Key.type == typeof(Material) && pair.Value != null)
                    importer.AddRemap(pair.Key, pair.Value);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = liamAvatar;
            importer.SaveAndReimport();
        }

        /// <summary>Same bones (rest pose), same bind poses, height within 1 cm, as Liam's model. Throws otherwise.</summary>
        internal static void Compare(string path, string baseName)
        {
            var mine = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var liam = AssetDatabase.LoadAssetAtPath<GameObject>(LiamFbx(baseName));
            var problems = new List<string>();
            var liamBones = liam.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("mixamorig:")).ToDictionary(t => t.name);
            var myBones = mine.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("mixamorig:")).ToDictionary(t => t.name);
            if (myBones.Count != liamBones.Count || myBones.Count != 25 || myBones.Keys.Any(k => !liamBones.ContainsKey(k)))
                problems.Add($"bones: {myBones.Count} (Liam {liamBones.Count})");
            foreach (var pair in myBones)
            {
                if (!liamBones.TryGetValue(pair.Key, out var other))
                    continue;
                if ((pair.Value.localPosition - other.localPosition).magnitude > 0.0005f || Quaternion.Angle(pair.Value.localRotation, other.localRotation) > 0.1f)
                    problems.Add($"rest pose of {pair.Key}");
                if (pair.Value.parent.name != other.parent.name)
                    problems.Add($"parent of {pair.Key}");
            }
            var mySkin = mine.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var liamSkin = liam.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var liamBind = liamSkin.bones.Select((b, i) => (b.name, liamSkin.sharedMesh.bindposes[i])).ToDictionary(p => p.name, p => p.Item2);
            for (var i = 0; i < mySkin.bones.Length; i++)
            {
                var name = mySkin.bones[i].name;
                if (!liamBind.TryGetValue(name, out var bind))
                {
                    problems.Add($"bone {name} not in Liam's skin");
                    continue;
                }
                var mineBind = mySkin.sharedMesh.bindposes[i];
                var diff = 0f;
                for (var k = 0; k < 16; k++)
                    diff = Mathf.Max(diff, Mathf.Abs(mineBind[k] - bind[k]));
                if (diff > 0.001f)
                    problems.Add($"bind pose of {name} ({diff:0.0000})");
            }
            var myHeight = mySkin.sharedMesh.bounds.size;
            var liamHeight = liamSkin.sharedMesh.bounds.size;
            var heightDiff = Mathf.Abs(Height(mySkin) - Height(liamSkin));
            if (heightDiff > 0.01f)
                problems.Add($"height differs by {heightDiff * 100f:0.0} cm");
            if (mySkin.sharedMesh.blendShapeCount != liamSkin.sharedMesh.blendShapeCount + 4)
                problems.Add($"{mySkin.sharedMesh.blendShapeCount} blend shapes (Liam {liamSkin.sharedMesh.blendShapeCount} + 4)");
            if (mySkin.sharedMesh.subMeshCount != liamSkin.sharedMesh.subMeshCount)
                problems.Add($"{mySkin.sharedMesh.subMeshCount} sub meshes (Liam {liamSkin.sharedMesh.subMeshCount})");
            if (problems.Count > 0)
                throw new InvalidOperationException($"{LogPrefix}{path} does not match Liam's {baseName}: {string.Join("; ", problems)}.");
            Debug.Log($"{LogPrefix}{Path.GetFileName(path)}: same 25 bones, rest pose and bind poses as Liam's {baseName}, " +
                      $"height {Height(mySkin):0.000} m (Liam {Height(liamSkin):0.000} m), {mySkin.sharedMesh.blendShapeCount} blend shapes, " +
                      $"{mySkin.sharedMesh.triangles.Length / 3} triangles; bounds {myHeight} vs {liamHeight}.");
        }

        /// <summary>The height of the mesh in the bind pose (the y extent of the vertices in the root's space).</summary>
        private static float Height(SkinnedMeshRenderer skin)
        {
            var mesh = skin.sharedMesh;
            var bind = mesh.bindposes;
            var bones = skin.bones;
            var weights = mesh.boneWeights;
            var vertices = mesh.vertices;
            float min = float.MaxValue, max = float.MinValue;
            var root = skin.transform.root;
            for (var i = 0; i < vertices.Length; i++)
            {
                var b = weights[i].boneIndex0;
                var world = bones[b].localToWorldMatrix * bind[b];
                var y = root.InverseTransformPoint(world.MultiplyPoint3x4(vertices[i])).y;
                min = Mathf.Min(min, y);
                max = Mathf.Max(max, y);
            }
            return max - min;
        }

        /// <summary>A prefab variant of Liam's character with the generated mesh on his skinned renderer.</summary>
        private static GameObject MakePrefab(string model, string path, string baseName)
        {
            var liamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LiamPrefab(baseName));
            if (liamPrefab == null)
                throw new InvalidOperationException($"{LogPrefix}Liam's prefab {LiamPrefab(baseName)} not found.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<SkinnedMeshRenderer>(true);
            var prefabPath = PrefabPath(model);
            var exists = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(prefabPath) : (GameObject)PrefabUtility.InstantiatePrefab(liamPrefab);
            try
            {
                root.name = model;
                var skin = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .First(s => s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
                var byName = root.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                skin.sharedMesh = source.sharedMesh;
                skin.bones = source.bones.Select(b => byName[b.name]).ToArray();
                skin.rootBone = source.rootBone != null ? byName[source.rootBone.name] : skin.rootBone;
                skin.localBounds = source.localBounds;
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                if (exists)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    Object.DestroyImmediate(root);
            }
        }
    }
}
