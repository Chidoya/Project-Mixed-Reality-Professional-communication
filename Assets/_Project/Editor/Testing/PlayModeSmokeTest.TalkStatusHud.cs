using System.Collections;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Session;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// The talk status HUD in Prototype1, without the AI server (the patient then waits for the server, up to 120 s).
    /// Checks: hidden in the lobby and before the conversation; near the patient after the shift starts it shows Getting
    /// ready at the top centre of the view; it stays there when the player turns; the sign in room 1A shows only the tips.
    /// Batchmode, without -quit (add -smokeTestScreenshots &lt;folder&gt; for screenshots):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunTalkStatusHud
    /// Speaking, Listening, Thinking and the patient view are checked in <see cref="RunPrototype1"/> (needs the AI server).
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        [MenuItem("ProCommVR/Tests/Prototype 1: talk status HUD (no AI server)")]
        public static void RunTalkStatusHud()
        {
            Launch("talk-status", Prototype1SceneBuilder.ScenePath);
        }

        private static IEnumerator TalkStatusHudTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            var hud = Object.FindAnyObjectByType<TalkStatusHud>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var npc = Object.FindAnyObjectByType<AiNpc>();
            var menu = Object.FindAnyObjectByType<SessionModeMenu>();
            var startButton = Object.FindAnyObjectByType<AiShiftStartButton>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            // The sign is switched off until the conversation, so look among the inactive objects too.
            var hint = System.Linq.Enumerable.FirstOrDefault(
                Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None), t => t.name == "Talk Hint");
            Check(hud != null && flow != null && npc != null && menu != null && startButton != null && origin != null && hint != null,
                "Prototype1 has the talk status HUD, the flow, the patient, the mode panel, the start computer and the sign " +
                $"(hud {hud != null}, flow {flow != null}, npc {npc != null}, menu {menu != null}, start {startButton != null}, sign {hint != null})");
            if (Errors.Count > 0)
                yield break;
            var patientSpot = (Transform)new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue;
            var camera = origin.Camera.transform;
            yield return 1f;

            Check(!hud.IsVisible, "in the lobby the talk status HUD is hidden");
            menu.Choose(SessionModeKind.Regular);
            ProCommVR.Hospital.AiTalk.NurseName.Set("Tester"); // nurse-name-entry: the shift needs a name
            startButton.Press();
            yield return 0.5f;
            Check(!hud.IsVisible, "after the start, still in the lobby, the HUD is hidden (no conversation yet)");

            // Near the patient the conversation starts; without the AI server the patient waits for it.
            flow.Teleport(patientSpot);
            foreach (var step in WaitFor(() => flow.Current == PrototypeFlow.Stage.Talking, 10f))
                yield return step;
            yield return 0.5f;
            Check(flow.Current == PrototypeFlow.Stage.Talking && npc.ConversationSeconds <= 0f,
                $"the conversation is starting and waits for the AI server ({flow.Current})");
            Check(hud.IsVisible && hud.Shown == TalkState.GettingReady && hud.Word == "Getting ready",
                $"the HUD shows Getting ready ({hud.Shown}, '{hud.Word}')");
            CheckTopCentre(hud, camera, "at the start of the conversation");
            Check(!hint.text.Contains("Listening") && !hint.text.Contains("getting ready") && !hint.text.Contains("thinking")
                  && hint.text.Contains("Y: patient view"),
                $"the sign in room 1A shows only the tips ('{hint.text.Replace("\n", " | ")}')");
            Screenshot("talk-status-getting-ready");

            // The player turns: the HUD follows and is again at the top centre.
            origin.transform.Rotate(0f, 70f, 0f);
            yield return 1.5f;
            CheckTopCentre(hud, camera, "after turning 70 degrees");
            Screenshot("talk-status-after-turn");
        }

        private static void CheckTopCentre(TalkStatusHud hud, Transform camera, string when)
        {
            var local = camera.InverseTransformPoint(hud.transform.position);
            var up = Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg;
            var side = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Check(local.z > 0.8f && local.z < 1.2f && up > 10f && up < 26f && Mathf.Abs(side) < 5f,
                $"the HUD is at the top centre of the view {when} ({local.z:0.00} m ahead, {up:0} degrees up, {side:0} to the side)");
        }
    }
}
