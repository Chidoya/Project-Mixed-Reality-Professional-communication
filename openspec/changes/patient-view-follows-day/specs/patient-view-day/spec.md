# Spec Delta

## Purpose

Keeps the patient view and the debrief in line with the day of the playthrough, so they never tell another story than
the conversation and never hint at the hidden worry.

## ADDED Requirements

### Requirement: The inner voice follows the hidden worry
The patient's thoughts in the patient view SHALL match the hidden worry of the day. Without a day the thoughts SHALL be
neutral and SHALL NOT name a worry.

#### Scenario: Brother day
- **WHEN** the worry is losing his leg and the patient is afraid in the patient view
- **THEN** his thought is about his leg and his brother, not about his granddaughter

#### Scenario: Birthday day
- **WHEN** the worry is the birthday and the patient is sad in the patient view
- **THEN** his thought is about missing his granddaughter's birthday

### Requirement: No birthday props in Prototype1
Room 1A in Prototype1 SHALL NOT show the birthday card, the granddaughter's photo, the balloon or the party clock, in
the nurse view or the patient view.

#### Scenario: Entering room 1A
- **WHEN** the student enters room 1A on any day
- **THEN** there is no birthday card, photo, balloon or party clock

### Requirement: The debrief shows the doctor
The debrief in Prototype1 SHALL NOT show a subtitle in front of the doctor and SHALL NOT show the closing card.

#### Scenario: The doctor speaks
- **WHEN** the doctor says a line in the debrief
- **THEN** her voice is heard and no text bubble hangs between her and the player

### Requirement: Whole sentences reach the AI server
The open microphone SHALL wait 1.5 seconds of silence before it ends the student's sentence.

#### Scenario: A short pause in a sentence
- **WHEN** the student pauses for one second in the middle of a sentence
- **THEN** the sentence is not cut there
