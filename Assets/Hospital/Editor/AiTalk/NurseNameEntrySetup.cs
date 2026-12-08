using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Testing;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// nurse-name-entry: puts the name screen (<see cref="NurseNameEntry"/>) on the clipboard canvas of Prototype1, on top
    /// of Jalil's pages (his DevClipboardSetup is not changed), and turns on the name check of the start computer
    /// (<see cref="AiShiftStartButton"/>). Called from LiamPrototype1Setup. Laid out in the clipboard's design units
    /// (220 x 300); a key is 19 x 22, about 2.5 cm on the board.
    /// </summary>
    public static class NurseNameEntrySetup
    {
        private const string LogPrefix = "[NurseNameEntry] ";
        private static readonly Vector2 Design = new Vector2(220f, 300f);
        private static readonly Color Paper = new Color(0.96f, 0.95f, 0.9f, 1f);
        private static readonly Color Ink = new Color(0.12f, 0.12f, 0.15f);
        private static readonly Color KeyColor = new Color(0.86f, 0.87f, 0.9f);
        private static readonly Color FieldColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color OkColor = new Color(0.55f, 0.8f, 0.6f);
        private static readonly string[] Rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        private const float KeyStep = 20.5f;
        private static readonly Vector2 KeySize = new Vector2(19f, 22f);

        public static NurseNameEntry AddToClipboard()
        {
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            var canvas = clipboard != null ? clipboard.GetComponentsInChildren<Canvas>(true).FirstOrDefault() : null;
            if (canvas == null)
                throw new System.InvalidOperationException(LogPrefix + "no clipboard canvas in the scene.");
            var parent = (RectTransform)canvas.transform;

            var holder = new GameObject("Name Entry", typeof(RectTransform));
            var holderRect = (RectTransform)holder.transform;
            holderRect.SetParent(parent, false);
            holderRect.sizeDelta = Design;
            holderRect.SetAsLastSibling(); // drawn on top of the pages and the footer
            var entry = holder.AddComponent<NurseNameEntry>();

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(holderRect, false);
            panelRect.sizeDelta = Design;
            var paper = panel.GetComponent<Image>();
            paper.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            paper.type = Image.Type.Sliced;
            paper.color = Paper;
            paper.raycastTarget = true; // blocks the laser on the clipboard buttons below

            Label(panelRect, "Title", "<b>WHAT IS YOUR NAME?</b>", 14f, new Vector2(0f, 122f), new Vector2(204f, 24f), TextAlignmentOptions.Center);
            var fieldBox = Box(panelRect, "Field", new Vector2(0f, 90f), new Vector2(200f, 28f), FieldColor);
            var field = Label(fieldBox, "Text", "_", 13f, new Vector2(4f, 0f), new Vector2(188f, 26f), TextAlignmentOptions.MidlineLeft);
            var hint = Label(panelRect, "Hint", "", 7.5f, new Vector2(0f, 64f), new Vector2(204f, 16f), TextAlignmentOptions.Center);

            float[] rowY = { 34f, 8f, -18f };
            for (var r = 0; r < Rows.Length; r++)
            {
                var row = Rows[r];
                var shift = r == 2 ? -18f : 0f; // the last row leaves room for Backspace
                for (var i = 0; i < row.Length; i++)
                {
                    var x = (i - (row.Length - 1) / 2f) * KeyStep + shift;
                    var letter = row[i].ToString();
                    var button = Button(panelRect, letter, new Vector2(x, rowY[r]), KeySize, KeyColor);
                    UnityEventTools.AddStringPersistentListener(button.onClick, entry.Type, letter);
                }
            }
            var lastX = (Rows[2].Length - 1) / 2f * KeyStep - 18f;
            AddListener(Button(panelRect, "<-", new Vector2(lastX + KeyStep / 2f + 20f, rowY[2]), new Vector2(36f, 22f), KeyColor), entry.Backspace);
            AddListener(Button(panelRect, "space", new Vector2(0f, -46f), new Vector2(120f, 22f), KeyColor), entry.Space);
            AddListener(Button(panelRect, "OK", new Vector2(0f, -88f), new Vector2(120f, 32f), OkColor, 12f), entry.Confirm);

            var serialized = new SerializedObject(entry);
            serialized.FindProperty("_panel").objectReferenceValue = panel;
            serialized.FindProperty("_field").objectReferenceValue = field;
            serialized.FindProperty("_hint").objectReferenceValue = hint;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var start = Object.FindAnyObjectByType<AiShiftStartButton>(FindObjectsInactive.Include);
            if (start != null)
            {
                var serializedStart = new SerializedObject(start);
                serializedStart.FindProperty("_requireNurseName").boolValue = true;
                serializedStart.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning(LogPrefix + "no start computer (AiShiftStartButton): the shift does not wait for a name.");
            }
            Debug.Log(LogPrefix + $"name screen on the clipboard ({clipboard.name}), start computer needs a name: {start != null}.");
            return entry;
        }

        private static void AddListener(Button button, UnityAction action) => UnityEventTools.AddPersistentListener(button.onClick, action);

        private static RectTransform Box(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)box.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = box.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 6f;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Button Button(RectTransform parent, string text, Vector2 position, Vector2 size, Color color, float fontSize = 9f)
        {
            var rect = Box(parent, $"Key {text}", position, size, color);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.8f, 0.85f, 0.95f);
            colors.pressedColor = new Color(0.6f, 0.65f, 0.75f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            Label(rect, "Label", $"<b>{text}</b>", fontSize, Vector2.zero, size, TextAlignmentOptions.Center);
            return button;
        }

        private static TextMeshProUGUI Label(RectTransform parent, string name, string text, float fontSize, Vector2 position, Vector2 size,
            TextAlignmentOptions alignment)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)labelObject.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = Ink;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }
    }
}
