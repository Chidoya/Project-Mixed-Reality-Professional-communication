# Proposal

## Why

Playtest 2026-12-14 (roadmap 40): in the debrief the head doctor says "You could have said:" and then nothing. The
cause, found in session 2 (escalated, sad day with the birthday worry):

- The memory replay picks a turn whose weak rubric item has a better phrase, and the doctor speaks it with the
  pre-recorded clip of `DebriefVoiceLibrary_Scenario1` (`s1_item<N>_better`).
- Since `varied-patient-day` the worry's rubric item (item 5) gets **the day's own better phrase** (for example "We
  could set up a video call so you can see her on her birthday."), not the recorded text ("Is there something I can
  arrange for you today, so you worry a little less?"). `DebriefVoiceLibrary.For` then drops the clip on purpose
  (wrong text) and returns the text only.
- In Prototype1 the doctor's subtitle bubble is off (`patient-view-follows-day`), so a line without a clip is silent:
  the intro clip "You could have said:" plays and the better phrase is never heard or seen.

The same happens for every point or item whose better phrase has no voice (a failed live TTS, a scenario text edited
after the clips were recorded).

## What Changes

- The AI server also voices the **better phrase of every rubric item** in the debrief response when it differs from
  the scenario's base text (the day changed it), with the doctor's voice, like the feedback points already are.
- Unity uses that live clip when the recorded clip does not match the text; the recorded clip stays the first choice
  when it does.
- A safety rule in the doctor's speech: a line that has text but no voice is **shown as a subtitle** even when
  subtitles are off, so a better phrase is never silent and invisible.
- The doctor only says "You could have said:" (and "Now listen to this. You could have said:") when the better phrase
  that follows has text.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `doctor-debrief`: the better phrase after "You could have said" is always heard, or at least shown.

## Impact

- Server (Liam): `Tools/AiServer/server.py` (`with_doctor_voice`), the base better phrase per item comes from the
  scenario JSON (`rubric[].better_phrase`). Test in `Tools/AiServer/tests`.
- Unity (Liam, `Assets/Hospital/Scripts/Debrief`): `DebriefData` (item clip), `DebriefDirector.BetterLine`,
  `DoctorSpeaker` (subtitle fallback), `MemoryReplay` (intro only with a phrase). Scene: Prototype1 (Jalil's builder)
  is not rebuilt; no scene or prefab change.
- No new texts: the better phrases already exist. No change to scores or AI labels, so no review by the content expert
  is needed for this change.
