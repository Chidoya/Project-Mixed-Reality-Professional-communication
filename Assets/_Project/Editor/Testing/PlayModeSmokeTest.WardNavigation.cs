using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Navigation;
using ProCommVR.Pov;
using ProCommVR.Session;
using Unity.Profiling;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// The live ward map and the GPS minimap in Prototype1 (change ward-map-gps), without the AI server. Checks: in the
    /// lobby the target is the reception desk and the minimap shows; after the start the target is room 1A and the route
    /// ends there; the wall dot lands within 0.5 m (plan) of the reception desk and room 1A when the player stands there,
    /// and follows the player while walking; no garbage per frame while walking (120 frames, against an idle baseline);
    /// next to the patient the minimap sits under the talk status line without overlapping it; it is hidden in the patient
    /// view (only when the AI server lets the conversation start: else the rule is checked) and back after Y; after the
    /// conversation the target is the doctor and the minimap is hidden on the black screen.
    /// Batchmode, without -quit (add -smokeTestScreenshots &lt;folder&gt; for screenshots ward-map and ward-gps):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunWardNavigation
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        [MenuItem("ProCommVR/Tests/Prototype 1: ward map and GPS (no AI server)")]
        public static void RunWardNavigation()
        {
            Launch("ward-navigation", Prototype1SceneBuilder.ScenePath);
        }

        private static IEnumerator WardNavigationTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            var navigation = Object.FindAnyObjectByType<WardNavigation>();
            var wallMap = Object.FindAnyObjectByType<WardMap>();
            var minimap = Object.FindAnyObjectByType<GpsMinimap>();
            var status = Object.FindAnyObjectByType<TalkStatusHud>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            var shift = Object.FindAnyObjectByType<AiShift>();
            var menu = Object.FindAnyObjectByType<SessionModeMenu>();
            var startButton = Object.FindAnyObjectByType<AiShiftStartButton>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var pov = Object.FindAnyObjectByType<PovController>();
            Check(navigation != null && wallMap != null && minimap != null && status != null && flow != null && shift != null
                  && menu != null && startButton != null && origin != null && pov != null,
                "Prototype1 has the ward navigation, the wall map, the GPS minimap, the talk status, the flow and the shift");
            if (Errors.Count > 0)
                yield break;
            var data = navigation.Data;
            Check(data != null && data.FindTarget("reception") >= 0 && data.FindTarget("room_1A") >= 0 && data.FindTarget("doctor") >= 0,
                "the targets are data: reception, room_1A, doctor");
            if (Errors.Count > 0)
                yield break;
            var serializedFlow = new SerializedObject(flow);
            var patientSpot = (Transform)serializedFlow.FindProperty("_patientSpot").objectReferenceValue;
            var startSpot = GameObject.Find("Start (lobby, reception desk)")?.transform;
            var camera = origin.Camera.transform;
            var reception = data.Targets[data.FindTarget("reception")].Plan;
            var room = data.Targets[data.FindTarget("room_1A")].Plan;
            yield return 1.5f;

            // ---- The lobby, before the shift ----
            Check(navigation.TargetId == "reception" && wallMap.TargetShown && wallMap.TargetText == "Reception",
                $"in the lobby the target is the reception desk ({navigation.TargetId}, map '{wallMap.TargetText}')");
            Check(!minimap.IsVisible, "while the mode panel shows, the minimap is hidden (it would sit on the panel's title)");
            menu.Choose(SessionModeKind.Regular);
            yield return 0.3f;
            Check(minimap.IsVisible && minimap.TargetText == "Reception", $"after the mode choice the minimap shows in the lobby ('{minimap.TargetText}')");
            if (startSpot != null)
                flow.Teleport(startSpot);
            yield return 1.5f;
            Check(Vector2.Distance(wallMap.PlayerDotPlan, reception) < 0.5f,
                $"at the lobby desk the wall dot is at the reception desk ({wallMap.PlayerDotPlan} vs {reception})");
            var mapRoot = (RectTransform)wallMap.transform;
            ObjectShot(mapRoot.position - mapRoot.forward * 1.5f, mapRoot.position, "ward-map");
            Screenshot("ward-gps-lobby");

            // ---- The shift starts: the target is room 1A ----
            NurseName.Set("Tester");
            startButton.Press();
            yield return 0.5f;
            var route = navigation.Route;
            Check(shift.Stage == AiShift.ShiftStage.Running && navigation.TargetId == "room_1A" && wallMap.TargetText == "Room 1A"
                  && minimap.TargetText == "Room 1A",
                $"after the start the target is room 1A ({navigation.TargetId}, map '{wallMap.TargetText}', GPS '{minimap.TargetText}')");
            Check(route.Count >= 3 && Vector2.Distance(route.Point(route.Count - 1), room) < 0.01f,
                $"the route goes from the player through the corridors to room 1A ({route.Count} points, ends at {(route.Count > 0 ? route.Point(route.Count - 1) : Vector2.zero)})");
            Check(minimap.IsVisible && minimap.SegmentsShown == route.Count - 1,
                $"the minimap draws the route ({minimap.SegmentsShown} segments)");

            // ---- Walking in the bottom corridor: the dot follows, no garbage per frame ----
            var corridor = new GameObject("Test spot (bottom corridor)").transform;
            corridor.SetPositionAndRotation(data.PlanToWorld(new Vector2(12f, 20.8f)), Quaternion.LookRotation(Vector3.right));
            flow.Teleport(corridor);
            yield return 1.5f;
            var dotBefore = wallMap.PlayerDotPlan;
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var idle = new List<long>();
            for (var frame = 0; frame < 120; frame++)
            {
                if (gc.Valid && gc.LastValue >= 0)
                    idle.Add(gc.LastValue);
                yield return null;
            }
            var walking = new List<long>();
            for (var frame = 0; frame < 120; frame++)
            {
                origin.transform.position += Vector3.right * 0.02f;
                origin.transform.Rotate(0f, 0.5f, 0f);
                if (gc.Valid && gc.LastValue >= 0)
                    walking.Add(gc.LastValue);
                yield return null;
            }
            long Median(List<long> list) => list.Count == 0 ? -1 : list.OrderBy(x => x).ElementAt(list.Count / 2);
            Log($"GC allocated per frame: standing median {Median(idle)} B ({idle.Count} frames), walking {Median(walking)} B ({walking.Count} frames).");
            Check(Median(walking) <= Math.Max(0, Median(idle)) + 512, "walking with the live map and the GPS adds no garbage per frame (median within 512 B of standing)");
            yield return 1f;
            Check(wallMap.PlayerDotPlan.x - dotBefore.x > 1.5f && Vector2.Distance(wallMap.PlayerDotPlan, navigation.PlayerPlan) < 0.5f,
                $"the wall dot moved along with the player ({dotBefore} to {wallMap.PlayerDotPlan}, player {navigation.PlayerPlan})");
            Screenshot("ward-gps");
            Object.Destroy(corridor.gameObject);

            // ---- Room 1A: the dot is there; the conversation starts, the minimap sits under the status line ----
            flow.Teleport(patientSpot);
            yield return 1.5f;
            Check(Vector2.Distance(wallMap.PlayerDotPlan, room) < 0.5f,
                $"in room 1A the wall dot is at room 1A ({wallMap.PlayerDotPlan} vs {room})");
            foreach (var step in WaitFor(() => status.IsVisible, 10f))
                yield return step;
            yield return 0.5f;
            Check(status.IsVisible && minimap.IsVisible, $"next to the patient both show (status {status.IsVisible}, GPS {minimap.IsVisible})");
            if (status.IsVisible && minimap.IsVisible)
            {
                var s = ViewExtent((RectTransform)status.transform, camera);
                var m = ViewExtent(minimap.Panel, camera);
                Check(m.top < s.bottom && m.bottom > 4f && Mathf.Abs((m.left + m.right) * 0.5f) < 3f,
                    $"the minimap is right under the status line without overlap (status {s.bottom:0.0} to {s.top:0.0} degrees up, " +
                    $"GPS {m.bottom:0.0} to {m.top:0.0}, centre {(m.left + m.right) * 0.5f:0.0} degrees to the side)");
                origin.transform.Rotate(0f, 70f, 0f);
                yield return 1.5f;
                s = ViewExtent((RectTransform)status.transform, camera);
                m = ViewExtent(minimap.Panel, camera);
                Check(m.top < s.bottom && m.bottom > 4f, $"after turning 70 degrees still under it (status from {s.bottom:0.0}, GPS {m.bottom:0.0} to {m.top:0.0})");
                Screenshot("ward-gps-talking");
            }

            // ---- The patient view hides the minimap (needs a running conversation, i.e. the AI server) ----
            Check(!GpsMinimap.ShouldShow(true, true, false, false, false) && !GpsMinimap.ShouldShow(true, false, true, false, false)
                  && !GpsMinimap.ShouldShow(true, false, false, false, true) && GpsMinimap.ShouldShow(true, false, false, false, false),
                "the rule: hidden in the patient view, on a black screen and in the debrief");
            AddPovDevices();
            try
            {
                foreach (var step in WaitUntilAllowed(pov))
                    yield return step;
                if (pov.WhyNot() == null)
                {
                    foreach (var step in PressY(() => pov.Mode == PovMode.Patient && !pov.IsSwitching))
                        yield return step;
                    yield return 0.3f;
                    Check(pov.Mode == PovMode.Patient && !minimap.IsVisible, $"in the patient view the minimap is hidden ({pov.Mode}, {minimap.IsVisible})");
                    yield return pov.Settings.MinSecondsBetweenSwitches + 0.2f;
                    foreach (var step in PressY(() => pov.Mode == PovMode.Nurse && !pov.IsSwitching))
                        yield return step;
                    yield return 0.3f;
                    Check(pov.Mode == PovMode.Nurse && minimap.IsVisible, $"back in the nurse view the minimap is back ({pov.Mode}, {minimap.IsVisible})");
                }
                else
                    Log($"patient view not reachable without the AI server ({pov.WhyNot()}): only the rule was checked.");
            }
            finally
            {
                RemovePovDevices();
            }

            // ---- After the conversation: the doctor; hidden on the black screen ----
            flow.FinishConversation();
            foreach (var step in WaitFor(() => flow.Current == PrototypeFlow.Stage.ToDoctor, 5f))
                yield return step;
            Check(flow.Current == PrototypeFlow.Stage.ToDoctor && navigation.TargetId == "doctor" && wallMap.TargetText == "Doctor",
                $"after the conversation the target is the doctor ({flow.Current}, {navigation.TargetId})");
            foreach (var step in WaitFor(() => flow.IsEndingCardShown, 10f))
                yield return step;
            Check(flow.IsEndingCardShown && !minimap.IsVisible, $"on the black screen the minimap is hidden (card {flow.IsEndingCardShown}, GPS {minimap.IsVisible})");
            // playtest 2026-12-13: then the player walks, and the GPS shows the way to the doctor
            foreach (var step in WaitFor(() => flow.WaitingForPlayerAtDoctor, 15f))
                yield return step;
            yield return 0.5f;
            Check(flow.WaitingForPlayerAtDoctor && minimap.IsVisible && navigation.TargetId == "doctor",
                $"walking to the doctor: the GPS shows the way (GPS {minimap.IsVisible}, target {navigation.TargetId})");
            Screenshot("ward-nav-walk-to-doctor");
        }

        /// <summary>A panel's extent in the view: degrees up (bottom, top) and to the side (left, right).</summary>
        private static (float bottom, float top, float left, float right) ViewExtent(RectTransform rect, Transform camera)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float bottom = float.MaxValue, top = float.MinValue, left = float.MaxValue, right = float.MinValue;
            foreach (var corner in corners)
            {
                var local = camera.InverseTransformPoint(corner);
                var up = Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg;
                var side = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                bottom = Mathf.Min(bottom, up);
                top = Mathf.Max(top, up);
                left = Mathf.Min(left, side);
                right = Mathf.Max(right, side);
            }
            return (bottom, top, left, right);
        }
    }
}
