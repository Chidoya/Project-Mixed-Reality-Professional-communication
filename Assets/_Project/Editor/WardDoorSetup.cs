using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital;
using ProCommVR.Navigation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Working doors on the ward (change working-doors), for any builder that uses Liam's U-ward:
    /// <list type="bullet">
    /// <item><see cref="EnsureList"/>: the door list as data (Assets/_Project/Settings/Navigation/WardDoors.asset); made
    /// with the doors on the Prototype1 path when missing, never overwritten (the team edits it).</item>
    /// <item><see cref="AddDoorsOnRoute"/>: walks the route graph of the ward navigation between targets and adds every
    /// door the route crosses that is not in the list yet.</item>
    /// <item><see cref="MakeWorking"/>: for every entry, Liam's door holder gets a hinge pivot that turns the door model
    /// (his model is one leaf without a frame, see Tools/Blender/door_split.py: the whole model swings), a
    /// <see cref="SwingDoor"/>, a blocker collider over the opening, a 3D audio source with the generated sounds, and a
    /// <see cref="DoorButton"/> on the handle side of the opening, on both faces of the wall.</item>
    /// </list>
    /// Liam's door model and builder are only read. Menu: ProCommVR &gt; Setup &gt; Ward Doors (list and sounds).
    /// </summary>
    internal static class WardDoorSetup
    {
        internal const string ListPath = "Assets/_Project/Settings/Navigation/WardDoors.asset";
        internal const string OpenClipPath = "Assets/_Project/Audio/Placeholder/Door_Open.wav";
        internal const string CloseClipPath = "Assets/_Project/Audio/Placeholder/Door_Close.wav";
        private const string MaterialFolder = "Assets/_Project/Materials/Doors";
        private const string LogPrefix = "[ProCommVR] Ward doors: ";

        // Button: a surface-mounted box on the wall, the handle side of the opening.
        internal const float ButtonOffset = 0.25f;     // from the edge of the opening to the middle of the button
        private const float PlateWidth = 0.12f;
        private const float PlateHeight = 0.2f;
        private const float PlateDepth = 0.035f;       // in front of the accent stripe on the corridor side (2 cm)
        private const float ButtonSize = 0.075f;
        private const float ButtonDepth = 0.015f;
        private const float ButtonDrop = 0.03f;        // the button sits under the middle of the plate, the label above it

        // Door
        private const float OpenSeconds = 1.2f;
        private const float BlockBelowAngle = 12f;
        private const float BlockerDepth = 0.2f;       // the wall is 0.16 m, the door frame overhang 0.04 m
        private const float DoorwayCorridorDepth = 0.35f; // the doorway check reaches this far out of the room
        private const float DoorwayRoomMargin = 0.1f;  // and the swing area (a door width) plus this into the room
        private const float SoundHeight = 1.0f;

        /// <summary>The doors on the Prototype1 path (design decision 4); the route check adds any other door it crosses.</summary>
        private static WardDoorEntry[] DefaultDoors() => new[]
        {
            new WardDoorEntry { Path = "Floor1/Door_1A", Note = "Room 1A, the patient of task 1." },
            new WardDoorEntry { Path = "Core/Door_Briefing_Hall", Note = "Briefing room (the doctor), from the lobby." },
            new WardDoorEntry { Path = "Core/Door_Briefing_Corridor", Note = "Briefing room (the doctor), from the bottom corridor." },
        };

        [MenuItem("ProCommVR/Setup/Ward Doors (list and sounds)")]
        public static void SetupFromMenu()
        {
            EnsureList();
            EnsureSounds();
            AssetDatabase.SaveAssets();
        }

        // ---- Data ------------------------------------------------------------------------------------------------

        /// <summary>The door list; made with the default doors when missing. Existing entries are never changed.</summary>
        internal static WardDoorList EnsureList()
        {
            XRTestSceneBuilder.EnsureFolder("Assets/_Project/Settings/Navigation");
            var list = AssetDatabase.LoadAssetAtPath<WardDoorList>(ListPath);
            if (list != null)
                return list;
            list = ScriptableObject.CreateInstance<WardDoorList>();
            list.Doors.AddRange(DefaultDoors());
            AssetDatabase.CreateAsset(list, ListPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix}made {ListPath} with {list.Doors.Count} doors.");
            return list;
        }

        /// <summary>The two generated sounds (Tools/Audio/make_door_sounds.py), imported mono, ADPCM, decompressed on load.</summary>
        internal static (AudioClip Open, AudioClip Close) EnsureSounds()
        {
            foreach (var path in new[] { OpenClipPath, CloseClipPath })
            {
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                    throw new System.IO.FileNotFoundException("[ProCommVR] Door sound missing: run Tools/Audio/make_door_sounds.py.", path);
                var settings = importer.defaultSampleSettings;
                var changed = !importer.forceToMono || settings.loadType != AudioClipLoadType.DecompressOnLoad
                              || settings.compressionFormat != AudioCompressionFormat.ADPCM || !settings.preloadAudioData;
                if (!changed)
                    continue;
                importer.forceToMono = true;
                importer.loadInBackground = false;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                Debug.Log($"{LogPrefix}import settings of {path}: mono, ADPCM, decompress on load.");
            }
            return (AssetDatabase.LoadAssetAtPath<AudioClip>(OpenClipPath), AssetDatabase.LoadAssetAtPath<AudioClip>(CloseClipPath));
        }

        /// <summary>The path of a door holder under the Hospital root: Floor&lt;zone&gt;/Door_&lt;id&gt; or Core/&lt;name&gt;.</summary>
        internal static string PathOf(UWardLayout.OpeningSpec door)
        {
            var room = UWardLayout.PatientRooms.FirstOrDefault(r => $"Door_{r.Id}" == door.Name);
            return room != null ? $"Floor{room.Zone}/{door.Name}" : $"Core/{door.Name}";
        }

        /// <summary>
        /// The route of the ward navigation for each leg (target id to target id): every door it crosses that is not in the
        /// list yet is added (default settings, a note saying why). Locked doors are reported, never added. Returns the doors
        /// crossed per leg, for the log.
        /// </summary>
        internal static List<string> AddDoorsOnRoute(WardDoorList list, WardNavigationData data, params (string From, string To)[] legs)
        {
            var report = new List<string>();
            var route = new WardRoute(data);
            var doors = UWardLayout.Doors().ToList();
            var added = false;
            foreach (var (from, to) in legs)
            {
                var a = data.FindTarget(from);
                var b = data.FindTarget(to);
                if (a < 0 || b < 0)
                {
                    Debug.LogWarning($"{LogPrefix}no target '{(a < 0 ? from : to)}' in the ward navigation: route not checked.");
                    continue;
                }
                var start = data.Targets[a].Plan;
                route.SetTarget(data.Targets[b].Node);
                route.Build(start, route.BestStart(start, data.WalkableAreaAt(start)));
                var crossed = new List<string>();
                for (var i = 0; i + 1 < route.Count; i++)
                {
                    foreach (var door in doors)
                    {
                        if (!Crosses(route.Point(i), route.Point(i + 1), door.Segment) || crossed.Contains(door.Name))
                            continue;
                        crossed.Add(door.Name);
                        var path = PathOf(door);
                        if (door.Locked)
                        {
                            Debug.LogWarning($"{LogPrefix}the route {from} -> {to} crosses the locked door {path}: not made working.");
                            continue;
                        }
                        if (list.Find(path) != null)
                            continue;
                        list.Doors.Add(new WardDoorEntry { Path = path, Note = $"On the route {from} -> {to} (added by the route check)." });
                        added = true;
                        Debug.Log($"{LogPrefix}added {path}: the route {from} -> {to} goes through it.");
                    }
                }
                report.Add($"{from} -> {to}: {(crossed.Count == 0 ? "no door" : string.Join(", ", crossed))} ({route.Count} route points)");
            }
            if (added)
            {
                EditorUtility.SetDirty(list);
                AssetDatabase.SaveAssets();
            }
            return report;
        }

        /// <summary>Does the plan segment a-b cross the door's line (the opening on the wall's centre line)?</summary>
        private static bool Crosses(Vector2 a, Vector2 b, UWardLayout.Segment door)
        {
            var c = door.Vertical ? new Vector2(door.At, door.From) : new Vector2(door.From, door.At);
            var d = door.Vertical ? new Vector2(door.At, door.To) : new Vector2(door.To, door.At);
            float Cross(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            var d1 = Cross(c, d, a);
            var d2 = Cross(c, d, b);
            var d3 = Cross(a, b, c);
            var d4 = Cross(a, b, d);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        // ---- Scene -----------------------------------------------------------------------------------------------

        /// <summary>Makes every door of the list work (under the Hospital root). Returns the doors made.</summary>
        internal static List<SwingDoor> MakeWorking(Transform hospital, WardDoorList list)
        {
            var (openClip, closeClip) = EnsureSounds();
            var plateMaterial = EnsureMaterial("DoorButtonPlate", new Color(0.78f, 0.8f, 0.82f), 0.6f, 0.5f);
            var buttonMaterial = EnsureMaterial("DoorButton", Color.white, 0f, 0.45f);
            var made = new List<SwingDoor>();
            foreach (var entry in list.Doors)
            {
                if (string.IsNullOrWhiteSpace(entry.Path))
                    continue;
                var holder = hospital.Find(entry.Path);
                if (holder == null)
                {
                    Debug.LogWarning($"{LogPrefix}no door '{entry.Path}' under {hospital.name}: skipped.");
                    continue;
                }
                if (holder.GetComponent<LockedDoor>() != null)
                {
                    Debug.LogWarning($"{LogPrefix}{entry.Path} is a locked door (LockedDoor): skipped.");
                    continue;
                }
                if (holder.GetComponent<SwingDoor>() != null)
                {
                    made.Add(holder.GetComponent<SwingDoor>());
                    continue;
                }
                made.Add(Make(holder, entry, openClip, closeClip, plateMaterial, buttonMaterial));
            }
            Physics.SyncTransforms();
            return made;
        }

        private static SwingDoor Make(Transform holder, WardDoorEntry entry, AudioClip openClip, AudioClip closeClip,
            Material plateMaterial, Material buttonMaterial)
        {
            ClearStatic(holder);
            var model = holder.Find("Fit");
            if (model == null)
                throw new System.InvalidOperationException($"[ProCommVR] {entry.Path} has no 'Fit' child (Liam's PlaceDoor): cannot find the door model.");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new System.InvalidOperationException($"[ProCommVR] {entry.Path}: the door model has no renderer.");

            // The opening: the width from Liam's layout (else the model), the model's bounds in the holder's frame.
            var spec = UWardLayout.Doors().Where(d => d.Name == holder.name).Select(d => (UWardLayout.OpeningSpec?)d).FirstOrDefault();
            var (min, max) = LocalBounds(holder, renderers);
            var width = spec.HasValue ? spec.Value.Segment.Length : max.x - min.x;

            // The hinge is on the side away from the handle (the model's origin). Measured, not assumed: in Liam's model
            // the handle is at -x of the holder, so the hinge is at +x (the old OpenDoor turned it around -x).
            var handleX = HandleX(holder, renderers);
            var handleSide = handleX.HasValue && handleX.Value < (min.x + max.x) / 2f ? -1f : 1f;
            var hinge = new Vector3(handleSide > 0f ? min.x : max.x, 0f, (min.z + max.z) / 2f);

            var leaf = new GameObject("Leaf (hinge)").transform;
            leaf.SetParent(holder, false);
            leaf.localPosition = hinge;
            leaf.localRotation = Quaternion.identity;
            model.SetParent(leaf, true);

            var blocker = new GameObject("Blocker (closed door)").AddComponent<BoxCollider>();
            blocker.transform.SetParent(holder, false);
            blocker.center = new Vector3((min.x + max.x) / 2f, UWardLayout.DoorHeight / 2f, 0f);
            blocker.size = new Vector3(width, UWardLayout.DoorHeight, BlockerDepth);

            var sound = new GameObject("Door Sound").AddComponent<AudioSource>();
            sound.transform.SetParent(holder, false);
            sound.transform.localPosition = new Vector3(handleSide * width * 0.3f, SoundHeight, 0f);
            sound.playOnAwake = false;
            sound.loop = false;
            sound.spatialBlend = 1f;
            sound.rolloffMode = AudioRolloffMode.Logarithmic;
            sound.minDistance = 1f;
            sound.maxDistance = 12f;
            sound.dopplerLevel = 0f;
            sound.volume = 0.9f;

            var door = holder.gameObject.AddComponent<SwingDoor>();
            var serialized = new SerializedObject(door);
            serialized.FindProperty("_leaf").objectReferenceValue = leaf;
            serialized.FindProperty("_leafClosed").quaternionValue = Quaternion.identity;
            // Turning the leaf away from the handle side into the room (+z): -yaw with the hinge at -x, +yaw at +x.
            serialized.FindProperty("_openYaw").floatValue = -handleSide * Mathf.Clamp(entry.OpenAngle, 30f, 120f);
            serialized.FindProperty("_openSeconds").floatValue = OpenSeconds;
            serialized.FindProperty("_autoCloseSeconds").floatValue = entry.AutoCloseSeconds;
            serialized.FindProperty("_startsOpen").boolValue = entry.StartsOpen;
            serialized.FindProperty("_blocker").objectReferenceValue = blocker;
            serialized.FindProperty("_blockBelowAngle").floatValue = BlockBelowAngle;
            var roomDepth = width + DoorwayRoomMargin;
            serialized.FindProperty("_doorwayCenter").vector3Value =
                new Vector3((min.x + max.x) / 2f, 1f, (roomDepth - DoorwayCorridorDepth) / 2f);
            serialized.FindProperty("_doorwaySize").vector3Value = new Vector3(width, 2f, roomDepth + DoorwayCorridorDepth);
            serialized.FindProperty("_audio").objectReferenceValue = sound;
            serialized.FindProperty("_openClip").objectReferenceValue = openClip;
            serialized.FindProperty("_closeClip").objectReferenceValue = closeClip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            door.SetOpenImmediate(entry.StartsOpen ? 1f : 0f);

            // Buttons outside the room (-z) and, if asked, inside (+z): on the handle side, closer to the opening when a
            // wall or a sign is in the way, else on the hinge side (the first free spot wins, see ButtonSpot).
            var middle = (min.x + max.x) / 2f;
            var faces = entry.ButtonsBothSides ? new[] { -1f, 1f } : new[] { -1f };
            var notes = new List<string>();
            foreach (var face in faces)
            {
                var side = face < 0f ? "corridor side" : "room side";
                var wallZ = face * (UWardLayout.InnerWall / 2f + 0.001f);
                var (x, where) = ButtonSpot(holder, middle, width, handleSide, entry.ButtonHeight, wallZ, face);
                BuildButton(holder, door, side, new Vector3(x, entry.ButtonHeight, wallZ), face, plateMaterial, buttonMaterial);
                notes.Add($"{side} {where}");
            }
            Debug.Log($"{LogPrefix}{entry.Path}: width {width:0.00} m, hinge at x {hinge.x:+0.00;-0.00}, handle at x " +
                      $"{(handleX.HasValue ? handleX.Value.ToString("+0.00;-0.00") : "unknown")}, opens {entry.OpenAngle:0} degrees into the room in " +
                      $"{OpenSeconds:0.0} s, closes after {entry.AutoCloseSeconds:0.#} s, buttons at {entry.ButtonHeight:0.00} m: {string.Join("; ", notes)}.");
            return door;
        }

        /// <summary>
        /// A surface-mounted button box on the wall: a steel plate, the push button (lights up on hover, the whole plate
        /// catches the laser) and the label "Door" above it. face -1: the corridor side (-z), +1: the room side.
        /// </summary>
        private static GameObject BuildButton(Transform holder, SwingDoor door, string side, Vector3 wallPoint, float face,
            Material plateMaterial, Material buttonMaterial)
        {
            var root = new GameObject($"Door Button ({side})").transform;
            root.SetParent(holder, false);
            root.localPosition = wallPoint;
            // Forward points away from the wall, toward the player.
            root.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, face));

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(root, false);
            plate.transform.localPosition = new Vector3(0f, 0f, PlateDepth / 2f);
            plate.transform.localScale = new Vector3(PlateWidth, PlateHeight, PlateDepth);
            plate.GetComponent<MeshRenderer>().sharedMaterial = plateMaterial;

            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Button";
            button.transform.SetParent(root, false);
            button.transform.localPosition = new Vector3(0f, -ButtonDrop, PlateDepth + ButtonDepth / 2f);
            button.transform.localScale = new Vector3(ButtonSize, ButtonSize, ButtonDepth);
            var renderer = button.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = buttonMaterial;
            // The whole front of the plate catches the laser (easier to hit than the 7.5 cm button).
            var collider = button.GetComponent<BoxCollider>();
            collider.size = new Vector3(PlateWidth / ButtonSize, PlateHeight / ButtonSize, 1f);
            collider.center = new Vector3(0f, ButtonDrop / ButtonSize, 0f);
            button.AddComponent<XRSimpleInteractable>();

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root, false);
            label.transform.localPosition = new Vector3(0f, 0.055f, PlateDepth + 0.002f);
            // TextMeshPro is read from its back side: its forward points into the wall.
            label.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            label.rectTransform.sizeDelta = new Vector2(PlateWidth - 0.01f, 0.045f);
            label.text = "Door";
            label.fontSize = 0.3f;
            // Never wider than the plate (about 3 cm high letters).
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.1f;
            label.fontSizeMax = 0.3f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = new Color(0.12f, 0.12f, 0.14f);

            var doorButton = button.AddComponent<DoorButton>();
            var serialized = new SerializedObject(doorButton);
            serialized.FindProperty("_door").objectReferenceValue = door;
            serialized.FindProperty("_renderer").objectReferenceValue = renderer;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root.gameObject;
        }

        /// <summary>
        /// Where the button goes along the wall (x in the holder's frame): the first free spot of the handle side at
        /// <see cref="ButtonOffset"/>, then closer to the opening (down to 4 cm between the plate and the opening), then the
        /// hinge side at <see cref="ButtonOffset"/>. Free: the box of the plate and the button touches no collider (a
        /// partition wall, Liam's patient card) and no renderer other than walls and floors (a sign without a collider),
        /// outside this door. The accent stripe on the wall is not in the way (the plate stands in front of it).
        /// </summary>
        private static (float X, string Where) ButtonSpot(Transform holder, float middle, float width, float handleSide,
            float height, float wallZ, float face)
        {
            var candidates = new List<(float Offset, float Side, string Where)>();
            foreach (var offset in new[] { ButtonOffset, 0.18f, 0.14f, 0.12f, PlateWidth / 2f + 0.04f })
                candidates.Add((offset, handleSide, offset == ButtonOffset ? "handle side" : $"handle side, {offset:0.00} m from the opening"));
            candidates.Add((ButtonOffset, -handleSide, "hinge side (no room on the handle side)"));
            var blockers = new List<string>();
            foreach (var (offset, side, where) in candidates)
            {
                var x = middle + side * (width / 2f + offset);
                var hits = InTheWay(holder, new Vector3(x, height, wallZ), face);
                if (hits.Count == 0)
                    return (x, where + ", free");
                blockers.AddRange(hits);
            }
            Debug.LogWarning($"{LogPrefix}{holder.name}: no free spot for the button ({string.Join(", ", blockers.Distinct())}): placed on the handle side anyway.");
            return (middle + handleSide * (width / 2f + ButtonOffset), $"handle side, overlaps {string.Join(", ", blockers.Distinct())}");
        }

        private static List<string> InTheWay(Transform holder, Vector3 wallPoint, float face)
        {
            Physics.SyncTransforms();
            const float margin = 0.005f;
            var depth = PlateDepth + ButtonDepth;
            var center = holder.TransformPoint(wallPoint + new Vector3(0f, 0f, face * depth / 2f));
            var half = new Vector3(PlateWidth / 2f + margin, PlateHeight / 2f + margin, depth / 2f - 0.002f);
            var hits = Physics.OverlapBox(center, half, holder.rotation, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.transform.IsChildOf(holder) && !c.name.StartsWith("Accent"))
                .Select(c => $"{c.transform.parent?.name}/{c.name}").ToList();
            var box = new Bounds(center, holder.rotation * (half * 2f));
            box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
            hits.AddRange(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && !r.transform.IsChildOf(holder) && !IsWallLike(r) && r.GetComponent<Collider>() == null
                            && r.bounds.Intersects(box))
                .Select(r => $"{r.transform.parent?.name}/{r.name}"));
            return hits.Distinct().ToList();
        }

        /// <summary>Walls, accent stripes, floors and ceilings: large in two directions, or named so by Liam's builder.</summary>
        private static bool IsWallLike(Renderer renderer)
        {
            var name = renderer.name;
            if (name.StartsWith("Wall") || name.StartsWith("Accent") || name.StartsWith("Floor") || name.StartsWith("Ceiling"))
                return true;
            var size = renderer.bounds.size;
            var large = (size.x > 1.5f ? 1 : 0) + (size.y > 1.5f ? 1 : 0) + (size.z > 1.5f ? 1 : 0);
            return large >= 2;
        }

        /// <summary>The handle's x in the holder's frame, from the submesh with the material "Handle" (Liam's model).</summary>
        private static float? HandleX(Transform holder, Renderer[] renderers)
        {
            foreach (var renderer in renderers)
            {
                var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null)
                    continue;
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length && i < mesh.subMeshCount; i++)
                {
                    if (materials[i] == null || !materials[i].name.ToLowerInvariant().Contains("handle"))
                        continue;
                    var center = renderer.transform.TransformPoint(mesh.GetSubMesh(i).bounds.center);
                    return holder.InverseTransformPoint(center).x;
                }
            }
            return null;
        }

        /// <summary>The bounds of the renderers in the holder's frame (the holder turns in steps of 90 degrees).</summary>
        private static (Vector3 Min, Vector3 Max) LocalBounds(Transform holder, Renderer[] renderers)
        {
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            foreach (var renderer in renderers)
            {
                var b = renderer.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var local = holder.InverseTransformPoint(corner);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
            }
            return (min, max);
        }

        private static void ClearStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0);
        }

        private static Material EnsureMaterial(string name, Color color, float metallic, float smoothness)
        {
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
