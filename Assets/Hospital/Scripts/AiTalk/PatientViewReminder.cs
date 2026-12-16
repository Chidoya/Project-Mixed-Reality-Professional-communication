using System;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Pov;
using TMPro;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 45): reminds the student of the patient view (Y) during the conversation,
    /// as long as they have not used it in this conversation. After <see cref="TurnsBeforeReminder"/> of the student's
    /// turns, or earlier when his trust drops by <see cref="TrustDropForReminder"/> or more in one turn, the Y button on
    /// the left controller pulses (<see cref="ControllerButtonHighlight"/>, with a short buzz) and a label tells what Y
    /// does. At most <see cref="MaxRemindersPerConversation"/> times per conversation, only when a switch is possible
    /// (<see cref="PovController.WhyNot"/>), never in the patient view; gone after <see cref="ShowSeconds"/> or as soon as
    /// the view changes. Jalil's <see cref="PovController"/> is only read. Placed by PatientViewReminderSetup.
    /// </summary>
    public class PatientViewReminder : MonoBehaviour
    {
        [SerializeField] private AiNpc _npc;
        [SerializeField] private PovController _pov;
        [Tooltip("The pulsing marker on the left controller (Secondary = Y), its own instance, not the tutorial's.")]
        [SerializeField] private ControllerButtonHighlight _highlight;
        [Tooltip("The label above the left controller (off by default).")]
        [SerializeField] private GameObject _label;

        [Header("When")]
        [Tooltip("The student's turns without the patient view before the reminder.")]
        [SerializeField, Min(1)] private int _turnsBeforeReminder = 3;
        [Tooltip("A drop of his trust in one turn of at least this much shows the reminder earlier (0: off).")]
        [SerializeField, Min(0)] private int _trustDropForReminder = 10;
        [SerializeField, Min(1)] private int _maxRemindersPerConversation = 2;
        [Tooltip("Seconds the reminder stays.")]
        [SerializeField, Min(0.5f)] private float _showSeconds = 6f;
        [Tooltip("Seconds between the buzzes while it shows (0: one buzz).")]
        [SerializeField, Min(0f)] private float _buzzEvery = 2f;

        [Header("Text")]
        [TextArea, SerializeField] private string _text = "<b>Y</b>: see through his eyes";

        private int _turns;
        private int _lastTrust = -1;
        private bool _used;
        private float _shownAt;
        private float _lastBuzz;

        /// <summary>A switch is possible right now. Default: <see cref="PovController.WhyNot"/> is null.</summary>
        public Func<bool> CanSwitch;
        /// <summary>The clock (seconds); tests replace it.</summary>
        public Func<float> Clock = () => Time.time;

        public bool IsShowing { get; private set; }
        public int RemindersThisConversation { get; private set; }
        public int TurnsSinceReminder => _turns;
        public int TurnsBeforeReminder => _turnsBeforeReminder;
        public int TrustDropForReminder => _trustDropForReminder;
        public int MaxRemindersPerConversation => _maxRemindersPerConversation;
        public float ShowSeconds => _showSeconds;
        public string LabelText => _text;

        public void Configure(AiNpc npc, PovController pov, ControllerButtonHighlight highlight, GameObject label)
        {
            _npc = npc;
            _pov = pov;
            _highlight = highlight;
            _label = label;
        }

        private void Awake()
        {
            CanSwitch ??= () => _pov == null || (_pov.Mode == PovMode.Nurse && _pov.WhyNot() == null);
            SetLabel(false);
        }

        private void OnEnable()
        {
            if (_npc != null)
            {
                _npc.TurnApplied += OnTurn;
                _npc.ConversationStarting += NewConversation;
            }
            if (_pov != null)
                _pov.PovChanged += OnPovChanged;
        }

        private void OnDisable()
        {
            if (_npc != null)
            {
                _npc.TurnApplied -= OnTurn;
                _npc.ConversationStarting -= NewConversation;
            }
            if (_pov != null)
                _pov.PovChanged -= OnPovChanged;
            Hide();
        }

        /// <summary>A new conversation: count again.</summary>
        public void NewConversation()
        {
            Hide();
            _turns = 0;
            _lastTrust = -1;
            _used = false;
            RemindersThisConversation = 0;
        }

        /// <summary>A turn was applied. Only a turn where the student said something counts.</summary>
        public void OnTurn(AiTurn turn)
        {
            if (turn == null)
                return;
            var trust = turn.trust;
            var previous = _lastTrust;
            if (!turn.localFallback)
                _lastTrust = trust;
            if (turn.localFallback || turn.retry || turn.echo || string.IsNullOrWhiteSpace(turn.transcript))
                return;
            _turns++;
            var dropped = _trustDropForReminder > 0 && previous >= 0 && previous - trust >= _trustDropForReminder;
            if (_turns >= _turnsBeforeReminder || dropped)
                TryShow();
        }

        /// <summary>The student switched (or came back): no reminders any more in this conversation.</summary>
        public void OnPovChanged(PovMode mode)
        {
            if (mode == PovMode.Patient)
                _used = true;
            Hide();
        }

        /// <summary>Shows the reminder when the rules allow it. Returns true when it shows.</summary>
        public bool TryShow()
        {
            if (IsShowing || _used || (_pov != null && _pov.SwitchesThisConversation > 0)
                || RemindersThisConversation >= _maxRemindersPerConversation || (CanSwitch != null && !CanSwitch()))
                return false;
            RemindersThisConversation++;
            _turns = 0;
            IsShowing = true;
            _shownAt = _lastBuzz = Clock();
            if (_highlight != null)
                _highlight.Show(ControllerButtonHighlight.Button.Secondary);
            SetLabel(true);
            return true;
        }

        public void Hide()
        {
            if (!IsShowing)
                return;
            IsShowing = false;
            if (_highlight != null)
                _highlight.Hide();
            SetLabel(false);
        }

        /// <summary>Hides after the time, buzzes again now and then. Called by Update; tests call it with their clock.</summary>
        public void Tick()
        {
            if (!IsShowing)
                return;
            var now = Clock();
            if (now - _shownAt >= _showSeconds)
            {
                Hide();
                return;
            }
            if (_buzzEvery > 0f && now - _lastBuzz >= _buzzEvery)
            {
                _lastBuzz = now;
                if (_highlight != null)
                    _highlight.Pulse();
            }
        }

        private void Update() => Tick();

        private void SetLabel(bool on)
        {
            if (_label == null)
                return;
            if (on)
            {
                var text = _label.GetComponentInChildren<TMP_Text>(true);
                if (text != null)
                    text.text = _text;
            }
            _label.SetActive(on);
        }
    }
}
