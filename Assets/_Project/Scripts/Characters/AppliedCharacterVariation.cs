using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Characters
{
    /// <summary>
    /// Says which <see cref="CharacterVariation"/> a character instance wears, and remembers how it looked before (scale,
    /// hips scale, materials, the parts the variation switched off, the blend shape weights it set), so applying another variation or
    /// <see cref="CharacterVariationApplier.Restore"/> starts from the base prefab again. Added by the applier; it has no
    /// Update: a variation costs nothing per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class AppliedCharacterVariation : MonoBehaviour
    {
        [Serializable]
        internal class RendererMaterials
        {
            public Renderer Renderer;
            public Material[] Materials;
        }

        [Serializable]
        internal class BlendShapeBase
        {
            public SkinnedMeshRenderer Renderer;
            public int Index;
            public float Weight;
        }

        [SerializeField] private string _variationId;
        [SerializeField] private CharacterVariation _variation;

        [Header("Before the variation (filled once by the applier)")]
        [SerializeField] private bool _captured;
        [SerializeField] private Vector3 _baseScale = Vector3.one;
        [SerializeField] private Transform _weightBone;
        [SerializeField] private Vector3 _weightBoneBaseScale = Vector3.one;
        [Tooltip("The local axis of the weight bone (hips) along the spine: 0 = x, 1 = y, 2 = z. Weight scales the other two.")]
        [SerializeField] private int _weightBoneAlongAxis = 1;
        [SerializeField] private List<RendererMaterials> _originalMaterials = new List<RendererMaterials>();
        [SerializeField] private List<GameObject> _hiddenObjects = new List<GameObject>();
        [Tooltip("The model has the blend shapes Body_Heavy and Body_Thin: the weight uses them, the hips keep their scale.")]
        [SerializeField] private bool _usesBodyShapes;
        [SerializeField] private List<BlendShapeBase> _blendShapeBases = new List<BlendShapeBase>();

        public string VariationId => _variationId;

        /// <summary>The weight of this character is made with the Body_Heavy and Body_Thin blend shapes (a generated model).</summary>
        public bool UsesBodyShapes => _usesBodyShapes;
        public CharacterVariation Variation => _variation;
        public Transform WeightBone => _weightBone;

        /// <summary>The root scale of the base prefab (the variation's height multiplies it).</summary>
        public Vector3 BaseScale => _baseScale;

        /// <summary>The objects this variation switched off.</summary>
        public IReadOnlyList<GameObject> HiddenObjects => _hiddenObjects;

        internal bool Captured => _captured;
        internal Vector3 WeightBoneBaseScale => _weightBoneBaseScale;
        internal int WeightBoneAlongAxis => _weightBoneAlongAxis;
        internal List<RendererMaterials> OriginalMaterials => _originalMaterials;
        internal List<GameObject> HiddenObjectsList => _hiddenObjects;
        internal List<BlendShapeBase> BlendShapeBases => _blendShapeBases;

        internal void Capture(Vector3 baseScale, Transform weightBone, int alongAxis, bool usesBodyShapes)
        {
            _captured = true;
            _usesBodyShapes = usesBodyShapes;
            _blendShapeBases.Clear();
            _baseScale = baseScale;
            _weightBone = weightBone;
            _weightBoneBaseScale = weightBone != null ? weightBone.localScale : Vector3.one;
            _weightBoneAlongAxis = alongAxis;
            _originalMaterials.Clear();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                _originalMaterials.Add(new RendererMaterials { Renderer = renderer, Materials = renderer.sharedMaterials });
        }

        internal void SetVariation(CharacterVariation variation)
        {
            _variation = variation;
            _variationId = variation != null ? variation.Id : null;
        }
    }
}
