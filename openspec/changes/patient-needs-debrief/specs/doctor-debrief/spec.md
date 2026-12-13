# Spec Delta

## ADDED Requirements

### Requirement: Feedback without server points
When the AI server sends no feedback points, the doctor SHALL use the rubric item with the lowest score and the item
with the highest score, with their fixed texts and pre-rendered clips.

#### Scenario: Older scenario
- **WHEN** the debrief of a scenario without feedback points reaches its feedback
- **THEN** the doctor uses the lowest and the highest rubric item with their pre-rendered clips, as before

## MODIFIED Requirements

### Requirement: Score, rubric and better phrases
The doctor SHALL give at most three feedback points, as sent by the AI server and in that order: the critical error (if
any), the most important thing to improve and one thing done well. For each point she SHALL say its text with its live
voice, put its note on the whiteboard (red critical, yellow to improve, green good) and once give its better phrase.
Scores and feedback SHALL come from rules in the scenario file, not from a language model.

#### Scenario: Critical error in the debrief
- **WHEN** the conversation ended with a critical error
- **THEN** the doctor's first point is the critical error, with a red sticky note on the whiteboard

#### Scenario: Praise
- **WHEN** the debrief reaches its feedback and the server sent a praise point
- **THEN** that point gets a green sticky note and is named as something that went well

#### Scenario: Point to improve with its moment
- **WHEN** the server's point to improve is the missed dog cue
- **THEN** the doctor says that point's text with its live voice, points at that turn on the table, puts its note on
  the whiteboard in yellow and says its better phrase

### Requirement: Memory replay
The most important moment (the critical error, otherwise the turn of the point to improve, otherwise the key moment with
the lowest trust) SHALL replay in the real room 1A in grey colours, with a white figure where the student stood, the
student's own recorded voice and the patient's real answer and face from that moment, followed by the better phrase.
Afterwards everything SHALL be restored.

#### Scenario: Replay of the critical error
- **WHEN** the conversation ended with a critical error and the debrief reaches the memory
- **THEN** room 1A turns grey, the student's own sentence plays from a white figure and the patient answers as he did then

#### Scenario: Replay of the missed cue
- **WHEN** there was no critical error and the point to improve is the missed dog cue in turn 4
- **THEN** turn 4 replays, followed by that point's better phrase

#### Scenario: Back from the memory
- **WHEN** the memory ends or the player presses B
- **THEN** the colours, the patient's emotion and face, the clock and the doctor are back as before
