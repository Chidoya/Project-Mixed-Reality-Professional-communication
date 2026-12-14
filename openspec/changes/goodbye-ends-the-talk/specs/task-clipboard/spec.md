# Spec Delta

## ADDED Requirements

### Requirement: Checklist of the patient's needs
In a scenario with needs, the Goal page SHALL show the patient's needs of the day as a checklist in short instructions,
with "Say goodbye" as the last line. The hidden worry SHALL appear without telling what it is. When the server reports
a need as met, its line SHALL be struck through by a drawn pen line with a pen sound, once.

#### Scenario: A need is met
- **WHEN** the student names the feeling he shows and the server reports the need as met
- **THEN** "Name the feeling he shows" is struck through with a drawn line and a pen sound

#### Scenario: The hidden worry
- **WHEN** the day's hidden worry is his dog
- **THEN** the checklist says "Ask about what he hints at" and does not mention the dog
