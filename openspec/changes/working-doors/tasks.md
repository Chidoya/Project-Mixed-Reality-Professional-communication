# Tasks

## 1. Assets

- [ ] 1.1 `Tools/Blender/door_split.py`: frame and leaf from a copy of Liam's door model into
  `Assets/_Project/Art/Generated/Doors/HospitalDoor_Split.fbx`; render a check image; README entry (or note the
  fallback if the leaf cannot be separated)
- [ ] 1.2 `Tools/Audio/make_door_sounds.py` and the two WAV files; import settings (mono, compressed, 3D in the source)

## 2. Runtime and setup

- [ ] 2.1 `SwingDoor` and `DoorButton` in `Assets/_Project/Scripts/Navigation/`; compile check
- [ ] 2.2 `WardDoorList` data and `WardDoorSetup.MakeWorking`; `Prototype1SceneBuilder` uses it for the doors on the
  path (check the route from the lobby to room 1A and the briefing room for other doors); rebuild Prototype1

## 3. Tests

- [ ] 3.1 New smoke test `RunWardDoors` (no AI server): for each working door: closed at the start, collider on; a
  simulated controller points the laser at the button and pulls the trigger; the door opens fully within 1.5 s, the open
  sound plays in 3D, the collider is off; the player's `CharacterController` moves through the doorway; after the delay
  the door closes, the close sound plays, the collider is on and the player cannot pass; a second press closes early;
  with the player in the doorway it stays open; screenshot `door-open`
- [ ] 3.2 `RunPrototype1` and `RunWardNavigation` still pass

## 4. Wrap up

- [ ] 4.1 `ARCHITECTURE.md` section 23.6 (Dutch)
- [ ] 4.2 Update `HANDOFF.md`; final compile check; commit (`feat: working doors with buttons on the Prototype1 path`);
  not tested on the Quest 3
