using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// The wild plants of Joy in room 1A (change joy-new-plants). From the output of Tools/Blender/plants_grasskit.py
    /// (Assets/_Project/Art/Generated/Plants: GrassKit.fbx with the meshes Foliage_0 to Foliage_7 and GrassKit_BaseColor.png)
    /// it sets up the texture import (alpha for clipping, coverage kept in the mipmaps), the material
    /// Assets/_Project/Materials/Plants/GrassKit.mat (URP Lit, alpha clipping, both faces, no shadows) and three plant
    /// clusters as prefabs (Assets/_Project/Prefabs/Plants/JoyPlant_A/B/C.prefab): a few foliage pieces around the
    /// centre, the pivot at the centre of the base, at most <see cref="MaxRadius"/> m from the centre and
    /// <see cref="MaxTriangles"/> triangles. Running it again overwrites the same assets.
    /// Menu ProCommVR > Setup > Joy Plants; batchmode: -executeMethod ProCommVR.Editor.JoyPlantsSetup.Run -quit.
    /// </summary>
    public static class JoyPlantsSetup
    {
        internal const string GeneratedFolder = "Assets/_Project/Art/Generated/Plants";
        internal const string FbxPath = GeneratedFolder + "/GrassKit.fbx";
        private const string TexturePath = GeneratedFolder + "/GrassKit_BaseColor.png";
        internal const string MaterialPath = "Assets/_Project/Materials/Plants/GrassKit.mat";
        internal const string PrefabFolder = "Assets/_Project/Prefabs/Plants";
        private const string LogPrefix = "[JoyPlants] ";

        /// <summary>The most a cluster may reach from its centre, horizontally (design: 0.35 m).</summary>
        internal const float MaxRadius = 0.35f;
        internal const int MaxTriangles = 1500;
        /// <summary>The alpha cutoff of the material (and the mipmap coverage reference).</summary>
        private const float Cutoff = 0.4f;

        /// <summary>The sizes plants_grasskit.py reports (GrassKit.json, z up there): height of each mesh in meters.</summary>
        private static readonly float[] MeshHeights = { 0.244f, 0.25f, 0.288f, 0.214f, 0.134f, 0.312f, 0.123f, 0.026f };

        /// <summary>
        /// One foliage piece of a cluster: which mesh (Foliage_n), where (x, z from the cluster centre, meters), turned
        /// (yaw), its footprint scale and its height in meters. Foliage: 0 and 1 grass tufts, 2 and 3 dandelions,
        /// 4 and 6 daisies, 5 tall grass, 7 clover (flat, ground cover).
        /// </summary>
        private readonly struct Piece
        {
            public readonly int Mesh;
            public readonly Vector2 Position;
            public readonly float Yaw;
            public readonly float Footprint;
            public readonly float Height;

            public Piece(int mesh, float x, float z, float yaw, float footprint, float height)
            {
                Mesh = mesh;
                Position = new Vector2(x, z);
                Yaw = yaw;
                Footprint = footprint;
                Height = height;
            }
        }

        /// <summary>The three clusters, about 0.9, 0.7 and 0.55 m tall (the Kenney plants were 1.0, 0.6 and 0.5).</summary>
        private static readonly (string Name, Piece[] Pieces)[] Clusters =
        {
            // A: a tuft of tall wild grass with dandelions and a bit of clover.
            ("JoyPlant_A", new[]
            {
                new Piece(5, 0f, 0f, 0f, 0.95f, 0.92f),
                new Piece(5, 0.04f, -0.03f, 95f, 0.75f, 0.70f),
                new Piece(2, 0.12f, 0.10f, 30f, 0.85f, 0.50f),
                new Piece(3, -0.13f, -0.09f, 200f, 0.95f, 0.36f),
                new Piece(1, -0.08f, 0.12f, 150f, 0.85f, 0.42f),
                new Piece(1, 0.10f, -0.12f, 260f, 0.8f, 0.50f),
                new Piece(0, -0.14f, 0.02f, 20f, 1.0f, 0.45f),
                new Piece(7, 0f, 0f, 60f, 0.8f, 0.026f),
            }),
            // B: daisies in grass.
            ("JoyPlant_B", new[]
            {
                new Piece(1, 0f, 0f, 0f, 1.0f, 0.62f),
                new Piece(5, -0.03f, 0.04f, 120f, 0.7f, 0.70f),
                new Piece(4, 0.05f, -0.06f, 40f, 0.8f, 0.36f),
                new Piece(6, -0.12f, -0.05f, 250f, 1.0f, 0.32f),
                new Piece(0, 0.13f, 0.11f, 80f, 1.0f, 0.40f),
                new Piece(1, -0.06f, -0.14f, 190f, 0.8f, 0.48f),
                new Piece(0, 0.14f, -0.12f, 300f, 0.9f, 0.36f),
            }),
            // C: dandelions with a low grass tuft and clover.
            ("JoyPlant_C", new[]
            {
                new Piece(2, 0f, 0f, 0f, 1.0f, 0.55f),
                new Piece(3, 0.11f, -0.07f, 140f, 1.0f, 0.42f),
                new Piece(0, -0.10f, 0.08f, 300f, 1.0f, 0.40f),
                new Piece(1, 0.04f, 0.13f, 210f, 0.85f, 0.34f),
                new Piece(6, -0.10f, -0.10f, 20f, 0.9f, 0.26f),
                new Piece(1, -0.12f, 0.02f, 100f, 0.85f, 0.38f),
                new Piece(0, 0.13f, 0.06f, 230f, 0.9f, 0.32f),
                new Piece(7, 0.02f, 0.02f, 170f, 0.8f, 0.026f),
            }),
        };

        [MenuItem("ProCommVR/Setup/Joy Plants")]
        public static void Run()
        {
            var prefabs = Setup();
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{prefabs.Count} clusters in {PrefabFolder}.");
        }

        /// <summary>The three cluster prefabs (A, B, C); runs the setup when one is missing.</summary>
        internal static List<GameObject> LoadClusters()
        {
            var prefabs = Clusters.Select(c => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{c.Name}.prefab")).ToList();
            return prefabs.Any(p => p == null) ? Setup() : prefabs;
        }

        internal static List<GameObject> Setup()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
                throw new InvalidOperationException($"{LogPrefix}{FbxPath} not found: run Tools/Blender/plants_grasskit.py first (see Tools/Blender/README.md).");
            var texture = SetupTexture();
            var material = SetupMaterial(texture);
            var meshes = SetupModel();
            XRTestSceneBuilder.EnsureFolder(PrefabFolder);
            var prefabs = new List<GameObject>();
            foreach (var (name, pieces) in Clusters)
                prefabs.Add(BuildCluster(name, pieces, meshes, material));
            return prefabs;
        }

        private static Texture2D SetupTexture()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            if (importer == null)
                throw new InvalidOperationException($"{LogPrefix}texture {TexturePath} not found.");
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 1024;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            // Fills the colour of transparent pixels from their neighbours: no dark fringe around the leaves.
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            // Keeps the leaves as thick in the small mipmaps (far away) as up close with the same cutoff.
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = Cutoff;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        private static Material SetupMaterial(Texture2D texture)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            XRTestSceneBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(MaterialPath).Replace('\\', '/'));
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "GrassKit" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            // Opaque with alpha clipping (cutout): no sorting, no blending cost.
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", Cutoff);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            // Both faces: the leaves are single cards.
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            // No shadows on the plants, a matte look.
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// FBX import: meters, no materials (the clusters use GrassKit.mat), no animation, no colliders. Checks that every
        /// mesh has the height plants_grasskit.py measured (so the axes and the scale came through), with Y up.
        /// </summary>
        private static Mesh[] SetupModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var all = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Mesh>().ToList();
            var meshes = new Mesh[MeshHeights.Length];
            for (var i = 0; i < meshes.Length; i++)
            {
                var mesh = all.FirstOrDefault(m => m.name == $"Foliage_{i}");
                if (mesh == null)
                    throw new InvalidOperationException($"{LogPrefix}{FbxPath} has no mesh Foliage_{i} ({string.Join(", ", all.Select(m => m.name))}).");
                var bounds = mesh.bounds;
                if (Mathf.Abs(bounds.size.y - MeshHeights[i]) > 0.01f || Mathf.Abs(bounds.min.y) > 0.005f)
                    throw new InvalidOperationException($"{LogPrefix}Foliage_{i} is {bounds.size.y:0.000} m high from y {bounds.min.y:0.000}, " +
                                                        $"expected {MeshHeights[i]:0.000} m from 0 (axes or scale wrong?).");
                meshes[i] = mesh;
            }
            return meshes;
        }

        private static GameObject BuildCluster(string name, Piece[] pieces, Mesh[] meshes, Material material)
        {
            var root = new GameObject(name);
            try
            {
                for (var i = 0; i < pieces.Length; i++)
                {
                    var piece = pieces[i];
                    var go = new GameObject($"Foliage_{piece.Mesh} ({i + 1})");
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3(piece.Position.x, 0f, piece.Position.y);
                    go.transform.localRotation = Quaternion.Euler(0f, piece.Yaw, 0f);
                    go.transform.localScale = new Vector3(piece.Footprint, piece.Height / MeshHeights[piece.Mesh], piece.Footprint);
                    go.AddComponent<MeshFilter>().sharedMesh = meshes[piece.Mesh];
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }

                // Too wide: pull the pieces in and make them narrower (never taller), so the footprint fits.
                var (radius, height, triangles) = Measure(root);
                if (radius > MaxRadius - 0.01f)
                {
                    var factor = (MaxRadius - 0.01f) / radius;
                    foreach (Transform child in root.transform)
                    {
                        child.localPosition *= factor;
                        child.localScale = new Vector3(child.localScale.x * factor, child.localScale.y, child.localScale.z * factor);
                    }
                    Debug.Log($"{LogPrefix}{name}: footprint {radius:0.00} m, pulled in by {factor:0.00}.");
                    (radius, height, triangles) = Measure(root);
                }
                if (radius > MaxRadius || triangles > MaxTriangles)
                    throw new InvalidOperationException($"{LogPrefix}{name}: radius {radius:0.00} m (max {MaxRadius}), {triangles} triangles (max {MaxTriangles}).");
                var path = $"{PrefabFolder}/{name}.prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"{LogPrefix}{path}: {pieces.Length} pieces, {height:0.00} m high, footprint radius {radius:0.00} m, {triangles} triangles.");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// The footprint radius (the farthest vertex from the pivot, horizontally), the height above the pivot and the
        /// triangles of a cluster (an instance or the prefab asset), in its own frame (not scaled by the root).
        /// </summary>
        internal static (float Radius, float Height, int Triangles) Measure(GameObject cluster)
        {
            var toRoot = cluster.transform.worldToLocalMatrix;
            var radius = 0f;
            var height = 0f;
            var triangles = 0;
            var vertices = new List<Vector3>();
            foreach (var filter in cluster.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                    continue;
                for (var s = 0; s < filter.sharedMesh.subMeshCount; s++)
                    triangles += (int)filter.sharedMesh.GetIndexCount(s) / 3;
                filter.sharedMesh.GetVertices(vertices);
                var matrix = toRoot * filter.transform.localToWorldMatrix;
                foreach (var v in vertices)
                {
                    var p = matrix.MultiplyPoint3x4(v);
                    radius = Mathf.Max(radius, new Vector2(p.x, p.z).magnitude);
                    height = Mathf.Max(height, p.y);
                }
            }
            return (radius, height, triangles);
        }
    }
}
