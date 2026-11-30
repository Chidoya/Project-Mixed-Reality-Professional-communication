# ai-conversation Specification

## Purpose
The student talks freely with the patient by voice, instead of picking one of four fixed answers. A local AI server
(Tools/AiServer: Whisper for speech to text, Ollama for labels and the patient's reply, Piper for the voice) plays the
patient. Scores and phases come from rules in the scenario file, not from the language model.

## Requirements

### Requirement: Hands-free speech
The microphone SHALL start once and stay on during the conversation; the student SHALL NOT need a button to talk. A
sentence SHALL start after a short moment of speech and SHALL be sent to the AI server after a short silence, including
a short pre-roll so the first word is kept. While the patient speaks or the AI is thinking, the microphone SHALL NOT
listen.

#### Scenario: Student speaks a sentence
- **WHEN** the student says a sentence near the patient and then stays silent
- **THEN** the sentence is sent to the AI server and the patient answers with voice, face and body

#### Scenario: No echo of the patient
- **WHEN** the patient is speaking
- **THEN** the patient's own voice is not sent to the AI server as a student turn

### Requirement: Conversation start
The conversation SHALL start when the player comes within 2.6 m of the patient, and only after the shift has started.
The patient SHALL then say the opening line of the scenario.

#### Scenario: Shift not started
- **WHEN** the player stands next to the patient before starting the shift
- **THEN** the patient does not speak and no conversation starts

### Requirement: Scenario as data
Each scenario SHALL be a JSON file in `Tools/AiServer/scenarios/` with the persona, facts, labels and their effect on
tension and trust, phases, critical errors, rubric, case and guide texts. Changing a scenario SHALL NOT need code.

#### Scenario: Content edit
- **WHEN** a teammate changes a feedback text in `disappointed_patient.json`
- **THEN** the new text is used in the next conversation without changing C# or Python code

### Requirement: Tension, trust and phases
After every student turn, the server SHALL label the sentence, update tension and trust (0 to 100) from those labels
and move the conversation through its phases when their conditions are met (including a minimum number of turns per
phase). A suggested walk SHALL NOT score as a small step for the disappointed patient.

#### Scenario: Good conversation takes time
- **WHEN** the student uses only good techniques
- **THEN** the conversation ends as resolved after at least 10 turns

### Requirement: Consistent emotion
The AI server SHALL decide the patient's emotion; Unity SHALL only map it (Happy to Joy, Angry to Anger, Worried and
Surprised to Fear, Sad, Crying and Pain to Sadness). The patient SHALL never look happy right after a sentence that cost
trust.

#### Scenario: False promise
- **WHEN** the student says something that lowers trust
- **THEN** the patient's reply, face and trust meter do not show Joy for that turn

### Requirement: Conversation endings
A conversation SHALL end as resolved, escalated (tension 100 or trust 0), critical error (for example promising a
discharge, confirmed by keywords and a model check) or ended by the student (holding B). Every ending SHALL show a
black screen with the reason (CONVERSATION FINISHED, CONVERSATION ENDED, CRITICAL ERROR or CONVERSATION ESCALATED)
before the player goes to the doctor.

#### Scenario: Critical error
- **WHEN** the student promises the patient he can go home
- **THEN** the patient reacts once, the screen goes black with CRITICAL ERROR and the error's explanation, and then the
  player stands at the doctor

#### Scenario: Insult escalates
- **WHEN** the student insults the patient
- **THEN** the patient tells the student to leave and the conversation ends as escalated

### Requirement: Editor and Quest Link only
The AI conversation SHALL start the AI server automatically on Play in the Editor and SHALL work in the Editor or over
Quest Link. While the server is still starting, a hint SHALL tell the player the patient is getting ready.

#### Scenario: Server warming up
- **WHEN** the player enters Play mode and the AI server is not ready yet
- **THEN** the hint says the patient is getting ready and no speech is processed until the server is ready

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
