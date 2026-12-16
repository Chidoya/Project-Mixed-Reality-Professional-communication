using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>One working door: where it is in the hospital and how it behaves.</summary>
    [Serializable]
    public class WardDoorEntry
    {
        [Tooltip("Path of Liam's door holder under the Hospital root, e.g. Floor1/Door_1A or Core/Door_Briefing_Hall.")]
        public string Path;
        [Tooltip("How far the door swings into the room, in degrees.")]
        [Range(30f, 120f)] public float OpenAngle = 90f;
        [Tooltip("Seconds the door stays open before it closes by itself (0: until the next press).")]
        [Min(0f)] public float AutoCloseSeconds = 6f;
        [Tooltip("The door is open when the scene starts.")]
        public bool StartsOpen;
        [Tooltip("Height of the middle of the hint sign on the door (\"Pull the trigger to open\") above the floor (m).")]
        [Range(1.1f, 1.7f)] public float SignHeight = 1.45f;
        [Tooltip("Why this door is in the list (for the team, not shown in the game).")]
        public string Note;
    }

    /// <summary>
    /// Which doors of the ward work and how (change working-doors). Read by the editor setup WardDoorSetup, which the
    /// scene builder calls: adding the path of another door here and rebuilding the scene makes that door open with the
    /// ray and the trigger, with its hint signs, colliders and sounds, without new code.
    /// </summary>
    [CreateAssetMenu(menuName = "ProCommVR/Navigation/Ward Door List", fileName = "WardDoors")]
    public class WardDoorList : ScriptableObject
    {
        public List<WardDoorEntry> Doors = new List<WardDoorEntry>();

        /// <summary>The entry for a door path, or null.</summary>
        public WardDoorEntry Find(string path) => Doors.Find(d => d.Path == path);
    }
}
