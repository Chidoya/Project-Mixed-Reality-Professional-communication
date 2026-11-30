# character-faces Specification

## Purpose
Every character has a simple face that shows emotion, so the student can read how a patient feels from the face, not
from numbers. The face follows the body and looks at the player. Built by Liam (`Assets/Hospital/Scripts/Face/`,
namespace `ProCommVR.Hospital.Face`). Which emotion the AI patient shows is decided in the spec `ai-conversation`.

## Requirements

### Requirement: Expressions
All 18 characters SHALL have a face with blendshapes and a `FaceController` with the expressions `Neutral`, `Happy`,
`Sad`, `Angry`, `Worried`, `Surprised`, `Pain` and `Crying`. The weights per expression SHALL be data
(`Assets/Hospital/Data/FacePresets.asset`), not code. A change of expression SHALL blend smoothly.

#### Scenario: Code sets an expression
- **WHEN** code calls `GetComponentInChildren<FaceController>().SetExpression(FaceExpression.Angry)`
- **THEN** the face blends to the angry expression

#### Scenario: Pain is readable
- **WHEN** the expression is `Pain`
- **THEN** the eyes are squeezed and the teeth are clenched

### Requirement: Face follows the Animator
`FaceFromAnimator` SHALL set the face from the Animator state: `Angry`, `Sad` and `Crying` give that expression, the
other states the rest expression. An expression set from outside SHALL win for 5 s or until the Animator state changes.

#### Scenario: Animator plays Crying
- **WHEN** a character's Animator goes to the state `Crying`
- **THEN** the face cries, without extra code

### Requirement: Living face
The face SHALL blink by itself every 2.5 to 5.5 s (sometimes twice), SHALL NOT blink while crying or in pain, and SHALL
roll tear drops down the face when the tears are strong. While a speaker sets `FaceController.TalkLevel` (the AI
patient, the doctor), the mouth SHALL open with it, on top of the emotion.

#### Scenario: Crying patient
- **WHEN** a patient shows the `Crying` expression
- **THEN** tears roll down and fall from the face and the patient does not blink

### Requirement: Looking at the player
`HeadLookAt` SHALL turn the head and neck towards the player's camera within 3 m, at most 60 degrees to the side and
25 degrees up or down, and at most 30 degrees to the side when the character lies in bed. In the mode `AvoidGaze` the
character SHALL look away and down instead.

#### Scenario: Player walks to the bed
- **WHEN** the player comes within 3 m of a sitting patient
- **THEN** the patient turns the head towards the player

#### Scenario: Patient avoids the gaze
- **WHEN** `HeadLookAt.Mode` is `AvoidGaze` and the player comes close
- **THEN** the patient looks away and down
