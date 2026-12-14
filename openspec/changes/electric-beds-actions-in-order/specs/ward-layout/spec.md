# Spec Delta

## ADDED Requirements

### Requirement: Electric beds in every patient room
Every patient bed in the U-ward SHALL be the electric hospital bed (frame, two-part mattress with a hinged head
section, side rails, a remote control on a cord), with the head end against the outer wall and the same names as
before (`Furniture/Bed`, `Bed_2`, `Bed_3`, `Anchor_Laying`), so the nightstand, chair, curtains and props keep their
places. Only the bed of room 1A in Prototype1 SHALL be usable; the others are flat and their remotes are decoration.

#### Scenario: Rooms after the rebuild
- **WHEN** the U-ward is rebuilt
- **THEN** all 15 rooms have the electric bed, at the mattress height of before, and the scene tests for the room
  layout pass

#### Scenario: Patient in another room
- **WHEN** a patient lies in room 2A
- **THEN** he lies on the flat electric bed and its remote does nothing
