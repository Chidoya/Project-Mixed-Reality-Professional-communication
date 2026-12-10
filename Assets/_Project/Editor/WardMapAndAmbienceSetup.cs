using ProCommVR.Atmosphere;
using ProCommVR.Navigation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Two things for Liam's U-ward in Prototype1:
    /// <list type="bullet">
    /// <item>The map (ward-map-gps): the floor plan drawn from the ward data (<see cref="WardNavigationData"/>, baked from
    /// UWardLayout) on the corridor wall next to the entrance of the lobby, in the colours of the game's HUD, with room
    /// numbers, a title, a legend and the live dots of <see cref="WardMap"/>. The old picture
    /// (Art/Map/UWardFloorPlan.png) stays in the repository but is no longer used.</item>
    /// <item>The ambience: the murmur of people talking (Audio/Ambience/HospitalBabble_A/B/C.wav, made by
    /// Tools/Ambience/make_babble.py: other people per clip) from a few places in the lobby and the corridors, quiet,
    /// each place with another clip.</item>
    /// </list>
    /// </summary>
    internal static class WardMapAndAmbienceSetup
    {
        private static readonly string[] BabblePaths =
        {
            "Assets/_Project/Audio/Ambience/HospitalBabble_A.wav",
            "Assets/_Project/Audio/Ambience/HospitalBabble_B.wav",
            "Assets/_Project/Audio/Ambience/HospitalBabble_C.wav",
        };

        internal static readonly Color Orange = new Color(1f, 0.5f, 0.05f);

        // The wall map (ward-map-gps): a world-space canvas, 1 unit = 1 mm, in the colours of the game's HUD.
        internal const string MapName = "Ward Map (lobby entrance)";
        private const float MapPixel = 0.001f;
        private const float MapWidth = 1600f;
        private const float MapHeight = 1100f;
        internal const float MapUnitsPerMetre = 28f; // 42 x 28 m: 1176 x 784 units
        private static readonly Vector2 PlanCentre = new Vector2(-180f, -45f);
        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 1f);
        private static readonly Color TitleColor = new Color(0.95f, 0.96f, 0.97f);
        private static readonly Color PatientRoomColor = new Color(0.86f, 0.89f, 0.93f);
        private static readonly Color CoreRoomColor = new Color(0.3f, 0.34f, 0.4f);
        private static readonly Color CorridorColor = new Color(0.56f, 0.59f, 0.64f);
        private static readonly Color FixtureColor = new Color(0.2f, 0.23f, 0.28f);
        private static readonly Color RoomTextColor = new Color(0.1f, 0.11f, 0.13f);
        internal static readonly Color TargetGreen = new Color(0.37f, 0.85f, 0.5f);

        /// <summary>
        /// The ward map on the wall of the medication room, on the corridor side, just left of the lobby entrance (plan
        /// x 15, y 19.6): the plan drawn from the data (rooms, corridors, doors, room numbers), a title and a legend, and
        /// <see cref="WardMap"/> with the live dots (the builder hooks it to the <see cref="WardNavigation"/>).
        /// </summary>
        internal static WardMap AddMap(Transform parent, WardNavigationData data)
        {
            // The wall y = 19.6 (x 8.4..17); its corridor face is at y + half the wall.
            var wallFace = 19.6f + UWardLayout.InnerWall / 2f + 0.012f;
            var root = new GameObject(MapName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            // A canvas is read from its back: forward +Z (north), so the reader in the corridor looks north, plan x to the right.
            root.transform.SetPositionAndRotation(UWardLayout.ToUnity(15.0f, wallFace, 1.62f), Quaternion.identity);
            root.transform.localScale = Vector3.one * MapPixel;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root.AddComponent<CanvasScaler>();
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(MapWidth, MapHeight);
            var rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            var panel = WardPlanDrawing.Box(rect, "Panel", Vector2.zero, new Vector2(MapWidth, MapHeight), PanelColor, rounded, null);
            panel.type = UnityEngine.UI.Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 0.2f; // rounder corners at this size

            var title = WardPlanDrawing.Label(rect, "Title", "WARD MAP", new Vector2(-MapWidth / 2f + 40f, MapHeight / 2f - 70f), 62f,
                TitleColor, FontStyles.Bold, null);
            title.alignment = TextAlignmentOptions.Left;
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.rectTransform.sizeDelta = new Vector2(900f, 90f);

            // The plan: its RectTransform has the plan's middle as origin (WardPlanDrawing).
            var plan = new GameObject("Plan", typeof(RectTransform)).GetComponent<RectTransform>();
            plan.SetParent(rect, false);
            plan.anchoredPosition = PlanCentre;
            plan.sizeDelta = data.PlanSize * MapUnitsPerMetre;
            WardPlanDrawing.Draw(plan, data, new WardPlanStyle
            {
                UnitsPerMetre = MapUnitsPerMetre,
                WallGap = 0.16f,
                PatientRoom = PatientRoomColor,
                CoreRoom = CoreRoomColor,
                Corridor = CorridorColor,
                Fixture = FixtureColor,
                Door = CorridorColor,
                Labels = true,
                RoomLabelSize = 40f,  // capitals about 28 mm: readable from 1.5 m
                OtherLabelSize = 30f,
                RoomLabelColor = RoomTextColor,
                OtherLabelColor = TitleColor,
            });

            // The live dots in their own canvas, so moving them does not rebuild the plan.
            var live = new GameObject("Live Dots", typeof(RectTransform)).GetComponent<RectTransform>();
            live.SetParent(plan, false);
            live.sizeDelta = plan.sizeDelta;
            live.gameObject.AddComponent<Canvas>();
            var target = Dot(live, "Target Dot", TargetGreen, circle, 34f);
            var player = Dot(live, "You Are Here Dot", Orange, circle, 38f);

            // The legend, right of the plan.
            var legendX = PlanCentre.x + data.PlanSize.x * MapUnitsPerMetre / 2f + 50f;
            var y = 300f;
            Dot(rect, "Legend You", Orange, circle, 34f).anchoredPosition = new Vector2(legendX + 17f, y);
            LegendText(rect, "Legend You Text", "You are here", legendX + 50f, y);
            y -= 80f;
            Dot(rect, "Legend Target", TargetGreen, circle, 34f).anchoredPosition = new Vector2(legendX + 17f, y);
            LegendText(rect, "Legend Target Text", "Your target:", legendX + 50f, y);
            y -= 52f;
            var targetName = LegendText(rect, "Legend Target Name", "-", legendX + 50f, y);
            targetName.color = TargetGreen;
            targetName.fontStyle = FontStyles.Bold;
            targetName.fontSize = 36f;
            y -= 90f;
            WardPlanDrawing.Box(rect, "Legend Rooms", new Vector2(legendX + 17f, y), new Vector2(34f, 34f), PatientRoomColor, null, null);
            LegendText(rect, "Legend Rooms Text", "Patient rooms", legendX + 50f, y);
            y -= 70f;
            WardPlanDrawing.Box(rect, "Legend Corridors", new Vector2(legendX + 17f, y), new Vector2(34f, 34f), CorridorColor, null, null);
            LegendText(rect, "Legend Corridors Text", "Corridors", legendX + 50f, y);

            var map = root.AddComponent<WardMap>();
            var serialized = new SerializedObject(map);
            serialized.FindProperty("_data").objectReferenceValue = data;
            serialized.FindProperty("_plan").objectReferenceValue = plan;
            serialized.FindProperty("_unitsPerMetre").floatValue = MapUnitsPerMetre;
            serialized.FindProperty("_playerDot").objectReferenceValue = player;
            serialized.FindProperty("_targetDot").objectReferenceValue = target;
            serialized.FindProperty("_targetLabel").objectReferenceValue = targetName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // In the saved scene the dot stands where the map hangs (the live position comes in Play mode).
            player.anchoredPosition = map.PlanToLocal(new Vector2(15.0f, 20.3f));
            target.gameObject.SetActive(false);
            return map;
        }

        /// <summary>
        /// A bold note on the map at a plan point (e.g. "TASK 1" in room 1A), as its own object so it can be shown or hidden.
        /// </summary>
        internal static GameObject AddMapNote(WardMap map, Vector2 plan, string text)
        {
            var parent = (RectTransform)new SerializedObject(map).FindProperty("_plan").objectReferenceValue;
            var label = WardPlanDrawing.Label(parent, $"Note {text}", text, map.PlanToLocal(plan), 32f, TargetGreen, FontStyles.Bold, null);
            return label.gameObject;
        }

        private static RectTransform Dot(RectTransform parent, string name, Color color, Sprite circle, float size)
        {
            var outline = WardPlanDrawing.Box(parent, name, Vector2.zero, new Vector2(size + 8f, size + 8f), PanelColor, circle, null);
            WardPlanDrawing.Box(outline.rectTransform, "Fill", Vector2.zero, new Vector2(size, size), color, circle, null);
            return outline.rectTransform;
        }

        private static TextMeshProUGUI LegendText(RectTransform parent, string name, string text, float x, float y)
        {
            var label = WardPlanDrawing.Label(parent, name, text, new Vector2(x, y), 32f, TitleColor, FontStyles.Normal, null);
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(300f, 48f);
            return label;
        }

        /// <summary>The murmur of people: a few looping 3D sources in the lobby and the corridors.</summary>
        internal static void AddAmbience(Transform parent)
        {
            var clips = new System.Collections.Generic.List<AudioClip>();
            foreach (var path in BabblePaths)
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[ProCommVR] Ambience missing: {path} (run Tools/Ambience/make_babble.py).");
                    continue;
                }
                var settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.CompressedInMemory || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.5f;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = true;
                    importer.SaveAndReimport();
                }
                clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            if (clips.Count == 0)
                return;

            var root = new GameObject("Ambience (people talking)").transform;
            root.SetParent(parent, false);
            (Vector2 plan, float volume, string name)[] places =
            {
                (new Vector2(21.0f, 8.0f), 0.2f, "Lobby (lifts)"),
                (new Vector2(21.0f, 14.0f), 0.16f, "Lobby (reception)"),
                (new Vector2(12.0f, 20.8f), 0.1f, "Corridor bottom (left)"),
                (new Vector2(30.0f, 20.8f), 0.1f, "Corridor bottom (right)"),
                (new Vector2(34.8f, 10.0f), 0.08f, "Corridor right"),
            };
            var index = 0;
            foreach (var (plan, volume, name) in places)
            {
                var clip = clips[index++ % clips.Count];
                var go = new GameObject($"Murmur {name}");
                go.transform.SetParent(root, false);
                go.transform.position = UWardLayout.ToUnity(plan.x, plan.y, 1.5f);
                var source = go.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false; // AmbienceLoop starts it at a random point
                source.volume = volume;
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = 16f;
                source.dopplerLevel = 0f;
                go.AddComponent<AmbienceLoop>();
            }
        }
    }
}
