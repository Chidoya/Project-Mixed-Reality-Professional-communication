using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital
{
    /// <summary>
    /// patient-1a-look: lays a character that is in the Laying pose straight on a mattress. The Laying clip itself is
    /// tilted (head lower than the hips), so turning it only around the vertical axis left the head inside the mattress
    /// and the feet in the air. Here the body is turned along the bed (head to the head end), then pitched so the head is
    /// a little higher than the hips (resting on the pillow), then lifted until no vertex is below the mattress.
    /// Used by UWardBuilder.LayOnBed and by LiamPrototype1Setup (Patient X in room 1A of Prototype1).
    /// </summary>
    public static class LyingPoseFit
    {
        /// <summary>Degrees the line hips to head rises (the pillow under his head).</summary>
        public const float HeadRiseDegrees = 9f;
        private const float Clearance = 0.01f;

        /// <summary>
        /// character: posed in Laying (sampled with AnimationMode). headDirection: from the foot end to the head end of the
        /// bed. mattressCenter: the middle of the mattress top (Anchor_Laying). Returns a short report for the log.
        /// </summary>
        public static string Fit(GameObject character, Vector3 headDirection, Vector3 mattressCenter)
        {
            var animator = character.GetComponent<Animator>() ?? character.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
                return "no humanoid animator: not fitted";
            var t = character.transform;
            Vector3 Bone(HumanBodyBones b) => animator.GetBoneTransform(b).position;
            Vector3 Feet() => (Bone(HumanBodyBones.LeftFoot) + Bone(HumanBodyBones.RightFoot)) / 2f;

            // 1. Along the bed: feet to head in the direction of the head end.
            var axis = Vector3.ProjectOnPlane(Bone(HumanBodyBones.Head) - Feet(), Vector3.up);
            t.Rotate(0f, Vector3.SignedAngle(axis, Flat(headDirection), Vector3.up), 0f, Space.World);

            // 2. Pitch: the line hips to head rises HeadRiseDegrees (was: whatever the clip had).
            var hips = Bone(HumanBodyBones.Hips);
            var v = Bone(HumanBodyBones.Head) - hips;
            var flat = Flat(v);
            var rad = HeadRiseDegrees * Mathf.Deg2Rad;
            var wanted = (flat * Mathf.Cos(rad) + Vector3.up * Mathf.Sin(rad)) * v.magnitude;
            var before = Mathf.Atan2(v.y, new Vector3(v.x, 0f, v.z).magnitude) * Mathf.Rad2Deg;
            var turn = Quaternion.FromToRotation(v, wanted);
            t.SetPositionAndRotation(hips + turn * (t.position - hips), turn * t.rotation);

            // 3. Centered on the mattress (the middle of head and feet), then just above it.
            var middle = (Bone(HumanBodyBones.Head) + Feet()) / 2f;
            t.position += new Vector3(mattressCenter.x - middle.x, 0f, mattressCenter.z - middle.z);
            t.position += Vector3.up * (mattressCenter.y + Clearance - MinVertexY(character));
            return $"tilt {before:0.0} -> {HeadRiseDegrees:0.0} deg, head {Bone(HumanBodyBones.Head).y - mattressCenter.y:0.00} m and hips " +
                   $"{Bone(HumanBodyBones.Hips).y - mattressCenter.y:0.00} m above the mattress, lowest point {MinVertexY(character) - mattressCenter.y:0.000} m";
        }

        /// <summary>
        /// Fits a character instance in the scene: a temporary copy of its prefab is sampled in the Laying pose (AnimationMode
        /// resets a sampled object when it stops), fitted, and the instance gets the copy's position and rotation.
        /// </summary>
        public static string FitInstance(GameObject instance, GameObject prefab, Vector3 headDirection, Vector3 mattressCenter, string state = "Laying")
        {
            var probe = Object.Instantiate(prefab);
            probe.hideFlags = HideFlags.DontSave;
            try
            {
                probe.transform.SetPositionAndRotation(instance.transform.position, instance.transform.rotation);
                var animator = probe.GetComponent<Animator>();
                var clip = animator != null && animator.runtimeAnimatorController != null
                    ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == state)
                    : null;
                if (clip == null)
                    return $"no '{state}' clip: not fitted";
                var startedHere = !AnimationMode.InAnimationMode();
                if (startedHere)
                    AnimationMode.StartAnimationMode();
                try
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(probe, clip, 0f);
                    AnimationMode.EndSampling();
                    var report = Fit(probe, headDirection, mattressCenter);
                    var (position, rotation) = (probe.transform.position, probe.transform.rotation);
                    if (startedHere)
                        AnimationMode.StopAnimationMode();
                    instance.transform.SetPositionAndRotation(position, rotation);
                    return report;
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

        public static float MinVertexY(GameObject character)
        {
            var min = float.MaxValue;
            var mesh = new Mesh();
            foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.BakeMesh(mesh, true);
                var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                foreach (var v in mesh.vertices)
                    min = Mathf.Min(min, matrix.MultiplyPoint3x4(v).y);
            }
            Object.DestroyImmediate(mesh);
            return min;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
    }
}
