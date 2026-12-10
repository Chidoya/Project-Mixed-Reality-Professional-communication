using ProCommVR.Characters;
using ProCommVR.Player;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Puts the nurse avatar in the XR rig variant, so every scene that uses the rig has it (once).
    /// 1. Creates (or updates) the prefab variant Assets/_Project/Prefabs/Player/PlayerAvatar_Nurse.prefab of the new
    ///    surgical nurse (character-variations, NurseSurgical.prefab) wearing the staff variation
    ///    <see cref="AvatarVariationId"/>, with a <see cref="PlayerAvatar"/> on it. The nurse prefab is not changed.
    /// 2. Replaces the avatar in "XR Origin (ProCommVR).prefab" by a fresh instance of that variant.
    /// Safe to run again. Also called when the rig variant is rebuilt (XRTestSceneBuilder). Scenes that add components
    /// to the avatar (PatientPovSetup: Scenario01_PatientRoom, PatientViewTest, ShiftHospital; Prototype1) must be rebuilt
    /// afterwards. Batchmode:
    ///   -executeMethod ProCommVR.Editor.PlayerAvatarSetup.Run
    /// </summary>
    public static class PlayerAvatarSetup
    {
        /// <summary>
        /// The character used as the player's body: the new surgical nurse (made by Tools/Blender/nurse_surgical.py and
        /// ProCommVR > Setup > Character Variations). Before character-variations it was Liam's Nurse_Female_Scrubs.
        /// </summary>
        private const string SourceCharacterPath = CharacterVariationsSetup.NursePrefabPath;

        /// <summary>
        /// The staff variation the player wears: no cap, no mask, no gloves, so the patient sees her face; her own head
        /// (and hair) is hidden by PlayerAvatar from her own eyes.
        /// </summary>
        internal const string AvatarVariationId = "Nurse_NoCap_Blond";

        internal const string AvatarPrefabPath = "Assets/_Project/Prefabs/Player/PlayerAvatar_Nurse.prefab";
        private const string AvatarName = "Player Avatar (Nurse)";

        [MenuItem("ProCommVR/Setup/8. Add Player Avatar to Rig")]
        public static void Run()
        {
            var avatar = CreateAvatarPrefab();
            AddToRig(ScenarioTestSceneBuilder.RigVariantPath, avatar);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ProCommVR] Player avatar '{AvatarPrefabPath}' added to '{ScenarioTestSceneBuilder.RigVariantPath}'.");
        }

        /// <summary>
        /// The prefab variant of the nurse with a PlayerAvatar (hidden, following the head).
        /// </summary>
        internal static GameObject CreateAvatarPrefab()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceCharacterPath);
            if (source == null)
                throw new System.InvalidOperationException($"[ProCommVR] Character not found: {SourceCharacterPath}. " +
                                                           "Run 'ProCommVR > Setup > Character Variations' first.");
            var catalog = CharacterVariationsSetup.LoadCatalog();
            var variation = catalog != null ? catalog.Find(AvatarVariationId) : null;
            if (variation == null)
                throw new System.InvalidOperationException($"[ProCommVR] Variation '{AvatarVariationId}' not in the catalog. " +
                                                           "Run 'ProCommVR > Setup > Character Variations' first.");

            XRTestSceneBuilder.EnsureFolder("Assets/_Project/Prefabs/Player");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                instance.name = "PlayerAvatar_Nurse";
                if (instance.GetComponent<PlayerAvatar>() == null)
                    instance.AddComponent<PlayerAvatar>();
                // Colours (variation material assets), parts off, height and weight: overrides of the variant.
                CharacterVariationApplier.Apply(instance, variation);
                CharacterVariationEditorTools.RecordModifications(instance);

                // Cheap: no shadows, no light probes beyond the default, the animator only runs while visible.
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var animator = instance.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                }
                return PrefabUtility.SaveAsPrefabAsset(instance, AvatarPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// Replaces any avatar in the rig prefab by one fresh instance of the avatar prefab, at the rig's origin.
        /// </summary>
        internal static void AddToRig(string rigPath, GameObject avatarPrefab)
        {
            var rig = PrefabUtility.LoadPrefabContents(rigPath);
            try
            {
                foreach (var old in rig.GetComponentsInChildren<PlayerAvatar>(true))
                    Object.DestroyImmediate(old.gameObject);

                var avatar = (GameObject)PrefabUtility.InstantiatePrefab(avatarPrefab, rig.transform);
                avatar.name = AvatarName;
                avatar.transform.localPosition = Vector3.zero;
                avatar.transform.localRotation = Quaternion.identity;
                PrefabUtility.SaveAsPrefabAsset(rig, rigPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rig);
            }
        }
    }
}
