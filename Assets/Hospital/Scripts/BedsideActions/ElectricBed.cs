using System;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 36): the head section of a hospital bed that goes up and down with a motor.
    /// <see cref="Move"/> (from the remote, every frame a button is held) turns the head section around its hinge at about
    /// <see cref="_speed"/> degrees per second between 0 (flat) and <see cref="_maxAngle"/>, with a motor hum while it moves.
    /// <see cref="RaisedPastHalf"/> fires when it goes past half way up, <see cref="Lowered"/> when it is flat again after
    /// that. Built by ElectricBedBuilder (every bed of the U-ward); only room 1A of Prototype1 gets a working remote.
    /// The head section lies along local -Z of its hinge (the head end), so a positive angle around the hinge's x raises it.
    /// </summary>
    public class ElectricBed : MonoBehaviour
    {
        [Tooltip("The hinge of the head section (rotates around its local x).")]
        [SerializeField] private Transform _headSection;
        [SerializeField, Range(10f, 80f)] private float _maxAngle = 60f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float _speed = 12f;
        [Tooltip("Plays (looping) while the head section moves. Optional.")]
        [SerializeField] private AudioSource _motor;

        private Quaternion _restRotation;
        private bool _hasRest;
        private int _movedFrame = -10;

        /// <summary>Degrees of the head section above flat (0 .. MaxAngle).</summary>
        public float Angle { get; private set; }
        public float MaxAngle => _maxAngle;
        public Transform HeadSection => _headSection;
        /// <summary>Past half way up (counts as "sitting up in bed").</summary>
        public bool IsRaised { get; private set; }
        public bool IsFlat => Angle <= 0.01f;
        /// <summary>World axis of the hinge: rotating the upper body by +Angle around it follows the head section.</summary>
        public Vector3 HingeAxis => _headSection != null ? _headSection.parent.TransformDirection(Vector3.right) : transform.right;
        /// <summary>True in the frame(s) the motor runs.</summary>
        public bool IsMoving => Time.frameCount - _movedFrame <= 1;

        /// <summary>Went past half way up (once, until it is flat again).</summary>
        public event Action RaisedPastHalf;
        /// <summary>Flat again after it was past half way up.</summary>
        public event Action Lowered;

        public void Configure(Transform headSection, AudioSource motor, float maxAngle = 60f, float speed = 12f)
        {
            _headSection = headSection;
            _motor = motor;
            _maxAngle = maxAngle;
            _speed = speed;
            _hasRest = false;
        }

        private void Awake() => StoreRest();

        private void StoreRest()
        {
            if (_hasRest || _headSection == null)
                return;
            _restRotation = _headSection.localRotation;
            _hasRest = true;
        }

        /// <summary>Moves the head section up (+1) or down (-1) for this frame. Call it every frame the button is held.</summary>
        public void Move(float direction)
        {
            if (Mathf.Approximately(direction, 0f))
                return;
            var before = Angle;
            SetAngle(Angle + Mathf.Sign(direction) * _speed * Time.deltaTime);
            if (!Mathf.Approximately(before, Angle))
                _movedFrame = Time.frameCount;
        }

        /// <summary>Sets the angle directly (clamped) and fires the events it crosses. Also for tests.</summary>
        public void SetAngle(float degrees)
        {
            StoreRest();
            Angle = Mathf.Clamp(degrees, 0f, _maxAngle);
            Apply();
            if (!IsRaised && Angle >= _maxAngle * 0.5f)
            {
                IsRaised = true;
                RaisedPastHalf?.Invoke();
            }
            else if (IsRaised && IsFlat)
            {
                IsRaised = false;
                Lowered?.Invoke();
            }
        }

        /// <summary>Flat again without events (a new conversation).</summary>
        public void ResetBed()
        {
            StoreRest();
            Angle = 0f;
            IsRaised = false;
            Apply();
            if (_motor != null)
                _motor.Stop();
        }

        private void Apply()
        {
            if (_headSection != null)
                _headSection.localRotation = _restRotation * Quaternion.Euler(Angle, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (_motor == null)
                return;
            if (IsMoving && !_motor.isPlaying)
                _motor.Play();
            else if (!IsMoving && _motor.isPlaying)
                _motor.Stop();
        }
    }
}
