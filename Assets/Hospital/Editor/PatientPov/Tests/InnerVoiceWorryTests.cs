using NUnit.Framework;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.PatientPov.Tests
{
    /// <summary>
    /// patient-view-follows-day without Play mode: the patient's thought belongs to the hidden worry of the day, the
    /// neutral thought is used without a day, and the thoughts from InnerVoiceByWorry.json have their clips.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.PatientPov.Tests
    /// </summary>
    public class InnerVoiceWorryTests
    {
        private InnerVoiceLines _lines;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            PatientDayState.Reset();
            _lines = ScriptableObject.CreateInstance<InnerVoiceLines>();
            _lines.Lines.Clear();
            Assert.IsTrue(PatientPovSetup.FillWorryThoughts(_lines), "the json fills the worry sets");
            _go = new GameObject("Inner Voice Test");
        }

        [TearDown]
        public void TearDown()
        {
            PatientDayState.Reset();
            Object.DestroyImmediate(_lines);
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void EveryWorryHasFourThoughtsWithClips()
        {
            Assert.AreEqual(4, _lines.Worries.Count);
            foreach (var set in _lines.Worries)
            {
                Assert.AreEqual(4, set.Lines.Count, set.Worry);
                foreach (var line in set.Lines)
                    Assert.IsTrue(line.Clip != null && !string.IsNullOrEmpty(line.Text), $"{set.Worry} {line.Emotion}");
            }
            Assert.AreEqual(4, _lines.Lines.Count, "four neutral thoughts");
        }

        [Test]
        public void BrotherDayThinksAboutHisLeg()
        {
            var line = _lines.Get(Emotion.Fear, "losing_leg");
            StringAssert.Contains("leg", line.Text);
            StringAssert.DoesNotContain("she", line.Text.ToLowerInvariant());
        }

        [Test]
        public void NoDayGivesNeutralThoughtWithoutAWorry()
        {
            var voice = _go.AddComponent<InnerVoice>();
            Assert.AreEqual("", voice.Worry);
            var text = _lines.Get(Emotion.Sadness, voice.Worry).Text.ToLowerInvariant();
            foreach (var word in new[] { "eight", "birthday", "max", "anna", "brother" })
                StringAssert.DoesNotContain(word, text);
        }

        [Test]
        public void TheDrawnDayDecidesTheThought()
        {
            var voice = _go.AddComponent<InnerVoice>();
            PatientDayState.Set("disappointed_patient", new AiDay { id = "sad+fine+birthday+baker" });
            Assert.AreEqual("birthday", voice.Worry);
            StringAssert.Contains("eight", _lines.Get(Emotion.Sadness, voice.Worry).Text);
            PatientDayState.Set("disappointed_patient", new AiDay { id = "angry+fine+dog" });
            StringAssert.Contains("Max", _lines.Get(Emotion.Sadness, voice.Worry).Text);
        }
    }
}
