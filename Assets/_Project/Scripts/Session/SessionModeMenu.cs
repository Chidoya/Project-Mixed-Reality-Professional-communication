using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProCommVR.Session
{
    /// <summary>
    /// The panel in the lobby at the start of the game: Regular mode or Dev mode (<see cref="SessionModeButton"/>,
    /// laser + trigger; F1 and F2 in the editor). It hides itself after the choice. The texts are inspector fields.
    /// </summary>
    public class SessionModeMenu : MonoBehaviour
    {
        [SerializeField] private SessionMode _mode;
        [Tooltip("The visible panel (title and buttons); hidden after the choice, so its colliders no longer catch the laser.")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _title;
        [TextArea(2, 6), SerializeField] private string _titleText =
            "<b>Choose a mode</b>\n<size=55%><b>Regular</b>: the training, as a student plays it.\n" +
            "<b>Dev</b>: adds the Dev page to the clipboard (emotion, trust, microphone). For the team.</size>";
        [SerializeField] private TMP_Text _regularLabel;
        [SerializeField] private string _regularText = "Regular mode";
        [SerializeField] private TMP_Text _devLabel;
        [SerializeField] private string _devText = "Dev mode";

        private InputAction _regularKey;
        private InputAction _devKey;

        public SessionMode Mode => _mode;
        public bool IsShown => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            if (_title != null)
                _title.text = _titleText;
            if (_regularLabel != null)
                _regularLabel.text = _regularText;
            if (_devLabel != null)
                _devLabel.text = _devText;
            if (_panel != null)
                _panel.SetActive(_mode == null || !_mode.IsChosen);
            _regularKey = new InputAction("Regular Mode", InputActionType.Button, "<Keyboard>/f1");
            _devKey = new InputAction("Dev Mode", InputActionType.Button, "<Keyboard>/f2");
        }

        private void OnEnable()
        {
            _regularKey.performed += OnRegularKey;
            _devKey.performed += OnDevKey;
            _regularKey.Enable();
            _devKey.Enable();
        }

        private void OnDisable()
        {
            _regularKey.performed -= OnRegularKey;
            _devKey.performed -= OnDevKey;
            _regularKey.Disable();
            _devKey.Disable();
        }

        private void OnDestroy()
        {
            _regularKey?.Dispose();
            _devKey?.Dispose();
        }

        private void OnRegularKey(InputAction.CallbackContext context) => Choose(SessionModeKind.Regular);

        private void OnDevKey(InputAction.CallbackContext context) => Choose(SessionModeKind.Dev);

        /// <summary>Chooses the mode (a button, a key or a test) and hides the panel.</summary>
        public void Choose(SessionModeKind mode)
        {
            if (_mode == null || !_mode.Choose(mode))
                return;
            if (_panel != null)
                _panel.SetActive(false);
        }
    }
}
