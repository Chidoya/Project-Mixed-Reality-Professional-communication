# Spec Delta

## Purpose

The briefing room before the shift: a hands-on tutorial of the controls and the spoken handover of the patient of the
day by the night nurse.

## ADDED Requirements

### Requirement: Briefing room before the shift
When the player starts the shift for the first time in a run, the player SHALL be moved (fade) to a seat at the table in
the briefing room, with two or three colleagues and the night nurse. After the tutorial and the handover the player
SHALL be moved (fade) back to the lobby, where the task starts.

#### Scenario: First start of the shift
- **WHEN** the player has entered a name, chosen a mode and selects the computer in the lobby
- **THEN** the screen fades and the player sits at the briefing table with the colleagues

#### Scenario: Back to the lobby
- **WHEN** the handover has ended
- **THEN** the screen fades, the player stands in the lobby and task 1 is In progress

### Requirement: Hands-on tutorial of the controls
A colleague SHALL explain each control, why it is there, and wait until the player has tried it: move with the
joystick, point and select with the laser and trigger, talk, enter the patient view with Y and leave it with Y. Ending a
conversation by holding B SHALL only be explained. Each step SHALL show a hint on the controller and repeat it after a
timeout. The steps and their texts SHALL be data, not code.

#### Scenario: The player waits too long
- **WHEN** the tutorial asks the player to select the handover sheet and nothing happens for the timeout
- **THEN** the colleague repeats the hint and the step still waits

#### Scenario: Talk step
- **WHEN** the colleague says "Say hello" and the microphone hears the player speak for half a second
- **THEN** the colleague answers with a fixed line and the next step starts, and no conversation turn is sent

#### Scenario: Microphone not working
- **WHEN** the talk step times out twice
- **THEN** the colleague says the microphone may be off and the tutorial continues

### Requirement: Patient view on a colleague
In the tutorial, Y SHALL move the player into the eyes of a colleague at the table: the player sees themself as the
white figure with a trust aura (fixed demo trust), and hears one thought of the colleague with a subtitle. The colleague
SHALL first explain why the view exists: to see how the other person experiences the nurse and what they need.

#### Scenario: Seeing oneself
- **WHEN** the tutorial asks for Y and the player presses Y
- **THEN** the screen fades, the player looks from the colleague's seat at a white figure with a gold aura in their own
  place, and the colleague's thought plays

### Requirement: Spoken handover of the day
The night nurse SHALL tell, in 4 to 6 spoken lines with subtitles, who the patient is, why he stays, how his night
was, what he took and did not take, and how he is now. The sentences SHALL come from templates in the scenario file,
filled in with the drawn day, the same day as the clipboard. The hidden worry SHALL NOT be told.

#### Scenario: Afraid and nauseous day
- **WHEN** the day is afraid, nauseous, with the night note "Rang the call bell three times during the night."
- **THEN** the night nurse says he rang the bell three times, that he drank very little because he feels sick, and that
  he is restless and keeps asking about his leg, and does not mention his brother

#### Scenario: No voice available
- **WHEN** the AI server cannot speak the lines
- **THEN** the subtitles are shown for the same time and the briefing continues

### Requirement: Replay the handover
Before the conversation starts, the clipboard SHALL offer "Replay handover", which plays the handover lines again where
the player stands.

#### Scenario: Replay in the lobby
- **WHEN** the player is back in the lobby and selects "Replay handover"
- **THEN** the night nurse's lines play again with subtitles, without a teleport
