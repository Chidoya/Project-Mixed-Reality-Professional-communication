using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Characters
{
    /// <summary>
    /// Applies a <see cref="CharacterVariation"/> to one character instance (never to a prefab asset), in the editor
    /// (builders) and in Play mode:
    /// <list type="bullet">
    /// <item>parts: child objects named in Hidden Parts are switched off;</item>
    /// <item>colours: every material whose slot (the end of its name after the last underscore) has a colour in the
    /// variation is replaced by a copy with that base colour. In the editor the copies are material assets
    /// (<see cref="EditModeMaterials"/>, set by the editor setup: one per variation and slot, reused); in Play mode one
    /// cached copy per source material and colour;</item>
    /// <item>height: a uniform scale of the root; weight: a scale of the hips bone across the spine (so it works for a
    /// standing and a lying character; objects on the bones, like Mr. X's bandage, scale along). On a generated model
    /// (blender-variation-assets) with the blend shapes Body_Heavy and Body_Thin the weight sets those instead
    /// (<see cref="BodyShapeWeights"/>) and the hips keep their scale;</item>
    /// <item>blend shapes: the variation's named weights (Hair_Short, Hair_Full...) on every skinned mesh that has them.</item>
    /// </list>
    /// <see cref="Apply"/> scales around the root (the feet of a standing character).
    /// <see cref="ApplyAroundPivot"/> keeps another point in place, e.g. <see cref="LyingContactPivot"/>: the lowest point
    /// under the hips of a lying patient stays on the mattress. Applying again (also another variation) starts from the
    /// base look, which <see cref="AppliedCharacterVariation"/> remembers. Nothing runs per frame.
    /// </summary>
    public static class CharacterVariationApplier
    {
        /// <summary>Gives the material to use for a slot colour (the editor: a material asset).</summary>
        public delegate Material MaterialSource(Material original, string slot, Color color, CharacterVariation variation);

        /// <summary>
        /// Used outside Play mode when no material source is passed, so builders never save scene-embedded material
        /// copies. Set by the editor setup (CharacterVariationsSetup) when the editor loads.
        /// </summary>
        public static MaterialSource EditModeMaterials { get; set; }

        private static readonly Dictionary<(Material, Color), Material> RuntimeMaterials = new Dictionary<(Material, Color), Material>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static Mesh _bakeBuffer;
        private static readonly List<Vector3> VertexBuffer = new List<Vector3>();

        /// <summary>The slot of a material: the part of its name after the last underscore ("NurseSurgical_Top": Top).</summary>
        public static string SlotOf(Material material)
        {
            if (material == null)
                return null;
            var name = material.name;
            var instance = name.IndexOf(" (", StringComparison.Ordinal);
            if (instance >= 0)
                name = name.Substring(0, instance);
            var underscore = name.LastIndexOf('_');
            return underscore >= 0 ? name.Substring(underscore + 1) : name;
        }

        /// <summary>Applies the variation, scaling around the root. Returns the record on the character.</summary>
        public static AppliedCharacterVariation Apply(GameObject character, CharacterVariation variation, MaterialSource materials = null)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (variation == null)
                throw new ArgumentNullException(nameof(variation));

            var applied = character.GetComponent<AppliedCharacterVariation>();
            if (applied == null)
                applied = character.AddComponent<AppliedCharacterVariation>();
            if (applied.Captured)
                RestoreBase(applied);
            else
                Capture(applied);

            HideParts(applied, variation);
            Recolor(applied, variation, materials ?? (Application.isPlaying ? null : EditModeMaterials));
            Reshape(applied, variation);
            applied.SetVariation(variation);
            return applied;
        }

        /// <summary>
        /// Applies the variation and moves the character so the point that <paramref name="pivot"/> measures stays where
        /// it was (measured before and after, so height and weight both count).
        /// </summary>
        public static AppliedCharacterVariation ApplyAroundPivot(GameObject character, CharacterVariation variation,
            Func<GameObject, Vector3> pivot, MaterialSource materials = null)
        {
            if (pivot == null)
                return Apply(character, variation, materials);
            var before = pivot(character);
            var applied = Apply(character, variation, materials);
            var after = pivot(character);
            character.transform.position += before - after;
            return applied;
        }

        /// <summary>Puts the character back to its base look (the record stays, without a variation).</summary>
        public static void Restore(GameObject character)
        {
            var applied = character != null ? character.GetComponent<AppliedCharacterVariation>() : null;
            if (applied == null || !applied.Captured)
                return;
            RestoreBase(applied);
            applied.SetVariation(null);
        }

        // ---- Pivots --------------------------------------------------------------------------------------------------

        /// <summary>The root: the feet of a standing character.</summary>
        public static Vector3 FeetPivot(GameObject character) => character.transform.position;

        /// <summary>The hips bone (a sitting character), or the root without a humanoid animator.</summary>
        public static Vector3 HipsPivot(GameObject character)
        {
            var hips = Hips(character);
            return hips != null ? hips.position : character.transform.position;
        }

        /// <summary>
        /// A lying character: under the hips bone, at the height of the lowest point of the skinned meshes (where the
        /// body rests on the mattress), in the current pose.
        /// </summary>
        public static Vector3 LyingContactPivot(GameObject character)
        {
            var hips = HipsPivot(character);
            return new Vector3(hips.x, LowestPoint(character), hips.z);
        }

        /// <summary>The lowest y of every active skinned mesh in its current pose (world space).</summary>
        public static float LowestPoint(GameObject character)
        {
            if (_bakeBuffer == null)
                _bakeBuffer = new Mesh { name = "Character Variation Bake", hideFlags = HideFlags.HideAndDontSave };
            var min = float.MaxValue;
            foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.sharedMesh == null)
                    continue;
                skin.BakeMesh(_bakeBuffer, true);
                _bakeBuffer.GetVertices(VertexBuffer);
                var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                foreach (var v in VertexBuffer)
                    min = Mathf.Min(min, matrix.MultiplyPoint3x4(v).y);
            }
            return min == float.MaxValue ? character.transform.position.y : min;
        }

        // ---- Steps ---------------------------------------------------------------------------------------------------

        private static void Capture(AppliedCharacterVariation applied)
        {
            var hips = Hips(applied.gameObject);
            applied.Capture(applied.transform.localScale, hips, AlongAxis(applied.gameObject, hips), HasBodyShapes(applied.gameObject));
        }

        private static void RestoreBase(AppliedCharacterVariation applied)
        {
            applied.transform.localScale = applied.BaseScale;
            if (applied.WeightBone != null)
                applied.WeightBone.localScale = applied.WeightBoneBaseScale;
            foreach (var entry in applied.BlendShapeBases)
                if (entry.Renderer != null && entry.Renderer.sharedMesh != null && entry.Index < entry.Renderer.sharedMesh.blendShapeCount)
                    entry.Renderer.SetBlendShapeWeight(entry.Index, entry.Weight);
            applied.BlendShapeBases.Clear();
            foreach (var entry in applied.OriginalMaterials)
                if (entry.Renderer != null)
                    entry.Renderer.sharedMaterials = entry.Materials;
            foreach (var hidden in applied.HiddenObjectsList)
                if (hidden != null)
                    hidden.SetActive(true);
            applied.HiddenObjectsList.Clear();
        }

        private static void HideParts(AppliedCharacterVariation applied, CharacterVariation variation)
        {
            if (variation.HiddenParts.Length == 0)
                return;
            var found = new HashSet<string>();
            foreach (var t in applied.GetComponentsInChildren<Transform>(true))
            {
                if (t == applied.transform || !variation.Hides(t.name))
                    continue;
                found.Add(t.name);
                if (!t.gameObject.activeSelf)
                    continue;
                t.gameObject.SetActive(false);
                applied.HiddenObjectsList.Add(t.gameObject);
            }
            foreach (var part in variation.HiddenParts)
                if (!found.Contains(part))
                    Debug.LogWarning($"[CharacterVariation] {variation.Id}: no part '{part}' on {applied.name}.", applied);
        }

        private static void Recolor(AppliedCharacterVariation applied, CharacterVariation variation, MaterialSource source)
        {
            if (variation.Colors.Length == 0)
                return;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in applied.OriginalMaterials)
            {
                if (entry.Renderer == null || entry.Materials == null)
                    continue;
                Material[] changed = null;
                for (var i = 0; i < entry.Materials.Length; i++)
                {
                    var original = entry.Materials[i];
                    var slot = SlotOf(original);
                    if (slot == null || !variation.TryGetColor(slot, out var color))
                        continue;
                    used.Add(slot);
                    changed ??= (Material[])entry.Materials.Clone();
                    changed[i] = source != null ? source(original, slot, color, variation) : RuntimeMaterial(original, color);
                }
                if (changed != null)
                    entry.Renderer.sharedMaterials = changed;
            }
            foreach (var color in variation.Colors)
                if (!used.Contains(color.Slot))
                    Debug.LogWarning($"[CharacterVariation] {variation.Id}: no material slot '{color.Slot}' on {applied.name}.", applied);
        }

        private static void Reshape(AppliedCharacterVariation applied, CharacterVariation variation)
        {
            applied.transform.localScale = applied.BaseScale * variation.HeightScale;
            var shapes = new List<BlendShapeWeight>(variation.BlendShapes);
            if (applied.UsesBodyShapes)
            {
                // A generated model: the weight is a body shape, the hips keep their scale (blend-shapes-weight design).
                BodyShapeWeights(variation.Weight, out var heavy, out var thin);
                if (!Lists(shapes, BodyHeavyShape) && !Lists(shapes, BodyThinShape))
                {
                    shapes.Add(new BlendShapeWeight(BodyHeavyShape, heavy));
                    shapes.Add(new BlendShapeWeight(BodyThinShape, thin));
                }
            }
            else if (applied.WeightBone != null)
            {
                var w = variation.Weight;
                var factor = new Vector3(w, w, w);
                factor[Mathf.Clamp(applied.WeightBoneAlongAxis, 0, 2)] = 1f;
                applied.WeightBone.localScale = Vector3.Scale(applied.WeightBoneBaseScale, factor);
            }
            SetBlendShapes(applied, variation, shapes);
        }

        // ---- Blend shapes (generated models) -----------------------------------------------------------------------

        public const string BodyHeavyShape = "Body_Heavy";
        public const string BodyThinShape = "Body_Thin";
        public const string HairShortShape = "Hair_Short";
        public const string HairFullShape = "Hair_Full";

        /// <summary>The character has the body blend shapes of a generated model (Body_Heavy and Body_Thin).</summary>
        public static bool HasBodyShapes(GameObject character)
        {
            foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                if (mesh != null && mesh.GetBlendShapeIndex(BodyHeavyShape) >= 0 && mesh.GetBlendShapeIndex(BodyThinShape) >= 0)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// The body shape weights (0 to 100) for a variation weight: 1 = none, the maximum weight (1.2) = Body_Heavy 100,
        /// the minimum (0.85) = Body_Thin 100, linear in between.
        /// </summary>
        public static void BodyShapeWeights(float weight, out float heavy, out float thin)
        {
            weight = Mathf.Clamp(weight, CharacterVariation.MinWeight, CharacterVariation.MaxWeight);
            heavy = weight > 1f ? (weight - 1f) / (CharacterVariation.MaxWeight - 1f) * 100f : 0f;
            thin = weight < 1f ? (1f - weight) / (1f - CharacterVariation.MinWeight) * 100f : 0f;
        }

        private static bool Lists(List<BlendShapeWeight> shapes, string name)
        {
            foreach (var s in shapes)
                if (string.Equals(s.Shape, name, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static void SetBlendShapes(AppliedCharacterVariation applied, CharacterVariation variation, List<BlendShapeWeight> shapes)
        {
            if (shapes.Count == 0)
                return;
            var skins = applied.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var shape in shapes)
            {
                var found = false;
                foreach (var skin in skins)
                {
                    var index = skin.sharedMesh != null ? skin.sharedMesh.GetBlendShapeIndex(shape.Shape) : -1;
                    if (index < 0)
                        continue;
                    found = true;
                    applied.BlendShapeBases.Add(new AppliedCharacterVariation.BlendShapeBase
                    {
                        Renderer = skin, Index = index, Weight = skin.GetBlendShapeWeight(index),
                    });
                    skin.SetBlendShapeWeight(index, Mathf.Clamp(shape.Weight, 0f, 100f));
                }
                if (!found)
                    Debug.LogWarning($"[CharacterVariation] {variation.Id}: no blend shape '{shape.Shape}' on {applied.name}.", applied);
            }
        }

        private static Material RuntimeMaterial(Material original, Color color)
        {
            if (original == null)
                return null;
            if (RuntimeMaterials.TryGetValue((original, color), out var material) && material != null)
                return material;
            material = new Material(original) { name = $"{original.name} (variation)" };
            SetBaseColor(material, color);
            RuntimeMaterials[(original, color)] = material;
            return material;
        }

        /// <summary>Sets the base colour of a URP Lit material (and the legacy _Color, as Liam's materials have it).</summary>
        public static void SetBaseColor(Material material, Color color)
        {
            if (material.HasProperty(BaseColorId))
                material.SetColor(BaseColorId, color);
            if (material.HasProperty(ColorId))
                material.SetColor(ColorId, color);
        }

        private static Transform Hips(GameObject character)
        {
            var animator = character.GetComponent<Animator>();
            if (animator == null)
                animator = character.GetComponentInChildren<Animator>(true);
            return animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        }

        /// <summary>The local axis of the hips that points along the spine (to the Spine bone).</summary>
        private static int AlongAxis(GameObject character, Transform hips)
        {
            if (hips == null)
                return 1;
            var animator = character.GetComponent<Animator>() ?? character.GetComponentInChildren<Animator>(true);
            var spine = animator != null ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            var direction = spine != null ? spine.localPosition : Vector3.up;
            var abs = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
            return abs.x >= abs.y && abs.x >= abs.z ? 0 : abs.y >= abs.z ? 1 : 2;
        }
    }
}
