# Design

## Context

`InnerVoice` plays one line per dominant emotion from `InnerVoiceLines` (an asset with text and a pre-generated Piper
clip per emotion). The day of the playthrough is known in Unity through `PatientDayState` (id `mood+body+worry+person`,
`AiDay.Worry`). `PatientPovSetup.AddToWardRoom` builds the face, the story props (card, photo, balloon), the party clock
and the sound. `DebriefDirector` shows a `ConsequenceCard`; `DoctorSpeaker` shows a subtitle bubble per line.

## Goals / Non-Goals

**Goals:** the patient view never contradicts the conversation; nothing in the room hints at the worry; the debrief
shows the doctor; whole sentences reach the AI server.

**Non-Goals:** props or a closing card per worry (later, if wanted), live TTS for thoughts.

## Decisions

1. **Inner voice per worry, data in the asset.** `InnerVoiceLines` gets `Worries` (per worry id a list of lines per
   emotion); `Get(emotion, worry)` uses the worry's line, else the default `Lines`, which become neutral thoughts.
   `InnerVoice` reads the worry from `PatientDayState` with an inspector scenario id (default `disappointed_patient`).
   `PatientPovSetup.EnsureAssets` fills the worry sets and the neutral lines once (when `Worries` is empty) and links the
   clips `thought_<worry>_<emotion>.wav` / `thought_neutral_<emotion>.wav`. Clips come from
   `Tools/AiServer/tools/gen_inner_voice.py` (Piper `en_US-norman-medium`, the patient's voice, length scale 1.2).
   *Alternative:* live TTS through the AI server. Rejected: a delay on every POV switch and no voice without the server.
2. **Props off per scene, not deleted.** `AddToWardRoom(..., storyProps: false)` skips the card, photo, balloon and
   clock; `LiamPrototype1Setup` passes false. Other scenes and their tests keep them.
3. **Inspector switches in the debrief:** `DebriefDirector._showConsequence` and `DoctorSpeaker._showSubtitle`, default
   true, set false by `LiamPrototype1Setup`. The text of each line is still kept (`CurrentText`) for tests and logs.
4. **Scenario JSON:** the fact about the card and its tier are removed; `Emma` is only a known name on a birthday day.
5. **Microphone:** `VoiceActivityTalk._endSilenceSeconds` default 0.9 -> 1.5 (the Prototype1 builder adds a new
   component, so the rebuilt scene gets 1.5). The reply comes about 0.6 s later.

## Risks / Trade-offs

- [1.5 s feels slow] → the value is an inspector field; tune after the next playtest.
- [Tests expect the card, the closing card] → the Prototype1 tests check that they are gone instead.

## Open Questions

- Props and a closing card per worry: later, if the team wants them.
