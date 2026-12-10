# Proposal

## Why

The assets update changes what the student looks at the whole conversation: Patient X's look, the plants, the doors,
the map. A patient whose arm sinks into the mattress or whose head lies at the foot end breaks the presence that the
training depends on. These checks must run automatically, for every look Patient X can have, and the existing smoke
tests must still pass after all changes of the night.

## What Changes

- **Patient X in room 1A, for every variation allowed in room 1A** (`CharacterVariationCatalog`): his body does not
  clip through the bed, the chair, the walls or the equipment beyond a small tolerance, and he lies correctly: on the
  mattress (height range), along the bed, on his back, head at the head end on the pillow. Also when Liam's bedside
  action sits him up.
- **One combined Prototype1 assets test** without the AI server: doors (button, sound, passing, closing), the live map
  dot, the GPS minimap, the Joy plants (exist, stand on the floor).
- **Full regression run:** the Prototype1 smoke test with the real AI server, every other existing smoke test that
  still applies, Liam's tests and the EditMode tests. Regressions caused by this night's changes are fixed.
- A clear list of what cannot be tested without the headset.

## Capabilities

### New Capabilities
(none)

### Modified Capabilities
- `disappointed-patient`: Patient X lies correctly and does not clip through the room, for every allowed variation.

## Impact

- New test code in `Assets/_Project/Editor/Testing/` only (and fixes where a test finds a real problem caused by this
  night's work). Scenes are not changed by this change, except through a builder if a fix needs it.
- No texts, scores or AI labels change.
