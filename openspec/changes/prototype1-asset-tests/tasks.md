# Tasks

Not applied in the overnight run of 2026-12-08: skipped on Jalil's request (tests cost too many tokens), to run in a
later session. Tests already written but not run: `RunJoyPlants` (passed once before the request), `RunWardNavigation`,
`RunWardDoors`; see `HANDOFF.md` and `OVERNIGHT_REPORT.md`.

## 1. Patient X

- [ ] 1.1 `CharacterClipping` available (from `blender-variation-assets` or made here) with obstacle and support-surface
  checks; the bed split into mattress (support) and frame parts (obstacles)
- [ ] 1.2 Lying checks (height, axis, head end, face up, head on the pillow) and sitting-up checks
- [ ] 1.3 Loop over every catalog variation allowed in room 1A; screenshots per variation

## 2. Combined test

- [ ] 2.1 `RunPrototype1Assets` (no AI server): Patient X per variation, a door on the path, the live map dot, the GPS
  minimap (nurse view and patient view), the Joy plants; verify it passes

## 3. Regression run

- [ ] 3.1 Run the whole list of the design; fix regressions caused by tonight's changes (each fix: compile check and the
  test again); record every result, also the ones that were already failing before tonight
- [ ] 3.2 Write the list of what cannot be tested without the headset (72 fps, readability of the minimap and the map,
  the door buttons with real hands, sound in 3D on the headset, the look of the new nurse up close, the microphone)

## 4. Wrap up

- [ ] 4.1 `ARCHITECTURE.md` section 13 (the new tests) and 23.7 (Dutch)
- [ ] 4.2 Update `HANDOFF.md` with every test result; final compile check; commit (`test: Prototype1 asset checks and
  clipping for Patient X`); not tested on the Quest 3
