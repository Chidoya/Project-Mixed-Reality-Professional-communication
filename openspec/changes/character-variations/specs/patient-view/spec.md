# Spec Delta

## ADDED Requirements

### Requirement: The patient sees the new nurse
In the patient view the student SHALL be the new surgical nurse model, shown as the white figure with the trust aura.
From the student's own eyes the nurse's head, hair, cap and mask SHALL never be visible.

#### Scenario: Looking down in the patient view
- **WHEN** the student switches to the patient view
- **THEN** the patient sees the new nurse as a white figure with the aura of the current trust

#### Scenario: Own view
- **WHEN** the student looks down in the nurse view with the avatar visible
- **THEN** the student sees the body but not the own head, hair, cap or mask
