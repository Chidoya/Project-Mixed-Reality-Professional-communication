# Spec Delta

## ADDED Requirements

### Requirement: Prototype1 follows Liam's current ward
Prototype1 SHALL be built from Liam's U-ward scene as his own builder makes it, by `Prototype1SceneBuilder`, never by
editing Liam's scene by hand. After a rebuild the places the flow needs SHALL still work: the teleport areas of the
lobby, the corridors, room 1A and the briefing room, Patient X in room 1A, the signs, the ambience, the clipboard and the
AI conversation flow to the doctor and back.

#### Scenario: Rebuild after Liam's update
- **WHEN** `jalil` is merged with Liam's newest work and Liam's U-ward builder and `Prototype1SceneBuilder` run again
- **THEN** the Prototype1 smoke test passes without hand edits in any scene

#### Scenario: A downloaded building does not replace the ward silently
- **WHEN** a new building model is available that has another floor plan than the U-ward
- **THEN** Prototype1 keeps the U-ward until the team decides otherwise, and the decision is recorded
