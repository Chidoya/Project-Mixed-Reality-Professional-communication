# Proposal

## Why

The patient calls the student by name, but the name comes from `AiTalkSettings.nurseName`, an inspector field. Every
student plays under the name of whoever last edited the asset ("Liam"), and in a build nobody can change it. Liam asked
(2026-12-07) that the player types their own name in the game itself, on the clipboard they see first, before the shift
can start.

## What Changes

- When the game starts, the clipboard in the left hand first shows **"What is your name?"** with an empty field and a
  simple keyboard (letters, space, backspace, OK), used with the laser and the trigger (in the editor: the XR
  simulator's laser).
- The field always starts empty: no name of an earlier player is filled in or remembered.
- OK with an empty name is refused with a short hint. After OK the clipboard shows its pages as before.
- The computer on the reception desk does not start the shift until a name was entered ("Enter your name first").
- The conversation sends the entered name to the AI server. `AiTalkSettings.nurseName` is only a fallback for scenes
  without the name screen (test scenes).
- Out of scope: changing the name later in the run, a bigger floating keyboard.

## Capabilities

### New Capabilities
- `nurse-name`: entering the student's name on the clipboard at the start, and where that name is used.

### Modified Capabilities
- None (the shift and clipboard requirements are not changed; the extra start condition is part of `nurse-name`).

## Impact

- Scene: `Assets/_Project/Scenes/Prototype1.unity`, rebuilt by `Prototype1SceneBuilder` (Jalil). The name screen is
  built by Liam's `LiamPrototype1Setup` (one call), on Jalil's clipboard canvas (`DevClipboard`), without changing
  his clipboard builder.
- Code: new `NurseName` and `NurseNameEntry` (Liam, `Assets/Hospital/Scripts/AiTalk`), setup in
  `Assets/Hospital/Editor/AiTalk`. Small change in Jalil's `AiShiftStartButton` (an optional "name required" check, the
  same pattern as the mode check) and one line per Prototype1 smoke test that starts the shift. Tell Jalil.
- `AiTalkClient` (Liam) sends the entered name.
- No scenario texts, scores or AI labels change; only UI text ("What is your name?", hints), no content review needed.
