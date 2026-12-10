# Design

## Context

- Blender 4.5.17 LTS portable (installed 2026-12-08 without admin):
  `C:\Users\Reavu\AppData\Local\Programs\Blender\blender-4.5.17-windows-x64\blender.exe`. FBX and glTF import/export work
  headless.
- Liam's characters: 531 triangles, 329 vertices, armature `<Name>_Rig` with 25 `mixamorig:` bones, 15 face shape keys,
  six material slots (`_Bottom`, `_Top`, `_Skin`, `_Hair`, `_Shoes`, `_Face`). The same vertex count for every model
  suggests one base mesh; check before relying on it.
- `character-variations` (applied before this change) adds `CharacterVariation`, the catalog, the applier, the new nurse
  and the smoke test `RunCharacterVariations`. Read `HANDOFF.md` for what it really built.

## Goals / Non-Goals

**Goals:** a few useful shape variations for patients and staff, reproducible from scripts, in the same rig and budget;
checked in Play mode; honest about the look.

**Non-Goals:** new hairstyles modelled by hand, new garments, textures, new animations, editing Liam's files, plants.

## Decisions

1. **Shape keys instead of many meshes.** One generated FBX per base character carries `Body_Heavy`, `Body_Thin`,
   `Hair_Short`, `Hair_Full` next to Liam's face shape keys. Offsets are computed in the script from vertex normals and
   the bone weights (for example belly and chest by `Spine`/`Spine1` weight, upper arms and thighs by their bones,
   nothing on `Head` except hair faces for the hair keys, nothing on hands and feet). Alternative: separate meshes per
   body type; rejected because it multiplies files and prefabs.
2. **Short sleeves is a mesh variant**, because a face can only have one material: the top's faces whose dominant bone
   is a forearm or hand get the skin slot. Exported as `<Base>_ShortSleeves.fbx`.
3. **Bases:** `Patient_Male_Old` (Mr. X), `Patient_Male`, `Patient_Female`, `Patient_Female_Old`, `Nurse_Male_Scrubs`.
   Liam's FBX is copied to a temp folder first; Blender opens the copy. Export settings copied from what Liam's files
   use (check axis, scale and `Add Leaf Bones` off, so the armature matches); the generated FBX must import in Unity
   with the same bone names and Humanoid mapping as Liam's. Unity import settings: Humanoid, materials extracted to
   `Assets/_Project/Materials/Characters/Generated/` (URP Lit, flat colours like Liam's), the face texture reused.
4. **Data:** `CharacterVariation` gets a list of blend shape weights (name, 0 to 100). The applier sets them by name on
   every `SkinnedMeshRenderer` that has the shape; `Weight` above 1 maps to `Body_Heavy`, below 1 to `Body_Thin` when
   the model has them, else the x/z scale.
5. **Clipping check** `CharacterClipping` (editor test helper, `Assets/_Project/Editor/Testing/`): bakes every
   `SkinnedMeshRenderer` of a character (`BakeMesh`, world space) and counts vertices that are inside given obstacle
   volumes (colliders or renderer bounds) or below a support surface (floor, seat, mattress) by more than a tolerance
   (default 2 cm). It returns the worst depth and the object hit, for the log. `prototype1-asset-tests` reuses it.
6. **Test** `RunGeneratedCharacters` (no AI server, no scene of Liam's needed): builds a floor, a chair and a bed in
   code from the same models Liam's ward uses (his hospital bed and a Kenney chair), instantiates every generated
   variation, checks `Idle` standing (feet on the floor, nothing below it), then `Sitting` on the chair (hips above the
   seat, nothing inside the seat) for staff and patients, or `Laying` on the bed for patients (placed with a simple fit:
   body axis along the bed, lowest point on the mattress), with `CharacterClipping`. Screenshots of a lineup with
   graphics to `docs/Screenshots/assets_update/generated_*.png`.

## Risks / Trade-offs

- [Procedural offsets look lumpy on a 531-triangle mesh] -> small strengths (2 to 4 cm), checked on screenshots; what
  looks off is written in the report.
- [Different export settings break Humanoid mapping or scale] -> compare the generated FBX in Unity with Liam's (bone
  count, height, avatar valid) before anything else.
- [A generated model is not used anywhere] -> each one is used by at least one catalog variation; Patient X may use the
  `Patient_Male_Old` one if it looks better than Liam's look.
