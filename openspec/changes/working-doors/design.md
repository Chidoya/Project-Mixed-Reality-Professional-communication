# Design

## Context

- Liam's doors (`UWardBuilder.Rooms.PlaceDoor`): a holder named `Door_<id>` (patient rooms under `Hospital/Floor1`,
  core doors under `Hospital/Core`, e.g. `Core/Door_Briefing_Hall`, `Core/Door_Briefing_Corridor`) rotated so its z
  points into the room, a child `Fit` scaled to the opening (width x 2.1 m x wall thickness) and the model
  `Assets/ThirdParty/Sketchfab/HospitalDoor_anasrar/source/untitled.fbx` (one mesh: frame and leaf, hinge at its
  origin, no collider). Locked doors (stairs, lift) have a collider and Liam's `LockedDoor`. `UWardSceneTests` checks
  that doors sit in their opening and swing into their room with the same rotation as Jalil's `OpenDoor`.
- `Prototype1SceneBuilder.OpenDoor` rotates the whole holder 90 degrees around the hinge (bounds centre minus half the
  width along the room's right) so room 1A is open. Door 1A is at plan (6.0, 11.23).
- `UWardLayout.CoreDoors`: `Door_Stairwell` (locked), `Door_RestRoom`, `Door_MedicationRoom`, `Door_Toilet_Men`,
  `Door_Toilet_Women`, `Door_FamilyRoom_Hall`, `Door_FamilyRoom_Corridor`, `Door_Briefing_Hall`,
  `Door_Briefing_Corridor`. The hall (lobby) and the corridors are joined by open passages.
- `LiftButton` (Jalil): `XRSimpleInteractable` + `selectEntered`; the shift tests press it with a simulated controller.
- The rig moves with a `CharacterController` (continuous move) and teleports; `PrototypeFlow` teleports the player to
  the patient and to the doctor, so doors never block the flow itself.

## Goals / Non-Goals

**Goals:** working doors on the path, safe for the player, reusable, testable.

**Non-Goals:** doors that open by walking into them, NPCs using doors, locked-door puzzles, sliding doors, real door
sound recordings, doors in `ShiftHospital` (possible later with the same setup).

## Decisions

1. **Split model in Blender** (`Tools/Blender/door_split.py <source fbx> <output dir>`): import a copy of Liam's door,
   separate the leaf from the frame (by loose parts, then by position: the leaf is the large flat part inside the frame
   opening), keep the hinge position, export `Assets/_Project/Art/Generated/Doors/HospitalDoor_Split.fbx` with objects
   `Frame` and `Leaf` (leaf pivot on the hinge axis). If the leaf cannot be separated cleanly, skip and use decision 5.
2. **`SwingDoor`** (`Assets/_Project/Scripts/Navigation/`, namespace `ProCommVR.Navigation`) on the door holder:
   states Closed, Opening, Open, Closing; `Open()`, `Close()`, `Toggle()`; the leaf (or the whole model) turns around the
   hinge to `_openAngle` (90 degrees into the room) in `_openSeconds` (about 1.2 s, ease in and out); auto close after
   `_autoCloseSeconds` (about 6 s) unless the doorway is occupied (`Physics.OverlapBoxNonAlloc` with a cached buffer,
   looks for the player's `CharacterController`); a `BoxCollider` over the opening is enabled only while the door is
   closed or nearly closed (angle below about 12 degrees), so an open door never blocks and a closed one always does;
   events `Opened`, `Closed`; one `AudioSource` (spatial blend 1, min distance 1 m, max distance 12 m, logarithmic) plays
   the open or the close clip.
3. **`DoorButton`** (`XRSimpleInteractable` + `BoxCollider`, like `LiftButton`): a small panel 1.1 m high, 0.25 m beside
   the frame on the handle side, on both faces of the wall; pressing calls `Toggle()`; colour feedback on hover and
   press; a short label "Door" (TMP, English).
4. **Data:** `WardDoorList` ScriptableObject (`Assets/_Project/Settings/Navigation/WardDoors.asset`) with one entry per
   door: path under `Hospital` (e.g. `Floor1/Door_1A`), open angle, auto-close seconds, buttons on both sides (bool),
   starts open (bool). First list: `Floor1/Door_1A`, `Core/Door_Briefing_Hall`, `Core/Door_Briefing_Corridor`; the
   apply checks the walking route from the lobby to these doors and adds any other door it crosses. Setup
   `WardDoorSetup.MakeWorking(Transform hospital, WardDoorList list)` (editor) does the split model swap, components,
   colliders, buttons and sound for each entry; `Prototype1SceneBuilder` calls it instead of `OpenDoor` for 1A.
5. **Fallback without the split model:** the whole holder turns around the same hinge, as `OpenDoor` does now.
6. **Sounds:** `Tools/Audio/make_door_sounds.py` (Python standard library only: `wave`, `math`, `random`) writes
   `Assets/_Project/Audio/Placeholder/Door_Open.wav` (soft latch click plus a short air swish, about 1 s) and
   `Door_Close.wav` (swish plus a damped thud and click), 22,050 Hz mono, peak about -6 dBFS. Generated, so no copyright.

## Risks / Trade-offs

- [A door closes on the player] -> the doorway check before closing; while occupied the timer restarts.
- [The leaf swing hits furniture in room 1A] -> the door swings like Liam's tests require (into the room, clear swing
  checked by `DoorSwingIsClear`); the test checks the open leaf does not intersect furniture.
- [Changing door 1A from open to closed affects the Prototype1 tests or the light in the corridor] -> `RunPrototype1`
  teleports; run it and the Joy test again.
- [The teleport ray goes through a closed door] -> the closed collider blocks the teleport ray too.
