using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// Something the student hands to the patient (the cup of "give_water", his glasses when he asks for them, the tablet
    /// of a video call). Locked it cannot be taken; unlocked a soft glow shows it can, the student grabs it (grip) and
    /// brings it to the patient's hand. Close enough, the patient takes it and holds it (the action is done). Let go
    /// anywhere else, it goes back to where it was. Optional: an object that switches on when he has it (the tablet's
    /// screen).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandOverItem : BedsideAction
    {
        [SerializeField] private Transform _patientHand;
        [Tooltip("Shown while the item may be taken.")]
        [SerializeField] private GameObject _hint;
        [SerializeField, Min(0.05f)] private float _deliverDistance = 0.3f;
        [Tooltip("The item in his hand, relative to the hand bone.")]
        [SerializeField] private Vector3 _inHandPosition = new(0f, 0.05f, 0.06f);
        [Tooltip("Its rotation in his hand (world, around up): 0 = upright, facing forward.")]
        [SerializeField] private Vector3 _inHandEuler = Vector3.zero;
        [Tooltip("Switched on when he has it (e.g. the tablet's screen during the call), off otherwise. Optional.")]
        [SerializeField] private GameObject _onWhenDone;

        private XRGrabInteractable _grab;
        private Transform _home;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _homeScale;
        private float _lastRefused = float.NegativeInfinity;

        /// <summary>
        /// electric-beds-actions-in-order (roadmap 34): may he take it now? (the cup: not while he lies flat). Null = always.
        /// When it says no, the item goes back, stays unlocked, and <see cref="Refused"/> fires (at most every
        /// <see cref="RefuseInterval"/> seconds).
        /// </summary>
        public Func<bool> CanHandOver { get; set; }
        public event Action<HandOverItem> Refused;
        public const float RefuseInterval = 10f;

        public Transform PatientHand => _patientHand;
        public GameObject OnWhenDone => _onWhenDone;

        public void Configure(Transform patientHand, GameObject hint, GameObject onWhenDone = null, Vector3? inHandPosition = null,
            Vector3? inHandEuler = null)
        {
            _patientHand = patientHand;
            _hint = hint;
            _onWhenDone = onWhenDone;
            if (inHandPosition.HasValue)
                _inHandPosition = inHandPosition.Value;
            if (inHandEuler.HasValue)
                _inHandEuler = inHandEuler.Value;
        }

        private void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _home = transform.parent;
            _homePosition = transform.localPosition;
            _homeRotation = transform.localRotation;
            _homeScale = transform.localScale;
        }

        private void OnEnable() => _grab.selectExited.AddListener(OnReleased);

        private void OnDisable() => _grab.selectExited.RemoveListener(OnReleased);

        private void Update()
        {
            if (!IsUnlocked || _patientHand == null || !_grab.isSelected)
                return;
            if (Vector3.Distance(transform.position, _patientHand.position) <= _deliverDistance)
            {
                _grab.interactionManager?.CancelInteractableSelection((IXRSelectInteractable)_grab);
                if (CanHandOver != null && !CanHandOver())
                {
                    GoHome();
                    if (Time.time - _lastRefused >= RefuseInterval)
                    {
                        _lastRefused = Time.time;
                        Refused?.Invoke(this);
                    }
                    return;
                }
                Complete();
            }
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (!IsDone)
                GoHome();
        }

        protected override void OnUnlocked()
        {
            _grab.enabled = true;
            if (_hint != null)
                _hint.SetActive(true);
        }

        protected override void OnReset()
        {
            if (_grab == null)
                Awake();
            _lastRefused = float.NegativeInfinity;
            _grab.enabled = false;
            if (_hint != null)
                _hint.SetActive(false);
            if (_onWhenDone != null)
                _onWhenDone.SetActive(false);
            if (TryGetComponent<PatientUsesItem>(out var use))
                use.ResetUse();
            GoHome();
        }

        protected override void OnCompleted()
        {
            _grab.enabled = false;
            if (_hint != null)
                _hint.SetActive(false);
            if (_onWhenDone != null)
                _onWhenDone.SetActive(true);
            if (_patientHand != null)
            {
                var size = transform.lossyScale;
                transform.SetParent(_patientHand, true); // keeps its size in the world (the rig's bones are scaled)
                transform.position = _patientHand.TransformPoint(_inHandPosition);
                transform.rotation = Quaternion.Euler(_inHandEuler) * Quaternion.LookRotation(Vector3.forward, Vector3.up);
                var parent = _patientHand.lossyScale;
                transform.localScale = new Vector3(size.x / Mathf.Max(parent.x, 1e-4f), size.y / Mathf.Max(parent.y, 1e-4f),
                    size.z / Mathf.Max(parent.z, 1e-4f));
            }
            // playtest 2026-12-13: he drinks from the cup, puts his glasses on
            if (TryGetComponent<PatientUsesItem>(out var use))
                use.Begin();
        }

        private void GoHome()
        {
            transform.SetParent(_home, false);
            transform.localPosition = _homePosition;
            transform.localRotation = _homeRotation;
            transform.localScale = _homeScale;
        }
    }
}
