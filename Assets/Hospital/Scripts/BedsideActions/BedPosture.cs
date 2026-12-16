using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 36): the patient sits up IN his bed without a new animation. After the
    /// Animator (and before HeadLookAt, order 50) his spine, chest and neck turn around the bed's hinge axis by the angle of
    /// the head section, most of it at the lowest bone so his back lies on the raised (flat) mattress. Hips and legs stay as
    /// LyingPoseFit laid them; the head look, the face and the cup at his mouth (anchors on the head bone) follow.
    /// Off (<see cref="Active"/> false) while he sits on the edge of the bed (the getting_up start).
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class BedPosture : MonoBehaviour
    {
        [SerializeField] private ElectricBed _bed;
        [SerializeField] private Animator _animator;
        [Tooltip("Most of the turn at the lowest bone: the raised mattress is flat, so his back stays straight on it.")]
        [SerializeField, Range(0f, 1f)] private float _spineShare = 0.75f;
        [SerializeField, Range(0f, 1f)] private float _chestShare = 0.2f;
        [SerializeField, Range(0f, 1f)] private float _neckShare = 0.05f;
        [SerializeField] private bool _active = true;
        [Tooltip("While he sits on the edge of the bed (the getting_up start) he does not follow the bed. Optional.")]
        [SerializeField] private SitUpAction _sitOnEdge;

        private Transform[] _bones;
        private float[] _shares;
        private Quaternion[] _base;
        private Quaternion[] _after;
        private bool[] _applied;
        private Vector3[] _pivots;
        private float[] _turned;
        private Vector3 _axis;

        /// <summary>Follows the bed (lying in it). False while he sits on the edge.</summary>
        public bool Active
        {
            get => _active && !OnEdge;
            set => _active = value;
        }

        /// <summary>He sits on the edge of his bed (the getting_up start), not in it.</summary>
        public bool OnEdge => _sitOnEdge != null && _sitOnEdge.IsSitting;

        public ElectricBed Bed => _bed;

        /// <summary>Lying flat in his bed (a flat bed, or not following it).</summary>
        public bool IsFlat => !Active || _bed == null || !_bed.IsRaised;

        public void Configure(ElectricBed bed, Animator animator, SitUpAction sitOnEdge = null)
        {
            _bed = bed;
            _animator = animator;
            _sitOnEdge = sitOnEdge;
            _bones = null;
        }

        private void Init()
        {
            if (_bones != null || _animator == null || !_animator.isHuman)
                return;
            var spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            var chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            var neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            _bones = new[] { spine, chest, neck };
            _shares = new[] { _spineShare, _chestShare, _neckShare };
            // A rig without a chest or neck bone: its share goes to the bone below it.
            for (var i = 1; i < _bones.Length; i++)
                if (_bones[i] == null)
                {
                    _shares[i - 1] += _shares[i];
                    _shares[i] = 0f;
                }
            _base = new Quaternion[_bones.Length];
            _after = new Quaternion[_bones.Length];
            _applied = new bool[_bones.Length];
            _pivots = new Vector3[_bones.Length];
            _turned = new float[_bones.Length];
        }

        /// <summary>
        /// A world point (on his upper body, as it was last frame) without this script's turn: where it would be with his
        /// back flat. HandToMouthIK aims there, because the turn comes after the Animator's IK. Undone from the neck down,
        /// each around the bone's final position (which its own and later turns do not move).
        /// </summary>
        public Vector3 Unrotate(Vector3 world)
        {
            if (_bones == null)
                return world;
            for (var i = _bones.Length - 1; i >= 0; i--)
                if (_turned[i] != 0f)
                    world = _pivots[i] + Quaternion.AngleAxis(-_turned[i], _axis) * (world - _pivots[i]);
            return world;
        }

        private void LateUpdate()
        {
            Init();
            if (_bones == null)
                return;
            var angle = Active && _bed != null ? _bed.Angle : 0f;
            var axis = _bed != null ? _bed.HingeAxis : Vector3.right;
            for (var i = 0; i < _bones.Length; i++)
            {
                var bone = _bones[i];
                if (bone == null)
                    continue;
                // The Animator did not write the bone this frame (culled, or no clip on it): undo last frame's turn first.
                if (_applied[i] && bone.localRotation == _after[i])
                    bone.localRotation = _base[i];
                _applied[i] = false;
                _turned[i] = 0f;
                if (angle <= 0.01f || _shares[i] <= 0f)
                    continue;
                _base[i] = bone.localRotation;
                bone.rotation = Quaternion.AngleAxis(angle * _shares[i], axis) * bone.rotation;
                _after[i] = bone.localRotation;
                _applied[i] = true;
                _turned[i] = angle * _shares[i];
            }
            _axis = axis;
            for (var i = 0; i < _bones.Length; i++)
                if (_bones[i] != null)
                    _pivots[i] = _bones[i].position;
        }
    }
}
