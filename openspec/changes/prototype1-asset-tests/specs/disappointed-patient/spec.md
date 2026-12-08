# Spec Delta

## ADDED Requirements

### Requirement: Patient X lies well in every look
For every character variation allowed in room 1A, Patient X SHALL lie on his back along the bed with his head at the
head end on the pillow, his hips on the mattress, and no part of his body inside the bed frame, the chair, the walls or
the equipment, or sunk into the mattress, by more than 2 cm. The same SHALL hold when he is helped to sit up.

#### Scenario: Heavier variation
- **WHEN** Prototype1 runs with the heavier variation of Mr. X
- **THEN** his body stays above the mattress and inside the bed rails within 2 cm

#### Scenario: Automatic check
- **WHEN** the Prototype1 assets test runs
- **THEN** every variation allowed in room 1A is checked and the test names the variation, the body part and the object
  for any clipping
