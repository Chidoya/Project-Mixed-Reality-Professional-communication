using System;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// bedside-actions: small things the student can do at the bed of the AI patient (give water, help him sit up).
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

        private readonly HashSet<string> _done = new();

        public IReadOnlyList<Binding> Bindings => _bindings;
        /// <summary>Events sent this conversation (for tests).</summary>
        public IReadOnlyCollection<string> Done => _done;

        public void Configure(AiNpc npc, IEnumerable<Binding> bindings)
        {
            _npc = npc;
            _bindings = bindings.ToList();
        }

        private void OnEnable()
        {
            if (_npc == null)
                return;
            _npc.TurnApplied += OnTurn;
            _npc.ConversationStarting += ResetAll;
            foreach (var b in _bindings.Where(b => b.Target != null))
                b.Target.Completed += OnCompleted;
        }

        private void OnDisable()
        {
            if (_npc == null)
                return;
            _npc.TurnApplied -= OnTurn;
            _npc.ConversationStarting -= ResetAll;
            foreach (var b in _bindings.Where(b => b.Target != null))
                b.Target.Completed -= OnCompleted;
        }

        private void Start() => ResetAll();

        private void OnTurn(AiTurn turn)
        {
            if (turn == null || turn.localFallback)
                return;
            // patient-interrupts: he asks for something himself (his glasses, a drink): that unlocks it at once
            if (turn.request != null && turn.request.Present && !string.IsNullOrEmpty(turn.request.action))
            {
                var asked = _bindings.FirstOrDefault(b => b.Action == turn.request.action);
                if (asked?.Target != null && !asked.Target.IsDone && !asked.Target.IsUnlocked)
                {
                    Debug.Log($"[BedsideActions] the patient asks for {asked.Action}: unlocked.", this);
                    asked.Target.Unlock();
                }
            }
            if (!turn.accepts || string.IsNullOrEmpty(turn.offered_action))
                return;
            var binding = _bindings.FirstOrDefault(b => b.Action == turn.offered_action);
            if (binding?.Target == null || binding.Target.IsDone)
                return;
            Debug.Log($"[BedsideActions] the patient accepts {binding.Action}: unlocked.", this);
            binding.Target.Unlock();
        }

        private void OnCompleted(BedsideAction action)
        {
            var binding = _bindings.FirstOrDefault(b => b.Target == action);
            if (binding == null || !_done.Add(binding.Event))
                return;
            Debug.Log($"[BedsideActions] {binding.Action} done: event {binding.Event}.", this);
            if (_npc != null)
                _ = _npc.SendEvent(binding.Event);
        }

        /// <summary>Everything locked, nothing done, the patient back in his own pose (a new conversation).</summary>
        public void ResetAll()
        {
            _done.Clear();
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
