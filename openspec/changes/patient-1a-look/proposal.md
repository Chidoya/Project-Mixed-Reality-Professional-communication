# Proposal

## Why

Patient X in room 1A does not look right in the playtest: he lies at an angle with his head sunk into the bed, and the
bandage of his infected leg is a cylinder that sticks half out of his shin. Students look at him the whole conversation,
and the new clues (`varied-patient-day`) and the sitting pose (`bedside-actions`) only work if he lies well in the bed.

## What Changes

- Patient X lies straight along the bed, on his back, with his head on the pillow above the mattress, not tilted and not
  sunk into it.
- The bandage wraps around the lower right leg: it follows the shin and calf and no part of the leg sticks through it.
- The bandage shows a little blood (a faint red stain), so the infected leg is visible without being shocking.

## Capabilities

### New Capabilities
(none)

### Modified Capabilities
- `disappointed-patient`: the requirement "Patient X in room 1A" now says how he lies and what the bandage looks like.

## Impact

- Liam's code only: `UWardBuilder.Characters` (`LayOnBed`, the lying placement for room 1A) and
  `PatientPovSetup.EnsurePatientPrefab` (the bandage on `PatientX_Scenario1.prefab`). The prefab is rebuilt.
- Scene `Assets/_Project/Scenes/Prototype1.unity` (Jalil's builder) is rebuilt with the new prefab and placement, without
  changes to `Prototype1SceneBuilder`. Tell Jalil before the rebuild so nobody else edits the scene at that moment.
- No texts, scores or AI labels change; the amount of blood is a look choice for the team, no content review needed.
