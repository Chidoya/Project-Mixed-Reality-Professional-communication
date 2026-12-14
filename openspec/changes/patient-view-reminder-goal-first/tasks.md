# Tasks

## 1. Patient view reminder (45)

- [ ] 1.1 `PatientViewReminder` in `Assets/Hospital/Scripts/AiTalk`: turns, trust drop, max per conversation, skip after
  a switch or when `WhyNot()` is not null, hide after `ShowSeconds` or on `PovChanged`; all numbers and the text in the
  inspector. Verify: batchmode compile check without errors.
- [ ] 1.2 `PatientViewReminderSetup` (own highlight + label on the left controller, wiring to `AiNpc` and
  `PovController`), called from `LiamPrototype1Setup`; rebuild Prototype1. Verify: the scene has one reminder, wired.

## 2. Goal page first (46)

- [ ] 2.1 `ClipboardStartPage` (page name "Goal") on the clipboard: shows it at the start and when the shift starts;
  added by the setup. Verify: compile check, and the rebuilt Prototype1 has it on `DevClipboard`.

## 3. Tests and docs

- [ ] 3.1 EditMode tests for the reminder rules (after 3 turns, earlier on a drop of 10, not after a switch, max 2,
  hides after the time, new conversation resets) and for the start page (Goal found, name missing keeps page 0).
  Verify: all EditMode tests pass in batchmode.
- [ ] 3.2 Play mode smoke test in Prototype1: start the shift, the clipboard shows Goal; three turns without Y light up
  Y. Verify: `PlayModeSmokeTest` passes.
- [ ] 3.3 `ARCHITECTURE.md` (new section for both), `docs/STATUS.md`, roadmap 45 and 46. Verify: `openspec validate
  patient-view-reminder-goal-first --strict` is valid.
- [ ] 3.4 Final batchmode compile check. Not tested on the Quest 3 by Claude: Liam tests on the headset (reminder visible
  and not annoying, buzz felt, Goal page at the start, 72 fps).

## Workflow follow-up

- Tell Jalil: Prototype1 rebuilt; his `PovController`, `DevClipboard` and `AiShift` are only used, not changed.
- After Liam's test: archive the change, ask before pushing.
