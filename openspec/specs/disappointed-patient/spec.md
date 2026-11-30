# disappointed-patient Specification

## Purpose

Patient X of scenario 1: an old man with an infected leg who has to stay for IV antibiotics while his granddaughter's
birthday party is today. Covers how he appears and how he shows what he feels.

## Requirements

### Requirement: Patient X in room 1A
In Prototype1, Patient X SHALL be an old man with a bandage around his lower right leg (the infected leg), lying in the
bed of room 1A. On screen he SHALL be called "Mr. X", never by a real name.

#### Scenario: Entering room 1A
- **WHEN** the player enters room 1A after starting the shift
- **THEN** an old man with a bandaged lower leg lies in the bed

### Requirement: Face and gaze show the emotion
The patient's face and gaze SHALL show his dominant emotion in both the nurse view and the patient view: happy for Joy,
angry for Anger, worried for Fear, sad for Sadness and crying with tears when Sadness is very strong. The face SHALL be
fully expressed at the same strength at which the room fully reacts in the patient view.

#### Scenario: Very sad patient in the nurse view
- **WHEN** Sadness is very strong and the player is in the nurse view
- **THEN** the patient cries with tears while the room itself looks normal

#### Scenario: Angry patient looks at the nurse
- **WHEN** Anger is dominant
- **THEN** the patient stares at the nurse

### Requirement: Birthday card opens on a positive offer
A birthday card from his granddaughter SHALL lie closed on the bedside table. It SHALL open when the student offers a
video call or a small step, or when the conversation ends well. Trying again SHALL close it again.

#### Scenario: Student offers a video call
- **WHEN** the student suggests a video call with the granddaughter
- **THEN** the birthday card on the bedside table opens

#### Scenario: Try again
- **WHEN** the player chooses Try again after the debrief
- **THEN** the birthday card is closed again
