using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.AiTalk;
using ProCommVR.Emotions;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// joy-new-plants, no AI conversation needed (Joy is switched on directly on the effect anchors, the patient view
    /// controller is paused). Batchmode, without -quit (screenshots need graphics):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunJoyPlants [-smokeTestScreenshots &lt;dir&gt;]
    /// In the saved Prototype1: room 1A has three Joy plants and they are the wild plant clusters (JoyPlant_A/B/C, the
    /// GrassKit material, no Kenney model left); off they cost nothing; they grow from nothing to their built size and
    /// sway; the bottom of each stays within 2 cm of the floor while it sways; no vertex goes more than 2 cm into
    /// furniture, the bed, the patient or the walls (<see cref="CharacterClipping"/> against the room's obstacles); none
    /// stands in the player's spot or in front of the door; the Quest budget of Joy: at most one extra realtime light
    /// (the sunbeam), at most 200 particles per system, no shadows, at most 1,500 triangles per cluster.
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const float PlantFloorTolerance = 0.02f;

        [MenuItem("ProCommVR/Tests/Joy Plants (Prototype1 room 1A)")]
        public static void RunJoyPlants()
        {
            Launch("joy-plants", Prototype1SceneBuilder.ScenePath);
        }

        private static IEnumerator JoyPlantsTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _screenshotIndex = 39; // the pictures of this test start at 40
            var world = Object.FindAnyObjectByType<PatientWorldController>();
            var flow = Object.FindAnyObjectByType<PrototypeFlow>();
            Check(world != null && flow != null, "Prototype1 has the patient world controller and the flow");
            if (world == null || flow == null)
                yield break;
            var patientSpot = new SerializedObject(flow).FindProperty("_patientSpot").objectReferenceValue as Transform;
            yield return 1f;

            var joy = world.Anchors.Where(a => a.Emotion == Emotion.Joy).ToList();
            var plants = joy.Where(a => a.Kind == EmotionEffectKind.Plant).ToList();
            var sun = joy.FirstOrDefault(a => a.Kind == EmotionEffectKind.SunBeam);
            Check(plants.Count == 3 && sun != null, $"Joy in room 1A: three plants and the sunbeam ({plants.Count} plants, sun {(sun != null ? "yes" : "no")})");
            Check(plants.All(p => !p.IsOn) && (sun == null || !sun.IsOn), "before Joy the plants and the sunbeam are off (cost nothing)");

            // 1. They are the wild plant clusters, not the Kenney potted plants.
            var material = AssetDatabase.LoadAssetAtPath<Material>(JoyPlantsSetup.MaterialPath);
            var models = new Dictionary<EmotionEffectAnchor, GameObject>();
            var sources = new Dictionary<EmotionEffectAnchor, GameObject>();
            var clusterPrefabs = new[] { "A", "B", "C" }
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{JoyPlantsSetup.PrefabFolder}/JoyPlant_{n}.prefab")).Where(p => p != null).ToList();
            // In Play mode the scene objects lose their prefab link: match the pieces (names and meshes) with the prefabs.
            string Pieces(GameObject go) => string.Join("|", go.GetComponentsInChildren<MeshFilter>(true).Select(f => $"{f.name}:{f.sharedMesh?.name}"));
            foreach (var plant in plants)
            {
                var model = plant.Grow != null ? plant.Grow.Find("Plant Model")?.gameObject : null;
                var source = model != null ? clusterPrefabs.FirstOrDefault(p => Pieces(p) == Pieces(model)) : null;
                var sourcePath = source != null ? AssetDatabase.GetAssetPath(source) : "none";
                if (source != null)
                    sources[plant] = source;
                var renderers = model != null ? model.GetComponentsInChildren<MeshRenderer>(true) : new MeshRenderer[0];
                var meshPaths = model != null
                    ? model.GetComponentsInChildren<MeshFilter>(true).Select(f => AssetDatabase.GetAssetPath(f.sharedMesh)).Distinct().ToList()
                    : new List<string>();
                Check(model != null && sourcePath.StartsWith(JoyPlantsSetup.PrefabFolder + "/JoyPlant_"),
                    $"{plant.name} is a wild plant cluster ({sourcePath})");
                Check(renderers.Length >= 3 && renderers.All(r => r.sharedMaterial == material)
                      && meshPaths.Count == 1 && meshPaths[0] == JoyPlantsSetup.FbxPath,
                    $"{plant.name}: {renderers.Length} foliage pieces from {string.Join(", ", meshPaths)} with GrassKit.mat");
                if (model != null)
                {
                    models[plant] = model;
                    var (_, _, triangles) = JoyPlantsSetup.Measure(model);
                    Check(triangles <= JoyPlantsSetup.MaxTriangles, $"{plant.name}: {triangles} triangles (at most {JoyPlantsSetup.MaxTriangles})");
                }
            }
            var kenney = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(f => f.GetComponentInParent<EmotionEffectAnchor>(true) != null && f.sharedMesh != null
                            && AssetDatabase.GetAssetPath(f.sharedMesh).Contains("Kenney"))
                .Select(f => f.name).ToList();
            Check(kenney.Count == 0, $"no Kenney potted plant is left in the effects of Prototype1 ({string.Join(", ", kenney)})");
            Check(material != null && material.IsKeywordEnabled("_ALPHATEST_ON") && Mathf.Approximately(material.GetFloat("_Cull"), 0f)
                  && material.IsKeywordEnabled("_RECEIVE_SHADOWS_OFF") && material.shader.name == "Universal Render Pipeline/Lit",
                "GrassKit.mat: URP Lit, alpha clipping, both faces, no shadows received");

            // 2. Joy on (the controller paused, so it does not reset the anchors): the lights before and after.
            var lightsBefore = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled);
            world.enabled = false;
            foreach (var plant in plants)
                plant.SetWeight(0.5f);
            yield return 0.2f;
            foreach (var plant in plants)
            {
                var scale = plant.Grow.localScale.x;
                Check(plant.IsOn && scale > 0.1f && scale < 0.9f, $"{plant.name} grows: half the weight, scale {scale:0.00}");
            }
            foreach (var plant in plants)
                plant.SetWeight(1f);
            if (sun != null)
                sun.SetWeight(1f);
            yield return 0.5f;
            var lightsAfter = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled);
            Check(lightsAfter - lightsBefore <= 1, $"Joy adds at most one realtime light ({lightsBefore} before, {lightsAfter} with Joy)");
            Check(sun == null || (sun.Light != null && sun.Light.shadows == LightShadows.None), "the sunbeam casts no shadows");
            var systems = joy.SelectMany(a => a.Particles).ToList();
            Check(systems.All(p => p.main.maxParticles <= EmotionWorldSetup.MaxParticlesPerSystem),
                $"Joy particles: {systems.Count} systems, at most {EmotionWorldSetup.MaxParticlesPerSystem} each (max {systems.Select(p => p.main.maxParticles).DefaultIfEmpty(0).Max()})");
            var plantRenderers = plants.SelectMany(p => p.GetComponentsInChildren<Renderer>(true)).ToList();
            Check(plantRenderers.Count > 0 && plantRenderers.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && !r.receiveShadows),
                $"the plants cast and receive no shadows ({plantRenderers.Count} renderers)");
            CheckBudget(world);

            // 3. Full size, sway, on the floor, free of the room (sampled while they sway).
            var obstacles = RoomObstacles(plants, patientSpot);
            Log($"obstacles around the plants: {string.Join(", ", obstacles.Select(o => o.Name).Distinct())}");
            var lowest = plants.ToDictionary(p => p, p => float.PositiveInfinity);
            var highest = plants.ToDictionary(p => p, p => float.NegativeInfinity);
            var maxSway = plants.ToDictionary(p => p, p => 0f);
            var clipping = new Dictionary<EmotionEffectAnchor, ClipResult>();
            var floors = plants.ToDictionary(p => p, p => EmotionWorldSetup.OnFloor(p.transform.position + Vector3.up * 0.3f, 0.2f, 1f).y);
            for (var sample = 0; sample < 12; sample++)
            {
                yield return 0.15f;
                foreach (var plant in plants)
                {
                    if (!models.TryGetValue(plant, out var model))
                        continue;
                    var bounds = Scenario01SceneBuilder.TightBounds(model);
                    lowest[plant] = Mathf.Min(lowest[plant], bounds.min.y - floors[plant]);
                    highest[plant] = Mathf.Max(highest[plant], bounds.min.y - floors[plant]);
                    maxSway[plant] = Mathf.Max(maxSway[plant], Quaternion.Angle(plant.Grow.localRotation, Quaternion.identity));
                    var result = CharacterClipping.Check(model, obstacles, PlantFloorTolerance);
                    if (!clipping.TryGetValue(plant, out var worst) || result.WorstDepth > worst.WorstDepth)
                        clipping[plant] = result;
                }
            }
            foreach (var plant in plants)
            {
                if (!models.TryGetValue(plant, out var model) || !sources.TryGetValue(plant, out var source))
                    continue;
                var (radius, height, _) = JoyPlantsSetup.Measure(source);
                var grown = Scenario01SceneBuilder.TightBounds(model).size.y;
                Check(Mathf.Abs(plant.Grow.localScale.x - 1f) < 0.01f && Mathf.Abs(grown - height) < 0.05f,
                    $"{plant.name} grew to its full size (scale {plant.Grow.localScale.x:0.00}, {grown:0.00} m high, built {height:0.00} m)");
                Check(maxSway[plant] > 0.3f && maxSway[plant] < 3.5f, $"{plant.name} sways gently (up to {maxSway[plant]:0.0} degrees)");
                Check(lowest[plant] > -PlantFloorTolerance && highest[plant] < PlantFloorTolerance,
                    $"{plant.name} stands on the floor while it sways (bottom {lowest[plant] * 100f:0.0} to {highest[plant] * 100f:0.0} cm from the floor)");
                Check(clipping[plant].Passed, $"{plant.name} does not go into furniture, the bed or the walls: {clipping[plant].Summary()}");
                var toPlayer = Vector3.Distance(Flat(plant.transform.position), Flat(patientSpot.position));
                Check(toPlayer > 0.8f, $"{plant.name} is not in the player's spot ({toPlayer:0.00} m from it, footprint {radius:0.00} m)");
            }
            var door = GameObject.Find("Door_1A");
            if (door != null)
            {
                var doorCenter = CharacterClipping.RendererBounds(door).center;
                var nearest = plants.Min(p => Vector3.Distance(Flat(p.transform.position), Flat(doorCenter)));
                Check(nearest > 1.2f, $"no plant stands in front of the door of 1A (nearest {nearest:0.00} m)");
            }
            var distances = new List<float>();
            for (var i = 0; i < plants.Count; i++)
                for (var j = i + 1; j < plants.Count; j++)
                    distances.Add(Vector3.Distance(plants[i].transform.position, plants[j].transform.position));
            Check(distances.All(d => d >= 1.2f), $"the plants are spread over the room ({string.Join(", ", distances.Select(d => d.ToString("0.0")))} m apart)");

            var room = GameObject.Find("Room_1A");
            var bathroom = room != null ? room.transform.Find("Bathroom") : null;
            if (bathroom != null)
            {
                var bath = CharacterClipping.RendererBounds(bathroom.gameObject);
                var inside = plants.Where(p => bath.Contains(new Vector3(p.transform.position.x, bath.center.y, p.transform.position.z))).Select(p => p.name).ToList();
                Check(inside.Count == 0, $"no plant stands in the bathroom of 1A ({string.Join(", ", inside)})");
            }

            // The clipping check itself: the first plant moved onto the middle of the bed must fail.
            var bed = obstacles.FirstOrDefault(o => o.Name.StartsWith("Bed"));
            if (bed != null && models.TryGetValue(plants[0], out var probe))
            {
                var was = probe.transform.position;
                probe.transform.position = new Vector3(bed.Box.center.x, was.y, bed.Box.center.z);
                var moved = CharacterClipping.Check(probe, obstacles, PlantFloorTolerance);
                probe.transform.position = was;
                Check(!moved.Passed, $"the clipping check sees a plant in the bed ({moved.Summary()})");
            }

            // 4. A picture from behind the player's spot (at the foot of the bed) toward the window wall: the three clusters
            // and the sunbeam (without the colour grading of the patient view: the controller is paused).
            if (room != null)
            {
                var f = Flat(room.transform.forward).normalized;
                var r = Vector3.Cross(Vector3.up, f);
                var eye = Flat(patientSpot.position) - f * 0.6f - r * 0.3f + Vector3.up * (patientSpot.position.y + 1.75f);
                var target = Flat(patientSpot.position) + f * 1.8f + r * 0.3f + Vector3.up * (patientSpot.position.y + 0.3f);
                ObjectShot(eye, target, "prototype1-joy-plants");
            }
            CharacterClipping.Release();
            world.enabled = true;
        }

        /// <summary>
        /// What a plant must not go into: every renderer and collider that stands near the plants (furniture, the bed
        /// with the patient, walls, the bathroom), as boxes; floors and ceilings (wide and thin), the effects, the player
        /// rig and particles are left out. Box colliders keep their turn.
        /// </summary>
        private static List<ClipObstacle> RoomObstacles(List<EmotionEffectAnchor> plants, Transform patientSpot)
        {
            var area = new Bounds(plants[0].transform.position, Vector3.zero);
            foreach (var p in plants)
                area.Encapsulate(p.transform.position);
            area.Expand(new Vector3(2f, 4f, 2f));
            var rig = Object.FindAnyObjectByType<XROrigin>();
            bool Skip(Component c, Bounds b) =>
                c.GetComponentInParent<EmotionEffectAnchor>(true) != null || (rig != null && c.transform.IsChildOf(rig.transform))
                || !b.Intersects(area) || b.size.y < 0.08f || (b.size.y < 0.3f && b.size.x > 2f && b.size.z > 2f);
            var list = new List<ClipObstacle>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer || Skip(renderer, renderer.bounds))
                    continue;
                list.Add(ClipObstacle.Solid($"{renderer.name} (renderer)", renderer.bounds));
            }
            foreach (var collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                // Box colliders only: a mesh collider's bounds can cover the whole room (its geometry is in the renderers).
                if (!(collider is BoxCollider) || !collider.enabled || collider.isTrigger || Skip(collider, collider.bounds))
                    continue;
                list.Add(ClipObstacle.FromCollider(collider));
            }
            return list;
        }
    }
}
