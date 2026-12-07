using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProCommVR.Hospital.AiTalk
{
    /// <summary>
    /// nurse-name-entry: the student's own name, typed on the clipboard at the start (<see cref="NurseNameEntry"/>).
    /// Nothing is remembered: every Play (and every start of a build) begins without a name, so the next student never
    /// plays under the name of the previous one. The AI server gets it at the start of the conversation
    /// (<see cref="AiTalkClient"/>); without a name the inspector field <see cref="AiTalkSettings.nurseName"/> is used
    /// (test scenes without the name screen).
    /// </summary>
    public static class NurseName
    {
        public const int MaxLength = 20;

        /// <summary>The new name (never empty).</summary>
        public static event Action<string> Changed;

        public static string Current { get; private set; } = "";
        public static bool IsSet => Current.Length > 0;

        /// <summary>Cleans and stores the name; returns false (and keeps the old one) when nothing is left.</summary>
        public static bool Set(string text)
        {
            var name = Clean(text);
            if (name.Length == 0)
                return false;
            Current = name;
            Changed?.Invoke(name);
            return true;
        }

        /// <summary>The entered name, else the inspector name of the settings (may be empty).</summary>
        public static string For(AiTalkSettings settings) => IsSet ? Current : settings != null ? settings.nurseName : "";

        /// <summary>Letters, spaces, apostrophes and hyphens only, at most <see cref="MaxLength"/>, words with a capital.</summary>
        public static string Clean(string text)
        {
            var kept = new StringBuilder();
            foreach (var c in text ?? "")
            {
                if (char.IsLetter(c) || c == '\'' || c == '-')
                    kept.Append(c);
                else if (char.IsWhiteSpace(c))
                    kept.Append(' ');
            }
            var words = kept.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(w => char.ToUpper(w[0], CultureInfo.InvariantCulture) + w.Substring(1).ToLowerInvariant());
            var name = string.Join(" ", words);
            return name.Length > MaxLength ? name.Substring(0, MaxLength).TrimEnd() : name;
        }

        /// <summary>Forgets the name (a new Play, tests).</summary>
        public static void Reset() => Current = "";

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset(); // static state survives Play mode without a domain reload
    }
}
