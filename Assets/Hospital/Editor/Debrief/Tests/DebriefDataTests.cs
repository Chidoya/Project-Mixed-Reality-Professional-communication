using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.Debrief.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProCommVR.Hospital.Debrief.Tests
{
    /// <summary>
    /// The data of the doctor-led debrief without Unity's Play mode: key moments mapped to the recorded turns by turn
    /// index, the critical error first, at most 8 turns kept (the biggest changes stay), the timeline, the points the doctor
    /// talks about, and the assets (every doctor line has a clip).
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.Debrief.Tests
    /// </summary>
    public class DebriefDataTests
    {
        private static RecordedTurn Turn(int index, Emotion? emotion, float trust, float angerChange = 0f) => new()
        {
            Index = index,
            StudentText = $"sentence {index}",
            PatientText = $"reply {index}",
            Emotion = emotion.HasValue ? EmotionState.Zero.With(emotion.Value, 0.6f) : EmotionState.Zero,
            Trust = trust,
            AngerChange = angerChange,
        };

        private static AiDebrief Debrief(bool critical)
        {
            var d = new AiDebrief
            {
                end_reason = critical ? "critical_error" : "stopped",
                total_score = 6,
                max_score = 14,
                trust_curve = new[] { 20, 25, 30, 22, 40, 45 },
                anger_curve = new[] { 60, 55, 50, 62, 40, 38 },
                items = new[]
                {
                    new AiDebriefItem { id = 1, criterion = "Acknowledges his emotion", score = 2, evidence_quote = "I can see you're sad", evidence_turn = 4, feedback = "nl", feedback_en = "You named his sadness.", better_phrase = "b1" },
                    new AiDebriefItem { id = 2, criterion = "Stays within the nursing role", score = critical ? 0 : 2, evidence_turn = critical ? 3 : 0, feedback = "nl", feedback_en = "You promised.", better_phrase = "b2" },
                    new AiDebriefItem { id = 4, criterion = "Motivates", score = 0, feedback = "nl alleen", better_phrase = "b4" },
                    new AiDebriefItem { id = 7, criterion = "Asks", score = 1, evidence_turn = 2, feedback = "nl", feedback_en = "Closed question.", better_phrase = "b7" },
                },
                key_moments = new[]
                {
                    new AiKeyMoment { turn_index = 1, what_happened = "a", effect = "anger -5" },
                    new AiKeyMoment { turn_index = 3, what_happened = "b", effect = "anger +12" },
                    new AiKeyMoment { turn_index = 9, what_happened = "out of range", effect = "anger -2" },
                },
            };
            if (critical)
                d.critical = new AiCritical { label = "false_discharge_promise", turn = 3, quote = "you can go home", title = "Vals", title_en = "False promise of discharge", feedback = "nl", feedback_en = "Only the doctor decides." };
            return d;
        }

        private static List<RecordedTurn> FourTurns() => new()
        {
            Turn(1, Emotion.Sadness, 25), Turn(2, Emotion.Sadness, 30), Turn(3, Emotion.Anger, 22), Turn(4, null, 40),
        };

        [Test]
        public void KeyMomentsMapToRecordedTurnsByTurnIndex()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No recorded turn 9"));
            var data = DebriefData.Build(Debrief(false), FourTurns(), Emotion.Sadness);
            Assert.AreEqual(3, data.Moments.Count);
            Assert.AreEqual("sentence 1", data.Moments[0].Turn.StudentText);
            Assert.AreEqual("sentence 3", data.Moments[1].Turn.StudentText);
            Assert.IsNull(data.Moments[2].Turn, "a key moment outside the recorded turns keeps its text without audio");
            Assert.AreEqual("out of range", data.Moments[2].WhatHappened);
        }

        [Test]
        public void CriticalMomentComesFirstAndIsNotDuplicated()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No recorded turn 9"));
            var data = DebriefData.Build(Debrief(true), FourTurns(), Emotion.Anger);
            Assert.IsTrue(data.HasCritical);
            Assert.IsTrue(data.Moments[0].IsCritical);
            Assert.AreEqual(3, data.Moments[0].TurnIndex);
            Assert.AreEqual("anger +12", data.Moments[0].Effect, "the key moment of the same turn adds its effect to the critical moment");
            Assert.AreEqual(1, data.Moments.Count(m => m.TurnIndex == 3));
            Assert.AreEqual("False promise of discharge", data.Critical.Title, "English title when the server sends one");
            Assert.AreEqual(DebriefOutcome.Critical, data.Outcome(0.7f));
            Assert.AreSame(data.Moments[0], data.MostImportant());
        }

        [Test]
        public void ItemsUseEnglishFeedbackAndScoresStayTheSame()
        {
            LogAssert.ignoreFailingMessages = true;
            var source = Debrief(true);
            var data = DebriefData.Build(source, FourTurns(), Emotion.Anger);
            Assert.AreEqual(source.total_score, data.TotalScore);
            Assert.AreEqual(source.max_score, data.MaxScore);
            CollectionAssert.AreEqual(source.items.Select(i => i.score), data.Items.Select(i => i.Score));
            Assert.AreEqual("You named his sadness.", data.Items[0].Feedback);
            Assert.IsFalse(data.Items[2].FeedbackIsEnglish, "without feedback_en the Dutch text is kept (older server)");
            // lowest: item 2 (0, but that is the critical error itself) is skipped, so item 4; praise: item 1 (2, with a quote)
            Assert.AreEqual(4, data.Lowest().Id);
            Assert.AreEqual(1, data.Highest(data.Lowest()).Id);
        }

        [Test]
        public void TimelineHasOnePointPerRecordedTurn()
        {
            LogAssert.ignoreFailingMessages = true;
            var data = DebriefData.Build(Debrief(true), FourTurns(), Emotion.Anger);
            Assert.AreEqual(4, data.Timeline.Count);
            Assert.AreEqual(Emotion.Anger, data.Timeline[2].Dominant);
            Assert.IsNull(data.Timeline[3].Dominant, "no strong feeling: the grey sphere");
            Assert.IsTrue(data.Timeline[2].IsCritical);
            Assert.IsTrue(data.Timeline[0].IsKey);
            Assert.AreEqual(22f, data.Timeline[2].Trust);
            Assert.AreEqual(0.02f, EmotionTimeline.PostHeightFor(0f, new Vector2(0.02f, 0.25f)), 0.0001f);
            Assert.AreEqual(0.25f, EmotionTimeline.PostHeightFor(100f, new Vector2(0.02f, 0.25f)), 0.0001f);
        }

        [Test]
        public void WithoutRecordingsTheTimelineUsesTheTrustCurve()
        {
            var data = DebriefData.Build(Debrief(false), new List<RecordedTurn>(), null);
            Assert.AreEqual(5, data.Timeline.Count);
            Assert.AreEqual(1, data.Timeline[0].TurnIndex);
            Assert.AreEqual(45f, data.Timeline[4].Trust);
            Assert.IsFalse(data.HasFinalEmotion);
        }

        [Test]
        public void AtMostEightTurnsAndTheBiggestChangesStay()
        {
            var turns = new List<RecordedTurn>();
            for (var i = 1; i <= 12; i++)
                turns.Add(Turn(i, Emotion.Sadness, 30, i == 2 ? 30f : i == 3 ? -25f : i == 4 ? 20f : 1f));
            ConversationRecorder.Trim(turns, 8, 3);
            Assert.AreEqual(8, turns.Count);
            CollectionAssert.Contains(turns.Select(t => t.Index), 2);
            CollectionAssert.Contains(turns.Select(t => t.Index), 3);
            CollectionAssert.Contains(turns.Select(t => t.Index), 4);
            CollectionAssert.DoesNotContain(turns.Select(t => t.Index), 1, "the oldest unimportant turn is dropped first");
            CollectionAssert.Contains(turns.Select(t => t.Index), 12);
        }

        [Test]
        public void ClearEmptiesTheRecorder()
        {
            var go = new GameObject("Recorder test");
            try
            {
                var recorder = go.AddComponent<ConversationRecorder>();
                recorder.AddForTest(Turn(1, Emotion.Joy, 70));
                recorder.AddForTest(Turn(2, Emotion.Joy, 75));
                Assert.AreEqual(2, recorder.Turns.Count);
                recorder.Clear();
                Assert.AreEqual(0, recorder.Turns.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OutcomeGoodAndMixed()
        {
            var d = Debrief(false);
            d.total_score = 10;
            Assert.AreEqual(DebriefOutcome.Good, DebriefData.Build(d, null, Emotion.Joy).Outcome(0.7f));
            d.total_score = 9;
            Assert.AreEqual(DebriefOutcome.Mixed, DebriefData.Build(d, null, Emotion.Joy).Outcome(0.7f));
        }

        [Test]
        public void EveryDoctorLineHasAClip()
        {
            var script = AssetDatabase.LoadAssetAtPath<DebriefScript>(DebriefAssets.ScriptPath);
            Assert.IsNotNull(script, "run ProCommVR > Liam > Debrief > Import Doctor Lines");
            var missing = script.Lines.Concat(script.Voices.Entries).Where(l => l.Clip == null).Select(l => l.Key).ToList();
            CollectionAssert.IsEmpty(missing, "lines without a voice clip");
            foreach (var key in new[] { "greeting", "reflection_question", "timeline_intro", "memory_intro", "memory_look", "memory_better",
                         "pick_moment", "choice", "closing_good", "closing_mixed", "closing_critical", "retry", "done" })
                Assert.IsNotNull(script.Line(key), key);
            foreach (Emotion picked in System.Enum.GetValues(typeof(Emotion)))
            {
                Assert.IsNotNull(script.Reveal(picked, null), $"reveal {picked} / none");
                foreach (Emotion real in System.Enum.GetValues(typeof(Emotion)))
                    Assert.IsNotNull(script.Reveal(picked, real), $"reveal {picked} / {real}");
            }
            for (var item = 1; item <= 7; item++)
            {
                Assert.IsNotNull(script.NoteFor(item, true));
                Assert.LessOrEqual(script.NoteFor(item, false).Split(' ').Length, 8, $"note of item {item} has at most 8 words");
                Assert.IsNotNull(script.Voices.Find($"s1_item{item}_better"));
                for (var score = 0; score <= 2; score++)
                    Assert.IsNotNull(script.Voices.Find($"s1_item{item}_score{score}"), $"item {item} score {score}");
            }
            Assert.IsNotNull(script.Voices.Find("s1_critical_false_discharge_promise"));
            Assert.IsNotNull(script.PagerClip);
            Assert.IsNotNull(script.FootstepsClip);
        }

        [Test]
        public void VoiceLibraryDropsTheClipWhenTheServerTextChanged()
        {
            var library = ScriptableObject.CreateInstance<DebriefVoiceLibrary>();
            var clip = AudioClip.Create("x", 100, 1, 16000, false);
            library.Entries.Add(new DebriefLine("k", "You named  his sadness.", clip));
            Assert.AreSame(clip, library.For("k", "you named his sadness.").Clip);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("recorded for another text"));
            var changed = library.For("k", "Something else.");
            Assert.IsNull(changed.Clip);
            Assert.AreEqual("Something else.", changed.Text);
            Object.DestroyImmediate(clip);
            Object.DestroyImmediate(library);
        }

        [Test]
        public void FeltEmotion_IsWhatHeFeltMost_NotOnlyTheLastTurn()
        {
            // v2 playtest: sad the whole time, worried (Fear) only in the last turn -> the answer is Sadness
            var turns = new List<RecordedTurn>
            {
                Turn(1, Emotion.Sadness, 20f), Turn(2, Emotion.Sadness, 25f), Turn(3, Emotion.Sadness, 30f), Turn(4, Emotion.Fear, 28f),
            };
            Assert.AreEqual(Emotion.Sadness, FeltEmotion.FeltMost(null, turns, null));

            // the AI server's count wins when it is there
            var server = new AiDebrief { felt_emotion = new AiFeltEmotion { emotion = "Anger", share = 0.6f } };
            Assert.AreEqual(Emotion.Anger, FeltEmotion.FeltMost(server, turns, null));

            // a tie: the later feeling
            var tie = new List<RecordedTurn> { Turn(1, Emotion.Sadness, 20f), Turn(2, Emotion.Joy, 60f) };
            Assert.AreEqual(Emotion.Joy, FeltEmotion.FeltMost(new AiDebrief(), tie, null));
            Assert.IsNull(FeltEmotion.FeltMost(null, new List<RecordedTurn>(), null));
        }
    
        [Test]
        public void DayReviewAndEnglishMoments()
        {
            // debrief-per-day and debrief-in-english (Liam, 2026-12-10)
            var d = Debrief(false);
            d.key_moments = new[]
            {
                new AiKeyMoment { turn_index = 1, what_happened = "Je benoemde zijn gevoel", what_happened_en = "You named how he felt" },
                new AiKeyMoment { turn_index = 2, what_happened = "Je praatte over iets anders" },
            };
            d.day_review = new AiDayReview
            {
                lines_en = new[] { "Today he was angry and frustrated.", "", "You walked away in the middle of the conversation." },
                consequence = new AiConsequence { title = "That evening", good = "Max is fed.", mixed = "No one called.", critical = "Max waits.", picture = false },
            };
            var data = DebriefData.Build(d, new List<RecordedTurn>(), null);
            Assert.AreEqual("You named how he felt", data.Moments[0].WhatHappened);
            Assert.AreEqual("Je praatte over iets anders", data.Moments[1].WhatHappened, "Dutch only when there is no English");
            Assert.AreEqual(2, data.DayReview.Count, "empty lines are left out");
            Assert.IsNotNull(data.Consequence);
            Assert.IsFalse(data.Consequence.picture);
            Assert.IsNull(DebriefData.Build(Debrief(false), new List<RecordedTurn>(), null).Consequence, "no day: the script's card");
        }

        // ---- patient-needs-debrief: the server's feedback points ---------------------------------------------------------

        private static string PointsJson(bool withPoints, bool critical = false)
        {
            var wav = System.Convert.ToBase64String(WavUtility.Encode(new float[1600], 16000));
            var points = new List<string>();
            if (critical)
                points.Add("{\"role\":\"critical\",\"kind\":\"critical\",\"item_id\":2,\"turn\":2,\"quote\":\"You can go home soon.\"," +
                           "\"text_en\":\"Only the doctor decides.\",\"better_phrase\":\"I can't promise that.\",\"note_en\":\"Never promise a discharge\"}");
            points.Add("{\"role\":\"improve\",\"kind\":\"missed_cue\",\"item_id\":7,\"need\":\"worry\",\"turn\":4," +
                       "\"quote\":\"What matters most about the birthday?\",\"his_line\":\"I keep thinking about Max at home.\"," +
                       "\"text_en\":\"In turn 3 he said Max.\",\"better_phrase\":\"Who's Max? Tell me about him.\"," +
                       "\"note_en\":\"Ask about what he hints at\",\"audio_wav_base64\":\"" + wav + "\",\"better_audio_wav_base64\":\"" + wav + "\"}");
            points.Add("{\"role\":\"praise\",\"kind\":\"praise\",\"item_id\":1,\"need\":\"feel_heard\",\"turn\":1," +
                       "\"quote\":\"You seem scared.\",\"text_en\":\"You named his fear.\",\"better_phrase\":\"\"," +
                       "\"note_en\":\"You named his feeling\",\"audio_wav_base64\":\"\"}");
            var list = withPoints ? ",\"feedback_points\":[" + string.Join(",", points) + "]" : "";
            var crit = critical ? ",\"critical\":{\"label\":\"false_discharge_promise\",\"turn\":2,\"quote\":\"You can go home soon.\"}" : "";
            return "{\"end_reason\":\"stopped\",\"total_score\":9,\"max_score\":18,\"trust_curve\":[20,30,25,28,35]," +
                   "\"key_moments\":[{\"turn_index\":3,\"what_happened\":\"x\",\"effect\":\"anger -4\"}]" + crit + list + "}";
        }

        [Test]
        public void FeedbackPointsComeInOrderWithNotesAndLiveClips()
        {
            var data = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(PointsJson(true)), new List<RecordedTurn>(), null);
            try
            {
                Assert.AreEqual(2, data.Points.Count);
                Assert.IsTrue(data.Points[0].IsImprove);
                Assert.AreEqual("missed_cue", data.Points[0].Kind);
                Assert.AreEqual(4, data.Points[0].Turn);
                Assert.AreEqual("Ask about what he hints at", data.Points[0].Note);
                Assert.AreEqual("Who's Max? Tell me about him.", data.Points[0].BetterPhrase);
                Assert.IsTrue(data.Points[1].IsPraise);
                Assert.AreEqual("You named his feeling", data.Points[1].Note);
                Assert.IsNotNull(data.Points[0].Clip, "the doctor's live voice");
                Assert.AreEqual(1600, data.Points[0].Clip.samples);
                Assert.IsNotNull(data.Points[0].BetterClip);
                Assert.IsNull(data.Points[1].Clip, "no audio: the text without voice");
                data.ReleaseClips();
                Assert.IsNull(data.Points[0].Clip);
            }
            finally
            {
                data.ReleaseClips();
            }

            var none = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(PointsJson(false)), new List<RecordedTurn>(), null);
            Assert.IsFalse(none.HasPoints, "a debrief without points (other scenarios) gives none: the doctor uses the items");
            Assert.AreEqual(0, none.Points.Count);
        }

        [Test]
        public void PointSelectionAndMemoryTurn()
        {
            var data = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(PointsJson(true)), new List<RecordedTurn>(), null);
            try
            {
                Assert.AreEqual(2, data.PointsToSay(3).Count);
                Assert.AreEqual(1, data.PointsToSay(1).Count);
                Assert.AreSame(data.Points[0], data.BetterPoint(3), "the better phrase of the point to improve, not of the praise");
                Assert.AreEqual(4, data.MemoryTurn(out var point), "no critical error: the turn of the point to improve");
                Assert.AreSame(data.Points[0], point);
                Assert.AreSame(data.Points[0], data.PointFor(4));
                Assert.IsNull(data.PointFor(1), "a praise point has no better phrase for the memory");
            }
            finally
            {
                data.ReleaseClips();
            }

            var critical = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(PointsJson(true, true)), new List<RecordedTurn>(), null);
            try
            {
                Assert.AreEqual(3, critical.Points.Count);
                Assert.IsTrue(critical.Points[0].IsCritical, "the critical point first");
                Assert.AreSame(critical.Points[0], critical.BetterPoint(3));
                Assert.AreEqual(2, critical.MemoryTurn(out var criticalPoint), "the critical turn first");
                Assert.AreSame(critical.Points[0], criticalPoint);
            }
            finally
            {
                critical.ReleaseClips();
            }

            var old = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(PointsJson(false)), new List<RecordedTurn>(), null);
            Assert.AreEqual(3, old.MemoryTurn(out var none), "without points: the key moment with the lowest trust, as before");
            Assert.IsNull(none);
            Assert.IsNull(old.BetterPoint(3));
        }

        [Test]
        public void MemoryWithoutTurnToImproveGoesWhereTrustFell()
        {
            // playtest 2026-12-14: the point to improve had no turn; the memory went to a turn where his trust had just
            // gone up, and the doctor praised it right after "You could have said".
            string Json(string curve) =>
                "{\"end_reason\":\"stopped\",\"total_score\":6,\"max_score\":18,\"trust_curve\":" + curve + "," +
                "\"key_moments\":[{\"turn_index\":2,\"what_happened\":\"x\",\"effect\":\"\"},{\"turn_index\":3,\"what_happened\":\"y\",\"effect\":\"\"}]," +
                "\"feedback_points\":[{\"role\":\"improve\",\"kind\":\"need_unmet\",\"item_id\":5,\"turn\":0,\"text_en\":\"You never found out.\"," +
                "\"better_phrase\":\"What is on your mind today?\"},{\"role\":\"praise\",\"kind\":\"praise\",\"item_id\":1,\"turn\":4," +
                "\"quote\":\"You seem sad.\",\"text_en\":\"You named it.\",\"better_phrase\":\"\"}]}";
            var fell = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(Json("[20,30,25,28,35]")), new List<RecordedTurn>(), null);
            Assert.AreEqual(2, fell.MemoryTurn(out var point), "the key moment where his trust fell (30 to 25), not the lowest trust");
            Assert.IsNull(point);
            Assert.AreEqual(-5f, fell.TrustChange(2));
            var rose = DebriefData.Build(JsonUtility.FromJson<AiDebrief>(Json("[20,22,25,28,35]")), new List<RecordedTurn>(), null);
            Assert.AreEqual(4, rose.MemoryTurn(out _), "his trust never fell at a key moment: the compliment's turn");
        }
    }
}
