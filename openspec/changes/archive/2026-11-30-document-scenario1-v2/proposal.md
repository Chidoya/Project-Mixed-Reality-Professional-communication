# Proposal

## Why

Liam's scenario 1 v2 (`full-loop-infectedLegSchene-v2`, merged into `jalil` in `c2fe8d1`) changed how Prototype1 behaves:
a new patient, a doctor-led debrief with memory replay, Patient POV plus and fixes from the playtest. The main specs were
written before that merge, so they no longer describe the experience. This change brings the specs in line with the code
(roadmap item 1). No new behaviour is built.

## What Changes

- The debrief is led by the head doctor at the briefing room table instead of a results panel: pager, spoken greeting,
  reflection question, emotion timeline on the table, spoken feedback with sticky notes, memory replay in room 1A,
  consequence card and a score stamp. **BREAKING** for the spec: the debrief panel with summary and rubric list is no
  longer what the student sees in Prototype1 (it remains only as a fallback when the debrief request fails).
- Trust and mood now count in the score of the disappointed patient (two rubric items, max score 18 instead of 14).
- Patient POV plus: in the patient view the patient's story objects, a clock, heartbeat, muffled sound and an inner voice
  react to the dominant emotion; in both views the patient's face and gaze show the emotion.
- Patient X in Prototype1 is the old man with the bandaged (infected) leg, lying in bed in room 1A. The birthday card is
  closed until the student offers a video call or a small step, or the conversation ends well.
- Speech fixes: an unsure transcription makes the patient ask to repeat without changing trust or tension; the patient
  uses the student's own name and never calls the student "X"; refusing a discharge or deferring to the doctor is not
  a discharge promise.

## Capabilities

### New Capabilities
- `disappointed-patient`: Patient X of scenario 1 (the man with the infected leg) and his story: where he is, how his
  face and gaze show emotion, and the birthday card.

### Modified Capabilities
- `doctor-debrief`: the debrief becomes doctor-led with reflection, timeline, spoken feedback, memory replay, consequence
  and score stamp; trust and mood count in the score.
- `patient-view`: adds the POV plus reactions (story objects, clock, heartbeat, muffled sound, inner voice).
- `ai-conversation`: adds the speech fixes (unsure transcription, the student's name, refusing a discharge).

## Impact

- Specs only: `openspec/specs/doctor-debrief`, `patient-view`, `ai-conversation`, new `disappointed-patient`. No code,
  scene or data changes.
- Scene described: `Prototype1` (room 1A and the briefing room). Owner of the behaviour: Liam (debrief, POV plus, v2
  fixes); Jalil owns this spec update.
- Still to be reviewed by the content expert or a nursing teacher: the doctor's lines, the English feedback, rubric
  items 8 and 9 and their thresholds, the inner-voice thoughts and the AI labels.
