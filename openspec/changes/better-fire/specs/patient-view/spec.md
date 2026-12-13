# Spec Delta

## ADDED Requirements

### Requirement: Fire at Anger
When Patient X feels Anger in the patient view, each fire in the room SHALL show flickering flames that stay upright
when the player tilts their head, a glow at the base, rising sparks, a little smoke and a scorch mark under the fire
that grows with the anger.

#### Scenario: Patient becomes angry
- **WHEN** the dominant emotion of Patient X becomes Anger while the student is in the patient view
- **THEN** fires with flames, sparks and smoke appear in room 1A and scorch marks grow under them

### Requirement: Fire on a surface, light nearby
A fire SHALL stand on the surface under it (furniture, mattress or floor), not float and not burn on Patient X's feet.
The flickering fire light SHALL hang near the fires. Anger SHALL keep at most one extra realtime light, at most 200
particles per system and no realtime shadows.

#### Scenario: Fire on the furniture
- **WHEN** the fire on the nightstand burns
- **THEN** the bottom of its flames is on the top of the nightstand, within 2 cm

#### Scenario: Budget
- **WHEN** Anger is at full strength
- **THEN** every particle system has at most 200 particles and Anger has one extra realtime light without shadows
