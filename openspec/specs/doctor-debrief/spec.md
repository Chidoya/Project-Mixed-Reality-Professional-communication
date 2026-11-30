# doctor-debrief Specification

## Purpose
The evaluation after a task happens in a conversation with the doctor instead of on a plain results screen. The doctor
explains what went well and what went wrong and shows how the conversation went over time, so the student reflects on
their communication.

## Requirements

### Requirement: Debrief at the doctor
When the player arrives in the briefing room, the doctor SHALL say a short line in a speech balloon and then open the
debrief panel. The panel SHALL NOT open in the patient room when the conversation ends.

#### Scenario: Arrival at the doctor
- **WHEN** the player is moved to the doctor after a conversation
- **THEN** the doctor's line appears in a balloon and then the debrief panel opens

### Requirement: Score, rubric and better phrases
The debrief SHALL show a short summary and the score, each rubric item of the scenario with its score, the feedback, a
literal quote from the student and a better phrase. Scores and feedback SHALL come from rules on the labels of each
turn (`rubric[].scoring`, `rubric[].feedback`, `rubric[].better_phrase` in the scenario file), not from a language model.
A critical error SHALL be shown at the top in a red bar.

#### Scenario: Critical error in the debrief
- **WHEN** the conversation ended with a critical error
- **THEN** the debrief shows the error at the top in a red bar

### Requirement: Course of the conversation
The debrief SHALL show a line graph of the patient's tension per turn with the three most important moments marked.

#### Scenario: Graph after a conversation
- **WHEN** the debrief opens after a conversation of several turns
- **THEN** the panel shows a line with one point per turn and the three key moments marked
