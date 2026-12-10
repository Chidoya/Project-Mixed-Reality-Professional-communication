using System;
using System.Collections.Generic;
using ProCommVR.Emotions;
using UnityEngine;

namespace ProCommVR.Hospital.PatientPov
{
    /// <summary>
    /// What the patient thinks when the player steps into his head, one line per emotion (voice: patientA, Piper
    /// en_US-norman, slower). Edit the text and clips in Assets/Hospital/Data/PatientPov/InnerVoiceLines.asset.
    /// patient-view-follows-day: <see cref="Worries"/> holds one set per hidden worry of the day; <see cref="Lines"/> are
    /// the neutral thoughts without a day. The texts come from InnerVoiceByWorry.json (PatientPovSetup fills them once),
    /// the clips from Tools/AiServer/tools/gen_inner_voice.py.
    /// <para>
    /// pov-thoughts-explain (the AI conversation): <see cref="Reactions"/> (how he heard the student's last sentence, per
    /// label) and <see cref="Needs"/> (what he misses now, per worry of the day and conversation phase), from
    /// InnerThoughts.json (PatientPovSetup copies it on every build). The emotion lines above are only used in scenes
    /// without the AI conversation.
    /// </para>
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Patient POV/Inner Voice Lines", fileName = "InnerVoiceLines")]
    public class InnerVoiceLines : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public Emotion Emotion;
            public AudioClip Clip;
            [TextArea] public string Text;
        }

        [Range(0f, 1f)] public float Volume = 0.7f;
        [Tooltip("Seconds after the fade before the thought starts.")]
        [Min(0f)] public float Delay = 0.4f;
        [Tooltip("Seconds the subtitle stays after the clip, then fades.")]
        [Min(0f)] public float SubtitleHold = 0.8f;

        public List<Line> Lines = new List<Line>
        {
            new Line { Emotion = Emotion.Sadness, Text = "She turns eight today. And I'm stuck in this bed." },
            new Line { Emotion = Emotion.Anger, Text = "Nobody listens. Nobody even asks." },
            new Line { Emotion = Emotion.Fear, Text = "What if this knee never gets better?" },
            new Line { Emotion = Emotion.Joy, Text = "Maybe I can still see her today." },
        };

        [Serializable]
        public class WorrySet
        {
            [Tooltip("The worry id of the day (birthday, dog, wife_dementia, losing_leg).")]
            public string Worry;
            public List<Line> Lines = new List<Line>();
            [Tooltip("handover-gives-context: what he needs for this worry, the first thought in a conversation.")]
            public Line Need;
        }

        public List<WorrySet> Worries = new List<WorrySet>();

        [Serializable]
        public class Reaction
        {
            [Tooltip("The label of the AI server (e.g. jargon, named_emotion) or \"unsafe\".")]
            public string Label;
            public Line Line = new Line();
        }

        [Serializable]
        public class Need
        {
            [Tooltip("The worry of the day (birthday, dog, wife_dementia, losing_leg) or neutral (no day).")]
            public string Worry;
            [Tooltip("The conversation phase (B1_withdrawn, B2_opening_up, B3_considering).")]
            public string Phase;
            public Line Line = new Line();
        }

        [Header("pov-thoughts-explain (AI conversation)")]
        [Tooltip("The first label in this list that the last turn has (and that has a reaction) is the reaction.")]
        public List<string> ReactionPriority = new List<string>();
        [Tooltip("Labels that are mistakes: a mistake lets the need of the phase play again.")]
        public List<string> Mistakes = new List<string>();
        public List<Reaction> Reactions = new List<Reaction>();
        public List<Need> Needs = new List<Need>();
        [Tooltip("Seconds between the reaction and the need.")]
        [Min(0f)] public float Gap = 0.4f;
        [Tooltip("A visit (reaction, gap, need) should stay under this many seconds (checked by the clip generator).")]
        [Min(1f)] public float MaxSeconds = 8f;

        public const string NeutralWorry = "neutral";
        public const string FirstPhase = "B1_withdrawn";

        /// <summary>True when the reactions and needs are filled (the AI conversation uses them).</summary>
        public bool HasConversationThoughts => Needs.Count > 0 || Reactions.Count > 0;

        public bool IsMistake(string label) => !string.IsNullOrEmpty(label) && Mistakes.Contains(label);

        /// <summary>The reaction to a turn with these labels: the first of <see cref="ReactionPriority"/> it has, with text.</summary>
        public Reaction GetReaction(ICollection<string> labels)
        {
            if (labels == null || labels.Count == 0)
                return null;
            foreach (var label in ReactionPriority)
            {
                if (!labels.Contains(label))
                    continue;
                var reaction = Reactions.Find(r => r != null && r.Label == label && r.Line != null && !string.IsNullOrEmpty(r.Line.Text));
                if (reaction != null)
                    return reaction;
            }
            return null;
        }

        /// <summary>
        /// What he misses in this phase for the day's worry; the neutral line without a worry (or when the worry has none).
        /// An empty phase counts as the first phase; END, ESCALATED or an unknown phase give null.
        /// </summary>
        public Line GetNeed(string worry, string phase)
        {
            if (string.IsNullOrEmpty(phase))
                phase = FirstPhase;
            var need = string.IsNullOrEmpty(worry) ? null : FindNeed(worry, phase);
            return need ?? FindNeed(NeutralWorry, phase);
        }

        private Line FindNeed(string worry, string phase)
        {
            var need = Needs.Find(n => n != null && n.Worry == worry && n.Phase == phase && n.Line != null
                                       && !string.IsNullOrEmpty(n.Line.Text));
            return need?.Line;
        }

        public Line Get(Emotion emotion) => Find(Lines, emotion);

        /// <summary>handover-gives-context: what he needs for the day's worry (null without a worry or a text).</summary>
        public Line GetNeed(string worry)
        {
            if (string.IsNullOrEmpty(worry))
                return null;
            foreach (var set in Worries)
            {
                if (set != null && set.Worry == worry)
                    return set.Need != null && !string.IsNullOrEmpty(set.Need.Text) ? set.Need : null;
            }
            return null;
        }

        /// <summary>The thought of the day's worry for this emotion, else the neutral one.</summary>
        public Line Get(Emotion emotion, string worry)
        {
            if (!string.IsNullOrEmpty(worry))
            {
                foreach (var set in Worries)
                {
                    if (set != null && set.Worry == worry)
                        return Find(set.Lines, emotion) ?? Get(emotion);
                }
            }
            return Get(emotion);
        }

        private static Line Find(List<Line> lines, Emotion emotion)
        {
            foreach (var line in lines)
            {
                if (line != null && line.Emotion == emotion)
                    return line;
            }
            return null;
        }
    }
}
