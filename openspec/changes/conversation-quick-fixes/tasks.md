# Tasks

## 1. Baseline

- [x] 1.1 Make sure `Tools/AiServer/.venv` exists on this pc (README: `python -m venv .venv`, `pip install -r
  requirements.txt`) and Ollama serves `qwen3.5:4b`; verify with `.venv\Scripts\python -c "import pydantic, engine"`
  in `Tools/AiServer` and `ollama list`
- [x] 1.2 Add the echo sentence to `tests/disappointed_patient.jsonl` (`"What's the point? I just want to stay in bed and
  go home."`, expect no labels, forbid `offered_alternative_connection`) and the overlap sentence ("I can see you're
  really sad and disappointed. That must be hard.", expect `named_emotion`, forbid `named_emotion_partial`); verify the
  file still parses (`run_label_tests.py` starts)
- [x] 1.3 Run `.venv\Scripts\python tests\run_label_tests.py` BEFORE any code change and write the result (number
  wrong, which lines, classifier calls per sentence) under "Baseline" in `ARCHITECTURE.md` section 42 (new section
  "Snelle fixes in het gesprek")

## 2. Echo guard

- [x] 2.1 `server.py` `/turn/audio`: before `run_turn`, compare the transcript with the opening and the patient's last two
  replies (design decision 1, `echo_threshold` in `config.json`, default 0.85, at least 5 words); return `{"echo": true,
  "transcript", "timings_ms"}` and append `{time, transcript, line}` to `session.echoes`; add `echoes` to
  `Engine.transcript`. Verify with a new `tests/test_quick_fixes.py` (FakeLlm, no Ollama): the opening line as transcript
  is an echo, "You just want to go home, and today feels pointless?" is not
- [x] 2.2 Unity (Liam's `Assets/Hospital/Scripts/AiTalk`): `AiTurn.echo` and `[NonSerialized] ignored` in
  `AiTalkData.cs`; `AiTalkClient.SendAudio` returns an ignored turn for `echo`; `AiNpc.Apply` returns early for an
  ignored turn (no clip, no `TurnApplied`, status back to listening). Verify with an EditMode test that an ignored turn
  does not raise `TurnApplied` and does not change `Anger`/`Trust`
- [x] 2.3 `VoiceActivityTalk` (Jalil): log a warning when the server reports an echo, with the seconds since
  `_npc.IsSpeaking` turned false; reproduce on the laptop with speakers (not a headset) and note the cause in
  `ARCHITECTURE.md` 42; if the cause is the output latency, raise `_afterPatientSeconds` and verify that the opening is
  no longer sent (no `echoes` entry in the session file after three starts)

## 3. Never X for the nurse

- [x] 3.1 `engine.py` `_content_problem`: remove the `Mr. X` / `Mister X` exceptions, ignore `X-ray`; add the Python repair
  of a vocative X before the check (design decision 2). Verify in `tests/test_quick_fixes.py`: "I was a baker, Mr. X.
  Now I can't do anything." becomes "I was a baker. Now I can't do anything.", "Thank you, nurse X." loses the X, "They
  took an X-ray" passes unchanged, "Mr. X told me" is still rejected

## 4. Critical reaction per day

- [x] 4.1 `disappointed_patient.json`: make the default `critical_reaction` of `false_discharge_promise` neutral (no party,
  for example "Home? Can you even promise me that?"); add `critical_reactions` per worry (birthday keeps the party line,
  dog, wife_dementia, losing_leg get their own line) and `critical_emotion` per mood (sad: Sad, afraid: Worried, angry:
  Angry). Mark them in a `note` as written by Claude, to be reviewed by the content expert
- [x] 4.2 `engine.py`: `Scenario.with_day` copies the worry's `critical_reactions` and the mood's `critical_emotion` onto
  the label; `run_turn` step 2b uses the worry line only when `session.worry_discovered` is set. Verify in
  `tests/test_quick_fixes.py`: a dog day before discovery gets the neutral line without "party" or "Max", after
  discovery the dog line; an angry day reacts with Angry; a scenario without days keeps its old reaction

## 5. Reactions to insults and off-topic talk

- [x] 5.1 `disappointed_patient.json`: add `reactions` (`unsafe`, `off_topic`, at least four lines each) and per-mood
  overrides in `days.moods.<mood>.reactions` plus `reaction_emotion`; note that they need the content expert's review
- [x] 5.2 `engine.py` `run_turn` step 2: pick a line from `reactions` (mood override first) that differs from the
  patient's previous line; without `reactions` keep `sc.fallback_line()`; escalation keeps the actor path. Verify in
  `tests/test_quick_fixes.py`: two insults in a row give two different unsafe lines, off-topic gives an off-topic line,
  `angry_daughter.json` (no `reactions`) still uses its fallback lines

## 6. Animation from the emotion

- [x] 6.1 `engine.py`: remove `animation` from `ActorOutput` and from the actor prompt; set it in `_act` from
  `emotion_to_animation` and the band; `warm_up` uses the new schema. Verify in `tests/test_quick_fixes.py` with FakeLlm
  that a reply without `animation` validates and gets `Laying`, and that the turn notes have no "does not fit band"
  line for the animation; run `tests/test_engine_rules.py` and `tests/test_natural_replies.py` (both must still pass)

## 7. Stronger label replaces a weaker one

- [x] 7.1 `disappointed_patient.json`: add `replaces` to `named_emotion` (`named_emotion_partial`) and to
  `helped_with_worry`, `offered_alternative_connection`, `motivated_small_step` (`offered_support`)
- [x] 7.2 `engine.py` `_filter_labels`: drop a label that another label of the same sentence replaces, before
  `max_labels_per_turn`, with a note. Verify in `tests/test_quick_fixes.py`: `["named_emotion", "named_emotion_partial"]`
  becomes `["named_emotion"]` and `label_counts` has no `named_emotion_partial`

## 8. Quote clean-up

- [x] 8.1 `engine.py` `_classify`: clean the quote, then match it (exact, then the longest shared run of 3+ words, then
  the whole sentence with the existing note); remove the second classifier call for the quote (design decision 7).
  Verify in `tests/test_quick_fixes.py` with the two logged cases (`hurts a lot. What is on your mind?"}**...` and
  `get you something to drink first. How does that sound?"}**<br>...`) that the quote is clean and the FakeLlm was
  called once

## 9. Integration and documentation

- [x] 9.1 Run `tests/run_label_tests.py` AFTER the change and add the result next to the baseline in `ARCHITECTURE.md` 42
  (no new wrong lines compared with the baseline; the echo and overlap lines pass)
- [x] 9.2 Run `tests/run_playthroughs.py` (live, Ollama) and `tools/session_report.py` on the result; verify no
  "does not fit band" animation notes, no X in any reply, at most one classifier call per turn for the quote
- [x] 9.3 Write `ARCHITECTURE.md` section 42 (Dutch): echo guard (server and Unity), X repair, critical reaction per
  day, reaction lines, animation from the emotion, `replaces`, quote clean-up, where the data lives, baseline and result
- [x] 9.4 Update `Tools/AiServer/README.md` with the new scenario keys (`reactions`, `reaction_emotion`,
  `critical_reactions`, `critical_emotion`, `replaces`) and `echo_threshold`
- [x] 9.5 Jalil runs the Play mode smoke test `RunPrototype1` himself (with the live server) and notes the result; it is
  not run in the build session (token cost)
- [x] 9.6 Batchmode compile check with Unity 6000.3.9f1 (CLAUDE.md command) and verify `build.log` has no compile errors;
  state explicitly in the final report that this change was not tested on the Quest 3 (the AI server runs on the
  laptop, play over Quest Link)

## Workflow follow-up

- Update `openspec/ROADMAP.md` (Status and Change columns) and the Notion task when this change is started and archived.
- Ask the content expert to review the new reaction lines and critical reactions before the lector playtest.
- Archive the change after Jalil's playtest.
