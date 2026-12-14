# Tasks

## 1. Scenario data (`Tools/AiServer/scenarios/disappointed_patient.json`)

- [x] 1.1 Persona and facts: he knows the diagnosis from the doctor (fact 1 "the doctor told me this morning ...")
- [x] 1.2 `needs[know_why]`: `you`, `cue_note` (three questions, never "what is wrong"), `cue_words` (drop "nobody
  tells", "nobody explains", "wrong with"; add "so long", "serious", "bad", "worse"), `partly_by` + `asked_what_he_knows`,
  `missed_en`, `unmet_en`, `better_phrase`, `note_en`, a `note` that the texts are by Claude
- [x] 1.3 Labels: widen `explained_why_staying` description + example; add `asked_what_he_knows` (description, example,
  tension -3, trust +4, `moment_en` "You first asked what he already knew"); add it to the B1 `or_condition` list
- [x] 1.4 Days: new openings afraid + angry, afraid `persona[0]` and `examples[0]` without "nobody explains"
- [x] 1.5 `rules.understood.note_by_mood`: "explained his illness" instead of only "why you have to stay"
- [x] 1.6 Rubric item 3: criterion, criterion_nl, feedback/feedback_en 0/1/2, better_phrase

## 2. Unity

- [x] 2.1 `InnerVoiceLines.asset` worry `losing_leg`: new line + clip via `tools/gen_inner_voice.py`
- [x] 2.2 Check whether item 3 texts use recorded clips in `DebriefVoiceLibrary_Scenario1`; if so regenerate with
  `tools/gen_doctor_lines.py` (yes: `s1_item3_*` regenerated with `--only-missing`, imported with `DebriefAssets.ImportMenu`;
  the pager and granddaughter clips it also rewrote were restored)

## 3. Tests

- [x] 3.1 Label tests (`tests/disappointed_patient.jsonl`): 3 lines for `asked_what_he_knows`, 3 for the wider
  `explained_why_staying` ("why so long", "is it serious", "why the drip"), 2 negatives (generic open question)
- [x] 3.2 New `tests/test_knows_diagnosis.py` (no Ollama): no day opening or example contains "nobody tells"; the
  know_why `cue_note` forbids "what is wrong"; `asked_what_he_knows` gives partly, `explained_why_staying` gives met;
  checklist shows "Help him understand his illness"
- [x] 3.3 Run all server tests, label tests and playthroughs (`run_playthroughs.py`); compare with the stand before
  (server tests all pass, `test_needs` and `test_playtest_2026_12_14` updated to the new behaviour; labels 54/55, the
  one miss is an insult line that also failed before; playthroughs 20/20 after the two opening expectations changed)
- [x] 3.4 Unity batchmode compile check + EditMode tests (PatientPov inner voice tests) (0 compile errors, EditMode
  75/78: the 3 `UWardSceneTests` fail on `RenderTexture.Create` under `-nographics`, not this change)

## 4. Docs

- [x] 4.1 `ARCHITECTURE.md` playtest-feedback section: he knows the diagnosis, new label
- [x] 4.2 ROADMAP row 44 status + change, Notion note Roadmap 44
- [ ] 4.3 Not tested on the Quest 3 by Claude: Liam tests over Quest Link (afraid and angry day: the opening and his
  question show he knows; "What did the doctor tell you?" gets a right answer)
