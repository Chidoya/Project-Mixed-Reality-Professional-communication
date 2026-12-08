using System;
using ProCommVR.AiTalk;
using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// Where the player is on the ward plan and where the shift wants the player to go, for the live wall map
    /// (<see cref="WardMap"/>) and the GPS minimap (<see cref="GpsMinimap"/>). One per scene.
    /// <list type="bullet">
    /// <item>Target: before the shift the reception desk; while the task runs the room of the task
    /// (<c>room_&lt;Room&gt;</c>, e.g. room_1A); after the conversation (to the doctor, debrief) the doctor; after the
    /// debrief (shift report, shift finished) the reception desk again. Read from <see cref="AiShift"/> and
    /// <see cref="PrototypeFlow"/> only when one of them changes stage; <see cref="TargetChanged"/> is raised only on a change.</item>
    /// <item>Player: the camera on the plan, every frame (no allocations).</item>
    /// <item>Route: <see cref="WardRoute"/>, rebuilt only when the target or the best first node changes.</item>
    /// </list>
    /// The targets, their labels and the route graph are data (<see cref="WardNavigationData"/>).
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class WardNavigation : MonoBehaviour
    {
        [SerializeField] private WardNavigationData _data;
        [SerializeField] private AiShift _shift;
        [SerializeField] private PrototypeFlow _flow;
        [Tooltip("The player's head (the XR camera). Empty: the main camera.")]
        [SerializeField] private Transform _head;

        [Header("Target ids in the data")]
        [SerializeField] private string _receptionId = "reception";
        [Tooltip("Before the room of the task, e.g. room_ + 1A.")]
        [SerializeField] private string _roomPrefix = "room_";
        [SerializeField] private string _doctorId = "doctor";

        private WardRoute _route;
        private int _receptionIndex = -1;
        private int _doctorIndex = -1;
        private int _roomIndex = -1;
        private bool _subscribed;

        /// <summary>Raised with the new target index (-1: none) when the target changes.</summary>
        public event Action<int> TargetChanged;

        public WardNavigationData Data => _data;
        public int TargetIndex { get; private set; } = -1;
        public bool HasTarget => _data != null && TargetIndex >= 0;
        public WardTarget Target => HasTarget ? _data.Targets[TargetIndex] : default;
        public string TargetId => HasTarget ? _data.Targets[TargetIndex].Id : "";
        public string TargetLabel => HasTarget ? _data.Targets[TargetIndex].Label : "";

        /// <summary>The player's head on the plan (metres).</summary>
        public Vector2 PlayerPlan { get; private set; }

        /// <summary>Where the player looks, on the plan (normalized; plan x to the right, y down).</summary>
        public Vector2 PlayerPlanForward { get; private set; } = new Vector2(0f, -1f);

        /// <summary>The walkable area the player is in (-1: none).</summary>
        public int PlayerArea { get; private set; } = -1;

        /// <summary>The route from the player to the target (empty without a target).</summary>
        public WardRoute Route => _route;

        /// <summary>Goes up every time the route points are rebuilt (not when only the player moves).</summary>
        public int RouteVersion { get; private set; }

        private void Awake()
        {
            if (_head == null && Camera.main != null)
                _head = Camera.main.transform;
            if (_shift == null)
                _shift = FindAnyObjectByType<AiShift>();
            if (_flow == null)
                _flow = FindAnyObjectByType<PrototypeFlow>();
            if (_data == null)
            {
                Debug.LogWarning("[ProCommVR] WardNavigation has no data: no live map or GPS.", this);
                return;
            }
            _route = new WardRoute(_data);
            _receptionIndex = _data.FindTarget(_receptionId);
            _doctorIndex = _data.FindTarget(_doctorId);
        }

        private void OnEnable()
        {
            if (_subscribed)
                return;
            if (_shift != null)
                _shift.StageChanged += OnShiftStage;
            if (_flow != null)
                _flow.StageChanged += OnFlowStage;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;
            if (_shift != null)
                _shift.StageChanged -= OnShiftStage;
            if (_flow != null)
                _flow.StageChanged -= OnFlowStage;
            _subscribed = false;
        }

        private void Start()
        {
            if (_data == null)
                return;
            // The room of the task (data of the shift): looked up once, the task list does not change while playing.
            if (_shift != null && _shift.TaskCount > 0)
            {
                _roomIndex = _data.FindTarget(_roomPrefix + _shift.Task(0).Room);
                if (_roomIndex < 0)
                    Debug.LogWarning($"[ProCommVR] WardNavigation: no target '{_roomPrefix}{_shift.Task(0).Room}' in {_data.name}.", this);
            }
            UpdatePlayer();
            Refresh();
        }

        private void Update()
        {
            if (_data == null)
                return;
            UpdatePlayer();
            UpdateRoute(false);
        }

        private void OnShiftStage(AiShift.ShiftStage stage) => Refresh();

        private void OnFlowStage(PrototypeFlow.Stage stage) => Refresh();

        /// <summary>The target for the current stage of the shift and the flow.</summary>
        public int TargetFor(AiShift.ShiftStage? shift, PrototypeFlow.Stage? flow)
        {
            if (shift == AiShift.ShiftStage.Lobby || shift == AiShift.ShiftStage.Report || shift == AiShift.ShiftStage.Finished)
                return _receptionIndex;
            if (flow == PrototypeFlow.Stage.ToDoctor || flow == PrototypeFlow.Stage.Debrief)
                return _doctorIndex;
            if (flow == PrototypeFlow.Stage.Finished)
                return _receptionIndex;
            return _roomIndex;
        }

        /// <summary>Recomputes the target (called on every stage change of the shift or the flow).</summary>
        public void Refresh()
        {
            if (_data == null)
                return;
            var target = TargetFor(_shift != null ? _shift.Stage : (AiShift.ShiftStage?)null,
                                   _flow != null ? _flow.Current : (PrototypeFlow.Stage?)null);
            if (target == TargetIndex)
                return;
            TargetIndex = target;
            _route.SetTarget(target >= 0 ? _data.Targets[target].Node : -1);
            UpdateRoute(true);
            TargetChanged?.Invoke(target);
        }

        private void UpdatePlayer()
        {
            if (_head == null)
                return;
            PlayerPlan = _data.WorldToPlan(_head.position);
            var forward = _data.WorldDirectionToPlan(_head.forward);
            if (forward.sqrMagnitude < 0.0001f)
                forward = _data.WorldDirectionToPlan(_head.up); // looking straight down: the top of the head points ahead
            if (forward.sqrMagnitude > 0.0001f)
                PlayerPlanForward = forward.normalized;
            PlayerArea = _data.WalkableAreaAt(PlayerPlan);
        }

        private void UpdateRoute(bool force)
        {
            if (TargetIndex < 0)
                return;
            var start = _route.BestStart(PlayerPlan, PlayerArea);
            if (force || start != _route.StartNode)
            {
                _route.Build(PlayerPlan, start);
                RouteVersion++;
            }
            else
                _route.MovePlayer(PlayerPlan);
        }
    }
}
