# Design

## Context

`UWardBuilder.LayOnBed` samples the `Laying` state on a copy, turns the body axis (feet to head) along the bed in the
horizontal plane and lifts the model until its lowest vertex is just above the mattress anchor. It never corrects the
pitch: when the clip's body is tilted (head lower than the feet), the head ends up inside the mattress, and the lowest
vertex rule lifts the whole body only by the heels. The bandage in `PatientPovSetup.EnsurePatientPrefab` is a Unity
cylinder from shin to foot, 0.115 m wide and centred on the bone line, so it does not follow the real leg mesh.

## Goals / Non-Goals

**Goals:** a correct lying pose measured from the model, a bandage that fits this model, both rebuilt by the existing
builders.

**Non-Goals:** a new character model, a new lying animation, dressing or blood decals elsewhere.

## Decisions

1. **Level the body, then rest the head on the pillow.** After the yaw turn, `LayOnBed` also rotates around the bed's
   side axis so that head and hips are at the same height (the clip's tilt removed), then lifts the body so the back of
   the head sits `PillowHeight` (inspector field on the case, default 0.08 m) above the mattress at the head end and the
   rest of the body above the mattress. *Alternative:* a hand-tuned offset per room. Rejected: breaks again when the
   model or bed changes.
2. **Bandage from the skin mesh.** Measure the shin's real radius on a baked copy of the `SkinnedMeshRenderer` (vertices
   weighted to `RightLowerLeg`, distance to the bone line, the 95th percentile), and build the bandage as a slightly
   tapered tube (a cylinder mesh scaled per end: knee side and ankle side) 1.15 times that radius, parented to the
   shin bone. *Alternative:* a skinned bandage on the mesh itself. Rejected: needs modelling work in Blender.
3. **Blood as a second material on a small patch.** A thin quad (or a second, slightly larger short tube segment) with an
   unlit dark red, semi transparent URP material on the front of the shin. No texture needed; colour and size are
   fields in `PatientPovSettings` (ScriptableObject, Liam).
4. **Rebuild path.** Delete `PatientX_Scenario1.prefab` so `EnsurePatientPrefab` makes it again, then rebuild the U-ward
   and Prototype1 with the existing menu items.

## Risks / Trade-offs

- [Levelling breaks the other lying patients (1B, 2A, 3A)] → the fix is in the shared `LayOnBed`; check every lying
  patient in the U-ward test scene, not only 1A.
- [The `Laying` clip moves the legs during play, the bandage drifts] → parented to the shin bone, so it follows the
  animation.
- [Blood too strong for some students] → a small, darkish stain; the team decides after seeing it.
