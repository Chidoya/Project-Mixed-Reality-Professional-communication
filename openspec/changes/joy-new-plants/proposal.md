# Proposal

## Why

When Patient X feels Joy, three plants grow on the floor of room 1A in the patient view. They are Kenney's potted
plants: a furniture shop look, not the feeling of nature coming into the room. Jalil downloaded a nature kit with real
grass and wild plants (`birch-tree-nature-scene-game-ready-pbr-2k/`) to use instead.

## What Changes

- A Blender script extracts the eight unique foliage meshes (grass tufts and small wild plants, 40 to 471 triangles
  each, 0.2 to 0.6 m) from a copy of the downloaded scene, with one small texture atlas (base colour with alpha), into
  `Assets/_Project/Art/Generated/Plants/`. The download itself is not committed.
- Three plant clusters (a few foliage pieces together, about 0.5 to 1 m tall) replace the Kenney plants of Joy in
  Prototype1 room 1A, built by `Prototype1SceneBuilder` through `EmotionWorldSetup`.
- Same behaviour as now: they grow from nothing and sway, stand on the floor (no floating, not through furniture), the
  sunbeam stays the one extra light of Joy, particles at most 200, no realtime shadows.

## Capabilities

### New Capabilities
(none)

### Modified Capabilities
- `patient-view`: the plants of Joy in room 1A are wild plants and grass from the nature kit.

## Impact

- Scene `Assets/_Project/Scenes/Prototype1.unity` (rebuilt by `Prototype1SceneBuilder`, owner Jalil). Other scenes
  (`Scenario01_PatientRoom`, `ShiftHospital`, `PatientViewTest`) keep the Kenney plants: not in the scope of polishing
  Prototype1.
- New files: `Tools/Blender/plants_grasskit.py`, `Assets/_Project/Art/Generated/Plants/*`, prefabs and a material.
- Third-party: the nature kit download has no license file: author and license still to check (CREDITS.md entry marked
  "to check").
- No texts, scores or AI labels change.
