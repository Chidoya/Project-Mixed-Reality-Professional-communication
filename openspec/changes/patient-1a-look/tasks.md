# Tasks

## 1. Lying pose

- [ ] 1.1 `LayOnBed`: level head and hips, rest the head `PillowHeight` above the mattress; verify with a log line per patient (head height above the mattress, tilt in degrees) and a screenshot of room 1A from the foot of the bed
- [ ] 1.2 Check every lying patient in the U-ward (1A, 1B, 2A, 3A) after a rebuild; verify no head or body vertex is below the mattress (log) and the Play mode smoke tests that use the U-ward still pass

## 2. Bandage

- [ ] 2.1 Measure the shin radius from the baked mesh and build the tapered bandage tube; verify with a screenshot from the side and the front that no skin pokes through
- [ ] 2.2 Blood stain with colour and size in `PatientPovSettings`; verify it shows in the nurse view and the patient view
- [ ] 2.3 Rebuild `PatientX_Scenario1.prefab` and `Prototype1.unity` (after telling Jalil); verify `RunPrototype1` and the PatientPov smoke tests pass
- [ ] 2.4 Update `ARCHITECTURE.md` (sections on the U-ward patients and Patient POV plus)

## 3. Checks

- [ ] 3.1 `openspec validate --all --strict` passes
- [ ] 3.2 Batchmode compile check without errors; say explicitly whether it was tested on the Quest 3

## Workflow follow-up

- Archive after Liam looked at the patient in the headset (Quest Link).
