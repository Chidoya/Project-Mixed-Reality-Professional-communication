# shift-briefing

## ADDED Requirements

### Requirement: The button to press lights up
In each tutorial step that asks for a control, the button to use SHALL light up on the controller model of the right
hand or left hand, and the controller SHALL vibrate briefly when the step starts and when the hint repeats. The light
SHALL go out when the step is done.

#### Scenario: Y step
- **WHEN** the colleague asks the player to press Y
- **THEN** the Y button on the left controller pulses and the left controller vibrates once, until Y is pressed

### Requirement: Speech above the speaker
Spoken lines of the colleagues and the night nurse in the briefing room SHALL appear as a speech bubble above the
speaker's head, turned to the player, split into short parts for long lines. The colleague's thought in the colleague
view and Replay handover in the lobby SHALL stay in front of the player.

#### Scenario: Handover
- **WHEN** the night nurse says a handover line
- **THEN** the line appears above her head and not on a panel in front of the player

#### Scenario: Replay in the lobby
- **WHEN** the player chooses Replay handover in the lobby
- **THEN** the lines appear in front of the player
