using System.Collections;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Emotions;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Player;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// shift-handover: the briefing room in Prototype1, through Liam's debrief launcher. Batchmode, without -quit:
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunShiftBriefing
    /// Start shift leads to the briefing table; the tutorial waits for each control (walk, the sheet, speaking, Y into the
    /// colleague's eyes with the white figure and the demo aura, Y back) without sending a turn; the night nurse tells the
    /// day of the clipboard (spoken by the AI server); back in the lobby the task is In progress; the handover can be
    /// replayed until the conversation starts. Needs the AI server for the day and the voice (it starts with Play).
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        [MenuItem("ProCommVR/Tests/Briefing: tutorial and handover before the shift (Prototype1, needs the AI server)")]
        public static void RunShiftBriefing() => LaunchDebrief("briefing", Prototype1SceneBuilder.ScenePath);

        [MenuItem("ProCommVR/Tests/Briefing: skip the tutorial, the handover still follows (Prototype1, needs the AI server)")]
        public static void RunBriefingSkip() => LaunchDebrief("briefing-skip", Prototype1SceneBuilder.ScenePath);

        /// <summary>
        /// roadmap 37: during the tutorial the whiteboard says how to skip it; skipping in the middle of a step (here the
        /// clipboard step, the sheet not picked yet) stops the tutor and every hint, puts the sheet on the clipboard and
        /// goes straight to the night nurse's handover; after it the player is back in the lobby. A short press does nothing.
        /// </summary>
        private static IEnumerator BriefingSkipTest()
        {
            var director = Object.FindAnyObjectByType<BriefingDirector>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            var briefing = Object.FindAnyObjectByType<ScenarioBriefing>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            Check(director && start && briefing && origin, "Prototype1 has the briefing, the start computer and the rig");
            if (Errors.Count > 0)
                yield break;
            Check(!director.SkipHintShown, "no skip sign before the briefing");
            foreach (var step in WaitFor(() => briefing.IsLoaded, 240f))
                yield return step;
            Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular);
            NurseName.Set("Tester");
            var lobby = origin.transform.position;
            start.Press();
            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Tutorial && director.CurrentStepId == "move"
                                               && director.IsWaiting, 60f))
                yield return step;
            Check(director.SkipHintShown, "during the tutorial the whiteboard says how to skip it");
            Screenshot("briefing-skip-sign");
            // roadmap 61: the sign stays in view wherever the player looks
            var sign = Object.FindAnyObjectByType<ProCommVR.Hospital.Briefing.HeadLockedHint>();
            var eyes = Camera.main != null ? Camera.main.transform : origin.Camera.transform;
            Check(sign != null, "the skip sign follows the head (HeadLockedHint)");
            if (sign != null)
            {
                eyes.Rotate(0f, 150f, 0f, Space.World); // look the other way
                foreach (var step in WaitFor(() => Vector3.Angle(eyes.forward, (sign.transform.position - eyes.position).normalized) < 30f, 5f))
                    yield return step;
                var toSign = (sign.transform.position - eyes.position).normalized;
                Check(Vector3.Angle(eyes.forward, toSign) < 30f, $"after turning around the sign is still in view ({Vector3.Angle(eyes.forward, toSign):F0} deg, active {sign.isActiveAndEnabled}, shown {director.SkipHintShown}, step {director.CurrentStepId})");
                Screenshot("briefing-skip-sign-turned");
                eyes.Rotate(0f, -150f, 0f, Space.World);
            }
            origin.transform.position -= director.Seat.forward * 0.8f; // walk: the next steps
            foreach (var step in WaitFor(() => director.CurrentStepId == "turn", 40f))
                yield return step;
            Check(director.SkipHeldSeconds == 0f && !director.TutorialSkipped, "nothing held: the tutorial goes on");
            director.SkipTutorial();
            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Handover, 10f))
                yield return step;
            Check(director.Stage == BriefingDirector.BriefingStage.Handover && director.TutorialSkipped,
                $"skipped: straight to the handover ({director.Stage})");
            Check(!director.SkipHintShown && director.CurrentStepId == "" && !director.IsWaiting, "the sign and the step are gone");
            Check(!director.LeftHighlight.IsLit && !director.RightHighlight.IsLit && director.LeftHintText == "", "no lit button, no hint");
            Check(!director.Pov.IsInside, "not in the colleague's eyes");
            var sheet = (UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable)new SerializedObject(director)
                .FindProperty("_sheet").objectReferenceValue;
            Check(sheet == null || !sheet.gameObject.activeSelf, "the handover sheet is on the clipboard (as if picked)");
            director.SkipTutorial();
            Check(director.Stage == BriefingDirector.BriefingStage.Handover, "the handover itself cannot be skipped");
            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Done, 180f))
                yield return step;
            Check(director.Stage == BriefingDirector.BriefingStage.Done && director.HandoverLines.Count > 0,
                $"the night nurse told the handover ({director.HandoverLines.Count} lines) and the briefing is done");
            Check(Vector3.Distance(origin.transform.position, lobby) < 0.5f, "back in the lobby");
            yield return 1f;
        }

        private static IEnumerator ShiftBriefingTest()
        {
            var director = Object.FindAnyObjectByType<BriefingDirector>();
            var start = Object.FindAnyObjectByType<AiShiftStartButton>();
            var shift = Object.FindAnyObjectByType<AiShift>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var briefing = Object.FindAnyObjectByType<ScenarioBriefing>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var reputation = Object.FindAnyObjectByType<PatientReputation>();
            var avatar = Object.FindAnyObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
            Check(director && start && shift && npc && briefing && origin && reputation, "Prototype1 has the briefing, the start computer, the shift and the rig");
            if (Errors.Count > 0)
                yield break;
            var pov = director.Pov;
            var head = origin.Camera.transform;
            Check(director.Script != null && director.Script.Steps.Count >= 6 && director.Script.Steps.All(s => s.Say.Clip != null),
                $"the tutorial has its steps with voice clips ({director.Script?.Steps.Count} steps)");
            Check(!BriefingDirector.SkipForTests && director.ShouldRun, "the briefing will run on the first start");

            foreach (var step in WaitFor(() => briefing.IsLoaded, 240f))
                yield return step;
            Check(briefing.IsLoaded && briefing.Meta.handover != null && briefing.Meta.handover.Present,
                $"the lobby meta has the night nurse's handover ({briefing.Meta?.handover?.lines?.Length} lines)");
            var day = PatientDayState.Get(npc.ScenarioId);

            Object.FindAnyObjectByType<ProCommVR.Session.SessionModeMenu>()?.Choose(ProCommVR.Session.SessionModeKind.Regular);
            NurseName.Set("Tester");
            var lobby = origin.transform.position;
            start.Press();
            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Tutorial && director.CurrentStepId == "move"
                                               && director.IsWaiting, 60f))
                yield return step;
            var flat = new Vector3(head.position.x - director.Seat.position.x, 0f, head.position.z - director.Seat.position.z);
            Check(flat.magnitude < 0.3f, $"Start shift: the player stands at the briefing table ({flat.magnitude:0.00} m from the spot)");
            Check(shift.Stage == AiShift.ShiftStage.Lobby && shift.Task(0).Status == AiShift.TaskStatus.Waiting,
                "the task does not start before the briefing is over");
            Check(start.LabelText.StartsWith("Briefing"), $"the computer says the briefing runs ('{start.LabelText.Split('\n')[0]}')");
            // briefing-polish: the button lights up on the controller
            var left = director.LeftHighlight;
            var right = director.RightHighlight;
            Check(left != null && left.IsLit && left.Current == ControllerButtonHighlight.Button.Thumbstick && left.PulseCount > 0,
                $"walk step: the left joystick lights up and vibrates (on the model: {left?.OnModelPart})");
            Screenshot("briefing-table");

            // walk
            yield return 1f;
            Check(director.CurrentStepId == "move", "the tutorial waits until the player walks");
            origin.transform.position -= director.Seat.forward * 0.8f; // a step back from the table
            // turn (right joystick)
            foreach (var step in WaitFor(() => director.CurrentStepId == "turn" && director.IsWaiting, 40f))
                yield return step;
            Check(!left.IsLit && right != null && right.IsLit && right.Current == ControllerButtonHighlight.Button.Thumbstick,
                $"turn step: the right joystick lights up (on the model: {right?.OnModelPart})");
            origin.transform.Rotate(0f, 45f, 0f);
            foreach (var step in WaitFor(() => director.CurrentStepId == "select" && director.IsWaiting, 40f))
                yield return step;
            // the sheet
            yield return 1f;
            Check(!left.IsLit && right != null && right.IsLit && right.Current == ControllerButtonHighlight.Button.Trigger,
                "select step: the joystick is off, the right trigger lights up");
            Check(director.TutorBubble != null && director.SubtitleText == "", "the tutor's lines are above his head, not in front");
            Check(director.CurrentStepId == "select", "the tutorial waits until the sheet is selected");
            director.SelectSheet();
            Screenshot("briefing-sheet"); // playtest 2026-12-14: the text on the sheet fits the sheet
            // the clipboard (playtest 2026-12-14: first X away and back, then turn a page)
            var clipboard = director.Clipboard;
            Check(clipboard != null && clipboard.IsCarried, "the clipboard is in the hand in the briefing room");
            foreach (var step in WaitFor(() => director.CurrentStepId == "clipboard_x" && director.IsWaiting, 40f))
                yield return step;
            Check(left.IsLit && left.Current == ControllerButtonHighlight.Button.Primary && !right.IsLit,
                $"clipboard X step (before the pages): the X button lights up on the left controller (on the model: {left.OnModelPart})");
            yield return 0.5f;
            Check(director.CurrentStepId == "clipboard_x", "the tutorial waits until X is pressed twice");
            clipboard?.PutDown();
            yield return 0.3f;
            Check(director.CurrentStepId == "clipboard_x", "X once: the tutorial still waits for the clipboard to come back");
            clipboard?.Take();
            foreach (var step in WaitFor(() => director.CurrentStepId == "clipboard_page" && director.IsWaiting, 40f))
                yield return step;
            Check(right.IsLit && right.Current == ControllerButtonHighlight.Button.Trigger && !left.IsLit,
                "clipboard page step: the right trigger lights up");
            // the clipboard away during the page step: the hint says to take it with X
            clipboard?.PutDown();
            yield return 0.3f;
            Check(left.IsLit && left.Current == ControllerButtonHighlight.Button.Primary && director.LeftHintText.Contains("take your clipboard"),
                $"clipboard away in the page step: X lights up, '{director.LeftHintText}'");
            clipboard?.Take();
            yield return 0.3f;
            Check(right.IsLit && right.Current == ControllerButtonHighlight.Button.Trigger, "clipboard back: the arrow hint again");
            clipboard?.NextPage();
            // hand something over (grip), as with the patient
            foreach (var step in WaitFor(() => director.CurrentStepId == "hand_over" && director.IsWaiting, 40f))
                yield return step;
            var cup = director.HandOver;
            var cupGrab = cup != null ? cup.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>() : null;
            Check(cup != null && cupGrab != null && cupGrab.enabled && right.IsLit && right.Current == ControllerButtonHighlight.Button.Grip,
                "hand-over step: the cup may be taken, the right grip lights up");
            Screenshot("briefing-hand-over");
            Check(cup != null && cup.Complete(), "the cup goes to the colleague's hand");
            foreach (var step in WaitFor(() => director.CurrentStepId == "talk" && director.IsWaiting, 40f))
                yield return step;
            Check(clipboard == null || clipboard.IsCarried, "after the clipboard steps the clipboard is in the hand");
            Check(!left.IsLit && !right.IsLit, "talk step: no button lights up");
            // speaking: no conversation turn
            director.NotifySpoke();
            foreach (var step in WaitFor(() => director.CurrentStepId == "pov_in" && director.IsWaiting, 40f))
                yield return step;
            Check(npc.ConversationSeconds <= 0f && npc.LastTurn == null, "speaking in the tutorial sends no turn to the patient");

            // Y: through the colleague's eyes
            Check(pov.Armed, "Y works in the Y step");
            Check(left.IsLit && left.Current == ControllerButtonHighlight.Button.Secondary, "Y step: the Y button lights up on the left controller");
            var trustBefore = reputation.Value;
            pov.Toggle();
            foreach (var step in WaitFor(() => pov.IsInside && !pov.IsBusy, 10f))
                yield return step;
            var colleagueHead = pov.Colleague.GetBoneTransform(HumanBodyBones.Head).position;
            Check(Vector3.Distance(head.position, colleagueHead) < 0.35f,
                $"Y: the camera is at the colleague's eyes ({Vector3.Distance(head.position, colleagueHead):0.00} m from his head)");
            Check(avatar != null && avatar.IsVisible, "the player sees themself as the white figure");
            Check(Mathf.Approximately(reputation.Value, director.Script.DemoTrust), $"the aura shows the demo trust ({reputation.Value})");
            var toAvatar = avatar.transform.position - head.position;
            toAvatar.y = 0f;
            var forward = head.forward;
            forward.y = 0f;
            Check(Vector3.Angle(forward, toAvatar) < 35f, $"the colleague looks at the player ({Vector3.Angle(forward, toAvatar):0} deg)");
            yield return 0.3f; // the director turns the light off the frame after the step is met
            Check(!left.IsLit, "inside his eyes the Y light is off");
            var thought = director.Script.ColleagueThought.Text;
            foreach (var step in WaitFor(() => director.SubtitleText.Contains(thought), 10f))
                yield return step;
            Check(director.SubtitleText.Contains(thought), "the colleague's thought stays in front of the player");
            yield return 1f;
            Screenshot("briefing-colleague-view");
            foreach (var step in WaitFor(() => director.CurrentStepId == "pov_out" && director.IsWaiting, 60f))
                yield return step;
            pov.Toggle();
            foreach (var step in WaitFor(() => !pov.IsInside && !pov.IsBusy, 10f))
                yield return step;
            Check(!avatar.IsVisible && Mathf.Approximately(reputation.Value, trustBefore),
                $"Y back: own eyes, the trust is back ({reputation.Value} = {trustBefore})");

            // the handover
            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Handover, 60f))
                yield return step;
            Check(!pov.Armed && !pov.Toggle(), "after the tutorial Y does nothing in the briefing room");
            var lines = director.HandoverLines.ToList();
            Check(lines.Count >= 5 && lines.Count <= 7, $"the night nurse has 5 to 7 lines ({lines.Count})");
            // handover-gives-context: one observation of the worry (a name may be heard), never the worry itself
            var worryWords = new[] { "dementia", "dog", "birthday", "granddaughter", "lost his leg", "lose his leg" };
            Check(!lines.Any(l => worryWords.Any(w => l.Contains(w))), "the handover does not tell the hidden worry");
            Check(lines.Count > 1 && lines[1].StartsWith("So, how is he today?"), $"the second line says how he is today ('{(lines.Count > 1 ? lines[1] : "")}')");
            var observation = lines.Count > 1 ? lines[lines.Count - 2] : "";
            Check(observation.StartsWith("He "), $"the line before the closing is the night nurse's observation ('{observation}')");
            var firstPart = BriefingDirector.SplitForBubble(lines.FirstOrDefault() ?? "~", director.Script.BubbleMaxChars).First();
            var nurseBubble = director.NurseBubble;
            foreach (var step in WaitFor(() => nurseBubble != null && nurseBubble.Text.Contains(firstPart), 40f))
                yield return step;
            Check(nurseBubble != null && nurseBubble.Text.Contains(firstPart) && director.SubtitleText == "",
                $"the night nurse's first line is above her head, the panel in front is empty ('{nurseBubble?.Text}')");
            Check(nurseBubble != null && Vector3.Distance(nurseBubble.transform.position, nurseBubble.Head.position) < 0.6f
                  && nurseBubble.transform.position.y > nurseBubble.Head.position.y,
                "the bubble floats just above her head");
            Check(director.HandoverClipCount == lines.Count, $"every handover line was spoken by the server ({director.HandoverClipCount}/{lines.Count})");
            Screenshot("briefing-handover");

            foreach (var step in WaitFor(() => director.Stage == BriefingDirector.BriefingStage.Done, 120f))
                yield return step;
            yield return 1f;
            var back = origin.transform.position - lobby;
            Check(back.magnitude < 0.05f, $"after the handover the player is back in the lobby ({back.magnitude:0.00} m)");
            Check(shift.Stage == AiShift.ShiftStage.Running && shift.Task(0).Status == AiShift.TaskStatus.InProgress,
                "the task is In progress after the briefing");
            Check(director.Played && !director.ShouldRun, "the briefing is played once per run (Try again skips it)");
            Check(PatientDayState.Get(npc.ScenarioId)?.id == day?.id, "the handover told the same day as the clipboard");

            // replay in the lobby, until the conversation starts
            Check(director.CanReplay, "Replay handover is offered in the lobby");
            director.ReplayHandover();
            yield return 0.5f;
            Check(director.IsReplaying && director.SubtitleText.Length > 0, "the replay plays the handover with subtitles");
            Screenshot("briefing-replay");
        }
    }
}
