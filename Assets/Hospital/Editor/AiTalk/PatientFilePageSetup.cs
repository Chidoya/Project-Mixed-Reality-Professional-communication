using System.Linq;
using ProCommVR.Testing;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-file-page: adds the "Patient" page to Jalil's clipboard (DevClipboard), right after "Case": a copy of the
    /// case page (same paper, fonts and auto size) with a <see cref="PatientFilePage"/> that shows the patient file from
    /// the scenario meta. Jalil's DevClipboardSetup stays unchanged; called from LiamPrototype1Setup.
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
            so.ApplyModifiedPropertiesWithoutUndo();

            // Tasks, Case, Patient, Guide (Dev stays last: DevClipboard adds it only in Dev mode)
            var at = caseIndex + 1;
            pages.InsertArrayElementAtIndex(at);
            pages.GetArrayElementAtIndex(at).objectReferenceValue = page;
            names.InsertArrayElementAtIndex(at);
            names.GetArrayElementAtIndex(at).stringValue = PageName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"{LogPrefix}added after Case ({pages.arraySize} pages).");
            return file;
        }
    }
}
