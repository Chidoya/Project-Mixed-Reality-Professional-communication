# Tasks

## 1. Server: goodbye ends the talk

- [x] 1.1 `labels_common.json`: `said_goodbye`; scenario: `end_on_goodbye`, `rules.goodbye_words`,
  `rules.goodbye_not_if`, `goodbye_note`, label in the scenario's `labels` without effect
- [x] 1.2 `engine.py`: END with `end_on_goodbye` -> `settled_turn` + note, not ended (design 1)
- [x] 1.3 `engine.py`: goodbye detection (design 2), his goodbye and the end reason (design 3)
- [x] 1.4 Label tests: "Goodbye, take care." / "I'll come back later this afternoon, bye." (said_goodbye),
  "I'll be right back with your water." / "Hello, I'm Sam." (no said_goodbye); baseline first

## 2. Server: checklist

- [x] 2.1 `meta.checklist` and `checklist_done` in turn and event results (design 4); `case.lines` without the six steps,
  `case.goodbye_line`
- [x] 2.2 FakeLlm test `tests/test_goodbye.py`: yes to sit up does not end; the event after it is applied; goodbye with
  all needs met -> resolved; early goodbye -> goodbye with open needs in the debrief; "right back" does not end;
  checklist ids and done ids follow the needs; another scenario without needs still ends at END
- [x] 2.3 Update `test_conversation_length.py` and `tests/playthroughs.json` (round1, video call and the resolving ones
  end with a goodbye line; expect the end reason); all server tests; all playthroughs with Ollama

## 3. Unity

- [x] 3.1 `AiTalkData.cs`: `checklist` in the meta, `checklist_done` in `AiTurn`
- [x] 3.2 `tools/gen_pen_sound.py` -> `Assets/Hospital/Audio/Clipboard/PenStrike.wav`
- [x] 3.3 `NeedsChecklist` (design 5) and its editor setup on the Goal page (Prototype1, next to `PatientFilePageSetup`)
- [x] 3.4 `PrototypeFlow` (Jalil): `goodbye` ending card and the new resolved text (design 7); note for Jalil
- [x] 3.5 EditMode test: a turn with a new done id strikes that row once and plays the clip once; the hidden worry row
  shows only its `note_en`
- [x] 3.6 Play mode smoke test (`RunPrototype1` or a new run): the talk goes on after yes, a goodbye ends it, the ending
  card shows

## 4. Docs and check

- [x] 4.1 `ARCHITECTURE.md` section 45: goodbye and checklist
- [x] 4.2 Unity batchmode compile check
- [ ] 4.3 Not tested on the Quest 3 by Claude: Liam plays a whole talk (strike + pen sound, goodbye, ending card)
