using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace ProCommVR.Hospital.Briefing
{
    /// <summary>
    /// briefing-polish: lights up the button the tutorial asks for on one controller (a pulsing marker on the button of
    /// the controller model) and vibrates briefly. The controller model of the XRI rig has a part per button
    /// (Thumbstick, Trigger, Grip, Button_A = A/X, Button_B = B/Y); when the model has no such part (another model, or not
    /// loaded yet) the marker uses the local offsets below. Placed by BriefingSetup on "Left Controller" and
    /// "Right Controller".
    /// </summary>
    public class ControllerButtonHighlight : MonoBehaviour
    {
        public enum Button { None, Thumbstick, Trigger, Grip, Primary, Secondary }

        [Tooltip("The controller (Left Controller / Right Controller) whose model has the buttons.")]
        [SerializeField] private Transform _controller;
        [Tooltip("The marker that pulses on the button (a small unlit object, off by default).")]
        [SerializeField] private Transform _marker;

        [Header("Fallback offsets (local to the controller, metres)")]
        [SerializeField] private Vector3 _thumbstick = new Vector3(0f, 0.012f, -0.012f);
        [SerializeField] private Vector3 _trigger = new Vector3(0f, -0.018f, 0.03f);
        [SerializeField] private Vector3 _grip = new Vector3(0f, -0.03f, -0.02f);
        [SerializeField] private Vector3 _primary = new Vector3(0f, 0.012f, 0.004f);
        [SerializeField] private Vector3 _secondary = new Vector3(0f, 0.014f, 0.016f);

        [Header("Look and feel")]
        [SerializeField, Min(0.001f)] private float _size = 0.016f;
        [SerializeField, Range(0f, 1f)] private float _pulse = 0.35f;
        [SerializeField, Min(0.1f)] private float _pulseSpeed = 6f;
        [SerializeField, Range(0f, 1f)] private float _hapticAmplitude = 0.3f;
        [SerializeField, Min(0f)] private float _hapticSeconds = 0.1f;

        private HapticImpulsePlayer _haptics;

        public Button Current { get; private set; } = Button.None;
        public bool IsLit => _marker != null && _marker.gameObject.activeSelf;
        /// <summary>True when the marker sits on a part of the controller model (not on a fallback offset).</summary>
        public bool OnModelPart { get; private set; }
        public int PulseCount { get; private set; }

        private void Awake()
        {
            if (_controller == null)
                _controller = transform;
            Hide();
        }

        /// <summary>Lights the button up and vibrates once. None hides it.</summary>
        public void Show(Button button)
        {
            if (button == Button.None || _marker == null || _controller == null)
            {
                Hide();
                return;
            }
            Current = button;
            var part = FindPart(button);
            OnModelPart = part != null;
            _marker.SetParent(part != null ? part : _controller, false);
            _marker.localPosition = part != null ? Vector3.zero : Offset(button);
            _marker.localRotation = Quaternion.identity;
            _marker.gameObject.SetActive(true);
            Pulse();
        }

        /// <summary>A short vibration (also when the hint repeats).</summary>
        public void Pulse()
        {
            PulseCount++;
            if (_haptics == null && _controller != null)
                _haptics = _controller.GetComponentInChildren<HapticImpulsePlayer>(true)
                           ?? _controller.GetComponentInParent<HapticImpulsePlayer>();
            if (_haptics != null)
                _haptics.SendHapticImpulse(_hapticAmplitude, _hapticSeconds);
        }

        public void Hide()
        {
            Current = Button.None;
            if (_marker != null)
            {
                _marker.gameObject.SetActive(false);
                _marker.SetParent(transform, false);
            }
        }

        private void Update()
        {
            if (!IsLit)
                return;
            // world size stays the same whatever the scale of the part it sits on
            var s = _size * (1f + _pulse * Mathf.Sin(Time.time * _pulseSpeed));
            var parent = _marker.parent != null ? _marker.parent.lossyScale : Vector3.one;
            _marker.localScale = new Vector3(s / Safe(parent.x), s / Safe(parent.y), s / Safe(parent.z));
        }

        private static float Safe(float v) => Mathf.Abs(v) < 0.0001f ? 1f : v;

        private Transform FindPart(Button button)
        {
            string[] names = button switch
            {
                Button.Thumbstick => new[] { "ThumbStick", "Thumbstick" },
                Button.Trigger => new[] { "Trigger" },
                Button.Grip => new[] { "Grip" },
                Button.Primary => new[] { "Button_A" },
                Button.Secondary => new[] { "Button_B" },
                _ => new string[0],
            };
            foreach (var t in _controller.GetComponentsInChildren<Transform>(true))
            {
                if (t == _marker || !t.gameObject.activeInHierarchy)
                    continue;
                foreach (var n in names)
                {
                    if (t.name == n)
                        return t;
                }
            }
            return null;
        }

        private Vector3 Offset(Button button) => button switch
        {
            Button.Thumbstick => _thumbstick,
            Button.Trigger => _trigger,
            Button.Grip => _grip,
            Button.Primary => _primary,
            Button.Secondary => _secondary,
            _ => Vector3.zero,
        };
    }
}
