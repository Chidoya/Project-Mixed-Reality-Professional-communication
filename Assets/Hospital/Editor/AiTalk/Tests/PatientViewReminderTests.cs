using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Pov;
using ProCommVR.Testing;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 45 + 46): the rules of the patient view reminder (turns, trust drop,
    /// limits, hiding) and the clipboard's start page. Edit mode, no scene: the turns are given by hand, the clock is the
    /// test's, a switch is possible unless the test says otherwise.
    /// </summary>
    public class PatientViewReminderTests
    {
        private readonly List<GameObject> _made = new();
        private float _now;
        private bool _canSwitch;

        [TearDown]
        public void RemoveObjects()
        {
            foreach (var go in _made.Where(g => g != null))
                Object.DestroyImmediate(go);
            _made.Clear();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private (PatientViewReminder Reminder, ControllerButtonHighlight Highlight, GameObject Label) NewReminder()
        {
            _now = 100f;
            _canSwitch = true;
            var hand = Make("Left Controller");
            var highlight = new GameObject("Highlight").AddComponent<ControllerButtonHighlight>();
            highlight.transform.SetParent(hand.transform, false);
            var marker = new GameObject("Marker");
            marker.transform.SetParent(highlight.transform, false);
            marker.SetActive(false);
            var serialized = new SerializedObject(highlight);
            serialized.FindProperty("_controller").objectReferenceValue = hand.transform;
            serialized.FindProperty("_marker").objectReferenceValue = marker.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var label = new GameObject("Label");
            label.transform.SetParent(hand.transform, false);
            new GameObject("Text").AddComponent<TextMeshPro>().transform.SetParent(label.transform, false);
            label.SetActive(false);
            var reminder = Make("Reminder").AddComponent<PatientViewReminder>();
            reminder.Configure(null, null, highlight, label);
            reminder.CanSwitch = () => _canSwitch;
            reminder.Clock = () => _now;
            return (reminder, highlight, label);
        }

        private static AiTurn Said(int trust, string text = "How are you today?") => new AiTurn { transcript = text, trust = trust };

        [Test]
        public void AfterThreeTurnsWithoutYTheYButtonLightsUp()
        {
            var (reminder, highlight, label) = NewReminder();
            reminder.OnTurn(Said(50));
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.False, "not after two turns");
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.True, "after three turns");
            Assert.That(highlight.IsLit && highlight.Current == ControllerButtonHighlight.Button.Secondary, Is.True, "Y pulses");
            Assert.That(highlight.PulseCount, Is.EqualTo(1), "one buzz when it appears");
            Assert.That(label.activeSelf, Is.True);
            Assert.That(label.GetComponentInChildren<TMP_Text>(true).text, Does.Contain("see through his eyes"));
        }

        [Test]
        public void ATrustDropOfTenShowsItEarlier()
        {
            var (reminder, _, _) = NewReminder();
            reminder.OnTurn(Said(50));
            reminder.OnTurn(Said(41));
            Assert.That(reminder.IsShowing, Is.False, "a drop of 9 is not enough");
            reminder.NewConversation();
            reminder.OnTurn(Said(50));
            reminder.OnTurn(Said(40));
            Assert.That(reminder.IsShowing, Is.True, "a drop of 10 after the second turn");
        }

        [Test]
        public void OpeningEchoRetryAndFallbackAreNotTurnsOfTheStudent()
        {
            var (reminder, _, _) = NewReminder();
            reminder.OnTurn(new AiTurn { transcript = "", trust = 50 }); // his opening line
            reminder.OnTurn(new AiTurn { transcript = "Hello", trust = 50, echo = true });
            reminder.OnTurn(new AiTurn { transcript = "Hello", trust = 50, retry = true });
            reminder.OnTurn(new AiTurn { transcript = "Hello", trust = 50, localFallback = true });
            reminder.OnTurn(Said(50));
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.False);
            Assert.That(reminder.TurnsSinceReminder, Is.EqualTo(2));
        }

        [Test]
        public void NoReminderAfterThePatientViewWasUsed()
        {
            var (reminder, _, _) = NewReminder();
            reminder.OnPovChanged(PovMode.Patient);
            reminder.OnPovChanged(PovMode.Nurse);
            for (var i = 0; i < 5; i++)
                reminder.OnTurn(Said(50 - i * 10));
            Assert.That(reminder.IsShowing, Is.False);
            Assert.That(reminder.RemindersThisConversation, Is.EqualTo(0));
        }

        [Test]
        public void SwitchingHidesIt()
        {
            var (reminder, highlight, label) = NewReminder();
            Assert.That(reminder.TryShow(), Is.True);
            reminder.OnPovChanged(PovMode.Patient);
            Assert.That(reminder.IsShowing || highlight.IsLit || label.activeSelf, Is.False);
        }

        [Test]
        public void NoReminderWhenASwitchIsNotPossible()
        {
            var (reminder, _, _) = NewReminder();
            _canSwitch = false; // too far from him, too soon, no conversation
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.False);
            Assert.That(reminder.RemindersThisConversation, Is.EqualTo(0), "not counted");
            _canSwitch = true;
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.True, "the next turn, once it is possible");
        }

        [Test]
        public void ItHidesAfterSixSecondsAndBuzzesAgainMeanwhile()
        {
            var (reminder, highlight, label) = NewReminder();
            reminder.TryShow();
            _now += 2.1f;
            reminder.Tick();
            Assert.That(reminder.IsShowing, Is.True);
            Assert.That(highlight.PulseCount, Is.EqualTo(2), "a second buzz after 2 s");
            _now += reminder.ShowSeconds;
            reminder.Tick();
            Assert.That(reminder.IsShowing || highlight.IsLit || label.activeSelf, Is.False);
        }

        [Test]
        public void AtMostTwicePerConversationAndANewConversationCountsAgain()
        {
            var (reminder, _, _) = NewReminder();
            for (var round = 0; round < 3; round++)
            {
                for (var i = 0; i < 3; i++)
                    reminder.OnTurn(Said(50));
                reminder.Hide();
            }
            Assert.That(reminder.RemindersThisConversation, Is.EqualTo(2));
            reminder.NewConversation();
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.True);
            Assert.That(reminder.RemindersThisConversation, Is.EqualTo(1));
        }

        [Test]
        public void TheSecondReminderComesThreeTurnsAfterTheFirst()
        {
            var (reminder, _, _) = NewReminder();
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(Said(50));
            reminder.Hide();
            reminder.OnTurn(Said(50));
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.False);
            reminder.OnTurn(Said(50));
            Assert.That(reminder.IsShowing, Is.True);
        }

        // ---- The clipboard opens on the Goal page (roadmap 46) ----

        private DevClipboard NewClipboard(params string[] names)
        {
            var go = Make("Clipboard");
            var clipboard = go.AddComponent<DevClipboard>();
            var serialized = new SerializedObject(clipboard);
            var pages = serialized.FindProperty("_pages");
            var pageNames = serialized.FindProperty("_pageNames");
            pages.arraySize = names.Length;
            pageNames.arraySize = names.Length;
            for (var i = 0; i < names.Length; i++)
            {
                var page = new GameObject("Page " + names[i]);
                page.transform.SetParent(go.transform, false);
                page.SetActive(i == 0);
                pages.GetArrayElementAtIndex(i).objectReferenceValue = page;
                pageNames.GetArrayElementAtIndex(i).stringValue = names[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return clipboard;
        }

        [Test]
        public void TheClipboardOpensOnTheGoalPage()
        {
            var clipboard = NewClipboard("Tasks", "Patient", "Goal", "Guide");
            var start = clipboard.gameObject.AddComponent<ClipboardStartPage>();
            start.Configure(clipboard, null);
            Assert.That(start.ShowStartPage(), Is.True);
            Assert.That(clipboard.Page, Is.EqualTo(2));
            Assert.That(clipboard.transform.Find("Page Goal").gameObject.activeSelf, Is.True);
            Assert.That(clipboard.transform.Find("Page Tasks").gameObject.activeSelf, Is.False);
            clipboard.NextPage();
            Assert.That(clipboard.PageName(clipboard.Page), Is.EqualTo("Guide"), "turning pages works as before");
        }

        [Test]
        public void AMissingPageNameKeepsTheFirstPage()
        {
            var clipboard = NewClipboard("Case", "Guide", "Tasks");
            var start = clipboard.gameObject.AddComponent<ClipboardStartPage>();
            start.Configure(clipboard, null);
            Assert.That(start.FindPage(), Is.EqualTo(-1));
            Assert.That(start.ShowStartPage(), Is.False);
            Assert.That(clipboard.Page, Is.EqualTo(0));
        }
    }
}
