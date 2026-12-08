# Design

## Context

Measured on 2026-12-08 with Blender 4.5.17 (portable, `C:\Users\Reavu\AppData\Local\Programs\Blender\blender-4.5.17-windows-x64\blender.exe`):

- **Liam's characters** (`Assets/Character/<Name>/<Name>.fbx` and `.prefab`, 18 of them, spec `characters`): made by
  Liam in Blender, one skinned mesh each of 531 triangles and 329 vertices (probably one shared base mesh), armature
  `<Name>_Rig` with 25 bones `mixamorig:Hips` ... `mixamorig:RightToe_End` (no fingers), 15 shape keys (face), six
  material slots `<Name>_Bottom`, `_Top`, `_Skin`, `_Hair`, `_Shoes`, `_Face` (flat URP Lit colours, the face uses a
  `FacePalette` texture). Shared Animator states `Idle`, `Talking`, `Sitting`, `Laying`, `Sad`, `Angry`, `Crying` with
  Humanoid retargeting of the clips in `Assets/Character/Animations/`. Existing staff: `Nurse_Female_Scrubs`,
  `Nurse_Female_White`, `Nurse_Male_Scrubs`, `Nurse_Male_White`, `Surgeon_Female`, `Surgeon_Male`, `Doctor_*`, `Porter`.
- **New nurse** `nurse-surgical-rigged/source/Nurse_Woman_FBX.fbx` (project root, untracked) with `textures/`: a woman in
  surgical scrubs with cap, mask and gloves, T-pose, 1.72 m. 10 meshes, 35,512 triangles: Body 18,306, Hair 5,600,
  Gloves 2,168, Bottoms 1,984, Shoes 1,984, Tops 1,612, Eyes 1,520, Hats 1,306, Masks 926, Eyelashes 106. Textures
  diffuse, normal, specular, gloss (and opacity for body, glove, hair) at 2048 (body), 1024 and 512.
  The file has 10 `Skin` deformers and 132 `Cluster`s, but the skeleton nodes are FBX `Null` nodes (not `LimbNode`),
  named like Mixamo without prefix (`Hips`, `Spine`, `Spine1`, `Spine2`, `Neck`, `Head`, `HeadTop_End`,
  `LeftShoulder`, `LeftArm`, `LeftForeArm`, `LeftHand`, `LeftHandIndex1..4`, ..., `LeftUpLeg`, `LeftLeg`, `LeftFoot`,
  ...) under `Biped` under `Nurse Woman1 Blue Mental Ray`. Blender's importer turns them into Empties and drops the
  weights (no vertex groups). No license file in the download.
- `PlayerAvatarSetup` (`SourceCharacterPath` = Liam's `Nurse_Female_Scrubs`) makes the prefab variant
  `Assets/_Project/Prefabs/Player/PlayerAvatar_Nurse.prefab` and puts it in the rig variant. `PlayerAvatar` hides the
  own head by scaling the `Head` bone to 0 (the hair is in the same mesh). `ReputationAura` and the white figure
  (`AvatarWhite.mat` on every material slot in the patient view) work on any renderer set. Liam's `PerceivedNurse`
  (PatientPov) also shows the nurse: check what it reads. `RunPlayerAvatar` requires at most 3k triangles.
- Prototype1's staff come from Liam's U-ward builder (`UWardBuilder.Characters`, `StaffSpot`s in the lobby:
  `Nurse_Female_White`, `Surgeon_Male`, `Surgeon_Female`, `Doctor_Male`, `Nurse_Female_Scrubs`, `Doctor_Female`,
  `Nurse_Male_White`). Room 1A gets Liam's `PatientX_Scenario1` (variant of `Patient_Male_Old` with the fitted bandage)
  through `LiamPrototype1Setup.AddToScene`, lying straight (his `LayOnBed`), and Liam's bedside action can sit him up.
- The shift of Prototype1 has one task, data in the inspector of `AiShift` (`AiShiftTask`).

## Goals / Non-Goals

**Goals:** one data model for how a character looks; the new nurse in the budget with Liam's animations; the player
avatar, the female staff and Patient X use it; Liam's files untouched.

**Non-Goals:** new animations, face blend shapes for the new nurse, hair or clothing meshes made in Blender (that is
`blender-variation-assets`), the horror nurse, characters in `ShiftHospital` or Liam's own scenes.

## Decisions

1. **Rig from the file's own weights.** `Tools/Blender/nurse_surgical.py` (run with
   `blender --background --factory-startup --python Tools/Blender/nurse_surgical.py -- <download dir> <output dir>`)
   imports the FBX, reads the `Deformer`/`Cluster` nodes with Blender's bundled parser (`io_scene_fbx.parse_fbx`:
   `Indexes`, `Weights`, the linked `Null` model per cluster and the `Geometry` per skin) and makes vertex groups. FBX
   control-point indices are Blender vertex indices for imported meshes; verify on one mesh by vertex count. It builds
   an armature with Liam's 25 bone names and parent chain (`mixamorig:` prefix) with heads at the world positions of the
   matching Empties and tails toward the child; weights of bones that do not exist in Liam's rig (fingers,
   `HeadTop_End` handled as `mixamorig:HeadTop_End` if present in Liam's list, `*_End`, `Biped`) are added to their
   nearest kept ancestor. Fallback if the clusters cannot be read: `ARMATURE_AUTO` (bone heat) per mesh part. Alternative
   rejected: using Unity's importer on the raw FBX: no way to reduce 35k triangles to 3k without a new package.
