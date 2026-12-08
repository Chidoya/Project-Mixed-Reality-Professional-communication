using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Characters
{
    /// <summary>
    /// Says which <see cref="CharacterVariation"/> a character instance wears, and remembers how it looked before (scale,
    /// hips scale, materials, the parts the variation switched off), so applying another variation or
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

        public string VariationId => _variationId;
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

        internal void Capture(Vector3 baseScale, Transform weightBone, int alongAxis)
        {
            _captured = true;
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
