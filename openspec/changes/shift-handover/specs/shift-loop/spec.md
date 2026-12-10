# Spec Delta

## MODIFIED Requirements

### Requirement: Start at the staff station
The player SHALL start in the lobby at the staff station, with the clipboard open on Tasks and task 1 Waiting. Nothing
SHALL happen in the patient rooms until the player starts the shift by pointing at the computer on the staff station
with the laser and pulling the trigger. The first start of the shift in a run SHALL lead through the briefing room
(tutorial and handover) back to the lobby before task 1 starts; Try again SHALL skip the briefing. There SHALL be no
timer.

#### Scenario: Start the shift
- **WHEN** the player selects the computer on the staff station for the first time
- **THEN** the briefing runs, and back in the lobby task 1 becomes In progress, an orange sign "TASK 1: Mr. X" appears at
  the door of room 1A and the floor plan marks room 1A

#### Scenario: Try again skips the briefing
- **WHEN** the player presses A (Try again) after the debrief
- **THEN** the player is back at the patient with a new conversation, without the briefing
