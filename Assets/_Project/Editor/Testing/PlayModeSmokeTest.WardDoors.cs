using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Navigation;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// The working doors of Prototype1 (change working-doors, door-click), without the AI server. For every door of the
    /// door list (WardDoors.asset; at least room 1A and both doors of the briefing room): closed at the start with the
    /// blocker on, no button on the wall, a hint sign on both faces of the leaf ("Pull the trigger to open" and the
    /// controller picture) at eye height; the swing area is clear; a simulated controller points the laser at the door
    /// (the corridor sign) and the sign lights up, then pulls the trigger; the door opens fully within 1.5 s, the open sound
    /// plays in 3D, the blocker is off, the signs swung with the leaf; the player's CharacterController walks through the
    /// doorway; standing in the doorway past the close delay, the door stays open; out of the doorway it closes by itself
    /// with the close sound, the blocker is on and the player cannot walk through; the laser on the open leaf and a second
    /// press close it early. Screenshots door-hint-&lt;door&gt; (every door, closed, from 1.2 m in the corridor) and door-open
    /// (room 1A).
    /// Batchmode, without -quit (add -smokeTestScreenshots &lt;folder&gt; for the screenshot):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunWardDoors
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const float DoorOpenLimit = 1.5f;      // seconds from the press to fully open (spec)
        private const float TestAutoClose = 1.5f;      // the close delay during the test (shorter than the 6 s of the data)

        private static readonly string[] RequiredDoors = { "Floor1/Door_1A", "Core/Door_Briefing_Hall", "Core/Door_Briefing_Corridor" };

        [MenuItem("ProCommVR/Tests/Prototype 1: working doors (no AI server)")]
        public static void RunWardDoors()
        {
            Launch("ward-doors", Prototype1SceneBuilder.ScenePath);
        }

        private static IEnumerator WardDoorsTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _screenshotIndex = 59; // the pictures of this test start at 60
            var list = AssetDatabase.LoadAssetAtPath<WardDoorList>(WardDoorSetup.ListPath);
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var hospital = GameObject.Find("Hospital")?.transform;
            Check(list != null && origin != null && hospital != null, "Prototype1 has the door list, the XR Origin and the hospital");
            if (Errors.Count > 0)
                yield break;
            var controller = origin.GetComponent<CharacterController>();
            Check(controller != null, "the XR Origin moves with a CharacterController");
            foreach (var path in RequiredDoors)
                Check(list.Find(path) != null, $"the door list has {path}");
            var doors = new List<SwingDoor>();
            foreach (var entry in list.Doors)
            {
                var door = hospital.Find(entry.Path)?.GetComponent<SwingDoor>();
                Check(door != null, $"{entry.Path} is a working door in the scene");
                if (door != null)
                    doors.Add(door);
            }
            if (Errors.Count > 0 || controller == null)
                yield break;

            AddSimulatedDevices();
            EditorApplication.update += UpdateDevices;
            try
            {
                _headWorld = Camera.main.transform.position;
                _headRotation = Quaternion.LookRotation(Flat(origin.transform.forward));
                yield return 1f;
                var first = true;
                foreach (var door in doors)
                {
                    foreach (var step in CheckDoor(door, origin, controller, first))
                        yield return step;
                    first = false;
                }
            }
            finally
            {
                EditorApplication.update -= UpdateDevices;
                RemoveSimulatedDevices();
            }
        }

        private static IEnumerable CheckDoor(SwingDoor door, XROrigin origin, CharacterController controller, bool screenshot)
        {
            var name = door.name;
            var holder = door.transform;
            var forward = Flat(holder.forward).normalized;   // into the room
            var clickable = door.GetComponent<ClickableDoor>();
            var oldButtons = holder.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Door Button"));
            Check(clickable != null && oldButtons == 0, $"{name}: opens with the ray on the door itself, no button on the wall " +
                                                        $"({(clickable != null ? "ClickableDoor" : "no ClickableDoor")}, {oldButtons} wall buttons)");
            if (clickable == null)
                yield break;
            var plates = clickable.SignPlates.Where(p => p != null).ToList();
            var outside = plates.FirstOrDefault(p => Vector3.Dot(p.transform.position - holder.position, forward) < 0f);
            var inside = plates.FirstOrDefault(p => Vector3.Dot(p.transform.position - holder.position, forward) > 0f);
            Check(outside != null && inside != null && plates.All(p => p.transform.IsChildOf(door.Leaf)),
                $"{name}: a hint sign on both faces of the leaf, hanging on the leaf ({plates.Count} signs)");
            if (outside == null)
                yield break;
            foreach (var plate in plates)
            {
                var sign = plate.transform.parent;
                var text = sign.GetComponentInChildren<TMPro.TMP_Text>(true);
                var picture = sign.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r != plate);
                var height = plate.transform.position.y - holder.position.y;
                var reads = text != null && text.text.Replace("\n", " ") == WardDoorSetup.HintText.Replace("\n", " ");
                var shows = picture != null && picture.sharedMaterial != null && picture.sharedMaterial.GetTexture("_BaseMap") != null;
                Check(reads && shows && height > 1.2f && height < 1.7f,
                    $"{name}: the {sign.name} reads \"{text?.text.Replace("\n", " ")}\", shows {(shows ? picture.sharedMaterial.GetTexture("_BaseMap").name : "no picture")}, at {height:0.00} m");
            }
            SetPrivateField(door, "_autoCloseSeconds", TestAutoClose);

            // 1. Closed at the start, the blocker on; the swing area is clear (Liam's DoorSwingIsClear, while closed).
            Check(door.IsFullyClosed && door.IsBlocking, $"{name}: closed at the start, the blocker is on");
            var width = door.Blocker is BoxCollider box ? box.size.x : 1.2f;
            var swing = holder.position + forward * (0.12f + (width - 0.12f) / 2f) + Vector3.up * 1.05f;
            var blocking = Physics.OverlapBox(swing, new Vector3(width / 2f - 0.05f, 0.95f, (width - 0.12f) / 2f), holder.rotation)
                .Where(c => !c.transform.IsChildOf(holder) && !c.transform.IsChildOf(origin.transform) && !c.isTrigger)
                .Select(c => c.name).Distinct().ToList();
            Check(blocking.Count == 0, $"{name}: the open leaf swings free ({(blocking.Count == 0 ? "nothing in the swing area" : string.Join(", ", blocking))})");

            // 2. The laser on the door (at the corridor sign): the sign lights up; the trigger opens the door within 1.5 s
            // with the open sound in 3D.
            var signPoint = outside.transform.position;
            var closedSignPoint = signPoint;
            var stand = Flat(signPoint - forward * 1.2f);
            Teleport(origin, stand, signPoint - Vector3.up * 1.2f);
            _aimTarget = signPoint + Vector3.up * 2.5f;   // the laser on the ceiling: the sign as it looks without it
            yield return 0.3f;
            Check(!clickable.IsHovered, $"{name}: with the laser elsewhere the door is not hovered");
            Screenshot($"door-hint-{name}");
            _aimTarget = signPoint;
            yield return 0.4f;
            var block = new MaterialPropertyBlock();
            outside.GetPropertyBlock(block);
            var lit = block.GetColor("_BaseColor");
            Check(clickable.IsHovered && lit.b < 0.8f, $"{name}: with the laser on the door the sign lights up (hovered {clickable.IsHovered}, plate {lit})");
            if (screenshot)
                Screenshot($"door-hint-hover-{name}");
            var pressesBefore = clickable.Presses;
            var pressedAt = -1f;
            foreach (var step in Click(signPoint, () => door.State != SwingDoor.DoorState.Closed))
                yield return step;
            if (door.State != SwingDoor.DoorState.Closed)
                pressedAt = Time.time - 0.05f;
            Check(clickable.Presses == pressesBefore + 1, $"{name}: the laser on the door and the trigger open it ({clickable.Presses - pressesBefore} press)");
            var audio = door.Audio;
            Check(audio != null && audio.isPlaying && audio.clip == door.OpenClip && audio.clip != null && audio.spatialBlend >= 0.99f,
                $"{name}: the open sound plays in 3D ({(audio != null && audio.clip != null ? audio.clip.name : "none")}, spatial blend {(audio != null ? audio.spatialBlend : 0f):0.0})");
            var waitUntil = Time.time + 3f;
            while (!door.IsFullyOpen && Time.time < waitUntil)
                yield return null;
            var openIn = pressedAt >= 0f ? Time.time - pressedAt : float.PositiveInfinity;
            Check(door.IsFullyOpen && openIn <= DoorOpenLimit + 0.1f,
                $"{name}: fully open {openIn:0.00} s after the press (at most {DoorOpenLimit} s, swing {door.OpenSeconds} s), {door.Angle:0} degrees");
            Check(!door.IsBlocking, $"{name}: open, the blocker is off");
            var swung = Vector3.Distance(outside.transform.position, closedSignPoint);
            Check(swung > 0.3f, $"{name}: the signs swung with the leaf ({swung:0.00} m)");
            if (screenshot)
            {
                Teleport(origin, Flat(holder.position - forward * 2.2f), holder.position + forward * 1.5f);
                yield return 0.3f;
                Screenshot("door-open");
            }

            // 3. Walk through the doorway (the CharacterController, as the thumbstick does): nothing blocks.
            Teleport(origin, Flat(holder.position - forward * 0.8f), holder.position + forward * 2f);
            yield return 0.2f;
            foreach (var step in Walk(controller, forward, 1.7f))
                yield return step;
            var through = Vector3.Dot(origin.transform.position - holder.position, forward);
            Check(through > 0.6f, $"{name}: the player walks through the open door ({through:0.00} m past the wall)");

            // 4. In the doorway past the delay: the door stays open.
            yield return TestAutoClose + 1f;
            Check(door.DoorwayOccupied() && door.IsFullyOpen, $"{name}: with the player in the doorway the door stays open after the delay");

            // 5. Out of the doorway: it closes by itself with the close sound; the blocker is on.
            Teleport(origin, stand, signPoint - Vector3.up * 1.2f);
            yield return 0.2f;
            waitUntil = Time.time + TestAutoClose + 2f;
            while (door.State != SwingDoor.DoorState.Closing && !door.IsFullyClosed && Time.time < waitUntil)
                yield return null;
            Check(audio != null && audio.isPlaying && audio.clip == door.CloseClip && audio.clip != null,
                $"{name}: the close sound plays when it closes by itself ({(audio != null && audio.clip != null ? audio.clip.name : "none")})");
            waitUntil = Time.time + door.OpenSeconds + 1.5f;
            while (!door.IsFullyClosed && Time.time < waitUntil)
                yield return null;
            Check(door.IsFullyClosed && door.IsBlocking, $"{name}: closed by itself after the delay, the blocker is on");

            // 6. Closed: the player cannot walk through.
            Teleport(origin, Flat(holder.position - forward * 0.6f), holder.position + forward * 2f);
            yield return 0.2f;
            foreach (var step in Walk(controller, forward, 1.5f))
                yield return step;
            var past = Vector3.Dot(origin.transform.position - holder.position, forward);
            Check(past < 0f, $"{name}: the closed door blocks the player ({past:0.00} m from the wall line)");

            // 7. The laser on the open leaf and a second press close it early (the delay set long for this part).
            SetPrivateField(door, "_autoCloseSeconds", 30f);
            Teleport(origin, stand, signPoint - Vector3.up * 1.2f);
            yield return 0.3f;
            foreach (var step in Click(signPoint, () => door.State != SwingDoor.DoorState.Closed))
                yield return step;
            waitUntil = Time.time + 3f;
            while (!door.IsFullyOpen && Time.time < waitUntil)
                yield return null;
            var left = door.TimeUntilClose;
            var openLeafPoint = outside.transform.position;  // the corridor sign, now on the open leaf in the room
            Teleport(origin, stand, openLeafPoint - Vector3.up * 1.2f);
            yield return 0.3f;
            foreach (var step in Click(openLeafPoint, () => door.State == SwingDoor.DoorState.Closing || door.IsFullyClosed))
                yield return step;
            Check(left > 20f && (door.State == SwingDoor.DoorState.Closing || door.IsFullyClosed),
                $"{name}: the laser on the open leaf and a second press close it early ({left:0} s of the delay were left)");
            waitUntil = Time.time + door.OpenSeconds + 1.5f;
            while (!door.IsFullyClosed && Time.time < waitUntil)
                yield return null;
            Check(door.IsFullyClosed && door.IsBlocking, $"{name}: closed again after the second press");
            SetPrivateField(door, "_autoCloseSeconds", TestAutoClose);
        }

        /// <summary>Moves the CharacterController along a direction, a little per frame (like the thumbstick).</summary>
        private static IEnumerable Walk(CharacterController controller, Vector3 direction, float distance)
        {
            const float step = 0.03f;
            for (var moved = 0f; moved < distance; moved += step)
            {
                controller.Move(direction * step + Vector3.down * 0.01f);
                yield return null;
            }
        }
    }
}
