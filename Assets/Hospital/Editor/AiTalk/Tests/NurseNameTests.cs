using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// nurse-name-entry without Play mode: the name is cleaned, an empty name is refused, nothing is remembered, the
    /// keys of the name screen type and OK stores the name, and the start request carries it.
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.AiTalk.Tests
    /// </summary>
    public class NurseNameTests
    {
        private AiTalkSettings _settings;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            NurseName.Reset();
            _settings = ScriptableObject.CreateInstance<AiTalkSettings>();
            _settings.scenarioId = "disappointed_patient";
            _settings.nurseName = "Inspector";
        }

        [TearDown]
        public void TearDown()
        {
            NurseName.Reset();
            Object.DestroyImmediate(_settings);
            if (_root != null)
                Object.DestroyImmediate(_root);
        }

        [Test]
        public void NameIsCleaned()
        {
            Assert.That(NurseName.Clean("  sARA  de   vos "), Is.EqualTo("Sara De Vos"));
            Assert.That(NurseName.Clean("Jo3hn!"), Is.EqualTo("John"));
            Assert.That(NurseName.Clean("o'brien-smith"), Is.EqualTo("O'brien-smith"));
            Assert.That(NurseName.Clean("abcdefghijklmnopqrstuvwxyz").Length, Is.EqualTo(NurseName.MaxLength));
        }

        [Test]
        public void EmptyNameIsRefused()
        {
            Assert.That(NurseName.Set("   "), Is.False);
            Assert.That(NurseName.Set("123"), Is.False);
            Assert.That(NurseName.IsSet, Is.False);
        }

        [Test]
        public void EnteredNameWinsOverTheInspectorName()
        {
            Assert.That(NurseName.For(_settings), Is.EqualTo("Inspector"), "no name typed: the inspector name (test scenes)");
            NurseName.Set("sara");
            Assert.That(NurseName.For(_settings), Is.EqualTo("Sara"));
            StringAssert.Contains("\"nurse_name\":\"Sara\"", new AiTalkClient(_settings).StartRequestJson());
            NurseName.Reset();
            Assert.That(NurseName.IsSet, Is.False, "a new run starts without a name");
        }

        [Test]
        public void KeysTypeAndOkStoresTheName()
        {
            var entry = BuildEntry(out var panel, out var field, out var hint);
            entry.Confirm();
            Assert.That(panel.activeSelf, Is.True, "OK with an empty field keeps the screen");
            StringAssert.Contains("Type your name first", hint.text);
            foreach (var letter in new[] { "L", "I", "A", "M" })
                entry.Type(letter);
            entry.Space();
            entry.Type("X");
            entry.Backspace();
            entry.Backspace();
            Assert.That(entry.Typed, Is.EqualTo("Liam"), "letters after the first are small; backspace removes");
            Assert.That(field.text, Is.EqualTo("Liam_"));
            string confirmed = null;
            entry.Confirmed += n => confirmed = n;
            entry.Confirm();
            Assert.That(panel.activeSelf, Is.False, "OK with a name hides the screen");
            Assert.That(NurseName.Current, Is.EqualTo("Liam"));
            Assert.That(confirmed, Is.EqualTo("Liam"));
            entry.Type("Z");
            Assert.That(entry.Typed, Is.EqualTo("Liam"), "a hidden screen does not type");
        }

        private NurseNameEntry BuildEntry(out GameObject panel, out TMP_Text field, out TMP_Text hint)
        {
            _root = new GameObject("Name Entry Test");
            panel = new GameObject("Panel");
            panel.transform.SetParent(_root.transform);
            field = new GameObject("Field").AddComponent<TextMeshPro>();
            field.transform.SetParent(panel.transform);
            hint = new GameObject("Hint").AddComponent<TextMeshPro>();
            hint.transform.SetParent(panel.transform);
            var entry = _root.AddComponent<NurseNameEntry>();
            var serialized = new SerializedObject(entry);
            serialized.FindProperty("_panel").objectReferenceValue = panel;
            serialized.FindProperty("_field").objectReferenceValue = field;
            serialized.FindProperty("_hint").objectReferenceValue = hint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return entry;
        }
    }
}
