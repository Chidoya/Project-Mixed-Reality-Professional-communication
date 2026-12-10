using System;
using System.Linq;
using ProCommVR.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// nurse-lod-variants: a copy of Prototype1 (Assets/_Project/Scenes/Prototype1_LOD.unity) in which the nursing staff
    /// of the lobby wear the surgical nurse with three levels of detail (<see cref="NurseLodVariantsSetup"/>): women and
    /// men of three ages with other skin and hair colours. lod-doctors: the two doctors of the lobby and the head doctor
    /// of the debrief wear the LOD doctors (<see cref="DoctorLodSetup"/>); the head doctor keeps her name, voice,
    /// pointing and head turn. Prototype1.unity itself is opened, changed in memory and saved under the new name only: it
    /// does not change. Everything else (the AI patient, the debrief) is the same as in Prototype1. Not added to the Build
    /// Settings. Safe to run again (the copy is made anew from the saved Prototype1). Batchmode:
    ///   -executeMethod ProCommVR.Editor.Prototype1LodSceneBuilder.BuildScene -quit
    /// </summary>
    public static class Prototype1LodSceneBuilder
    {
        internal const string ScenePath = "Assets/_Project/Scenes/Prototype1_LOD.unity";
        private const string LogPrefix = "[ProCommVR] Prototype1 LOD: ";
        private const string HeadDoctorName = "HeadDoctor";

        /// <summary>
        /// The lobby staff (their names in Prototype1, after <see cref="Prototype1CharacterSetup"/>) and the LOD look each
        /// gets. Neighbours differ.
        /// </summary>
        internal static readonly (string Character, string Variation)[] LobbyStaff =
        {
            ("Lobby_Nurse_CapMask_Blue", NurseLodVariantsSetup.VariationPrefix + "F_Young_Dark"), // talks with the male surgeon
            ("Lobby_Surgeon_Male", NurseLodVariantsSetup.VariationPrefix + "M_Older"),
            ("Lobby_Nurse_Cap_Green", NurseLodVariantsSetup.VariationPrefix + "F_Older"),         // talks with the male doctor
            ("Lobby_Nurse_Tall_Teal", NurseLodVariantsSetup.VariationPrefix + "F_Adult"),         // alone, near the reception desk
            ("Lobby_Nurse_Male_White", NurseLodVariantsSetup.VariationPrefix + "M_Young"),        // talks with the female doctor
        };

        /// <summary>
        /// lod-doctors: the doctors (their names in Prototype1) and the LOD doctor each gets. The head doctor (Liam's
        /// debrief) gets the light-skinned woman, the best match for the download's texture; the woman in the lobby another
        /// skin, so they are not twins.
        /// </summary>
        internal static readonly (string Character, string Variation)[] Doctors =
        {
            ("Lobby_Doctor_Male", DoctorLodSetup.VariationPrefix + "M_Dark"),     // talks with the older nurse
            ("Lobby_Doctor_Female", DoctorLodSetup.VariationPrefix + "F_Medium"), // talks with the young male nurse
            (HeadDoctorName, DoctorLodSetup.VariationPrefix + "F"),               // the debrief in the briefing room
        };

        [MenuItem("ProCommVR/Setup/13. Build Prototype 1 LOD (copy with the LOD nurses and doctors)")]
        public static void BuildScene()
        {
            if (!System.IO.File.Exists(Prototype1SceneBuilder.ScenePath))
                throw new InvalidOperationException($"{LogPrefix}{Prototype1SceneBuilder.ScenePath} not found: build Prototype1 first.");
            // The scene first: opening it unloads assets loaded before, the variations too.
            var scene = EditorSceneManager.OpenScene(Prototype1SceneBuilder.ScenePath, OpenSceneMode.Single);
            var catalog = CharacterVariationsSetup.LoadCatalog();
            if (catalog == null)
                throw new InvalidOperationException(LogPrefix + "no catalog. Run 'ProCommVR > Setup > Character Variations' first.");
            if (LobbyStaff.Any(s => catalog.Find(s.Variation)?.BasePrefab == null))
                throw new InvalidOperationException(LogPrefix + "the LOD_Nurse_* variations are missing. Run 'ProCommVR > Setup > Nurse LOD Variants' first.");
            if (Doctors.Any(s => catalog.Find(s.Variation)?.BasePrefab == null))
                throw new InvalidOperationException(LogPrefix + "the LOD_Doctor_* variations are missing. Run 'ProCommVR > Setup > Doctor LOD' first.");

            var nurses = LobbyStaff.Count(s => Swap(s.Character, catalog.Find(s.Variation), $"Lobby_{s.Variation}") != null);
            if (nurses == 0)
                throw new InvalidOperationException(LogPrefix + "none of the lobby staff was found: was Prototype1 built with its characters?");
            var doctors = 0;
            foreach (var (characterName, variationId) in Doctors)
            {
                var headDoctor = characterName == HeadDoctorName;
                var fresh = Swap(characterName, catalog.Find(variationId), headDoctor ? HeadDoctorName : $"Lobby_{variationId}");
                if (fresh == null)
                    continue;
                doctors++;
                if (headDoctor)
                    FitHeadDoctor(fresh);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{nurses} of {LobbyStaff.Length} lobby staff wear a LOD nurse, {doctors} of {Doctors.Length} doctors a LOD doctor; " +
                      $"saved as {ScenePath} (Prototype1.unity unchanged).");
        }

        /// <summary>Swaps the character with this name for the variation (feet on the floor, components and references
        /// moved). Null, with a warning, when Prototype1 has no such character.</summary>
        private static GameObject Swap(string characterName, CharacterVariation look, string newName)
        {
            var character = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == characterName && t.GetComponent<Animator>() != null);
            if (character == null)
            {
                Debug.LogWarning($"{LogPrefix}{characterName} not found in Prototype1, skipped.");
                return null;
            }
            // The look the character wears in Prototype1 goes first: its record points at the old renderers and would
            // be copied to the new character with the other root components.
            var record = character.GetComponent<AppliedCharacterVariation>();
            if (record != null)
            {
                CharacterVariationApplier.Restore(character.gameObject);
                Object.DestroyImmediate(record);
            }
            var fresh = CharacterVariationEditorTools.SwapToVariation(character, look, newName);
            Debug.Log($"{LogPrefix}{characterName} is now {fresh.name} ({look.BasePrefab.name}, height {look.HeightScale:0.00}).");
            return fresh;
        }

        /// <summary>
        /// The head doctor after the swap: Liam's DoctorSpeaker and DoctorPointer came along (with every reference to her),
        /// the face components are the LOD doctor's own (baked from her face). As Liam's HeadDoctor prefab: her head turns to
        /// the player up to 5 m. DoctorSpeaker finds her FaceController, HeadLookAt and Animator on her when it starts.
        /// </summary>
        private static void FitHeadDoctor(GameObject doctor)
        {
            var speaker = doctor.GetComponent<ProCommVR.Hospital.Debrief.DoctorSpeaker>();
            var pointer = doctor.GetComponent<ProCommVR.Hospital.Debrief.DoctorPointer>();
            var face = doctor.GetComponent<ProCommVR.Hospital.Face.FaceController>();
            var look = doctor.GetComponent<ProCommVR.Hospital.Face.HeadLookAt>();
            if (speaker == null || pointer == null || face == null || look == null)
                throw new InvalidOperationException($"{LogPrefix}the head doctor lost a component in the swap " +
                                                    $"(DoctorSpeaker {speaker != null}, DoctorPointer {pointer != null}, FaceController {face != null}, HeadLookAt {look != null}).");
            var serialized = new SerializedObject(look);
            serialized.FindProperty("_range").floatValue = 5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // Fields that pointed at Liam's model point at hers (the swap moved them) or are empty (found on start).
            var speakerFields = new SerializedObject(speaker);
            foreach (var field in new[] { "_face", "_look", "_animator" })
            {
                var property = speakerFields.FindProperty(field);
                var value = property?.objectReferenceValue as Component;
                if (value != null && !value.transform.IsChildOf(doctor.transform))
                    throw new InvalidOperationException($"{LogPrefix}DoctorSpeaker.{field} still points at {value.name}, not at the new head doctor.");
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(look);
        }

        private const string PreviewFolder = "docs/Screenshots/nurse_lod_variants";
        private const string DoctorPreviewFolder = "docs/Screenshots/lod_doctors";

        /// <summary>
        /// For review (needs graphics, no -nographics): every LOD nurse of the copy in its own pose (CharacterPose,
        /// sampled), seen from 2 m and 5 m in front, with the light of the scene, into docs/Screenshots/nurse_lod_variants
        /// (scene_*.jpg). The scene is not saved.
        /// </summary>
        public static void RenderPreviews() =>
            RenderScenePreviews(name => name.StartsWith("Lobby_" + NurseLodVariantsSetup.VariationPrefix, StringComparison.Ordinal),
                PreviewFolder, "LOD nurses");

        /// <summary>The same for the LOD doctors (the two in the lobby and the head doctor), into docs/Screenshots/lod_doctors.</summary>
        public static void RenderDoctorPreviews() =>
            RenderScenePreviews(name => name == HeadDoctorName || name.StartsWith("Lobby_" + DoctorLodSetup.VariationPrefix, StringComparison.Ordinal),
                DoctorPreviewFolder, "LOD doctors");

        private static void RenderScenePreviews(Func<string, bool> match, string folder, string what)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            System.IO.Directory.CreateDirectory(folder);
            var people = Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(a => match(a.name))
                .OrderBy(a => a.name).ToList();
            if (people.Count == 0)
                throw new InvalidOperationException($"{LogPrefix}no {what} in {ScenePath}: run BuildScene first.");
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 60f;
            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                foreach (var person in people)
                {
                    var (state, offset) = CharacterVariationEditorTools.PoseOf(person.gameObject);
                    var clips = person.runtimeAnimatorController.animationClips;
                    var clip = clips.FirstOrDefault(c => c.name == state) ?? clips.FirstOrDefault(c => c.name == "Idle");
                    if (clip == null)
                        continue;
                    var place = (person.transform.position, person.transform.rotation);
                    AnimationMode.SampleAnimationClip(person.gameObject, clip, clip.length * offset);
                    person.transform.SetPositionAndRotation(place.position, place.rotation);
                }
                AnimationMode.EndSampling();
                foreach (var person in people)
                {
                    var head = person.GetBoneTransform(HumanBodyBones.Head).position;
                    var forward = Vector3.ProjectOnPlane(person.transform.forward, Vector3.up).normalized;
                    foreach (var distance in new[] { 2f, 5f })
                    {
                        camera.transform.position = head + forward * distance + Vector3.up * 0.05f;
                        camera.transform.LookAt(head - Vector3.up * (distance > 3f ? 0.6f : 0.35f));
                        var rt = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                        camera.targetTexture = rt;
                        camera.Render();
                        RenderTexture.active = rt;
                        var texture = new Texture2D(900, 900, TextureFormat.RGB24, false);
                        texture.ReadPixels(new Rect(0, 0, 900, 900), 0, 0);
                        texture.Apply();
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"scene_{person.name}_{distance:0}m.jpg"), texture.EncodeToJPG(85));
                        RenderTexture.active = null;
                        camera.targetTexture = null;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(texture);
                    }
                }
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                    AnimationMode.StopAnimationMode();
            }
            Debug.Log($"{LogPrefix}previews of {people.Count} {what} of {scene.name} in {folder}");
        }
    }
}
