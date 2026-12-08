using System;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.PatientPov
{
    /// <summary>
    /// varied-patient-day: shows the mood of the day in the room before the patient speaks. Every clue has an id from the
    /// scenario's "days" (room_clues, e.g. breakfast_untouched, tray_pushed_away, curtains_closed, lamp_on) and two
    /// optional objects: one shown when the day has the clue, one when it does not (curtains open, lamp off). The day
    /// comes from <see cref="PatientDayState"/> (drawn by the briefing in the lobby, again on Try again).
    /// Built by PatientDayCluesSetup; the ids are data in Tools/AiServer/scenarios/disappointed_patient.json.
    /// </summary>
    public class PatientDayClues : MonoBehaviour
    {
        [Serializable]
        public class Clue
        {
            public string Id;
            [Tooltip("Shown when the day has this clue.")]
            public GameObject WhenOn;
            [Tooltip("Shown when the day does not have this clue (may be empty).")]
            public GameObject WhenOff;
        }

        [SerializeField] private AiNpc _npc;
        [SerializeField] private List<Clue> _clues = new();
        [Tooltip("Clues shown before a day is known (no AI server, or the briefing did not load yet).")]
        [SerializeField] private string[] _cluesWithoutDay = Array.Empty<string>();

        private readonly HashSet<string> _active = new();

        public IReadOnlyCollection<string> Active => _active;
        public IReadOnlyList<Clue> Clues => _clues;
        private string ScenarioId => _npc != null ? _npc.ScenarioId : null;

        public void Configure(AiNpc npc, IEnumerable<Clue> clues)
        {
            _npc = npc;
            _clues = clues.ToList();
        }

        private void OnEnable()
        {
            PatientDayState.DayChanged += OnDayChanged;
            var day = PatientDayState.Get(ScenarioId);
            Apply(day != null ? day.room_clues : _cluesWithoutDay);
        }

        private void OnDisable()
        {
            PatientDayState.DayChanged -= OnDayChanged;
        }

        private void OnDayChanged(string scenarioId, AiDay day)
        {
            if (scenarioId == ScenarioId)
                Apply(day.room_clues);
        }

        /// <summary>Shows exactly these clues (unknown ids are logged and ignored).</summary>
        public void Apply(IEnumerable<string> ids)
        {
            _active.Clear();
            foreach (var id in ids ?? Array.Empty<string>())
            {
                if (_clues.Any(c => c.Id == id))
                    _active.Add(id);
                else
                    Debug.LogWarning($"[PatientDayClues] unknown room clue '{id}' (known: {string.Join(", ", _clues.Select(c => c.Id))}).", this);
            }
            foreach (var clue in _clues)
            {
                var on = _active.Contains(clue.Id);
                if (clue.WhenOn != null)
                    clue.WhenOn.SetActive(on);
                if (clue.WhenOff != null)
                    clue.WhenOff.SetActive(!on);
            }
        }
    }
}
