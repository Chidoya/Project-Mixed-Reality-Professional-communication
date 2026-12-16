using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// playtest 2026-12-13: moves the patient's right hand to a point (the cup to his mouth) with the Animator's own IK.
    /// Sits on the GameObject of his Animator; the base layer of his controller has IK Pass on (BedsideActionsSetup). With
    /// weight 0 it does nothing, so his animations and the other scripts are untouched.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HandToMouthIK : MonoBehaviour
    {
        [SerializeField] private AvatarIKGoal _goal = AvatarIKGoal.RightHand;

        private Animator _animator;
        private BedPosture _posture;
        private Vector3 _target;
        private float _weight;

        public float Weight => _weight;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _posture = GetComponent<BedPosture>();
        }

        public void Hold(Vector3 target, float weight)
        {
            _target = target;
            _weight = Mathf.Clamp01(weight);
        }

        public void Release() => _weight = 0f;

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || layerIndex != 0)
                return;
            _animator.SetIKPositionWeight(_goal, _weight);
            // electric-beds-actions-in-order: sitting up in his bed, BedPosture turns his upper body after the IK; aim at the
            // point before that turn, so after it the hand is at his mouth.
            if (_weight > 0f)
                _animator.SetIKPosition(_goal, _posture != null ? _posture.Unrotate(_target) : _target);
        }
    }
}
