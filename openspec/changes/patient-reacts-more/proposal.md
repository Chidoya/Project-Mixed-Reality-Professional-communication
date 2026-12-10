# Proposal

## Why

Roadmap item 6: "Patiënt beweegt meer en reageert meer op de speler", to look at together with item 5. Round 2 of the
variation brainstorm (2026-11-30) adds three ideas that make each playthrough feel more alive: the mood can change during
the conversation (C3), the nurse finds him in a different situation (B1), and more character (A2). Since
`less-scripted-patient` already draws a person of the day (job, how he talks), A2 is narrowed here to one mechanic that
changes how the student must talk: a patient who is hard of hearing.

## What Changes

- **How the nurse finds him** (a fifth part of the day, `starts`): lying (most days), asleep, on the phone with his son,
  trying to get out of bed alone, or crying. Each start puts a short line before his opening, adds night notes or a fall
  risk to the file, and is shown in room 1A until his opening line (eyes closed, a phone in his hand, sitting on the edge
  of the bed, crying face). Trying to get up, he only lies back when the nurse asks him to stay in bed or helps him back
  (new label `kept_him_safe`).
- **The mood moves** (`shifts` per mood): angry turns sad once he feels heard (the sadness under the anger); afraid turns
  angry when the fear is brushed off, and back to afraid after an apology; sad turns irritated when his feelings are waved
  away, and back after an apology. His persona, bands (allowed emotions) and label effects follow the new mood; phases,
  facts and the rubric of the day stay. Each turn says `mood_now`; the transcript lists the shifts.
- **Hard of hearing** (two of the six persons: the dock worker and a new farmer): a sentence longer than 16 words is only
  half heard (helpful effect halved) and he asks to say it again, shorter. The patient file says so.
- **He reacts to the player** (Unity, `PatientPresence`): he nods slowly while the student speaks once he trusts the
  nurse; the server hears when the nurse comes down to his eye level close to the bed (`nurse_at_eye_level`: a little more
  trust) or walks away in the middle of the conversation (`nurse_walked_away`: less trust, a short line). Each once per
  conversation, logged for the debrief.
- Out of scope: new animations (the start situations reuse the sitting pose, the face and props), interruptions and his
  own requests (separate changes).

## Capabilities

### New Capabilities
- `patient-presence`: start situations, mood shifts, hard of hearing and the patient's reactions to the player's body
  language.

### Modified Capabilities
- None (`patient-day` and `natural-conversation` are still in unarchived changes; the fifth day part is described here).

## Impact

- Server (Liam): `Tools/AiServer/engine.py` (start part, `with_mood_shift`, `_check_mood_shift`, `rules.hard_of_hearing`),
  `scenarios/disappointed_patient.json` (`days.starts`, mood `shifts`, persons, events, label `kept_him_safe`).
- Unity (Liam): `PatientPresence` and `PatientPresenceSetup` (new), small additions to `FaceController` (`EyesClosed`),
  `HeadLookAt` (`Nod`), `SitUpAction` (`SitWithoutAction`, `LieBack`), `EmotionFaceDriver` (`GazeSuspended`),
  `AiTalkData` (`start`, `hard_of_hearing`, `mood_now`, `asked_to_repeat`), one line in `LiamPrototype1Setup`.
  Scene: `Assets/_Project/Scenes/Prototype1.unity` (rebuilt). Jalil's code: none changed.
- **Content review needed**: the start lines, the shift texts, the hard-of-hearing behaviour and the label `kept_him_safe`
  are written by Claude and must be checked by the content expert.
