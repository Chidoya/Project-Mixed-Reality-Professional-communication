# Spec Delta

## Purpose

Lets every student play under their own name: they type it on the clipboard at the start, and the patient uses it.

## ADDED Requirements

### Requirement: The name is entered on the clipboard first
When the game starts, the clipboard SHALL first show a name screen with an empty field and a keyboard that works with
the laser and the trigger. The clipboard pages SHALL only be usable after the name is confirmed.

#### Scenario: Start of the game
- **WHEN** the game starts in the lobby
- **THEN** the clipboard asks "What is your name?" with an empty field

#### Scenario: Typing a name
- **WHEN** the student points at the letters L, I, A, M and presses OK
- **THEN** the name screen closes and the clipboard shows its pages

### Requirement: An empty name is refused
The name screen SHALL refuse OK when the field is empty or only spaces and SHALL show a short hint.

#### Scenario: OK without a name
- **WHEN** the student presses OK with an empty field
- **THEN** the name screen stays and asks to type a name first

### Requirement: No name is remembered
Every new start of the game SHALL begin with an empty name field; a name of an earlier player SHALL NOT be filled in.

#### Scenario: Next student
- **WHEN** one student played and the game is started again
- **THEN** the name field is empty

### Requirement: The shift needs a name
The start computer SHALL NOT start the shift before a name was entered and SHALL tell the student to enter their name on
the clipboard.

#### Scenario: Start without a name
- **WHEN** a mode was chosen but no name entered, and the student presses the start computer
- **THEN** the shift does not start and the computer says to enter the name first

### Requirement: The patient uses the entered name
The conversation SHALL send the entered name to the AI server, so the patient addresses the student by that name.

#### Scenario: Name in the conversation
- **WHEN** the student entered "Sara" and starts the conversation
- **THEN** the start request carries the name "Sara"
