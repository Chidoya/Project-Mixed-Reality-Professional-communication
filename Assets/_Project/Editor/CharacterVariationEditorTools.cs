using System;
using System.Linq;
using ProCommVR.Characters;
using ProCommVR.Hospital;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Builder helpers for character variations in a scene (edit mode). The pose of a character exists only while its
    /// clip is sampled, so every measurement is made on a temporary copy of the prefab, sampled with AnimationMode in the
    /// character's own state (CharacterPose), as Liam's LyingPoseFit does; the instance itself only gets the result.
    /// </summary>
    public static class CharacterVariationEditorTools
    {
        /// <summary>
        /// Applies the variation to a character instance in the scene and moves it so the point that
        /// <paramref name="measure"/> finds in the character's pose stays where it was: the lowest point for a standing
        /// character (feet on the floor), <see cref="CharacterVariationApplier.LyingContactPivot"/> for a lying one.
        /// Returns the shift in meters.
        /// </summary>
        public static Vector3 ApplyKeepingPoint(GameObject instance, CharacterVariation variation, Func<GameObject, Vector3> measure)
        {
            var source = PrefabSource(instance);
            var (state, offset) = PoseOf(instance);
            var baseScale = BaseScale(instance);
            var before = SampledPoint(source, instance.transform, baseScale, state, offset, null, measure);
            var after = SampledPoint(variation.BasePrefab, instance.transform, baseScale, state, offset, variation, measure);
            CharacterVariationApplier.Apply(instance, variation);
            var shift = before - after;
            instance.transform.position += shift;
            RecordModifications(instance);
            return shift;
        }

        /// <summary>For a standing character: only the height of the lowest point counts.</summary>
        public static Vector3 LowestPoint(GameObject character) =>
            new Vector3(0f, CharacterVariationApplier.LowestPoint(character), 0f);

        /// <summary>
        /// Replaces a character instance by the variation's base prefab (Liam's SwapCharacter: same place and pose state,
        /// root components such as CharacterPose and the collider copied, references moved), applies the variation and
        /// keeps the feet on the floor. Returns the new instance.
        /// </summary>
        public static GameObject SwapToVariation(Transform old, CharacterVariation variation, string newName)
        {
            var source = PrefabSource(old.gameObject);
            var (state, offset) = PoseOf(old.gameObject);
            var floor = SampledPoint(source, old, BaseScale(old.gameObject), state, offset, null, LowestPoint).y;
            var fresh = ProCommVR.Hospital.Prototype1.Editor.LiamPrototype1Setup.SwapCharacter(old, variation.BasePrefab).gameObject;
            fresh.name = newName;
            FitFaceComponents(fresh, variation.BasePrefab);
            var lowest = SampledPoint(variation.BasePrefab, fresh.transform, fresh.transform.localScale, state, offset, variation, LowestPoint).y;
            CharacterVariationApplier.Apply(fresh, variation);
            fresh.transform.position += Vector3.up * (floor - lowest);
            RecordModifications(fresh);
            return fresh;
        }

        /// <summary>
        /// After a swap, Liam's face components came along from his character (SwapCharacter copies every root component).
        /// A model without his face blend shapes (the new nurse) cannot use them: FaceController, FaceFromAnimator and
        /// TearDrops are removed (they would only warn and switch themselves off). HeadLookAt (the head turns to the player)
        /// works on any Humanoid head: its face direction, baked for Liam's head bone, is baked again from the new model's
        /// bind pose. In the bind pose of the FBX the model faces -Z (Blender's front), like Liam's models; the Humanoid
        /// Animator turns the body to the root's forward when it plays.
        /// </summary>
        public static void FitFaceComponents(GameObject character, GameObject model)
        {
            var hasFace = character.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Any(s => s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
            if (hasFace)
                return;
            foreach (var component in character.GetComponents<ProCommVR.Hospital.Face.FaceFromAnimator>())
                Object.DestroyImmediate(component);
            foreach (var component in character.GetComponents<ProCommVR.Hospital.Face.TearDrops>())
                Object.DestroyImmediate(component);
            foreach (var component in character.GetComponents<ProCommVR.Hospital.Face.FaceController>())
                Object.DestroyImmediate(component);

            var look = character.GetComponent<ProCommVR.Hospital.Face.HeadLookAt>();
            var animator = model.GetComponent<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (look == null || head == null)
                return;
            // On the prefab asset the bones are in the bind pose and the root is at the origin, unrotated.
            var inverse = Quaternion.Inverse(Quaternion.Inverse(model.transform.rotation) * head.rotation);
            var serialized = new SerializedObject(look);
            serialized.FindProperty("_localForward").vector3Value = inverse * Vector3.back;
            serialized.FindProperty("_localUp").vector3Value = inverse * Vector3.up;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A point on a temporary copy of <paramref name="prefab"/> at the transform's place, with the variation applied
        /// (or none), in the pose of <paramref name="state"/> at <paramref name="normalizedTime"/>.
        /// </summary>
        public static Vector3 SampledPoint(GameObject prefab, Transform at, Vector3 scale, string state, float normalizedTime,
            CharacterVariation variation, Func<GameObject, Vector3> measure)
        {
            var probe = Object.Instantiate(prefab);
            probe.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                probe.transform.SetPositionAndRotation(at.position, at.rotation);
                probe.transform.localScale = scale;
                if (variation != null)
                    CharacterVariationApplier.Apply(probe, variation);
                var animator = probe.GetComponent<Animator>();
                var clip = animator != null && animator.runtimeAnimatorController != null
                    ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == state)
                    : null;
                if (clip == null)
                {
                    Debug.LogWarning($"[CharacterVariations] {prefab.name}: no clip '{state}', measured in the bind pose.");
                    return measure(probe);
                }
                var startedHere = !AnimationMode.InAnimationMode();
                if (startedHere)
                    AnimationMode.StartAnimationMode();
                try
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(probe, clip, clip.length * normalizedTime);
                    AnimationMode.EndSampling();
                    probe.transform.SetPositionAndRotation(at.position, at.rotation);
                    return measure(probe);
                }
                finally
                {
                    if (startedHere && AnimationMode.InAnimationMode())
                        AnimationMode.StopAnimationMode();
                }
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        /// <summary>The pose state and start offset of a character (CharacterPose), Idle at 0 without one.</summary>
        public static (string State, float Offset) PoseOf(GameObject character)
        {
            var pose = character.GetComponent<CharacterPose>();
            return pose != null ? (pose.State, pose.StartOffset) : ("Idle", 0f);
        }

        private static Vector3 BaseScale(GameObject instance)
        {
            var applied = instance.GetComponent<AppliedCharacterVariation>();
            return applied != null && applied.VariationId != null ? applied.BaseScale : instance.transform.localScale;
        }

        private static GameObject PrefabSource(GameObject instance)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            if (source == null)
                throw new InvalidOperationException($"[CharacterVariations] {instance.name} is not a prefab instance.");
            return source;
        }

        /// <summary>
        /// Records what the applier changed on a prefab instance (root and hips scale, materials, parts switched off), so
        /// the scene keeps it as overrides. Bones are left alone (their sampled pose is not saved).
        /// </summary>
        public static void RecordModifications(GameObject instance)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(instance))
                return;
            var applied = instance.GetComponent<AppliedCharacterVariation>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            if (applied == null)
                return;
            PrefabUtility.RecordPrefabInstancePropertyModifications(applied);
            if (applied.WeightBone != null)
                PrefabUtility.RecordPrefabInstancePropertyModifications(applied.WeightBone);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            foreach (var hidden in applied.HiddenObjects)
                if (hidden != null)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hidden);
        }
    }
}
