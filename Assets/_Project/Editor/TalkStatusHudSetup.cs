using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Puts the <see cref="TalkStatusHud"/> (whose turn it is, at the top of the view) in a scene with the AI patient.
    /// The HUD makes its own icons and word in Awake; this only adds the canvas and the references, the overlay
    /// materials of the emotion HUD (<see cref="EmotionHudSetup"/>) and two built-in sprites.
    /// </summary>
    internal static class TalkStatusHudSetup
    {
        private const float PixelSize = 0.001f; // 1 unit = 1 mm, like the emotion HUD

        internal static TalkStatusHud AddToScene(Transform parent, PrototypeFlow flow, AiNpc npc, VoiceActivityTalk voice, Camera camera)
        {
            var root = new GameObject("Talk Status HUD", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * PixelSize;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 11; // above the emotion HUD (10)
            root.AddComponent<CanvasScaler>();
            var hud = root.AddComponent<TalkStatusHud>();

            var serialized = new SerializedObject(hud);
            serialized.FindProperty("_flow").objectReferenceValue = flow;
            serialized.FindProperty("_npc").objectReferenceValue = npc;
            serialized.FindProperty("_voice").objectReferenceValue = voice;
            serialized.FindProperty("_camera").objectReferenceValue = camera.transform;
            serialized.FindProperty("_imageMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.ImageMaterialPath);
            serialized.FindProperty("_textMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.TextMaterialPath);
            serialized.FindProperty("_circle").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            serialized.FindProperty("_rounded").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }
    }
}
