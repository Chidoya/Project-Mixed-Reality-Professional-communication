# Tasks

## 1. Server

- [x] 1.1 Fifth day part `start` with prefix, emotion, pose, persona, facts, notes, chart lines and mood filter; `public_day` sends `start` and `hard_of_hearing`
- [x] 1.2 Mood `shifts` with `like` and `after`, `Scenario.with_mood_shift`, `Engine._check_mood_shift`, `mood_now` per turn, shifts in the transcript
- [x] 1.3 `rules.hard_of_hearing` from the person, `hearing_factor`, actor note, `asked_to_repeat`
- [x] 1.4 Data: 5 starts, shifts for sad, afraid and angry, farmer and hard-of-hearing dock worker, events `nurse_at_eye_level` and `nurse_walked_away`, label `kept_him_safe`
- [x] 1.5 Fast tests in `tests/test_engine_rules.py` (starts, shifts, hearing, events); live playthroughs in `tests/playthroughs.json`

## 2. Unity

- [x] 2.1 `AiTalkData`: `AiDay.start`, `AiDay.hard_of_hearing`, `AiTurn.mood_now`, `AiTurn.asked_to_repeat`
- [x] 2.2 `FaceController.EyesClosed`, `HeadLookAt.Nod`, `SitUpAction.SitWithoutAction` and `LieBack`, `EmotionFaceDriver.GazeSuspended`
- [x] 2.3 `PatientPresence` and `PatientPresenceSetup` (phone, nightstand spot), one line in `LiamPrototype1Setup`; rebuild Prototype1
- [x] 2.4 Smoke test `RunPatientPresence` (no AI server) with screenshots

## 3. Checks

- [x] 3.1 Update `ARCHITECTURE.md` and the roadmap (item 6)
- [x] 3.2 `openspec validate --all --strict` passes
- [x] 3.3 Batchmode compile check without errors. Not tested on the Quest 3 (the eye-level height and the nod need the headset)
