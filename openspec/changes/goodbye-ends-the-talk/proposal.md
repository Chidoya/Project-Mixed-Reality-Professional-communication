# Proposal

## Why

As soon as the patient says yes to a small step (sit up, water, the tablet), the phase becomes END, the conversation
ends as resolved and two seconds later the screen goes black: the step itself never happens. Liam's playtest of
2026-12-14 ended like that ("I'll help you sit up" -> accepted -> end), and the playthroughs "round1 sad day" and
"video call" fail on it. A real conversation does not end because the patient agreed to something; it ends when the
nurse takes leave. With several patients per shift, closing a talk well is a skill of its own (roadmap 41).
The player also cannot see what the patient still needs: the Goal page lists six generic steps that never change
(roadmap 39).

## What Changes

- **Goodbye ends the talk.** Reaching END no longer ends the conversation: he is settled, the talk goes on, bedside
  actions still work. The conversation ends when the student takes leave ("Goodbye", "I'll come back later", "Take
  care"): a new generic label `said_goodbye`, confirmed in Python. He answers with a short goodbye in his mood, then the
  conversation ends and the player goes to the doctor as now.
- **End reason:** `resolved` when every need on the checklist is met, otherwise `goodbye`. Saying goodbye early is
  allowed; the debrief already names the needs that stayed open. Holding B, a critical error and escalation stay as
  they are.
- **Checklist of his needs on the Goal page.** The Goal page shows his needs of the day as a checklist, using the
  existing short text of each need (`note_en`: "Name the feeling he shows", "Explain why he stays", "Ask about his pain",
  "Ask about what he hints at" for the hidden worry, without telling it), plus "Say goodbye" last. A need the server sees
  as met is struck through: a pen line is drawn over it with a pen sound. The six generic steps leave the Goal page.
- Opt-in per scenario (`end_on_goodbye`): the four other scenarios, which have no needs, keep their current ending.

## Capabilities

### New Capabilities

### Modified Capabilities
- `ai-conversation`: how a conversation ends (goodbye instead of the END phase, new end reason `goodbye`).
- `task-clipboard`: the Goal page holds a live checklist of the patient's needs.

## Impact

- Server (Liam): `engine.py` (END not terminal with `end_on_goodbye`, goodbye detection, end reason, checklist in the
  meta and in every turn and event result), `labels_common.json` (`said_goodbye`), `disappointed_patient.json`
  (`end_on_goodbye`, goodbye words, case lines without the six steps), tests and playthroughs.
- Unity (Liam): `AiTalkData.cs` (checklist in meta and turn), new `NeedsChecklist` on the Goal page (rows, drawn line,
  pen sound), editor setup next to `PatientFilePageSetup`, a generated pen sound under `Assets/Hospital/Audio`.
- Unity (Jalil): `PrototypeFlow` gets an ending card for `goodbye` and a new text for `resolved` ("He agreed to try a
  small step" no longer fits). Small, but Jalil must be told. Scene: Prototype1 (Goal page of the clipboard, ending
  card texts).
- Texts: the checklist uses the existing `note_en` texts; new are "Say goodbye", his goodbye instruction and the two
  ending card texts (written by Claude, to be reviewed by the content expert).
