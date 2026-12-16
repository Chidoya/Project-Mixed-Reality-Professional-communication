using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// A <see cref="SwingDoor"/> that opens when the player points the controller ray at the door itself and pulls the
    /// trigger (door-click, replaces the wall buttons of working-doors). On the door holder, next to the SwingDoor; the
    /// <see cref="XRSimpleInteractable"/> on the same object catches the ray on the closed door's blocker and on the leaf
    /// (the leaf's collider swings with it, so an open door can be closed early the same way). A press opens a closed door
    /// and closes an open one. The hint signs on both faces of the leaf ("Pull the trigger to open") light up while the
    /// ray is on the door and flash when pressed (a property block on their plate: the shared material never changes).
    /// No allocations per frame.
    /// </summary>
    [RequireComponent(typeof(SwingDoor))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class ClickableDoor : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("The plates of the hint signs on the leaf: they light up on hover and flash on a press.")]
        [SerializeField] private Renderer[] _signPlates = new Renderer[0];
        [SerializeField] private Color _idleColor = new Color(0.96f, 0.97f, 0.98f);
        [SerializeField] private Color _hoverColor = new Color(1f, 0.86f, 0.45f);
        [SerializeField] private Color _pressedColor = new Color(0.55f, 0.9f, 0.6f);
        [SerializeField, Min(0f)] private float _flashSeconds = 0.3f;
        [Tooltip("The plate's emission is its colour times this (the plate material has emission on).")]
        [SerializeField, Range(0f, 1f)] private float _glow = 0.3f;

        private SwingDoor _door;
        private XRSimpleInteractable _interactable;
        private MaterialPropertyBlock _block;
        private int _hovers;
        private float _flashUntil = -1f;

        public SwingDoor Door => _door;

        /// <summary>Presses since the scene started (for tests).</summary>
        public int Presses { get; private set; }

        /// <summary>True while a ray is on the door.</summary>
        public bool IsHovered => _hovers > 0;

        public Renderer[] SignPlates => _signPlates;

        private void Awake()
        {
            _door = GetComponent<SwingDoor>();
            _interactable = GetComponent<XRSimpleInteractable>();
            _block = new MaterialPropertyBlock();
            SetColor(_idleColor);
        }

        private void OnEnable()
        {
            _interactable.selectEntered.AddListener(OnSelectEntered);
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
            _interactable.hoverExited.RemoveListener(OnHoverExited);
            _hovers = 0;
        }

        private void OnSelectEntered(SelectEnterEventArgs args) => Press();

        /// <summary>Opens or closes the door, as the trigger does. Also for tests.</summary>
        public void Press()
        {
            Presses++;
            _door.Toggle();
            _flashUntil = Time.time + _flashSeconds;
            SetColor(_pressedColor);
        }

        private void Update()
        {
            if (_flashUntil < 0f || Time.time < _flashUntil)
                return;
            _flashUntil = -1f;
            SetColor(IsHovered ? _hoverColor : _idleColor);
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            _hovers++;
            if (_flashUntil < 0f)
                SetColor(_hoverColor);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            _hovers = Mathf.Max(0, _hovers - 1);
            if (_flashUntil < 0f && !IsHovered)
                SetColor(_idleColor);
        }

        private void SetColor(Color color)
        {
            foreach (var plate in _signPlates)
            {
                if (plate == null)
                    continue;
                plate.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, color);
                _block.SetColor(EmissionColorId, color * _glow);
                plate.SetPropertyBlock(_block);
            }
        }
    }
}
