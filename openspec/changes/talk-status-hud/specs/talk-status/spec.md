# Spec Delta

## Purpose

Shows the student whose turn it is in the hands-free voice conversation, so the student knows when the patient listens
and when to wait, without giving any feedback on how the conversation goes.

## ADDED Requirements

### Requirement: Status at the top of the view
During a conversation, a small HUD SHALL stay at the top centre of the player's view, following the head, with an icon
and one word for what the patient does now.

#### Scenario: Looking around
- **WHEN** the player turns their head during a conversation
- **THEN** the status HUD stays at the top centre of the view

### Requirement: Talk states
The HUD SHALL show exactly one state at a time, in this priority: Speaking (the patient's voice plays), Getting ready
(the conversation or the AI server has not started yet), Thinking (the student's sentence was sent and the answer is not
there yet), Microphone off, Hearing you (the student is speaking), Listening (the student can talk).

#### Scenario: Student may talk
- **WHEN** the patient has finished speaking and the microphone listens
- **THEN** the HUD shows Listening

#### Scenario: Student speaks
- **WHEN** the student is speaking a sentence
- **THEN** the HUD shows Hearing you

#### Scenario: Waiting for the answer
- **WHEN** the student's sentence was sent to the AI server and the patient has not answered yet
- **THEN** the HUD shows Thinking

#### Scenario: Patient speaks
- **WHEN** the patient's voice is playing
- **THEN** the HUD shows Speaking

#### Scenario: Server warming up
- **WHEN** the conversation should start but the AI server is not ready yet
- **THEN** the HUD shows Getting ready

### Requirement: Only during the conversation
The HUD SHALL be visible in the nurse view and in the patient view while a conversation runs, and SHALL be hidden
before the conversation starts, after it ends, at the doctor and during the debrief and its memories.

#### Scenario: In the lobby
- **WHEN** the player is in the lobby before the conversation
- **THEN** no status HUD is visible

#### Scenario: Patient view
- **WHEN** the player switches to the patient view during the conversation
- **THEN** the status HUD is still visible at the top of the view

#### Scenario: After the conversation
- **WHEN** the conversation ends and the player goes to the doctor
- **THEN** the status HUD is hidden

### Requirement: No feedback on the conversation
The status HUD SHALL NOT show trust, emotion, tension, scores or progress; it SHALL only show whose turn it is.

#### Scenario: Trust drops
- **WHEN** a sentence lowers the patient's trust
- **THEN** the status HUD changes only with the turn (Thinking, then Speaking), not with the trust

### Requirement: One place for the status
The sign in room 1A SHALL NOT show the microphone status any more; it SHALL keep only the tips for the conversation.

#### Scenario: Sign during the conversation
- **WHEN** the conversation runs
- **THEN** the sign in room 1A shows the tips and no status such as "Listening, just talk"
