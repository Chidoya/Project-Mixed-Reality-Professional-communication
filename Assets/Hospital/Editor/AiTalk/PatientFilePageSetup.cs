using System.Linq;
using ProCommVR.Testing;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-file-page: adds the "Patient" page to Jalil's clipboard (DevClipboard), right after "Case": a copy of the
    /// case page (same paper, fonts and auto size) with a <see cref="PatientFilePage"/> that shows the patient file from
    /// the scenario meta. Jalil's DevClipboardSetup stays unchanged; called from LiamPrototype1Setup.
    /// patient-sbar-sheet: the page also gets the SBAR layout (four blocks with a letter bar, header and body, all on one
    /// page since sbar-one-page) and a hidden side button for longer sheets; the clipboard keeps its pages.
    /// </summary>
    public static class PatientFilePageSetup
    {
        private const string LogPrefix = "[ProCommVR] Patient file page: ";
        public const string PageName = "Patient";
        public const string GoalPageName = "Goal";

        public static PatientFilePage AddToClipboard()
        {
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            if (clipboard == null)
                throw new System.InvalidOperationException(LogPrefix + "no clipboard in the scene.");
            var serialized = new SerializedObject(clipboard);
            var pages = serialized.FindProperty("_pages");
            var names = serialized.FindProperty("_pageNames");
            var caseIndex = -1;
            for (var i = 0; i < names.arraySize; i++)
            {
                if (names.GetArrayElementAtIndex(i).stringValue == PageName)
                    throw new System.InvalidOperationException(LogPrefix + "the clipboard already has a Patient page.");
                if (names.GetArrayElementAtIndex(i).stringValue == "Case")
                    caseIndex = i;
            }
            var casePage = caseIndex >= 0 ? pages.GetArrayElementAtIndex(caseIndex).objectReferenceValue as GameObject : null;
            if (casePage == null)
                throw new System.InvalidOperationException(LogPrefix + "the clipboard has no Case page.");

            var page = Object.Instantiate(casePage, casePage.transform.parent, false);
            page.name = "Page Patient";
            page.transform.SetSiblingIndex(casePage.transform.GetSiblingIndex());
            page.SetActive(false);
            var labels = page.GetComponentsInChildren<TMP_Text>(true);
            var title = labels.FirstOrDefault(l => l.name == "Title");
            var body = labels.FirstOrDefault(l => l.name == "Body");
            if (title == null || body == null)
                throw new System.InvalidOperationException(LogPrefix + "the case page has no Title or Body label.");
            title.text = "<b>PATIENT FILE</b>";
            body.text = "";

            var file = page.AddComponent<PatientFilePage>();
            var so = new SerializedObject(file);
            so.FindProperty("_briefing").objectReferenceValue = serialized.FindProperty("_briefing").objectReferenceValue;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_body").objectReferenceValue = body;
            BuildSbar(page, file, so, title, body);
            so.ApplyModifiedPropertiesWithoutUndo();

            // playtest 2026-12-13: Tasks, Patient, Goal, Guide (Dev stays last: DevClipboard adds it only in Dev mode).
            // The Case page becomes the Goal page (task, steps of a good talk, night notes; text from the scenario's
            // "case") and comes after the SBAR sheet, which already has his facts.
            var at = caseIndex;
            pages.InsertArrayElementAtIndex(at);
            pages.GetArrayElementAtIndex(at).objectReferenceValue = page;
            names.InsertArrayElementAtIndex(at);
            names.GetArrayElementAtIndex(at).stringValue = PageName;
            names.GetArrayElementAtIndex(at + 1).stringValue = GoalPageName;
            casePage.name = "Page Goal";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"{LogPrefix}added before the Goal page (was Case) ({pages.arraySize} pages), as a one-page SBAR sheet.");
            return file;
        }

        private static readonly Color HeaderColor = new Color(0.99f, 0.93f, 0.94f);
        private static readonly Color Ink = new Color(0.12f, 0.12f, 0.15f);
        private static readonly Color ButtonColor = new Color(0.86f, 0.87f, 0.9f);

        /// <summary>
        /// patient-sbar-sheet + sbar-one-page: four blocks (S, B, A, R) in the body area of the page (y 113..-111), each a
        /// letter bar on the left, a header strip with the section name and a body with the rows. The parts stretch with
        /// the block, so <see cref="PatientFilePage"/> can make each block as high as its rows need. The title spans the
        /// title row; the side button is only shown when a sheet has more sections than blocks.
        /// </summary>
        private static void BuildSbar(GameObject page, PatientFilePage file, SerializedObject so, TMP_Text title, TMP_Text body)
        {
            var parent = (RectTransform)page.transform;
            var font = body.font;
            var blocks = so.FindProperty("_blocks");
            const int count = 4;
            const float top = 113f, bottom = -111f, gap = 2f;
            const float width = 206f, bar = 26f, header = 12f;
            blocks.arraySize = count;
            so.FindProperty("_sheetTop").floatValue = top;
            so.FindProperty("_sheetBottom").floatValue = bottom;
            so.FindProperty("_blockGap").floatValue = gap;
            so.FindProperty("_headerHeight").floatValue = header;
            so.FindProperty("_minBlockHeight").floatValue = 30f;
            var height = (top - bottom - gap * (count - 1)) / count;
            string[] names = { "SBAR Block S", "SBAR Block B", "SBAR Block A", "SBAR Block R" };
            for (var i = 0; i < count; i++)
            {
                var centreY = top - height / 2f - i * (height + gap);
                var root = Rect(parent, names[i], new Vector2(0f, centreY), new Vector2(width, height));
                var frame = root.gameObject.AddComponent<Image>();
                frame.color = new Color(0.55f, 0.55f, 0.58f);
                frame.raycastTarget = false;
                var inner = Stretch(root, "Paper", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.6f, 0.6f), new Vector2(-0.6f, -0.6f));
                var paper = inner.gameObject.AddComponent<Image>();
                paper.color = Color.white;
                paper.raycastTarget = false;

                var barRect = Stretch(root, "Letter Bar", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(bar, 0f));
                var barImage = barRect.gameObject.AddComponent<Image>();
                barImage.raycastTarget = false;
                var letter = Stretch(barRect, "Letter", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
                Style(letter, font, "S", 24f, TextAlignmentOptions.Center);
                letter.color = Color.white;
                letter.fontStyle = FontStyles.Bold;

                var headerRect = Stretch(root, "Header", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(bar, -header), Vector2.zero);
                var headerImage = headerRect.gameObject.AddComponent<Image>();
                headerImage.color = HeaderColor;
                headerImage.raycastTarget = false;
                var name = Stretch(headerRect, "Name", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
                Style(name, font, "SITUATION", 8f, TextAlignmentOptions.Center);

                var rows = Stretch(root, "Rows", Vector2.zero, Vector2.one, new Vector2(bar + 4f, 2f), new Vector2(-3f, -header - 2f))
                    .gameObject.AddComponent<TextMeshProUGUI>();
                Style(rows, font, "", 7.5f, TextAlignmentOptions.TopLeft);
                rows.enableAutoSizing = true;
                rows.fontSizeMin = 5f;
                rows.fontSizeMax = 7.5f;
                rows.lineSpacing = -8f;

                var element = blocks.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Root").objectReferenceValue = root.gameObject;
                element.FindPropertyRelative("Bar").objectReferenceValue = barImage;
                element.FindPropertyRelative("Letter").objectReferenceValue = letter;
                element.FindPropertyRelative("Name").objectReferenceValue = name;
                element.FindPropertyRelative("Body").objectReferenceValue = rows;
                root.gameObject.SetActive(false);
            }

            // the title spans the title row (the bottom row holds Jalil's page navigation and his Take button); the side
            // button on the right of it only shows for a sheet with more sections than blocks
            var titleRect = title.rectTransform;
            titleRect.anchoredPosition = new Vector2(0f, 127f);
            titleRect.sizeDelta = new Vector2(200f, 22f);
            title.alignment = TextAlignmentOptions.Center;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 8f;
            title.fontSizeMax = 13f;
            var buttonRect = Rect(parent, "Button Turn Over", new Vector2(72f, 127f), new Vector2(58f, 20f));
            var image = buttonRect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 6f;
            image.color = ButtonColor;
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            UnityEventTools.AddPersistentListener(button.onClick, file.TurnOver);
            var label = Text(buttonRect, "Label", "<b>Side 1/2 ></b>", font, 8f, Vector2.zero, new Vector2(58f, 20f), TextAlignmentOptions.Center);
            buttonRect.gameObject.SetActive(false);
            so.FindProperty("_turnOverButton").objectReferenceValue = buttonRect.gameObject;
            so.FindProperty("_turnOverLabel").objectReferenceValue = label;
        }

        private static RectTransform Rect(RectTransform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Stretch(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static void Style(TextMeshProUGUI label, TMP_FontAsset font, string text, float size, TextAlignmentOptions alignment)
        {
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = Ink;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string text, TMP_FontAsset font, float size,
            Vector2 position, Vector2 box, TextAlignmentOptions alignment)
        {
            var label = Rect(parent, name, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = Ink;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }
    }
}
