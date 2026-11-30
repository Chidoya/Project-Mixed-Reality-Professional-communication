# Spec Delta

## MODIFIED Requirements

### Requirement: No feedback in the nurse view
The nurse view SHALL NOT show a progress bar, emotion values or trust. Only the patient's voice, face and body show how
the conversation goes. The only exception SHALL be the Dev page of the clipboard in Dev mode.

#### Scenario: Nurse view during a conversation
- **WHEN** the player talks with the patient in the nurse view in Regular mode
- **THEN** no meter, bar or score is visible

#### Scenario: Dev page in Dev mode
- **WHEN** the player opens the Dev page of the clipboard in Dev mode during a conversation
- **THEN** the Dev page shows the patient's emotion and trust, and no progress bar or HUD appears in the nurse view
