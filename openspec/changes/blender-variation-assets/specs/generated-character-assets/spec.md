# Spec Delta

## Purpose

Character variation models that are made by scripts in Blender from copies of Liam's characters, so every model can be
made again and stays in Liam's rig and budget.

## ADDED Requirements

### Requirement: Made by script from copies
Every generated character model SHALL come from a script in `Tools/Blender/` that runs headless, opens a copy of a
source file and writes to `Assets/_Project/Art/Generated/`. Liam's files SHALL never be opened for writing.

#### Scenario: Make the models again
- **WHEN** a developer runs the script with Blender in background mode
- **THEN** the same models appear in `Assets/_Project/Art/Generated/Characters/` and Liam's files are unchanged

### Requirement: Same rig and budget
A generated model SHALL have Liam's 25 Mixamo bones with the same names, rest pose and scale, his six material slots,
his face shape keys, at most 3,000 triangles and no texture larger than 1024 pixels, so it plays Liam's animations.

#### Scenario: Generated patient lies in bed
- **WHEN** a generated patient plays the `Laying` state
- **THEN** the pose matches Liam's model with the same animation

### Requirement: Body, hair and sleeves
Generated models SHALL offer a heavier and a thinner body and shorter and fuller hair as blend shapes, and short sleeves
as a model variant. A `CharacterVariation` SHALL be able to set these.

#### Scenario: Heavier patient
- **WHEN** a variation sets the weight to 1.12 on a generated model
- **THEN** the body blend shape `Body_Heavy` is used instead of stretching the whole model

### Requirement: Checked in Play mode
Every generated variation SHALL load, play `Idle` and `Sitting` or `Laying`, and pass the clipping check: no part below
the floor, the seat or the mattress, and no part inside the chair or the bed, beyond 2 cm.

#### Scenario: Test run
- **WHEN** `RunGeneratedCharacters` runs
- **THEN** every generated variation passes or the test names the variation, the pose and the object it clips into
