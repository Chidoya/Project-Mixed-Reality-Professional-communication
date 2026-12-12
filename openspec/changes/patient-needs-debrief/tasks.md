# Tasks

## 1. Preparation

- [ ] 1.1 Verify that `conversation-quick-fixes` is built on this branch (echo guard, `replaces`, quote clean-up,
  animation from emotion) by running its `tests/test_quick_fixes.py`; agree with Liam who builds this change and set the
  Notion task to In progress
- [ ] 1.2 Make a test fixture `Tools/AiServer/tests/fixtures/dog_day_2026-12-08.json` from session `28787386a775`
  (day, opening, and per turn: student text, labels, reply, mood_now, too_early, before/after) since `sessions/` is not in
  Git; verify it loads with `json.load`

## 2. Needs and cues (server)

- [ ] 2.1 Add the needs data to `disappointed_patient.json` (design decision 1): base needs `feel_heard`, `know_why`,
  `something_to_do`; body needs for `high_pain`, `bad_night`, `nauseous`; one hidden need per worry (birthday also met by
  `offered_alternative_connection`); `feeling_words` and `feeling_clue_en` per mood; mark all texts as written by Claude,
  to be reviewed. Verify the JSON loads in `Scenario.load` and `with_day` for all 3 x 4 x 4 mood/body/worry combinations
- [ ] 2.2 New `Tools/AiServer/needs.py` with `needs_for`, `update_after_student`, `cue_in_reply` and `replay(log)` (rebuild
  the needs from a logged conversation). Verify with new `tests/test_needs.py` (no Ollama): the afraid+high_pain+dog day
  has the five needs of the spec; "I can see you're really sad" on an afraid day is partly with named word "sad"; "You
  seem really worried" is met; the dog cue followed by "Who's Max?" is followed, by a birthday question is missed
- [ ] 2.3 `engine.py`: `session.needs`, calls in `run_turn` (after `_apply_labels`), `_finish` (cue in the reply),
  `apply_event` (bedside events) and the opening; each turn log gets `needs` (what changed); `Engine.transcript` keeps
  `needs`. Verify in `tests/test_needs.py` with FakeLlm that a three-turn conversation logs met, partly, cue and missed in
  the right turns, and that an `angry_daughter` session has no `needs` key
- [ ] 2.4 `tools/session_report.py`: show per need its status, cues followed and missed. Verify on the fixture
  converted to a session file

## 3. The patient speaks from his needs (server)

- [ ] 3.1 `engine.py` `_act`: replace the tension and trust numbers by the band instruction and `rules.trust_words`, add the
  open needs and at most one "This turn" line (design decision 3). Verify in `tests/test_needs.py` by capturing the
  FakeLlm system prompt: no "/100", the open needs are there, a met need gives its `when_met` line, an actor note
  suppresses the "This turn" line, two quiet replies on a high-pain day give the pain `cue_note`
- [ ] 3.2 Add three `examples` per mood (and `persona.examples`) to `disappointed_patient.json` and put them in the
  prompt. Verify in `tests/test_needs.py` that an angry day's prompt has the angry examples only
- [ ] 3.3 Run `tests/test_engine_rules.py`, `tests/test_natural_replies.py`, `tests/test_understood.py` and
  `tests/test_quick_fixes.py`; all must pass

## 4. Scoring by levels (server)

- [ ] 4.1 `debrief.py`: `levels`, `caps` and the condition keys of design decision 5, evidence per level, level and cap
  texts; items with `scoring` keep the old path. Verify in new `tests/test_debrief_levels.py` (no Ollama): each condition
  key on a small hand-made log, a cap lowers a score and gives its text, an old-format item scores as before
- [ ] 4.2 Rewrite the rubric of `disappointed_patient.json` as levels (the nine items of design decision 5, max 18; item 7
  becomes "Picks up his hints" with `criterion_nl` "Pikt zijn signalen op"); keep `feedback`, `feedback_en` and
  `better_phrase` per item and add the day rubric texts per mood where they exist. Verify in `tests/test_debrief_levels.py`:
  silence scores 0/18; the fixture of 1.2 scores item 1 = 1, item 5 <= 1, item 7 <= 1 and a total below 18; a scripted
  good conversation on a dog day that asks about Max and arranges help scores 18/18
