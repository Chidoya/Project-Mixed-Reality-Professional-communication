# Spec Delta

## Purpose

Makes Patient X react to the day and to the player, so the student has to observe and adapt: how they find him, how his
mood moves, whether he hears them, and what their body language does.

## ADDED Requirements

### Requirement: How the nurse finds him
Each day SHALL draw how the nurse finds the patient: lying, asleep, on the phone, trying to get out of bed, or crying,
filtered by the mood. The start SHALL be visible in the room until his opening line and SHALL shape that opening line.
Trying to get out of bed, he SHALL stay sitting on the edge of his bed until the nurse asks him to stay in bed or helps him
back.

#### Scenario: Asleep
- **WHEN** the start is asleep
- **THEN** his eyes are closed when the nurse comes in, his opening starts drowsy and he opens his eyes with it

#### Scenario: Getting up
- **WHEN** the start is getting_up
- **THEN** he sits on the edge of the bed, the night notes mention a near fall, and he lies back after the nurse says
  "please stay in bed, let me help you lie back"

### Requirement: The mood can change during the conversation
A mood MAY define shifts. When a shift's condition is met the patient's persona, allowed emotions and label effects SHALL
follow the new mood, while the phase, the unlocked facts and the rubric of the day stay.

#### Scenario: Anger gives way to sadness
- **WHEN** the mood is angry and the nurse has acknowledged his frustration and his tension dropped below 62
- **THEN** he becomes sad and quieter and can no longer show an angry face

#### Scenario: Fear brushed off
- **WHEN** the mood is afraid and the nurse is dismissive
- **THEN** he becomes angry, and an apology brings him back to afraid

### Requirement: A patient who is hard of hearing
When the person of the day is hard of hearing, a sentence longer than the limit SHALL only have part of its helpful effect,
and he SHALL ask the nurse to say it again, shorter. The patient file SHALL say he is hard of hearing.

#### Scenario: A long sentence
- **WHEN** the farmer is the person of the day and the nurse says a sentence of 20 words that names his emotion
- **THEN** it helps half as much and he asks to repeat it

### Requirement: He reacts to the player
The patient SHALL nod while the student speaks once he trusts the nurse. Coming down to his eye level close to the bed
SHALL raise his trust a little, and walking away in the middle of the conversation SHALL lower it with a short line, each
at most once per conversation.

#### Scenario: Sitting down next to him
- **WHEN** the student sits on the visitor chair near his head for a moment during the conversation
- **THEN** the server logs `nurse_at_eye_level` and his trust goes up a little

#### Scenario: Walking away
- **WHEN** the student walks to the door in the middle of the conversation for several seconds
- **THEN** the server logs `nurse_walked_away`, his trust drops and he says something like "Fine. Go, then."
