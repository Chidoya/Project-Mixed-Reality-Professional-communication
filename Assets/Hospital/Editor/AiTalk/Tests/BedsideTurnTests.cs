using NUnit.Framework;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>bedside-actions: the turn and the event of the AI server are parsed with the offered action and the answer.</summary>
    public class BedsideTurnTests
    {
        [Test]
        public void TurnWithAnAcceptedOfferIsParsed()
        {
            var turn = JsonUtility.FromJson<AiTurn>("{\"reply\":\"Yes, please.\",\"offered_action\":\"give_water\",\"accepts\":true}");
            Assert.That(turn.offered_action, Is.EqualTo("give_water"));
            Assert.That(turn.accepts, Is.True);
        }

        [Test]
        public void TurnWithoutAnOfferIsNotAccepted()
        {
            var turn = JsonUtility.FromJson<AiTurn>("{\"reply\":\"Hm.\"}");
            Assert.That(string.IsNullOrEmpty(turn.offered_action), Is.True);
            Assert.That(turn.accepts, Is.False);
        }

        [Test]
        public void EventReactionIsParsed()
        {
            var turn = JsonUtility.FromJson<AiTurn>("{\"kind\":\"event\",\"reply\":\"Thank you. That's better.\",\"audio_wav_base64\":\"UklGRg==\"}");
            Assert.That(turn.reply, Is.EqualTo("Thank you. That's better."));
            Assert.That(turn.audio_wav_base64, Is.Not.Empty);
        }
    }
}
