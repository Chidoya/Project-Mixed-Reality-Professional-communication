# Design

## Context

Today `AiShiftStartButton` (computer in the lobby) starts task 1 after name and mode are set. The day of the patient is
drawn before that, in the lobby, by `/scenarios/{id}/meta` (mood, body, worry, person, start, night notes, chart lines),
and fills the clipboard. The briefing room exists in the U-ward (`UWardBuilder.Core.cs` `BuildBriefingRoom`, a table)
and is where the doctor gives the debrief. `PovController` (Jalil) switches to one `PovAnchor` (the patient in 1A) and
only while a conversation is open. `ScreenFade` and the teleport to the doctor already exist (`PrototypeFlow`).

## Goals / Non-Goals

**Goals**
- Every player tries each control once, with the reason, before the shift.
- The player hears the patient's day before seeing him, consistent with the clipboard.
- The patient view is understood: "this is how the other person sees you".

**Non-Goals**
- Patient thoughts that say what he needs (next change, after this one).
- Free conversation with the colleagues (the "say hello" answer is a fixed line).
- Moving NPCs, a new room, or a briefing for scenario 2.

## Decisions

### Flow
```
 lobby: name -> mode -> Start shift
   | fade, rig to the seat at the briefing table
 BriefingDirector: steps from data, each waits for its condition
   Tutorial (TutorialStep[]): Move, Select, Talk, PovIn, PovOut, HoldBExplained
   Handover: night nurse, lines from the server (text + wav), subtitles
   | fade, rig back to the lobby start pose
 AiShift.StartTask() (as today: In progress, sign at 1A)
```
`AiShiftStartButton` calls the briefing when one is in the scene and the task has never been played; otherwise it
starts the task directly (Try again, test scenes). That keeps Jalil's change to one hook.

### Tutorial steps are data
A `BriefingScript` ScriptableObject (Liam, `Assets/Hospital/Data/Briefing/`) lists the steps: speaker, line (text +
clip), the condition to continue (`None`, `Moved1m`, `Selected:<object>`, `Spoke`, `PovEntered`, `PovLeft`), a hint
shown on the controller and a timeout after which the colleague repeats the hint. Lines are in English. Clips are
generated with Piper by `Tools/AiServer/tools/gen_briefing_lines.py` (fixed texts), like the doctor's lines.

### Talk step
The microphone stays open (`VoiceActivityTalk`); outside a conversation it never sends anything. The step counts the
player as speaking when the microphone level is above its speech threshold for `SpeechSeconds` (0.5 s), only while no
colleague is speaking (no echo). No transcript and no server call: it also works while the AI server is still starting,
and it checks the microphone. After two timeouts the colleague says the microphone may be off and the step continues
(the player is never stuck).

### Patient view on a colleague
A separate `ColleaguePov` (Liam) does what `PovController` does (fade, avatar where the player stood, rig to the eyes,
locomotion and lasers off, body hidden, "Y: back" hint, back to the exact pose), listening to the same Switch Pov action
(Y), only while the tutorial arms it. Jalil's `PovController` is not changed: the patient view's HUD, room reactions,
heartbeat and inner voice all listen to it and must not react here; it only logs "no conversation" when Y is pressed in
the briefing. The aura reads `PatientReputation`: it is set to `BriefingScript.DemoTrust` (70, gold) while inside and
restored after. The colleague's thought plays first (italic subtitle), then he explains the white figure and the aura.

### Handover text from templates
Templates live in the scenario JSON (`handover` block, `disappointed_patient.json`): an intro (who he is, why he stays),
a line per mood, per body state (what he took and did not take: drink, breakfast, painkiller), one per start situation,
and a closing line ("He's all yours, room 1A."). The night notes of the day are read as they are. The server joins them
in `meta_for` as `handover: [{text}]`, so the clipboard and the handover always come from the same drawn day. The
hidden worry is never in the handover (the student must discover it).

### `/speak`
`POST /speak {text, voice, length_scale}` returns a wav (Piper, the voices already loaded). Unity asks for all handover
lines while the tutorial runs, so they are ready when the handover starts. Cached per text in memory.

### Replay
A "Replay handover" button on the clipboard (Case page) in the lobby plays the handover lines again where the player
stands (no teleport). Only before the conversation starts.

## Risks / Trade-offs

- Sitting colleagues: the characters have a Sitting state on some prefabs; where not, they stand around the table.
- The player is seated in VR but may be standing in real life: the rig is placed at seat height only for the camera
  start, not forced.
- More to play before the shift (about 75 s). Try again skips it, and the tutorial steps continue at once when done.
- Jalil's `PovController` is untouched; his only changes are the hook in `AiShiftStartButton` and one line in the smoke test launcher.
- The `/speak` call needs the server; without it, subtitles only (the briefing still continues).
