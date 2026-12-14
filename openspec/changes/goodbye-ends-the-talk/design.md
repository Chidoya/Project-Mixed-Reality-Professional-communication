# Design

## Context

- `Engine._advance_phase`: entering a phase with `"terminal": true` sets `session.ended` (END -> `resolved`).
- `needs.py` keeps per need `status` (`open`, `hidden`, `partly`, `met`); every need has a short `note_en`
  ("Name the feeling he shows", "Ask about what he hints at" for the worry). Bedside events also meet needs
  (`events_any`).
- Unity: `AiNpc.Apply` plays the reply and raises the end after the clip; `PrototypeFlow` (Jalil) shows the ending card
  and sends the player to the doctor. The Goal page is the old Case page (`DevClipboard._caseBody`, text from the
  scenario's `case` + night notes); `PatientFilePageSetup` (Liam) arranged the pages.

## Decisions

1. **Opt-in:** `"end_on_goodbye": true` in the scenario. Then entering END sets `session.settled_turn` and a note, not
   `ended`. Other scenarios are unchanged.
2. **Goodbye detection:** common label `said_goodbye` ("takes leave of the patient: goodbye, see you later, I'll come
   back later, take care"), confirmed in Python: one of `rules.goodbye_words` and none of `rules.goodbye_not_if`
   ("right back", "in a minute", "a moment", "with your"). Python alone also counts when the model misses the label but
   the sentence ends with a goodbye word. The label has no tension or trust effect.
3. **His goodbye:** an actor note for that turn ("The nurse is leaving: say one short goodbye in your mood, no question.");
   after his reply `session.ended` = `resolved` if every checklist need is `met`, else `goodbye`.
4. **Checklist data:** `meta.checklist` = needs in priority order (`{id, text}` from `note_en`, the worry included) plus
   `{id: "goodbye", text: case.goodbye_line}`; every turn and event result has `checklist_done` (ids with status
   `met`, plus `goodbye` at the end). Unity never decides a need itself.
5. **Unity checklist** (`NeedsChecklist`, Liam, on the Goal page): rows of TMP text built from the meta; on
   `AiNpc.TurnApplied` (turns and events) a newly done id draws an Image line over its text (width 0 -> text width in
   0.35 s) and plays the pen clip once. Above the checklist the task line, below it the night notes (the rest of
   `case`); the six steps are removed from `case.lines`.
6. **Pen sound:** generated once by `Tools/AiServer/tools/gen_pen_sound.py` (short filtered noise strokes) into
   `Assets/Hospital/Audio/Clipboard/PenStrike.wav`; replaceable by a real recording later.
7. **Ending card (Jalil's `PrototypeFlow`):** a `goodbye` branch (title "CONVERSATION FINISHED", grey, "You said goodbye.
   The doctor wants to hear how it went.") and a new resolved text ("You said goodbye after helping with what he needed
   today."). Only serialized fields and one branch; Jalil is told.
8. Not chosen: ending on the small step plus an automatic action (the student would do nothing), or blocking goodbye
   until all needs are met (Liam chose: allowed, the debrief shows it).

## Data

- Scenario JSON: `end_on_goodbye`, `rules.goodbye_words`, `rules.goodbye_not_if`, `case.goodbye_line` ("Say goodbye"),
  `goodbye_note` (actor), `case.lines` without the six steps.
- `labels_common.json`: `said_goodbye`.
- Inspector: `NeedsChecklist` (pen clip, line colour, draw seconds), `PrototypeFlow` ending texts.

## Risks

- A goodbye in the middle ("see you later") ends the talk: covered by `goodbye_not_if` and label tests.
- Tests that expect `resolved` at END (`test_conversation_length.py`, playthroughs, smoke test Prototype1) need a
  goodbye line at the end.
