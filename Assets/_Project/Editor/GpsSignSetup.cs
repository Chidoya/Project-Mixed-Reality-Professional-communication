using System.Collections.Generic;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Hospital.AiTalk;
using ProCommVR.Navigation;
using ProCommVR.Pov;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ProCommVR.Editor
{
    /// <summary>
    /// The GPS sign at the top of the view (<see cref="GpsSign"/>, replaces the minimap on 2026-12-15): imports the model
    /// that Tools/Blender/gps_sign.py writes (Assets/_Project/Art/Generated/Navigation/GpsSign.fbx: Disc, Rim, Arrow),
    /// makes the two overlay materials (Materials/UI/GpsSign_Blue.mat, GpsSign_White.mat, shader ProCommVR/Mesh Overlay)
    /// and builds the sign in a scene. Called by <see cref="WardNavigationSetup.AddToScene"/>.
    /// </summary>
    internal static class GpsSignSetup
    {
        internal const string ModelPath = "Assets/_Project/Art/Generated/Navigation/GpsSign.fbx";
        internal const string BlueMaterialPath = "Assets/_Project/Materials/UI/GpsSign_Blue.mat";
        internal const string WhiteMaterialPath = "Assets/_Project/Materials/UI/GpsSign_White.mat";
        private const string ShaderName = "ProCommVR/Mesh Overlay";
        private const float PixelSize = 0.001f; // 1 unit = 1 mm, like the other HUDs
        private const int CanvasSortingOrder = 12; // above the talk status HUD (11) and the emotion HUD (10)

        private static readonly Color Blue = new Color32(31, 66, 159, 255); // sampled from Jalil's reference picture

        /// <summary>
        /// Adds the GPS sign under <paramref name="parent"/>: a world-space canvas (the panel and the target's name) with
        /// the 3D sign in it, and its references.
        /// </summary>
        internal static GpsSign AddToScene(Transform parent, WardNavigation navigation, Camera camera, PovController pov,
            ScreenFade fade, EndingCard endingCard, PrototypeFlow flow, AiNpc npc, TalkStatusHud status,
            ProCommVR.Session.SessionModeMenu modeMenu)
        {
            var root = new GameObject("GPS Sign", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * PixelSize;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CanvasSortingOrder;
            root.AddComponent<CanvasScaler>();
            root.AddComponent<CanvasGroup>();
            ((RectTransform)root.transform).sizeDelta = new Vector2(GpsSign.Width, GpsSign.Height);
            var (arrow, parts) = AddModel(root.transform);

            var sign = root.AddComponent<GpsSign>();
            var serialized = new SerializedObject(sign);
            serialized.FindProperty("_navigation").objectReferenceValue = navigation;
            serialized.FindProperty("_camera").objectReferenceValue = camera != null ? camera.transform : null;
            serialized.FindProperty("_pov").objectReferenceValue = pov;
            serialized.FindProperty("_fade").objectReferenceValue = fade;
            serialized.FindProperty("_endingCard").objectReferenceValue = endingCard;
            serialized.FindProperty("_flow").objectReferenceValue = flow;
            serialized.FindProperty("_npc").objectReferenceValue = npc;
            serialized.FindProperty("_statusHud").objectReferenceValue = status;
            serialized.FindProperty("_modeMenu").objectReferenceValue = modeMenu;
            serialized.FindProperty("_arrow").objectReferenceValue = arrow;
            var partsProperty = serialized.FindProperty("_parts");
            partsProperty.arraySize = parts.Count;
            for (var i = 0; i < parts.Count; i++)
                partsProperty.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            serialized.FindProperty("_imageMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.ImageMaterialPath);
            serialized.FindProperty("_textMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(EmotionHudSetup.TextMaterialPath);
            serialized.FindProperty("_rounded").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return sign;
        }

        /// <summary>
        /// The three parts of the model as plain mesh renderers in the panel (no prefab instance): the plate in blue, the
        /// rim and the arrow in white, the front towards the eye (the panel's -Z), <see cref="GpsSign.SignDiameter"/> across.
        /// </summary>
        private static (Transform arrow, List<Renderer> parts) AddModel(Transform panel)
        {
            ConfigureImporter();
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
            foreach (var name in new[] { "Disc", "Rim", "Arrow" })
            {
                if (!meshes.ContainsKey(name))
                    throw new System.InvalidOperationException(
                        $"[ProCommVR] GPS sign: no mesh '{name}' in {ModelPath}. Run Tools/Blender/gps_sign.py first (see Tools/Blender/README.md).");
            }
            var disc = meshes["Disc"].bounds;
            var arrowBounds = meshes["Arrow"].bounds;
            var across = Mathf.Max(disc.size.x, disc.size.y);
            if (disc.size.z > across * 0.2f)
                Debug.LogWarning($"[ProCommVR] GPS sign: the plate is not flat along z ({disc.size}): check the FBX axes.");
            // The arrow stands on the front of the plate: the side it is on is the front, and the front must face the eye.
            var frontIsPlusZ = arrowBounds.center.z > disc.center.z;

            var model = new GameObject("Sign (GpsSign.fbx)").transform;
            model.SetParent(panel, false);
            model.localPosition = GpsSign.SignCentre;
            model.localRotation = frontIsPlusZ ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            model.localScale = Vector3.one * (GpsSign.SignDiameter / across);

            var blue = EnsureMaterial(BlueMaterialPath, Blue, 4000);
            var white = EnsureMaterial(WhiteMaterialPath, Color.white, 4001);
            var parts = new List<Renderer>();
            Transform arrow = null;
            foreach (var (name, material) in new[] { ("Disc", blue), ("Rim", white), ("Arrow", white) })
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.layer = panel.gameObject.layer;
                part.transform.SetParent(model, false);
                part.GetComponent<MeshFilter>().sharedMesh = meshes[name];
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.allowOcclusionWhenDynamic = false;
                parts.Add(renderer);
                if (name == "Arrow")
                    arrow = part.transform;
            }
            Debug.Log($"[ProCommVR] GPS sign: model {across:0.###} m across in the FBX, scaled to {GpsSign.SignDiameter} mm; " +
                      $"front of the FBX towards {(frontIsPlusZ ? "+Z (turned 180 degrees)" : "-Z")}; " +
                      $"{meshes.Values.Sum(m => m.triangles.Length / 3)} triangles.");
            return (arrow, parts);
        }

        /// <summary>Only the meshes: no materials, animation, cameras or lights from the FBX.</summary>
        private static void ConfigureImporter()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
                throw new System.InvalidOperationException($"[ProCommVR] GPS sign: {ModelPath} is missing. Run Tools/Blender/gps_sign.py first.");
            var changed = false;
            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted))
                    return;
                apply(wanted);
                changed = true;
            }
            Set(importer.materialImportMode, ModelImporterMaterialImportMode.None, v => importer.materialImportMode = v);
            Set(importer.animationType, ModelImporterAnimationType.None, v => importer.animationType = v);
            Set(importer.importAnimation, false, v => importer.importAnimation = v);
            Set(importer.importCameras, false, v => importer.importCameras = v);
            Set(importer.importLights, false, v => importer.importLights = v);
            Set(importer.importBlendShapes, false, v => importer.importBlendShapes = v);
            Set(importer.importNormals, ModelImporterNormals.Import, v => importer.importNormals = v);
            Set(importer.isReadable, false, v => importer.isReadable = v);
            if (changed)
                importer.SaveAndReimport();
        }

        private static Material EnsureMaterial(string path, Color color, int queue)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                XRTestSceneBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                material = new Material(Shader.Find(ShaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(ShaderName);
            material.SetColor("_Color", color);
            material.SetFloat("_Alpha", 1f);
            material.SetFloat("_EdgeShade", 0.35f);
            material.renderQueue = queue; // plate first, then rim and arrow (ZTest Always: the order is the queue)
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
