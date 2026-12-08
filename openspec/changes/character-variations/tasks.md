# Tasks

## 1. Inventory

- [x] 1.1 List what exists (Liam's 18 characters with triangles, rig, slots; the new nurse download; what `PerceivedNurse`
  and `PlayerAvatar` read) and write it in `HANDOFF.md`

## 2. New nurse model (Blender)

- [x] 2.1 `Tools/Blender/nurse_surgical.py` (+ a short `Tools/Blender/README.md`: how to run every script, inputs,
  outputs): weights from the FBX clusters, Liam's 25-bone armature, parts kept separate, eyes removed, decimation to at
  most 3,000 triangles, textures at most 1024/512, export to `Assets/_Project/Art/Generated/Characters/NurseSurgical/`;
  verify in Blender: triangle count, every vertex weighted, a posed arm moves sleeve and glove (render one check image)
- [x] 2.2 Unity import (Humanoid, URP Lit materials in `Assets/_Project/Materials/Characters/NurseSurgical/`, no
  shadows), prefab `Assets/_Project/Prefabs/Characters/NurseSurgical.prefab` with Liam's Animator Controller; compile
  check; CREDITS.md entry (Sketchfab download, author and license to check)

## 3. Variation data and applier

- [x] 3.1 `CharacterVariation`, `CharacterVariationCatalog`, `CharacterVariationApplier`, `AppliedCharacterVariation`
  in `Assets/_Project/Scripts/Characters/`; compile check
- [x] 3.2 Editor setup (menu `ProCommVR > Setup > Character Variations`, batchmode method) that creates or updates the
  first set of variation assets and the catalog, and the variation materials (reused, not duplicated on a rerun)

## 4. Scenes

- [x] 4.1 `PlayerAvatarSetup`: new nurse with a staff variation; rerun it; `RunPlayerAvatar`, `RunPovSwitch` and
  `RunEmotionHud` pass (at most 3k triangles, own head hidden, white figure in the patient view)
- [x] 4.2 `AiShiftTask.PatientVariation`; `Prototype1SceneBuilder`: apply task 1's variation (`MrX_51`) to Patient X and
  swap the lobby staff by the data list; rebuild Prototype1
- [x] 4.3 New smoke test `RunCharacterVariations` (no AI server): every catalog variation instantiates, applies (colours,
  parts, height, weight), has at most 3k triangles, plays `Idle` and one of `Sitting`/`Laying` (head bone moves), the
  applier allocates nothing per frame; in Prototype1 Patient X carries `MrX_51` and the lobby nurses are the new model;
  screenshots of the new nurse variations and of Patient X to `docs/Screenshots/assets_update/`
- [x] 4.4 `RunPrototype1` (AI server) still passes, plus `RunScenario1Patient` (Liam's Patient X test)

## 5. Documentation

- [x] 5.1 `ARCHITECTURE.md` section 23.2 (Dutch): the inventory, the nurse pipeline, the data model, how to add a
  variation without code, the budget; section 15 (player avatar) updated for the new model
- [x] 5.2 Update `HANDOFF.md`; final compile check; commit (`feat: character variations and the new surgical nurse`);
  not tested on the Quest 3
