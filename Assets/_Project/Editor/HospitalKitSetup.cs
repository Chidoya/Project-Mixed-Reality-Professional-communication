using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProCommVR.Editor
{
    /// <summary>
    /// hospital-kit: the furniture from the hospital download (Tools/Blender/hospital_kit.py wrote it to
    /// Assets/ThirdParty/Sketchfab/HospitalKit at full detail: Models/*.fbx, Textures/ and kit.json) as prefabs in
    /// Assets/_Project/Prefabs/HospitalKit, for Liam's U-ward (UWardBuilder).
    /// <list type="bullet">
    /// <item>URP Lit materials from kit.json (colour, metallic, roughness, texture, see-through), remapped onto the FBXs;
    /// textures keep their size (up to 4096).</item>
    /// <item>Every piece a prefab with its front at +Z (the model is turned if the FBX came in the other way), origin in
    /// the middle of its footprint on the floor. No colliders: UWardBuilder adds them where it places a piece.</item>
    /// <item>The bed: Frame fixed, HeadSection (the hinge, at the top of the mattress where the back rest meets the flat
    /// part) with Mattress_Head and Pillow, and FootboardTop (where the remote hangs: x on the chair side, y the top
    /// rail, z its outside). ElectricBedBuilder.BuildKit adds Liam's ElectricBed, remote, cord and colliders.</item>
    /// </list>
    /// Run: ProCommVR > Setup > Hospital Kit (or -executeMethod ProCommVR.Editor.HospitalKitSetup.RunBatch).
    /// </summary>
    public static class HospitalKitSetup
    {
        public const string KitFolder = "Assets/ThirdParty/Sketchfab/HospitalKit";
        public const string PrefabFolder = "Assets/_Project/Prefabs/HospitalKit";
        private const string MaterialFolder = KitFolder + "/Materials";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string LogPrefix = "[HospitalKitSetup] ";
        private const string DefaultMaterialName = "Default";
        /// <summary>The remote hangs this far from the side of the bed (as on Liam's bed).</summary>
        private const float RemoteFromSide = 0.15f;

        [Serializable]
        private class Kit
        {
            public Piece[] pieces;
            public KitMaterial[] materials;
            public BedMeasures bed;
        }

        [Serializable]
        private class Piece
        {
            public string name;
            public string fbx;
            public int triangles;
            public string[] materials;
        }

        [Serializable]
        private class KitMaterial
        {
            public string name;
            public float[] color;
            public float metallic;
            public float roughness;
            public string texture;
            public bool transparent;
        }

        [Serializable]
        private class BedMeasures
        {
            public float length;
            public float mattress_top;
        }

        public static GameObject LoadPrefab(string piece) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{piece}.prefab");

        [MenuItem("ProCommVR/Setup/Hospital Kit")]
        public static void Run()
        {
            var json = Path.Combine(KitFolder, "kit.json");
            if (!File.Exists(json))
                throw new FileNotFoundException(LogPrefix + "no kit.json: run Tools/Blender/hospital_kit.py first.", json);
            var kit = JsonUtility.FromJson<Kit>(File.ReadAllText(json));
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            var materials = kit.materials.ToDictionary(m => m.name, SetupMaterial);
            materials[DefaultMaterialName] = SetupMaterial(new KitMaterial
            {
                name = DefaultMaterialName, color = new[] { 0.86f, 0.87f, 0.88f, 1f }, metallic = 0.3f, roughness = 0.5f
            });

            // The bed first: it tells which way the FBXs came in (its head end must be at -Z).
            var turn = 0f;
            foreach (var piece in kit.pieces.OrderBy(p => p.name == "Bed" ? 0 : 1))
            {
                var path = $"{KitFolder}/{piece.fbx}";
                SetupModel(path, piece, materials, readable: piece.name == "Bed");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (piece.name == "Bed")
                {
                    turn = BedTurn(model);
                    SaveBed(model, turn, kit.bed);
                }
                else
                {
                    SavePiece(piece.name, model, turn);
                }
                Debug.Log($"{LogPrefix}{piece.name}: {piece.triangles} triangles.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{kit.pieces.Length} pieces in {PrefabFolder} (models turned {turn:0} deg), {materials.Count} materials.");
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError(LogPrefix + e);
                EditorApplication.Exit(1);
            }
        }

        // ---- Materials ----------------------------------------------------------------------------------------------

        private static Material SetupMaterial(KitMaterial info)
        {
            var path = $"{MaterialFolder}/{SafeName(info.name)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(LitShader));
                AssetDatabase.CreateAsset(mat, path);
            }
            var c = info.color != null && info.color.Length >= 4 ? info.color : new[] { 1f, 1f, 1f, 1f };
            var color = new Color(c[0], c[1], c[2], c[3]);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", info.metallic);
            mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - info.roughness));
            if (!string.IsNullOrEmpty(info.texture))
            {
                var texPath = $"{KitFolder}/{info.texture}";
                SetupTexture(texPath);
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            }
            SetTransparent(mat, info.transparent || color.a < 0.999f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetupTexture(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                return;
            // Full size (the largest is 3840 wide): nothing of the download is made smaller.
            importer.maxTextureSize = 4096;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }

        private static void SetTransparent(Material mat, bool transparent)
        {
            mat.SetFloat("_Surface", transparent ? 1f : 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            mat.SetFloat("_SrcBlend", (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            mat.SetFloat("_DstBlend", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
            mat.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
            if (transparent)
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            else
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        // ---- Models -------------------------------------------------------------------------------------------------

        private static void SetupModel(string path, Piece piece, Dictionary<string, Material> materials, bool readable)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                throw new FileNotFoundException(LogPrefix + "model not found", path);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.isReadable = readable; // the bed: its footboard is measured in the setup
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var name in piece.materials ?? Array.Empty<string>())
                if (materials.TryGetValue(name, out var mat))
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            importer.SaveAndReimport();

            // Meshes without a material in the download (the drip stand, parts of the bed) get the kit's default.
            var remapped = new HashSet<string>(piece.materials ?? Array.Empty<string>());
            var extra = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Where(m => !remapped.Contains(m.name)).ToList();
            if (extra.Count > 0)
            {
                foreach (var m in extra)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), materials[DefaultMaterialName]);
                importer.SaveAndReimport();
            }
        }

        /// <summary>0 or 180: the head end of the bed (its back rest, Mattress_Head) must be at -Z, as on Liam's bed.</summary>
        private static float BedTurn(GameObject model)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var frame = Bounds(instance.transform.Find("Frame").gameObject);
                var head = Bounds(instance.transform.Find("Mattress_Head").gameObject);
                return head.center.z < frame.center.z ? 0f : 180f;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void SavePiece(string name, GameObject model, float turn)
        {
            var root = new GameObject(name);
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                instance.name = "Model";
                instance.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                Center(root, instance.transform);
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void SaveBed(GameObject model, float turn, BedMeasures measures)
        {
            var root = new GameObject("Bed");
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "Model";
                instance.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                Center(root, instance.transform);
                var t = root.transform;
                var frame = instance.transform.Find("Frame");
                var head = instance.transform.Find("Mattress_Head");
                var pillow = instance.transform.Find("Pillow");

                // The hinge: across the bed, at the top of the mattress, where the back rest ends (its foot side, +Z).
                var hb = Bounds(head.gameObject);
                var hinge = new GameObject("HeadSection").transform;
                hinge.SetParent(t, false);
                hinge.localPosition = new Vector3(0f, hb.max.y, hb.max.z);
                head.SetParent(hinge, true);
                pillow.SetParent(hinge, true);
                if (Mathf.Abs(hb.max.y - measures.mattress_top) > 0.02f)
                    Debug.LogWarning($"{LogPrefix}the mattress is at {hb.max.y:0.000} m, kit.json says {measures.mattress_top:0.000} m.");

                // Where the remote hangs: the top rail of the footboard, on its outside, on the chair side (-X).
                var fb = Bounds(frame.gameObject);
                var mesh = frame.GetComponent<MeshFilter>().sharedMesh;
                var points = mesh.vertices.Select(v => frame.TransformPoint(v)).Where(p => p.z > fb.max.z - 0.35f).ToList();
                var top = points.Max(p => p.y);
                var outside = points.Where(p => p.y > top - 0.06f).Max(p => p.z);
                var hook = new GameObject("FootboardTop").transform;
                hook.SetParent(t, false);
                hook.localPosition = new Vector3(-(fb.extents.x - RemoteFromSide), top, outside);

                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Bed.prefab");
                Debug.Log($"{LogPrefix}bed {fb.size.z:0.00} x {fb.size.x:0.00} m, mattress at {hb.max.y:0.000} m, hinge " +
                          $"{hb.max.z:0.00} m from the middle, footboard top {top:0.00} m (outside at {outside:0.00} m).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Moves the model so the middle of its footprint is on the root's origin and its bottom at 0.</summary>
        private static void Center(GameObject root, Transform model)
        {
            var b = Bounds(root);
            model.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1))
                b.Encapsulate(r.bounds);
            return b;
        }

        private static string SafeName(string name)
        {
            var chars = name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) || ch == '<' || ch == '>' || ch == '*' || ch == '#' ? '_' : ch).ToArray();
            return "Kit_" + new string(chars).Trim();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
