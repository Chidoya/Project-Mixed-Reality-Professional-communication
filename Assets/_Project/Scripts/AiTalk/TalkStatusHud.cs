using ProCommVR.Hospital.AiTalk;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.AiTalk
{
    /// <summary>
    /// A small status at the top centre of the player's view during the conversation: an icon and one word for whose
    /// turn it is (<see cref="TalkStatus"/>): Getting ready, Listening, Hearing you, Thinking, Speaking, Microphone off.
    /// Visible in the nurse view and the patient view while the conversation runs (<see cref="PrototypeFlow"/> in
    /// Talking, not ended); hidden in the lobby, at the doctor and during the debrief. It never shows trust, emotion or a
    /// score. The UI is made in Awake from simple shapes (built-in sprites, no image assets), drawn on top with the
    /// overlay materials of the emotion HUD. Words and colours are inspector fields.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class TalkStatusHud : MonoBehaviour
    {
        [Header("Reads")]
        [SerializeField] private PrototypeFlow _flow;
        [SerializeField] private AiNpc _npc;
        [Tooltip("Optional: the microphone. Without it the patient is always ready to listen.")]
        [SerializeField] private VoiceActivityTalk _voice;
        [SerializeField] private Transform _camera;

        [Header("Look (set by the scene builder)")]
        [SerializeField] private Material _imageMaterial;
        [SerializeField] private Material _textMaterial;
        [SerializeField] private Sprite _circle;
        [SerializeField] private Sprite _rounded;

        [Header("Words")]
        [SerializeField] private string _gettingReadyText = "Getting ready";
        [SerializeField] private string _listeningText = "Listening";
        [SerializeField] private string _hearingText = "Hearing you";
        [SerializeField] private string _thinkingText = "Thinking";
        [SerializeField] private string _speakingText = "Speaking";
        [SerializeField] private string _micOffText = "Microphone off";

        [Header("Colours")]
        [SerializeField] private Color _listenColor = new Color(0.37f, 0.85f, 0.5f);
        [SerializeField] private Color _waitColor = new Color(0.75f, 0.77f, 0.8f);
        [SerializeField] private Color _speakColor = new Color(0.4f, 0.65f, 1f);
        [SerializeField] private Color _offColor = new Color(0.98f, 0.42f, 0.36f);
        [SerializeField] private Color _backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.72f);

        [Header("Place")]
        [SerializeField, Min(0.3f)] private float _distance = 1.1f;
        [Tooltip("Degrees above the centre of the view.")]
        [SerializeField, Range(0f, 35f)] private float _upAngle = 18f;
        [SerializeField, Min(0f)] private float _followSmoothTime = 0.2f;
        [Tooltip("A new state is shown only after it held this long (no flicker between Listening and Hearing you).")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.15f;

        private const float Width = 190f;
        private const float Height = 52f;
        private const float IconSize = 34f;

        private Canvas _canvas;
        private TMP_Text _word;
        private GameObject[] _icons;
        private RectTransform[] _bars;
        private Image[] _dots;
        private RectTransform _spinner;
        private TalkState _shown;
        private TalkState _candidate;
        private float _candidateSince;
        private bool _visible;
        private bool _hasState;
        private Vector3 _direction;

        /// <summary>The state on the HUD now (for tests).</summary>
        public TalkState Shown => _shown;
        /// <summary>The HUD is visible (for tests).</summary>
        public bool IsVisible => _visible;
        /// <summary>The word on the HUD (for tests).</summary>
        public string Word => _word != null ? _word.text : "";

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            Build();
            _canvas.enabled = false;
        }

        private void LateUpdate()
        {
            var show = _flow != null && _flow.Current == PrototypeFlow.Stage.Talking && _npc != null && !_npc.HasEnded;
            if (show != _visible)
            {
                _visible = show;
                _canvas.enabled = show;
                _hasState = false;
                if (show)
                    Follow(true);
            }
            if (!show)
                return;
            UpdateState();
            Animate();
            Follow(false);
        }

        private void UpdateState()
        {
            var mic = _voice != null && _voice.isActiveAndEnabled ? _voice.Current : VoiceActivityTalk.State.Ready;
            var state = TalkStatus.From(_npc.IsSpeaking, _npc.Busy, _npc.ConversationSeconds > 0f, mic);
            if (!_hasState)
            {
                _hasState = true;
                _candidate = state;
                Show(state);
                return;
            }
            if (state != _candidate)
            {
                _candidate = state;
                _candidateSince = Time.unscaledTime;
            }
            if (_candidate != _shown && Time.unscaledTime - _candidateSince >= _holdSeconds)
                Show(_candidate);
        }

        private void Show(TalkState state)
        {
            _shown = state;
            for (var i = 0; i < _icons.Length; i++)
                _icons[i].SetActive(i == (int)state);
            _word.text = state switch
            {
                TalkState.GettingReady => _gettingReadyText,
                TalkState.Listening => _listeningText,
                TalkState.HearingYou => _hearingText,
                TalkState.Thinking => _thinkingText,
                TalkState.Speaking => _speakingText,
                _ => _micOffText,
            };
            _word.color = ColorOf(state);
        }

        private Color ColorOf(TalkState state) => state switch
        {
            TalkState.Listening or TalkState.HearingYou => _listenColor,
            TalkState.Speaking => _speakColor,
            TalkState.MicrophoneOff => _offColor,
            _ => _waitColor,
        };

        /// <summary>Small movements: the bars while hearing, the dots while thinking, the ring while getting ready.</summary>
        private void Animate()
        {
            var t = Time.unscaledTime;
            switch (_shown)
            {
                case TalkState.HearingYou:
                    for (var i = 0; i < _bars.Length; i++)
                    {
                        var size = _bars[i].sizeDelta;
                        size.y = Mathf.Lerp(10f, IconSize, 0.5f + 0.5f * Mathf.Sin(t * 9f + i * 1.7f));
                        _bars[i].sizeDelta = size;
                    }
                    break;
                case TalkState.Thinking:
                    for (var i = 0; i < _dots.Length; i++)
                    {
                        var c = _dots[i].color;
                        c.a = 0.35f + 0.65f * Mathf.Clamp01(Mathf.Sin(t * 4f - i * 0.9f));
                        _dots[i].color = c;
                    }
                    break;
                case TalkState.GettingReady:
                    _spinner.localRotation = Quaternion.Euler(0f, 0f, -t * 180f);
                    break;
            }
        }

        /// <summary>Top centre of the view, following the head with a little smoothing.</summary>
        private void Follow(bool snap)
        {
            if (_camera == null)
                return;
            var target = _camera.rotation * Quaternion.Euler(-_upAngle, 0f, 0f) * Vector3.forward;
            _direction = snap || _followSmoothTime <= 0f
                ? target
                : Vector3.Slerp(_direction, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime / _followSmoothTime));
            var position = _camera.position + _direction * _distance;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - _camera.position, _camera.up));
        }

        // ---- Building the UI (once, in Awake) ----

        private void Build()
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Width, Height);
            var background = AddImage(rect, "Background", _rounded, _backgroundColor, Vector2.zero, new Vector2(Width, Height));
            background.type = Image.Type.Sliced;

            _word = new GameObject("Word", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            _word.rectTransform.SetParent(rect, false);
            _word.rectTransform.anchoredPosition = new Vector2(IconSize * 0.5f + 6f, 0f);
            _word.rectTransform.sizeDelta = new Vector2(Width - IconSize - 30f, Height);
            _word.fontSize = 20f;
            _word.alignment = TextAlignmentOptions.MidlineLeft;
            _word.textWrappingMode = TextWrappingModes.NoWrap;
            if (_textMaterial != null)
                _word.fontSharedMaterial = _textMaterial;

            var iconCenter = new Vector2(-Width * 0.5f + 14f + IconSize * 0.5f, 0f);
            _icons = new GameObject[6];
            _icons[(int)TalkState.GettingReady] = Spinner(rect, iconCenter);
            _icons[(int)TalkState.Listening] = Ring(rect, "Icon Listening", iconCenter, _listenColor);
            _icons[(int)TalkState.HearingYou] = Bars(rect, iconCenter);
            _icons[(int)TalkState.Thinking] = Dots(rect, iconCenter);
            _icons[(int)TalkState.Speaking] = Bubble(rect, iconCenter);
            _icons[(int)TalkState.MicrophoneOff] = MicOff(rect, iconCenter);
        }

        private GameObject Group(RectTransform parent, string name, Vector2 center)
        {
            var group = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)group.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            group.SetActive(false);
            return group;
        }

        private GameObject Ring(RectTransform parent, string name, Vector2 center, Color color)
        {
            var group = Group(parent, name, center);
            var rect = (RectTransform)group.transform;
            AddImage(rect, "Outer", _circle, color, Vector2.zero, new Vector2(IconSize, IconSize));
            AddImage(rect, "Inner", _circle, Opaque(_backgroundColor), Vector2.zero, new Vector2(IconSize - 10f, IconSize - 10f));
            return group;
        }

        private GameObject Spinner(RectTransform parent, Vector2 center)
        {
            var group = Ring(parent, "Icon Getting Ready", center, _waitColor);
            _spinner = (RectTransform)group.transform;
            // A gap in the ring, so the turning is visible.
            AddImage(_spinner, "Gap", null, Opaque(_backgroundColor), new Vector2(IconSize * 0.25f, IconSize * 0.25f), new Vector2(IconSize * 0.5f, IconSize * 0.5f));
            _spinner.GetChild(1).SetAsLastSibling(); // the inner circle stays on top of the gap
            return group;
        }

        private GameObject Bars(RectTransform parent, Vector2 center)
        {
            var group = Group(parent, "Icon Hearing You", center);
            var rect = (RectTransform)group.transform;
            _bars = new RectTransform[3];
            for (var i = 0; i < 3; i++)
                _bars[i] = AddImage(rect, $"Bar {i}", _rounded, _listenColor, new Vector2((i - 1) * 11f, 0f), new Vector2(7f, IconSize)).rectTransform;
            return group;
        }

        private GameObject Dots(RectTransform parent, Vector2 center)
        {
            var group = Group(parent, "Icon Thinking", center);
            var rect = (RectTransform)group.transform;
            _dots = new Image[3];
            for (var i = 0; i < 3; i++)
                _dots[i] = AddImage(rect, $"Dot {i}", _circle, _waitColor, new Vector2((i - 1) * 11f, 0f), new Vector2(8f, 8f));
            return group;
        }

        private GameObject Bubble(RectTransform parent, Vector2 center)
        {
            var group = Group(parent, "Icon Speaking", center);
            var rect = (RectTransform)group.transform;
            var bubble = AddImage(rect, "Bubble", _rounded, _speakColor, new Vector2(0f, 3f), new Vector2(IconSize, IconSize * 0.7f));
            bubble.type = Image.Type.Sliced;
            var tail = AddImage(rect, "Tail", null, _speakColor, new Vector2(-8f, -10f), new Vector2(8f, 8f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            for (var i = 0; i < 2; i++)
                AddImage(rect, $"Line {i}", null, Opaque(_backgroundColor), new Vector2(0f, 7f - i * 8f), new Vector2(IconSize * 0.6f - i * 6f, 3f));
            return group;
        }

        private GameObject MicOff(RectTransform parent, Vector2 center)
        {
            var group = Ring(parent, "Icon Microphone Off", center, _offColor);
            var slash = AddImage((RectTransform)group.transform, "Slash", null, _offColor, Vector2.zero, new Vector2(IconSize, 4f));
            slash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return group;
        }

        private Image AddImage(RectTransform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (_imageMaterial != null)
                image.material = _imageMaterial;
            return image;
        }

        private static Color Opaque(Color color) => new Color(color.r, color.g, color.b, 1f);
    }
}
