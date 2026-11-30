# Spec Delta

## ADDED Requirements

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
