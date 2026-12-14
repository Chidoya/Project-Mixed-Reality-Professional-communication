# Spec Delta

## ADDED Requirements

### Requirement: Electric bed with a remote control
The patient's bed in room 1A SHALL have a head section that the student moves with a remote control on a cord at the
side rail. While the up or down button is held, the head section SHALL move smoothly between flat and its highest
angle (about 60 degrees) with a motor sound, and stop when the button is released or a limit is reached.

#### Scenario: Raising the head end
- **WHEN** the student grabs the remote and holds the up button
- **THEN** the head section rises while the button is held, the motor hums, and it stops at the top or on release

#### Scenario: Lowering it again
- **WHEN** the student holds the down button
- **THEN** the head section goes down to flat and stops there

### Requirement: He sits up in the bed
The patient SHALL stay in his lying pose while his upper body follows the head section, so he sits up in the bed and
not on its edge. His head and face SHALL keep working (looking at the student, expressions). A new conversation SHALL
put the bed flat and him lying again. The `getting_up` start (sitting on the edge) SHALL stay as it is.

#### Scenario: Bed raised
- **WHEN** the head section is at 45 degrees
- **THEN** his back lies against it, his head is above the pillow and he still looks at the student

#### Scenario: Try again
- **WHEN** a new conversation starts after the bed was raised
- **THEN** the bed is flat and he lies as at the start

### Requirement: Asking before raising him
Raising the head section past half of its range SHALL count as sitting up, once per conversation. When the patient said
yes to sitting up (or asked for it himself), it SHALL be the `helped_sit_up` action with its reaction. Without his yes
it SHALL be the event `bed_raised_unasked`: a short startled line and a small loss of trust, after which he sits up
anyway. Lowering the bed flat again SHALL send the silent event `bed_lowered`.

#### Scenario: Raised after his yes
- **WHEN** the student offered to help him sit up, he said yes, and the student raises the bed
- **THEN** `helped_sit_up` is sent once and he reacts as before

#### Scenario: Raised without asking
- **WHEN** the student raises the bed without offering it first
- **THEN** `bed_raised_unasked` is sent, he says a line like "Whoa... warn me first?" and his trust drops a little

### Requirement: Drinking needs sitting up
The patient SHALL only drink when he sits up (head section raised past half, or sitting on the edge). Handed the glass
while lying flat, he SHALL ask to be raised first (event `water_while_lying`, no effect on the meters) and not take
the glass; the drink stays possible once he sits up.

#### Scenario: Glass while lying
- **WHEN** he accepted a drink and the student brings the glass while the bed is flat
- **THEN** he says "Can you raise my bed first? I'll spill it.", does not drink, and the glass stays unlocked

#### Scenario: Glass after sitting up
- **WHEN** the bed is raised and the student brings the glass
- **THEN** he drinks and `gave_water` is sent as before
