# Proposal

## Why

Playtest 2026-12-14 (second round): players forget the patient view (Y) during the conversation, it is only taught in
the tutorial and named on a sign nobody reads; and the Goal page of the clipboard (task, night notes, the checklist of
his needs) is overlooked because the clipboard opens on the Patient page. Roadmap 45 and 46.

## What Changes

- **Patient view reminder (45)**: while the student has not used Y yet in this conversation, a reminder appears on the
  left controller: the Y button pulses (the tutorial's button highlight), a short buzz, and a label
  "Y: see through his eyes". It appears after 3 of the student's turns, or earlier when his trust drops clearly in one
  turn (10 points or more), at most twice per conversation, only when switching is possible at that moment. It goes
  away after about 6 seconds or as soon as the student switches. Numbers and text are inspector fields.
- **Goal page first (46)**: the clipboard shows the Goal page when the game starts and again when the shift starts
  (the computer in the lobby), instead of the Patient page. Turning pages works as before.
- Liam's choices (2026-12-14): reminder after turns + on a trust drop, at the left controller; for 46 only "open on Goal".

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `patient-view`: a reminder of the patient view during the conversation.
- `task-clipboard`: the clipboard opens on the Goal page.

## Impact

- Owner: Liam (new components in `Assets/Hospital/Scripts/AiTalk`, setup in `Assets/Hospital/Editor/AiTalk`, called from
  `LiamPrototype1Setup`). Jalil's `PovController`, `DevClipboard` and `AiShift` are only read and used through their
  public members (`Mode`, `SwitchesThisConversation`, `WhyNot`, `PovChanged`, `PageName`, `ShowPage`, `StageChanged`),
  not changed. The briefing's `ControllerButtonHighlight` (Liam) is reused.
- Scene: `Assets/_Project/Scenes/Prototype1.unity` (rebuilt with Jalil's `Prototype1SceneBuilder`; tell Jalil).
  Prototype1_LOD is not rebuilt.
- The reminder text "Y: see through his eyes" is by Claude: to be reviewed by the content expert. No scores and no AI
  labels change; nothing in `Tools/AiServer`.
