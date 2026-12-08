using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// bedside-actions "give_water": a cup on the cart in the room. Locked it cannot be taken; unlocked a soft glow shows
    /// it can, the student grabs it (grip) and brings it to the patient's hand. Close enough, the patient takes it and holds
    /// it (the action is done). Let go anywhere else, the cup goes back to the cart.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class WaterCup : BedsideAction
    {
        [SerializeField] private Transform _patientHand;
        [Tooltip("Shown while the cup may be taken.")]
        [SerializeField] private GameObject _hint;
        [SerializeField, Min(0.05f)] private float _deliverDistance = 0.3f;
        [Tooltip("The cup in his hand, relative to the hand bone.")]
        [SerializeField] private Vector3 _inHandPosition = new(0f, 0.05f, 0.06f);

        private XRGrabInteractable _grab;
        private Transform _home;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public Transform PatientHand => _patientHand;

        public void Configure(Transform patientHand, GameObject hint)
        {
            _patientHand = patientHand;
            _hint = hint;
        }

        private void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _home = transform.parent;
            _homePosition = transform.localPosition;
            _homeRotation = transform.localRotation;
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
            _grab.enabled = false;
            if (_hint != null)
                _hint.SetActive(false);
            GoHome();
        }

        protected override void OnCompleted()
        {
            _grab.enabled = false;
            if (_hint != null)
                _hint.SetActive(false);
            if (_patientHand != null)
            {
                transform.SetParent(_patientHand, false);
                transform.localPosition = _inHandPosition;
                transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }
        }

        private void GoHome()
        {
            transform.SetParent(_home, false);
            transform.localPosition = _homePosition;
            transform.localRotation = _homeRotation;
        }
    }
}
