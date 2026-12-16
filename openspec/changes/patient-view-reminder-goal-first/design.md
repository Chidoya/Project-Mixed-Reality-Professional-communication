# Design

## Context

- `PovController` (Jalil, `Assets/_Project/Scripts/Pov`) exposes `Mode`, `SwitchesThisConversation` (reset on a new
  conversation), `WhyNot()` (null when a switch is possible) and `PovChanged`.
- `AiNpc` (Liam) raises `TurnApplied` with the turn (`trust` after the turn) and `ConversationStarting`.
- The tutorial (Liam, `Assets/Hospital/Scripts/Briefing`) already has `ControllerButtonHighlight` on the left and right
  controller (pulsing marker on `Button_B` = Y, plus a haptic pulse) and a small text label above the left controller,
  both built by `BriefingSetup`.
- `DevClipboard` (Jalil) has `PageName(i)`, `PageCount`, `ShowPage(i)` and opens on page 0 in `Awake`. Liam's
  `PatientFilePageSetup` makes the pages Patient, Goal, ... ; `AiShift` (Jalil) raises `StageChanged`.

## Goals / Non-Goals

**Goals:** a reminder that only shows for students who did not find the patient view yet; the Goal page as the first
thing the student sees; no edits in Jalil's scripts.

**Non-Goals:** a reminder in the tutorial itself (it already teaches Y); a glow or haptic cue on the Goal page (not
chosen); changes to the switch limits of `PovSwitchSettings`.

## Decisions

- **New component `PatientViewReminder` (Liam, `Assets/Hospital/Scripts/AiTalk`)** listens to `AiNpc.TurnApplied` and
  `ConversationStarting`, reads `PovController`, and drives a `ControllerButtonHighlight` (Secondary = Y) and its own
  label above the left controller. Alternative: add it to `PovController`; rejected, it is Jalil's file and the turn
  and trust data come from Liam's `AiNpc`.
- **Trigger**: count the student's turns since the conversation started; show at `TurnsBeforeReminder` (3), or on a
  trust drop of `TrustDropForReminder` (10) or more against the previous turn. After a reminder the turn count starts
  again, so a second reminder comes 3 turns later at the earliest. Max `MaxRemindersPerConversation` (2). Skipped when
  `SwitchesThisConversation > 0`, when `Mode == Patient`, or when `WhyNot()` is not null (too far, too soon).
- **Hide** after `ShowSeconds` (6) or on `PovChanged`. All numbers and the label text are inspector fields
  (content in data, no code).
- **Own highlight instance**: the setup adds a second `ControllerButtonHighlight` + label on the left controller
  ("Patient View Reminder"), so it never fights with the tutorial's director over the same marker. Reuses the
  tutorial's yellow `ButtonHighlight.mat`.
- **Goal first: new component `ClipboardStartPage` (Liam)** with a page name ("Goal"), on the clipboard. In `Start`
  (after `DevClipboard.Awake` built its pages) and on `AiShift.StageChanged` to `Running` it calls `ShowPage` with the
  index of that name. Not found: nothing happens (other scenes keep page 0). Alternative: change `ShowPage(0)` in
  `DevClipboard`; rejected, Jalil's file. The tutorial's step "turn the page" compares with the page at its start, so
  it still works.
- **Setup**: `PatientViewReminderSetup` and the start page in `Assets/Hospital/Editor/AiTalk`, called from
  `LiamPrototype1Setup` after the briefing and the patient file page, so Prototype1 gets them on every rebuild.

## Risks / Trade-offs

- [The reminder annoys a student who chose not to switch] → max 2, only 6 s, small at the controller, never in the
  patient view.
- [The trust drop is noisy in the first turn] → compare only with a previous turn of this conversation.
- [Two highlights on Y at once during the tutorial] → the reminder only listens during a conversation with the
  patient, the tutorial runs before the shift.
