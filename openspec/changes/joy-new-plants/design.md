# Design

## Context

- Download (project root, untracked): `birch-tree-nature-scene-game-ready-pbr-2k/source/SM_Scattter.fbx` (19 MB, 899
  objects) and `textures/`. Measured with Blender 4.5.17: 4 ground tiles (`M_Ground`, 307 triangles, 10 x 10 m: not
  needed) and 8 foliage meshes instanced many times, parents `FoliageInstancedStaticMeshComponent_0` to `_7`:

  | Parent | Instances | Triangles | Size (m) |
  | --- | --- | --- | --- |
  | `_0` | 225 | 54 | 0.18 x 0.22 x 0.24 |
  | `_1` | 236 | 90 | 0.30 x 0.34 x 0.25 |
  | `_2` | 16 | 200 | 0.30 x 0.36 x 0.29 |
  | `_3` | 18 | 264 | 0.18 x 0.21 x 0.21 |
  | `_4.001` | 19 | 471 | 0.41 x 0.39 x 0.13 |
  | `_5` | 231 | 180 | 0.35 x 0.60 x 0.31 |
  | `_6` | 15 | 116 | 0.19 x 0.25 x 0.12 |
  | `_7` | 135 | 40 | 0.35 x 0.45 x 0.03 |

  All foliage uses `M_Grasskit` (textures `M_Grasskit_BaseColor.png`, `_Opacity.png`, `_Normal.png`, `_AO.png`,
  `_Roughness.png`, 2K). Birch bark and leaf materials exist in the file but no tree mesh. The scene was made in Unreal
  (Blender reads it in meters; check the size in Unity).
- `EmotionWorldSetup.AddPlant(parent, name, position, model, height, yaw)` loads a Kenney FBX, scales it to a height,
  puts its bottom on `position`, switches shadows off and sets the anchor's `_grow` (grow from nothing, small sway in
  `EmotionEffectAnchor`). `Prototype1SceneBuilder.BuildEffects` picks three free floor points (`PickFree`, `IsFree` with
  a 0.3 m radius, `OnFloor`) and calls it with `pottedPlant`, `plantSmall3`, `plantSmall2`.
- `RunPrototype1` checks that the Joy plants grow and stand on the floor (bottom within 6 cm of the floor);
  `RunEmotionWorld` checks the budget in `Scenario01_PatientRoom` (not touched here).

## Goals / Non-Goals

**Goals:** nature in room 1A at Joy, in the budget, reproducible.

**Non-Goals:** plants in other scenes, trees, a ground cover over the whole floor, new behaviour (only grow and sway).

## Decisions

1. **Extraction in Blender** (`Tools/Blender/plants_grasskit.py <download dir> <output dir>`): import a copy, keep one
   object per foliage parent (the first instance), clear its transform so the pivot is at the base centre, apply scale,
   export `Assets/_Project/Art/Generated/Plants/GrassKit.fbx` with 8 named meshes (`Foliage_0` ... `Foliage_7`). The
   texture: one RGBA PNG of 1024 x 1024 (base colour, opacity in alpha) written by the script (Blender image API or
   Python), no normal, AO or roughness maps.
2. **Material:** URP Lit, alpha clipping (cutoff about 0.4), render face both, receive shadows off, smoothness low,
   `Assets/_Project/Materials/Plants/GrassKit.mat`. No transparency sorting cost (cutout).
3. **Clusters as prefabs** `Assets/_Project/Prefabs/Plants/JoyPlant_A/B/C.prefab`, made by an editor setup from the
   FBX: each 3 to 6 foliage pieces around the centre, the tallest (`_5`, scaled up to about 0.8 to 1.0 m) in the middle,
   rotations varied, footprint radius at most 0.35 m, total at most 1,500 triangles per cluster.
4. **`AddPlant` gets an overload that takes a prefab** (keeps the Kenney path for the other scenes): same grow and sway,
   shadows off, bottom on the floor. `BuildEffects` in Prototype1 uses the three clusters and the cluster's real
   footprint radius in `IsFree`, so no cluster stands in furniture, in the player's spot or against the door.
5. **Budget unchanged:** no new light (the sunbeam stays the one extra light), no new particles, no realtime shadows;
   checked in the test.

## Risks / Trade-offs

- [Alpha-tested foliage looks noisy in VR at a distance] -> MSAA on Quest helps; clusters are near the player (1 to 3 m).
- [The kit's scale is wrong in Unity (centimetres)] -> the editor setup measures the bounds and scales to the target
  height, like `ScaleToHeight`.
- [Texture combine fails in Blender] -> fall back to Python with the bundled `numpy` in Blender, or use base colour and
  opacity as two textures (URP Lit cannot use a separate alpha texture: then put alpha in the base colour with an editor
  script in Unity).
