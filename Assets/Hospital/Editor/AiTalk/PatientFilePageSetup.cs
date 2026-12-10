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
    /// patient-sbar-sheet: the page also gets the SBAR layout (two blocks with a letter bar, header and body) and a
    /// "Side 1/2" button next to the page navigation; the clipboard keeps its pages.
    /// </summary>
    public static class PatientFilePageSetup
    {
        private const string LogPrefix = "[ProCommVR] Patient file page: ";
        public const string PageName = "Patient";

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
            page.transform.SetSiblingIndex(casePage.transform.GetSiblingIndex() + 1);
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

            // Tasks, Case, Patient, Guide (Dev stays last: DevClipboard adds it only in Dev mode)
            var at = caseIndex + 1;
            pages.InsertArrayElementAtIndex(at);
            pages.GetArrayElementAtIndex(at).objectReferenceValue = page;
            names.InsertArrayElementAtIndex(at);
            names.GetArrayElementAtIndex(at).stringValue = PageName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"{LogPrefix}added after Case ({pages.arraySize} pages), as an SBAR sheet with two sides.");
            return file;
        }

        private static readonly Color HeaderColor = new Color(0.99f, 0.93f, 0.94f);
        private static readonly Color Ink = new Color(0.12f, 0.12f, 0.15f);
        private static readonly Color ButtonColor = new Color(0.86f, 0.87f, 0.9f);

        /// <summary>
        /// patient-sbar-sheet: two blocks in the body area of the page (top y 113..3, bottom y -1..-111), each a letter bar
        /// on the left, a header strip with the section name and a body with the rows; the title moves to the left of the
        /// title row and the side button sits on its right (72, 127).
        /// </summary>
        private static void BuildSbar(GameObject page, PatientFilePage file, SerializedObject so, TMP_Text title, TMP_Text body)
        {
            var parent = (RectTransform)page.transform;
            var font = body.font;
            var blocks = so.FindProperty("_blocks");
            blocks.arraySize = 2;
            const float width = 206f, height = 108f, bar = 30f, header = 14f;
            for (var i = 0; i < 2; i++)
            {
                var centreY = i == 0 ? 58f : -56f;
                var root = Rect(parent, i == 0 ? "SBAR Block Top" : "SBAR Block Bottom", new Vector2(0f, centreY), new Vector2(width, height));
                var frame = root.gameObject.AddComponent<Image>();
                frame.color = new Color(0.55f, 0.55f, 0.58f);
                frame.raycastTarget = false;
                var inner = Rect(root, "Paper", Vector2.zero, new Vector2(width - 1.2f, height - 1.2f));
                var paper = inner.gameObject.AddComponent<Image>();
                paper.color = Color.white;
                paper.raycastTarget = false;

                var barRect = Rect(root, "Letter Bar", new Vector2(-width / 2f + bar / 2f, 0f), new Vector2(bar, height));
                var barImage = barRect.gameObject.AddComponent<Image>();
                barImage.raycastTarget = false;
                var letter = Text(barRect, "Letter", "S", font, 30f, Vector2.zero, new Vector2(bar, height), TextAlignmentOptions.Center);
                letter.color = Color.white;
                letter.fontStyle = FontStyles.Bold;

                var headerRect = Rect(root, "Header", new Vector2(bar / 2f, height / 2f - header / 2f), new Vector2(width - bar, header));
                var headerImage = headerRect.gameObject.AddComponent<Image>();
                headerImage.color = HeaderColor;
                headerImage.raycastTarget = false;
                var name = Text(headerRect, "Name", "SITUATION", font, 8.5f, Vector2.zero, new Vector2(width - bar, header), TextAlignmentOptions.Center);

                var rows = Text(root, "Rows", "", font, 7.5f, new Vector2(bar / 2f + 1f, -header / 2f),
                    new Vector2(width - bar - 6f, height - header - 4f), TextAlignmentOptions.TopLeft);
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

            // the title on the left of the title row and the side button on the right of it (the bottom row holds
            // Jalil's page navigation and his Take button)
            var titleRect = title.rectTransform;
            titleRect.anchoredPosition = new Vector2(-30f, 127f);
            titleRect.sizeDelta = new Vector2(144f, 22f);
            title.alignment = TextAlignmentOptions.Left;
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
