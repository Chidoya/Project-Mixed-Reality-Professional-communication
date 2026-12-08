# characters Specification

## Purpose
The people on the ward: patients, care staff and visitors in one low-poly style, made by Liam in Blender and set up in
`Assets/Character/`. Scenario code (Jalil's `CharacterPose`, `NpcReactor`, the AI patient) can drive any of them in the
same way, because they share one rig and one set of Animator states.

## Requirements

### Requirement: Set of characters
There SHALL be 18 characters, each in `Assets/Character/<Name>/` with a prefab `<Name>.prefab`:
patients `Patient_Female_Old`, `Patient_Female`, `Patient_Male`, `Patient_Male_Old`, `Patient_Girl`, `Patient_Boy`;
care staff `Doctor_Female`, `Doctor_Male`, `Nurse_Female_Scrubs`, `Nurse_Female_White`, `Nurse_Male_Scrubs`,
`Nurse_Male_White`, `Surgeon_Female`, `Surgeon_Male`, `Porter`; visitors `Visitor_Daughter`, `Visitor_Son`,
`Visitor_Wife`. Materials SHALL be URP Lit.

#### Scenario: Visitor for a scenario
- **WHEN** a scene builder loads `Assets/Character/Visitor_Daughter/Visitor_Daughter.prefab`
- **THEN** it gets a complete character with a Humanoid Animator, without recolouring a patient

### Requirement: Shared rig and Animator states
Every character SHALL have a Humanoid rig with Mixamo bone names and an Animator Controller with the states `Idle`,
`Talking`, `Sitting`, `Laying`, `Sad`, `Angry` and `Crying`. All characters SHALL share the same clips from
`Assets/Character/Animations/` through Humanoid retargeting.

#### Scenario: Play a state on any character
- **WHEN** code calls `Animator.Play("Angry")` on any of the 18 characters
- **THEN** the character plays the angry animation

#### Scenario: Patient in bed
- **WHEN** a patient is placed on `Anchor_Laying` of a room with the start pose Laying
- **THEN** the patient lies in the bed in Play mode

### Requirement: Pose preview in the editor
Characters placed in Liam's scenes SHALL show their pose (Laying, Sitting, Idle) in edit mode through
`EditorPosePreview`, instead of a T-pose. In Play mode the Animator SHALL take over.

#### Scenario: Open the scene
- **WHEN** Liam opens `liam_u_afdeling.unity` without entering Play mode
- **THEN** the patients lie or sit in their pose

### Requirement: Reproducible setup
**ProCommVR > Characters > Setup** (`CharacterSetup`) SHALL import the FBX files, create or update the controllers,
materials and prefabs, and keep components that were added to an existing prefab. It SHALL also run in batchmode, for
all characters or only the named ones.

#### Scenario: Update two characters
- **WHEN** Liam runs `CharacterSetup.RunBatch -characters Visitor_Daughter,Porter`
- **THEN** only those two characters are set up again and the others are not touched
