using TMPro;
using UnityEngine;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// briefing-polish: the spoken line of a colleague as a speech bubble above their head, turned to the player (yaw
    /// only). <see cref="BriefingDirector"/> shows the parts of a line one after the other. Placed by BriefingSetup on
    /// each speaking colleague (follows the head bone).
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [Tooltip("The head (bone) the bubble floats above.")]
        [SerializeField] private Transform _head;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0.38f, 0f);
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _text;

        private Camera _camera;

        public string Text => _panel != null && _panel.activeSelf && _text != null ? _text.text : "";
        public bool IsShown => _panel != null && _panel.activeSelf;
        public Transform Head => _head;

        private void Awake() => Show(null);

        public void Show(string text)
        {
            var on = !string.IsNullOrEmpty(text);
            if (_text != null && on)
                _text.text = text;
            if (_panel != null)
                _panel.SetActive(on);
            if (on)
                Follow();
        }

        private void LateUpdate()
        {
            if (IsShown)
                Follow();
        }

        private void Follow()
        {
            if (_head != null)
                transform.position = _head.position + _offset;
            if (_camera == null)
                _camera = Camera.main;
            if (_camera == null)
                return;
            var away = transform.position - _camera.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }
    }
}
