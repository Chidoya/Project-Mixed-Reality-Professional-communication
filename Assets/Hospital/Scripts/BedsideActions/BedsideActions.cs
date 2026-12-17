using System;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// bedside-actions: small things the student can do at the bed of the AI patient (give water, help him sit up).
    /// Since electric-beds-actions-in-order: "sit_up" is raising the electric bed (RaiseBedAction); raising it without his
    /// yes, lowering it, and the glass while he lies flat are events of their own (see OnBedRaised, OnBedLowered).
    /// An action only unlocks after the student offered it in words AND the patient accepted it (the AI server says so per
    /// turn: offered_action + accepts). Done, it is sent once to the AI server as an event (logged, no score) and the
    /// patient says a short reaction. A new conversation (Try again) locks everything again and puts him back.
    /// Built by BedsideActionsSetup (Liam); the action and event names are data in the scenario JSON ("actions", "events").
    /// </summary>
    public class BedsideActions : MonoBehaviour
    {
        [Serializable]
        public class Binding
        {
            [Tooltip("Action id from the scenario's \"actions\" (offered_action in a turn).")]
            public string Action;
            [Tooltip("Event sent to the AI server when it is done.")]
            public string Event;
            public BedsideAction Target;
        }

        [SerializeField] private AiNpc _npc;
        [SerializeField] private List<Binding> _bindings = new();

        [Header("electric-beds-actions-in-order (roadmap 34 + 36)")]
        [Tooltip("The electric bed of the room (optional): raised past half = sitting up, flat again = lying.")]
        [SerializeField] private ElectricBed _bed;
        [Tooltip("He sits on the edge of the bed (the getting_up start): the bed and the cup then do not ask him to lie or sit.")]
        [SerializeField] private SitUpAction _sitOnEdge;
        [Tooltip("The action that raising the bed completes (after his yes).")]
        [SerializeField] private string _raiseAction = "sit_up";
        [Tooltip("The action whose item he only takes when he is not lying flat.")]
        [SerializeField] private string _drinkAction = "give_water";
        [SerializeField] private string _raisedUnaskedEvent = "bed_raised_unasked";
        [SerializeField] private string _loweredEvent = "bed_lowered";
        [SerializeField] private string _whileLyingEvent = "water_while_lying";

        [Header("phone-on-nightstand (roadmap 50)")]
        [Tooltip("The interruption (turn.interruption.id) that unlocks the answer action: his phone rings.")]
        [SerializeField] private string _ringInterruption = "phone_ring";
        [Tooltip("The action unlocked by that interruption (handing him his ringing phone).")]
        [SerializeField] private string _answerAction = "answer_phone";

        private readonly HashSet<string> _done = new();
        // phone-on-nightstand: one item can serve two actions (his phone: video_call and answer_phone); the binding that
        // unlocked it decides which event its hand-over sends.
        private readonly Dictionary<BedsideAction, Binding> _unlockedBy = new();
        private readonly List<string> _sent = new();
        private bool _raisedUnasked;

        public IReadOnlyList<Binding> Bindings => _bindings;
        /// <summary>Events sent this conversation (for tests).</summary>
        public IReadOnlyCollection<string> Done => _done;
        /// <summary>Every event sent this conversation, in order, bed events included (for tests).</summary>
        public IReadOnlyList<string> Sent => _sent;
        public ElectricBed Bed => _bed;

        /// <summary>He lies flat in his bed: not raised, and not sitting on its edge.</summary>
        public bool LyingFlat => _bed != null && !_bed.IsRaised && !(_sitOnEdge != null && _sitOnEdge.IsSitting);

        public void Configure(AiNpc npc, IEnumerable<Binding> bindings, ElectricBed bed = null, SitUpAction sitOnEdge = null)
        {
            _npc = npc;
            _bindings = bindings.ToList();
            _bed = bed;
            _sitOnEdge = sitOnEdge;
        }

        private void OnEnable()
        {
            // Without an AI patient (tests) the bed and the cup still follow the rules; events are only recorded (Sent).
            if (_npc != null)
            {
                _npc.TurnApplied += OnTurn;
                _npc.ConversationStarting += ResetAll;
            }
            foreach (var target in _bindings.Where(b => b.Target != null).Select(b => b.Target).Distinct())
                target.Completed += OnCompleted;
            if (_bed != null)
            {
                _bed.RaisedPastHalf += OnBedRaised;
                _bed.Lowered += OnBedLowered;
            }
            if (Find(_drinkAction)?.Target is HandOverItem cup)
            {
                cup.CanHandOver = () => !LyingFlat;
                cup.Refused += OnDrinkRefused;
            }
        }

        private void OnDisable()
        {
            // Without an AI patient (tests) the bed and the cup still follow the rules; events are only recorded (Sent).
            if (_npc != null)
            {
                _npc.TurnApplied -= OnTurn;
                _npc.ConversationStarting -= ResetAll;
            }
            foreach (var target in _bindings.Where(b => b.Target != null).Select(b => b.Target).Distinct())
                target.Completed -= OnCompleted;
            if (_bed != null)
            {
                _bed.RaisedPastHalf -= OnBedRaised;
                _bed.Lowered -= OnBedLowered;
            }
            if (Find(_drinkAction)?.Target is HandOverItem cup)
            {
                cup.CanHandOver = null;
                cup.Refused -= OnDrinkRefused;
            }
        }

        private void Start() => ResetAll();

        private Binding Find(string action) => _bindings.FirstOrDefault(b => b.Action == action);

        private void Send(string eventName)
        {
            _sent.Add(eventName);
            if (_npc != null)
                _ = _npc.SendEvent(eventName);
        }

        /// <summary>
        /// Past half way up: with his yes that is helping him sit up (the action completes, helped_sit_up); without it, the
        /// nurse raised him unasked (bed_raised_unasked, once until he lies flat again). Not while he sits on the edge.
        /// </summary>
        private void OnBedRaised()
        {
            if (_sitOnEdge != null && _sitOnEdge.IsSitting)
                return;
            var raise = Find(_raiseAction)?.Target;
            if (raise != null && raise.IsUnlocked && raise.Complete())
                return; // OnCompleted sends helped_sit_up
            if (raise != null && raise.IsDone || _raisedUnasked)
                return;
            _raisedUnasked = true;
            Debug.Log($"[BedsideActions] the bed went up without his yes: event {_raisedUnaskedEvent}.", this);
            Send(_raisedUnaskedEvent);
        }

        /// <summary>Flat again: he lies down (bed_lowered); sitting up can be offered and done again.</summary>
        private void OnBedLowered()
        {
            if (_sitOnEdge != null && _sitOnEdge.IsSitting)
                return;
            var raise = Find(_raiseAction);
            if (raise?.Target != null && raise.Target.IsDone)
            {
                raise.Target.ResetAction();
                _done.Remove(raise.Event);
            }
            _raisedUnasked = false;
            Debug.Log($"[BedsideActions] the bed is flat again: event {_loweredEvent}.", this);
            Send(_loweredEvent);
        }

        /// <summary>The glass reached his hand while he lies flat: he asks to raise the bed first (water_while_lying).</summary>
        private void OnDrinkRefused(HandOverItem item)
        {
            Debug.Log($"[BedsideActions] the glass while he lies flat: event {_whileLyingEvent}.", this);
            Send(_whileLyingEvent);
        }

        private void OnTurn(AiTurn turn)
        {
            if (turn == null || turn.localFallback)
                return;
            // patient-interrupts: he asks for something himself (his glasses, a drink): that unlocks it at once
            if (turn.request != null && turn.request.Present && !string.IsNullOrEmpty(turn.request.action))
            {
                var asked = Find(turn.request.action);
                if (asked?.Target != null && !asked.Target.IsUnlocked)
                    Unlock(asked, "the patient asks for");
            }
            // phone-on-nightstand: his phone rings, so it may be handed to him (answer_phone)
            if (turn.interruption != null && turn.interruption.Present && turn.interruption.id == _ringInterruption)
            {
                var answer = Find(_answerAction);
                if (answer?.Target != null)
                    Unlock(answer, "his phone rings:");
            }
            if (!turn.accepts || string.IsNullOrEmpty(turn.offered_action))
                return;
            var binding = Find(turn.offered_action);
            if (binding?.Target != null)
                Unlock(binding, "the patient accepts");
        }

        /// <summary>
        /// Unlocks the binding's item and remembers which binding did. phone-on-nightstand: when he already holds the item
        /// because of another action (he answered his phone, then says yes to the video call), the action counts at once.
        /// </summary>
        private void Unlock(Binding binding, string why)
        {
            var target = binding.Target;
            if (target.IsDone)
            {
                if (_unlockedBy.TryGetValue(target, out var by) && by != binding && _done.Add(binding.Event))
                {
                    Debug.Log($"[BedsideActions] {why} {binding.Action}; he already holds it: event {binding.Event}.", this);
                    Send(binding.Event);
                }
                return;
            }
            _unlockedBy[target] = binding;
            Debug.Log($"[BedsideActions] {why} {binding.Action}: unlocked.", this);
            target.Unlock();
        }

        private void OnCompleted(BedsideAction action)
        {
            if (!_unlockedBy.TryGetValue(action, out var binding))
                binding = _bindings.FirstOrDefault(b => b.Target == action);
            if (binding == null || !_done.Add(binding.Event))
                return;
            Debug.Log($"[BedsideActions] {binding.Action} done: event {binding.Event}.", this);
            Send(binding.Event);
        }

        /// <summary>Everything locked, nothing done, the patient back in his own pose (a new conversation).</summary>
        public void ResetAll()
        {
            _done.Clear();
            _sent.Clear();
            _unlockedBy.Clear();
            _raisedUnasked = false;
            // As before (when it was the sit_up action): a new conversation lays him back where he lay; PatientPresence sits
            // him on the edge again when the day starts with getting_up.
            if (_sitOnEdge != null)
                _sitOnEdge.ResetAction();
            foreach (var b in _bindings.Where(b => b.Target != null))
                b.Target.ResetAction();
        }
    }

    /// <summary>One bedside action: locked until the patient accepts it, then the student can do it once.</summary>
    public abstract class BedsideAction : MonoBehaviour
    {
        public event Action<BedsideAction> Completed;

        public bool IsUnlocked { get; private set; }
        public bool IsDone { get; private set; }

        public void Unlock()
        {
            if (IsDone)
                return;
            IsUnlocked = true;
            OnUnlocked();
        }

        public void ResetAction()
        {
            IsUnlocked = false;
            IsDone = false;
            OnReset();
        }

        /// <summary>Does the action (also for tests); only when unlocked and not done yet.</summary>
        public bool Complete()
        {
            if (!IsUnlocked || IsDone)
                return false;
            IsDone = true;
            IsUnlocked = false;
            OnCompleted();
            Completed?.Invoke(this);
            return true;
        }

        protected abstract void OnUnlocked();
        protected abstract void OnReset();
        protected abstract void OnCompleted();
    }
}
