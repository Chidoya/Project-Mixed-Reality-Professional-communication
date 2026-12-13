using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProCommVR.Hospital.BedsideActions.Editor
{
    /// <summary>
    /// playtest 2026-12-13 ("the water looks ugly", "he does nothing with his glasses", "let him drink"):
    /// <list type="bullet">
    /// <item>a drinking glass and a carafe as lathe meshes (round, with a rim and a thick bottom), see-through glass and
    /// water (URP Lit, transparent), saved under <see cref="Folder"/>;</item>
    /// <item>reading glasses made of parts (two rims with lenses, a bridge, two temples), +z = away from his face;</item>
    /// <item>the eyes and mouth anchors under his head bone, measured on his prefab in its bind pose;</item>
    /// <item>IK Pass on the base layer of his controller, for <see cref="HandToMouthIK"/>.</item>
    /// </list>
    /// </summary>
    public static class BedsideProps
    {
        public const string Folder = "Assets/Hospital/Art/BedsideActions";
        private const int Segments = 32;

        // ---- the glass (pivot in its middle, 11 cm high) ----
        public const float GlassHeight = 0.11f;
        private const float GlassBottomRadius = 0.029f;
        private const float GlassTopRadius = 0.036f;
        private const float GlassWall = 0.0025f;
        private const float GlassBase = 0.008f;

        public static GameObject Glass(string name, Transform parent, out Transform water, out Transform rim)
        {
            var half = GlassHeight / 2f;
            var outer = Lathe("DrinkingGlass", new List<Vector2>
            {
                new(0f, -half), new(GlassBottomRadius, -half), new(GlassTopRadius, half),
                new(GlassTopRadius - GlassWall, half), new(GlassBottomRadius - GlassWall, -half + GlassBase), new(0f, -half + GlassBase),
            });
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = outer;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Transparent("Glass", new Color(0.85f, 0.93f, 0.97f, 0.22f), 0.95f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var collider = go.AddComponent<CapsuleCollider>();
            collider.radius = GlassTopRadius;
            collider.height = GlassHeight;

            // the water: a solid inside the glass, its pivot at the bottom so a lower level is a smaller y scale
            var fill = 0.75f;
            var inner = GlassHeight - GlassBase;
            var waterMesh = Lathe("GlassWater", new List<Vector2>
            {
                new(0f, 0f), new(GlassBottomRadius - GlassWall - 0.0005f, 0f),
                new(Mathf.Lerp(GlassBottomRadius, GlassTopRadius, fill) - GlassWall - 0.0005f, inner * fill), new(0f, inner * fill),
            });
            var w = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            w.transform.SetParent(go.transform, false);
            w.transform.localPosition = new Vector3(0f, -half + GlassBase + 0.0005f, 0f);
            w.GetComponent<MeshFilter>().sharedMesh = waterMesh;
            var wr = w.GetComponent<MeshRenderer>();
            wr.sharedMaterial = Transparent("GlassWaterSurface", new Color(0.55f, 0.78f, 0.92f, 0.55f), 0.98f);
            wr.shadowCastingMode = ShadowCastingMode.Off;
            water = w.transform;

            rim = new GameObject("Rim (to his mouth)").transform;
            rim.SetParent(go.transform, false);
            rim.localPosition = new Vector3(0f, half, 0f);
            return go;
        }

        /// <summary>A carafe of water (pivot at its bottom, about 22 cm high).</summary>
        public static GameObject Carafe(string name, Transform parent)
        {
            var mesh = Lathe("Carafe", new List<Vector2>
            {
                new(0f, 0f), new(0.048f, 0f), new(0.053f, 0.012f), new(0.055f, 0.11f), new(0.048f, 0.15f), new(0.03f, 0.18f),
                new(0.026f, 0.205f), new(0.03f, 0.215f), new(0.027f, 0.218f), new(0.023f, 0.2f), new(0.026f, 0.18f),
                new(0.044f, 0.15f), new(0.051f, 0.11f), new(0.049f, 0.014f), new(0f, 0.01f),
            });
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Transparent("Glass", new Color(0.85f, 0.93f, 0.97f, 0.22f), 0.95f);
            r.shadowCastingMode = ShadowCastingMode.Off;
            var water = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            water.transform.SetParent(go.transform, false);
            water.GetComponent<MeshFilter>().sharedMesh = Lathe("CarafeWater", new List<Vector2>
            {
                new(0f, 0.012f), new(0.048f, 0.012f), new(0.0505f, 0.1f), new(0f, 0.1f),
            });
            var wr = water.GetComponent<MeshRenderer>();
            wr.sharedMaterial = Transparent("GlassWaterSurface", new Color(0.55f, 0.78f, 0.92f, 0.55f), 0.98f);
            wr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Reading glasses (about 13 cm wide): +x his right, +y up, +z away from his face; the lenses at the origin.</summary>
        public static GameObject Glasses(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var frame = Opaque("GlassesFrame", new Color(0.12f, 0.1f, 0.09f), 0.6f);
            var lens = Transparent("GlassesLens", new Color(0.8f, 0.88f, 0.92f, 0.18f), 0.95f);
            var rimMesh = Ring("GlassesRim", 0.022f, 0.0025f, 0.003f);
            foreach (var x in new[] { -0.032f, 0.032f })
            {
                var rim = new GameObject("Rim", typeof(MeshFilter), typeof(MeshRenderer));
                rim.transform.SetParent(go.transform, false);
                rim.transform.localPosition = new Vector3(x, 0f, 0f);
                rim.GetComponent<MeshFilter>().sharedMesh = rimMesh;
                rim.GetComponent<MeshRenderer>().sharedMaterial = frame;
                var glass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                glass.name = "Lens";
                Object.DestroyImmediate(glass.GetComponent<Collider>());
                glass.transform.SetParent(rim.transform, false);
                glass.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                glass.transform.localScale = new Vector3(0.042f, 0.0006f, 0.042f);
                var gr = glass.GetComponent<Renderer>();
                gr.sharedMaterial = lens;
                gr.shadowCastingMode = ShadowCastingMode.Off;
            }
            Bar("Bridge", go.transform, new Vector3(0f, 0.006f, 0f), new Vector3(0.02f, 0.003f, 0.003f), frame);
            foreach (var x in new[] { -0.055f, 0.055f })
                Bar("Temple", go.transform, new Vector3(x, 0.004f, -0.055f), new Vector3(0.003f, 0.003f, 0.11f), frame);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -0.03f);
            box.size = new Vector3(0.13f, 0.05f, 0.08f);
            return go;
        }

        /// <summary>
        /// The eyes and mouth anchors as children of <paramref name="head"/> (in the scene), from his prefab in its bind
        /// pose: the face looks along cross(left-to-right shoulder, up). The anchor's forward points out of his face.
        /// </summary>
        public static (Transform eyes, Transform mouth) FaceAnchors(GameObject prefab, Transform head)
        {
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var a = probe.GetComponentInChildren<Animator>();
                var h = a.GetBoneTransform(HumanBodyBones.Head);
                var l = a.GetBoneTransform(HumanBodyBones.LeftShoulder) ?? a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var r = a.GetBoneTransform(HumanBodyBones.RightShoulder) ?? a.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var right = (r.position - l.position).normalized;
                var face = Vector3.Cross(right, Vector3.up).normalized;
                var faceRot = Quaternion.LookRotation(face, Vector3.up);
                Transform Make(string name, Vector3 world)
                {
                    var t = new GameObject(name).transform;
                    t.SetParent(head, false);
                    t.localPosition = h.InverseTransformPoint(world);
                    t.localRotation = Quaternion.Inverse(h.rotation) * faceRot;
                    return t;
                }
                var eyes = Make("Eyes Anchor (glasses)", h.position + Vector3.up * 0.095f + face * 0.105f);
                var mouth = Make("Mouth Anchor (cup)", h.position + Vector3.up * 0.025f + face * 0.115f);
                Debug.Log($"[BedsideActions] face anchors on {head.name}: face {face}, eyes {eyes.localPosition}, mouth {mouth.localPosition}.");
                return (eyes, mouth);
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        /// <summary>IK Pass on the base layer of the controller (needed for OnAnimatorIK).</summary>
        public static void EnableIkPass(Animator animator)
        {
            var controller = animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
            if (controller == null)
            {
                Debug.LogWarning("[BedsideActions] no AnimatorController: the cup cannot reach his mouth.");
                return;
            }
            var layers = controller.layers;
            if (layers.Length == 0 || layers[0].iKPass)
                return;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        // ---- meshes and materials ----

        private static Mesh Lathe(string name, List<Vector2> profile)
        {
            // every profile edge its own strip, so the corners (rim, bottom) stay sharp
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var e = 0; e < profile.Count - 1; e++)
            {
                var start = vertices.Count;
                for (var s = 0; s <= Segments; s++)
                {
                    var angle = s * Mathf.PI * 2f / Segments;
                    var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    vertices.Add(dir * profile[e].x + Vector3.up * profile[e].y);
                    vertices.Add(dir * profile[e + 1].x + Vector3.up * profile[e + 1].y);
                }
                for (var s = 0; s < Segments; s++)
                {
                    var i = start + s * 2;
                    triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 }); // outward (Unity: clockwise = front)
                }
            }
            return Save(name, vertices, triangles);
        }

        private static Mesh Ring(string name, float radius, float width, float depth)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var inner = radius - width / 2f;
            var outer = radius + width / 2f;
            var corners = new[] { (outer, -depth / 2f), (outer, depth / 2f), (inner, depth / 2f), (inner, -depth / 2f), (outer, -depth / 2f) };
            for (var c = 0; c < 4; c++)
            {
                var start = vertices.Count;
                for (var s = 0; s <= Segments; s++)
                {
                    var angle = s * Mathf.PI * 2f / Segments;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    vertices.Add(dir * corners[c].Item1 + Vector3.forward * corners[c].Item2);
                    vertices.Add(dir * corners[c + 1].Item1 + Vector3.forward * corners[c + 1].Item2);
                }
                for (var s = 0; s < Segments; s++)
                {
                    var i = start + s * 2;
                    triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                }
            }
            return Save(name, vertices, triangles);
        }

        private static Mesh Save(string name, List<Vector3> vertices, List<int> triangles)
        {
            EnsureFolder();
            var path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var created = mesh == null;
            if (created)
                mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created)
                AssetDatabase.CreateAsset(mesh, path);
            else
                EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material Transparent(string name, Color color, float smoothness)
        {
            var m = MaterialAsset(name);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Opaque(string name, Color color, float smoothness)
        {
            var m = MaterialAsset(name);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MaterialAsset(string name)
        {
            EnsureFolder();
            var path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
                return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void Bar(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = position;
            bar.transform.localScale = size;
            bar.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder))
                return;
            AssetDatabase.CreateFolder("Assets/Hospital/Art", "BedsideActions");
        }
    }
}
