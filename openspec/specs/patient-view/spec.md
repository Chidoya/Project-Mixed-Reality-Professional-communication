# patient-view Specification

## Purpose
During a conversation the student can look through the patient's eyes and see what the patient feels and how the
patient sees the student. The patient view is the only feedback during the conversation: the nurse view stays
realistic and shows no scores or meters.

## Requirements

### Requirement: Switch between nurse view and patient view
The player SHALL switch between the nurse view and the patient view with **Y** on the left controller, with a short
fade. A switch SHALL only be possible while a conversation is open and the player is within 3.5 m of the patient, and
at least 2 s after the previous switch. There SHALL be no limit on the number of switches per conversation. When the
conversation ends in the patient view, the player SHALL return to the nurse view automatically.

#### Scenario: Switch near the patient
- **WHEN** a conversation is open and the player is within 3.5 m of the patient and presses Y
- **THEN** the screen fades and the player sees the room from the patient's eyes

#### Scenario: Too far away
- **WHEN** a conversation is open but the player is in the lobby and presses Y
- **THEN** the view does not change

#### Scenario: No switch limit
- **WHEN** the player has switched more than three times in one conversation
- **THEN** the next Y press still switches, as long as 2 s have passed

### Requirement: No feedback in the nurse view
The nurse view SHALL NOT show a progress bar, emotion values or trust. Only the patient's voice, face and body show how
the conversation goes.

#### Scenario: Nurse view during a conversation
- **WHEN** the player talks with the patient in the nurse view
- **THEN** no meter, bar or score is visible

### Requirement: Emotion and trust HUD
In the patient view, a HUD SHALL show the four emotions (Joy, Anger, Fear, Sadness, 0 to 100) and "TRUST IN YOU" with a
bar and a number (red under 40, orange, green from 60). The HUD SHALL show what the last sentence did: a green up or
red down arrow with the trust difference, and an arrow at the emotion that changed last.

#### Scenario: Trust dropped
- **WHEN** the last sentence cost 10 trust and the player then presses Y
- **THEN** the HUD shows "TRUST IN YOU" with a red down arrow and -10

### Requirement: Room reacts to the emotion
In the patient view, the room SHALL react to the dominant emotion, stronger as the emotion is stronger: Joy with plants
and sunlight, Anger with fire, Fear with a dark room and only a head torch, Sadness with indoor rain and growing
puddles. Back in the nurse view, the room SHALL be exactly as before.

#### Scenario: Sad patient
- **WHEN** Sadness is dominant and the player is in the patient view
- **THEN** it rains inside the room and puddles grow on the floor

#### Scenario: Back to the nurse view
- **WHEN** the player presses Y again
- **THEN** the effects are gone and the lights are back to their normal values

### Requirement: The student as the patient sees them
In the patient view, the player's avatar SHALL be a blank white figure with an aura based on trust: radiant light with
wings from 80, a golden aura from 60 to 80, nothing from 40 to 60, black liquid from 20 to 40 and black waves under 20.
The thresholds 40 and 60 SHALL be the same as the colours of the trust meter.

#### Scenario: Low trust
- **WHEN** trust is 15 and the player looks at their own figure in the patient view
- **THEN** black waves flow down over the white figure

### Requirement: Story objects react to the emotion
In the patient view, the granddaughter's things in room 1A (birthday card, photo, balloon) SHALL react to the dominant
emotion: Anger crumples the card, Joy brightens the photo and lets the balloon rise, Sadness greys the photo and lets the
balloon deflate and drift away, and with Fear they are only visible in the head torch. In the nurse view they SHALL look
normal.

#### Scenario: Sad patient view
- **WHEN** Sadness is dominant and the player is in the patient view
- **THEN** the photo turns grey and the balloon deflates and drifts away

### Requirement: The clock shows how time feels
In the nurse view the clock in room 1A SHALL show the real time. In the patient view it SHALL show 2:40 pm, just before
the party at 3 pm, and run very slowly with Sadness and fast with loud ticking with Fear or Anger.

#### Scenario: Angry patient view
- **WHEN** Anger is dominant and the player is in the patient view
- **THEN** the clock hands race and the ticking is loud

### Requirement: Heartbeat and muffled sound
In the patient view, with Fear or Anger dominant, the player SHALL hear a heartbeat (faster when stronger) and feel a
short pulse in both controllers on each beat. With Sadness dominant, nearby sounds SHALL be muffled, except the
patient's own sounds and the emotion sound of the room.

#### Scenario: Frightened patient view
- **WHEN** Fear is dominant and the player is in the patient view
- **THEN** a heartbeat sounds and both controllers pulse on each beat

### Requirement: Inner voice
When the player enters the patient view, the patient SHALL whisper one thought for his dominant emotion, with an italic
subtitle under the HUD. Each thought SHALL play at most once per conversation.

#### Scenario: Second visit with the same emotion
- **WHEN** the player enters the patient view a second time and the dominant emotion has not changed
- **THEN** no thought is whispered again

#### Scenario: Back to the nurse view
- **WHEN** the player returns to the nurse view
- **THEN** the story objects, clock, heartbeat and sound are exactly as before
