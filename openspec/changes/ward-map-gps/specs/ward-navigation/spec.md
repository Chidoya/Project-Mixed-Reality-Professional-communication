# Spec Delta

## Purpose

Helps the student find the way on the ward: a readable floor plan on the wall with live dots, and a small GPS in the
view that points to the current goal of the shift.

## ADDED Requirements

### Requirement: Readable wall map
The floor plan on the corridor wall SHALL be drawn in the colours of the game's HUD, with every room number readable
from 1.5 m, a title and a legend that explains the dots.

#### Scenario: Reading the map
- **WHEN** the player stands 1.5 m in front of the map
- **THEN** room 1A, the briefing room and the reception desk can be read and the legend explains the dots

### Requirement: Live dots
The "You are here" dot SHALL follow the player's position in real time and smoothly. A target dot SHALL show the current
goal: the reception desk before the shift, the room of the current task while it is open, the doctor after the
conversation and the reception desk after the shift. Updating the dots SHALL NOT allocate memory every frame.

#### Scenario: Walking
- **WHEN** the player walks from the lobby to room 1A
- **THEN** the "You are here" dot moves along with the player on the map

#### Scenario: Task starts
- **WHEN** the shift starts and task 1 is in progress
- **THEN** the target dot moves to room 1A

### Requirement: GPS minimap
In the nurse view a compact minimap SHALL stay just under the talk status line at the top of the view, showing the area
around the player turned with the head, the player's dot, the target dot and a route along the corridors or an arrow to
the target when it is outside the minimap. It SHALL draw on top of the world, SHALL NOT overlap the status line and SHALL
be hidden in the patient view, on black screens and during the debrief.

#### Scenario: Find room 1A
- **WHEN** the shift has started and the player is in the lobby
- **THEN** the minimap shows a route from the player to room 1A

#### Scenario: Patient view
- **WHEN** the player switches to the patient view
- **THEN** the minimap is hidden, and it returns when the player switches back
