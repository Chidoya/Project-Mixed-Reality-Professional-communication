using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// Something a character must not go into (blender-variation-assets, reused by prototype1-asset-tests):
    /// <list type="bullet">
    /// <item><b>Support</b>: a horizontal surface it rests on (floor, seat, mattress). A vertex above its footprint (x and z
    /// inside the footprint box) and lower than the surface, by at most <see cref="MaxDepth"/>, is too low by that much.</item>
    /// <item><b>Solid</b>: a box (in the frame of a transform, or world aligned). A vertex inside it is in by the distance to
    /// the nearest face of the box.</item>
    /// </list>
    /// </summary>
    public sealed class ClipObstacle
    {
        public enum Kind
        {
            Support,
            Solid,
        }

        public string Name;
        public Kind Type;
        /// <summary>World to the obstacle's frame (identity: world aligned).</summary>
        public Matrix4x4 WorldToLocal = Matrix4x4.identity;
        /// <summary>Solid: the box in the frame. Support: the footprint (only x and z count).</summary>
        public Bounds Box;
        /// <summary>Support: the world height of the surface.</summary>
        public float Height;
        /// <summary>Support: vertices deeper than this under the surface are under the furniture, not in it.</summary>
        public float MaxDepth = float.PositiveInfinity;
        public bool Infinite;

        /// <summary>A floor: everything above or below it counts, at any depth.</summary>
        public static ClipObstacle Floor(float height, string name = "floor") =>
            new ClipObstacle { Name = name, Type = Kind.Support, Height = height, Infinite = true };

        /// <summary>A surface at a world height over a world-aligned footprint (e.g. the renderer bounds of a seat).</summary>
        public static ClipObstacle Support(string name, float height, Bounds footprint, float maxDepth) =>
            new ClipObstacle { Name = name, Type = Kind.Support, Height = height, Box = footprint, MaxDepth = maxDepth };

        /// <summary>A surface at a world height over a footprint in the frame of a transform (a turned bed or chair).</summary>
        public static ClipObstacle Support(string name, float height, Transform frame, Bounds localFootprint, float maxDepth) =>
            new ClipObstacle
            {
                Name = name, Type = Kind.Support, Height = height, Box = localFootprint, MaxDepth = maxDepth,
                WorldToLocal = frame.worldToLocalMatrix,
            };

        public static ClipObstacle Solid(string name, Bounds worldBox) =>
            new ClipObstacle { Name = name, Type = Kind.Solid, Box = worldBox };

        public static ClipObstacle Solid(string name, Transform frame, Bounds localBox) =>
            new ClipObstacle { Name = name, Type = Kind.Solid, Box = localBox, WorldToLocal = frame.worldToLocalMatrix };

        /// <summary>A collider as a solid: a BoxCollider as its turned box, any other collider as its world bounds.</summary>
        public static ClipObstacle FromCollider(Collider collider)
        {
            if (collider is BoxCollider box)
                return Solid(collider.name, collider.transform, new Bounds(box.center, box.size));
            return Solid(collider.name, collider.bounds);
        }

        /// <summary>
        /// The solid parts of a piece of furniture above a height (a backrest, armrests, a headboard and a footboard):
        /// the vertices of its meshes above <paramref name="height"/>, grouped into connected clusters (a grid of
        /// <paramref name="cell"/>), each cluster a box in the frame of <paramref name="furniture"/>. The space between the
        /// parts (where a body sits or lies) is not solid.
        /// </summary>
        public static List<ClipObstacle> PartsAbove(GameObject furniture, float height, string name, float cell = 0.04f, int minVertices = 4)
        {
            var frame = furniture.transform;
            var toLocal = frame.worldToLocalMatrix;
            var points = new List<Vector3>();
            foreach (var filter in furniture.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                    continue;
                var toWorld = filter.transform.localToWorldMatrix;
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var world = toWorld.MultiplyPoint3x4(v);
                    if (world.y > height)
                        points.Add(toLocal.MultiplyPoint3x4(world));
                }
            }
            // The grid in world size: the frame may be scaled.
            var scale = frame.lossyScale;
            var localCell = new Vector3(cell / Mathf.Max(1e-4f, Mathf.Abs(scale.x)), cell / Mathf.Max(1e-4f, Mathf.Abs(scale.y)), cell / Mathf.Max(1e-4f, Mathf.Abs(scale.z)));
            var cells = new Dictionary<Vector3Int, List<Vector3>>();
            foreach (var p in points)
            {
                var key = new Vector3Int(Mathf.FloorToInt(p.x / localCell.x), Mathf.FloorToInt(p.y / localCell.y), Mathf.FloorToInt(p.z / localCell.z));
                if (!cells.TryGetValue(key, out var list))
                    cells[key] = list = new List<Vector3>();
                list.Add(p);
            }
            var result = new List<ClipObstacle>();
            var seen = new HashSet<Vector3Int>();
            foreach (var start in cells.Keys)
            {
                if (!seen.Add(start))
                    continue;
                var stack = new Stack<Vector3Int>();
                stack.Push(start);
                var members = new List<Vector3>();
                while (stack.Count > 0)
                {
                    var c = stack.Pop();
                    members.AddRange(cells[c]);
                    for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                    for (var dz = -1; dz <= 1; dz++)
                    {
                        var n = new Vector3Int(c.x + dx, c.y + dy, c.z + dz);
                        if (cells.ContainsKey(n) && seen.Add(n))
                            stack.Push(n);
                    }
                }
                if (members.Count < minVertices)
                    continue;
                var bounds = new Bounds(members[0], Vector3.zero);
                foreach (var m in members)
                    bounds.Encapsulate(m);
                result.Add(Solid($"{name} part {result.Count + 1}", frame, bounds));
            }
            return result;
        }

        /// <summary>How deep a world point is in this obstacle (0 or less: not in it).</summary>
        public float Depth(Vector3 world)
        {
            if (Type == Kind.Support)
            {
                if (!Infinite)
                {
                    var local = WorldToLocal.MultiplyPoint3x4(world);
                    if (local.x < Box.min.x || local.x > Box.max.x || local.z < Box.min.z || local.z > Box.max.z)
                        return 0f;
                }
                var depth = Height - world.y;
                return depth > MaxDepth ? 0f : depth;
            }
            var p = WorldToLocal.MultiplyPoint3x4(world);
            var min = Box.min;
            var max = Box.max;
            if (p.x <= min.x || p.x >= max.x || p.y <= min.y || p.y >= max.y || p.z <= min.z || p.z >= max.z)
                return 0f;
            // Distance to the nearest face, measured in world units (the frame may be scaled).
            var nearest = Mathf.Min(Mathf.Min(p.x - min.x, max.x - p.x) * AxisScale(0), Mathf.Min(p.y - min.y, max.y - p.y) * AxisScale(1));
            return Mathf.Min(nearest, Mathf.Min(p.z - min.z, max.z - p.z) * AxisScale(2));
        }

        private float AxisScale(int axis)
        {
            var inverse = WorldToLocal.inverse;
            return ((Vector3)inverse.GetColumn(axis)).magnitude;
        }
    }

    /// <summary>The result of <see cref="CharacterClipping.Check"/>.</summary>
    public sealed class ClipResult
    {
        public float Tolerance;
        public int VerticesChecked;
        /// <summary>Vertices deeper than the tolerance, over all obstacles.</summary>
        public int VerticesOver;
        public float WorstDepth;
        public string WorstObstacle = "none";
        public Vector3 WorstPoint;
        /// <summary>Per obstacle: vertices over the tolerance and the deepest one.</summary>
        public readonly Dictionary<string, (int Count, float Depth)> PerObstacle = new Dictionary<string, (int, float)>();

        public bool Passed => VerticesOver == 0;

        public string Summary()
        {
            var text = new StringBuilder();
            text.Append(Passed ? "no clipping" : $"{VerticesOver} vertices clip");
            text.Append($" (deepest {WorstDepth * 1000f:0} mm into {WorstObstacle}, tolerance {Tolerance * 1000f:0} mm, {VerticesChecked} vertices)");
            foreach (var pair in PerObstacle.Where(p => p.Value.Count > 0))
                text.Append($"; {pair.Key}: {pair.Value.Count} vertices, {pair.Value.Depth * 1000f:0} mm");
            return text.ToString();
        }
    }

    /// <summary>
    /// Clipping check for characters (blender-variation-assets; prototype1-asset-tests reuses it): bakes every active
    /// skinned mesh of the character in its current pose (and its active static meshes, e.g. a bandage), in world space,
    /// and measures how deep each vertex is in each obstacle (<see cref="ClipObstacle"/>: under a floor, seat or mattress,
    /// or inside a solid box). A vertex deeper than the tolerance (default 2 cm) fails. Works in edit mode (a sampled pose)
    /// and in Play mode (the Animator's pose of this frame).
    /// <code>
    /// var result = CharacterClipping.Check(patient, new[] { ClipObstacle.Floor(0f), ClipObstacle.Support("mattress", y, bedBounds, 0.3f) });
    /// if (!result.Passed) Debug.Log(result.Summary());
    /// </code>
    /// </summary>
    public static class CharacterClipping
    {
        public const float DefaultTolerance = 0.02f;

        private static Mesh _bake;
        private static readonly List<Vector3> Vertices = new List<Vector3>();

        public static ClipResult Check(GameObject character, IEnumerable<ClipObstacle> obstacles, float tolerance = DefaultTolerance)
        {
            var list = obstacles.ToList();
            var result = new ClipResult { Tolerance = tolerance };
            foreach (var o in list)
                result.PerObstacle[o.Name] = (0, 0f);
            foreach (var point in WorldVertices(character))
            {
                result.VerticesChecked++;
                var over = false;
                foreach (var o in list)
                {
                    var depth = o.Depth(point);
                    if (depth <= tolerance)
                        continue;
                    over = true;
                    var (count, deepest) = result.PerObstacle[o.Name];
                    result.PerObstacle[o.Name] = (count + 1, Mathf.Max(deepest, depth));
                    if (depth > result.WorstDepth)
                    {
                        result.WorstDepth = depth;
                        result.WorstObstacle = o.Name;
                        result.WorstPoint = point;
                    }
                }
                if (over)
                    result.VerticesOver++;
            }
            return result;
        }

        /// <summary>Every vertex of the character's active meshes in the current pose, in world space.</summary>
        public static List<Vector3> WorldVertices(GameObject character)
        {
            if (_bake == null)
                _bake = new Mesh { name = "Character Clipping Bake", hideFlags = HideFlags.HideAndDontSave };
            var points = new List<Vector3>();
            foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.sharedMesh == null || !skin.enabled)
                    continue;
                skin.BakeMesh(_bake, true);
                _bake.GetVertices(Vertices);
                var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                foreach (var v in Vertices)
                    points.Add(matrix.MultiplyPoint3x4(v));
            }
            foreach (var filter in character.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled)
                    continue;
                filter.sharedMesh.GetVertices(Vertices);
                var matrix = filter.transform.localToWorldMatrix;
                foreach (var v in Vertices)
                    points.Add(matrix.MultiplyPoint3x4(v));
            }
            return points;
        }

        /// <summary>The lowest world y of the character's vertices whose x and z lie inside a footprint (world aligned).</summary>
        public static float LowestOver(GameObject character, Bounds footprint)
        {
            var min = float.PositiveInfinity;
            foreach (var p in WorldVertices(character))
                if (p.x > footprint.min.x && p.x < footprint.max.x && p.z > footprint.min.z && p.z < footprint.max.z)
                    min = Mathf.Min(min, p.y);
            return min;
        }

        /// <summary>The world bounds of every renderer under an object.</summary>
        public static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            return bounds;
        }

        internal static void Release()
        {
            if (_bake != null)
                Object.DestroyImmediate(_bake);
            _bake = null;
        }
    }
}
