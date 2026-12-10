using System;
using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>What a rectangle on the ward plan is (decides its colour on the maps and whether it is walkable).</summary>
    public enum WardAreaKind
    {
        PatientRoom,
        CoreRoom,
        Corridor,
        Hall,
        Fixture,
        Door,
    }

    /// <summary>A rectangle of the ward plan (plan metres: x to the right, y down), with an optional label.</summary>
    [Serializable]
    public struct WardArea
    {
        public string Id;
        [Tooltip("Shown on the wall map (empty: no label).")]
        public string Label;
        public WardAreaKind Kind;
        [Tooltip("Plan rectangle: x, y = the corner with the smallest x and y, then width and height (metres).")]
        public Rect Rect;
        [Tooltip("Where the label goes (plan metres).")]
        public Vector2 LabelPlan;

        public bool IsWalkable => Kind == WardAreaKind.PatientRoom || Kind == WardAreaKind.CoreRoom
                                  || Kind == WardAreaKind.Corridor || Kind == WardAreaKind.Hall;
    }

    /// <summary>A goal of the shift on the plan (reception, a room, the doctor).</summary>
    [Serializable]
    public struct WardTarget
    {
        public string Id;
        [Tooltip("As on the maps, e.g. \"Room 1A\".")]
        public string Label;
        public Vector2 Plan;
        [Tooltip("The route node of this target (the setup adds every target to the route graph).")]
        public int Node;
    }

    /// <summary>A point of the route graph (corridor centre lines, in front of and behind doors, around the desk).</summary>
    [Serializable]
    public struct WardRouteNode
    {
        public string Id;
        public Vector2 Plan;
    }

    /// <summary>Two route nodes the player can walk between in a straight line.</summary>
    [Serializable]
    public struct WardRouteEdge
    {
        public int A;
        public int B;
    }

    /// <summary>
    /// The ward as data for the live floor plan and the GPS minimap: the plan rectangles (rooms, corridors, doors), the
    /// targets of the shift, the route graph and the world-to-plan mapping. Made by the editor setup
    /// (<c>WardNavigationSetup</c>) from Liam's <c>UWardLayout</c>, because runtime code cannot read that editor class.
    /// Nothing here is per frame; the runtime components keep their own buffers.
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Navigation/Ward Navigation Data", fileName = "WardNavigation")]
    public class WardNavigationData : ScriptableObject
    {
        [Header("Plan (metres: x to the right, y down from the top of the plan)")]
        public Vector2 PlanSize = new Vector2(42f, 28f);

        [Header("World to plan: world = Origin + plan.x * AxisX + plan.y * AxisY")]
        public Vector3 WorldOrigin = new Vector3(-21f, 0f, 14f);
        public Vector3 WorldAxisX = Vector3.right;
        public Vector3 WorldAxisY = Vector3.back;

        [Header("Drawing")]
        public WardArea[] Areas = Array.Empty<WardArea>();

        [Header("Targets of the shift (ids: reception, room_<Room>, doctor)")]
        public WardTarget[] Targets = Array.Empty<WardTarget>();

        [Header("Route graph")]
        public WardRouteNode[] Nodes = Array.Empty<WardRouteNode>();
        public WardRouteEdge[] Edges = Array.Empty<WardRouteEdge>();

        /// <summary>A world position on the plan (height ignored).</summary>
        public Vector2 WorldToPlan(Vector3 world)
        {
            var offset = world - WorldOrigin;
            return new Vector2(Vector3.Dot(offset, WorldAxisX) / WorldAxisX.sqrMagnitude,
                               Vector3.Dot(offset, WorldAxisY) / WorldAxisY.sqrMagnitude);
        }

        /// <summary>A world direction on the plan (not normalized; height ignored).</summary>
        public Vector2 WorldDirectionToPlan(Vector3 direction) =>
            new Vector2(Vector3.Dot(direction, WorldAxisX) / WorldAxisX.sqrMagnitude,
                        Vector3.Dot(direction, WorldAxisY) / WorldAxisY.sqrMagnitude);

        /// <summary>A plan point in the world, at a height above the floor.</summary>
        public Vector3 PlanToWorld(Vector2 plan, float height = 0f) =>
            WorldOrigin + plan.x * WorldAxisX + plan.y * WorldAxisY + Vector3.up * height;

        /// <summary>Index of a target, or -1.</summary>
        public int FindTarget(string id)
        {
            for (var i = 0; i < Targets.Length; i++)
            {
                if (Targets[i].Id == id)
                    return i;
            }
            return -1;
        }

        /// <summary>Index of an area by id, or -1.</summary>
        public int FindArea(string id)
        {
            for (var i = 0; i < Areas.Length; i++)
            {
                if (Areas[i].Id == id)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// The walkable area (room, corridor, hall) that holds a plan point, or -1. Rooms win over corridors where they
        /// touch; where two corridors overlap (a corner) the first one in the list wins.
        /// </summary>
        public int WalkableAreaAt(Vector2 plan)
        {
            var corridor = -1;
            for (var i = 0; i < Areas.Length; i++)
            {
                var area = Areas[i];
                if (!area.IsWalkable || !area.Rect.Contains(plan))
                    continue;
                if (area.Kind == WardAreaKind.Corridor)
                {
                    if (corridor < 0)
                        corridor = i;
                    continue;
                }
                return i;
            }
            return corridor;
        }

        /// <summary>How close a straight route line may come to a fixture (the reception desk, a lift), in plan metres.</summary>
        public const float FixtureMargin = 0.3f;

        /// <summary>
        /// The straight line between two plan points keeps <see cref="FixtureMargin"/> away from every fixture that holds
        /// neither point. No allocations (used every frame for the first leg of the route).
        /// </summary>
        public bool LineClear(Vector2 a, Vector2 b)
        {
            for (var i = 0; i < Areas.Length; i++)
            {
                if (Areas[i].Kind != WardAreaKind.Fixture)
                    continue;
                var r = Areas[i].Rect;
                var rect = new Rect(r.x - FixtureMargin, r.y - FixtureMargin, r.width + 2f * FixtureMargin, r.height + 2f * FixtureMargin);
                if (rect.Contains(a) || rect.Contains(b))
                    continue;
                if (SegmentHitsRect(a, b, rect))
                    return false;
            }
            return true;
        }

        /// <summary>Liang-Barsky: does the segment a-b enter the rectangle?</summary>
        public static bool SegmentHitsRect(Vector2 a, Vector2 b, Rect rect)
        {
            var t0 = 0f;
            var t1 = 1f;
            var d = b - a;
            return Clip(-d.x, a.x - rect.xMin, ref t0, ref t1) && Clip(d.x, rect.xMax - a.x, ref t0, ref t1)
                && Clip(-d.y, a.y - rect.yMin, ref t0, ref t1) && Clip(d.y, rect.yMax - a.y, ref t0, ref t1)
                && t0 <= t1;
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-6f)
                return q >= 0f;
            var t = q / p;
            if (p < 0f)
            {
                if (t > t1)
                    return false;
                if (t > t0)
                    t0 = t;
            }
            else
            {
                if (t < t0)
                    return false;
                if (t < t1)
                    t1 = t;
            }
            return true;
        }

        /// <summary>The plan point lies in the area (with a small margin, so nodes on a door line count for both sides).</summary>
        public bool InArea(int area, Vector2 plan, float margin = 0.01f)
        {
            if (area < 0 || area >= Areas.Length)
                return false;
            var rect = Areas[area].Rect;
            return plan.x >= rect.xMin - margin && plan.x <= rect.xMax + margin
                && plan.y >= rect.yMin - margin && plan.y <= rect.yMax + margin;
        }
    }
}
