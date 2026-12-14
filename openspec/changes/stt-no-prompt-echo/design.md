# Design

## Context

`SpeechToText.transcribe_detailed` builds `"A nurse talks to a patient in hospital. Words: <hints>."` as
`initial_prompt` and passes the hints as `hotwords`. `vad_filter=True` is on, but short noise still passes. Whisper is
known to write its prompt back on (near) silence. The server already has a silent path for unwanted transcripts: the
echo guard (`echo_of`, `{"echo": true}`), which Unity ignores (`AiTalkClient.SendAudio`, `AiNpc.Apply`).

## Decisions

1. **Prompt = hint words only.** `"Words: Emma, antibiotics, Liam."`. The fixed sentence gave context but is the main
   thing echoed back, and the hint words carry the useful part (names, medical words).
2. **Drop no-speech segments.** Whisper's own rule: a segment with `no_speech_prob > 0.6` and `avg_logprob < -1.0` is
   silence. Thresholds in `config.json` (`stt_no_speech_prob`, `stt_no_speech_logprob`) so they can be tuned without
   code.
3. **Phantom check on the server** (`is_phantom(transcript, hint_words)` in `speech.py`, used in `server.py` before the
   echo check): normalise to lower-case words; the transcript is a phantom when it is similar (> 0.85) to the old fixed
   sentence or to the prompt, or when every word is a hint word or a filler ("words", "a", "the", "and"). Reuses the
   echo response with an extra `phantom: true`; `session.phantoms` keeps `{time, transcript}`.
4. Not chosen: raising `stt_min_words` (would also drop real short answers like "Okay, I see") or dropping the prompt
   entirely (names like Emma and the nurse's name were misheard before the hints were added, 2026-11-23).

## Data

`config.json`: `stt_no_speech_prob` (0.6), `stt_no_speech_logprob` (-1.0). No scenario data changes.

## Risks

- A student who only says a name ("Emma?") is ignored. Acceptable: one word is already below `stt_min_words` (2).
- Without the context sentence, recognition of normal speech could get a bit worse. Check with `test_audio.py` on the
  recorded fixtures before and after.
