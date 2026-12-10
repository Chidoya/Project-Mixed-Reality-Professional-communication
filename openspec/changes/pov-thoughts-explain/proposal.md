# Proposal

## Why

Explore with Liam on 2026-12-10: the patient view (Y) shows *that* the conversation goes better or worse (trust arrow,
emotions, room, aura), but not *why* and not *what now*. The inner voice says what he needs once, then one thought per
emotion, and after one or two visits it is silent. Players who use Y learn little from it, while it is the only
feedback during the conversation (spec `patient-view`).

## What Changes

- Every visit to the patient view plays up to **two thoughts**, one after the other, with the italic subtitle under the
  HUD as now:
  - **A: how he heard your last sentence.** A reaction to the labels the AI server gave the student's last turn
    (e.g. `jargon`: "What does that even mean? Just say it in normal words.", `named_emotion`: "Someone sees it. Finally.").
    When the turn has several labels, the heaviest wins: mistakes before good moves. Skipped when there was no new turn
    since the previous visit.
  - **B: what he misses now.** A thought per conversation phase (B1 withdrawn, B2 opening up, B3 considering) and per
    hidden worry of the day. It says what he misses, in his own words, **never what the nurse should do** ("Nobody tells
    me why I have to stay", not "Explain why he has to stay"). Not repeated within the same phase, unless A was a
    mistake. In phase B1 it is the existing "need" line from `handover-gives-context`.
- In the AI conversation the thoughts per emotion are dropped: the room, the HUD and the aura already show the emotion.
  Scenes without the AI conversation (Jalil's Scenario 1 with choice buttons) keep them.
- Together at most about 8 seconds, so Y does not feel like waiting.
- All lines are data: a new JSON file with the reactions per label and the needs per phase and worry, with clips made
  by the existing generator. The AI server does not change: Unity already gets `labels` and `phase` with every turn.

## Capabilities

### New Capabilities
- (none)

### Modified Capabilities
- `patient-view`: the requirement *Inner voice* is replaced by three *Inner thoughts* requirements (two thoughts per visit, reaction and need; no thought per
  emotion; a second visit is not silent when something changed).

## Impact

- Owner: Liam. Code under `Assets/Hospital/Scripts/PatientPov` (`InnerVoice`, `InnerVoiceLines`), the builder
  `PatientPovSetup`, data under `Assets/Hospital/Data/PatientPov`, clips under `Assets/Hospital/Audio/PatientPov`,
  generator `Tools/AiServer/tools/gen_inner_voice.py`. Reads `AiNpc.TurnApplied` / `AiTurn.labels` / `AiTurn.phase`
  (Liam's code). Jalil's code (`PovController`, `EmotionHolder`) is not touched.
- Scenes: Prototype1 (rebuild with `Prototype1SceneBuilder.BuildScene`); room 1A of `liam_u_afdeling` through the same
  setup.
- AI server: no change. Labels and scores do not change.
- Content review: all reactions and needs are written by Claude and must be reviewed by the content expert (does the
  patient react the way a real patient would, and is B a clue without being a recipe).
- Depends on `patient-view-follows-day` and `handover-gives-context` (built, not archived): archive those first.
- Overlap: roadmap 9 (puzzle in the patient view) and the Guide on the clipboard give hints too; after a playtest decide
  whether the Guide can say less.
