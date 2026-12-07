# Tasks

## 1. Engine

- [x] 1.1 `rules.repeat_factors`: count labels per session, scale only the helpful part, actor line when the factor is 0; verify with tests in `tests/test_engine_rules.py`
- [x] 1.2 `rules.too_early` plus mood `too_early`: no effect, not in `labels_ever`, not for this turn's phase condition, actor line, `too_early` in the turn result; verify with tests
- [x] 1.3 `rules.variation`: offsets per phase at session start, saved in the transcript, `Engine.vary` switch; verify with a test (offsets in range, never fewer turns)
- [x] 1.4 `days.persons` as fourth day part; `with_day` appends persona of body, worry and person and accepts fact objects with a tier; verify that a three-part forced day draws a person and the id has four parts

## 2. Data

- [x] 2.1 `disappointed_patient.json`: repeat factors, too-early map (base and angry), variation, stronger mood effects, 5 persons, new goal list on the case
- [x] 2.2 Update `Tools/AiServer/README.md` (new rules and `persons`)

## 3. Checks

- [x] 3.1 All Tools/AiServer tests pass; live run of `test_conversation_length.py` with Ollama: a good path per mood still ends resolved
- [x] 3.2 Update `ARCHITECTURE.md` (section on the patient day) and the roadmap (item 7)
- [x] 3.3 `openspec validate --all --strict` passes
- [x] 3.4 Unity: no code change (C# `AiDay.Worry` still reads the third part of a four-part id); batchmode compile check not needed. Not tested on the Quest 3 (AI server on the laptop, Editor or Quest Link only)
