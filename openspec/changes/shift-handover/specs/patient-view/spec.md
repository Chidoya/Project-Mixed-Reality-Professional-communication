# Spec Delta

## MODIFIED Requirements

### Requirement: Switch between nurse view and patient view
The player SHALL switch between the nurse view and the patient view with **Y** on the left controller, with a short
fade. A switch SHALL only be possible while a conversation is open and the player is within 3.5 m of the patient, or in
the Y step of the briefing tutorial (`shift-briefing`), and at least 2 s after the previous switch. Switches per
conversation SHALL NOT be limited. A conversation that ends in the patient view SHALL return the player to the nurse view.

#### Scenario: Switch near the patient
- **WHEN** a conversation is open and the player is within 3.5 m of the patient and presses Y
- **THEN** the screen fades and the player sees the room from the patient's eyes

#### Scenario: Too far away
- **WHEN** a conversation is open but the player is in the lobby and presses Y
- **THEN** the view does not change

#### Scenario: No switch limit
- **WHEN** the player has switched more than three times in one conversation
- **THEN** the next Y press still switches, as long as 2 s have passed

#### Scenario: Tutorial switch
- **WHEN** the tutorial asks for Y in the briefing room and the player presses Y
- **THEN** the player sees through a colleague's eyes, it does not count as a switch of a conversation, and Y does
  nothing outside the tutorial and outside a conversation
