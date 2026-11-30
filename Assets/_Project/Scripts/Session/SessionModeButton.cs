using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Session
{
    /// <summary>
    /// One button of the <see cref="SessionModeMenu"/>: point with the controller ray and pull the trigger. The label
    /// lights up while the ray is on it, like the shift computer (<see cref="AiTalk.AiShiftStartButton"/>).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class SessionModeButton : MonoBehaviour
    {
        [SerializeField] private SessionModeMenu _menu;
        [SerializeField] private SessionModeKind _mode = SessionModeKind.Regular;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _idleColor = new Color(0.12f, 0.12f, 0.14f);
        [SerializeField] private Color _hoverColor = new Color(0.1f, 0.45f, 0.9f);

        private XRSimpleInteractable _interactable;

        public SessionModeKind Mode => _mode;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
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

        /// <summary>Chooses this button's mode, as the trigger does. Also for tests.</summary>
        public void Press()
        {
            if (_menu != null)
                _menu.Choose(_mode);
        }

        private void OnHoverEntered(HoverEnterEventArgs args) => SetColor(_hoverColor);

        private void OnHoverExited(HoverExitEventArgs args) => SetColor(_idleColor);

        private void SetColor(Color color)
        {
            if (_label != null)
                _label.color = color;
        }
    }
}
