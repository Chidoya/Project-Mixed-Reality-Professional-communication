using UnityEngine;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// roadmap 61 (playtest 2026-12-17): a world-space hint that stays in view wherever the player looks, low in the
    /// field of view, facing the eyes. It follows the head softly so text does not shake with every small movement.
    /// Used for the "skip tutorial" sign (roadmap 37), which used to hang on the whiteboard only.
    /// </summary>
    public class HeadLockedHint : MonoBehaviour
    {
        [Tooltip("The player's eyes when there is no Camera.main.")]
        [SerializeField] private Transform _head;
        [Tooltip("Metres in front of the eyes.")]
        [SerializeField] private float _distance = 1.1f;
        [Tooltip("Metres below the line of sight (keeps the middle of the view free).")]
        [SerializeField] private float _below = 0.32f;
        [Tooltip("How fast it catches up with the head (higher = stiffer). 0 = locked exactly.")]
        [SerializeField] private float _follow = 8f;

        public void Configure(Transform head, float distance, float below)
        {
            _head = head;
            _distance = distance;
            _below = below;
        }

        private void OnEnable() => Place(snap: true);

        private void LateUpdate() => Place(snap: false);

        /// <summary>Where the hint wants to be for the current head pose. Public for tests.</summary>
        public Vector3 TargetPosition(Transform head) =>
            head.position + head.forward * _distance - head.up * _below;

        private void Place(bool snap)
        {
            // the eyes that render now (Camera.main), so it also follows after a view switch; else the configured head
            var head = Camera.main != null ? Camera.main.transform : _head;
            if (head == null)
                return;
            var target = TargetPosition(head);
            var t = snap || _follow <= 0f ? 1f : 1f - Mathf.Exp(-_follow * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, target, t);
            var away = transform.position - head.position;
            if (away.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(away, head.up);
        }
    }
}
