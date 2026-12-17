using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProCommVR.Hospital.AiTalk;
using UnityEngine;

namespace ProCommVR.Hospital.BedsideActions.Tests
{
    /// <summary>
    /// phone-on-nightstand (roadmap 50): his phone is one item with two actions (video_call after his yes, answer_phone
    /// when it rings). BedsideActions without an AI patient (the events are only recorded in Sent), edit mode, no scene.
    /// </summary>
    public class PhoneBindingTests
    {
        private readonly List<GameObject> _made = new();

        [TearDown]
        public void RemoveObjects()
        {
            foreach (var go in _made.Where(g => g != null))
                Object.DestroyImmediate(go);
            _made.Clear();
        }

        private (BedsideActions Actions, HandOverItem Phone) NewActions()
        {
            var phoneObject = new GameObject("Phone");
            _made.Add(phoneObject);
            var phone = phoneObject.AddComponent<HandOverItem>();
            var actionsObject = new GameObject("Bedside Actions");
            _made.Add(actionsObject);
            var actions = actionsObject.AddComponent<BedsideActions>();
            actions.Configure(null, new[]
            {
                new BedsideActions.Binding { Action = "video_call", Event = "video_call", Target = phone },
                new BedsideActions.Binding { Action = "answer_phone", Event = "answered_phone", Target = phone },
            });
            Invoke(actions, "OnEnable");
            actions.ResetAll();
            return (actions, phone);
        }

        private static void Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(target, args);

        private static void Turn(BedsideActions actions, AiTurn turn) => Invoke(actions, "OnTurn", turn);

        private static AiTurn Yes(string action) => new AiTurn { reply = "Yes, please.", offered_action = action, accepts = true };

        private static AiTurn Ring() =>
            new AiTurn { reply = "That's my son.", interruption = new AiInterruption { id = "phone_ring", sound = "phone_ring" } };

        [Test]
        public void LockedWithoutHisYes()
        {
            var (actions, phone) = NewActions();
            Turn(actions, new AiTurn { reply = "Hm.", offered_action = "video_call", accepts = false });
            Assert.That(phone.IsUnlocked, Is.False, "an offer he declines does not unlock it");
            Assert.That(phone.Complete(), Is.False);
            Assert.That(actions.Sent, Is.Empty);
        }

        [Test]
        public void YesToTheCallSendsVideoCall()
        {
            var (actions, phone) = NewActions();
            Turn(actions, Yes("video_call"));
            Assert.That(phone.IsUnlocked, Is.True);
            Assert.That(phone.Complete(), Is.True);
            Assert.That(actions.Sent, Is.EqualTo(new[] { "video_call" }), "once, not also answered_phone");
        }

        [Test]
        public void TheRingUnlocksItAndHandingItAnswers()
        {
            var (actions, phone) = NewActions();
            Turn(actions, Ring());
            Assert.That(phone.IsUnlocked, Is.True, "his phone rings: it may be handed to him");
            phone.Complete();
            Assert.That(actions.Sent, Is.EqualTo(new[] { "answered_phone" }));
        }

        [Test]
        public void HoldingItAlreadyTheOtherActionCountsAtOnce()
        {
            var (actions, phone) = NewActions();
            Turn(actions, Ring());
            phone.Complete();
            Turn(actions, Yes("video_call"));
            Assert.That(actions.Sent, Is.EqualTo(new[] { "answered_phone", "video_call" }));
            Turn(actions, Yes("video_call"));
            Assert.That(actions.Sent.Count, Is.EqualTo(2), "not twice");
        }

        [Test]
        public void ANewConversationLocksItAgain()
        {
            var (actions, phone) = NewActions();
            Turn(actions, Yes("video_call"));
            phone.Complete();
            actions.ResetAll();
            Assert.That(phone.IsUnlocked || phone.IsDone, Is.False);
            Turn(actions, Ring());
            phone.Complete();
            Assert.That(actions.Sent, Is.EqualTo(new[] { "answered_phone" }), "the ring after a reset sends its own event");
        }
    }
}
