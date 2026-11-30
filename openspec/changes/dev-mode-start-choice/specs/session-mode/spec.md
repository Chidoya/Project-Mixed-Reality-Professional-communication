# Spec Delta

## Purpose

Lets the player choose at the start of the game between the student experience (Regular mode) and a mode with
developer controls (Dev mode), so one build serves both students and the team.

## ADDED Requirements

### Requirement: Mode choice before the game starts
When the game starts, the player SHALL see a panel in the lobby with two buttons, **Regular mode** and **Dev mode**,
chosen with the laser and the trigger, without a time limit. Until a mode is chosen, nothing else SHALL start.

#### Scenario: First thing the player sees
- **WHEN** the game starts
- **THEN** the mode panel is in front of the player in the lobby with Regular mode and Dev mode

#### Scenario: Choosing a mode
- **WHEN** the player points at Dev mode and pulls the trigger
- **THEN** the panel disappears and the game continues in Dev mode

### Requirement: The choice holds for the run
The chosen mode SHALL hold until the game is closed, also after Try again. It SHALL NOT be remembered between runs:
every new start of the game SHALL ask again.

#### Scenario: Try again keeps the mode
- **WHEN** the player chose Dev mode and presses Try again after the debrief
- **THEN** the game is still in Dev mode and the panel is not shown again

#### Scenario: New start asks again
- **WHEN** the game was closed in Dev mode and is started again
- **THEN** the mode panel is shown and no mode is active yet

### Requirement: What the modes mean
Regular mode SHALL be the student experience, without developer controls. Dev mode SHALL add the developer controls
of the clipboard and SHALL NOT change anything else of the experience (scenario, scoring, debrief).

#### Scenario: Same score in both modes
- **WHEN** the same conversation is played in Regular mode and in Dev mode without using the Dev page
- **THEN** the debrief and the score are the same
