# hospital-ward Specification

## Purpose
The setting of the experience: one hospital ward on a single floor, the way a nurse really works on one ward,
instead of a hospital with several floors. Built by Liam (U-shaped ward, scene `Prototype1`), used by the shift loop.

## Requirements

### Requirement: Single-floor ward
The experience SHALL take place on one U-shaped ward on a single floor: patient rooms around the U and a central core
with the staff station (lobby), the briefing room with the doctor and the other ward rooms. Every place the player needs
SHALL be reachable on foot or by teleport without loading another level. A lift and stairs MAY be visible, but SHALL NOT
be usable.

#### Scenario: Player reaches the patient room from the lobby
- **WHEN** the player starts at the staff station in the lobby
- **THEN** the player can walk or teleport to room 1A without a lift, a floor change or a scene load

#### Scenario: Lift is decoration only
- **WHEN** the player points at or walks to the lift or the stairs
- **THEN** nothing happens and the player stays on the ward

### Requirement: Movement on the ward
The player SHALL be able to move by walking physically and by teleporting to the teleport areas of the lobby, the
corridors, room 1A and the briefing room.

#### Scenario: Teleport to the briefing room
- **WHEN** the player teleports onto the teleport area of the briefing room
- **THEN** the player stands in the briefing room

### Requirement: Orientation on the ward
A floor plan of the ward SHALL hang in the corridor next to the lobby entrance, with markers for "You are here", the
patient room, the staff station and the doctor. When a task is active, the plan SHALL also mark the room of that task.

#### Scenario: Active task on the floor plan
- **WHEN** the shift has started and task 1 is in progress
- **THEN** the floor plan shows "TASK 1" at room 1A

### Requirement: Hospital ambience
The ward SHALL play quiet, looping background voices (hospital babble) from several 3D sources in the lobby and the
corridors, so it does not feel empty. The voices SHALL NOT form an understandable conversation.

#### Scenario: Ambience while walking
- **WHEN** the player walks from the lobby into a corridor
- **THEN** the background voices change in loudness with the distance to their sources
