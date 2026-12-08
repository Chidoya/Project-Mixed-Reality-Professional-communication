using TMPro;
using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// The live dots of the floor plan on the corridor wall (drawn by the scene builder from <see cref="WardNavigationData"/>):
    /// the orange "You are here" dot follows the player smoothly, the green target dot and the target name in the legend
    /// follow the goal of the shift (<see cref="WardNavigation.TargetChanged"/>). Per frame only the dot's position is set:
    /// no allocations; the text changes only with the target.
    /// </summary>
    public class WardMap : MonoBehaviour
    {
        [SerializeField] private WardNavigation _navigation;
        [SerializeField] private WardNavigationData _data;
        [Tooltip("The plan's RectTransform: origin in the middle of the plan (WardPlanDrawing).")]
        [SerializeField] private RectTransform _plan;
        [SerializeField, Min(1f)] private float _unitsPerMetre = 28f;

        [Header("Dots")]
        [SerializeField] private RectTransform _playerDot;
        [SerializeField] private RectTransform _targetDot;
        [Tooltip("The target's name (in the legend).")]
        [SerializeField] private TMP_Text _targetLabel;
        [SerializeField] private string _noTargetText = "-";

        [Header("Movement")]
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;
        [Tooltip("A jump longer than this (plan metres, e.g. a teleport) moves the dot at once.")]
        [SerializeField, Min(0.5f)] private float _snapDistance = 4f;

        private Vector2 _dotPlan;
        private Vector2 _velocity;
        private bool _placed;
        private bool _subscribed;

        public WardNavigation Navigation => _navigation;
        /// <summary>Where the "You are here" dot is now (plan metres).</summary>
        public Vector2 PlayerDotPlan => _dotPlan;
        public RectTransform PlayerDot => _playerDot;
        public RectTransform TargetDot => _targetDot;
        public bool TargetShown => _targetDot != null && _targetDot.gameObject.activeSelf;
        public string TargetText => _targetLabel != null ? _targetLabel.text : "";

        /// <summary>A plan point in the map's plan RectTransform.</summary>
        public Vector2 PlanToLocal(Vector2 plan) => WardPlanDrawing.PlanToUi(_data, plan, _unitsPerMetre);

        /// <summary>A point of the map's plan RectTransform back on the plan.</summary>
        public Vector2 LocalToPlan(Vector2 local) =>
            new Vector2(local.x / _unitsPerMetre + _data.PlanSize.x * 0.5f, _data.PlanSize.y * 0.5f - local.y / _unitsPerMetre);

        private void Awake()
        {
            if (_navigation == null)
                _navigation = FindAnyObjectByType<WardNavigation>();
            if (_data == null && _navigation != null)
                _data = _navigation.Data;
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
            if (_navigation == null || _data == null || _playerDot == null)
                return;
            var target = Clamp(_navigation.PlayerPlan);
            if (!_placed || (target - _dotPlan).sqrMagnitude > _snapDistance * _snapDistance || _smoothTime <= 0f)
            {
                _dotPlan = target;
                _velocity = Vector2.zero;
                _placed = true;
            }
            else
                _dotPlan = Vector2.SmoothDamp(_dotPlan, target, ref _velocity, _smoothTime, Mathf.Infinity, Time.deltaTime);
            _playerDot.anchoredPosition = PlanToLocal(_dotPlan);
        }

        private void OnTargetChanged(int target)
        {
            var has = _navigation != null && _navigation.HasTarget && _data != null;
            if (_targetDot != null)
            {
                _targetDot.gameObject.SetActive(has);
                if (has)
                    _targetDot.anchoredPosition = PlanToLocal(_navigation.Target.Plan);
            }
            if (_targetLabel != null)
                _targetLabel.text = has ? _navigation.TargetLabel : _noTargetText;
        }

        private Vector2 Clamp(Vector2 plan) =>
            new Vector2(Mathf.Clamp(plan.x, 0f, _data.PlanSize.x), Mathf.Clamp(plan.y, 0f, _data.PlanSize.y));
    }
}
