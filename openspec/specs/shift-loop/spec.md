# shift-loop Specification

## Purpose
The game loop around the scenarios: start a shift at the staff station, go to the patient, talk, go to the doctor for
the debrief, then try again or finish the shift. Today the loop plays one task (room 1A, Mr. X, the disappointed
patient); more tasks are planned.

## Requirements

### Requirement: Start at the staff station
The player SHALL start in the lobby at the staff station, with the clipboard open on Tasks and task 1 Waiting. Nothing
SHALL happen in the patient rooms until the player starts the shift by pointing at the computer on the staff station
with the laser and pulling the trigger. There SHALL be no timer.

#### Scenario: Start the shift
- **WHEN** the player selects the computer on the staff station
- **THEN** task 1 becomes In progress, an orange sign "TASK 1: Mr. X" appears at the door of room 1A and the floor plan
  marks room 1A

### Requirement: To the doctor after every conversation
After the black ending screen of a conversation, the player SHALL be moved (fade) to the briefing room in front of the
doctor, who says a short line and opens the debrief.

#### Scenario: Conversation finished
- **WHEN** a conversation ends for any reason
- **THEN** the player sees the black ending screen and then stands in front of the doctor in the briefing room

### Requirement: Retry or finish
After the debrief, the task SHALL become Done or Failed (critical error, escalated) and a short SHIFT REPORT (task,
status, score) SHALL be shown. The player SHALL choose **Try again (A)**, which starts a new conversation and sets the
task back to In progress, or **Finish shift (B)**, which shows a black SHIFT FINISHED screen with the total score and the
tasks. The score of a task SHALL be the score of its last attempt; the total SHALL be the sum over the tasks.

#### Scenario: Try again
- **WHEN** the player presses A after the debrief
- **THEN** the player is back at the patient with a new conversation and the task is In progress

#### Scenario: Finish shift
- **WHEN** the player presses B after the debrief
- **THEN** the screen goes black with SHIFT FINISHED, the total score and the tasks