2. **Budget:** at most 3,000 triangles in total. Eyes and eyelashes are removed (the mask and cap make them barely
   visible; tiny eyes as a dark material on the body are enough). Decimate (collapse, keep UVs and weights) with a
   budget per part, about Body 1,500, Hair 350, Tops 250, Bottoms 250, Hat 150, Mask 120, Gloves 160, Shoes 160.
   Normalize weights, limit to 4 influences. Textures: only the diffuse map (plus alpha for hair), downsized to at most
   1024 (body) and 512 (other parts), written next to the FBX; no 4K, no normal maps.
3. **Parts stay separate objects** (`Body`, `Hair`, `Top`, `Bottom`, `Shoes`, `Hat`, `Mask`, `Gloves`) so a variation
   can switch cap, mask and gloves off. Hair, cap and mask are weighted to `Head`/`Neck` only, so scaling `Head` to 0
   hides them from the player's own view.
4. **Export** `Assets/_Project/Art/Generated/Characters/NurseSurgical/NurseSurgical.fbx` with the same axis and unit
   settings as Liam's FBX (check one of his files: meters, the rig upright in Unity, about 1.7 m tall). Unity import:
   Humanoid, avatar created from this model, no animations in the file, materials extracted to
   `Assets/_Project/Materials/Characters/NurseSurgical/` as URP Lit (base map + colour, alpha clip for hair). Prefab
   `Assets/_Project/Prefabs/Characters/NurseSurgical.prefab` uses Liam's Animator Controller of `Nurse_Female_Scrubs`
   (referenced, not copied or changed) and no root motion, no shadows.
5. **Data model** (`Assets/_Project/Scripts/Characters/`, namespace `ProCommVR.Characters`):
   - `CharacterVariation` (ScriptableObject): `Id`, `Notes` (for designers), `BasePrefab`, `Category` (Patient, Staff,
     Visitor), `AgeGroup` (Child, Young, Adult, Older), `Gender`, `HeightScale` (0.9 to 1.1), `Weight` (0.85 to 1.2),
     colour overrides per slot (`Skin`, `Hair`, `Top`, `Bottom`, `Shoes`; a slot is matched by the material name suffix,
     so it works for Liam's models and the new nurse), parts to hide (by object name, e.g. `Mask`, `Hat`, `Gloves`),
     `AllowedPoses` (Standing, Sitting, Lying), `AllowedInRoom1A`.
   - `CharacterVariationCatalog` (ScriptableObject, `Assets/_Project/Settings/Characters/CharacterVariations.asset`):
     the list, lookup by id, and the variations allowed in room 1A.
   - `CharacterVariationApplier` (static, usable in editor and Play mode) and `AppliedCharacterVariation` (component that
     records the id): colours through materials (in the editor: material assets per variation and slot under
     `Assets/_Project/Materials/Characters/Variations/`, created once and reused; at runtime: one cached instance per
     source material and colour, never per frame), parts on or off, height as a uniform scale and weight as a scale of x
     and z, both around a pivot: the feet for standing characters, the hips bone for lying or sitting ones (so a lying
     patient keeps his hips on the mattress). Later (`blender-variation-assets`) weight may use a blend shape instead.
   - Variation assets in `Assets/_Project/Settings/Characters/Variations/`. First set: 4 nurse variations of the new
     model (cap and mask, blue; cap without mask, green, dark hair; no cap, blond; taller, teal), 2 male staff
     variations of Liam's male nurse and surgeon (other scrubs colour and hair colour), and patients: `MrX_51`
     (Patient X base, greying dark hair, weight 1.05, height 1.0, allowed in 1A), `MrX_51_Heavier` (weight 1.12, allowed
     in 1A), `MrX_51_Taller` (height 1.05, allowed in 1A), plus two patients that are not allowed in 1A (an older woman,
     a younger man) to show the system.
6. **Who picks:** `AiShiftTask` gets an optional `PatientVariation` (a `CharacterVariation`, empty = Liam's look).
   `Prototype1SceneBuilder` applies the variation of task 1 to Patient X after `LiamPrototype1Setup.AddToScene` (build
   time, so the saved scene shows it and the lying fit can be checked). The staff swap in Prototype1 is a data list in
   the builder (source character name to variation id) that replaces each lobby instance by the variation's base prefab
   at the same position, rotation and pose state (`CharacterPose`). Patients other than 1A, doctors and visitors stay.
7. **Player avatar:** `PlayerAvatarSetup.SourceCharacterPath` points to the new nurse prefab with one staff variation
   applied in the prefab variant; run the setup again (it replaces the avatar in the rig variant, no double avatar).

## Risks / Trade-offs

- [Decimating 35k to 3k looks rough up close] -> the player sees the nurse only from the patient's eyes at 1 to 2 m and
  as staff at a distance; screenshots and an honest note in the report. Liam's characters are a flat low-poly style, the
  new nurse is textured and realistic: a style mismatch the team must judge.
- [Weights read wrongly from the clusters] -> check in Blender that a posed arm moves the sleeve and the glove; fallback
  bone heat.
- [Humanoid mapping fails for the new rig] -> the bone names are Liam's, so the same automatic mapping works; the
  smoke test plays `Idle` and `Talking` and checks that the head bone moves.
- [Scaling Patient X breaks the lying fit or the bandage] -> pivot at the hips; the 1A variations keep height within
  5%; `prototype1-asset-tests` checks clipping for every variation allowed in 1A.
- [Liam's `PerceivedNurse` expects his nurse] -> read it first; if it needs a renderer list, give it the new one.