- [ ] 4.3 Run the other scenarios' debrief on a short FakeLlm conversation each and verify their scores and keys are the
  same as before the change (`angry_daughter`, `doctor_and_family`, `poor_prognosis`, `aggressive_patient`)

## 5. Feedback points (server)

- [ ] 5.1 `debrief.py`: candidates, `debrief.improve_priority`, `debrief.praise_priority`, `debrief.templates_en`, better
  phrase and `note_en` per point (design decision 6); `feedback_points` in the debrief result. Verify in
  `tests/test_debrief_levels.py`: the fixture's point to improve is the missed dog cue with turn 4 and a better phrase
  about Max; a wrong-feeling case names "sad" and "afraid" and the clue; no praise without evidence; at most three points;
  every `note_en` has at most eight words
- [ ] 5.2 Add the templates, priorities, notes and better phrases to `disappointed_patient.json` (English, marked for
  content review)
- [ ] 5.3 `server.py` `/session/{id}/debrief`: render `text_en` and `better_phrase` of each point with
  `debrief.doctor_voice` and `debrief.doctor_length_scale` (cached), keep the text when rendering fails. Verify with a
  live server: `POST /session/{id}/debrief` returns points with non-empty `audio_wav_base64`, and the request takes less
  than 5 s on this pc (write the time in the report)

## 6. Unity: the doctor uses the points (Liam's area)

- [ ] 6.1 `AiTalkData.cs`: `AiFeedbackPoint` and `AiDebrief.feedback_points`; `DebriefData`: `Points` with decoded clips.
  Verify with an EditMode test in `Assets/Hospital/Editor/Debrief/Tests/DebriefDataTests.cs` that a JSON with two points
  gives two `Points` in order with their notes, and a JSON without points gives none
- [ ] 6.2 `DebriefDirector.FeedbackStep`: play the points when present (intro line, live clip, note with the kind's colour,
  pointer to the point's turn, first better phrase), otherwise the current code. `MemoryStep`: critical turn, else the
  improve point's turn, else `MostImportant()`, with the point's better phrase. Verify with an EditMode test on the point
  selection and the memory turn
- [ ] 6.3 `Assets/Hospital/Data/Debrief/DebriefLines_Scenario1.json`: note for item 7 ("Pick up his hints" / "You picked up
  his hints"); run `tools/gen_doctor_lines.py --only-missing` and `ProCommVR > Liam > Debrief > Import Doctor Lines` so
  the fallback clips match the new item 7 texts; verify no "recorded for another text" warning for item 7

## 7. Integration and documentation

- [ ] 7.1 Run `tests/run_label_tests.py` (no new wrong lines compared with the result of `conversation-quick-fixes`) and
  `tests/run_playthroughs.py` (live); with `tools/session_report.py` verify that good scripts score higher than mediocre and
  bad ones, that no conversation without any effort scores above 0, and how often a "This turn" cue nudge was used; write
  the score distribution and the actor time before and after in `ARCHITECTURE.md` 43
- [ ] 7.2 Write `ARCHITECTURE.md` section 43 (Dutch): needs and cues, the actor prompt, rubric levels and condition keys,
  feedback points, live doctor voice, Unity flow, where the data lives, and the theory (VR-CoDES, NURSE, feed back and
  feed forward)
- [ ] 7.3 Update `Tools/AiServer/README.md` with the new scenario keys (`needs`, `feeling_words`, `feeling_clue_en`,
  `examples`, `levels`, `caps`, `debrief.templates_en`, `debrief.improve_priority`, `debrief.praise_priority`,
  `debrief.doctor_voice`, `rules.trust_words`)
- [ ] 7.4 Jalil runs the Play mode smoke tests `RunPrototype1` and the debrief test himself with the live server and
  notes the result; they are not run in the build session (token cost)
- [ ] 7.5 Batchmode compile check with Unity 6000.3.9f1 (CLAUDE.md command) and verify `build.log` has no compile errors;
  state explicitly in the final report that this change was not tested on the Quest 3 (the AI server runs on the laptop,
  play over Quest Link)

## Workflow follow-up

- Update `openspec/ROADMAP.md` (Status and Change columns) and the Notion task when this change is started and archived;
  roadmap 4 can then be filled in as data.
- Ask the content expert or a nursing teacher to review the needs, cue and feeling words, examples, rubric levels,
  templates and better phrases before the lector playtest.
- Archive after Jalil's and Liam's playtest; afterwards consider needs for the other four scenarios.
