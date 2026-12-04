# Spec Delta

## MODIFIED Requirements

### Requirement: Start at the staff station
The player SHALL start in the lobby at the staff station, with the clipboard open on Tasks and task 1 Waiting. Nothing
SHALL happen in the patient rooms until the player has chosen a mode and then starts the shift by pointing at the
computer on the staff station with the laser and pulling the trigger. There SHALL be no timer.

#### Scenario: Start the shift
- **WHEN** the player has chosen a mode and selects the computer on the staff station
- **THEN** task 1 becomes In progress, an orange sign "TASK 1: Mr. X" appears at the door of room 1A and the floor plan
  marks room 1A

#### Scenario: Computer before the mode choice
- **WHEN** no mode is chosen yet and the player selects the computer on the staff station
- **THEN** the shift does not start and the computer tells the player to choose a mode first
