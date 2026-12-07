using System.Collections;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Emotions;
using ProCommVR.Session;
using ProCommVR.Testing;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// Prototype1 in Dev mode, without the AI server. Checks: the mode panel stands in front of the player at the start
    /// and overlaps nothing in the lobby; before the choice the clipboard has 3 pages; Dev mode hides the panel and adds
    /// the Dev page as the last page; a second choice is refused (the mode holds for the run); a Dev emotion button
    /// changes the patient's emotion; the nurse view still shows no progress bar and no HUD; the computer starts the shift
    /// after the choice. Batchmode, without -quit (add -smokeTestScreenshots &lt;folder&gt; for screenshots):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunPrototype1DevMode
    /// Try again with the real conversation is checked in <see cref="RunPrototype1"/> (needs the AI server).
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        [MenuItem("ProCommVR/Tests/Prototype 1: Dev mode (no AI server)")]
        public static void RunPrototype1DevMode()
        {
            Launch("prototype1-dev", Prototype1SceneBuilder.ScenePath);
        }

        private static IEnumerator Prototype1DevModeTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            var menu = Object.FindAnyObjectByType<SessionModeMenu>();
            var clipboard = Object.FindAnyObjectByType<DevClipboard>(FindObjectsInactive.Include);
            var holder = Object.FindAnyObjectByType<EmotionHolder>();
            var hud = Object.FindAnyObjectByType<EmotionHud>();
            var progressBar = Object.FindAnyObjectByType<ConversationProgressBar>();
            var shift = Object.FindAnyObjectByType<AiShift>();
            var startButton = Object.FindAnyObjectByType<AiShiftStartButton>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            Check(menu != null && menu.Mode != null && clipboard != null && holder != null && hud != null && progressBar != null
                  && shift != null && startButton != null && origin != null,
                "Prototype1 has the mode panel, the clipboard, the patient's emotions, the HUD, the bar and the shift");
            if (Errors.Count > 0)
                yield break;
            yield return 1f;

            // ---- The panel at the start ----
            Check(menu.IsShown && !menu.Mode.IsChosen, "the game starts with the mode panel and no mode chosen");
            var buttons = Object.FindObjectsByType<SessionModeButton>(FindObjectsSortMode.None);
            Check(buttons.Length == 2 && buttons.Any(b => b.Mode == SessionModeKind.Regular) && buttons.Any(b => b.Mode == SessionModeKind.Dev),
                $"the panel has a Regular and a Dev button ({buttons.Length})");
            var camera = origin.Camera.transform;
            var panelBounds = new Bounds(menu.transform.GetChild(0).GetChild(0).position, Vector3.zero);
            foreach (var renderer in menu.GetComponentsInChildren<Renderer>())
                panelBounds.Encapsulate(renderer.bounds);
            var toPanel = panelBounds.center - camera.position;
            var angle = Vector3.Angle(Flat(camera.forward), Flat(toPanel));
            Check(Flat(toPanel).magnitude > 0.4f && Flat(toPanel).magnitude < 1.2f && angle < 25f,
                $"the panel stands in front of the player ({Flat(toPanel).magnitude:0.00} m, {angle:0} degrees)");
            Physics.SyncTransforms();
            var overlaps = Physics.OverlapBox(panelBounds.center, panelBounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.transform.IsChildOf(menu.transform)).Select(c => c.name).ToArray();
            Check(overlaps.Length == 0, $"the panel overlaps nothing in the lobby ({string.Join(", ", overlaps)})");
            Check(clipboard.PageCount == 4 && !clipboard.DevMode, $"before the choice the clipboard has no Dev page ({clipboard.PageCount} pages)");
            Screenshot("prototype1-mode-panel");
            startButton.Press();
            yield return null;
            Check(shift.Stage == AiShift.ShiftStage.Lobby && startButton.LabelText.Contains("Choose a mode"),
                $"before a mode is chosen the computer does not start the shift ({shift.Stage}, '{startButton.LabelText}')");

            // ---- Dev mode ----
            Log($"the clipboard is {(clipboard.isActiveAndEnabled ? "active" : "inactive")} when the mode is chosen");
            buttons.First(b => b.Mode == SessionModeKind.Dev).Press();
            yield return null;
            Check(!menu.IsShown && menu.Mode.Current == SessionModeKind.Dev, "Dev mode: the panel is gone");
            Check(clipboard.DevMode && clipboard.PageCount == 5 && clipboard.PageName(4) == "Dev" && clipboard.Page == 0,
                $"Dev mode: the Dev page is the last page and the open page stays ({clipboard.PageCount} pages, page {clipboard.Page})");
            menu.Choose(SessionModeKind.Regular);
            yield return null;
            Check(menu.Mode.Current == SessionModeKind.Dev && clipboard.PageCount == 5, "a second choice is refused: the mode holds for the run");

            // A Dev emotion button changes the patient's emotion.
            clipboard.ShowPage(4);
            clipboard.ShowAnger();
            yield return holder.BlendSeconds + 0.3f;
            Check(holder.Dominant == Emotion.Anger, $"the Dev page's Anger button makes the patient angry ({holder.Dominant})");
            clipboard.PutDown();
            ClipboardShot(clipboard, "prototype1-clipboard-dev");
            clipboard.Take();

            // The rest of the nurse view is the same as in Regular mode.
            Check(!progressBar.IsVisible, "Dev mode: the nurse view still shows no progress bar");
            Check(!hud.IsShown && !hud.IsCanvasOn, "Dev mode: the nurse view still shows no HUD");

            // After the choice (and a name, nurse-name-entry) the computer starts the shift.
            ProCommVR.Hospital.AiTalk.NurseName.Set("Tester");
            startButton.Press();
            yield return null;
            Check(shift.Stage == AiShift.ShiftStage.Running && shift.StatusName(0) == "In progress",
                $"after the choice the computer starts the shift ({shift.Stage})");
        }
    }
}
