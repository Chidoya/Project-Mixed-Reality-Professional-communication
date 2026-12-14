# Tasks

## 1. Baseline

- [x] 1.1 Run `test_audio.py` on the fixtures in `tests/audio` BEFORE the change and note the transcripts (to compare
  after task 2)

## 2. Speech recognition

- [x] 2.1 `speech.py`: initial prompt only `"Words: <hints>."`; drop segments with `no_speech_prob` above
  `stt_no_speech_prob` and `avg_logprob` below `stt_no_speech_logprob` (new keys in `config.json`)
- [x] 2.2 `speech.py`: `is_phantom(transcript, hint_words)` (design decision 3)
- [x] 2.3 `server.py` `/turn/audio`: phantom check before the echo check, answer `{"echo": true, "phantom": true,
  "transcript", "timings_ms"}`, append to `session.phantoms`; `engine.transcript` saves `phantoms`

## 3. Tests

- [x] 3.1 New `tests/test_stt_phantoms.py` (no Ollama): "A nurse talks to a patient in hospital." and "Antibiotics,
  Emma." are phantoms, "You need the antibiotics through the drip for a few more days." and "Okay, I see." are not;
  `/turn/audio` with a phantom transcript (stub STT) logs no turn and keeps the meters
- [x] 3.2 `test_audio.py` again on the fixtures: no real sentence lost compared to 1.1 (done with a direct
  `SpeechToText` bench on the fixtures plus Piper sentences, silence and noise; without the context sentence "ward"
  became "word", fixed with `stt_base_vocabulary` in `config.json`)
- [x] 3.3 Run the existing server tests (`tests/test_quick_fixes.py`, `tests/test_playtest_2026_12_14.py`)

## 4. Docs and check

- [x] 4.1 `ARCHITECTURE.md`: new section 45 "Playtest-feedback 2026-12-14" with the cause (prompt echo, 9/34 turns)
  and the fix
- [x] 4.2 Unity batchmode compile check (no C# changes expected; confirms nothing else broke): 0 errors, 2026-12-14
- [ ] 4.3 Not tested on the Quest 3 by Claude: Liam tests over Quest Link (stay silent 10 s near the patient: no reply)
