using System;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.Debrief
{
    /// <summary>How the conversation went, for the closing card (phase 6). Only from existing results.</summary>
    public enum DebriefOutcome { Good, Mixed, Critical }

    /// <summary>One rubric item as the doctor talks about it.</summary>
    [Serializable]
    public class DebriefItem
    {
        public int Id;
        public string Criterion;
        public int Score;
        public int Max = 2;
        [Tooltip("English feedback for this score (feedback_en); the Dutch text only when the server has no English yet.")]
        public string Feedback;
        public bool FeedbackIsEnglish;
        public string BetterPhrase;
        public string EvidenceQuote;
        public int EvidenceTurn;
        public bool Uncertain;
        /// <summary>debrief-better-line-heard: the doctor's live voice of the better phrase when the day changed it.</summary>
        [NonSerialized] public AudioClip BetterClip;
    }

    /// <summary>The critical error that ended the conversation (only when there was one).</summary>
    [Serializable]
    public class DebriefCritical
    {
        public string Label;
        public int Turn;
        public string Quote;
        public string Title;
        public string Feedback;
    }

    /// <summary>
    /// patient-needs-debrief: one feedback point as the server made it (what happened in which turn, what to say instead),
    /// with the doctor's voice rendered live for this conversation. Null clips: the text is shown without voice.
    /// </summary>
    [Serializable]
    public class DebriefPoint
    {
        public const string RoleCritical = "critical";
        public const string RoleImprove = "improve";
        public const string RolePraise = "praise";

        public string Role;
        public string Kind;
        public int ItemId;
        public string Need;
        public int Turn;
        public string Quote;
        public string HisLine;
        public string Text;
        public string BetterPhrase;
        public string Note;
        [NonSerialized] public AudioClip Clip;
        [NonSerialized] public AudioClip BetterClip;

        public bool IsCritical => Role == RoleCritical;
        public bool IsImprove => Role == RoleImprove;
        public bool IsPraise => Role == RolePraise;
        public bool HasBetter => !IsPraise && !string.IsNullOrEmpty(BetterPhrase);
    }

    /// <summary>A moment to talk about and to replay: a key moment of the server, the critical one first.</summary>
    [Serializable]
    public class DebriefMoment
    {
        public int TurnIndex;
        public bool IsCritical;
        public string WhatHappened;
        public string Effect;
        public int AngerAfter;
        [NonSerialized] public RecordedTurn Turn;
        public bool HasTurn => Turn != null;
    }

    /// <summary>One object of the emotion timeline on the table.</summary>
    [Serializable]
    public class TimelinePoint
    {
        public int TurnIndex;
        public bool HasEmotion;
        public Emotion Emotion;
        public float Trust;
        public bool IsKey;
        public bool IsCritical;
        public string StudentText;
        [NonSerialized] public RecordedTurn Turn;

        public Emotion? Dominant => HasEmotion ? Emotion : null;
    }

    /// <summary>
    /// Everything the doctor-led debrief shows, built from the existing results (<see cref="AiDebrief"/>) and the turns the
    /// <see cref="ConversationRecorder"/> kept. Changes no score: it only reads them.
    /// </summary>
    [Serializable]
    public class DebriefData
    {
        public string ScenarioId = "";
        public string EndReason = "";
        public List<DebriefItem> Items = new();
        public List<DebriefMoment> Moments = new();
        public List<TimelinePoint> Timeline = new();
        public bool HasFinalEmotion;
        public Emotion FinalEmotion;
        public int TotalScore;
        public int MaxScore;
        public DebriefCritical Critical;
        [Tooltip("debrief-per-day: what happened on this day (English lines from the server), shown on the consequence card.")]
        public List<string> DayReview = new();
        [Tooltip("debrief-per-day: the consequence card of the day's worry; null = the script's birthday card.")]
        public AiConsequence Consequence;
        [Tooltip("patient-needs-debrief: the server's feedback points in the order the doctor says them; empty = the items.")]
        public List<DebriefPoint> Points = new();

        public bool HasCritical => Critical != null && !string.IsNullOrEmpty(Critical.Label);
        public bool HasPoints => Points.Count > 0;
        public Emotion? Final => HasFinalEmotion ? FinalEmotion : null;

        /// <summary>The points the doctor says: the first <paramref name="max"/> (1 to 3), in the server's order.</summary>
        public List<DebriefPoint> PointsToSay(int max) => Points.Take(Mathf.Clamp(max, 1, 3)).ToList();

        /// <summary>The point whose better phrase the doctor says (once): the first critical or improve point with one.</summary>
        public DebriefPoint BetterPoint(int max) => PointsToSay(max).FirstOrDefault(p => p.HasBetter);

        /// <summary>A critical or improve point about this turn that has a better phrase, or null.</summary>
        public DebriefPoint PointFor(int turnIndex) =>
            turnIndex > 0 ? Points.FirstOrDefault(p => p.Turn == turnIndex && p.HasBetter) : null;

        /// <summary>
        /// The turn to replay automatically: the critical turn, else the turn of the point to improve, else
        /// <see cref="MostImportant"/>; -1 when there is none. <paramref name="point"/> is the point whose better phrase goes
        /// with it (null: the item's better phrase, as before).
        /// </summary>
        public int MemoryTurn(out DebriefPoint point)
        {
            point = null;
            if (HasCritical)
            {
                point = Points.FirstOrDefault(p => p.IsCritical);
                return Critical.Turn;
            }
            var improve = Points.FirstOrDefault(p => p.IsImprove && p.Turn > 0);
            if (improve != null)
            {
                point = improve;
                return improve.Turn;
            }
            // playtest 2026-12-14: a point to improve without a turn ("you never found out what weighed on him") sent the
            // memory to the key moment with the lowest trust, a turn where his trust had just gone up, and the doctor then
            // praised it right after "You could have said". Now: the moment where his trust fell most, else the praise.
            var drop = WorstDrop();
            if (drop != null)
                return drop.TurnIndex;
            var praise = Points.FirstOrDefault(p => p.IsPraise && p.Turn > 0);
            if (praise != null)
                return praise.Turn;
            var moment = MostImportant();
            return moment != null ? moment.TurnIndex : -1;
        }

        /// <summary>The key moment where his trust fell most in that turn (null when it never fell at a key moment).</summary>
        public DebriefMoment WorstDrop()
        {
            DebriefMoment worst = null;
            var worstDrop = 0f;
            foreach (var moment in Moments)
            {
                var drop = TrustChange(moment.TurnIndex);
                if (drop < worstDrop)
                {
                    worst = moment;
                    worstDrop = drop;
                }
            }
            return worst;
        }

        /// <summary>How much his trust changed in this turn (0 when the turn or the one before is not on the timeline).</summary>
        public float TrustChange(int turnIndex)
        {
            var at = Timeline.FindIndex(p => p.TurnIndex == turnIndex);
            return at > 0 ? Timeline[at].Trust - Timeline[at - 1].Trust : 0f;
        }

        /// <summary>Destroys the live clips of the points (made for this session only).</summary>
        public void ReleaseClips()
        {
            foreach (var p in Points)
            {
                Release(p.Clip);
                Release(p.BetterClip);
                p.Clip = p.BetterClip = null;
            }
            foreach (var item in Items)
            {
                Release(item.BetterClip);
                item.BetterClip = null;
            }

            static void Release(AudioClip clip)
            {
                if (clip == null)
                    return;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(clip);
                else
                    UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        /// <summary>Good (no critical error, at least <paramref name="goodFraction"/> of the max), Critical, or Mixed.</summary>
        public DebriefOutcome Outcome(float goodFraction)
        {
            if (HasCritical)
                return DebriefOutcome.Critical;
            return MaxScore > 0 && TotalScore >= goodFraction * MaxScore ? DebriefOutcome.Good : DebriefOutcome.Mixed;
        }

        /// <summary>
        /// The item with the lowest score that is not the critical error itself (that one is talked about first anyway);
        /// null when every item has the max score.
        /// </summary>
        public DebriefItem Lowest()
        {
            DebriefItem lowest = null;
            foreach (var item in Items)
            {
                if (item.Score >= item.Max)
                    continue;
                if (HasCritical && item.EvidenceTurn == Critical.Turn && item.Score == 0)
                    continue;
                if (lowest == null || item.Score < lowest.Score)
                    lowest = item;
            }
            return lowest;
        }

        /// <summary>
        /// The item to praise: the highest score, preferably one that was really done (with a quote), not only "never did
        /// the wrong thing". Null when nothing scored.
        /// </summary>
        public DebriefItem Highest(DebriefItem except = null)
        {
            DebriefItem best = null;
            foreach (var item in Items)
            {
                if (item == except || item.Score <= 0)
                    continue;
                if (best == null || Rank(item) > Rank(best))
                    best = item;
            }
            return best;

            static int Rank(DebriefItem i) => i.Score * 2 + (string.IsNullOrEmpty(i.EvidenceQuote) ? 0 : 1);
        }

        /// <summary>The moment to replay automatically: the critical one, otherwise the key moment with the lowest trust.</summary>
        public DebriefMoment MostImportant()
        {
            var critical = Moments.FirstOrDefault(m => m.IsCritical);
            if (critical != null)
                return critical;
            DebriefMoment lowest = null;
            foreach (var moment in Moments)
            {
                var trust = TrustAt(moment.TurnIndex);
                if (lowest == null || trust < TrustAt(lowest.TurnIndex))
                    lowest = moment;
            }
            return lowest;
        }

        public float TrustAt(int turnIndex)
        {
            var point = Timeline.FirstOrDefault(p => p.TurnIndex == turnIndex);
            return point != null ? point.Trust : 100f;
        }

        public TimelinePoint PointAt(int turnIndex) => Timeline.FirstOrDefault(p => p.TurnIndex == turnIndex);

        /// <summary>
        /// Builds the debrief data. Key moments are mapped to the recorded turns by turn_index; a critical error is the
        /// first moment (also when it is not one of the key moments); a moment without a recorded turn keeps its text but
        /// has no audio (a warning is logged).
        /// </summary>
        public static DebriefData Build(AiDebrief debrief, IReadOnlyList<RecordedTurn> turns, Emotion? finalEmotion,
            string scenarioId = "")
        {
            turns ??= Array.Empty<RecordedTurn>();
            var data = new DebriefData
            {
                ScenarioId = scenarioId ?? "",
                EndReason = debrief?.end_reason ?? "",
                TotalScore = debrief?.total_score ?? 0,
                MaxScore = debrief?.max_score ?? 0,
                HasFinalEmotion = finalEmotion.HasValue,
                FinalEmotion = finalEmotion ?? default,
            };
            if (debrief == null)
                return data;
            if (debrief.day_review != null)
            {
                if (debrief.day_review.lines_en != null)
                    data.DayReview.AddRange(debrief.day_review.lines_en.Where(l => !string.IsNullOrEmpty(l)));
                if (debrief.day_review.consequence != null && debrief.day_review.consequence.Present)
                    data.Consequence = debrief.day_review.consequence;
            }

            foreach (var p in debrief.feedback_points ?? Array.Empty<AiFeedbackPoint>())
            {
                if (p == null || string.IsNullOrEmpty(p.text_en))
                    continue;
                data.Points.Add(new DebriefPoint
                {
                    Role = p.role ?? "",
                    Kind = p.kind ?? "",
                    ItemId = p.item_id,
                    Need = p.need ?? "",
                    Turn = p.turn,
                    Quote = p.quote ?? "",
                    HisLine = p.his_line ?? "",
                    Text = p.text_en,
                    BetterPhrase = p.better_phrase ?? "",
                    Note = p.note_en ?? "",
                    Clip = ToClip(p.audio_wav_base64, $"debrief_point_{data.Points.Count + 1}"),
                    BetterClip = ToClip(p.better_audio_wav_base64, $"debrief_point_{data.Points.Count + 1}_better"),
                });
            }

            foreach (var item in debrief.items ?? Array.Empty<AiDebriefItem>())
            {
                var english = !string.IsNullOrEmpty(item.feedback_en);
                data.Items.Add(new DebriefItem
                {
                    Id = item.id,
                    Criterion = item.criterion,
                    Score = item.score,
                    Feedback = english ? item.feedback_en : item.feedback,
                    FeedbackIsEnglish = english,
                    BetterPhrase = item.better_phrase,
                    BetterClip = ToClip(item.better_audio_wav_base64, $"debrief_item{item.id}_better"),
                    EvidenceQuote = item.evidence_quote,
                    EvidenceTurn = item.evidence_turn,
                    Uncertain = item.uncertain,
                });
            }

            if (debrief.critical != null && debrief.critical.Present)
            {
                var c = debrief.critical;
                data.Critical = new DebriefCritical
                {
                    Label = c.label,
                    Turn = c.turn,
                    Quote = c.quote,
                    Title = string.IsNullOrEmpty(c.title_en) ? c.title : c.title_en,
                    Feedback = string.IsNullOrEmpty(c.feedback_en) ? c.feedback : c.feedback_en,
                };
                data.Moments.Add(new DebriefMoment
                {
                    TurnIndex = c.turn,
                    IsCritical = true,
                    WhatHappened = data.Critical.Title,
                    Turn = Find(turns, c.turn, true),
                });
            }

            foreach (var key in debrief.key_moments ?? Array.Empty<AiKeyMoment>())
            {
                if (data.HasCritical && key.turn_index == data.Critical.Turn)
                {
                    var critical = data.Moments[0];
                    critical.Effect = key.effect;
                    critical.AngerAfter = key.anger_after;
                    continue;
                }
                data.Moments.Add(new DebriefMoment
                {
                    TurnIndex = key.turn_index,
                    WhatHappened = string.IsNullOrEmpty(key.what_happened_en) ? key.what_happened : key.what_happened_en,
                    Effect = key.effect,
                    AngerAfter = key.anger_after,
                    Turn = Find(turns, key.turn_index, true),
                });
            }

            // The timeline: one point per recorded turn (the recorder keeps at most 8); without recordings the trust curve.
            var keyTurns = new HashSet<int>(data.Moments.Select(m => m.TurnIndex));
            if (turns.Count > 0)
            {
                foreach (var turn in turns.OrderBy(t => t.Index))
                {
                    var dominant = turn.Dominant;
                    data.Timeline.Add(new TimelinePoint
                    {
                        TurnIndex = turn.Index,
                        HasEmotion = dominant.HasValue,
                        Emotion = dominant ?? default,
                        Trust = turn.Trust,
                        IsKey = keyTurns.Contains(turn.Index),
                        IsCritical = data.HasCritical && data.Critical.Turn == turn.Index,
                        StudentText = turn.StudentText,
                        Turn = turn,
                    });
                }
            }
            else
            {
                var curve = debrief.trust_curve ?? Array.Empty<int>();
                for (var i = Mathf.Max(1, curve.Length - 8); i < curve.Length; i++)
                    data.Timeline.Add(new TimelinePoint
                    {
                        TurnIndex = i,
                        Trust = curve[i],
                        IsKey = keyTurns.Contains(i),
                        IsCritical = data.HasCritical && data.Critical.Turn == i,
                        StudentText = "",
                    });
            }
            return data;
        }

        /// <summary>A live clip from the server's base64 WAV; null when there is none or it cannot be read.</summary>
        private static AudioClip ToClip(string base64, string name)
        {
            if (string.IsNullOrEmpty(base64))
                return null;
            try
            {
                return WavUtility.ToAudioClip(Convert.FromBase64String(base64), name);
            }
            catch (Exception e) when (e is FormatException or ArgumentException)
            {
                Debug.LogWarning($"[Debrief] Could not read the doctor's clip {name}: {e.Message}. Showing the text only.");
                return null;
            }
        }

        private static RecordedTurn Find(IReadOnlyList<RecordedTurn> turns, int index, bool warn)
        {
            foreach (var turn in turns)
                if (turn.Index == index)
                    return turn;
            if (warn && turns.Count > 0)
                Debug.LogWarning($"[Debrief] No recorded turn {index} (of {turns.Count}): this moment has no audio.");
            return null;
        }
    }

    /// <summary>Where the doctor-led debrief gets its data from (the AI conversation now, the button version later).</summary>
    public interface IDebriefSource
    {
        DebriefData Build();
    }

    /// <summary>The debrief of the AI conversation: the server's AiDebrief plus the recorded turns.</summary>
    public class AiDebriefSource : IDebriefSource
    {
        private readonly AiDebrief _debrief;
        private readonly ConversationRecorder _recorder;
        private readonly EmotionHolder _holder;

        public AiDebriefSource(AiDebrief debrief, ConversationRecorder recorder, EmotionHolder holder)
        {
            _debrief = debrief;
            _recorder = recorder;
            _holder = holder;
        }

        public DebriefData Build()
        {
            var turns = _recorder != null ? _recorder.Turns : null;
            var final = FeltEmotion.FeltMost(_debrief, turns, _holder);
            var scenario = _recorder != null && _recorder.Npc != null ? _recorder.Npc.ScenarioId : "";
            return DebriefData.Build(_debrief, turns, final, scenario);
        }
    }

    public static class FeltEmotion
    {
        /// <summary>
        /// v2: what the patient felt MOST over the whole conversation, for the question "what did he feel?". The AI
        /// server counts every reply (felt_emotion); without it the recorded turns are counted (a tie: the later one);
        /// only without both the patient's emotion at the end. Before, only the end counted: one worried or surprised
        /// last line made a man who was sad the whole time "afraid".
        /// </summary>
        public static Emotion? FeltMost(AiDebrief debrief, IReadOnlyList<RecordedTurn> turns, EmotionHolder holder)
        {
            var fromServer = debrief?.felt_emotion?.emotion;
            if (!string.IsNullOrEmpty(fromServer) && Enum.TryParse<Emotion>(fromServer, out var parsed))
                return parsed;
            if (turns != null && turns.Count > 0)
            {
                var counts = new Dictionary<Emotion, int>();
                var last = new Dictionary<Emotion, int>();
                for (var i = 0; i < turns.Count; i++)
                {
                    var dominant = turns[i].Dominant;
                    if (!dominant.HasValue)
                        continue;
                    counts.TryGetValue(dominant.Value, out var n);
                    counts[dominant.Value] = n + 1;
                    last[dominant.Value] = i;
                }
                if (counts.Count > 0)
                    return counts.Keys.OrderByDescending(e => counts[e]).ThenByDescending(e => last[e]).First();
            }
            return holder != null ? holder.Target.Dominant : null;
        }
    }

    /// <summary>A fixed DebriefData, for tests and test scenes (no AI server needed).</summary>
    public class FixedDebriefSource : IDebriefSource
    {
        private readonly DebriefData _data;
        public FixedDebriefSource(DebriefData data) => _data = data;
        public DebriefData Build() => _data;
    }
}
