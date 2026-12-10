# Spec Delta

## Purpose

How a character on the ward looks is data: a base model plus colours, parts, height and weight. Scenes and shift tasks
pick a variation instead of a fixed model, so patients and staff do not all look alike.

## ADDED Requirements

### Requirement: Variations as data
Each look of a character SHALL be a `CharacterVariation` asset with a base model, a category (patient, staff, visitor),
an age group, a gender, colours per material slot (skin, hair, top, bottom, shoes), parts to hide, a height, a weight,
the poses it may take and whether it may appear in room 1A. A catalog asset SHALL list all variations. Adding or
changing a variation SHALL NOT need code.

#### Scenario: Designer adds a patient
- **WHEN** a designer duplicates a variation asset, changes the hair colour and the weight and adds it to the catalog
- **THEN** the new variation can be picked by a shift task without a code change

### Requirement: Applying a variation
Applying a variation SHALL change only the instance in the scene: its colours, hidden parts, height and weight. Liam's
prefabs, materials and FBX files SHALL stay unchanged. A standing character SHALL keep its feet on the floor, a lying or
sitting character SHALL keep its hips in place. Applying SHALL NOT allocate memory every frame.

#### Scenario: Taller patient in bed
- **WHEN** a variation with height 1.05 is applied to the lying Patient X
- **THEN** his hips stay on the mattress and Liam's `PatientX_Scenario1` prefab is unchanged

### Requirement: New surgical nurse
The new nurse model SHALL have at most 3,000 triangles, Liam's skeleton (25 Mixamo bones with the same names) and
textures of at most 1024 pixels, and SHALL play Liam's Animator states through Humanoid retargeting. Cap, mask and gloves
SHALL be separate parts that a variation can hide. It SHALL be made by a script in `Tools/Blender/` from a copy of the
download, so it can be made again.

#### Scenario: Nurse talks
- **WHEN** the nurse prefab plays the `Talking` state
- **THEN** the body moves with Liam's animation and no part stays in the T-pose

### Requirement: Staff in Prototype1
The female nurses and surgeons in Prototype1 SHALL be variations of the new nurse, at the place and in the pose of
Liam's staff; male staff SHALL be variations of Liam's male models; no two staff members next to each other SHALL have
the same variation.

#### Scenario: Lobby
- **WHEN** the player starts in the lobby of Prototype1
- **THEN** the nurses there are new nurse variations that differ from each other

### Requirement: Patient chosen by the shift task
A shift task SHALL be able to name the variation of its patient. In Prototype1 task 1 SHALL use a variation that fits
Mr. X, 51, applied on Liam's Patient X so his bandage, face and patient view props stay.

#### Scenario: Task 1
- **WHEN** Prototype1 is built
- **THEN** Patient X in room 1A carries the variation named by task 1 and still has his bandage
