using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Testing;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// goodbye-ends-the-talk (roadmap 39): puts the checklist of his needs on the Goal page of Jalil's clipboard. The
    /// page's body (task, warning, night notes) keeps the upper part; below it a title and an area for the rows. The
    /// <see cref="NeedsChecklist"/> itself sits on the patient (always active; the clipboard's AudioSource plays the pen) with an AudioSource for the pen sound,
    /// so it hears every turn while another page is open. Called from LiamPrototype1Setup after PatientFilePageSetup;
    /// Jalil's DevClipboardSetup stays unchanged.
    /// </summary>
    public static class NeedsChecklistSetup
    {
        private const string LogPrefix = "[ProCommVR] Needs checklist: ";
        public const string PenClipPath = "Assets/Hospital/Audio/Clipboard/PenStrike.wav";

        // The body of the Goal page spans y 115..-111 (DevClipboardSetup: centre 0,2, 206 x 226).
        private const float BodyTop = 115f, BodyBottom = -111f, Split = 8f, Width = 206f, TitleHeight = 11f;

        public static NeedsChecklist AddToClipboard(AiNpc npc)
        {
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            if (clipboard == null)
                throw new System.InvalidOperationException(LogPrefix + "no clipboard in the scene.");
            var serialized = new SerializedObject(clipboard);
            var pages = serialized.FindProperty("_pages");
            var names = serialized.FindProperty("_pageNames");
            GameObject goal = null;
            for (var i = 0; i < names.arraySize; i++)
                if (names.GetArrayElementAtIndex(i).stringValue == PatientFilePageSetup.GoalPageName)
                    goal = pages.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
            if (goal == null)
                throw new System.InvalidOperationException(LogPrefix + "the clipboard has no Goal page (run PatientFilePageSetup first).");
            var body = goal.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(l => l.name == "Body");
            if (body == null)
                throw new System.InvalidOperationException(LogPrefix + "the Goal page has no Body label.");

            // The body keeps the upper part of the page.
            var bodyRect = (RectTransform)body.transform;
            bodyRect.sizeDelta = new Vector2(Width, BodyTop - Split);
            bodyRect.anchoredPosition = new Vector2(bodyRect.anchoredPosition.x, (BodyTop + Split) / 2f);

            var title = Object.Instantiate(body, body.transform.parent, false);
            title.name = "Checklist Title";
            title.text = "<b>What he needs today</b>";
            title.enableAutoSizing = false;
            title.fontSize = body.fontSize;
            var titleRect = (RectTransform)title.transform;
            titleRect.sizeDelta = new Vector2(Width, TitleHeight);
            titleRect.anchoredPosition = new Vector2(bodyRect.anchoredPosition.x, Split - TitleHeight / 2f);

            var area = new GameObject("Checklist", typeof(RectTransform));
            var areaRect = (RectTransform)area.transform;
            areaRect.SetParent(body.transform.parent, false);
            areaRect.anchorMin = areaRect.anchorMax = bodyRect.anchorMin;
            areaRect.pivot = new Vector2(0.5f, 1f);
            var areaTop = Split - TitleHeight;
            areaRect.sizeDelta = new Vector2(Width, areaTop - BodyBottom);
            areaRect.anchoredPosition = new Vector2(bodyRect.anchoredPosition.x, areaTop);

            // The pen sound comes from the clipboard; the checklist itself sits on the patient (always active): the
            // clipboard hangs on the left controller, which XRI turns off while it is not tracked, so no turn is missed.
            var audio = clipboard.GetComponent<AudioSource>();
            if (audio == null)
                audio = clipboard.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 0.5f;
            audio.volume = 0.8f;
            var checklist = npc.gameObject.AddComponent<NeedsChecklist>();
            var so = new SerializedObject(checklist);
            so.FindProperty("_npc").objectReferenceValue = npc;
            so.FindProperty("_briefing").objectReferenceValue = serialized.FindProperty("_briefing").objectReferenceValue;
            so.FindProperty("_area").objectReferenceValue = areaRect;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_rowStyle").objectReferenceValue = body;
            so.FindProperty("_rowHeight").floatValue = 11f;
            so.FindProperty("_audio").objectReferenceValue = audio;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PenClipPath);
            if (clip == null)
                Debug.LogWarning(LogPrefix + $"no pen sound at {PenClipPath} (run Tools/AiServer/tools/gen_pen_sound.py).");
            so.FindProperty("_penClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"{LogPrefix}on {goal.name}, under the task and night notes.");
            return checklist;
        }
    }
}
