# Tasks

## 1. Inner voice

- [x] 1.1 `InnerVoiceLines.Worries` and `Get(emotion, worry)`; neutral default lines; `InnerVoice` reads the worry of the day
- [x] 1.2 `Tools/AiServer/tools/gen_inner_voice.py` makes the 20 clips (4 worries x 4 emotions + 4 neutral) with Piper `en_US-norman-medium`; `PatientPovSetup.EnsureAssets` fills the sets and links the clips
- [x] 1.3 EditMode test: a brother day gives the brother line, no day the neutral line, a birthday day the birthday line

## 2. Room, debrief, microphone, conversation

- [x] 2.1 `PatientPovSetup.AddToWardRoom(storyProps)`; `LiamPrototype1Setup` builds room 1A without card, photo, balloon and clock
- [x] 2.2 `DebriefDirector._showConsequence`, `DoctorSpeaker._showSubtitle`; off in Prototype1
- [x] 2.3 `VoiceActivityTalk._endSilenceSeconds` default 1.5
- [x] 2.4 Scenario JSON: remove the card fact and its tier, `Emma` only on a birthday day; Tools/AiServer tests pass
- [x] 2.5 Smoke tests of Prototype1: no props, no closing card (`RunScenario1Patient`, debrief tests)

## 3. Checks

- [x] 3.1 Update `ARCHITECTURE.md`, the checklist and the roadmap
- [x] 3.2 `openspec validate --all --strict` passes
- [ ] 3.3 Rebuild Prototype1, batchmode compile check and the smoke tests; say explicitly whether it was tested on the Quest 3
