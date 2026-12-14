using NUnit.Framework;
using ProCommVR.AiTalk;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// goodbye-ends-the-talk (roadmap 39) without Play mode: the server's JSON (meta.checklist, checklist_done) parses,
    /// the Goal page shows one row per need plus "Say goodbye", a done id plays the pen sound once and draws the line
    /// over its row, and a new conversation (fewer done ids) starts with nothing struck.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.AiTalk.Tests
    /// </summary>
    public class NeedsChecklistTests
    {
        private const string MetaJson = "{\"checklist\":{\"title\":\"<b>What he needs today</b>\",\"items\":[" +
            "{\"id\":\"feel_heard\",\"text\":\"Name the feeling he shows\"},{\"id\":\"pain\",\"text\":\"Ask about his pain\"}," +
            "{\"id\":\"worry\",\"text\":\"Ask about what he hints at\"},{\"id\":\"goodbye\",\"text\":\"Say goodbye\"}]}}";

        private GameObject _root;
        private NeedsChecklist _checklist;
        private TextMeshProUGUI _title;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Pages", typeof(RectTransform));
            _checklist = _root.AddComponent<NeedsChecklist>();
            var area = new GameObject("Checklist", typeof(RectTransform));
            area.transform.SetParent(_root.transform, false);
            ((RectTransform)area.transform).sizeDelta = new Vector2(206f, 100f);
            _title = new GameObject("Title", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            _title.transform.SetParent(_root.transform, false);
            var so = new SerializedObject(_checklist);
            so.FindProperty("_area").objectReferenceValue = area.transform;
            so.FindProperty("_title").objectReferenceValue = _title;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static AiChecklist Checklist() => JsonUtility.FromJson<AiScenarioMeta>(MetaJson).checklist;

        [Test]
        public void ServerJsonParses()
        {
            var checklist = Checklist();
            Assert.IsTrue(checklist.Present);
            Assert.AreEqual(4, checklist.items.Length);
            Assert.AreEqual("goodbye", checklist.items[3].id);
            var turn = JsonUtility.FromJson<AiTurn>("{\"reply\":\"Okay.\",\"checklist_done\":[\"pain\"]}");
            CollectionAssert.AreEqual(new[] { "pain" }, turn.checklist_done);
            Assert.IsFalse(JsonUtility.FromJson<AiScenarioMeta>("{}").checklist?.Present ?? false, "no checklist: hidden");
        }

        [Test]
        public void ShowsOneRowPerNeedAndGoodbyeLast()
        {
            _checklist.Show(Checklist(), new string[0]);
            Assert.AreEqual(4, _checklist.Lines.Count);
            StringAssert.Contains("Name the feeling he shows", _checklist.Lines[0]);
            StringAssert.Contains("Say goodbye", _checklist.Lines[3]);
            StringAssert.Contains("What he needs today", _title.text);
            Assert.AreEqual(0, _checklist.PenSounds);
        }

        [Test]
        public void DoneNeedIsStruckOnceWithThePen()
        {
            var checklist = Checklist();
            _checklist.Show(checklist, new string[0]);
            _checklist.Show(checklist, new[] { "pain" });
            Assert.AreEqual(1, _checklist.PenSounds);
            Assert.AreEqual(0f, _checklist.DrawnOf("pain"));
            _checklist.Tick(0.1f);
            Assert.That(_checklist.DrawnOf("pain"), Is.GreaterThan(0f).And.LessThan(1f), "the line is drawn, not shown at once");
            _checklist.Tick(1f);
            Assert.AreEqual(1f, _checklist.DrawnOf("pain"));
            Assert.AreEqual(0f, _checklist.DrawnOf("feel_heard"), "an open need stays open");

            _checklist.Show(checklist, new[] { "pain" });
            Assert.AreEqual(1, _checklist.PenSounds, "the same id again: no second sound");
            _checklist.Show(checklist, new[] { "pain", "goodbye" });
            Assert.AreEqual(2, _checklist.PenSounds);
        }

        [Test]
        public void NewConversationStartsUnstruck()
        {
            var checklist = Checklist();
            _checklist.Show(checklist, new[] { "pain", "worry" });
            _checklist.Tick(1f);
            _checklist.Show(checklist, new string[0]);
            Assert.AreEqual(0, _checklist.Done.Count);
            Assert.AreEqual(0f, _checklist.DrawnOf("pain"));
        }
    }
}
