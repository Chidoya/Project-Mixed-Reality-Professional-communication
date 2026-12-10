# Overnight report: assets update and Prototype1 polish (2026-12-08)

Developer: Jalil (from the task). Worked directly on `jalil`, as the task allowed. Local backup of the start:
`backup/jalil-before-assets` (6974a3c, not pushed). Every change was applied by its own subagent (model Claude Opus 5.5;
effort xhigh for changes 1 and 2, high for the others); the hand-over between them, with full details per change, is in
`HANDOFF.md`. Docs per change: `ARCHITECTURE.md` 30.1 to 30.6. Not tested on the Quest 3 or via Quest Link.

**Push:** `jalil` was NOT pushed. Jalil stopped the testing part during the run (too many tokens), so the Prototype1 smoke
test did not run after changes 3 to 5. Following the task's rule, the work is pushed to the new branch
`feature/jalil/assets-update` instead. Merge it into `jalil` after testing.

## Summary

| # | Change | Commits | What | Tests |
| --- | --- | --- | --- | --- |
| 1 | `merge-liam-rebuild-ward` | 7a034fc, aa44eb5, d76229d, c37028f | `origin/Liam` merged (no conflicts), U-ward and Prototype1 rebuilt (only noise), two test fixes for Liam's name entry | all ran and passed |
| 2 | `character-variations` | a8de8f6, 92ea04a | new surgical nurse rigged in Blender on Liam's skeleton (2,853 tris), variations as data (catalog), player avatar and lobby staff use them, Patient X is `MrX_51` | all ran; Liam's `RunPatientPovPlus` failed 2 face checks (fixed in 2b) |
| 2b | `blender-variation-assets` | 70306c7, 5797b21 | 7 generated variants of Liam's characters (body, hair, sleeves), 8 catalog variations, face shape keys for the nurse, clipping helper | all ran and passed |
| 3 | `joy-new-plants` | 0ba183d, 63293a6 | wild plants and grass from the nature kit for Joy in room 1A (3 clusters) | passed once before the stop, no regression run |
| 4 | `ward-map-gps` | 6d363b3, 23b5848 | wall map drawn from the ward data with live dots, GPS minimap under the status line with a route | compile check and builder only |
| 5 | `working-doors` | b507254, d17f456 | door 1A and both briefing room doors open with a button, sounds, safe collision | compile check and builder only |
| 6 | `prototype1-asset-tests` | (not applied) | clipping and lying checks, combined test, full regression run | skipped on Jalil's request |

## Tests

Ran and passed (batchmode):
- After change 1: compile check, EditMode 43/43, `RunShiftLoop`, `RunPrototype1` (real AI server), `RunPrototype1DevMode`,
  `RunTalkStatusHud`, Liam's `RunScenario1Patient`, `RunDebriefReflection`, `RunDebriefFeedback`, `RunMemoryReplay`.
- After change 2: new `RunCharacterVariations`, `RunPlayerAvatar`, `RunPovSwitch`, `RunEmotionHud`, `RunPatientViewTest`,
  `RunScenario01PatientPov`, `RunScenario01PatientPovShift`, `RunShiftLoop`, `RunPrototype1`, `RunPrototype1DevMode`,
  `RunTalkStatusHud`, `RunMemoryReplay`, `RunDebriefReflection`, Liam's `RunScenario1Patient`,
  `RunPatientPovPlayThrough`, `RunPatientPovPlusShift`. `RunPatientPovPlus` failed 2 of 61 (no face on the nurse).
- After change 2b: new `RunGeneratedCharacters` (113 checks), `RunCharacterVariations`, `RunPatientPovPlus` 61/61,
  `RunPlayerAvatar`, `RunPrototype1` (real AI server).
- During change 3 (before the stop, on its final code): new `RunJoyPlants`, `RunPrototype1` (115 checks),
  `RunEmotionWorld`.
- Every commit: batchmode compile check without `error CS`; every Prototype1 rebuild: builder log without errors.

NOT run (to do next time, in this order):
1. `RunWardDoors` and `RunWardNavigation` (new, written, compile, never run).
2. `RunPrototype1` with the real AI server: door 1A is now closed at the start and the map check was rewritten for the new
   map; the flow teleports to the patient, but this is the first thing to confirm.
3. `RunJoyPlants` again: its "no plant in front of the door" check measures from the door's centre, which is now the closed
   leaf in the doorway.
4. `RunTalkStatusHud` (the GPS sits under the status line), EditMode tests, `RunShiftLoop`, Liam's tests.
5. Change 6 (`prototype1-asset-tests`): the clipping and lying checks for every Mr. X variation.

On the headset (cannot be tested in batchmode): 72 fps with the new nurse, plants and map; readability of the GPS and the
wall map; the stencil clipping of the GPS; the door buttons with real controllers; the door sounds in 3D (never listened
to); cutout grass shimmer at a distance; the look of the nurse up close.

## Decisions

- `hospital.glb` is not used: another floor plan, 6.5 million triangles, every gameplay anchor would move. Options A and B
  in `LATER.md`.
- Character looks are data (`CharacterVariation` assets, catalog), applied by the builders; on generated models the
  weight is a blend shape, on others the hips scale.
- Generated models are prefab variants of Liam's prefabs with only another mesh: his animations, face and materials stay.
- Map and GPS are drawn from data baked from `UWardLayout`, not from a picture.
- Which doors work is data (`WardDoors.asset`); one setup for every builder. Liam's door model has no frame, so the whole
  model swings. The hinge side is measured from the handle: the old `OpenDoor` swung around the handle side (fixed in
  Prototype1 only).
- Section numbers: this run is `ARCHITECTURE.md` section 30 (23 to 29 came from Liam in the merge).

## For Liam / the team

- `Tools/AiServer/config.json` (Liam) asks for `qwen3.5:9b`; it was pulled in Ollama (6.6 GB, `ollama rm qwen3.5:9b` to
  remove). Is 9b intended? README and CLAUDE.md still say 4b.
- `AiServerLauncher` can leave an AI server running after Unity quits; `NurseNameEntry.OnEnable` clears a half-typed name
  when the clipboard is enabled again.
- Style: the textured, realistic nurse next to Liam's flat low-poly people. The team should judge.
- Licenses unknown: `nurse-surgical-rigged`, the nature kit, `hospital.glb` (entries in `CREDITS.md`, to check).
- Repository size: tonight added about 20 MB of screenshots and generated models without Git LFS.

## Merge conflicts

None (no file changed on both sides since 6974a3c).

## Proposed CLAUDE.md changes (not made)

- Status 2026-12-08: "Nachtrun assets-update (Jalil): `origin/Liam` gemerged; nieuwe chirurgische verpleegkundige
  (Blender) en personagevariaties als data, ook voor de speler en het personeel in de lobby; Patiënt X draagt `MrX_51`;
  wilde planten bij Joy; kaart uit de afdelingsdata met live punten en een GPS; werkende deuren met knoppen in
  Prototype1. Tests van stap 3 tot 5 op Jalils vraag niet gedraaid; branch `feature/jalil/assets-update`, nog niet in
  `jalil`. Niet op de Quest 3 getest."
- Decisions table: the `hospital.glb` decision, looks as data (`CharacterVariation`), map and GPS from data, doors as data.
- Technische stack: the AI model is `qwen3.5:9b`, once Liam confirms.
- Open vragen: licenses of the three downloads; Git LFS (now more urgent).
