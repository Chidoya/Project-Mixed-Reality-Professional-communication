using ProCommVR.AiTalk;
using ProCommVR.Testing;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 46): puts <see cref="ClipboardStartPage"/> on the clipboard of
    /// Prototype1, so it opens on the Goal page at the start and when the shift starts. Called from LiamPrototype1Setup
    /// after PatientFilePageSetup (which names the Goal page). Jalil's DevClipboardSetup is not changed.
    /// </summary>
    public static class ClipboardStartPageSetup
    {
        private const string LogPrefix = "[ClipboardStartPage] ";

        public static ClipboardStartPage AddToClipboard(string pageName = "Goal")
        {
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            if (clipboard == null)
                throw new System.InvalidOperationException(LogPrefix + "no clipboard in the scene.");
            var shift = Object.FindAnyObjectByType<AiShift>(FindObjectsInactive.Include);
            if (shift == null)
                Debug.LogWarning(LogPrefix + "no AiShift in the scene: only at the start of the game.");
            var names = new SerializedObject(clipboard).FindProperty("_pageNames");
            var found = false;
            for (var i = 0; i < names.arraySize; i++)
                found |= names.GetArrayElementAtIndex(i).stringValue == pageName;
            if (!found)
                Debug.LogWarning(LogPrefix + $"the clipboard has no page \"{pageName}\": it keeps opening on the first page.");

            var start = clipboard.GetComponent<ClipboardStartPage>();
            if (start == null)
                start = clipboard.gameObject.AddComponent<ClipboardStartPage>();
            start.Configure(clipboard, shift, pageName);
            EditorUtility.SetDirty(start);
            Debug.Log(LogPrefix + $"the clipboard opens on \"{pageName}\" at the start{(shift != null ? " and when the shift starts" : "")}.");
            return start;
        }
    }
}
