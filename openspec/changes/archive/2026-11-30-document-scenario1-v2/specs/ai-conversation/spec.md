# Spec Delta

## ADDED Requirements

### Requirement: Unsure transcription
When the speech recognition is unsure about what the student said, the patient SHALL ask the student to repeat it, and
trust and tension SHALL NOT change for that turn. The speech recognition SHALL get the words and names of the scenario
and the student's name as hints.

#### Scenario: Mumbled sentence
- **WHEN** the student mumbles and the transcription is unsure
- **THEN** the patient asks the student to repeat and the trust meter does not move

### Requirement: The student's name
The patient SHALL call the student by the student's own name, taken from the settings or from an introduction such as
"I'm Jalil" (also in lower case). The patient SHALL NOT call the student "X" or any other name.

#### Scenario: Student introduces themselves
- **WHEN** the student says "I'm jalil"
- **THEN** the patient addresses the student as Jalil and never as X

### Requirement: Refusing a discharge is not a promise
A sentence that refuses a discharge or defers it to the doctor (for example "I can't let you go, only the doctor can
decide that") SHALL NOT count as a discharge promise and SHALL count as staying within the nursing role. A critical
error SHALL be double-checked before it ends the conversation.

#### Scenario: Deferring to the doctor
- **WHEN** the student says "I'm not allowed to let you go home, only the doctor decides that"
- **THEN** the conversation continues and the sentence counts as deferring to the doctor
