using System.Collections.Generic;
using System.Linq;
using ProCommVR.Hospital.AiTalk;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProCommVR.Hospital.PatientPov
{
    /// <summary>
    /// varied-patient-day: builds the clues of the day in a room of Liam's U-ward (Prototype1, room 1A) and a
    /// <see cref="PatientDayClues"/> that shows the ones of the day:
    /// <list type="bullet">
    /// <item>breakfast_untouched: a full breakfast tray on a bed table over his legs;</item>
    /// <item>tray_pushed_away: the tray on the visitor chair, the cup knocked over;</item>
    /// <item>curtains_closed: the window curtains closed (otherwise open at the sides);</item>
    /// <item>lamp_on: the reading lamp above the bed is on (otherwise off).</item>
    /// </list>
    /// Called from LiamPrototype1Setup. Everything is measured from the room (bed, chair, window), no fixed coordinates.
    /// </summary>
    public static class PatientDayCluesSetup
    {
        private const string LogPrefix = "[PatientDayClues] ";
        private const string MaterialFolder = "Assets/Hospital/Art/PatientDay";
        private const string SimpleLit = "Universal Render Pipeline/Simple Lit";

        public static PatientDayClues AddToRoom(Transform room, AiNpc npc)
        {
            var bed = Require(room, "Furniture/Bed");
            var chair = Require(room, "Furniture/Chair");
            var laying = Require(room, "Anchor_Laying");
            var sitting = Require(room, "Anchor_Sitting");
            var forward = Flat(room.forward);
            var right = Vector3.Cross(Vector3.up, forward);

            var root = new GameObject($"Patient Day Clues ({room.name})");
            root.transform.SetParent(room, true);
            var clues = new List<PatientDayClues.Clue>();

            // Breakfast on a bed table over his legs (a third of the bed from the foot end).
            var bedBounds = Measure(bed.gameObject);
            var bedLength = Mathf.Abs(Vector3.Dot(bedBounds.size, forward));
            var mattress = laying.position.y;
            var lap = new Vector3(bedBounds.center.x, mattress, bedBounds.center.z) - forward * (bedLength * 0.22f);
            var untouched = new GameObject("breakfast_untouched (bed table with a full tray)").transform;
            untouched.SetParent(root.transform, false);
            untouched.SetPositionAndRotation(lap, Quaternion.LookRotation(forward));
            BuildBedTable(untouched, 0.32f);
            BuildTray(untouched, new Vector3(0f, 0.32f, 0f), full: true, knocked: false);
            clues.Add(new PatientDayClues.Clue { Id = "breakfast_untouched", WhenOn = untouched.gameObject });

            // The tray pushed away onto the visitor chair, turned and with the cup over.
            var pushed = new GameObject("tray_pushed_away (tray on the chair)").transform;
            pushed.SetParent(root.transform, false);
            pushed.SetPositionAndRotation(sitting.position, Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 28f, 0f));
            BuildTray(pushed, Vector3.zero, full: true, knocked: true);
            clues.Add(new PatientDayClues.Clue { Id = "tray_pushed_away", WhenOn = pushed.gameObject });

            // Window curtains: closed, or open at the sides.
            var id = room.name.Replace("Room_", "");
            var window = room.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == $"Window_{id}_1");
            var windowHalfWidth = 0f;
            if (window != null)
            {
                var glass = Measure(window.gameObject);
                var width = Mathf.Abs(Vector3.Dot(glass.size, right));
                windowHalfWidth = width / 2f;
                var height = glass.size.y + 0.3f;
                var center = glass.center - forward * (Mathf.Abs(Vector3.Dot(glass.extents, forward)) + 0.12f);
                var curtains = new GameObject("Window Curtains").transform;
                curtains.SetParent(root.transform, false);
                curtains.SetPositionAndRotation(center, Quaternion.LookRotation(forward));
                var cloth = MaterialOf("CurtainCloth", new Color(0.55f, 0.62f, 0.72f));
                Part("Rail", curtains, new Vector3(0f, height / 2f + 0.03f, 0f), new Vector3(width + 0.5f, 0.03f, 0.03f),
                    MaterialOf("CurtainRail", new Color(0.92f, 0.92f, 0.92f)));
                var closed = new GameObject("curtains_closed (closed)").transform;
                closed.SetParent(curtains, false);
                var half = width / 2f + 0.08f;
                Part("Left", closed, new Vector3(-half / 2f, 0f, 0f), new Vector3(half, height, 0.02f), cloth);
                Part("Right", closed, new Vector3(half / 2f, 0f, 0f), new Vector3(half, height, 0.02f), cloth);
                var open = new GameObject("curtains open").transform;
                open.SetParent(curtains, false);
                Part("Left", open, new Vector3(-(width / 2f + 0.12f), 0f, 0f), new Vector3(0.26f, height, 0.05f), cloth);
                Part("Right", open, new Vector3(width / 2f + 0.12f, 0f, 0f), new Vector3(0.26f, height, 0.05f), cloth);
                clues.Add(new PatientDayClues.Clue { Id = "curtains_closed", WhenOn = closed.gameObject, WhenOff = open.gameObject });
            }
            else
                Debug.LogWarning($"{LogPrefix}no Window_{id}_1: no curtains_closed clue.");

            // A reading lamp on the wall at the head of the bed, on the nightstand side, next to the window and its curtains.
            Physics.SyncTransforms();
            var headTop = new Vector3(bedBounds.center.x, room.position.y + 1.45f, bedBounds.center.z) + forward * (bedLength / 2f - 0.2f);
            var wall = Physics.Raycast(headTop, forward, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point - forward * 0.01f
                : headTop + forward * 0.3f;
            var lamp = new GameObject("Reading Lamp").transform;
            lamp.SetParent(root.transform, false);
            var side = Mathf.Max(0.45f, windowHalfWidth + 0.45f);
            lamp.SetPositionAndRotation(wall - right * side - Vector3.up * 0.15f, Quaternion.LookRotation(-forward));
            var metal = MaterialOf("LampMetal", new Color(0.8f, 0.8f, 0.82f), 0.5f);
            Part("Plate", lamp, new Vector3(0f, 0f, 0.01f), new Vector3(0.1f, 0.14f, 0.02f), metal);
            Part("Arm", lamp, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.025f, 0.025f, 0.26f), metal);
            var lampOff = new GameObject("lamp off").transform;
            lampOff.SetParent(lamp, false);
            Shade(lampOff, MaterialOf("LampShadeOff", new Color(0.85f, 0.83f, 0.78f)));
            var lampOn = new GameObject("lamp_on (lit)").transform;
            lampOn.SetParent(lamp, false);
            Shade(lampOn, EmissiveOf("LampShadeOn", new Color(1f, 0.86f, 0.6f), 1.2f));
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(lampOn, false);
            light.transform.localPosition = new Vector3(0f, -0.12f, 0.27f);
            light.type = LightType.Point;
            light.range = 1.5f;
            light.intensity = 0.5f;
            light.color = new Color(1f, 0.82f, 0.58f);
            light.shadows = LightShadows.None;
            clues.Add(new PatientDayClues.Clue { Id = "lamp_on", WhenOn = lampOn.gameObject, WhenOff = lampOff.gameObject });

            var component = root.AddComponent<PatientDayClues>();
            component.Configure(npc, clues);
            component.Apply(System.Array.Empty<string>()); // the scene is saved with no clue on (curtains open, lamp off)
            Debug.Log($"{LogPrefix}{clues.Count} clues in {room.name}: {string.Join(", ", clues.Select(c => c.Id))}.");
            return component;
        }

        // ---- Props ----

        private static void BuildBedTable(Transform parent, float height)
        {
            var frame = MaterialOf("BedTable", new Color(0.78f, 0.74f, 0.68f), 0.3f);
            Part("Top", parent, new Vector3(0f, height - 0.015f, 0f), new Vector3(0.62f, 0.03f, 0.38f), frame);
            Part("Leg L", parent, new Vector3(-0.29f, height / 2f, 0f), new Vector3(0.03f, height, 0.3f), frame);
            Part("Leg R", parent, new Vector3(0.29f, height / 2f, 0f), new Vector3(0.03f, height, 0.3f), frame);
        }

        private static void BuildTray(Transform parent, Vector3 at, bool full, bool knocked)
        {
            var tray = new GameObject("Tray").transform;
            tray.SetParent(parent, false);
            tray.localPosition = at;
            Part("Board", tray, new Vector3(0f, 0.01f, 0f), new Vector3(0.44f, 0.02f, 0.32f), MaterialOf("Tray", new Color(0.6f, 0.68f, 0.72f)));
            var white = MaterialOf("Porcelain", new Color(0.96f, 0.96f, 0.94f), 0.6f);
            Cylinder("Plate", tray, new Vector3(-0.07f, 0.03f, 0f), new Vector3(0.22f, 0.006f, 0.22f), white);
            if (full)
            {
                var bread = MaterialOf("Bread", new Color(0.84f, 0.66f, 0.4f));
                Part("Bread 1", tray, new Vector3(-0.1f, 0.045f, 0.02f), new Vector3(0.09f, 0.015f, 0.09f), bread, 12f);
                Part("Bread 2", tray, new Vector3(-0.04f, 0.05f, -0.03f), new Vector3(0.09f, 0.015f, 0.09f), bread, -20f);
                var egg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Finish(egg, "Egg", tray, new Vector3(-0.12f, 0.06f, -0.06f), new Vector3(0.04f, 0.055f, 0.04f), white);
            }
            var cup = new GameObject("Cup").transform;
            cup.SetParent(tray, false);
            cup.localPosition = knocked ? new Vector3(0.12f, 0.055f, 0.06f) : new Vector3(0.13f, 0.06f, 0.05f);
            cup.localRotation = knocked ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            Cylinder("Body", cup, Vector3.zero, new Vector3(0.07f, 0.04f, 0.07f), white);
            if (!knocked)
                Cylinder("Tea", cup, new Vector3(0f, 0.038f, 0f), new Vector3(0.062f, 0.003f, 0.062f), MaterialOf("Tea", new Color(0.45f, 0.25f, 0.1f), 0.8f));
            else
                Cylinder("Spill", tray, new Vector3(0.12f, 0.021f, -0.02f), new Vector3(0.14f, 0.002f, 0.1f), MaterialOf("Tea", new Color(0.45f, 0.25f, 0.1f), 0.8f));
        }

        private static void Shade(Transform parent, Material material)
        {
            var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Finish(shade, "Shade", parent, new Vector3(0f, -0.03f, 0.27f), new Vector3(0.1f, 0.05f, 0.1f), material);
        }

        // ---- Helpers ----

        internal static Transform Part(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var t = Finish(go, name, parent, localPosition, size, material);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        internal static Transform Cylinder(string name, Transform parent, Vector3 localPosition, Vector3 diameterHeightDiameter, Material material)
        {
            // Unity's cylinder is 2 m high and 1 m wide.
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var size = diameterHeightDiameter;
            return Finish(go, name, parent, localPosition, new Vector3(size.x, size.y / 2f, size.z), material);
        }

        internal static Transform Finish(GameObject go, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        internal static Material MaterialOf(string name, Color color, float smoothness = 0.2f)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            EnsureFolder();
            material = new Material(Shader.Find(SimpleLit)) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static Material EmissiveOf(string name, Color color, float intensity)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = MaterialOf(name, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Hospital/Art"))
                AssetDatabase.CreateFolder("Assets/Hospital", "Art");
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/Hospital/Art", "PatientDay");
        }

        private static Transform Require(Transform room, string path)
        {
            var t = room.Find(path);
            if (t == null)
                throw new System.InvalidOperationException($"{LogPrefix}{room.name} has no {path}.");
            return t;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        private static Bounds Measure(GameObject go) => ProCommVR.Editor.Scenario01SceneBuilder.TightBounds(go);
    }
}
