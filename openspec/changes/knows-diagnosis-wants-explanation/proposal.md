# Proposal

## Why

Playtest 2026-12-14 (second round, roadmap 44): Patient X acts as if nobody told him anything ("What is actually wrong
with my leg?", "Nobody tells me anything"). In a real ward the doctor has already told him: an infection around the
new knee, antibiotics through the drip, a few more days. What he lacks is understanding (why so long, is it serious,
why the drip) and a nurse who helps him with that. The training should practise that skill, not "tell him the
diagnosis".

## What Changes

- He **knows his diagnosis** from the doctor in every day: the persona and his facts say so, and he never asks
  "what is wrong with my leg?" as if he does not know.
- The need `know_why` becomes **"understand his illness"**: his hint line asks one of his real questions in his own
  words (why does it take so long, is it serious, why the drip), not "what is wrong".
- **Met** when the student answers his question honestly and simply (label `explained_why_staying`, its description
  widened to "explains his illness or treatment in plain words", without new medical facts).
- **Partly met** (new): the student first asks what the doctor already told him or what he understood (new label
  `asked_what_he_knows`), as well as the existing `deferred_to_doctor` and `gave_concrete_timeline`.
- **New openings** for the afraid and angry days (no more "nobody tells me anything"), and the same in their example
  lines, the patient-POV inner voice line and the night/understood texts that say he was never told.
- Checklist line, debrief texts (missed/unmet/better phrase, rubric item 3 feedback) follow the new meaning:
  "Help him understand his illness".

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `patient-needs`: the know-why need becomes "he knows the diagnosis and wants to understand it", with a new
  partly-met step.

## Impact

- Server (Liam): `Tools/AiServer/scenarios/disappointed_patient.json` (persona, facts, needs `know_why`, labels, days
  afraid/angry openings and examples, `understood` notes, rubric item 3 texts, checklist); `labels_common.json` only if
  the new label belongs there; label tests `tests/disappointed_patient.jsonl`, playthroughs `tests/playthroughs.json`,
  a new test for the hint line. No engine code change expected (`needs.py` reads it all from data).
- Unity (Liam): `Assets/Hospital/Data/PatientPov/InnerVoiceLines.asset` (one line + clip regenerated with
  `tools/gen_inner_voice.py`). Recorded debrief clips of item 3 no longer match the new text: the live voice of
  roadmap 40 covers the better phrase. No scene or prefab change; Prototype1 is not rebuilt.
- Jalil: nothing.
- **Content expert review needed**: all new patient lines, the new label, the checklist line and the debrief texts are
  written by Claude.
