using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// electric-beds-actions-in-order (roadmap 36): the remote of an <see cref="ElectricBed"/>, on a cord at the foot end.
    /// Two ways to use it: point the laser at a button and hold the trigger (up or down, the bed moves while held), or
    /// grab the remote (grip) and push the thumbstick of that hand up or down. Let go, it hangs back on the bed. The cord
    /// follows it; pulled further than <see cref="_maxCord"/>, the remote slips out of the hand and hangs back.
    /// Built by ElectricBedBuilder.MakeInteractive (only room 1A of Prototype1).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BedRemote : MonoBehaviour
    {
        [SerializeField] private ElectricBed _bed;
        [SerializeField] private XRSimpleInteractable _upButton;
        [SerializeField] private XRSimpleInteractable _downButton;
        [Tooltip("Where the cord is fixed on the bed.")]
        [SerializeField] private Transform _cordAnchor;
        [Tooltip("A thin cylinder (height 2 = 1 m at scale 1) stretched from the anchor to the remote.")]
        [SerializeField] private Transform _cord;
        [SerializeField, Min(0.3f)] private float _maxCord = 1.4f;
        [SerializeField, Range(0.2f, 0.95f)] private float _stickThreshold = 0.5f;

        private XRGrabInteractable _grab;
        private Transform _home;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private InputAction _leftStick;
        private InputAction _rightStick;
        private InteractorHandedness _hand = InteractorHandedness.None;
        private float _cordThickness = 0.006f;

        public ElectricBed Bed => _bed;
        public bool IsHeld => _grab != null && _grab.isSelected;

        public void Configure(ElectricBed bed, XRSimpleInteractable upButton, XRSimpleInteractable downButton, Transform cordAnchor,
            Transform cord)
        {
            _bed = bed;
            _upButton = upButton;
            _downButton = downButton;
            _cordAnchor = cordAnchor;
            _cord = cord;
        }

        private void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _home = transform.parent;
            _homePosition = transform.localPosition;
            _homeRotation = transform.localRotation;
            if (_cord != null)
                _cordThickness = _cord.localScale.x;
        }

        private void OnEnable()
        {
            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.selectExited.AddListener(OnReleased);
            _leftStick = new InputAction("BedRemoteLeft", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
            _rightStick = new InputAction("BedRemoteRight", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
            _leftStick.Enable();
            _rightStick.Enable();
        }

        private void OnDisable()
        {
            _grab.selectEntered.RemoveListener(OnGrabbed);
            _grab.selectExited.RemoveListener(OnReleased);
            _leftStick?.Dispose();
            _rightStick?.Dispose();
            _leftStick = _rightStick = null;
        }

        private void OnGrabbed(SelectEnterEventArgs args) => _hand = args.interactorObject.handedness;

        private void OnReleased(SelectExitEventArgs args)
        {
            if (_grab.isSelected)
                return; // still in the other hand
            _hand = InteractorHandedness.None;
            GoHome();
        }

        /// <summary>Which way the student moves the bed this frame: +1 up, -1 down, 0 not.</summary>
        public float Direction()
        {
            var direction = 0f;
            if (_upButton != null && _upButton.isSelected)
                direction += 1f;
            if (_downButton != null && _downButton.isSelected)
                direction -= 1f;
            if (IsHeld)
            {
                var stick = _hand == InteractorHandedness.Left ? _leftStick : _hand == InteractorHandedness.Right ? _rightStick : null;
                var y = stick != null ? stick.ReadValue<Vector2>().y : 0f;
                if (Mathf.Abs(y) >= _stickThreshold)
                    direction += Mathf.Sign(y);
            }
            return Mathf.Clamp(direction, -1f, 1f);
        }

        private void Update()
        {
            if (_bed != null)
                _bed.Move(Direction());
            if (IsHeld && _cordAnchor != null && Vector3.Distance(_cordAnchor.position, transform.position) > _maxCord)
                _grab.interactionManager?.CancelInteractableSelection((IXRSelectInteractable)_grab);
        }

        private void LateUpdate() => StretchCord();

        /// <summary>The cord from the anchor on the bed to the top of the remote.</summary>
        private void StretchCord()
        {
            if (_cord == null || _cordAnchor == null)
                return;
            var from = _cordAnchor.position;
            var to = transform.position; // the remote's pivot is at its top, where the cord goes in
            var length = Vector3.Distance(from, to);
            if (length < 1e-4f)
                return;
            _cord.position = (from + to) / 2f;
            _cord.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
            var parent = _cord.parent != null ? _cord.parent.lossyScale : Vector3.one;
            _cord.localScale = new Vector3(_cordThickness, length / 2f / Mathf.Max(parent.y, 1e-4f), _cordThickness);
        }

        public void GoHome()
        {
            transform.SetParent(_home, false);
            transform.localPosition = _homePosition;
            transform.localRotation = _homeRotation;
        }
    }
}
