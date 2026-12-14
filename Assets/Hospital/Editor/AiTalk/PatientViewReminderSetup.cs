using System.Linq;
using ProCommVR.Hospital.Briefing;
using ProCommVR.Pov;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Hospital.AiTalk.Editor
{
    /// <summary>
    /// patient-view-reminder-goal-first (roadmap 45): puts the <see cref="PatientViewReminder"/> in the scene, with its
    /// own pulsing marker on the Y button and a label above the left controller (the same place and look as the
    /// tutorial's hint, but separate objects, so the two never fight). Called from LiamPrototype1Setup after the briefing
    /// (which creates the highlight material). Jalil's PovController is only referenced.
    /// </summary>
    public static class PatientViewReminderSetup
    {
        private const string LogPrefix = "[PatientViewReminder] ";
        private const string RootName = "Patient View Reminder";
        private const string HighlightMaterialPath = "Assets/Hospital/Data/Briefing/ButtonHighlight.mat";

        public static PatientViewReminder AddToScene(AiNpc npc)
        {
            var origin = Object.FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include);
            var pov = Object.FindAnyObjectByType<PovController>(FindObjectsInactive.Include);
            if (origin == null || npc == null)
                throw new System.InvalidOperationException(LogPrefix + "no XR Origin or no AI patient in the scene.");
            if (pov == null)
                Debug.LogWarning(LogPrefix + "no PovController in the scene: the reminder never knows the view.");
            var hand = origin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Left Controller");
            if (hand == null)
                throw new System.InvalidOperationException(LogPrefix + "no Left Controller in the rig.");

            foreach (var old in Object.FindObjectsByType<PatientViewReminder>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(old.gameObject);
            foreach (var old in hand.GetComponentsInChildren<Transform>(true).Where(t => t.name == RootName + " Highlight").ToArray())
                Object.DestroyImmediate(old.gameObject);
            foreach (var old in hand.GetComponentsInChildren<Transform>(true).Where(t => t.name == RootName + " Label").ToArray())
                Object.DestroyImmediate(old.gameObject);

            var highlight = Highlight(hand);
            var label = Label(hand);

            var root = new GameObject(RootName);
            root.transform.SetParent(npc.transform.parent, false);
            var reminder = root.AddComponent<PatientViewReminder>();
            reminder.Configure(npc, pov, highlight, label);
            EditorUtility.SetDirty(reminder);
            Debug.Log(LogPrefix + $"added for {npc.name}: Y on the left controller after {reminder.TurnsBeforeReminder} turns " +
                      $"or a trust drop of {reminder.TrustDropForReminder}, at most {reminder.MaxRemindersPerConversation} times.");
            return reminder;
        }

        private static ControllerButtonHighlight Highlight(Transform hand)
        {
            var go = new GameObject(RootName + " Highlight");
            go.transform.SetParent(hand, false);
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Marker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(go.transform, false);
            marker.transform.localScale = Vector3.one * 0.016f;
            var renderer = marker.GetComponent<MeshRenderer>();
            var material = AssetDatabase.LoadAssetAtPath<Material>(HighlightMaterialPath);
            if (material == null)
                Debug.LogWarning(LogPrefix + $"no {HighlightMaterialPath} (run the briefing setup first): default material.");
            else
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker.SetActive(false);
            var highlight = go.AddComponent<ControllerButtonHighlight>();
            var serialized = new SerializedObject(highlight);
            serialized.FindProperty("_controller").objectReferenceValue = hand;
            serialized.FindProperty("_marker").objectReferenceValue = marker.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return highlight;
        }

        /// <summary>A small dark label with yellow text above the left controller, like the tutorial's hint.</summary>
        private static GameObject Label(Transform hand)
        {
            var size = new Vector2(420f, 110f);
            var go = new GameObject(RootName + " Label", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(hand, false);
            rect.sizeDelta = size;
            rect.localPosition = new Vector3(0f, 0.07f, 0.06f);
            rect.localRotation = Quaternion.Euler(35f, 0f, 0f);
            rect.localScale = Vector3.one * 0.0005f;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;
            var background = go.AddComponent<Image>();
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            background.type = Image.Type.Sliced;
            background.color = new Color(0.05f, 0.06f, 0.08f, 0.85f);
            background.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(rect, false);
            textRect.sizeDelta = size - new Vector2(20f, 10f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = "";
            text.fontSize = 34f;
            text.color = new Color(1f, 0.83f, 0.35f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            go.SetActive(false);
            return go;
        }
    }
}
