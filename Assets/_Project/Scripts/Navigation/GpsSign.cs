using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Pov;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// The GPS at the top of the view, just under the talk status line (<see cref="TalkStatusHud"/>): a round blue road
    /// sign with a white arrow (the 3D model from Tools/Blender/gps_sign.py) and the target's name under it. The arrow
    /// only shows a direction: it turns in the plane of the sign towards the next point of the route along the corridors
    /// (<see cref="WardNavigation.Route"/>), seen from where the player looks. Up is straight ahead, right is turn right,
    /// down is turn around. Replaces the minimap (2026-12-15, Jalil).
    /// <list type="bullet">
    /// <item>Visible in the nurse view while the shift has a target. Hidden while the mode panel at the start shows, in the
    /// patient view, while the view fades or is black (ending card), and during the debrief. While the patient speaks it
    /// fades to 40%.</item>
    /// <item>The sign is drawn on top of the world (shader ProCommVR/Mesh Overlay, ZTest Always), the name with the overlay
    /// materials of the emotion HUD.</item>
    /// <item>Per frame only the sign's place and the arrow's rotation change: no allocations. The arrow aims at the first
    /// route point more than <see cref="_lookAhead"/> away, so it does not spin when the player walks over a point.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [DefaultExecutionOrder(100)] // after the talk status HUD has moved (it sits under it) and after WardNavigation
    public class GpsSign : MonoBehaviour
    {
        /// <summary>Panel width (canvas units: mm).</summary>
        public const float Width = 110f;
        /// <summary>The sign's diameter (mm).</summary>
        public const float SignDiameter = 64f;
        /// <summary>The name under the sign (mm).</summary>
        public const float LabelHeight = 20f;
        private const float Gap = 4f;
        /// <summary>Panel height: the sign, a gap, the name (mm).</summary>
        public const float Height = SignDiameter + Gap + LabelHeight;
        /// <summary>The middle of the sign in the panel (mm).</summary>
        public static Vector2 SignCentre => new Vector2(0f, Height * 0.5f - SignDiameter * 0.5f);

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        [Header("Reads")]
        [SerializeField] private WardNavigation _navigation;
        [SerializeField] private Transform _camera;
        [SerializeField] private PovController _pov;
        [SerializeField] private ScreenFade _fade;
        [SerializeField] private EndingCard _endingCard;
        [SerializeField] private PrototypeFlow _flow;
        [Tooltip("Optional: the patient. While he speaks the sign fades to Speaking Alpha.")]
        [SerializeField] private AiNpc _npc;
        [Tooltip("Optional: the talk status line. While it shows, the sign sits right under it.")]
        [SerializeField] private TalkStatusHud _statusHud;
        [Tooltip("Optional: the mode panel at the start. While it shows, the sign is hidden (it would sit on its title).")]
        [SerializeField] private Session.SessionModeMenu _modeMenu;

        [Header("The sign (set by the scene builder)")]
        [Tooltip("The white arrow of the 3D sign: turned around the middle of the sign, in its plane.")]
        [SerializeField] private Transform _arrow;
        [Tooltip("Every part of the sign (plate, rim, arrow): shown, hidden and faded together.")]
        [SerializeField] private Renderer[] _parts = new Renderer[0];
        [SerializeField] private Material _imageMaterial;
        [SerializeField] private Material _textMaterial;
        [SerializeField] private Sprite _rounded;

        [Header("The name under the sign")]
        [SerializeField] private Color _labelColor = Color.white;
        [SerializeField] private Color _labelBackground = new Color(0.08f, 0.09f, 0.11f, 0.72f);

        [Header("Size and place")]
        [SerializeField, Min(0.3f)] private float _distance = 1.1f;
        [Tooltip("Degrees above the centre of the view when the talk status line is hidden.")]
        [SerializeField, Range(0f, 35f)] private float _upAngle = 13f;
        [Tooltip("Gap under the talk status line (metres).")]
        [SerializeField, Min(0f)] private float _gapUnderStatus = 0.014f;
        [SerializeField, Min(0f)] private float _followSmoothTime = 0.2f;

        [Header("The arrow")]
        [Tooltip("Route points closer than this (plan metres) are passed: the arrow points to the next one.")]
        [SerializeField, Min(0f)] private float _lookAhead = 0.8f;
        [Tooltip("How fast the arrow turns to a new direction (seconds).")]
        [SerializeField, Min(0f)] private float _arrowSmoothTime = 0.12f;

        [Header("While the patient speaks")]
        [SerializeField, Range(0f, 1f)] private float _speakingAlpha = 0.4f;
        [SerializeField, Min(0.01f)] private float _alphaSeconds = 0.25f;

        private Canvas _canvas;
        private CanvasGroup _group;
        private TMP_Text _label;
        private Image _labelPanel;
        private MaterialPropertyBlock _block;
        private Quaternion _arrowRest;
        private Vector3 _arrowAxis;
        private float _arrowTurn;
        private float _aimTurn;
        private bool _snapArrow = true;
        private float _partsAlpha = -1f;
        private bool _visible;
        private Vector3 _direction;
        private bool _subscribed;

        /// <summary>The sign is visible (for tests).</summary>
        public bool IsVisible => _visible;
        /// <summary>The current alpha (1, or Speaking Alpha while the patient speaks).</summary>
        public float Alpha => _group != null ? _group.alpha : 1f;
        /// <summary>The target's name under the sign (for tests).</summary>
        public string TargetText => _label != null ? _label.text : "";
        /// <summary>The panel (for tests: where it is in the view).</summary>
        public RectTransform Panel => (RectTransform)transform;
        /// <summary>The arrow's direction now, in degrees from straight ahead (+ = to the right).</summary>
        public float ArrowTurn => _arrowTurn;
        /// <summary>Where the arrow is turning to: the next route point, in degrees from straight ahead (+ = to the right).</summary>
        public float AimTurn => _aimTurn;

        /// <summary>The rule for showing the sign (for tests).</summary>
        public static bool ShouldShow(bool hasTarget, bool patientView, bool fading, bool endingCard, bool debrief) =>
            hasTarget && !patientView && !fading && !endingCard && !debrief;

        /// <summary>
        /// The turn from a looking direction to an aim, on the floor (degrees, + = to the right). False when the aim is
        /// right under the player (closer than 0.2 m) or the direction has no part along the floor.
        /// </summary>
        public static bool TurnTo(Vector3 forward, Vector3 toAim, out float turn)
        {
            forward.y = 0f;
            toAim.y = 0f;
            turn = 0f;
            if (forward.sqrMagnitude < 0.0001f || toAim.sqrMagnitude < 0.04f)
                return false;
            turn = Vector3.SignedAngle(forward, toAim, Vector3.up);
            return true;
        }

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
            _block = new MaterialPropertyBlock();
            if (_arrow != null)
            {
                // The sign faces the eye along its +Z: the arrow turns around that axis, through its own origin (the
                // middle of the sign), whatever rotation the model has inside the panel.
                _arrowRest = _arrow.localRotation;
                _arrowAxis = Quaternion.Inverse(_arrow.rotation) * transform.forward;
            }
            BuildLabel();
            Show(false);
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
                Show(show);
                if (show)
                {
                    _group.alpha = TargetAlpha();
                    SetPartsAlpha(_group.alpha);
                    _snapArrow = true;
                    Follow(true);
                }
            }
            if (!show)
                return;
            var alpha = Mathf.MoveTowards(_group.alpha, TargetAlpha(), Time.unscaledDeltaTime / _alphaSeconds);
            if (!Mathf.Approximately(alpha, _group.alpha))
                _group.alpha = alpha;
            SetPartsAlpha(alpha);
            Follow(false);
            UpdateArrow();
        }

        private float TargetAlpha() => _npc != null && _npc.IsSpeaking ? _speakingAlpha : 1f;

        private void Show(bool show)
        {
            _canvas.enabled = show;
            foreach (var part in _parts)
            {
                if (part != null)
                    part.enabled = show;
            }
        }

        private void SetPartsAlpha(float alpha)
        {
            if (Mathf.Approximately(alpha, _partsAlpha))
                return;
            _partsAlpha = alpha;
            _block.SetFloat(AlphaId, alpha);
            foreach (var part in _parts)
            {
                if (part != null)
                    part.SetPropertyBlock(_block);
            }
        }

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

        /// <summary>Turns the arrow towards the next route point, seen from where the player looks.</summary>
        private void UpdateArrow()
        {
            var route = _navigation.Route;
            if (_arrow == null || _camera == null || route == null || route.Count < 2)
                return;
            var player = route.Point(0);
            var next = 1;
            var lookAhead = _lookAhead * _lookAhead;
            while (next < route.Count - 1 && (route.Point(next) - player).sqrMagnitude < lookAhead)
                next++;
            var toAim = _navigation.Data.PlanToWorld(route.Point(next)) - _camera.position;
            // Looking straight down the top of the head points ahead; straight up it points behind.
            var forward = _camera.forward;
            if (forward.x * forward.x + forward.z * forward.z < 0.0004f)
                forward = forward.y < 0f ? _camera.up : -_camera.up;
            if (!TurnTo(forward, toAim, out var turn))
                return;
            _aimTurn = turn;
            _arrowTurn = _snapArrow || _arrowSmoothTime <= 0f
                ? turn
                : Mathf.LerpAngle(_arrowTurn, turn, 1f - Mathf.Exp(-Time.unscaledDeltaTime / _arrowSmoothTime));
            _arrowTurn = Mathf.DeltaAngle(0f, _arrowTurn);
            _snapArrow = false;
            // The sign's +Z points away from the eye: a turn to the right is a clockwise turn as the player sees it.
            _arrow.localRotation = _arrowRest * Quaternion.AngleAxis(-_arrowTurn, _arrowAxis);
        }

        private void OnTargetChanged(int target)
        {
            if (_navigation == null || _label == null)
                return;
            var has = _navigation.HasTarget;
            _label.text = has ? _navigation.TargetLabel : "";
            _labelPanel.gameObject.SetActive(has);
            if (has)
                _labelPanel.rectTransform.sizeDelta = new Vector2(Mathf.Min(Width, _label.preferredWidth + 16f), LabelHeight);
            _snapArrow = true;
        }

        // ---- The name under the sign (built once, in Awake; the sign itself is built by the scene builder) ----

        private void BuildLabel()
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Width, Height);
            var y = -Height * 0.5f + LabelHeight * 0.5f;
            _labelPanel = WardPlanDrawing.Box(rect, "Target Name Background", new Vector2(0f, y), new Vector2(Width, LabelHeight),
                _labelBackground, _rounded, _imageMaterial);
            _labelPanel.type = Image.Type.Sliced;
            _labelPanel.pixelsPerUnitMultiplier = 0.6f; // rounder ends
            _labelPanel.gameObject.SetActive(false);
            _label = WardPlanDrawing.Label(rect, "Target Name", "", new Vector2(0f, y - 0.5f), 14f, _labelColor, FontStyles.Bold, _textMaterial);
            _label.rectTransform.sizeDelta = new Vector2(Width - 8f, LabelHeight);
        }
    }
}
