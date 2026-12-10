using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Characters
{
    /// <summary>
    /// Every character variation of the project in one list (Assets/_Project/Settings/Characters/CharacterVariations.asset):
    /// lookup by id and the variations that may be Mr. X in room 1A. A new variation is only used once it is in this list.
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Characters/Character Variation Catalog", fileName = "CharacterVariations")]
    public class CharacterVariationCatalog : ScriptableObject
    {
        [SerializeField] private CharacterVariation[] _variations = Array.Empty<CharacterVariation>();

        public IReadOnlyList<CharacterVariation> Variations => _variations ?? Array.Empty<CharacterVariation>();

        /// <summary>The variation with this id, or null.</summary>
        public CharacterVariation Find(string id)
        {
            foreach (var variation in Variations)
                if (variation != null && string.Equals(variation.Id, id, StringComparison.Ordinal))
                    return variation;
            return null;
        }

        /// <summary>The variations that may be Mr. X in room 1A.</summary>
        public List<CharacterVariation> AllowedInRoom1A()
        {
            var result = new List<CharacterVariation>();
            foreach (var variation in Variations)
                if (variation != null && variation.AllowedInRoom1A)
                    result.Add(variation);
            return result;
        }

        public List<CharacterVariation> OfCategory(CharacterCategory category)
        {
            var result = new List<CharacterVariation>();
            foreach (var variation in Variations)
                if (variation != null && variation.Category == category)
                    result.Add(variation);
            return result;
        }

#if UNITY_EDITOR
        /// <summary>Editor only: sets the list (CharacterVariationsSetup).</summary>
        public void SetVariations(CharacterVariation[] variations)
        {
            _variations = variations ?? Array.Empty<CharacterVariation>();
        }
#endif
    }
}
