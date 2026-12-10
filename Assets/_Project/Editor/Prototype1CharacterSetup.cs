using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Characters;
using ProCommVR.Hospital.AiTalk;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Editor
{
    /// <summary>
    /// character-variations in Prototype1 (called by Prototype1SceneBuilder after LiamPrototype1Setup.AddToScene):
    /// <list type="bullet">
    /// <item>Task 1 of the shift names the look of its patient (<see cref="AiShift.AiShiftTask.PatientVariation"/>,
    /// <see cref="PatientVariationId"/>); it is applied to Patient X in room 1A, lying: his hips stay on the mattress.
    /// His bandage, face, AI and patient view stay (the variation changes only colours, height and weight).</item>
    /// <item>The lobby staff of Liam's U-ward wear the variations in <see cref="LobbyStaff"/>: a character whose prefab is
    /// not the variation's base model is replaced by it (same place, rotation and pose state), the others only change
    /// colour. Feet stay on the floor. Doctors, patients, the porter and visitors stay as Liam made them.</item>
    /// </list>
    /// Applied at build time, so the saved scene shows it (no work at runtime).
    /// </summary>
    public static class Prototype1CharacterSetup
    {
        internal const string PatientVariationId = "MrX_51";
        private const string LogPrefix = "[ProCommVR] Prototype1 characters: ";

        /// <summary>The lobby staff (Liam's object name) and the variation each wears. Neighbours differ.</summary>
        internal static readonly (string Character, string Variation)[] LobbyStaff =
        {
            ("Lobby_Surgeon_Female", "Nurse_CapMask_Blue"),     // talks with the male surgeon
            ("Lobby_Surgeon_Male", "Surgeon_Male_Green"),
            ("Lobby_Nurse_Female_Scrubs", "Nurse_Cap_Green"),   // talks with the male doctor
            ("Lobby_Nurse_Female_White", "Nurse_Tall_Teal"),    // alone, near the reception desk
            ("Lobby_Nurse_Male_White", "MaleNurse_Navy"),       // talks with the female doctor
        };

        public static void AddToScene(AiShift shift)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterVariationCatalog>(CharacterVariationsSetup.CatalogPath);
            if (catalog == null)
                throw new System.InvalidOperationException(LogPrefix + "no catalog. Run 'ProCommVR > Setup > Character Variations' first.");

            // ---- Task 1: the patient's look, applied to Patient X lying in bed ----
            var variation = Require(catalog, PatientVariationId);
            var serializedShift = new SerializedObject(shift);
            var tasks = serializedShift.FindProperty("_tasks");
            if (tasks.arraySize == 0)
                tasks.arraySize = 1;
            tasks.GetArrayElementAtIndex(0).FindPropertyRelative("PatientVariation").objectReferenceValue = variation;
            serializedShift.ApplyModifiedPropertiesWithoutUndo();

            var npc = Object.FindAnyObjectByType<AiNpc>(FindObjectsInactive.Include);
            if (npc == null)
                throw new System.InvalidOperationException(LogPrefix + "no AI patient in the scene.");
            var patient = npc.gameObject;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(patient);
            if (source != variation.BasePrefab)
                Debug.LogWarning($"{LogPrefix}{patient.name} is {(source != null ? source.name : "no prefab")}, " +
                                 $"variation {variation.Id} is made for {variation.BasePrefab.name}.");
            var shift1 = CharacterVariationEditorTools.ApplyKeepingPoint(patient, variation, CharacterVariationApplier.LyingContactPivot);
            Debug.Log($"{LogPrefix}task 1 patient {patient.name} wears {variation.Id} (height {variation.HeightScale:0.00}, " +
                      $"weight {variation.Weight:0.00}), moved {shift1.magnitude * 1000f:0} mm to keep his hips on the mattress.");

            // ---- The lobby staff ----
            foreach (var (characterName, variationId) in LobbyStaff)
            {
                var staffVariation = Require(catalog, variationId);
                var character = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(t => t.name == characterName && t.GetComponent<Animator>() != null);
                if (character == null)
                {
                    Debug.LogWarning($"{LogPrefix}{characterName} not found, skipped.");
                    continue;
                }
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(character.gameObject);
                if (prefab == staffVariation.BasePrefab)
                {
                    var moved = CharacterVariationEditorTools.ApplyKeepingPoint(character.gameObject, staffVariation,
                        CharacterVariationEditorTools.LowestPoint);
                    Debug.Log($"{LogPrefix}{characterName} wears {variationId} (feet moved {moved.y * 1000f:0} mm).");
                }
                else
                {
                    var fresh = CharacterVariationEditorTools.SwapToVariation(character, staffVariation, $"Lobby_{variationId}");
                    Debug.Log($"{LogPrefix}{characterName} is now {fresh.name} ({staffVariation.BasePrefab.name}).");
                }
            }
        }

        private static CharacterVariation Require(CharacterVariationCatalog catalog, string id)
        {
            var variation = catalog.Find(id);
            if (variation == null || variation.BasePrefab == null)
                throw new System.InvalidOperationException($"{LogPrefix}variation '{id}' is missing from the catalog or has no base model.");
            return variation;
        }
    }
}
