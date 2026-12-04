# Tasks

## 1. Server: days as data

- [ ] 1.1 Engine: load the optional `days` block, draw or parse a day, build the overlay (opening, persona, label effects, final phase labels, band emotions, extra facts, worry fact with its tier, hint and the per-day `helped_with_worry` description); verify with new tests in `tests/test_engine_rules.py` (forced day changes the opening and the final condition, no `days` = unchanged scenario, worry fact locked until open question + trust)
- [ ] 1.2 Server: `GET /scenarios/{id}/meta?day=` returns `day` and the night notes in the case text; `avoid_worry` never draws the previous worry; the case text uses the mood's `case_today` line and the neutral goal line; `POST /session/start` accepts `day`; session log and debrief include `day`; verify with a test that starts a session with `day=angry+nauseous+dog` and reads it back, including `worry_discovered`, from `transcript()`
- [ ] 1.3 `disappointed_patient.json`: add `reassured` and `helped_with_worry` labels and the `days` block (3 moods, 4 bodies, 4 worries, openings, notes, clues, per-mood feedback of rubric item 1); verify `run_label_tests.py` still passes and add 3 `reassured` lines and 2 `helped_with_worry` lines per worry to `tests/disappointed_patient.jsonl`
- [ ] 1.4 Run `test_conversation_length.py` with a good path per mood (live with Ollama) and verify each needs at least 10 turns and ends resolved; angry path: no swearing in replies
- [ ] 1.5 Live test per worry (with Ollama): only closed questions never reveal the worry, an open question at trust 50 does, help for the worry ends the conversation resolved
- [ ] 1.6 Update `Tools/AiServer/README.md` (days block, `day` parameter) and verify the documented example request works

## 2. Unity: send the day and show the clues

- [ ] 2.1 `AiTalkClient`/`AiNpc`: fetch meta with `day=random` (or `AiTalkSettings.ForceDay`), keep the day, send it at start, draw a new one on Restart; `AiTurn`/`AiScenarioMeta` get `day`; verify in an EditMode test that the start request carries the day
- [ ] 2.2 `PatientDayClues` + `PatientPovSetup` builds the clue props in room 1A (tray with breakfast, tray pushed away, curtains, lamp), one line in `Prototype1SceneBuilder` after Jalil's OK; verify in Play mode that each forced mood shows its clues
- [ ] 2.3 `BirthdayCard` also opens on `helped_with_worry`; verify in the existing debrief smoke test
- [ ] 2.4 Play mode smoke test `RunPrototype1` per forced mood (with the real AI server): clipboard shows the notes, clues match, opening matches the mood
- [ ] 2.5 Update `ARCHITECTURE.md` (new section: patient day, with the worries) and the `Status` in `CLAUDE.md`

## 3. Checks

- [ ] 3.1 `openspec validate --all --strict` passes
- [ ] 3.2 Batchmode compile check without errors; say explicitly whether it was tested on the Quest 3 (expected: only Editor and Quest Link, AI server on the laptop)

## Workflow follow-up

- Update roadmap item 5 (Status, Change) and ask the content expert to review the day texts.
- Archive the change after Liam's test.
