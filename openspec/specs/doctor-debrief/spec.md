# doctor-debrief Specification

## Purpose
The evaluation after a task happens in a conversation with the doctor instead of on a plain results screen. The doctor
explains what went well and what went wrong and shows how the conversation went over time, so the student reflects on
their communication.

## Requirements

### Requirement: Debrief at the doctor
When a conversation ends, a pager in the player's left hand SHALL beep, vibrate and show the doctor and the briefing
room. After the black ending screen the player SHALL stand at the briefing room table, facing the head doctor, who
greets the player with her own voice and a subtitle. No results panel SHALL open in the patient room or at the doctor;
only if the debrief cannot be fetched SHALL a panel show the error with Try again and Finish.

#### Scenario: Arrival at the doctor
- **WHEN** the player is moved to the doctor after a conversation
- **THEN** the player stands at the table and the doctor greets the player by voice with a subtitle

#### Scenario: Pager before the move
- **WHEN** a conversation ends
- **THEN** the pager in the left hand beeps, vibrates three times and shows the doctor and the briefing room

#### Scenario: Debrief not available
- **WHEN** the debrief cannot be fetched from the AI server
- **THEN** a panel shows the error with Try again and Finish

### Requirement: Score, rubric and better phrases
The doctor SHALL give at most three feedback points: the critical error (if any), the rubric item with the lowest score
and the item with the highest score as praise. For each point she SHALL say the feedback of that item, put a sticky note
on the whiteboard (red critical, yellow to improve, green good) and once give a better phrase. Scores and feedback SHALL
come from rules on the labels per turn in the scenario file, not from a language model.

#### Scenario: Critical error in the debrief
- **WHEN** the conversation ended with a critical error
- **THEN** the doctor's first point is the critical error, with a red sticky note on the whiteboard

#### Scenario: Praise
- **WHEN** the debrief reaches its feedback
- **THEN** the item with the highest score gets a green sticky note and is named as something that went well

### Requirement: Course of the conversation
The debrief SHALL show the course of the conversation on the table: one object per recorded turn (at most 8), left to
right, on a post whose height is the trust after that turn, with a line over the tops. Key moments SHALL have a yellow
ring and the critical error a red one. Pointing at an object SHALL show what the student said in that turn.

#### Scenario: Graph after a conversation
- **WHEN** the debrief shows the timeline after a conversation of several turns
- **THEN** there is one object per turn, higher where trust was higher, with the key moments ringed

#### Scenario: Pointing at a turn
- **WHEN** the player points at a timeline object
- **THEN** the student's own sentence of that turn is shown

### Requirement: Reflection question
Before any feedback, the doctor SHALL ask how the patient felt, and the player SHALL choose one of four objects on the
table (Sadness, Anger, Fear, Joy) without a time limit. The doctor SHALL then reveal what the patient felt most over the
whole conversation, not only after the last turn.

#### Scenario: Wrong guess
- **WHEN** the player picks Anger but the patient was mostly sad during the conversation
- **THEN** the Sadness object glows and the doctor says the player picked anger and he was mostly sad

### Requirement: Memory replay
The most important moment (the critical error, otherwise the key moment with the lowest trust) SHALL replay in the real
room 1A in grey colours, with a white figure where the student stood, the student's own recorded voice and the
patient's real answer and face from that moment, followed by the better phrase. Afterwards everything SHALL be restored.

#### Scenario: Replay of the critical error
- **WHEN** the conversation ended with a critical error and the debrief reaches the memory
- **THEN** room 1A turns grey, the student's own sentence plays from a white figure and the patient answers as he did then

#### Scenario: Back from the memory
- **WHEN** the memory ends or the player presses B
- **THEN** the colours, the patient's emotion and face, the clock and the doctor are back as before

### Requirement: Replay any moment
After the score, the player SHALL be able to pick any object of the timeline to replay that moment as a memory.

#### Scenario: Pick a moment
- **WHEN** the player selects a timeline object after the score is shown
- **THEN** that turn replays as a memory in room 1A

### Requirement: Consequence card
The debrief SHALL show what happened next ("Saturday, 3 pm") on a card on the whiteboard: Good (no critical error and
at least 70% of the maximum score) shows a video call with the granddaughter, Critical shows an empty chair next to the
cake, otherwise Mixed shows the birthday card still closed. It SHALL last at most 10 s; B skips it.

#### Scenario: Good outcome
- **WHEN** the conversation had no critical error and scored at least 70% of the maximum
- **THEN** the card shows a video call with the granddaughter

### Requirement: Score shown last
The score SHALL only be shown near the end of the debrief, as a stamp on a patient file on the table (for example
"12 / 18"). The doctor SHALL say a closing line for the outcome.

#### Scenario: Score stamp
- **WHEN** the debrief has shown the feedback, the memory and the consequence
- **THEN** a stamp with the score and the maximum appears on the patient file

### Requirement: Trust and mood count in the score
For the disappointed patient, the score SHALL include whether the student built his trust and lifted his mood, based on
the final trust and tension and how much they changed. The maximum score SHALL be 18.

#### Scenario: Trust built
- **WHEN** the conversation ends with trust at 55 or more
- **THEN** the item "Built his trust" gets its full score

### Requirement: Skipping
A SHALL skip the doctor's current line. Every line SHALL have a subtitle.

#### Scenario: Skip a line
- **WHEN** the doctor is speaking and the player presses A
- **THEN** the doctor stops that line and continues with the next step
