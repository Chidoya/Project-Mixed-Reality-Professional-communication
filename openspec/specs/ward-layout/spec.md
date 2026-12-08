# ward-layout Specification

## Purpose
The layout and object names of Liam's U-shaped ward (`Assets/Scenes/liam_u_afdeling.unity`, built by
`Assets/Hospital/Editor/UWard/`). What the player experiences on the ward (one floor, movement, floor plan, ambience) is
in the spec `hospital-ward`; this spec covers which rooms exist and which names the scene builders of the shift and
Prototype1 can rely on. Name details: `docs/Plattegrond/namen.md`, sizes: `docs/Plattegrond/maten.md`.

## Requirements

### Requirement: Rooms of the ward
The ward SHALL have 15 patient rooms: `1A` to `1D` in the left arm (`Floor1`), `2A` to `2G` along the bottom corridor
(`Floor2`) and `3A` to `3D` in the right arm (`Floor3`). Rooms `1C`, `3C` and `2G` SHALL have two beds, `2E` and `2F`
three beds, all other rooms one bed. Shared rooms SHALL have a curtain (`Furniture/Curtain`). The core SHALL contain the
reception desk, the briefing room, the family room, the rest room, the medication room and separate toilets for men and
women.

#### Scenario: Shared room
- **WHEN** the player enters room 2E
- **THEN** the room has three beds, each with a chair and a nightstand, and a curtain

#### Scenario: Core rooms
- **WHEN** the scene is built
- **THEN** `Core/BriefingRoom`, `Core/FamilyRoom`, `Core/RestRoom`, `Core/MedicationRoom`, `Core/Toilet_Men` and
  `Core/Toilet_Women` exist under `Hospital`

### Requirement: Stable room names
Everything SHALL be under the root `Hospital`, and a rebuild SHALL keep the names. Per room, scene builders of other
developers SHALL find `FloorN/Room_<id>` with `Anchor_Laying`, `Anchor_Sitting`, `Furniture/Bed`, `Furniture/Chair`,
`Furniture/Nightstand` and `Light`, plus `FloorN/Door_<id>` (opens inwards with `OpenDoor`), `FloorN/Card_<id>` and
`FloorN/GuideLights/Guide_<id>` with `FloorGuideLight`.

#### Scenario: Door of a room
- **WHEN** a scene builder looks for `Floor1/Door_1A` next to `Floor1/Room_1A`
- **THEN** it finds the closed door, which turns into the room when opened

### Requirement: Stable lobby and player names
Scene builders SHALL find `Lobby/Furniture/ReceptionDesk`, `Lobby/StaffStation` with `Anchor_BadgeScan`,
`Anchor_TabletDock`, `Anchor_Clipboard` and `Anchor_EndScreen`, the start place `Lobby/XROriginStart`, the teleport
floors `Teleport/TeleportArea_*` and `Characters/Patient_<id>` for the rooms with a case (1A, 2A, 3A).

#### Scenario: Prototype1 builds on the ward
- **WHEN** Jalil runs **ProCommVR > Setup > 12. Build Prototype 1** with `liam_u_afdeling.unity` present
- **THEN** the builder finds `Hospital`, `Floor1/Room_1A`, `Floor1/Door_1A`, `Characters/Patient_1A` and the teleport
  areas without errors

#### Scenario: Debrief finds the briefing room
- **WHEN** the debrief setup looks for the briefing room
- **THEN** it finds an object `BriefingRoom` with `Furniture/Table` and a `Whiteboard`

### Requirement: Closed lift and stairs
The lifts (`Lobby/Lift/Lift_1`, `Lift_2`) and the stairwell door (`Core/Door_Stairwell`) SHALL be closed, have a
collider and a `LockedDoor` component with the reason, so the player cannot leave the floor.

#### Scenario: Player walks into the lift
- **WHEN** the player walks against a lift door
- **THEN** the collider stops the player and the lift does not open

### Requirement: Built by a menu command
The ward SHALL be rebuilt from code with **ProCommVR > Hospital > Build U-Afdeling**, with all sizes in
`UWardLayout.cs`. Building the U-ward SHALL NOT change `liam_test_scene.unity` or `PatientRoom.prefab`, which Jalil's
`ShiftHospital` still uses.

#### Scenario: Rebuild keeps the test scene
- **WHEN** Liam rebuilds the U-ward
- **THEN** `liam_test_scene.unity` and **ProCommVR > Hospital > Build** keep working as before

#### Scenario: Scene checks
- **WHEN** the EditMode tests `ProCommVR.Editor.Tests.UWardSceneTests` run on the saved scene
- **THEN** they pass: doors in their openings and opening inwards, furniture turned the right way, staff at least
  0.8 m from the walls and the toilets unchanged from the reference

### Requirement: Places for Scenario 2
The ward SHALL contain the places, props and characters for Scenario 2 (the angry daughter) under
`Hospital/Scenarios/Scenario2_AngryDaughter`: empty anchors with `ScenarioAnchor` under `Anchors/` and the visible
actors under `Actors/` (the daughter, a corridor blocker, a countdown panel and an inactive gurney with the porter).
The game logic of the scenario SHALL stay with Jalil.

#### Scenario: Anchors for the daughter
- **WHEN** a scene builder looks for `Scenarios/Scenario2_AngryDaughter/Anchors/Anchor_Daughter_Corridor`
- **THEN** the anchor exists in the right arm near room 3C, facing the door of 3C
