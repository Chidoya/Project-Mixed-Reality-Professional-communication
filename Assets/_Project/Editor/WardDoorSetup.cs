using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital;
using ProCommVR.Navigation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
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
    /// <see cref="SwingDoor"/>, a blocker collider over the opening, a 3D audio source with the generated sounds, and
    /// (door-click, 2026-12-16, replaces the wall buttons) a <see cref="ClickableDoor"/>: the ray on the door itself and the
    /// trigger open it. A collider on the leaf swings with it; a hint sign on both faces of the leaf shows the controller
    /// with its trigger (Tools/Blender/door_trigger_hint.py) and "Pull the trigger to open".</item>
    /// </list>
    /// Liam's door model and builder are only read. Menu: ProCommVR &gt; Setup &gt; Ward Doors (list and sounds).
    /// </summary>
    internal static class WardDoorSetup
    {
        internal const string ListPath = "Assets/_Project/Settings/Navigation/WardDoors.asset";
        internal const string OpenClipPath = "Assets/_Project/Audio/Placeholder/Door_Open.wav";
        internal const string CloseClipPath = "Assets/_Project/Audio/Placeholder/Door_Close.wav";
        internal const string HintPicturePath = "Assets/_Project/Art/Generated/Navigation/DoorHint_Trigger.png";
        internal const string HintText = "Pull the\ntrigger\nto open"; // short lines: bigger letters on the narrow sign
        private const string MaterialFolder = "Assets/_Project/Materials/Doors";
        private const string LogPrefix = "[ProCommVR] Ward doors: ";

        // Hint sign on the leaf: a white plate with the controller picture on the left and the text on the right.
        private const float SignWidth = 0.36f;
        private const float SignHeight = 0.15f;
        private const float SignDepth = 0.006f;
        private const float SignPicture = 0.13f;       // the picture is square
        private const float SignPadding = 0.01f;
        private const float SignToHinge = 0.14f;       // the middle of the sign from the middle of the leaf, to the hinge
                                                       // side: Liam's leaf has a raised panel on the handle side
        private const float SignGlow = 0.3f;           // a little emission, so the sign reads in a dim room too
        private const float LeafColliderMargin = 0.005f;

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
            var plateMaterial = EnsureMaterial("DoorHintPlate", new Color(0.96f, 0.97f, 0.98f), 0f, 0.3f);
            SetGlow(plateMaterial, null);
            var pictureMaterial = EnsurePictureMaterial();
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
                made.Add(Make(holder, entry, openClip, closeClip, plateMaterial, pictureMaterial));
            }
            Physics.SyncTransforms();
            return made;
        }

        private static SwingDoor Make(Transform holder, WardDoorEntry entry, AudioClip openClip, AudioClip closeClip,
            Material plateMaterial, Material pictureMaterial)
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

            // door-click: the ray on the door itself and the trigger open it. The blocker catches the ray on the closed
            // door; a box on the leaf swings with it, so an open door can be closed early the same way. Both are the
            // colliders of one interactable on the holder. Built with the leaf closed (the sign and the box follow it).
            door.SetOpenImmediate(0f);
            var middle = (min.x + max.x) / 2f;
            var signHeight = Mathf.Clamp(entry.SignHeight, min.y + SignHeight, max.y - SignHeight);
            var signX = middle - handleSide * SignToHinge;
            var (corridorZ, roomZ, measured) = FaceZ(holder, renderers, signX, signHeight, min, max);
            var leafBox = new GameObject("Click Area (leaf)").AddComponent<BoxCollider>();
            leafBox.transform.SetParent(holder, false);
            leafBox.transform.localPosition = new Vector3(middle, (min.y + max.y) / 2f, (corridorZ + roomZ) / 2f);
            leafBox.size = new Vector3(max.x - min.x, max.y - min.y, roomZ - corridorZ + 2f * LeafColliderMargin);
            leafBox.transform.SetParent(leaf, true);

            var interactable = holder.gameObject.AddComponent<XRSimpleInteractable>();
            var serializedInteractable = new SerializedObject(interactable);
            var colliders = serializedInteractable.FindProperty("m_Colliders")
                            ?? throw new System.InvalidOperationException("[ProCommVR] XRSimpleInteractable has no m_Colliders (XR Interaction Toolkit changed).");
            colliders.arraySize = 2;
            colliders.GetArrayElementAtIndex(0).objectReferenceValue = blocker;
            colliders.GetArrayElementAtIndex(1).objectReferenceValue = leafBox;
            serializedInteractable.ApplyModifiedPropertiesWithoutUndo();

            // The hint sign on both faces of the leaf at eye height: the corridor face first, then the room face.
            var plates = new List<Renderer>
            {
                BuildSign(holder, leaf, "corridor side", new Vector3(signX, signHeight, corridorZ), -1f, plateMaterial, pictureMaterial),
                BuildSign(holder, leaf, "room side", new Vector3(signX, signHeight, roomZ), 1f, plateMaterial, pictureMaterial),
            };
            var clickable = holder.gameObject.AddComponent<ClickableDoor>();
            var serializedClickable = new SerializedObject(clickable);
            var platesProperty = serializedClickable.FindProperty("_signPlates");
            platesProperty.arraySize = plates.Count;
            for (var i = 0; i < plates.Count; i++)
                platesProperty.GetArrayElementAtIndex(i).objectReferenceValue = plates[i];
            serializedClickable.ApplyModifiedPropertiesWithoutUndo();
            door.SetOpenImmediate(entry.StartsOpen ? 1f : 0f);

            Debug.Log($"{LogPrefix}{entry.Path}: width {width:0.00} m, hinge at x {hinge.x:+0.00;-0.00}, handle at x " +
                      $"{(handleX.HasValue ? handleX.Value.ToString("+0.00;-0.00") : "unknown")}, opens {entry.OpenAngle:0} degrees into the room in " +
                      $"{OpenSeconds:0.0} s, closes after {entry.AutoCloseSeconds:0.#} s; leaf faces at z {corridorZ:+0.000;-0.000} and " +
                      $"{roomZ:+0.000;-0.000} ({(measured ? "measured on the leaf" : "the model's bounds")}), hint signs at {signHeight:0.00} m on both faces.");
            return door;
        }

        /// <summary>
        /// The two faces of the leaf (z in the holder's frame, closed) where the sign goes. Liam's model is one mesh with the
        /// frame (as deep as the wall) and a thinner leaf, so its bounds are the frame, not the leaf. Measured on the mesh:
        /// a line along z through the middle and the corners of the sign meets the triangles of the door model; the first
        /// surface from each side is that face there, and the outermost of the points wins, so the sign never sinks into a
        /// moulding. A point where the line meets nothing (a window) is left out; with no point at all, the bounds.
        /// </summary>
        private static (float Corridor, float Room, bool Measured) FaceZ(Transform holder, Renderer[] renderers, float middle,
            float height, Vector3 min, Vector3 max)
        {
            var corridor = float.PositiveInfinity;
            var room = float.NegativeInfinity;
            var points = 0;
            foreach (var dx in new[] { 0f, -SignWidth / 2f, SignWidth / 2f })
            foreach (var dy in new[] { 0f, -SignHeight / 2f, SignHeight / 2f })
            {
                var at = new Vector2(middle + dx, height + dy);
                var front = float.PositiveInfinity;
                var back = float.NegativeInfinity;
                foreach (var renderer in renderers)
                {
                    var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh == null)
                        continue;
                    var toHolder = holder.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                    var vertices = mesh.vertices;
                    for (var i = 0; i < vertices.Length; i++)
                        vertices[i] = toHolder.MultiplyPoint3x4(vertices[i]);
                    var triangles = mesh.triangles;
                    for (var t = 0; t < triangles.Length; t += 3)
                    {
                        if (!DepthAt(vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]], at, out var z))
                            continue;
                        front = Mathf.Min(front, z);
                        back = Mathf.Max(back, z);
                    }
                }
                if (float.IsInfinity(front) || back - front < 0.005f)
                    continue;
                points++;
                corridor = Mathf.Min(corridor, front);
                room = Mathf.Max(room, back);
            }
            return points == 0 ? (min.z, max.z, false) : (corridor, room, true);
        }

        /// <summary>The z of a triangle at (x, y), if the triangle covers that point seen along z.</summary>
        private static bool DepthAt(Vector3 a, Vector3 b, Vector3 c, Vector2 at, out float z)
        {
            z = 0f;
            var d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
            if (Mathf.Abs(d) < 1e-9f)
                return false; // edge-on
            var u = ((b.y - c.y) * (at.x - c.x) + (c.x - b.x) * (at.y - c.y)) / d;
            var v = ((c.y - a.y) * (at.x - c.x) + (a.x - c.x) * (at.y - c.y)) / d;
            var w = 1f - u - v;
            if (u < 0f || v < 0f || w < 0f)
                return false;
            z = u * a.z + v * b.z + w * c.z;
            return true;
        }

        /// <summary>
        /// The hint sign on one face of the leaf: a white plate (lights up while the ray is on the door, see
        /// <see cref="ClickableDoor"/>), the controller picture on the left and the text on the right, as the player reads
        /// it. face -1: the corridor face (-z), +1: the room face. Made in the holder's frame, then hung on the leaf.
        /// Returns the plate.
        /// </summary>
        private static Renderer BuildSign(Transform holder, Transform leaf, string side, Vector3 facePoint, float face,
            Material plateMaterial, Material pictureMaterial)
        {
            var root = new GameObject($"Door Hint ({side})").transform;
            root.SetParent(holder, false);
            root.localPosition = facePoint;
            // Forward points out of the door, toward the player; the player's right is the root's -x.
            root.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, face));

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(root, false);
            plate.transform.localPosition = new Vector3(0f, 0f, SignDepth / 2f);
            plate.transform.localScale = new Vector3(SignWidth, SignHeight, SignDepth);
            var plateRenderer = plate.GetComponent<MeshRenderer>();
            plateRenderer.sharedMaterial = plateMaterial;
            plateRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Quads and TextMeshPro are seen from their -z side: their forward points into the door.
            var picture = GameObject.CreatePrimitive(PrimitiveType.Quad);
            picture.name = "Picture (controller, trigger)";
            Object.DestroyImmediate(picture.GetComponent<Collider>());
            picture.transform.SetParent(root, false);
            picture.transform.localPosition = new Vector3(SignWidth / 2f - SignPadding - SignPicture / 2f, 0f, SignDepth + 0.001f);
            picture.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            picture.transform.localScale = new Vector3(SignPicture, SignPicture, 1f);
            var pictureRenderer = picture.GetComponent<MeshRenderer>();
            pictureRenderer.sharedMaterial = pictureMaterial;
            pictureRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var textWidth = SignWidth - 3f * SignPadding - SignPicture;
            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(root, false);
            text.transform.localPosition = new Vector3(-(SignPadding + SignPicture) / 2f, 0f, SignDepth + 0.001f);
            text.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            text.rectTransform.sizeDelta = new Vector2(textWidth, SignHeight - 2f * SignPadding);
            text.text = HintText;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.1f;
            text.fontSizeMax = 0.6f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap; // the lines as written: the size shrinks to fit the box
            text.lineSpacing = -8f;
            text.color = new Color(0.12f, 0.12f, 0.14f);

            root.SetParent(leaf, true);
            return plateRenderer;
        }

        /// <summary>The picture of the hint sign (Tools/Blender/door_trigger_hint.py) on URP Lit with alpha clipping.</summary>
        private static Material EnsurePictureMaterial()
        {
            if (!(AssetImporter.GetAtPath(HintPicturePath) is TextureImporter importer))
                throw new System.IO.FileNotFoundException("[ProCommVR] Door hint picture missing: run Tools/Blender/door_trigger_hint.py.", HintPicturePath);
            if (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp || !importer.mipmapEnabled || importer.maxTextureSize != 512)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(HintPicturePath);
            XRTestSceneBuilder.EnsureFolder(MaterialFolder);
            var path = $"{MaterialFolder}/DoorHintPicture.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var created = material == null;
            if (created)
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "DoorHintPicture" };
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            if (created)
                AssetDatabase.CreateAsset(material, path);
            SetGlow(material, texture);
            return material;
        }

        /// <summary>A little emission (the base colour times <see cref="SignGlow"/>), so the sign reads in a dim room.</summary>
        private static void SetGlow(Material material, Texture map)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * SignGlow);
            material.SetTexture("_EmissionMap", map);
            EditorUtility.SetDirty(material);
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
