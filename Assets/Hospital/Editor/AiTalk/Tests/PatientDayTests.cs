using NUnit.Framework;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// varied-patient-day in Unity, without Play mode: the day from the AI server is parsed, kept per scenario, sent back
    /// at the start, and Try again asks a new day that avoids the last worry.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.AiTalk.Tests
    /// </summary>
    public class PatientDayTests
    {
        private const string Scenario = "disappointed_patient";
        private AiTalkSettings _settings;

        [SetUp]
        public void SetUp()
        {
            PatientDayState.Reset();
            _settings = ScriptableObject.CreateInstance<AiTalkSettings>();
            _settings.scenarioId = Scenario;
        }

        [TearDown]
        public void TearDown()
        {
            PatientDayState.Reset();
            Object.DestroyImmediate(_settings);
        }

        private static AiDay Day(string id) => new() { id = id, mood = id.Split('+')[0], room_clues = new[] { "lamp_on" } };

        [Test]
        public void MetaJsonWithDayIsParsed()
        {
            var meta = JsonUtility.FromJson<AiScenarioMeta>(
                "{\"case\":{\"title\":\"CASE\",\"text\":\"x\"},\"day\":{\"id\":\"angry+nauseous+dog\",\"mood\":\"angry\"," +
                "\"room_clues\":[\"tray_pushed_away\"],\"declines\":[\"give_water\"]}}");
            Assert.That(meta.day.Present, Is.True);
            Assert.That(meta.day.Worry, Is.EqualTo("dog"));
            Assert.That(meta.day.room_clues, Is.EqualTo(new[] { "tray_pushed_away" }));
            Assert.That(meta.day.declines, Is.EqualTo(new[] { "give_water" }));
        }

        [Test]
        public void StartRequestCarriesTheDayOfTheBriefing()
        {
            var client = new AiTalkClient(_settings);
            StringAssert.Contains("\"day\":\"random\"", client.StartRequestJson(), "no day yet: the server draws one");
            PatientDayState.Set(Scenario, Day("afraid+high_pain+losing_leg"));
            StringAssert.Contains("\"day\":\"afraid+high_pain+losing_leg\"", client.StartRequestJson());
        }

        [Test]
        public void ForceDayIsSentWhenNothingWasDrawn()
        {
            _settings.forceDay = "angry+random+dog";
            StringAssert.Contains("\"day\":\"angry+random+dog\"", new AiTalkClient(_settings).StartRequestJson());
        }

        [Test]
        public void TryAgainDrawsANewDayAndAvoidsTheLastWorry()
        {
            var client = new AiTalkClient(_settings);
            PatientDayState.Set(Scenario, Day("sad+fine+wife_dementia"));
            PatientDayState.StartNew(Scenario);
            var json = client.StartRequestJson();
            StringAssert.Contains("\"day\":\"random\"", json);
            StringAssert.Contains("\"avoid_worry\":\"wife_dementia\"", json);
        }

        [Test]
        public void DayChangedFiresOncePerNewDay()
        {
            var count = 0;
            void OnChanged(string id, AiDay day) => count++;
            PatientDayState.DayChanged += OnChanged;
            try
            {
                PatientDayState.Set(Scenario, Day("sad+fine+dog"));
                PatientDayState.Set(Scenario, Day("sad+fine+dog"));
                PatientDayState.Set(Scenario, Day("angry+fine+birthday"));
            }
            finally
            {
                PatientDayState.DayChanged -= OnChanged;
            }
            Assert.That(count, Is.EqualTo(2));
        }
    }
}
