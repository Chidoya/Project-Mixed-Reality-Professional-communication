# Spec Delta

## MODIFIED Requirements

### Requirement: Pages
The clipboard SHALL have the pages Case, Guide and Tasks. A Dev page (emotion buttons, trust slider, microphone choice,
AI drives, restart talk) SHALL only exist when Dev mode was chosen at the start of the game. It SHALL be the last page.

#### Scenario: Normal build
- **WHEN** Regular mode was chosen
- **THEN** the player can only open Case, Guide and Tasks

#### Scenario: Dev mode
- **WHEN** Dev mode was chosen
- **THEN** the player can open Case, Guide, Tasks and Dev, and the Dev controls change the patient's emotion and trust
