# Spec Delta

## ADDED Requirements

### Requirement: LOD doctors
There SHALL be two detailed doctor models, a man and a woman (`DoctorLOD_Male`, `DoctorLOD_Female` in
`Assets/_Project/Prefabs/Characters/DoctorLOD/`), each with Liam's Mixamo rig, his doctor Animator Controller and a
`LODGroup` with three levels: at most about 18,000 triangles up close and at most 3,000 at the farthest level. The
character catalog SHALL offer them as `LOD_Doctor_*` variations with different skin colours and heights.

#### Scenario: Doctor from far away
- **WHEN** a LOD doctor stands about 10 m from the player on the Quest
- **THEN** the doctor is drawn with the farthest level, at most 3,000 triangles

#### Scenario: Doctor variation in a scene
- **WHEN** a builder swaps a character for `LOD_Doctor_M_Dark` with `CharacterVariationEditorTools.SwapToVariation`
- **THEN** the doctor stands at the same place in the same pose, with dark skin and the height of the variation

### Requirement: Doctor face without mask
A LOD doctor SHALL show the whole face (no mask, the skin under the mask repaired) and SHALL have Liam's 14
FaceController face shapes on the nearest level. MouthOpen SHALL open the mouth below a still upper lip and show a dark
mouth, and Blink SHALL close the eyes without a dark smudge on the lids.

#### Scenario: The head doctor speaks
- **WHEN** the head doctor in `Prototype1_LOD` speaks during the debrief
- **THEN** her mouth opens and closes with her voice and her upper lip does not stretch over the open mouth

#### Scenario: Blink
- **WHEN** Blink is at 100 on a LOD doctor
- **THEN** the closed lids have the colour of the skin around the eyes

### Requirement: Doctors in the LOD copy of Prototype1
`Prototype1LodSceneBuilder` SHALL replace the two doctors in the lobby and the head doctor with LOD doctors in
`Prototype1_LOD` only. The head doctor SHALL keep the name `HeadDoctor`, her speech with subtitles, her pointing and her
head turn toward the player. `Prototype1` SHALL not change.

#### Scenario: Debrief in the copy
- **WHEN** the student reaches the head doctor in `Prototype1_LOD` after the conversation
- **THEN** the LOD head doctor gives the debrief as Liam's head doctor did in `Prototype1`

### Requirement: Reproducible doctor models
The doctor models SHALL be made by `Tools/Blender/doctor_lod.py` from the extracted download, without changing the
download, and set up in Unity by `DoctorLodSetup.Run` (menu or batchmode). The script SHALL stop with a message when a
level is outside its triangle budget, a bone is missing, weights are not normalized, or the lips or the upper lip are
not found.

#### Scenario: Make the doctors again
- **WHEN** a developer runs the script with Blender in background mode and then `DoctorLodSetup.Run`
- **THEN** the FBX, textures, materials, prefabs and catalog variations are made again and the download is unchanged
