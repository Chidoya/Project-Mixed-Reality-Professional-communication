using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// conversation-quick-fixes: an echo (the server heard the patient's own line back) is no turn: AiNpc raises no
    /// TurnApplied and keeps its tension and trust; a normal turn still does.
    /// </summary>
    public class EchoTurnTests
    {
        private GameObject _go;
        private AiNpc _npc;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("EchoTestNpc");
            _npc = _go.AddComponent<AiNpc>(); // no Awake in EditMode: no settings, voice or client needed for Apply
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        private void Apply(AiTurn turn) =>
            typeof(AiNpc).GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_npc, new object[] { turn });

        [Test]
        public void EchoResponseIsParsed()
        {
            var turn = JsonUtility.FromJson<AiTurn>("{\"echo\":true,\"transcript\":\"What's the point\",\"timings_ms\":{\"stt_ms\":120}}");
            Assert.That(turn.echo, Is.True);
            Assert.That(turn.ignored, Is.False, "ignored is set by AiTalkClient, never by the JSON");
        }

        [Test]
        public void IgnoredTurnChangesNothing()
        {
            var applied = 0;
            var echoes = 0;
            _npc.TurnApplied += _ => applied++;
            _npc.EchoIgnored += _ => echoes++;
            Apply(new AiTurn { echo = true, ignored = true, anger = 90, trust = 5, reply = "What's the point?" });
            Assert.That(applied, Is.EqualTo(0), "an echo raises no TurnApplied");
            Assert.That(echoes, Is.EqualTo(1), "an echo raises EchoIgnored once");
            Assert.That(_npc.Anger, Is.EqualTo(0f));
            Assert.That(_npc.Trust, Is.EqualTo(0f));
            Assert.That(_npc.LastTurn, Is.Null, "an echo is not the last turn");

            Apply(new AiTurn { anger = 60, trust = 30, reply = "Hm." });
            Assert.That(applied, Is.EqualTo(1), "a normal turn still raises TurnApplied");
            Assert.That(_npc.Anger, Is.EqualTo(60f));
            Assert.That(_npc.Trust, Is.EqualTo(30f));
        }
    }
}
