using System;
using System.IO;
using System.Linq;
using ProCommVR.Emotions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor
{
    /// <summary>
    /// better-fire: renders the fires of Anger in room 1A of Prototype1 for review (needs graphics, no -nographics):
    /// from Patient X's eyes towards the fires and close to every fire, after 1.5 s of burning at full weight. Without the
    /// red colour filter of the patient view (that comes from the volume at runtime). The scene is not saved. Batchmode:
    ///   -executeMethod ProCommVR.Editor.FirePreview.RenderBefore   (before_*.jpg)
    ///   -executeMethod ProCommVR.Editor.FirePreview.RenderAfter    (after_*.jpg)
    /// </summary>
    public static class FirePreview
    {
        private const string Folder = "docs/Screenshots/better_fire";
        private const string LogPrefix = "[ProCommVR] Fire preview: ";

        public static void RenderBefore() => Render(Prototype1SceneBuilder.ScenePath, "before");

        public static void RenderAfter() => Render(Prototype1SceneBuilder.ScenePath, "after");

        public static void RenderLodCopy() => Render(Prototype1LodSceneBuilder.ScenePath, "lod");

        private static void Render(string scenePath, string prefix)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var anchors = Object.FindObjectsByType<EmotionEffectAnchor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var fires = anchors.Where(a => a.Kind == EmotionEffectKind.Fire).OrderBy(a => a.name).ToList();
            if (fires.Count == 0)
                throw new InvalidOperationException(LogPrefix + "no fires in " + scenePath);
            foreach (var anchor in anchors.Where(a => a.Emotion == Emotion.Anger))
                anchor.SetWeight(1f);
            foreach (var system in fires.SelectMany(f => f.Particles))
                system.Simulate(1.5f, true, true, false);

            var center = fires.Aggregate(Vector3.zero, (sum, f) => sum + f.transform.position) / fires.Count;
            Physics.SyncTransforms();

            var camera = new GameObject("Fire Preview Camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            camera.fieldOfView = 70f;
            // The room: standing (eyes at 1.6 m above the lowest fire) about 2.3 m from the middle of the fires.
            var floorY = fires.Min(f => f.transform.position.y);
            var overview = Viewpoint(center + Vector3.up * 0.15f, 2.3f, floorY + 1.6f - center.y, center);
            Shoot(camera, overview, center + Vector3.up * 0.15f, $"{prefix}_room");
            camera.fieldOfView = 50f;
            foreach (var fire in fires)
            {
                var target = fire.transform.position + Vector3.up * 0.14f;
                var spot = Viewpoint(target, 0.95f, 0.38f, center);
                Shoot(camera, spot, target, $"{prefix}_{fire.name.Replace(" (Anger)", "").Replace(' ', '_').ToLowerInvariant()}");
            }
            Object.DestroyImmediate(camera.gameObject);
            Debug.Log($"{LogPrefix}{fires.Count} fires of {scenePath} rendered into {Folder} ({prefix}_*.jpg)");
        }

        /// <summary>
        /// A free spot at this horizontal distance and height above the target with a clear line of sight to it: the
        /// first of 16 directions, starting with the one away from the middle of the fires (into the room).
        /// </summary>
        private static Vector3 Viewpoint(Vector3 target, float distance, float height, Vector3 middle)
        {
            var start = Vector3.ProjectOnPlane(target - middle, Vector3.up);
            var first = start.sqrMagnitude > 0.01f ? Mathf.Atan2(start.z, start.x) * Mathf.Rad2Deg : 0f;
            var fallback = target + Vector3.up * height + Vector3.back * distance;
            for (var scale = 1f; scale >= 0.55f; scale -= 0.15f)
            for (var i = 0; i < 16; i++)
            {
                var angle = (first + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 22.5f) * Mathf.Deg2Rad;
                var spot = target + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance * scale + Vector3.up * height;
                if (Physics.CheckSphere(spot, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                if (Physics.Linecast(spot, target, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                return spot;
            }
            Debug.LogWarning($"{LogPrefix}no free view of {target}, using a fixed one.");
            return fallback;
        }

        private static void Shoot(Camera camera, Vector3 position, Vector3 target, string name)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            const int width = 1100, height = 800;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), texture.EncodeToJPG(88));
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
        }
    }
}
