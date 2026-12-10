# Proposal

## Why

Playtest 2026-12-10: players did not find the patient view (Y), did not know why it is there, and learned about the
patient only by reading the clipboard. A real shift starts with a handover from the previous shift. Liam asked for a
briefing round before the shift: a short hands-on tutorial of the controls (each with why it is there), then a spoken
handover of the patient by the night nurse, with the same details as the clipboard.

## What Changes

- **Start shift** (the computer in the lobby, after name and mode) no longer starts the task directly: the player is
  moved (fade) to the **briefing room**, sits at the table with two or three colleagues, and the briefing starts.
- **Tutorial (hands-on):** a colleague explains each control and why it exists, and waits until the player has tried
  it: move (joystick), point and select (laser + trigger, pick up the handover sheet), talk ("Say hello", a colleague
  answers, which also checks the microphone), **Y: see through a colleague's eyes** (the player sees themself as the
  white figure with an aura and hears the colleague's thought), Y back. Holding B to end a conversation is only
  explained, not practised.
- **Handover:** the night nurse tells, in 4 to 6 spoken sentences, who the patient is, why he stays, how his night was,
  what he took and did not take, and how he is now. The sentences are filled in from the drawn day (the same data as the
  clipboard's Case and Patient pages), never invented by the language model.
- After the handover the player is moved (fade) back to the lobby; the task becomes In progress and the sign at room 1A
  appears, as today.
- **Try again** skips the briefing (straight to the patient, as today). The clipboard gets a button "Replay handover"
  in the lobby.
- New AI server endpoint `POST /speak`: Piper speech for short lines with a given voice (the handover differs per day,
  so fixed clips are not enough).
- The patient view can be entered outside a conversation in one case: the tutorial, on a colleague (a second anchor).
  It does not count as a switch of the conversation.

## Capabilities

### New Capabilities
- `shift-briefing`: the briefing room before the shift: hands-on tutorial of the controls and the spoken handover of
  the patient of the day.

### Modified Capabilities
- `shift-loop`: Start shift leads through the briefing to the lobby before the task starts; Try again skips it.
- `patient-view`: the switch is also possible during the tutorial, on a colleague, outside a conversation.

## Impact

- Scene: `Assets/_Project/Scenes/Prototype1.unity` (Jalil's builder `Prototype1SceneBuilder`, one call to a new setup
  by Liam). The briefing room furniture and colleagues come from Liam's `UWardBuilder` (U-afdeling).
- Liam: new `Assets/Hospital/Scripts/Briefing/` (briefing flow, tutorial steps, handover player), setup in
  `Assets/Hospital/Editor/Briefing/`, handover templates in the scenario JSON, `/speak` in `Tools/AiServer`.
- Jalil (tell him): `PovController` gets an optional second anchor and an "allowed outside a conversation" mode;
  `AiShift` / `AiShiftStartButton` hand the start to the briefing first; smoke tests that start the shift skip or play
  the briefing.
- Content review: the tutorial lines, the colleague's thought and the handover templates are written by Claude and
  must be reviewed by the content expert (handover wording, what a night nurse would say). No scores or AI labels
  change.
