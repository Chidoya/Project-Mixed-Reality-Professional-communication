# Spec Delta

## MODIFIED Requirements

### Requirement: Patient X in room 1A
In Prototype1, Patient X SHALL be an old man with a bandage around his lower right leg (the infected leg), lying in the
bed of room 1A. On screen he SHALL be called "Mr. X", never by a real name. He SHALL lie straight along the bed on his
back with his head on the pillow, above the mattress. The bandage SHALL wrap around the leg without parts of the leg
sticking through it, and SHALL show a small blood stain.

#### Scenario: Entering room 1A
- **WHEN** the player enters room 1A after starting the shift
- **THEN** an old man with a bandaged lower leg lies in the bed

#### Scenario: Head on the pillow
- **WHEN** the player looks at the head end of the bed
- **THEN** the patient's head rests on the pillow and no part of his head or body is inside the mattress

#### Scenario: Bandage around the leg
- **WHEN** the player looks at his lower right leg from any side
- **THEN** the bandage covers the shin all around, with a small red stain, and no skin pokes through it
