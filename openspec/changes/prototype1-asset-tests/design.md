# Design

## Context

- Applied before this change (read `HANDOFF.md` for what was really built): `merge-liam-rebuild-ward`,
  `character-variations` (catalog with `AllowedInRoom1A`, applier with a hips pivot for lying characters),
  `blender-variation-assets` (`CharacterClipping` helper, `RunGeneratedCharacters`), `joy-new-plants`, `ward-map-gps`
  (`RunWardNavigation`), `working-doors` (`RunWardDoors`).
- Patient X in Prototype1: Liam's `PatientX_Scenario1` placed by `LiamPrototype1Setup` at the place and pose of Liam's
  `Patient_1A`, lying straight (Liam's `LayOnBed`: body levelled, the back of the head `PillowHeight` above the mattress
  at the head end). Liam's `SitUpAction` (bedside actions) switches him to a sitting pose in bed. Room 1A:
  `Hospital/Floor1/Room_1A` with `Furniture/Bed`, a chair, a nightstand, equipment, the bathroom and walls.
- Smoke tests list: `ARCHITECTURE.md` section 13 plus Liam's (`RunScenario1Patient`, `RunDebrief*`, `RunMemoryReplay`,
  `RunPatientPovPlus*`) and the ones added tonight. `RunMemoryReplay` has a known unstable GC check.

## Goals / Non-Goals

**Goals:** catch a patient that clips or lies wrong, for every allowed look; one test for tonight's Prototype1 assets;
a full, honest regression run.

**Non-Goals:** testing on the Quest 3, performance profiling, testing Liam's other scenes' characters.

## Decisions

1. **Clipping check with baked vertices** (`CharacterClipping` from `blender-variation-assets`, or made here if it does
   not exist): bake every `SkinnedMeshRenderer` of the patient after the pose has settled (at least 1 s of `Laying`),
   in world space. Obstacles: the colliders, or else the renderer bounds, of every object in room 1A except the bed's
   mattress, the bedding and the patient's own props (bandage, story props), plus the walls of the room. A vertex inside
   an obstacle deeper than 2 cm fails. For the bed: vertices inside the bed's footprint must not be lower than the
   mattress top minus 2 cm (sinking), and no vertex may be inside the bed frame, rails or head and foot boards.
2. **Lying correctly:** hips bone height above the mattress top between 0.05 and 0.30 m; the body axis (hips to head)
   within 15 degrees of the bed's long axis in the horizontal plane and within 15 degrees of horizontal; the head closer
   to the head end than the hips are; the chest faces up (the hips' forward or up axis, whichever the rig uses for the
   belly, points within 35 degrees of world up); the back of the head at most 0.15 m above the mattress (on the pillow).
   Sitting up (if `SitUpAction` exists and can be triggered without the AI server): hips on the mattress, head above
   the hips by at least 0.45 m, no clipping by the same rule.
3. **Every variation allowed in 1A:** in Play mode, for each variation from the catalog with `AllowedInRoom1A`, apply it
   to Patient X with `CharacterVariationApplier` (hips pivot), wait for the pose, run decisions 1 and 2, log the worst
   depth and the object, and take a screenshot from the foot of the bed (`patient-1a-<id>`).
4. **`RunPrototype1Assets`** (no AI server): the Patient X checks above, a door on the path (button opens, sound,
   passing, closing), the wall map dot moves with the player, the GPS minimap shows in the nurse view and hides in the
   patient view, the Joy plants exist and stand on the floor. Reuses helpers of the earlier tests instead of copying
   them.
5. **Regression run:** compile check, EditMode tests, `RunPrototype1` (real AI server), `RunPrototype1DevMode`,
   `RunTalkStatusHud`, `RunCharacterVariations`, `RunGeneratedCharacters`, `RunWardNavigation`, `RunWardDoors`,
   `RunPrototype1Assets`, `RunPlayerAvatar`, `RunPovSwitch`, `RunEmotionHud`, `RunEmotionWorld`, `RunEmotionModel`,
   `RunPatientViewTest`, `RunScenario01PatientPov`, `RunScenario01PatientPovShift`, `RunScenario01Mood`, `RunShiftLoop`,
   `RunShiftTimeout`, `RunScenario02Good/Poor/TimeUp`, `RunScenario03Good/Poor`, `RunScenario04Good/Poor`,
   `RunScenario05Good/Fail`, Liam's `RunScenario1Patient`, `RunDebriefReflection`, `RunDebriefFeedback`,
   `RunMemoryReplay`, `RunPatientPovPlus` and `RunPatientPovPlayThrough` (skip a test whose scene no longer exists and say
   so). A failing test is compared with `backup/jalil-before-assets` and `origin/Liam` where needed, to tell a regression
   of tonight from an older failure.

## Risks / Trade-offs

- [Liam's lying fit already clips a little (heels, hands)] -> the tolerance is 2 cm; if Liam's own default look fails,
  the test reports it as a finding for Liam (his `LayOnBed`) instead of hiding it, and only tonight's variations are
  fixed by us (for example by tuning the variation, not Liam's code).
- [Bounds of the bed include the mattress, so every body "intersects" the bed] -> the bed is split: mattress top as a
  support surface, frame parts as obstacles (found by name or by thin tall bounds); log which parts were used.
- [Long regression run] -> run the tests that need no AI server first; `RunPrototype1` once at the end.
