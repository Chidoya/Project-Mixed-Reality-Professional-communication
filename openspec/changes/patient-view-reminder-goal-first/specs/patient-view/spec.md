## ADDED Requirements

### Requirement: Reminder of the patient view during the conversation
While the student has not switched to the patient view in the current conversation, the experience SHALL remind them
of it on the left controller: the Y button pulses, the controller vibrates briefly and a short label explains what Y
does. It SHALL appear after a set number of the student's turns (3), or earlier when the patient's trust drops by a set
amount (10) or more in one turn. The numbers and the text SHALL be editable without code.

#### Scenario: Reminder after a few turns
- **WHEN** the student has spoken 3 turns in a conversation without pressing Y
- **THEN** the Y button on the left controller pulses, the controller vibrates and the label tells what Y does

#### Scenario: Reminder when his trust drops
- **WHEN** his trust drops by 10 or more in one turn and the student has not used Y in this conversation
- **THEN** the reminder appears, also before the third turn

### Requirement: Limits of the patient view reminder
The reminder SHALL appear at most a set number of times (2) per conversation, only when switching is possible at that
moment, and never in the patient view. It SHALL disappear after a few seconds (6) or as soon as the student switches.
A new conversation SHALL start counting again.

#### Scenario: No reminder once the patient view was used
- **WHEN** the student switched to the patient view earlier in this conversation
- **THEN** no reminder appears for the rest of this conversation

#### Scenario: The reminder goes away
- **WHEN** the reminder shows and the student presses Y, or about 6 seconds pass
- **THEN** the highlight and the label disappear

#### Scenario: Not more than twice
- **WHEN** two reminders were shown in this conversation
- **THEN** no further reminder appears until a new conversation starts
