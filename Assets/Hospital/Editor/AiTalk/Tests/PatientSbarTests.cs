using NUnit.Framework;
using ProCommVR.AiTalk;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk.Tests
{
    /// <summary>
    /// patient-sbar-sheet without Play mode: with two blocks the Patient page renders S+B on side 1, A+R on side 2 after
    /// turning over; with four blocks (sbar-one-page) S, B, A and R stacked on one page. The letter bar colour per letter,
    /// and the running text without "sbar".
    /// Run: Unity -batchmode -runTests -testPlatform EditMode -testFilter ProCommVR.Hospital.AiTalk.Tests
    /// </summary>
    public class PatientSbarTests
    {
        private GameObject _root;
        private PatientFilePage _page;
        private TextMeshProUGUI _body;
        private PatientFilePage.Block[] _blocks;
        private GameObject _button;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Patient Page", typeof(RectTransform));
            _root.SetActive(false);
            _page = _root.AddComponent<PatientFilePage>();
            var title = Text("Title");
            _body = Text("Body");
            _button = new GameObject("Button Turn Over", typeof(RectTransform));
            _button.transform.SetParent(_root.transform, false);
            var so = new SerializedObject(_page);
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_body").objectReferenceValue = _body;
            so.FindProperty("_turnOverButton").objectReferenceValue = _button;
            so.FindProperty("_turnOverLabel").objectReferenceValue = Text("Turn Label");
            so.ApplyModifiedPropertiesWithoutUndo();
            Wire(2);
        }

        /// <summary>Gives the page this many blocks (2: two sides, 4: one page) and, with 4, the sheet area 113..-111.</summary>
        private void Wire(int count)
        {
            _blocks = new PatientFilePage.Block[count];
            for (var i = 0; i < count; i++)
                _blocks[i] = Block("Block " + i);
            var so = new SerializedObject(_page);
            if (count == 4)
            {
                so.FindProperty("_sheetTop").floatValue = 113f;
                so.FindProperty("_sheetBottom").floatValue = -111f;
            }
            var blocks = so.FindProperty("_blocks");
            blocks.arraySize = count;
            for (var i = 0; i < count; i++)
            {
                var e = blocks.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Root").objectReferenceValue = _blocks[i].Root;
                e.FindPropertyRelative("Bar").objectReferenceValue = _blocks[i].Bar;
                e.FindPropertyRelative("Letter").objectReferenceValue = _blocks[i].Letter;
                e.FindPropertyRelative("Name").objectReferenceValue = _blocks[i].Name;
                e.FindPropertyRelative("Body").objectReferenceValue = _blocks[i].Body;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void SideOneShowsSituationAndBackground()
        {
            _page.Show(Meta());
            Assert.IsTrue(_page.ShowsSbar);
            Assert.AreEqual("SB", _page.SideLetters);
            Assert.AreEqual("S", _blocks[0].Letter.text);
            StringAssert.Contains("<b>Diagnosis:</b> infection of the right knee replacement", _blocks[0].Body.text);
            StringAssert.Contains("flucloxacillin", _blocks[1].Body.text);
            Assert.IsFalse(_body.gameObject.activeSelf, "the running text is hidden");
            Assert.IsTrue(_button.activeSelf, "the side button is shown");
            Assert.AreNotEqual(_blocks[0].Bar.color, _blocks[1].Bar.color, "S and B have their own colour");
        }

        [Test]
        public void TurningOverShowsAssessmentAndRecommendation()
        {
            _page.Show(Meta());
            _page.TurnOver();
            Assert.AreEqual(1, _page.Side);
            Assert.AreEqual("AR", _page.SideLetters);
            StringAssert.Contains("7/10", _blocks[0].Body.text);
            StringAssert.Contains("RECOMMENDATION", _blocks[1].Name.text);
            _page.TurnOver();
            Assert.AreEqual("SB", _page.SideLetters, "turning again shows the front");
        }

        [Test]
        public void FourBlocksShowTheWholeSheetOnOnePage()
        {
            Wire(4);
            _page.Show(Meta());
            Assert.AreEqual(1, _page.Sides);
            Assert.AreEqual("SBAR", _page.SideLetters);
            StringAssert.Contains("RECOMMENDATION", _blocks[3].Name.text);
            StringAssert.Contains("7/10", _blocks[2].Body.text);
            Assert.IsFalse(_button.activeSelf, "no side button on a one-page sheet");
            _page.TurnOver();
            Assert.AreEqual(0, _page.Side, "one page: nothing to turn");
            var previousBottom = 113.01f;
            foreach (var block in _blocks)
            {
                var rect = (RectTransform)block.Root.transform;
                var blockTop = rect.anchoredPosition.y + rect.sizeDelta.y / 2f;
                var blockBottom = rect.anchoredPosition.y - rect.sizeDelta.y / 2f;
                Assert.LessOrEqual(blockTop, previousBottom, $"{block.Root.name} starts below the block above it");
                Assert.Greater(rect.sizeDelta.y, 0f);
                previousBottom = blockBottom;
            }
            Assert.GreaterOrEqual(previousBottom, -111.01f, "the last block ends inside the sheet");
        }

        [Test]
        public void TextHoldsAllRows()
        {
            _page.Show(Meta());
            StringAssert.Contains("knee replacement", _page.Text);
            StringAssert.Contains("Pain:</b> 7/10", _page.Text);
            StringAssert.Contains("SBAR NURSE REPORT", _page.Title);
        }

        [Test]
        public void WithoutSbarTheRunningTextIsShown()
        {
            _page.Show(new AiScenarioMeta { chart = new AiCaseMeta { title = "PATIENT FILE: ROOM 1A", text = "Old file" } });
            Assert.IsFalse(_page.ShowsSbar);
            Assert.IsTrue(_body.gameObject.activeSelf);
            Assert.AreEqual("Old file", _body.text);
            Assert.IsFalse(_blocks[0].Root.activeSelf);
            Assert.IsFalse(_button.activeSelf);
            _page.TurnOver();
            Assert.AreEqual(0, _page.Side, "no sheet: nothing to turn");
        }

        private static AiScenarioMeta Meta() => new AiScenarioMeta
        {
            sbar = new AiSbar
            {
                title = "SBAR NURSE REPORT: ROOM 1A",
                sections = new[]
                {
                    Section("S", "SITUATION", "Diagnosis", "infection of the right knee replacement."),
                    Section("B", "BACKGROUND", "Medications", "IV flucloxacillin 2 g, 4x a day."),
                    Section("A", "ASSESSMENT", "Pain", "7/10 at 6 am."),
                    Section("R", "RECOMMENDATION", "Plan", "IV antibiotics for a few more days."),
                },
            },
        };

        private static AiSbarSection Section(string letter, string name, string label, string value) => new AiSbarSection
        {
            letter = letter, name = name, rows = new[] { new AiSbarRow { label = label, value = value } },
        };

        private TextMeshProUGUI Text(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : _root.transform, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private PatientFilePage.Block Block(string name)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(_root.transform, false);
            var bar = new GameObject("Bar", typeof(RectTransform)).AddComponent<Image>();
            bar.transform.SetParent(root.transform, false);
            return new PatientFilePage.Block
            {
                Root = root, Bar = bar, Letter = Text("Letter", root.transform), Name = Text("Name", root.transform),
                Body = Text("Rows", root.transform),
            };
        }
    }
}
