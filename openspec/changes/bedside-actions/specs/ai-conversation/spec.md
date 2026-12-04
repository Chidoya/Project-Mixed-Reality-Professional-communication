# Spec Delta

## ADDED Requirements

### Requirement: Offered action and acceptance per turn
When the scenario defines bedside actions, every turn result SHALL say which action the student offered in that
sentence (or none) and whether the patient accepts it. The patient's spoken reply SHALL match that answer.

#### Scenario: Patient agrees to a drink
- **WHEN** the student says "Would you like something to drink?" and the patient agrees
- **THEN** the turn result names the drink action as offered and accepted, and the reply says yes

#### Scenario: No action offered
- **WHEN** the student asks an open question without offering anything
- **THEN** the turn result names no offered action
