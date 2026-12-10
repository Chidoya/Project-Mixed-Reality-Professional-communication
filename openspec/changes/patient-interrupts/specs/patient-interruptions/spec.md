# Spec Delta

## Purpose

Makes the conversation less predictable: things happen during it, and the patient asks for things himself.

## ADDED Requirements

### Requirement: Interruptions
A conversation SHALL have 0 to 2 interruptions. The patient SHALL react to an interruption in that turn, Unity SHALL play
its sound, and the student's next sentence SHALL decide whether it was dealt with (a small gain) or ignored (a small loss).

#### Scenario: The drip pump beeps
- **WHEN** the drip pump beeps in turn 2 and the student then says "let me check the drip"
- **THEN** the interruption is handled and his trust goes up a little

#### Scenario: His pain is ignored
- **WHEN** a pain peak happens and the student goes on about breakfast
- **THEN** it counts as ignored and his trust drops

### Requirement: He asks for something himself
In some conversations the patient SHALL ask once for an item when he trusts the nurse a little. The item SHALL unlock in
the room at once; handing it to him SHALL be logged with a short reaction; not doing it for three turns SHALL cost a
little trust.

#### Scenario: His glasses
- **WHEN** he asks "Could you hand me my glasses?"
- **THEN** the glasses on the nightstand glow and can be grabbed and given to him
