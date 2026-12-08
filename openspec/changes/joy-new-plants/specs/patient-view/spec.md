# Spec Delta

## ADDED Requirements

### Requirement: Wild plants at Joy
When Patient X feels Joy in the patient view, wild plants and grass from the nature kit SHALL grow from the floor of
room 1A and sway gently, instead of potted plants. They SHALL stand on the floor, not float and not stand in furniture,
the bed, the walls or the player's spot. Joy SHALL keep at most one extra realtime light (the sunbeam), at most 200
particles per system and no realtime shadows.

#### Scenario: Patient becomes happy
- **WHEN** the dominant emotion of Patient X becomes Joy while the student is in the patient view
- **THEN** three clusters of wild plants grow from the floor of room 1A and the sun shines through the window

#### Scenario: Plants on the floor
- **WHEN** the plants have grown
- **THEN** the bottom of each cluster is within 2 cm of the floor and no cluster overlaps furniture
