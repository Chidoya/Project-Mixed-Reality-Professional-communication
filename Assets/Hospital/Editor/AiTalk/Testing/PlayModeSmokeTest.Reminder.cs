using System.Collections;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Pov;
using ProCommVR.Testing;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 45 + 46), in Prototype1, no AI server needed:
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunPatientViewReminder [-smokeTestScreenshots folder]
    /// The clipboard opens on Goal at the start and again when the shift starts (after turning the page); the reminder is
    /// wired to the patient and the patient view, stays off while no switch is possible, and after three of the
    /// student's turns lights up Y on the left controller with its label; switching hides it.
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        [MenuItem("ProCommVR/Tests/Patient view reminder and Goal page first (Prototype1, no AI server)")]
        public static void RunPatientViewReminder() => LaunchDebrief("reminder", Prototype1SceneBuilder.ScenePath);

        private static IEnumerator PatientViewReminderTest()
        {
            var reminder = Object.FindAnyObjectByType<PatientViewReminder>();
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            var startPage = clipboard != null ? clipboard.GetComponent<ClipboardStartPage>() : null;
            var shift = Object.FindAnyObjectByType<AiShift>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var pov = Object.FindAnyObjectByType<PovController>();
            Check(reminder != null && clipboard != null && startPage != null && shift != null && start != null && npc != null && pov != null,
                "Prototype1 has the reminder, the clipboard with its start page, the shift and the patient view");
            if (Errors.Count > 0)
                yield break;
            yield return 0.5f;

            // 46: Goal at the start, and again when the shift starts. Batchmode tracks no controller: the left controller
            // (with the clipboard in it) is off until it is tracked, so it is turned on here, as on the headset.
            if (!clipboard.gameObject.activeInHierarchy)
            {
                for (var t = clipboard.transform; t != null; t = t.parent)
                    t.gameObject.SetActive(true);
                yield return 0.2f;
            }
            Check(clipboard.gameObject.activeInHierarchy && clipboard.PageName(clipboard.Page) == "Goal",
                $"the clipboard opens on Goal when it first shows ({clipboard.PageName(clipboard.Page)}, goal at {startPage.FindPage()})");
            clipboard.NextPage();
            Check(clipboard.PageName(clipboard.Page) != "Goal", "turning the page still works");
            Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular);
            NurseName.Set("Tester");
            start.Press();
            foreach (var step in WaitFor(() => shift.Stage == AiShift.ShiftStage.Running, 10f))
                yield return step;
            yield return 0.2f;
            Check(shift.Stage == AiShift.ShiftStage.Running && clipboard.PageName(clipboard.Page) == "Goal",
                $"the shift started on the Goal page ({shift.Stage}, {clipboard.PageName(clipboard.Page)})");
            Screenshot("clipboard-goal");

            // 45: wired, and off while no switch is possible (no conversation without the AI server).
            var serialized = new SerializedObject(reminder);
            var highlight = (ControllerButtonHighlight)serialized.FindProperty("_highlight").objectReferenceValue;
            var label = (GameObject)serialized.FindProperty("_label").objectReferenceValue;
            Check(serialized.FindProperty("_npc").objectReferenceValue == npc && serialized.FindProperty("_pov").objectReferenceValue == pov
                  && highlight != null && label != null && highlight.transform.parent.name == "Left Controller"
                  && label.transform.parent.name == "Left Controller",
                "the reminder listens to the patient and the patient view, its Y marker and label are on the left controller");
            var turn = new AiTurn { transcript = "How are you feeling today?", trust = 50 };
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(turn);
            Check(!reminder.IsShowing && pov.WhyNot() != null, $"no reminder while a switch is not possible ({pov.WhyNot()})");

            // As if a switch were possible: three turns light up Y.
            reminder.NewConversation();
            reminder.CanSwitch = () => true;
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(turn);
            yield return 0.3f;
            Check(reminder.IsShowing && highlight.IsLit && highlight.Current == ControllerButtonHighlight.Button.Secondary && label.activeSelf,
                $"after three turns Y pulses and the label shows (showing {reminder.IsShowing}, lit {highlight.IsLit}, label {label.activeSelf})");
            // For the screenshot: the left controller in front of the eyes, as when the student looks at it.
            var cam = Camera.main;
            if (cam != null)
            {
                var hand = highlight.transform.parent;
                foreach (var driver in hand.GetComponents<Behaviour>().Where(b => b.GetType().Name.Contains("TrackedPoseDriver")))
                    driver.enabled = false;
                hand.position = cam.transform.position + cam.transform.forward * 0.3f - cam.transform.up * 0.12f;
                hand.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(-30f, 0f, 0f);
                yield return 0.2f;
            }
            Screenshot("reminder-y");
            reminder.OnPovChanged(PovMode.Patient);
            Check(!reminder.IsShowing && !highlight.IsLit && !label.activeSelf, "switching to the patient view hides it");
            for (var i = 0; i < 3; i++)
                reminder.OnTurn(turn);
            Check(!reminder.IsShowing, "no reminder after the patient view was used");
        }
    }
}
