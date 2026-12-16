using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProCommVR.AiTalk;
using ProCommVR.Characters;
using ProCommVR.Hospital.AiTalk;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProCommVR.Editor.Testing
{
    /// <summary>
    /// character-variations, no AI server needed. Batchmode, without -quit (screenshots need graphics):
    ///   -executeMethod ProCommVR.Editor.Testing.PlayModeSmokeTest.RunCharacterVariations [-smokeTestScreenshots &lt;dir&gt;]
    /// <list type="number">
    /// <item>Edit mode, the saved Prototype1 scene: task 1 names MrX_51, Patient X wears it (with his bandage, his back on
    /// the mattress), the lobby staff wear their variations with the feet on the floor, the female ones are the new
    /// nurse and no two are the same.</item>
    /// <item>Play mode, XRTest: the new nurse prefab (Humanoid, Liam's controller, budget); every catalog variation on a
    /// fresh instance of its base model: colours, parts, height, weight, at most 3k triangles, Idle and Sitting or
    /// Laying (the head moves, no T-pose), the hips scale survives the Animator, the nurse's gloves and hair follow
    /// her bones, Liam's materials unchanged, applying again and restoring, a lying patient keeps his contact point,
    /// and no garbage per frame.</item>
    /// </list>
    /// </summary>
    public static partial class PlayModeSmokeTest
    {
        private const string VariationsPrototypeKey = "ProCommVR.SmokeTest.CharacterVariations.Prototype1";
        private const string VariationsTestScene = "Assets/_Project/Scenes/XRTest.unity";
        private const int TriangleBudget = 3000;
        private const int LodNearTriangleBudget = 18000; // LOD0 of the LOD nurses, shown up to about 3 m

        [MenuItem("ProCommVR/Tests/Character Variations")]
        public static void RunCharacterVariations()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            _screenshotIndex = 10; // the Prototype1 pictures are 11 and up; the Play mode part (after the reload) starts at 01
            SessionState.SetString(VariationsPrototypeKey, CheckPrototype1Characters());
            Launch("character-variations", VariationsTestScene);
        }

        // ---- Edit mode: the saved Prototype1 scene ------------------------------------------------------------------

        /// <summary>Checks the built Prototype1 scene; returns lines "1|what" (passed) or "0|what" (failed).</summary>
        private static string CheckPrototype1Characters()
        {
            var lines = new List<string>();
            void Add(bool ok, string what) => lines.Add((ok ? "1|" : "0|") + what.Replace('\n', ' '));
            try
            {
                EditorSceneManager.OpenScene(Prototype1SceneBuilder.ScenePath, OpenSceneMode.Single);
                var catalog = CharacterVariationsSetup.LoadCatalog();

                // Task 1 and Patient X.
                var shift = Object.FindAnyObjectByType<AiShift>(FindObjectsInactive.Include);
                var wanted = shift != null && shift.TaskCount > 0 ? shift.Task(0).PatientVariation : null;
                Add(wanted != null && wanted.Id == Prototype1CharacterSetup.PatientVariationId && wanted.AllowedInRoom1A,
                    $"Prototype1: task 1 names its patient's look ({(wanted != null ? wanted.Id : "none")}, allowed in 1A)");
                var npc = Object.FindAnyObjectByType<AiNpc>(FindObjectsInactive.Include);
                var patient = npc != null ? npc.gameObject : null;
                var applied = patient != null ? patient.GetComponent<AppliedCharacterVariation>() : null;
                Add(applied != null && wanted != null && applied.VariationId == wanted.Id,
                    $"Prototype1: Patient X ({(patient != null ? patient.name : "missing")}) wears {(applied != null ? applied.VariationId : "no variation")}");
                if (patient == null || applied == null || wanted == null)
                    return string.Join("\n", lines);
                var source = PrefabUtility.GetCorrespondingObjectFromSource(patient);
                Add(source != null && source == wanted.BasePrefab, $"Prototype1: Patient X is still Liam's {(source != null ? source.name : "?")}");
                var bandage = patient.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Bandage"));
                Add(bandage != null && bandage.gameObject.activeInHierarchy, "Prototype1: Patient X still has his bandage");
                Add(source != null && source.GetComponent<AppliedCharacterVariation>() == null && source.transform.localScale == Vector3.one,
                    "Prototype1: Liam's PatientX_Scenario1 prefab is unchanged (no variation, scale 1)");
                var expectedScale = applied.BaseScale * wanted.HeightScale;
                Add((patient.transform.localScale - expectedScale).magnitude < 0.001f,
                    $"Prototype1: Patient X height {patient.transform.localScale.x:0.000} (variation {wanted.HeightScale:0.00})");

                var room = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(t => t.name == "Room_1A" && t.Find("Anchor_Laying") != null);
                if (room != null)
                {
                    var mattress = room.Find("Anchor_Laying").position;
                    var contact = CharacterVariationEditorTools.SampledPoint(source, patient.transform, applied.BaseScale, "Laying", 0f,
                        wanted, CharacterVariationApplier.LyingContactPivot);
                    var above = contact.y - mattress.y;
                    var hips = CharacterVariationEditorTools.SampledPoint(source, patient.transform, applied.BaseScale, "Laying", 0f,
                        wanted, CharacterVariationApplier.HipsPivot);
                    var offCenter = Vector3.ProjectOnPlane(hips - mattress, Vector3.up).magnitude;
                    Add(above > -0.002f && above < 0.03f && offCenter < 0.6f,
                        $"Prototype1: Patient X lies on the mattress (lowest point {above * 1000f:0} mm above it, hips {offCenter:0.00} m from its middle)");
                    LyingShot(patient, hips, "prototype1-patient-x-mrx51");
                }
                else
                    Add(false, "Prototype1: Room_1A with Anchor_Laying found");

                // The lobby staff: since 2026-12-16 the LOD nurses (Prototype1LodSceneBuilder) over the variations of
                // Prototype1CharacterSetup.
                var doctor = GameObject.Find("Lobby_Doctor_Male");
                var floor = doctor != null ? FeetOf(doctor, null) : 0f;
                var lobby = new List<(GameObject Go, CharacterVariation Variation)>();
                foreach (var (oldName, id) in Prototype1LodSceneBuilder.LobbyStaff)
                {
                    var variation = catalog != null ? catalog.Find(id) : null;
                    var go = Object.FindObjectsByType<AppliedCharacterVariation>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Where(a => a.VariationId == id && a.name.StartsWith("Lobby_")).Select(a => a.gameObject).FirstOrDefault();
                    Add(go != null && variation != null, $"Prototype1 lobby: {oldName} wears {id} ({(go != null ? go.name : "not found")})");
                    if (go == null || variation == null)
                        continue;
                    var prefab = PrefabUtility.GetCorrespondingObjectFromSource(go);
                    Add(prefab == variation.BasePrefab, $"Prototype1 lobby: {go.name} is {(prefab != null ? prefab.name : "?")} (base {variation.BasePrefab.name})");
                    var feet = FeetOf(go, variation);
                    Add(Mathf.Abs(feet - floor) < 0.03f, $"Prototype1 lobby: {go.name} stands on the floor (feet {(feet - floor) * 1000f:0} mm from Liam's doctor's)");
                    lobby.Add((go, variation));
                }
                var nurses = lobby.Where(s => s.Variation.Id.StartsWith(NurseLodVariantsSetup.VariationPrefix, System.StringComparison.Ordinal)).ToList();
                Add(nurses.Count >= 3 && nurses.Select(s => s.Variation.Id).Distinct().Count() == nurses.Count,
                    $"Prototype1 lobby: {nurses.Count} staff are LOD nurses, all different ({string.Join(", ", nurses.Select(s => s.Variation.Id))})");
                Add(lobby.Select(s => s.Variation.Id).Distinct().Count() == lobby.Count, "Prototype1 lobby: no two staff members wear the same variation");
                foreach (var gone in new[] { "Lobby_Surgeon_Female", "Lobby_Nurse_Female_Scrubs", "Lobby_Nurse_Female_White" })
                    Add(GameObject.Find(gone) == null, $"Prototype1 lobby: Liam's {gone} was replaced");
                // From the front, turned to the side that keeps the other characters furthest from the line of sight
                // (the colleague she talks to stands right in front of her).
                var others = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Select(a => a.transform.position).ToList();
                foreach (var (go, _) in nurses)
                {
                    var t = go.transform;
                    float Clearance(Vector3 d) => others.Where(o => (o - t.position).sqrMagnitude > 0.01f && (o - t.position).sqrMagnitude < 9f)
                        .Select(o => Vector3.ProjectOnPlane(o - t.position, Vector3.up))
                        .Select(o => Vector3.Dot(o, d) <= 0f ? 9f : Vector3.Cross(d, o).magnitude).DefaultIfEmpty(9f).Min();
                    var direction = new[] { 0f, 30f, -30f, 50f, -50f }.Select(a => Quaternion.Euler(0f, a, 0f) * Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized)
                        .OrderByDescending(d => Mathf.Min(Clearance(d), 0.8f)).First();
                    ObjectShot(t.position + direction * 1.7f + Vector3.up * 1.6f, t.position + Vector3.up * 1.0f, $"prototype1-lobby-{go.name}");
                }
            }
            catch (Exception exception)
            {
                Add(false, $"Prototype1 check threw {exception.GetType().Name}: {exception.Message}");
            }
            return string.Join("\n", lines);
        }

        /// <summary>The lowest point of a standing character in its own pose (sampled on a copy, with the variation).</summary>
        private static float FeetOf(GameObject character, CharacterVariation variation)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(character);
            var (state, offset) = CharacterVariationEditorTools.PoseOf(character);
            var applied = character.GetComponent<AppliedCharacterVariation>();
            var scale = applied != null && applied.VariationId != null ? applied.BaseScale : character.transform.localScale;
            return CharacterVariationEditorTools.SampledPoint(source, character.transform, scale, state, offset, variation,
                CharacterVariationEditorTools.LowestPoint).y;
        }

        /// <summary>A picture of a lying patient from the side with the most room (walls have colliders).</summary>
        private static void LyingShot(GameObject patient, Vector3 hips, string name)
        {
            var animator = patient.GetComponent<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var along = head != null ? Vector3.ProjectOnPlane(head.position - hips, Vector3.up).normalized : patient.transform.forward;
            if (along.sqrMagnitude < 0.01f)
                along = patient.transform.forward;
            var side = Vector3.Cross(Vector3.up, along).normalized;
            Physics.SyncTransforms();
            float Free(Vector3 direction) => Physics.Raycast(hips + Vector3.up * 0.6f, direction, out var hit, 4f) ? hit.distance : 4f;
            var toward = Free(side) >= Free(-side) ? side : -side;
            var distance = Mathf.Min(1.9f, Free(toward) - 0.2f);
            ObjectShot(hips + toward * distance - along * 0.5f + Vector3.up * 1.1f, hips + along * 0.2f + Vector3.up * 0.15f, name);
        }

        // ---- Play mode: every variation on a fresh instance ---------------------------------------------------------

        private sealed class VariationProbe
        {
            public CharacterVariation Variation;
            public GameObject Go;
            public Animator Animator;
            public Transform Head, Hips, LeftHand, RightHand, LeftArm;
            public Vector3 HeadIdle;
            public float FeetBefore;
            public Vector3 ExpectedHipsScale;
        }

        private static IEnumerator CharacterVariationsTest()
        {
            _screenshotFolder = ReadArgument("-smokeTestScreenshots");
            foreach (var line in SessionState.GetString(VariationsPrototypeKey, "0|Prototype1 was not checked").Split('\n'))
                Check(line.StartsWith("1|"), line.Length > 2 ? line.Substring(2) : line);
            SessionState.EraseString(VariationsPrototypeKey);

            var catalog = CharacterVariationsSetup.LoadCatalog();
            Check(catalog != null && catalog.Variations.Count >= 11 && catalog.Variations.All(v => v != null && v.BasePrefab != null),
                $"the catalog lists the variations, each with a base model ({(catalog != null ? catalog.Variations.Count : 0)})");
            if (catalog == null)
                yield break;
            Check(catalog.Variations.Select(v => v.Id).Distinct().Count() == catalog.Variations.Count, "variation ids are unique");
            Check(catalog.AllowedInRoom1A().Count >= 3 && catalog.AllowedInRoom1A().All(v => v.Category == CharacterCategory.Patient),
                $"room 1A: {string.Join(", ", catalog.AllowedInRoom1A().Select(v => v.Id))}");
            Check(typeof(AppliedCharacterVariation).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .All(m => m.Name != "Update" && m.Name != "LateUpdate" && m.Name != "FixedUpdate"),
                "AppliedCharacterVariation has no Update, LateUpdate or FixedUpdate (nothing runs per frame)");

            // The new nurse prefab.
            var nurse = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterVariationsSetup.NursePrefabPath);
            var nurseAnimator = nurse != null ? nurse.GetComponent<Animator>() : null;
            Check(nurseAnimator != null && nurseAnimator.avatar != null && nurseAnimator.avatar.isHuman && nurseAnimator.avatar.isValid,
                "the new nurse has a valid Humanoid avatar");
            var liamController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterVariationsSetup.NurseControllerPath);
            Check(nurseAnimator != null && nurseAnimator.runtimeAnimatorController == liamController && !nurseAnimator.applyRootMotion,
                "the new nurse uses Liam's Animator Controller, no root motion");
            if (nurse != null)
            {
                Check(nurse.transform.localScale == Vector3.one, "the nurse's root scale is 1");
                var renderers = nurse.GetComponentsInChildren<Renderer>(true);
                Check(renderers.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), "the nurse casts no shadows");
                Check(Triangles(nurse, true) <= TriangleBudget, $"the nurse, every part on: {Triangles(nurse, true)} triangles");
                var parts = new[] { "Body", "Hair", "Top", "Bottom", "Shoes", "Hat", "Mask", "Gloves" };
                var names = nurse.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
                Check(parts.All(names.Contains), $"the nurse's parts are separate objects ({string.Join(", ", parts.Where(names.Contains))})");
                var textures = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.HasProperty("_BaseMap"))
                    .Select(m => m.GetTexture("_BaseMap")).Where(t => t != null).Distinct().ToList();
                Check(textures.Count > 0 && textures.All(t => t.width <= 1024 && t.height <= 1024),
                    $"the nurse's textures are at most 1024 px ({string.Join(", ", textures.Select(t => $"{t.name} {t.width}"))})");
            }

            // Liam's materials as they are now: applying must never change them.
            var liamColors = catalog.Variations.Select(v => v.BasePrefab).Distinct()
                .SelectMany(p => p.GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.HasProperty("_BaseColor")).Distinct().ToDictionary(m => m, m => m.GetColor("_BaseColor"));

            // A light and a row of fresh instances, facing the camera of the rig.
            var root = new GameObject("Character Variations Test");
            var lightObject = new GameObject("Test Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(40f, 20f, 0f); // from behind the camera, on their faces
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            var start = new Vector3(-30f, 0f, 30f);
            var probes = new List<VariationProbe>();
            for (var i = 0; i < catalog.Variations.Count; i++)
            {
                var variation = catalog.Variations[i];
                var go = Object.Instantiate(variation.BasePrefab, start + Vector3.right * (i * 0.9f), Quaternion.Euler(0f, 180f, 0f), root.transform);
                go.name = $"Test_{variation.Id}";
                var animator = go.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // nobody looks at them during the test
                probes.Add(new VariationProbe
                {
                    Variation = variation,
                    Go = go,
                    Animator = animator,
                    Head = animator.GetBoneTransform(HumanBodyBones.Head),
                    Hips = animator.GetBoneTransform(HumanBodyBones.Hips),
                    LeftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand),
                    RightHand = animator.GetBoneTransform(HumanBodyBones.RightHand),
                    LeftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                });
            }
            foreach (var p in probes)
                p.Animator.Play("Idle", 0, 0f);
            yield return 0.6f;
            foreach (var p in probes)
                p.FeetBefore = CharacterVariationApplier.LowestPoint(p.Go) - p.Go.transform.position.y;

            // Baseline: the same characters animating, before any variation.
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var idle = new List<long>();
            for (var frame = 0; frame < 120; frame++)
            {
                if (gc.Valid && gc.LastValue >= 0)
                    idle.Add(gc.LastValue);
                yield return null;
            }

            // Apply every variation.
            foreach (var p in probes)
            {
                var v = p.Variation;
                var baseScale = p.Go.transform.localScale;
                var hipsBase = p.Hips != null ? p.Hips.localScale : Vector3.one;
                var applied = CharacterVariationApplier.Apply(p.Go, v);
                Check(applied != null && applied.VariationId == v.Id && applied.Variation == v, $"{v.Id}: applied and recorded on the instance");

                foreach (var color in v.Colors)
                {
                    var materials = p.Go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                        .Where(m => m != null && string.Equals(CharacterVariationApplier.SlotOf(m), color.Slot, StringComparison.OrdinalIgnoreCase)).ToList();
                    Check(materials.Count > 0 && materials.All(m => ColorClose(m.GetColor("_BaseColor"), color.Color)),
                        $"{v.Id}: slot {color.Slot} has its colour ({materials.Count} material(s))");
                }
                foreach (var part in v.HiddenParts)
                {
                    var found = p.Go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == part);
                    Check(found != null && !found.gameObject.activeSelf, $"{v.Id}: part {part} is off");
                }
                Check((p.Go.transform.localScale - baseScale * v.HeightScale).magnitude < 0.0001f, $"{v.Id}: height x{v.HeightScale:0.00}");
                if (p.Hips != null && applied != null && applied.UsesBodyShapes)
                {
                    // A generated model (blender-variation-assets): the weight is a body blend shape, the hips stay.
                    p.ExpectedHipsScale = hipsBase;
                    CharacterVariationApplier.BodyShapeWeights(v.Weight, out var heavy, out var thin);
                    var heavyNow = ShapeWeight(p.Go, CharacterVariationApplier.BodyHeavyShape);
                    var thinNow = ShapeWeight(p.Go, CharacterVariationApplier.BodyThinShape);
                    Check((p.Hips.localScale - hipsBase).magnitude < 0.0001f && Mathf.Abs(heavyNow - heavy) < 0.01f && Mathf.Abs(thinNow - thin) < 0.01f,
                        $"{v.Id}: weight x{v.Weight:0.00} as body blend shapes (Body_Heavy {heavyNow:0}, Body_Thin {thinNow:0}), hips not scaled");
                }
                else if (p.Hips != null && applied != null)
                {
                    var factor = new Vector3(v.Weight, v.Weight, v.Weight);
                    var along = Mathf.Abs(p.Hips.localScale.x - hipsBase.x) < 0.0001f ? 0 : Mathf.Abs(p.Hips.localScale.y - hipsBase.y) < 0.0001f ? 1 : 2;
                    if (Mathf.Approximately(v.Weight, 1f))
                        along = 1;
                    factor[along] = 1f;
                    p.ExpectedHipsScale = Vector3.Scale(hipsBase, factor);
                    Check((p.Hips.localScale - p.ExpectedHipsScale).magnitude < 0.0001f,
                        $"{v.Id}: weight x{v.Weight:0.00} on the hips across the spine (hips scale {p.Hips.localScale})");
                }
                foreach (var shape in v.BlendShapes)
                    Check(Mathf.Abs(ShapeWeight(p.Go, shape.Shape) - shape.Weight) < 0.01f, $"{v.Id}: blend shape {shape.Shape} at {shape.Weight:0}");
                var group = p.Go.GetComponent<LODGroup>();
                if (group != null)
                {
                    // A LOD nurse (nurse-lod-variants): the far LOD keeps the budget, the near one its own.
                    var lods = group.GetLODs();
                    int LodTriangles(LOD lod) => lod.renderers.OfType<SkinnedMeshRenderer>().Where(r => r.sharedMesh != null).Sum(r => r.sharedMesh.triangles.Length / 3);
                    var near = LodTriangles(lods[0]);
                    var far = LodTriangles(lods[lods.Length - 1]);
                    Check(lods.Length == 3 && near <= LodNearTriangleBudget && far <= TriangleBudget,
                        $"{v.Id}: {lods.Length} LODs, {near} triangles near (at most {LodNearTriangleBudget}), {far} far (at most {TriangleBudget})");
                }
                else
                {
                    var triangles = Triangles(p.Go, false);
                    Check(triangles <= TriangleBudget, $"{v.Id}: {triangles} triangles shown (at most {TriangleBudget})");
                }
            }

            // Animated with the variations: no garbage per frame compared to the baseline.
            var during = new List<long>();
            for (var frame = 0; frame < 120; frame++)
            {
                if (gc.Valid && gc.LastValue >= 0)
                    during.Add(gc.LastValue);
                yield return null;
            }
            long Median(List<long> list) => list.Count == 0 ? -1 : list.OrderBy(x => x).ElementAt(list.Count / 2);
            Log($"GC allocated per frame: before the variations median {Median(idle)} B ({idle.Count} frames), with them {Median(during)} B ({during.Count} frames).");
            Check(Median(during) <= Math.Max(0, Median(idle)) + 512, "the variations add no garbage per frame (median within 512 B of the baseline)");

            // Idle: feet on the floor, arms down (no T-pose), the hips scale survived the Animator.
            yield return 0.5f;
            foreach (var p in probes)
            {
                var v = p.Variation;
                p.HeadIdle = p.Head.position;
                var feet = CharacterVariationApplier.LowestPoint(p.Go) - p.Go.transform.position.y;
                Check(Mathf.Abs(feet - p.FeetBefore) < 0.015f && Mathf.Abs(feet) < 0.04f,
                    $"{v.Id}: Idle, feet on the floor ({feet * 1000f:0} mm from the root, {p.FeetBefore * 1000f:0} mm before the variation)");
                Check(p.LeftHand.position.y < p.LeftArm.position.y - 0.25f, $"{v.Id}: Idle, the arms hang down (not the T-pose)");
                if (p.Hips != null)
                    Check((p.Hips.localScale - p.ExpectedHipsScale).magnitude < 0.0001f, $"{v.Id}: the hips scale survives the Animator");
            }
            var headHeight = probes.Where(p => p.Variation.BasePrefab == nurse).Select(p => p.Head.position.y / p.Go.transform.localScale.y).DefaultIfEmpty(0f).Average();
            Check(headHeight > 1.45f && headHeight < 1.75f, $"the new nurse's head is at a standing height ({headHeight:0.00} m at scale 1)");

            // The gloves and the hair of the nurse follow her bones.
            foreach (var p in probes.Where(p => p.Variation.BasePrefab == nurse))
            {
                var gloves = p.Go.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name == "Gloves");
                if (gloves != null)
                {
                    var (left, right) = HandHalves(gloves, p);
                    Check(left < 0.12f && right < 0.12f, $"{p.Variation.Id}: Idle, the gloves are on the hands ({left:0.00} m, {right:0.00} m)");
                }
                var hair = p.Go.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name == "Hair");
                if (hair != null)
                {
                    var distance = Vector3.Distance(BakedCenter(hair), p.Head.position);
                    Check(distance < 0.2f, $"{p.Variation.Id}: Idle, the hair is on the head ({distance:0.00} m)");
                }
            }
            NurseRowShot(probes, nurse, "variations-nurses");
            ObjectShot(probes.First(p => p.Variation.BasePrefab == nurse).Go.transform.position + new Vector3(0f, 1.6f, -0.9f),
                probes.First(p => p.Variation.BasePrefab == nurse).Head.position, "variations-nurse-close");

            // Talking (the nurses): the body moves, the gloves stay on the hands.
            foreach (var p in probes.Where(p => p.Variation.BasePrefab == nurse))
                p.Animator.Play("Talking", 0, 0f);
            yield return 0.4f;
            var talkStart = probes.Where(p => p.Variation.BasePrefab == nurse).ToDictionary(p => p, p => (p.Head.position, p.RightHand.position));
            yield return 1.2f;
            foreach (var p in talkStart.Keys)
            {
                var moved = Mathf.Max(Vector3.Distance(talkStart[p].Item1, p.Head.position), Vector3.Distance(talkStart[p].Item2, p.RightHand.position));
                Check(moved > 0.005f && p.LeftHand.position.y < p.LeftArm.position.y - 0.1f,
                    $"{p.Variation.Id}: Talking moves the body ({moved * 1000f:0} mm) and no arm stays in the T-pose");
                var gloves = p.Go.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name == "Gloves");
                if (gloves != null)
                {
                    var (left, right) = HandHalves(gloves, p);
                    Check(left < 0.12f && right < 0.12f, $"{p.Variation.Id}: Talking, the gloves stay on the hands ({left:0.00} m, {right:0.00} m)");
                }
            }

            // Sitting or Laying: the head goes down.
            foreach (var p in probes)
                p.Animator.Play(p.Variation.Allows(CharacterPoses.Sitting) ? "Sitting" : "Laying", 0, 0f);
            yield return 0.8f;
            foreach (var p in probes)
            {
                var pose = p.Variation.Allows(CharacterPoses.Sitting) ? "Sitting" : "Laying";
                var drop = p.HeadIdle.y - p.Head.position.y;
                Check(drop > 0.2f, $"{p.Variation.Id}: {pose} moves the head bone down {drop:0.00} m");
                if (p.Hips != null)
                    Check((p.Hips.localScale - p.ExpectedHipsScale).magnitude < 0.0001f, $"{p.Variation.Id}: {pose}, the hips scale stays");
            }
            ObjectShot(start + new Vector3(4.5f, 2.4f, -4.2f), start + new Vector3(4.5f, 0.4f, 0f), "variations-sitting");

            // A lying patient: applying a taller and a heavier look keeps the point he rests on.
            var patients = probes.Where(p => p.Variation.Id.StartsWith("MrX_51")).ToList();
            foreach (var p in patients)
                p.Animator.Play("Laying", 0, 0f);
            yield return 0.8f;
            foreach (var p in patients)
            {
                var other = p.Variation.Id == "MrX_51_Taller" ? catalog.Find("MrX_51_Heavier") : catalog.Find("MrX_51_Taller");
                var before = CharacterVariationApplier.LyingContactPivot(p.Go);
                CharacterVariationApplier.ApplyAroundPivot(p.Go, other, CharacterVariationApplier.LyingContactPivot);
                var after = CharacterVariationApplier.LyingContactPivot(p.Go);
                Check(Vector3.Distance(before, after) < 0.005f,
                    $"{p.Variation.Id} -> {other.Id} while lying: the contact point stays ({Vector3.Distance(before, after) * 1000f:0.0} mm)");
                CharacterVariationApplier.ApplyAroundPivot(p.Go, p.Variation, CharacterVariationApplier.LyingContactPivot);
            }
            yield return 0.3f;
            var mrX = patients.FirstOrDefault(p => p.Variation.Id == "MrX_51");
            if (mrX != null)
                ObjectShot(mrX.Hips.position + new Vector3(0f, 1.6f, -1.7f), mrX.Hips.position, "variations-mrx-lying");

            // Applying again starts from the base look; Restore gives the base look back.
            var capGreen = probes.FirstOrDefault(p => p.Variation.Id == "Nurse_Cap_Green");
            var capMask = catalog.Find("Nurse_CapMask_Blue");
            if (capGreen != null && capMask != null)
            {
                bool Active(string part) => capGreen.Go.GetComponentsInChildren<Transform>(true).First(t => t.name == part).gameObject.activeSelf;
                CharacterVariationApplier.Apply(capGreen.Go, capMask);
                Check(Active("Mask") && Active("Gloves") && !Active("Hands") && !Active("Hair"),
                    "applying Nurse_CapMask_Blue over Nurse_Cap_Green: mask and gloves back on, hands and hair off");
                CharacterVariationApplier.Restore(capGreen.Go);
                var nurseMaterials = nurse.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToList();
                Check(new[] { "Body", "Hands", "Hair", "Top", "Bottom", "Shoes", "Hat", "Mask", "Gloves" }.All(Active)
                      && capGreen.Go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).SequenceEqual(nurseMaterials)
                      && capGreen.Go.transform.localScale == Vector3.one,
                    "Restore: every part on, the nurse's own materials and scale");
                CharacterVariationApplier.Apply(capGreen.Go, capGreen.Variation);
            }

            // Liam's (and the nurse's) materials did not change.
            var changed = liamColors.Where(pair => pair.Key.GetColor("_BaseColor") != pair.Value).Select(pair => pair.Key.name).ToList();
            Check(changed.Count == 0, $"the base models' materials are unchanged ({liamColors.Count} checked{(changed.Count > 0 ? ", changed: " + string.Join(", ", changed) : "")})");

            foreach (var p in probes)
                p.Animator.Play("Idle", 0, 0f);
            yield return 0.6f;
            NurseRowShot(probes, null, "variations-all");
            Object.Destroy(root);
        }

        private static void NurseRowShot(List<VariationProbe> probes, GameObject onlyBase, string name)
        {
            var shown = probes.Where(p => onlyBase == null || p.Variation.BasePrefab == onlyBase).ToList();
            if (shown.Count == 0)
                return;
            var center = shown.Aggregate(Vector3.zero, (sum, p) => sum + p.Go.transform.position) / shown.Count;
            var width = shown.Max(p => p.Go.transform.position.x) - shown.Min(p => p.Go.transform.position.x) + 0.9f;
            var distance = Mathf.Max(2.2f, width * 0.95f);
            ObjectShot(center + new Vector3(0f, 1.3f, -distance), center + Vector3.up * 0.95f, name);
        }

        private static int Triangles(GameObject go, bool includeInactive) =>
            go.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive).Where(r => r.sharedMesh != null).Sum(r => r.sharedMesh.triangles.Length / 3) +
            go.GetComponentsInChildren<MeshFilter>(includeInactive).Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);

        /// <summary>The weight (0 to 100) of a blend shape on the first skinned mesh that has it, or -1.</summary>
        private static float ShapeWeight(GameObject go, string shape)
        {
            foreach (var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var index = skin.sharedMesh != null ? skin.sharedMesh.GetBlendShapeIndex(shape) : -1;
                if (index >= 0)
                    return skin.GetBlendShapeWeight(index);
            }
            return -1f;
        }

        private static bool ColorClose(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        private static Vector3 BakedCenter(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            var sum = Vector3.zero;
            var vertices = mesh.vertices;
            foreach (var v in vertices)
                sum += matrix.MultiplyPoint3x4(v);
            Object.DestroyImmediate(mesh);
            return vertices.Length > 0 ? sum / vertices.Length : skin.transform.position;
        }

        /// <summary>The distance from the centre of each half of the gloves (left/right of the body) to that hand bone.</summary>
        private static (float Left, float Right) HandHalves(SkinnedMeshRenderer gloves, VariationProbe p)
        {
            var mesh = new Mesh();
            gloves.BakeMesh(mesh, true);
            var matrix = Matrix4x4.TRS(gloves.transform.position, gloves.transform.rotation, Vector3.one);
            Vector3 leftSum = Vector3.zero, rightSum = Vector3.zero;
            int leftCount = 0, rightCount = 0;
            foreach (var v in mesh.vertices)
            {
                var world = matrix.MultiplyPoint3x4(v);
                if (Vector3.Distance(world, p.LeftHand.position) < Vector3.Distance(world, p.RightHand.position))
                {
                    leftSum += world;
                    leftCount++;
                }
                else
                {
                    rightSum += world;
                    rightCount++;
                }
            }
            Object.DestroyImmediate(mesh);
            var left = leftCount > 0 ? Vector3.Distance(leftSum / leftCount, p.LeftHand.position) : 99f;
            var right = rightCount > 0 ? Vector3.Distance(rightSum / rightCount, p.RightHand.position) : 99f;
            return (left, right);
        }
    }
}
