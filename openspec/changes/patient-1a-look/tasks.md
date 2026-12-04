# Tasks

## 1. Lying pose

- [x] 1.1 `LyingPoseFit` (used by `LayOnBed` and by `LiamPrototype1Setup` for 1A): head 9 degrees higher than the hips, nothing below the mattress; verify with a log line per patient (head height above the mattress, tilt in degrees) and a screenshot of room 1A from the foot of the bed
- [x] 1.2 Check every lying patient in the U-ward after a rebuild (only 1A lies; 2A and 3A sit on a chair, 3C on the bed edge); verify no head or body vertex is below the mattress (log) and the Play mode smoke tests that use the U-ward still pass

## 2. Bandage

- [x] 2.1 Measure the shin radius from the baked mesh and build the tapered bandage tube; verify with a screenshot from the side and the front that no skin pokes through
- [x] 2.2 Blood stain (colour and size as constants in `PatientPovSetup`); verify it is on the bandage (smoke test `RunScenario1Patient`)
- [x] 2.3 Rebuild `PatientX_Scenario1.prefab` and `Prototype1.unity` (after telling Jalil); verify `RunPrototype1` and the PatientPov smoke tests pass
- [x] 2.4 Update `ARCHITECTURE.md` (sections on the U-ward patients and Patient POV plus)

## 3. Checks

- [x] 3.1 `openspec validate --all --strict` passes
- [x] 3.2 Batchmode compile check without errors; say explicitly whether it was tested on the Quest 3

## Workflow follow-up

- Archive after Liam looked at the patient in the headset (Quest Link).
