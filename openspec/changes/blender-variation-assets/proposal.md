# Proposal

## Why

`character-variations` can only recolour, hide parts and scale. Real variety of age and body also needs other shapes:
shorter or fuller hair, short sleeves, a heavier or thinner body. Liam made his characters in Blender, so the same tool
can make these variations reproducibly from copies of his files, without touching them.

## What Changes

- Blender scripts in `Tools/Blender/` (run headless: `blender --background --python <script> -- <args>`) that open
  copies of Liam's character FBX files and export new files to `Assets/_Project/Art/Generated/Characters/`:
  - **body proportions** as blend shapes `Body_Heavy` and `Body_Thin` (offsets along the normals of the torso, belly and
    limbs, head and hands excluded); height stays a scale in Unity;
  - **hair variants** as blend shapes `Hair_Short` and `Hair_Full` on the hair faces; bald is a hair colour equal to the
    skin (data, no mesh);
  - **clothing variant** short sleeves: a copy of the mesh where the top's faces on the forearms use the skin slot.
  - Hair and clothing colours stay data in `CharacterVariation` (no Blender needed).
- Same skeleton as Liam's (25 `mixamorig:` bones, same names, same rest pose and scale), the existing 15 face shape keys
  kept, at most 3,000 triangles, Liam's six material slots, no textures above 1024.
- `CharacterVariation` gets blend shape weights; weight uses `Body_Heavy`/`Body_Thin` when the model has them, otherwise
  the x/z scale of `character-variations`.
- New variations in the catalog that use the generated models.
- A Play mode test: every generated variation loads, plays `Idle` and `Sitting` or `Laying`, and passes the clipping
  check (floor, chair, bed) that `prototype1-asset-tests` also uses.
- Honest screenshots of each generated variation and notes on what looks off.

## Capabilities

### New Capabilities
- `generated-character-assets`: how variation models are made in Blender from copies of Liam's characters, their limits
  (rig, triangles, textures) and how they are checked.

### Modified Capabilities
(none: `character-variations` is not archived yet; its applier is extended in this change.)

## Impact

- New files only: `Tools/Blender/*.py`, `Assets/_Project/Art/Generated/Characters/*`, variation assets, materials,
  a test. Liam's `Assets/Character/` is only read (files are copied to a temp folder before Blender opens them).
- No scene changes, except that Prototype1 may pick a generated variation for Patient X if it fits better (then
  rebuilt by `Prototype1SceneBuilder`).
- Plants are not made here: `joy-new-plants` uses the downloaded grass kit.
- If Blender fails, this change is skipped and noted; the other changes do not depend on it.
- No texts, scores or AI labels change.
