# Tasks

## 1. Data and runtime

- [x] 1.1 `WardNavigationData` (targets, plan rects, route graph, world-to-plan mapping), `WardNavigation` (current
  target from `AiShift` and `PrototypeFlow`, `TargetChanged`), `WardMap` (live dots), `GpsMinimap`; compile check

## 2. Builders

- [x] 2.1 `WardMapAndAmbienceSetup.AddMap`: the restyled wall map from `UWardLayout` with room numbers and a legend,
  `WardMap` on it; `WardNavigationSetup`: the data asset, `WardNavigation` and the minimap; called from
  `Prototype1SceneBuilder`; rebuild Prototype1

## 3. Tests

- [ ] 3.1 New smoke test `RunWardNavigation` (no AI server): in the lobby the target is reception and the minimap is
  visible; after choosing a mode and starting the shift the target is room 1A, the route ends at room 1A; moving the XR
  Origin to the lobby desk and into room 1A moves the wall dot to within 0.5 m (plan) of those points; the minimap is
  under the status line without overlapping it (when both show) and is hidden in the patient view (Y) and back after Y;
  target doctor in ToDoctor; zero GC allocations over 120 frames of walking; screenshots of the wall map and the
  minimap (`ward-map`, `ward-gps`). Test code written (`PlayModeSmokeTest.WardNavigation.cs`); not run: skipped on Jalil's request (2026-12-08), to test next time
- [ ] 3.2 `RunPrototype1` and `RunTalkStatusHud` still pass. Map check in `RunPrototype1` updated; not run: skipped on Jalil's request (2026-12-08), to test next time

## 4. Wrap up

- [x] 4.1 `ARCHITECTURE.md` section 23.5 (done as 30.5, 23 is Liam's) (Dutch) and the map part of section 20 updated
- [x] 4.2 Update `HANDOFF.md`; final compile check; commit (`feat: live ward map and GPS minimap in Prototype1`); not
  tested on the Quest 3 (readability of the minimap in the headset is still to check)
