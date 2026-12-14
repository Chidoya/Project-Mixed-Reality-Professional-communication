# Tasks

## 1. Server

- [x] 1.1 `server.py` `with_doctor_voice`: voice `items[].better_phrase` when it differs from
  the scenario file's rubric (`engine.scenario(id).raw`; a session's `.raw` already holds the day) (same id), into `items[].better_audio_wav_base64`; empty audio and a warning when
  the voice fails
- [x] 1.2 New `tests/test_debrief_better_voice.py` (stub `spoken_line`, no Ollama): a birthday day gives item 5 audio,
  items with the base text get none, a failing voice leaves `""` and the response still comes

## 2. Unity

- [x] 2.1 `DebriefData`: `DebriefItem.BetterClip` from `better_audio_wav_base64` (`ToClip`), released in `ReleaseClips`
- [x] 2.2 `DebriefDirector.BetterLine`: library clip when the text matches, else the item's live clip, else text only
- [x] 2.3 `DoctorSpeaker`: `_subtitleWhenNoVoice` (default on): a line with text and no clip shows the subtitle even
  when `_showSubtitle` is off
- [x] 2.4 `ItemsStep`: say "better_intro" only when the better line has text (as `PointsStep` and `MemoryReplay`)
  (already so: it checks `BetterPhrase` before the intro; no change needed)
- [x] 2.5 EditMode test in `Assets/Hospital/Editor/Debrief/Tests`: an item whose phrase differs from the library uses
  the live clip; with no clip `DoctorSpeaker` shows the subtitle with `_showSubtitle` off; empty phrase gives no intro

## 3. Check

- [x] 3.1 Play mode smoke test of the debrief (`PlayModeSmokeTest.Debrief`) with a birthday day and an escalated talk:
  the memory says the day's better phrase with a clip (done in `RunDebriefFeedback` with injected data; one older
  check about note 3's text fails since roadmap 31, not this change)
- [x] 3.2 `ARCHITECTURE.md`: section "Playtest-feedback 2026-12-14": the cause (day phrase vs recorded clip, subtitle
  off) and the fix
- [x] 3.3 Unity batchmode compile check: 0 errors (EditMode debrief tests 21/21, 2026-12-14)
- [ ] 3.4 Not tested on the Quest 3 by Claude: Liam tests over Quest Link (an escalated talk on a birthday day: the
  doctor says the better phrase after "You could have said")
