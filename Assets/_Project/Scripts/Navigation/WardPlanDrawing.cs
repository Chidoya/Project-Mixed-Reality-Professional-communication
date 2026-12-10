using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Navigation
{
    /// <summary>How a ward plan is drawn (colours, scale, labels). The wall map and the GPS minimap each have their own.</summary>
    public struct WardPlanStyle
    {
        /// <summary>Canvas units per plan metre.</summary>
        public float UnitsPerMetre;
        /// <summary>The dark line between two rectangles (plan metres, split over both sides): the walls.</summary>
        public float WallGap;
        public Color PatientRoom;
        public Color CoreRoom;
        public Color Corridor;
        public Color Fixture;
        public Color Door;
        /// <summary>Labels (room numbers and names) on the plan; off for the minimap (it turns with the head).</summary>
        public bool Labels;
        public float RoomLabelSize;
        public float OtherLabelSize;
        public Color RoomLabelColor;
        public Color OtherLabelColor;
        /// <summary>Null: the default UI material.</summary>
        public Material ImageMaterial;
        /// <summary>Null: the font's own material.</summary>
        public Material TextMaterial;
    }

    /// <summary>
    /// Draws the ward plan of <see cref="WardNavigationData"/> as UI rectangles (no texture, so it stays crisp in VR) in a
    /// RectTransform whose origin is the middle of the plan: plan x to the right, plan y (down on the plan) downwards, north
    /// on top. Used by the scene builder for the wall map (edit mode, saved in the scene) and by <see cref="GpsMinimap"/>
    /// when it builds itself (once, in Awake).
    /// </summary>
    public static class WardPlanDrawing
    {
        /// <summary>A plan point (metres) in the plan's RectTransform (canvas units, origin in the middle of the plan).</summary>
        public static Vector2 PlanToUi(WardNavigationData data, Vector2 plan, float unitsPerMetre) =>
            new Vector2((plan.x - data.PlanSize.x * 0.5f) * unitsPerMetre, (data.PlanSize.y * 0.5f - plan.y) * unitsPerMetre);

        /// <summary>A plan direction as a canvas direction (the y axis flips).</summary>
        public static Vector2 PlanDirectionToUi(Vector2 direction) => new Vector2(direction.x, -direction.y);

        public static void Draw(RectTransform parent, WardNavigationData data, in WardPlanStyle style)
        {
            // Corridors and the hall first, then the rooms, the fixtures, the doors (over the wall lines), the labels.
            DrawKind(parent, data, style, WardAreaKind.Corridor, style.Corridor, style.WallGap);
            DrawKind(parent, data, style, WardAreaKind.Hall, style.Corridor, style.WallGap);
            DrawKind(parent, data, style, WardAreaKind.PatientRoom, style.PatientRoom, style.WallGap);
            DrawKind(parent, data, style, WardAreaKind.CoreRoom, style.CoreRoom, style.WallGap);
            DrawKind(parent, data, style, WardAreaKind.Fixture, style.Fixture, 0f);
            DrawKind(parent, data, style, WardAreaKind.Door, style.Door, 0f);
            if (!style.Labels)
                return;
            foreach (var area in data.Areas)
            {
                if (string.IsNullOrEmpty(area.Label))
                    continue;
                var room = area.Kind == WardAreaKind.PatientRoom;
                Label(parent, $"Label {area.Id}", area.Label, PlanToUi(data, area.LabelPlan, style.UnitsPerMetre),
                    room ? style.RoomLabelSize : style.OtherLabelSize,
                    room ? style.RoomLabelColor : style.OtherLabelColor, room ? FontStyles.Bold : FontStyles.Normal, style.TextMaterial);
            }
        }

        private static void DrawKind(RectTransform parent, WardNavigationData data, in WardPlanStyle style, WardAreaKind kind,
            Color color, float gap)
        {
            foreach (var area in data.Areas)
            {
                if (area.Kind != kind)
                    continue;
                var size = new Vector2(Mathf.Max(0.05f, area.Rect.width - gap), Mathf.Max(0.05f, area.Rect.height - gap)) * style.UnitsPerMetre;
                Box(parent, $"{kind} {area.Id}", PlanToUi(data, area.Rect.center, style.UnitsPerMetre), size, color, null, style.ImageMaterial);
            }
        }

        /// <summary>A plain rectangle (or a sprite) at a canvas point.</summary>
        public static Image Box(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite,
            Material material)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (material != null)
                image.material = material;
            return image;
        }

        /// <summary>A one-line label centred on a canvas point.</summary>
        public static TextMeshProUGUI Label(RectTransform parent, string name, string text, Vector2 position, float size, Color color,
            FontStyles fontStyle, Material material)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = new Vector2(size * 8f, size * 1.4f);
            label.text = text;
            label.fontSize = size;
            label.fontStyle = fontStyle;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            if (material != null)
                label.fontSharedMaterial = material;
            return label;
        }
    }
}
