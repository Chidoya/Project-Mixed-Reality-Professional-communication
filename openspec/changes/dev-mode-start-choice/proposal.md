# Proposal

## Why

Since 2026-11-23 the Dev page of the clipboard (emotion buttons, trust slider, microphone choice, AI drives, restart
talk) only exists when the `Dev Mode` flag is set in the inspector, and it is off in Prototype1. Developers and testers
now have to edit the scene to test the patient view, the trust aura or the microphone. Students must still never see
trust or emotions in the nurse view. A choice at the start of the game lets the same build serve both (roadmap item 2).

## What Changes

- Before the game starts, the player chooses **Regular mode** or **Dev mode** on a panel in the lobby (laser and
  trigger). Nothing else can start (no shift, no conversation) until a mode is chosen.
- **Regular mode** is the experience of today: Case, Guide and Tasks on the clipboard, no trust or emotions in the
  nurse view.
- **Dev mode** adds the Dev page to the clipboard, with the same controls as before.
- The choice holds for the whole run (also after Try again) and is asked again on every new start of the game, so a
  student never inherits Dev mode from a previous player.
- The "No feedback in the nurse view" rule gets one exception: the Dev page in Dev mode.

## Capabilities

### New Capabilities
- `session-mode`: the choice between Regular mode and Dev mode at the start of the game, how long it holds and what
  each mode means for the player.

### Modified Capabilities
- `task-clipboard`: the Dev page exists when Dev mode was chosen at the start, instead of a flag in the scene.
- `shift-loop`: the shift can only be started after a mode is chosen.
- `patient-view`: the nurse view shows no feedback, except on the Dev page in Dev mode.

## Impact

- Scene: `Assets/_Project/Scenes/Prototype1.unity`, rebuilt by `Prototype1SceneBuilder` (owner Jalil). Code in
  `Assets/_Project` only: `DevClipboard`, `AiShiftStartButton`, the clipboard setup and a new mode panel. Liam's
  code under `Assets/Hospital` is not touched.
- Smoke test `RunPrototype1` must choose Regular mode first; a new test covers Dev mode.
- No scenario texts, scores or AI labels change, so nothing needs a review by the content expert. The two button
  labels and a one-line explanation are UI text.
