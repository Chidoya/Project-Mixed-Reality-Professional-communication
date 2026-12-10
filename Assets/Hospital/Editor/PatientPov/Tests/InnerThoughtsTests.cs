using System.Linq;
using NUnit.Framework;
using ProCommVR.Hospital.AiTalk;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.PatientPov.Tests
{
    /// <summary>
    /// pov-thoughts-explain without Play mode: which thoughts a visit to the patient view plays during the AI conversation
    /// (a reaction to the last sentence, then what he misses now), and the data in InnerThoughts.json.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.PatientPov.Tests
    /// </summary>
    public class InnerThoughtsTests
    {
        private const string Scenario = "disappointed_patient";
        private InnerVoiceLines _lines;
        private GameObject _go;
        private InnerVoice _voice;

        [SetUp]
        public void SetUp()
        {
            PatientDayState.Reset();
            _lines = ScriptableObject.CreateInstance<InnerVoiceLines>();
            Assert.IsTrue(PatientPovSetup.FillConversationThoughts(_lines), "InnerThoughts.json fills the reactions and needs");
            _go = new GameObject("Inner Thoughts Test");
            _voice = _go.AddComponent<InnerVoice>();
            var so = new SerializedObject(_voice);
            so.FindProperty("_lines").objectReferenceValue = _lines;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            PatientDayState.Reset();
            Object.DestroyImmediate(_lines);
            Object.DestroyImmediate(_go);
        }

        private void Turn(string phase, params string[] labels) =>
            _voice.ApplyTurn(new AiTurn { transcript = "something", phase = phase, labels = labels });

        private void Visit()
        {
            // what a visit does after choosing: mark as heard (same as Think)
            var method = typeof(InnerVoice).GetMethod("MarkHeard",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var (reaction, need) = _voice.NextThoughts();
            method.Invoke(_voice, new object[] { reaction, need });
        }

        [Test]
        public void BeforeTheFirstTurnOnlyTheFirstNeedPlays()
        {
            PatientDayState.Set(Scenario, new AiDay { id = "sad+fine+wife_dementia+baker" });
            var (reaction, need) = _voice.NextThoughts();
            Assert.IsNull(reaction);
            Assert.AreEqual("Someone has to call Anna. She doesn't know where I am.", need?.Text);
        }

        [Test]
        public void JargonGetsItsReaction()
        {
            Turn("B1_withdrawn", "jargon");
            var (reaction, _) = _voice.NextThoughts();
            Assert.AreEqual("jargon", reaction?.Label);
        }

        [Test]
        public void AMistakeWinsOverAGoodMove()
        {
            Turn("B1_withdrawn", "asked_open_question", "dismissive");
            Assert.AreEqual("dismissive", _voice.NextThoughts().reaction?.Label);
        }

        [Test]
        public void UnsafeWinsOverEverything()
        {
            _voice.ApplyTurn(new AiTurn { transcript = "x", phase = "B1_withdrawn", labels = new[] { "jargon" }, @unsafe = true });
            Assert.AreEqual("unsafe", _voice.NextThoughts().reaction?.Label);
        }

        [Test]
        public void ATurnWithoutLabelsGivesNoReaction()
        {
            Turn("B1_withdrawn");
            Assert.IsNull(_voice.NextThoughts().reaction);
        }

        [Test]
        public void TheOpeningIsNotATurn()
        {
            _voice.ApplyTurn(new AiTurn { transcript = "", phase = "B1_withdrawn", labels = new[] { "jargon" } });
            Assert.IsNull(_voice.NextThoughts().reaction, "the opening line of the patient is not the student's sentence");
        }

        [Test]
        public void SecondVisitWithoutANewTurnIsSilent()
        {
            Turn("B1_withdrawn", "named_emotion");
            Visit();
            var (reaction, need) = _voice.NextThoughts();
            Assert.IsNull(reaction, "no new turn: no reaction");
            Assert.IsNull(need, "same phase: no need again");
        }

        [Test]
        public void ANewPhaseGivesTheNeedOfThatPhase()
        {
            PatientDayState.Set(Scenario, new AiDay { id = "sad+fine+dog+baker" });
            Visit(); // B1 need heard
            Turn("B2_opening_up", "named_emotion");
            var (reaction, need) = _voice.NextThoughts();
            Assert.AreEqual("named_emotion", reaction?.Label);
            Assert.AreEqual(_lines.GetNeed("dog", "B2_opening_up"), need);
        }

        [Test]
        public void AMistakeRepeatsTheNeedOfThePhase()
        {
            Visit(); // B1 need heard
            Turn("B1_withdrawn", "asked_open_question");
            Assert.IsNull(_voice.NextThoughts().need, "a good move in the same phase: no need again");
            Visit();
            Turn("B1_withdrawn", "dismissive");
            Assert.IsNotNull(_voice.NextThoughts().need, "after a mistake he says again what he misses");
        }

        [Test]
        public void TheEndHasNoNeed()
        {
            Turn("END", "motivated_small_step");
            Assert.IsNull(_voice.NextThoughts().need);
        }

        [Test]
        public void EveryNeedHasTextAndClipForEveryWorryAndPhase()
        {
            foreach (var worry in new[] { "neutral", "birthday", "dog", "wife_dementia", "losing_leg" })
            foreach (var phase in new[] { "B1_withdrawn", "B2_opening_up", "B3_considering" })
            {
                var need = _lines.Needs.FirstOrDefault(n => n.Worry == worry && n.Phase == phase);
                Assert.IsTrue(need != null && !string.IsNullOrEmpty(need.Line.Text) && need.Line.Clip != null, $"{worry} {phase}");
            }
            foreach (var reaction in _lines.Reactions)
                Assert.IsNotNull(reaction.Line.Clip, reaction.Label);
            foreach (var label in _lines.Mistakes)
                Assert.Contains(label, _lines.ReactionPriority, "every mistake is in the priority list");
        }

        [Test]
        public void NeedsAreNotInstructions()
        {
            var banned = new[] { "you should", "tell him", "ask him", "explain to him", "the nurse should", "try to" };
            foreach (var need in _lines.Needs)
            foreach (var word in banned)
                StringAssert.DoesNotContain(word, need.Line.Text.ToLowerInvariant(), $"{need.Worry} {need.Phase}");
        }

        [Test]
        public void NeutralNeedsNameNoWorry()
        {
            foreach (var need in _lines.Needs.Where(n => n.Worry == "neutral"))
            foreach (var word in new[] { "emma", "birthday", "max", "anna", "brother", "dog", "wife" })
                StringAssert.DoesNotContain(word, need.Line.Text.ToLowerInvariant(), need.Phase);
        }

        [Test]
        public void WithoutADayTheNeutralNeedIsUsed()
        {
            Assert.AreEqual("", _voice.Worry);
            Assert.AreEqual(_lines.GetNeed("neutral", "B1_withdrawn"), _voice.NextThoughts().need);
        }
    }
}
