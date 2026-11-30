# task-clipboard Specification

## Purpose
The player sees what to do on a clipboard in their hand, like a real nurse, instead of on a sign on the wall. The
clipboard holds the case briefing, tips and the task list of the shift.

## Requirements

### Requirement: Clipboard in the hand
The clipboard SHALL start in the player's left hand. **X** on the left controller SHALL put it down on the staff
station or take it back. Pages SHALL be turned with `<` and `>` (laser and trigger). The clipboard SHALL be hidden in
the patient view.

#### Scenario: Put down and take back
- **WHEN** the player presses X while holding the clipboard
- **THEN** the clipboard lies on the staff station, and pressing X again puts it back in the left hand

### Requirement: Pages
The clipboard SHALL have the pages Case, Guide and Tasks. A Dev page (emotion buttons, trust slider, microphone choice,
AI drives, restart talk) SHALL only exist when Dev Mode is on.

#### Scenario: Normal build
- **WHEN** Dev Mode is off
- **THEN** the player can only open Case, Guide and Tasks

### Requirement: Case and guide from the scenario
The Case page SHALL show the briefing from the scenario file (who the patient is, why he has to stay, what is going on
today, the task and a GOAL list). The Guide page SHALL show tips per state of the patient, titled by what the player
sees in the patient view, so the player has to look (Y) to know which tip applies. Both SHALL be available in the lobby,
before the conversation starts.

#### Scenario: Briefing before the conversation
- **WHEN** the player is in the lobby and the AI server is ready
- **THEN** the Case page shows the briefing of `disappointed_patient` without starting a conversation

### Requirement: Task list with status
The Tasks page SHALL list the tasks of the shift with room, a one-line goal and a status: Waiting, In progress, Done or
Failed (with the reason). The tasks SHALL be data in the inspector of the shift, not code.

#### Scenario: Failed task
- **WHEN** a conversation ends with a critical error
- **THEN** after the debrief the task shows Failed with the reason on the clipboard
