using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Pov;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// A small GPS at the top of the view, just under the talk status line (<see cref="TalkStatusHud"/>): a dark rounded
    /// panel with the ward plan around the player, turned with the head (the player's arrow points up), the target dot, a
    /// route along the corridors (<see cref="WardNavigation.Route"/>) or, when the target is outside the window, an arrow on
    /// the edge that points to it, and the target's name under the window.
    /// <list type="bullet">
    /// <item>Visible in the nurse view while the shift has a target. Hidden while the mode panel at the start shows, in the
    /// patient view, while the view fades or is black (ending card), and during the debrief. While the patient speaks it
    /// fades to 40%.</item>
    /// <item>Drawn on top of the world with the overlay materials of the emotion HUD; the window clips the plan with a
    /// stencil <see cref="Mask"/> (the overlay shader has stencil support, no <c>_ClipRect</c> for RectMask2D).</item>
    /// <item>Built once in Awake from the data (like the talk status HUD). Per frame only transforms change: no allocations.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [DefaultExecutionOrder(100)] // after the talk status HUD has moved (it sits under it)
    public class GpsMinimap : MonoBehaviour
    {
        [Header("Reads")]
        [SerializeField] private WardNavigation _navigation;
        [SerializeField] private Transform _camera;
        [SerializeField] private PovController _pov;
        [SerializeField] private ScreenFade _fade;
        [SerializeField] private EndingCard _endingCard;
        [SerializeField] private PrototypeFlow _flow;
        [Tooltip("Optional: the patient. While he speaks the minimap fades to Speaking Alpha.")]
        [SerializeField] private AiNpc _npc;
        [Tooltip("Optional: the talk status line. While it shows, the minimap sits right under it.")]
        [SerializeField] private TalkStatusHud _statusHud;
        [Tooltip("Optional: the mode panel at the start. While it shows, the minimap is hidden (it would sit on its title).")]
        [SerializeField] private Session.SessionModeMenu _modeMenu;

        [Header("Look (set by the scene builder)")]
        [SerializeField] private Material _imageMaterial;
        [SerializeField] private Material _textMaterial;
        [SerializeField] private Sprite _circle;
        [SerializeField] private Sprite _rounded;

        [Header("Colours")]
        [SerializeField] private Color _backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.72f);
        [SerializeField] private Color _playerColor = new Color(1f, 0.5f, 0.05f);
        [SerializeField] private Color _targetColor = new Color(0.37f, 0.85f, 0.5f);
        [SerializeField] private Color _roomColor = new Color(0.55f, 0.6f, 0.68f, 0.9f);
        [SerializeField] private Color _otherRoomColor = new Color(0.27f, 0.3f, 0.36f, 0.9f);
        [SerializeField] private Color _corridorColor = new Color(0.4f, 0.43f, 0.48f, 0.9f);

        [Header("Size and place")]
        [Tooltip("Canvas units (mm) per plan metre: 9 shows about 16 m across.")]
        [SerializeField, Min(1f)] private float _unitsPerMetre = 9f;
        [SerializeField, Min(0.3f)] private float _distance = 1.1f;
        [Tooltip("Degrees above the centre of the view when the talk status line is hidden.")]
        [SerializeField, Range(0f, 35f)] private float _upAngle = 13f;
        [Tooltip("Gap under the talk status line (metres).")]
        [SerializeField, Min(0f)] private float _gapUnderStatus = 0.014f;
        [SerializeField, Min(0f)] private float _followSmoothTime = 0.2f;

        [Header("While the patient speaks")]
        [SerializeField, Range(0f, 1f)] private float _speakingAlpha = 0.4f;
        [SerializeField, Min(0.01f)] private float _alphaSeconds = 0.25f;

        private const float Width = 150f;
        private const float Height = 112f;
        private const float Inset = 4f;
        private const float LabelHeight = 22f;
        private const float RouteThickness = 3f;
        private const float EdgeMargin = 8f;

        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _window;
        private RectTransform _content;
        private RectTransform _targetDot;
        private RectTransform _edgeArrow;
        private RectTransform[] _segments;
        private TMP_Text _label;
        private Vector2 _windowHalf;
        private int _routeVersion = -1;
        private int _segmentsShown;
        private bool _visible;
        private Vector3 _direction;
        private bool _subscribed;

        /// <summary>The minimap is visible (for tests).</summary>
        public bool IsVisible => _visible;
        /// <summary>The current alpha (1, or Speaking Alpha while the patient speaks).</summary>
        public float Alpha => _group != null ? _group.alpha : 1f;
        /// <summary>The target's name under the window (for tests).</summary>
        public string TargetText => _label != null ? _label.text : "";
        /// <summary>The target is outside the window and the edge arrow points to it (for tests).</summary>
        public bool EdgeArrowShown => _edgeArrow != null && _edgeArrow.gameObject.activeSelf;
        /// <summary>Route segments on the minimap now (for tests).</summary>
        public int SegmentsShown => _segmentsShown;
        /// <summary>The panel (for tests: where it is in the view).</summary>
        public RectTransform Panel => (RectTransform)transform;

        /// <summary>The rule for showing the minimap (for tests).</summary>
        public static bool ShouldShow(bool hasTarget, bool patientView, bool fading, bool endingCard, bool debrief) =>
            hasTarget && !patientView && !fading && !endingCard && !debrief;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _group = GetComponent<CanvasGroup>();
            if (_group == null)
                _group = gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;
            if (_navigation == null)
                _navigation = FindAnyObjectByType<WardNavigation>();
            if (_camera == null && Camera.main != null)
                _camera = Camera.main.transform;
            Build();
            _canvas.enabled = false;
        }

        private void OnEnable()
        {
            if (_navigation != null && !_subscribed)
            {
                _navigation.TargetChanged += OnTargetChanged;
                _subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (_navigation != null && _subscribed)
            {
                _navigation.TargetChanged -= OnTargetChanged;
                _subscribed = false;
            }
        }

        private void Start() => OnTargetChanged(_navigation != null ? _navigation.TargetIndex : -1);

        private void LateUpdate()
        {
            var show = _navigation != null && _navigation.Data != null && (_modeMenu == null || !_modeMenu.IsShown) && ShouldShow(_navigation.HasTarget,
                _pov != null && (_pov.Mode == PovMode.Patient || _pov.IsSwitching),
                _fade != null && _fade.Alpha > 0.01f,
                _endingCard != null && _endingCard.IsShown,
                _flow != null && _flow.Current == PrototypeFlow.Stage.Debrief);
            if (show != _visible)
            {
                _visible = show;
                _canvas.enabled = show;
                if (show)
                {
                    _group.alpha = TargetAlpha();
                    Follow(true);
                }
            }
            if (!show)
                return;
            var alpha = Mathf.MoveTowards(_group.alpha, TargetAlpha(), Time.unscaledDeltaTime / _alphaSeconds);
            if (!Mathf.Approximately(alpha, _group.alpha))
                _group.alpha = alpha;
            Follow(false);
            UpdateMap();
        }

        private float TargetAlpha() => _npc != null && _npc.IsSpeaking ? _speakingAlpha : 1f;

        /// <summary>
        /// Under the talk status line while it shows (same orientation, so the two never overlap), else at the top of the
        /// view, following the head with a little smoothing.
        /// </summary>
        private void Follow(bool snap)
        {
            if (_camera == null)
                return;
            if (_statusHud != null && _statusHud.IsVisible)
            {
                var status = (RectTransform)_statusHud.transform;
                var down = status.rect.height * 0.5f * status.lossyScale.y + _gapUnderStatus + Height * 0.5f * transform.lossyScale.y;
                var position = status.position - status.up * down;
                transform.SetPositionAndRotation(position, status.rotation);
                _direction = (position - _camera.position).normalized;
                return;
            }
            var target = _camera.rotation * Quaternion.Euler(-_upAngle, 0f, 0f) * Vector3.forward;
            _direction = snap || _followSmoothTime <= 0f || _direction.sqrMagnitude < 0.5f
                ? target
                : Vector3.Slerp(_direction, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime / _followSmoothTime));
            var at = _camera.position + _direction * _distance;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - _camera.position, _camera.up));
        }

        /// <summary>Turns and moves the plan under the player, the route and the edge arrow.</summary>
        private void UpdateMap()
        {
            var data = _navigation.Data;
            var forward = WardPlanDrawing.PlanDirectionToUi(_navigation.PlayerPlanForward);
            var heading = Mathf.Atan2(forward.x, forward.y) * Mathf.Rad2Deg; // clockwise from the top of the plan
            var rotation = Quaternion.Euler(0f, 0f, heading);
            var player = WardPlanDrawing.PlanToUi(data, _navigation.PlayerPlan, _unitsPerMetre);
            _content.localRotation = rotation;
            _content.localPosition = -(rotation * player);

            var route = _navigation.Route;
            if (route != null && _navigation.RouteVersion != _routeVersion)
            {
                _routeVersion = _navigation.RouteVersion;
                _segmentsShown = Mathf.Min(Mathf.Max(0, route.Count - 1), _segments.Length);
                for (var i = 0; i < _segments.Length; i++)
                {
                    var shown = i < _segmentsShown;
                    if (_segments[i].gameObject.activeSelf != shown)
                        _segments[i].gameObject.SetActive(shown);
                    if (shown && i > 0)
                        Segment(_segments[i], route.Point(i), route.Point(i + 1));
                }
            }
            // The first segment starts at the player, who moves every frame.
            if (route != null && _segmentsShown > 0)
                Segment(_segments[0], route.Point(0), route.Point(1));

            if (!_navigation.HasTarget)
                return;
            var target = (Vector2)(rotation * WardPlanDrawing.PlanToUi(data, _navigation.Target.Plan, _unitsPerMetre)) + (Vector2)_content.localPosition;
            var outside = Mathf.Abs(target.x) > _windowHalf.x - EdgeMargin || Mathf.Abs(target.y) > _windowHalf.y - EdgeMargin;
            if (_edgeArrow.gameObject.activeSelf != outside)
                _edgeArrow.gameObject.SetActive(outside);
            if (!outside)
                return;
            var scale = Mathf.Min((_windowHalf.x - EdgeMargin) / Mathf.Max(0.001f, Mathf.Abs(target.x)),
                                  (_windowHalf.y - EdgeMargin) / Mathf.Max(0.001f, Mathf.Abs(target.y)));
            _edgeArrow.anchoredPosition = target * scale;
            _edgeArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(target.y, target.x) * Mathf.Rad2Deg - 90f);
        }

        private void Segment(RectTransform segment, Vector2 fromPlan, Vector2 toPlan)
        {
            var data = _navigation.Data;
            var from = WardPlanDrawing.PlanToUi(data, fromPlan, _unitsPerMetre);
            var to = WardPlanDrawing.PlanToUi(data, toPlan, _unitsPerMetre);
            var delta = to - from;
            segment.anchoredPosition = from;
            segment.sizeDelta = new Vector2(delta.magnitude + RouteThickness, RouteThickness);
            segment.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private void OnTargetChanged(int target)
        {
            if (_navigation == null || _targetDot == null)
                return;
            var has = _navigation.HasTarget;
            _targetDot.gameObject.SetActive(has);
            if (has)
                _targetDot.anchoredPosition = WardPlanDrawing.PlanToUi(_navigation.Data, _navigation.Target.Plan, _unitsPerMetre);
            else
                _edgeArrow.gameObject.SetActive(false);
            _label.text = has ? _navigation.TargetLabel : "";
            _routeVersion = -1;
        }

        // ---- Building the UI (once, in Awake) ----

        private void Build()
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Width, Height);
            var background = WardPlanDrawing.Box(rect, "Background", Vector2.zero, new Vector2(Width, Height), _backgroundColor, _rounded, _imageMaterial);
            background.type = Image.Type.Sliced;

            // The window: a stencil mask over the plan (the mask graphic itself is not drawn).
            var windowSize = new Vector2(Width - Inset * 2f, Height - Inset * 2f - LabelHeight);
            var windowImage = WardPlanDrawing.Box(rect, "Window", new Vector2(0f, LabelHeight * 0.5f), windowSize, Color.white, null, _imageMaterial);
            windowImage.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _window = windowImage.rectTransform;
            _windowHalf = windowSize * 0.5f;

            _content = new GameObject("Content (turns with the head)", typeof(RectTransform)).GetComponent<RectTransform>();
            _content.SetParent(_window, false);
            _content.sizeDelta = Vector2.zero;
            if (_navigation != null && _navigation.Data != null)
            {
                var style = new WardPlanStyle
                {
                    UnitsPerMetre = _unitsPerMetre,
                    WallGap = 0.3f,
                    PatientRoom = _roomColor,
                    CoreRoom = _otherRoomColor,
                    Corridor = _corridorColor,
                    Fixture = _otherRoomColor,
                    Door = _corridorColor,
                    Labels = false,
                    ImageMaterial = _imageMaterial,
                };
                WardPlanDrawing.Draw(_content, _navigation.Data, style);
                _segments = new RectTransform[Mathf.Max(1, _navigation.Data.Nodes.Length + 1)];
            }
            else
                _segments = new RectTransform[1];
            for (var i = 0; i < _segments.Length; i++)
            {
                var segment = WardPlanDrawing.Box(_content, $"Route {i}", Vector2.zero, new Vector2(1f, RouteThickness), _targetColor, null, _imageMaterial);
                segment.rectTransform.pivot = new Vector2(0f, 0.5f); // starts at its first point
                segment.gameObject.SetActive(false);
                _segments[i] = segment.rectTransform;
            }
            _targetDot = WardPlanDrawing.Box(_content, "Target", Vector2.zero, new Vector2(11f, 11f), _targetColor, _circle, _imageMaterial).rectTransform;
            _targetDot.gameObject.SetActive(false);

            // The player: always in the middle, pointing up (the plan turns under it).
            WardPlanDrawing.Box(_window, "Player Outline", Vector2.zero, new Vector2(13f, 13f), Opaque(_backgroundColor), _circle, _imageMaterial);
            var nose = WardPlanDrawing.Box(_window, "Player Nose", new Vector2(0f, 4.5f), new Vector2(7f, 7f), _playerColor, null, _imageMaterial);
            nose.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            WardPlanDrawing.Box(_window, "Player", Vector2.zero, new Vector2(10f, 10f), _playerColor, _circle, _imageMaterial);

            // The edge arrow: a chevron that points up, turned toward the target.
            _edgeArrow = new GameObject("Edge Arrow (target outside)", typeof(RectTransform)).GetComponent<RectTransform>();
            _edgeArrow.SetParent(_window, false);
            _edgeArrow.sizeDelta = new Vector2(16f, 12f);
            var left = WardPlanDrawing.Box(_edgeArrow, "Left", new Vector2(-3.5f, -0.5f), new Vector2(10.5f, 3.5f), _targetColor, null, _imageMaterial);
            left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var right = WardPlanDrawing.Box(_edgeArrow, "Right", new Vector2(3.5f, -0.5f), new Vector2(10.5f, 3.5f), _targetColor, null, _imageMaterial);
            right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            _edgeArrow.gameObject.SetActive(false);

            // The target's name under the window.
            _label = WardPlanDrawing.Label(rect, "Target Name", "", new Vector2(0f, -Height * 0.5f + Inset + LabelHeight * 0.5f - 1f),
                15f, _targetColor, FontStyles.Bold, _textMaterial);
            _label.rectTransform.sizeDelta = new Vector2(Width - Inset * 2f, LabelHeight);
        }

        private static Color Opaque(Color color) => new Color(color.r, color.g, color.b, 1f);
    }
}
