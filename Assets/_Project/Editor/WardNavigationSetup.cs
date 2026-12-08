using System.Collections.Generic;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Navigation;
using ProCommVR.Pov;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Editor
{
    /// <summary>
    /// The ward as data for the live wall map and the GPS minimap (change ward-map-gps):
    /// <list type="bullet">
    /// <item><see cref="EnsureData"/> bakes Liam's <see cref="UWardLayout"/> (editor only) into
    /// Assets/_Project/Settings/Navigation/WardNavigation.asset: the plan rectangles (rooms, corridors, the hall, the desk,
    /// the lifts, the doors), the world-to-plan mapping, the targets of the shift and a route graph (a node in front of and
    /// behind every door that opens, on the corridor centre lines, around the reception desk and at the passage from the
    /// hall to the corridor; straight edges between the nodes of one area that do not cross the desk or the lifts).</item>
    /// <item><see cref="AddToScene"/> adds <see cref="WardNavigation"/> and the <see cref="GpsMinimap"/>, and hooks the
    /// wall map (<see cref="WardMap"/>) to it.</item>
    /// </list>
    /// Run again after Liam changes the ward: the asset is rewritten from the layout.
    /// </summary>
    internal static class WardNavigationSetup
    {
        internal const string DataPath = "Assets/_Project/Settings/Navigation/WardNavigation.asset";
        private const float PixelSize = 0.001f; // 1 unit = 1 mm, like the other HUDs

        private const float DoorInside = 0.8f;      // a node this far into a room behind its door
        private const float DoorOutside = 1.2f;     // and in front of the door: the centre line of a 2.4 m corridor
        private const float DoorHalfDepth = 0.2f;   // a door on the plan covers the wall line (inner wall 0.16 m)
        private const float DeskClearance = 0.6f;   // nodes at the corners of the reception desk
        private const float MergeDistance = 0.3f;   // nodes closer than this are one node

        private static readonly Dictionary<string, string> CoreLabels = new Dictionary<string, string>
        {
            { "Stairwell", "Stairs" },
            { "RestRoom", "Staff room" },
            { "MedicationRoom", "Medication" },
            { "Hall", "Lobby" },
            { "Toilet_Men", "WC" },
            { "Toilet_Women", "WC" },
            { "FamilyRoom", "Family room" },
            { "BriefingRoom", "Briefing room" },
        };

        /// <summary>
        /// Writes the data asset from the layout and the given targets (ids reception, room_&lt;Room&gt;, doctor).
        /// </summary>
        internal static WardNavigationData EnsureData(params WardTarget[] targets)
        {
            XRTestSceneBuilder.EnsureFolder("Assets/_Project/Settings/Navigation");
            var data = AssetDatabase.LoadAssetAtPath<WardNavigationData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WardNavigationData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }

            data.PlanSize = new Vector2(UWardLayout.Width, UWardLayout.Depth);
            data.WorldOrigin = UWardLayout.ToUnity(0f, 0f);
            data.WorldAxisX = UWardLayout.ToUnity(1f, 0f) - data.WorldOrigin;
            data.WorldAxisY = UWardLayout.ToUnity(0f, 1f) - data.WorldOrigin;

            // ---- Areas ----
            var areas = new List<WardArea>
            {
                Area("corridor_left", "", WardAreaKind.Corridor, UWardLayout.CorridorLeft),
                Area("corridor_bottom", "", WardAreaKind.Corridor, UWardLayout.CorridorBottom),
                Area("corridor_right", "", WardAreaKind.Corridor, UWardLayout.CorridorRight),
            };
            foreach (var room in UWardLayout.PatientRooms)
            {
                var area = Area(room.Id, room.Id, WardAreaKind.PatientRoom, room.Rect);
                // The number towards the outer wall, so the middle of the room stays free for the target dot.
                area.LabelPlan = room.Origin + room.Into * (UWardLayout.RoomInteriorDepth * 0.85f);
                areas.Add(area);
            }
            foreach (var core in UWardLayout.CoreRooms)
            {
                CoreLabels.TryGetValue(core.Name, out var label);
                var area = Area(core.Name, label ?? core.Name, core.Name == "Hall" ? WardAreaKind.Hall : WardAreaKind.CoreRoom, core.Rect);
                if (core.Name == "Hall")
                    area.LabelPlan = new Vector2(core.Rect.CenterX, 9.5f); // between the lifts and the reception desk
                areas.Add(area);
            }
            var desk = Area("reception_desk", "Reception", WardAreaKind.Fixture, UWardLayout.ReceptionDesk);
            areas.Add(desk);
            for (var i = 0; i < UWardLayout.Lifts.Length; i++)
                areas.Add(Area($"lift_{i + 1}", "Lift", WardAreaKind.Fixture, UWardLayout.Lifts[i]));
            foreach (var door in UWardLayout.Doors().Append(UWardLayout.HallPassage))
                areas.Add(DoorArea(door));
            data.Areas = areas.ToArray();

            // ---- Route graph ----
            var nodes = new List<WardRouteNode>();
            var edges = new HashSet<(int, int)>();
            int Node(string id, Vector2 plan)
            {
                for (var i = 0; i < nodes.Count; i++)
                {
                    if (Vector2.Distance(nodes[i].Plan, plan) < MergeDistance)
                        return i;
                }
                nodes.Add(new WardRouteNode { Id = id, Plan = plan });
                return nodes.Count - 1;
            }
            void Edge(int a, int b)
            {
                if (a != b)
                    edges.Add(a < b ? (a, b) : (b, a));
            }

            // Every door that opens: a node behind it (in the room) and in front of it (corridor centre line or hall).
            foreach (var door in UWardLayout.Doors())
            {
                if (door.Locked)
                    continue;
                var into = door.Into.normalized;
                var inside = Node($"{door.Name} (in)", door.Center + into * DoorInside);
                var outside = Node($"{door.Name} (out)", door.Center - into * DoorOutside);
                Edge(inside, outside);
            }
            // The 6 m passage from the hall to the bottom corridor: two crossings, behind the reception desk.
            var passage = UWardLayout.HallPassage.Segment;
            foreach (var x in new[] { passage.From + 1.2f, passage.To - 1.2f })
                Edge(Node($"Passage x {x:0.0} (hall)", new Vector2(x, passage.At - 0.6f)),
                     Node($"Passage x {x:0.0} (corridor)", new Vector2(x, UWardLayout.CorridorBottom.CenterY)));
            // The ends and corners of the corridors, the middle of the lobby, the corners of the reception desk.
            Node("Corridor left (end)", new Vector2(UWardLayout.CorridorLeft.CenterX, 1.2f));
            Node("Corridor left (corner)", new Vector2(UWardLayout.CorridorLeft.CenterX, UWardLayout.CorridorBottom.CenterY));
            Node("Corridor right (end)", new Vector2(UWardLayout.CorridorRight.CenterX, 1.2f));
            Node("Corridor right (corner)", new Vector2(UWardLayout.CorridorRight.CenterX, UWardLayout.CorridorBottom.CenterY));
            Node("Lobby", new Vector2(21f, 9.5f));
            var d = UWardLayout.ReceptionDesk;
            Node("Desk (north west)", new Vector2(d.X0 - DeskClearance, d.Y0 - DeskClearance));
            Node("Desk (north east)", new Vector2(d.X1 + DeskClearance, d.Y0 - DeskClearance));
            Node("Desk (south west)", new Vector2(d.X0 - DeskClearance, d.Y1 + DeskClearance));
            Node("Desk (south east)", new Vector2(d.X1 + DeskClearance, d.Y1 + DeskClearance));
            // The targets are nodes too (the route ends exactly at them).
            var targetList = targets.ToArray();
            for (var i = 0; i < targetList.Length; i++)
            {
                targetList[i].Node = nodes.Count;
                nodes.Add(new WardRouteNode { Id = $"Target {targetList[i].Id}", Plan = targetList[i].Plan });
            }

            data.Nodes = nodes.ToArray();
            data.Targets = targetList;
            // Straight edges between all nodes of one walkable area that keep away from the desk and the lifts
            // (WardNavigationData.FixtureMargin).
            for (var area = 0; area < data.Areas.Length; area++)
            {
                if (!data.Areas[area].IsWalkable)
                    continue;
                var inArea = Enumerable.Range(0, nodes.Count).Where(n => data.InArea(area, nodes[n].Plan)).ToList();
                for (var i = 0; i < inArea.Count; i++)
                    for (var j = i + 1; j < inArea.Count; j++)
                        if (data.LineClear(nodes[inArea[i]].Plan, nodes[inArea[j]].Plan))
                            Edge(inArea[i], inArea[j]);
            }
            data.Edges = edges.OrderBy(e => e.Item1).ThenBy(e => e.Item2).Select(e => new WardRouteEdge { A = e.Item1, B = e.Item2 }).ToArray();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var lonely = Enumerable.Range(0, nodes.Count).Where(n => !edges.Any(e => e.Item1 == n || e.Item2 == n)).Select(n => nodes[n].Id).ToList();
            Debug.Log($"[ProCommVR] Ward navigation data: {data.Areas.Length} areas, {data.Targets.Length} targets " +
                      $"({string.Join(", ", data.Targets.Select(t => $"{t.Id} {t.Plan}"))}), {nodes.Count} route nodes, {data.Edges.Length} edges.");
            if (lonely.Count > 0)
                Debug.LogWarning($"[ProCommVR] Ward navigation: route nodes without an edge: {string.Join(", ", lonely)}.");
            return data;
        }

        /// <summary>
        /// Adds the navigation (targets, route) and the GPS minimap to the scene, and hooks the wall map to it.
        /// </summary>
        internal static WardNavigation AddToScene(Transform parent, WardNavigationData data, WardMap wallMap, AiShift shift,
            PrototypeFlow flow, PovController pov, Camera camera, ScreenFade fade, EndingCard endingCard, AiNpc npc, TalkStatusHud status,
            ProCommVR.Session.SessionModeMenu modeMenu)
        {
            var navigation = new GameObject("Ward Navigation (targets, route)").AddComponent<WardNavigation>();
            navigation.transform.SetParent(parent, false);
            var serialized = new SerializedObject(navigation);
            serialized.FindProperty("_data").objectReferenceValue = data;
            serialized.FindProperty("_shift").objectReferenceValue = shift;
            serialized.FindProperty("_flow").objectReferenceValue = flow;
            serialized.FindProperty("_head").objectReferenceValue = camera.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (wallMap != null)
            {
                var serializedMap = new SerializedObject(wallMap);
                serializedMap.FindProperty("_navigation").objectReferenceValue = navigation;
                serializedMap.ApplyModifiedPropertiesWithoutUndo();
            }

            var root = new GameObject("GPS Minimap", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * PixelSize;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 12; // above the talk status HUD (11) and the emotion HUD (10)
            root.AddComponent<CanvasScaler>();
            root.AddComponent<CanvasGroup>();
            var minimap = root.AddComponent<GpsMinimap>();
            var serializedMinimap = new SerializedObject(minimap);
            serializedMinimap.FindProperty("_navigation").objectReferenceValue = navigation;
            serializedMinimap.FindProperty("_camera").objectReferenceValue = camera.transform;
            serializedMinimap.FindProperty("_pov").objectReferenceValue = pov;
            serializedMinimap.FindProperty("_fade").objectReferenceValue = fade;
            serializedMinimap.FindProperty("_endingCard").objectReferenceValue = endingCard;
            serializedMinimap.FindProperty("_flow").objectReferenceValue = flow;
            serializedMinimap.FindProperty("_npc").objectReferenceValue = npc;
            serializedMinimap.FindProperty("_statusHud").objectReferenceValue = status;
            serializedMinimap.FindProperty("_modeMenu").objectReferenceValue = modeMenu;
            serializedMinimap.FindProperty("_imageMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.ImageMaterialPath);
            serializedMinimap.FindProperty("_textMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.TextMaterialPath);
            serializedMinimap.FindProperty("_circle").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            serializedMinimap.FindProperty("_rounded").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            serializedMinimap.ApplyModifiedPropertiesWithoutUndo();
            return navigation;
        }

        private static WardArea Area(string id, string label, WardAreaKind kind, UWardLayout.PlanRect rect)
        {
            var r = new Rect(rect.X0, rect.Y0, rect.X1 - rect.X0, rect.Y1 - rect.Y0);
            return new WardArea { Id = id, Label = label, Kind = kind, Rect = r, LabelPlan = r.center };
        }

        private static WardArea DoorArea(UWardLayout.OpeningSpec door)
        {
            var s = door.Segment;
            var rect = s.Vertical
                ? new Rect(s.At - DoorHalfDepth, s.From, DoorHalfDepth * 2f, s.Length)
                : new Rect(s.From, s.At - DoorHalfDepth, s.Length, DoorHalfDepth * 2f);
            return new WardArea { Id = door.Name, Label = "", Kind = WardAreaKind.Door, Rect = rect, LabelPlan = rect.center };
        }

    }
}
