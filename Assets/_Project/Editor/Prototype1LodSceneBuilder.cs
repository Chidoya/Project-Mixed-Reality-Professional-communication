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
    /// men of three ages with other skin and hair colours. Prototype1.unity itself is opened, changed in memory and saved
    /// under the new name only: it does not change. Everything else (the AI patient, the doctors, the debrief) is the
    /// same as in Prototype1. Not added to the Build Settings. Safe to run again (the copy is made anew from the saved
    /// Prototype1). Batchmode:
    ///   -executeMethod ProCommVR.Editor.Prototype1LodSceneBuilder.BuildScene -quit
    /// </summary>
    public static class Prototype1LodSceneBuilder
    {
        internal const string ScenePath = "Assets/_Project/Scenes/Prototype1_LOD.unity";
        private const string LogPrefix = "[ProCommVR] Prototype1 LOD: ";

        /// <summary>
        /// The lobby staff (their names in Prototype1, after <see cref="Prototype1CharacterSetup"/>) and the LOD look each
        /// gets. Neighbours differ; the doctors keep their white coats.
        /// </summary>
        internal static readonly (string Character, string Variation)[] LobbyStaff =
        {
            ("Lobby_Nurse_CapMask_Blue", NurseLodVariantsSetup.VariationPrefix + "F_Young_Dark"), // talks with the male surgeon
            ("Lobby_Surgeon_Male", NurseLodVariantsSetup.VariationPrefix + "M_Older"),
            ("Lobby_Nurse_Cap_Green", NurseLodVariantsSetup.VariationPrefix + "F_Older"),         // talks with the male doctor
            ("Lobby_Nurse_Tall_Teal", NurseLodVariantsSetup.VariationPrefix + "F_Adult"),         // alone, near the reception desk
            ("Lobby_Nurse_Male_White", NurseLodVariantsSetup.VariationPrefix + "M_Young"),        // talks with the female doctor
        };

        [MenuItem("ProCommVR/Setup/13. Build Prototype 1 LOD (copy with the LOD nurses)")]
        public static void BuildScene()
        {
            if (!System.IO.File.Exists(Prototype1SceneBuilder.ScenePath))
                throw new InvalidOperationException($"{LogPrefix}{Prototype1SceneBuilder.ScenePath} not found: build Prototype1 first.");
            // The scene first: opening it unloads assets loaded before, the variations too.
            var scene = EditorSceneManager.OpenScene(Prototype1SceneBuilder.ScenePath, OpenSceneMode.Single);
            var catalog = CharacterVariationsSetup.LoadCatalog();
            if (catalog == null)
                throw new InvalidOperationException(LogPrefix + "no catalog. Run 'ProCommVR > Setup > Character Variations' first.");
            var looks = LobbyStaff.Select(s => catalog.Find(s.Variation)).ToList();
            if (looks.Any(v => v == null || v.BasePrefab == null))
                throw new InvalidOperationException(LogPrefix + "the LOD_Nurse_* variations are missing. Run 'ProCommVR > Setup > Nurse LOD Variants' first.");

            var swapped = 0;
            for (var i = 0; i < LobbyStaff.Length; i++)
            {
                var (characterName, variationId) = LobbyStaff[i];
                var character = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(t => t.name == characterName && t.GetComponent<Animator>() != null);
                if (character == null)
                {
                    Debug.LogWarning($"{LogPrefix}{characterName} not found in Prototype1, skipped.");
                    continue;
                }
                // The look the character wears in Prototype1 goes first: its record points at the old renderers and would
                // be copied to the new character with the other root components.
                var record = character.GetComponent<AppliedCharacterVariation>();
                if (record != null)
                {
                    CharacterVariationApplier.Restore(character.gameObject);
                    Object.DestroyImmediate(record);
                }
                var fresh = CharacterVariationEditorTools.SwapToVariation(character, looks[i], $"Lobby_{variationId}");
                swapped++;
                Debug.Log($"{LogPrefix}{characterName} is now {fresh.name} ({looks[i].BasePrefab.name}, height {looks[i].HeightScale:0.00}).");
            }
            if (swapped == 0)
                throw new InvalidOperationException(LogPrefix + "none of the lobby staff was found: was Prototype1 built with its characters?");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}{swapped} of {LobbyStaff.Length} lobby staff wear a LOD nurse; saved as {ScenePath} (Prototype1.unity unchanged).");
        }

        private const string PreviewFolder = "docs/Screenshots/nurse_lod_variants";

        /// <summary>
        /// For review (needs graphics, no -nographics): every LOD nurse of the copy in its own pose (CharacterPose,
        /// sampled), seen from 2 m and 5 m in front, with the light of the scene, into docs/Screenshots/nurse_lod_variants
        /// (scene_*.jpg). The scene is not saved.
        /// </summary>
        public static void RenderPreviews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            System.IO.Directory.CreateDirectory(PreviewFolder);
            var people = Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(a => a.name.StartsWith("Lobby_" + NurseLodVariantsSetup.VariationPrefix, StringComparison.Ordinal))
                .OrderBy(a => a.name).ToList();
            if (people.Count == 0)
                throw new InvalidOperationException($"{LogPrefix}no LOD nurses in {ScenePath}: run BuildScene first.");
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
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(PreviewFolder, $"scene_{person.name}_{distance:0}m.jpg"), texture.EncodeToJPG(85));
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
            Debug.Log($"{LogPrefix}previews of {people.Count} LOD nurses of {scene.name} in {PreviewFolder}");
        }
    }
}
