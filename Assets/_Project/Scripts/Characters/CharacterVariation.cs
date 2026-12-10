using System;
using UnityEngine;

namespace ProCommVR.Characters
{
    public enum CharacterCategory
    {
        Patient,
        Staff,
        Visitor,
    }

    public enum CharacterAgeGroup
    {
        Child,
        Young,
        Adult,
        Older,
    }

    public enum CharacterGender
    {
        Female,
        Male,
        Other,
    }

    /// <summary>The poses a variation may be used in (more than one allowed).</summary>
    [Flags]
    public enum CharacterPoses
    {
        None = 0,
        Standing = 1,
        Sitting = 2,
        Lying = 4,
    }

    /// <summary>
    /// A colour for one material slot. The slot is the end of the material's name after the last underscore:
    /// "Top" matches Liam's "Nurse_Male_White_Top" and the new nurse's "NurseSurgical_Top".
    /// </summary>
    [Serializable]
    public struct SlotColor
    {
        [Tooltip("The end of the material name, e.g. Top, Bottom, Hair, Skin, Shoes, Hat, Gown, Cap.")]
        public string Slot;

        [Tooltip("The new base colour. Textured slots (the new nurse) multiply the texture with it.")]
        public Color Color;

        public SlotColor(string slot, Color color)
        {
            Slot = slot;
            Color = color;
        }
    }

    /// <summary>
    /// A blend shape weight (0 to 100) by name, set on every skinned mesh of the character that has the shape. The
    /// generated models (Tools/Blender/character_variants.py) have Body_Heavy, Body_Thin, Hair_Short and Hair_Full.
    /// </summary>
    [Serializable]
    public struct BlendShapeWeight
    {
        [Tooltip("The blend shape name, e.g. Hair_Short, Hair_Full, Body_Heavy, Body_Thin.")]
        public string Shape;

        [Range(0f, 100f)] public float Weight;

        public BlendShapeWeight(string shape, float weight)
        {
            Shape = shape;
            Weight = weight;
        }
    }

    /// <summary>
    /// How one character looks: a base prefab (one of Liam's characters or the new surgical nurse) plus colours per
    /// material slot, parts to hide, a height and a weight. Data only: <see cref="CharacterVariationApplier"/> applies it
    /// to an instance (never to the prefab). Make a new one with Create > ProCommVR > Characters > Character Variation and
    /// add it to the catalog (Assets/_Project/Settings/Characters/CharacterVariations.asset).
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Characters/Character Variation", fileName = "NewCharacterVariation")]
    public class CharacterVariation : ScriptableObject
    {
        public const float MinHeightScale = 0.9f;
        public const float MaxHeightScale = 1.1f;
        public const float MinWeight = 0.85f;
        public const float MaxWeight = 1.2f;

        [Tooltip("Unique id, used by the catalog, the shift data and the tests (e.g. MrX_51).")]
        [SerializeField] private string _id;

        [Tooltip("For designers: who this is and why it looks like this.")]
        [SerializeField, TextArea(2, 5)] private string _notes;

        [Tooltip("The character prefab this variation changes (Assets/Character/... or Assets/_Project/Prefabs/Characters/...).")]
        [SerializeField] private GameObject _basePrefab;

        [SerializeField] private CharacterCategory _category = CharacterCategory.Staff;
        [SerializeField] private CharacterAgeGroup _ageGroup = CharacterAgeGroup.Adult;
        [SerializeField] private CharacterGender _gender = CharacterGender.Female;

        [Tooltip("Uniform scale of the whole character (1 = the base prefab's height).")]
        [SerializeField, Range(MinHeightScale, MaxHeightScale)] private float _heightScale = 1f;

        [Tooltip("Width and depth of the body (1 = the base prefab). On a generated model with the blend shapes Body_Heavy " +
                 "and Body_Thin it sets those (above 1 heavier, below 1 thinner); on other models it scales the hips bone " +
                 "across the spine.")]
        [SerializeField, Range(MinWeight, MaxWeight)] private float _weight = 1f;

        [Tooltip("Blend shape weights by name (0 to 100), e.g. Hair_Short or Hair_Full on a generated model. A Body_Heavy " +
                 "or Body_Thin listed here wins over the weight.")]
        [SerializeField] private BlendShapeWeight[] _blendShapes = Array.Empty<BlendShapeWeight>();

        [Tooltip("New colours per material slot. Slots that are not listed keep the base prefab's colour.")]
        [SerializeField] private SlotColor[] _colors = Array.Empty<SlotColor>();

        [Tooltip("Child objects (by name) that are switched off, e.g. Mask, Hat, Gloves, Hair, Hands on the new nurse.")]
        [SerializeField] private string[] _hiddenParts = Array.Empty<string>();

        [SerializeField] private CharacterPoses _allowedPoses = CharacterPoses.Standing;

        [Tooltip("May be Mr. X in room 1A (Scenario 1: a man of 51 with an infected leg).")]
        [SerializeField] private bool _allowedInRoom1A;

        public string Id => _id;
        public string Notes => _notes;
        public GameObject BasePrefab => _basePrefab;
        public CharacterCategory Category => _category;
        public CharacterAgeGroup AgeGroup => _ageGroup;
        public CharacterGender Gender => _gender;
        public float HeightScale => Mathf.Clamp(_heightScale, MinHeightScale, MaxHeightScale);
        public float Weight => Mathf.Clamp(_weight, MinWeight, MaxWeight);
        public SlotColor[] Colors => _colors ?? Array.Empty<SlotColor>();
        public BlendShapeWeight[] BlendShapes => _blendShapes ?? Array.Empty<BlendShapeWeight>();
        public string[] HiddenParts => _hiddenParts ?? Array.Empty<string>();
        public CharacterPoses AllowedPoses => _allowedPoses;
        public bool AllowedInRoom1A => _allowedInRoom1A;

        public bool Allows(CharacterPoses pose) => (_allowedPoses & pose) == pose;

        /// <summary>The colour for a slot, if this variation sets one (slot names are compared without case).</summary>
        public bool TryGetColor(string slot, out Color color)
        {
            foreach (var entry in Colors)
                if (string.Equals(entry.Slot, slot, StringComparison.OrdinalIgnoreCase))
                {
                    color = entry.Color;
                    return true;
                }
            color = default;
            return false;
        }

        public bool Hides(string partName)
        {
            foreach (var part in HiddenParts)
                if (string.Equals(part, partName, StringComparison.Ordinal))
                    return true;
            return false;
        }

#if UNITY_EDITOR
        /// <summary>Editor only: fills a variation (CharacterVariationsSetup creates the first set with it).</summary>
        public void Configure(string id, string notes, GameObject basePrefab, CharacterCategory category,
            CharacterAgeGroup ageGroup, CharacterGender gender, float heightScale, float weight, SlotColor[] colors,
            string[] hiddenParts, CharacterPoses allowedPoses, bool allowedInRoom1A, BlendShapeWeight[] blendShapes = null)
        {
            _blendShapes = blendShapes ?? Array.Empty<BlendShapeWeight>();
            _id = id;
            _notes = notes;
            _basePrefab = basePrefab;
            _category = category;
            _ageGroup = ageGroup;
            _gender = gender;
            _heightScale = heightScale;
            _weight = weight;
            _colors = colors ?? Array.Empty<SlotColor>();
            _hiddenParts = hiddenParts ?? Array.Empty<string>();
            _allowedPoses = allowedPoses;
            _allowedInRoom1A = allowedInRoom1A;
        }
#endif
    }
}
