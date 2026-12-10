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
