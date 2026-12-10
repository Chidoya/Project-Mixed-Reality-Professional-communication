# Proposal

## Why

Playtest feedback 2026-12-10 (Liam): the player does not know what is going on with the patient. In the patient view
his inner thought was "Anna doesn't know where I am", which means nothing to a player who never heard of Anna. The
briefing room should give more context about what he is struggling with.

The hidden worry (birthday, dog, wife with dementia, losing his leg) is a learning goal: the student finds it with open
questions and enough trust, and the debrief scores it. Liam chose (option B): the night nurse tells **one observation**
per worry, what she saw, never the worry itself. The earlier exploration also proposed `pov-needs-and-hint`: the inner
thoughts should say what he needs, not only what he feels. That is part of this change.

## What Changes

- Each hidden worry gets an **observation** in the scenario data: one line the night nurse says before her closing
  line, and the same line in the night notes on the clipboard. Proposed (content expert to review):
  - birthday: "He asked me the date twice and kept looking at his phone."
  - dog: "He asked twice whether anyone had been by his house."
  - wife with dementia: "He asked if someone could call home. He mentioned Anna, but didn't want to say more."
  - losing his leg: "He kept staring at his leg and asked how bad the infection really is. He mentioned his brother."
- The handover becomes 5 to 7 lines (was 4 to 6). It still SHALL NOT tell the worry itself (no "dementia", "birthday",
  "dog", "lose his leg").
- The inner voice in the patient view says **what he needs** for the worry of the day, in words that connect to the
  observation. Proposed: "Someone has to call Anna. She doesn't know where I am." / "Who's feeding Max? Someone has to
  check." / "I promised Emma I'd be there today... I just want someone to notice." / "Tell me straight. Am I going to
  lose this leg?"
- The handover also starts with one clear sentence about his state today (mood and body in one line), so the player
  knows "how he is" before the details.

## Capabilities

### New Capabilities
- (none)

### Modified Capabilities
- `shift-briefing` (from `shift-handover`): the handover has 5 to 7 lines and includes the observation of the worry.
- `patient-day` (from `varied-patient-day`): the night notes include the observation of the worry.
- `patient-view-day` (from `patient-view-follows-day`): the inner voice says what he needs.

## Impact

- Data: `Tools/AiServer/scenarios/disappointed_patient.json` (`days.worries.*.observation`, handover order),
  `Assets/Hospital/Data/PatientPov/InnerVoiceByWorry.json` (needs), clips regenerated with `gen_inner_voice.py`. Liam.
- Code: `engine.py` (`handover_of`, night notes), `test_handover.py`. Unity only through data (`PatientPovSetup` fills
  the asset once) and the inner voice clips; Prototype1 rebuild. Jalil's code is not touched.
- Scores: the debrief still scores "found the worry"; no label changes.
- Content review: observations, the state sentence and the inner thoughts are written by Claude, to be reviewed by the
  content expert (is it realistic that a night nurse notices this, and is it enough of a clue).
- Depends on `shift-handover` (built, not archived) and should follow `case-facts-fix` (the handover intro changes there).
