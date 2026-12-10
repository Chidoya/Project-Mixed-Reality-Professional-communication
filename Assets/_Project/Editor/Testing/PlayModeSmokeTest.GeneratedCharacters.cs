using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProCommVR.Characters;
using ProCommVR.Hospital;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// blender-variation-assets, no AI server needed. Batchmode, without -quit (screenshots need graphics):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunGeneratedCharacters [-smokeTestScreenshots &lt;dir&gt;]
    /// <list type="number">
    /// <item>The catalog: every generated model is used, with a heavier and a thinner patient, short hair, bald, full
    /// hair and short sleeves; none is allowed as Mr. X in room 1A.</item>
    /// <item>Every generated prefab: Liam's avatar (valid Humanoid) and controller, 18 blend shapes (his 14 face shapes
    /// and Body_Heavy, Body_Thin, Hair_Short, Hair_Full), his face components, at most 3,000 triangles.</item>
    /// <item>Play mode, XRTest, Liam's single patient room (his bed and chair) on a floor: every generated variation
    /// plays Idle standing (feet on the floor, nothing below it), then Sitting on the chair (staff and patients) and
    /// Laying on the bed (patients, fitted with Liam's LyingPoseFit), each checked with <see cref="CharacterClipping"/>
    /// (floor, seat, mattress, the solid parts of chair and bed, 2 cm). In Laying and Sitting every bone matches Liam's
    /// base model with the same animation.</item>
    /// </list>
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const string GeneratedRoomPrefab = "Assets/Hospital/Prefabs/UWard/PatientRoom_Single.prefab";
        private const float HipsAboveSeat = 0.12f; // as Liam's UWardBuilder.SitOnChair
        private const float SeatBackOffset = 0.05f;

        [MenuItem("ProCommVR/Tests/Generated Characters")]
        public static void RunGeneratedCharacters()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _screenshotIndex = 19; // the pictures of this test start at 20
            Launch("generated-characters", VariationsTestScene);
        }

        private static IEnumerator GeneratedCharactersTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _screenshotIndex = 19;
            var catalog = CharacterVariationsSetup.LoadCatalog();
            Check(catalog != null, "the catalog loads");
            if (catalog == null)
                yield break;
            bool IsGenerated(CharacterVariation v) =>
                v.BasePrefab != null && AssetDatabase.GetAssetPath(v.BasePrefab).StartsWith(GeneratedCharactersSetup.PrefabFolder + "/");
            var generated = catalog.Variations.Where(IsGenerated).ToList();
            float Shape(CharacterVariation v, string name) => v.BlendShapes.Where(s => s.Shape == name).Select(s => s.Weight).DefaultIfEmpty(0f).Max();

            // 1. The catalog.
            var models = GeneratedCharactersSetup.Models.Select(m => m.Model).ToList();
            var unused = models.Where(m => generated.All(v => v.BasePrefab.name != m)).ToList();
            Check(unused.Count == 0, $"every generated model is used by a variation ({generated.Count} variations{(unused.Count > 0 ? ", unused: " + string.Join(", ", unused) : "")})");
            Check(generated.Any(v => v.Category == CharacterCategory.Patient && v.Weight > 1.05f), "a heavier generated patient");
            Check(generated.Any(v => v.Category == CharacterCategory.Patient && v.Weight < 0.95f), "a thinner generated patient");
            Check(generated.Any(v => Shape(v, CharacterVariationApplier.HairShortShape) > 50f), "a generated variation with short hair");
            Check(generated.Any(v => v.Id.Contains("Bald") && Shape(v, CharacterVariationApplier.HairShortShape) >= 99f), "a bald generated variation");
            Check(generated.Any(v => Shape(v, CharacterVariationApplier.HairFullShape) > 50f), "a generated variation with fuller hair");
            Check(generated.Any(v => v.BasePrefab.name.EndsWith("_ShortSleeves")), "a generated variation with short sleeves");
            Check(generated.All(v => !v.AllowedInRoom1A), "no generated variation is Mr. X in room 1A (he keeps Liam's look with the bandage)");

            // 2. The prefabs.
            foreach (var (model, baseName) in GeneratedCharactersSetup.Models)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedCharactersSetup.PrefabPath(model));
                var liam = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedCharactersSetup.LiamPrefab(baseName));
                if (prefab == null || liam == null)
                {
                    Check(false, $"{model}: prefab and Liam's {baseName} found");
                    continue;
                }
                var animator = prefab.GetComponent<Animator>();
                var liamAnimator = liam.GetComponent<Animator>();
                Check(animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid && animator.avatar == liamAnimator.avatar
                      && animator.runtimeAnimatorController == liamAnimator.runtimeAnimatorController,
                    $"{model}: Liam's Humanoid avatar and Animator Controller");
                var skin = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0);
                var mesh = skin != null ? skin.sharedMesh : null;
                Check(mesh != null && AssetDatabase.GetAssetPath(mesh).StartsWith(GeneratedCharactersSetup.ModelFolder) && mesh.blendShapeCount == 18
                      && new[] { "Body_Heavy", "Body_Thin", "Hair_Short", "Hair_Full" }.All(n => mesh.GetBlendShapeIndex(n) >= 0),
                    $"{model}: the generated mesh with 18 blend shapes ({(mesh != null ? mesh.blendShapeCount : 0)})");
                Check(mesh != null && skin.bones.Length == 25 && skin.bones.All(b => b != null && b.IsChildOf(prefab.transform)),
                    $"{model}: skinned to the prefab's own 25 bones");
                Check(prefab.GetComponent<ProCommVR.Hospital.Face.FaceController>() != null && prefab.GetComponent<ProCommVR.Hospital.Face.HeadLookAt>() != null,
                    $"{model}: Liam's face components (FaceController, HeadLookAt)");
                Check(Triangles(prefab, true) <= TriangleBudget, $"{model}: {Triangles(prefab, true)} triangles");
                var sameMaterials = skin != null && liam.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials.SequenceEqual(skin.sharedMaterials);
                Check(sameMaterials, $"{model}: Liam's materials of {baseName}");
            }

            // 3. Play mode: a floor, Liam's room with his bed and chair, a light.
            var root = new GameObject("Generated Characters Test");
            var origin = new Vector3(60f, 0f, 60f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Test Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.position = origin;
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
            var lightObject = new GameObject("Test Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedRoomPrefab);
            var room = roomPrefab != null ? Object.Instantiate(roomPrefab, origin, Quaternion.identity, root.transform).transform : null;
            var chair = room != null ? room.Find("Furniture/Chair") : null;
            var bed = room != null ? room.Find("Furniture/Bed") : null;
            var seatAnchor = room != null ? room.Find("Anchor_Sitting") : null;
            var mattressAnchor = room != null ? room.Find("Anchor_Laying") : null;
            Check(chair != null && bed != null && seatAnchor != null && mattressAnchor != null, "Liam's patient room with bed, chair and anchors");
            if (chair == null || bed == null || seatAnchor == null || mattressAnchor == null)
            {
                Object.Destroy(root);
                yield break;
            }
            Physics.SyncTransforms();
            var floorY = origin.y;
            var seatY = seatAnchor.position.y;
            var mattressY = mattressAnchor.position.y;
            var chairBounds = CharacterClipping.RendererBounds(chair.gameObject);
            var bedBounds = CharacterClipping.RendererBounds(bed.gameObject);
            var seatFootprint = new Bounds(chairBounds.center, new Vector3(chairBounds.size.x, 1f, chairBounds.size.z));
            var sittingObstacles = new List<ClipObstacle>
            {
                ClipObstacle.Floor(floorY),
                ClipObstacle.Support("chair seat", seatY, seatFootprint, 0.06f),
            };
            sittingObstacles.AddRange(ClipObstacle.PartsAbove(chair.gameObject, seatY + 0.03f, "chair"));
            var layingObstacles = new List<ClipObstacle>
            {
                ClipObstacle.Floor(floorY),
                ClipObstacle.Support("mattress", mattressY, new Bounds(bedBounds.center, new Vector3(bedBounds.size.x, 1f, bedBounds.size.z)), 0.15f),
            };
            layingObstacles.AddRange(ClipObstacle.PartsAbove(bed.gameObject, mattressY + 0.03f, "bed"));
            Log($"Obstacles: seat {seatY:0.000} m, mattress {mattressY:0.000} m, {sittingObstacles.Count - 2} chair part(s), {layingObstacles.Count - 2} bed part(s).");

            // Idle standing, in a row in front of the room.
            var standing = new List<(CharacterVariation Variation, GameObject Go, Animator Animator)>();
            for (var i = 0; i < generated.Count; i++)
            {
                var v = generated[i];
                var go = Object.Instantiate(v.BasePrefab, origin + new Vector3(-3.2f + i * 0.85f, 0f, -3.5f), Quaternion.Euler(0f, 180f, 0f), root.transform);
                go.name = $"Gen_{v.Id}";
                CharacterVariationApplier.Apply(go, v);
                var animator = go.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Play("Idle", 0, 0.25f);
                standing.Add((v, go, animator));
            }
            yield return 0.5f;
            foreach (var (v, go, animator) in standing)
            {
                animator.speed = 0f;
                var applied = go.GetComponent<AppliedCharacterVariation>();
                Check(applied != null && applied.UsesBodyShapes, $"{v.Id}: the weight uses the body blend shapes");
                if (v.Weight > 1.01f)
                    Check(ShapeWeight(go, CharacterVariationApplier.BodyHeavyShape) > 1f && Mathf.Approximately(ShapeWeight(go, CharacterVariationApplier.BodyThinShape), 0f),
                        $"{v.Id}: weight {v.Weight:0.00} = Body_Heavy {ShapeWeight(go, CharacterVariationApplier.BodyHeavyShape):0}");
                else if (v.Weight < 0.99f)
                    Check(ShapeWeight(go, CharacterVariationApplier.BodyThinShape) > 1f && Mathf.Approximately(ShapeWeight(go, CharacterVariationApplier.BodyHeavyShape), 0f),
                        $"{v.Id}: weight {v.Weight:0.00} = Body_Thin {ShapeWeight(go, CharacterVariationApplier.BodyThinShape):0}");
            }
            yield return null;
            foreach (var (v, go, animator) in standing)
            {
                var feet = CharacterVariationApplier.LowestPoint(go) - floorY;
                var clip = CharacterClipping.Check(go, new[] { ClipObstacle.Floor(floorY) });
                Check(clip.Passed && feet < 0.04f, $"{v.Id}: Idle standing, feet {feet * 1000f:0} mm above the floor, {clip.Summary()}");
            }
            var rowCenter = origin + new Vector3(-3.2f + (generated.Count - 1) * 0.85f / 2f, 0f, -3.5f);
            ObjectShot(rowCenter + new Vector3(0f, 1.35f, -Mathf.Max(3f, generated.Count * 0.8f)), rowCenter + Vector3.up * 0.95f, "generated_lineup");
            ObjectShot(rowCenter + new Vector3(-1.2f, 1.6f, -2.2f), rowCenter + new Vector3(-1.2f, 1.45f, 0f), "generated_lineup_heads_left");
            ObjectShot(rowCenter + new Vector3(1.6f, 1.6f, -2.2f), rowCenter + new Vector3(1.6f, 1.45f, 0f), "generated_lineup_heads_right");
            foreach (var entry in standing)
                Object.Destroy(entry.Go);

            // Sitting (everyone) and Laying (patients), one at a time in the room, next to Liam's base model in the same pose.
            var selfTested = new HashSet<string>();
            foreach (var v in generated)
            {
                var poses = new List<string>();
                if (v.Allows(CharacterPoses.Sitting))
                    poses.Add("Sitting");
                if (v.Allows(CharacterPoses.Lying))
                    poses.Add("Laying");
                if (poses.Count == 0)
                    Check(false, $"{v.Id}: allows Sitting or Laying");
                var baseName = GeneratedCharactersSetup.Models.First(m => m.Model == v.BasePrefab.name).Base;
                var liamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedCharactersSetup.LiamPrefab(baseName));
                foreach (var pose in poses)
                {
                    var go = Object.Instantiate(v.BasePrefab, origin, Quaternion.identity, root.transform);
                    go.name = $"Gen_{v.Id}_{pose}";
                    CharacterVariationApplier.Apply(go, v);
                    var liam = Object.Instantiate(liamPrefab, origin + Vector3.right * 20f, Quaternion.identity, root.transform);
                    var animator = go.GetComponent<Animator>();
                    var liamAnimator = liam.GetComponent<Animator>();
                    foreach (var a in new[] { animator, liamAnimator })
                    {
                        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        a.speed = 1f;
                        a.Play(pose, 0, 0.3f);
                    }
                    yield return null;
                    yield return null;
                    animator.speed = 0f;
                    liamAnimator.speed = 0f;
                    animator.Play(pose, 0, 0.3f);
                    liamAnimator.Play(pose, 0, 0.3f);
                    yield return null;
                    yield return null;

                    // The pose matches Liam's model (same avatar and clip): every bone in the root's space.
                    var worst = 0f;
                    var worstBone = "";
                    for (var b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++)
                    {
                        var mine = animator.GetBoneTransform(b);
                        var his = liamAnimator.GetBoneTransform(b);
                        if (mine == null || his == null)
                            continue;
                        var d = Vector3.Distance(go.transform.InverseTransformPoint(mine.position), liam.transform.InverseTransformPoint(his.position));
                        if (d > worst)
                        {
                            worst = d;
                            worstBone = b.ToString();
                        }
                    }
                    Check(worst < 0.002f, $"{v.Id}: {pose}, the pose matches Liam's {baseName} (worst bone {worstBone} {worst * 1000f:0.0} mm)");
                    Object.Destroy(liam);

                    List<ClipObstacle> obstacles;
                    if (pose == "Sitting")
                    {
                        var forward = Vector3.ProjectOnPlane(seatAnchor.forward, Vector3.up).normalized;
                        go.transform.SetPositionAndRotation(new Vector3(chairBounds.center.x, floorY, chairBounds.center.z), Quaternion.LookRotation(forward));
                        var hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                        var target = new Vector3(chairBounds.center.x, seatY + HipsAboveSeat, chairBounds.center.z) - forward * SeatBackOffset;
                        go.transform.position += target - hips;
                        var below = floorY - CharacterVariationApplier.LowestPoint(go);
                        if (below > 0f)
                            go.transform.position += Vector3.up * below;
                        obstacles = sittingObstacles;
                        var hipsNow = animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
                        Check(hipsNow > seatY, $"{v.Id}: Sitting, the hips {(hipsNow - seatY) * 100f:0} cm above the seat");
                    }
                    else
                    {
                        go.transform.SetPositionAndRotation(new Vector3(mattressAnchor.position.x, floorY, mattressAnchor.position.z), room.rotation);
                        var report = LyingPoseFit.Fit(go, room.forward, mattressAnchor.position);
                        Log($"{v.Id}: Laying, {report}");
                        obstacles = layingObstacles;
                    }
                    var result = CharacterClipping.Check(go, obstacles);
                    Check(result.Passed, $"{v.Id}: {pose}, {result.Summary()}");
                    if (!selfTested.Contains(pose))
                    {
                        // The check itself: 6 cm lower must fail on the seat or the mattress.
                        selfTested.Add(pose);
                        go.transform.position -= Vector3.up * 0.06f;
                        var sunk = CharacterClipping.Check(go, obstacles);
                        var expected = pose == "Sitting" ? "chair seat" : "mattress";
                        Check(!sunk.Passed && sunk.PerObstacle[expected].Count > 0,
                            $"the clipping check catches {v.Id} 6 cm lower in {pose}: {sunk.Summary()}");
                        go.transform.position += Vector3.up * 0.06f;
                    }
                    yield return null;
                    var hipsPoint = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                    if (pose == "Sitting")
                    {
                        var front = Vector3.ProjectOnPlane(seatAnchor.forward, Vector3.up).normalized;
                        var side = Vector3.Cross(Vector3.up, front);
                        if (Vector3.Dot(side, bedBounds.center - hipsPoint) > 0f)
                            side = -side; // from the side away from the bed
                        ObjectShot(hipsPoint + front * 0.9f + side * 1.3f + Vector3.up * 0.6f, hipsPoint + Vector3.up * 0.2f, $"generated_{v.Id}_sitting");
                    }
                    else
                    {
                        var side = Vector3.Cross(Vector3.up, room.forward);
                        var toward = Vector3.Dot(side, origin - bedBounds.center) > 0f ? side : -side;
                        ObjectShot(hipsPoint + toward * 1.6f + Vector3.up * 1.1f, hipsPoint + Vector3.up * 0.1f, $"generated_{v.Id}_laying");
                    }
                    Object.Destroy(go);
                    yield return null;
                }
            }
            CharacterClipping.Release();
            Object.Destroy(root);
        }
    }
}
