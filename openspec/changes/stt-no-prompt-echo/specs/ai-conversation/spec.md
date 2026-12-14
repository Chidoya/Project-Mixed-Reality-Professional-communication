# Spec Delta

## ADDED Requirements

### Requirement: No phantom sentences from the speech recognition
The speech recognition SHALL NOT turn silence or noise into a student sentence. A transcript that is only the
Whisper prompt or only hint words SHALL be ignored like an echo: no student turn, no change in tension, trust or
phase, no request to repeat, and the client keeps listening.

#### Scenario: Silence after the patient spoke
- **WHEN** the microphone sends a stretch of breathing or room noise and Whisper returns "A nurse talks to a patient in
  hospital."
- **THEN** no turn is logged, the meters do not move, the patient says nothing and the microphone keeps listening

#### Scenario: Only hint words
- **WHEN** the transcript is "Antibiotics, Emma." and the student said nothing else
- **THEN** it is ignored like an echo and kept under `phantoms` in the session file

#### Scenario: A real sentence with a hint word
- **WHEN** the student says "You need the antibiotics through the drip for a few more days."
- **THEN** it is a normal student turn

### Requirement: Whisper prompt holds only hint words
The prompt given to Whisper SHALL only hold hint words (the scenario's vocabulary and the nurse's name), no fixed
sentence, and each ignored transcript SHALL be kept in the session file under `phantoms`.

#### Scenario: Prompt content
- **WHEN** the nurse is Liam and the scenario vocabulary holds Emma
- **THEN** the prompt is a list of words such as "Words: Emma, Liam." without a sentence about a nurse
