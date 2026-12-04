using System;
using System.Collections.Generic;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// De dag van de huidige playthrough per scenario (varied-patient-day), gedeeld door de briefing op het klembord
    /// (die de dag loot via /scenarios/{id}/meta), het gesprek (dat dezelfde dag meestuurt naar /session/start) en de
    /// aanwijzingen in de kamer (<see cref="DayChanged"/>). Try again (<see cref="StartNew"/>) laat de server een nieuwe
    /// dag loten, nooit met dezelfde zorg als de vorige.
    /// </summary>
    public static class PatientDayState
    {
        private static readonly Dictionary<string, AiDay> Current = new();
        private static readonly Dictionary<string, string> LastWorry = new();

        /// <summary>Scenario-id en de nieuwe dag.</summary>
        public static event Action<string, AiDay> DayChanged;

        /// <summary>De huidige dag van het scenario, of null als er nog geen geloot is.</summary>
        public static AiDay Get(string scenarioId) =>
            scenarioId != null && Current.TryGetValue(scenarioId, out var day) ? day : null;

        /// <summary>Wat de server moet loten: de huidige dag (dezelfde houden), anders Force Day, anders "random".</summary>
        public static string DayToAsk(string scenarioId, string forceDay)
        {
            var day = Get(scenarioId);
            if (day != null && day.Present)
                return day.id;
            return string.IsNullOrWhiteSpace(forceDay) ? "random" : forceDay.Trim();
        }

        public static string AvoidWorry(string scenarioId) =>
            scenarioId != null && LastWorry.TryGetValue(scenarioId, out var worry) ? worry : "";

        public static void Set(string scenarioId, AiDay day)
        {
            if (scenarioId == null || day == null || !day.Present)
                return;
            var old = Get(scenarioId);
            Current[scenarioId] = day;
            if (old == null || old.id != day.id)
                DayChanged?.Invoke(scenarioId, day);
        }

        /// <summary>Een nieuwe playthrough: de huidige zorg wordt de te vermijden zorg, de volgende start loot opnieuw.</summary>
        public static void StartNew(string scenarioId)
        {
            var day = Get(scenarioId);
            if (day == null)
                return;
            LastWorry[scenarioId] = day.Worry;
            Current.Remove(scenarioId);
        }

        /// <summary>Alles vergeten (tests, een nieuwe Play-sessie).</summary>
        public static void Reset()
        {
            Current.Clear();
            LastWorry.Clear();
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset(); // static state overleeft Play mode zonder domain reload
    }
}
