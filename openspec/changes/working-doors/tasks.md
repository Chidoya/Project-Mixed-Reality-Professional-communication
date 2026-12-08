# Tasks

## 1. Assets

- [x] 1.1 `Tools/Blender/door_split.py`: frame and leaf from a copy of Liam's door model into
  `Assets/_Project/Art/Generated/Doors/HospitalDoor_Split.fbx`; render a check image; README entry (or note the
  fallback if the leaf cannot be separated)
  (2026-12-08: `RESULT no-split`, Liam's model has no frame, it is one leaf; no FBX, the whole model swings (fallback,
  design decision 5). Check image `docs/Screenshots/assets_update/door_split_blender_check.jpg`; the split path was
  tried on a synthetic door with a frame.)
- [x] 1.2 `Tools/Audio/make_door_sounds.py` and the two WAV files; import settings (mono, compressed, 3D in the source)
  (ADPCM, decompress on load, set by `WardDoorSetup.EnsureSounds`; spatial blend 1 on the door's audio source)

## 2. Runtime and setup

- [x] 2.1 `SwingDoor` and `DoorButton` in `Assets/_Project/Scripts/Navigation/`; compile check
- [x] 2.2 `WardDoorList` data and `WardDoorSetup.MakeWorking`; `Prototype1SceneBuilder` uses it for the doors on the
  path (check the route from the lobby to room 1A and the briefing room for other doors); rebuild Prototype1
  (route check in the builder: only `Door_1A` and `Door_Briefing_Hall` are crossed, no door added)

## 3. Tests

- [ ] 3.1 New smoke test `RunWardDoors` (no AI server): for each working door: closed at the start, collider on; a
  simulated controller points the laser at the button and pulls the trigger; the door opens fully within 1.5 s, the open
  sound plays in 3D, the collider is off; the player's `CharacterController` moves through the doorway; after the delay
  the door closes, the close sound plays, the collider is on and the player cannot pass; a second press closes early;
  with the player in the doorway it stays open; screenshot `door-open`
  (test code written in `Editor/Testing/PlayModeSmokeTest.WardDoors.cs`, compiles; not run: skipped on Jalil's request
  (2026-12-08), to test next time)
- [ ] 3.2 `RunPrototype1` and `RunWardNavigation` still pass
  (not run: skipped on Jalil's request (2026-12-08), to test next time)

## 4. Wrap up

- [x] 4.1 `ARCHITECTURE.md` section 23.6 (Dutch) (written as 30.6: 23 to 29 are Liam's)
- [x] 4.2 Update `HANDOFF.md`; final compile check; commit (`feat: working doors with buttons on the Prototype1 path`);
  not tested on the Quest 3
