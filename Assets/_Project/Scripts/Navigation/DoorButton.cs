using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// The button next to a <see cref="SwingDoor"/> (change working-doors): point at it with the controller ray and pull
    /// the trigger, like the lift buttons. A press opens a closed door and closes an open one. The button lights up while
    /// the ray is on it and flashes when pressed (a property block on its renderer: the shared material never changes).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorButton : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private SwingDoor _door;
        [SerializeField] private Renderer _renderer;
        [Tooltip("Optional: the label next to the button (\"Door\").")]
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _idleColor = new Color(0.30f, 0.62f, 0.86f);
        [SerializeField] private Color _hoverColor = new Color(0.55f, 0.85f, 1f);
        [SerializeField] private Color _pressedColor = new Color(0.35f, 0.85f, 0.45f);
        [SerializeField, Min(0f)] private float _flashSeconds = 0.3f;

        private XRSimpleInteractable _interactable;
        private MaterialPropertyBlock _block;
        private bool _hovered;
        private float _flashUntil = -1f;

        public SwingDoor Door => _door;

        /// <summary>Presses since the scene started (for tests).</summary>
        public int Presses { get; private set; }

        private void Awake()
        {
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
        }

        private void OnSelectEntered(SelectEnterEventArgs args) => Press();

        /// <summary>Opens or closes the door, as the trigger does. Also for tests.</summary>
        public void Press()
        {
            Presses++;
            if (_door == null)
            {
                Debug.LogWarning($"[ProCommVR] Door button {name} has no door.", this);
                return;
            }
            _door.Toggle();
            _flashUntil = Time.time + _flashSeconds;
            SetColor(_pressedColor);
        }

        private void Update()
        {
            if (_flashUntil < 0f || Time.time < _flashUntil)
                return;
            _flashUntil = -1f;
            SetColor(_hovered ? _hoverColor : _idleColor);
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            _hovered = true;
            if (_flashUntil < 0f)
                SetColor(_hoverColor);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            _hovered = false;
            if (_flashUntil < 0f)
                SetColor(_idleColor);
        }

        private void SetColor(Color color)
        {
            if (_renderer == null)
                return;
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
