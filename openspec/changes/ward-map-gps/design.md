# Design

## Context

- `WardMapAndAmbienceSetup.AddMap` (Jalil) puts `Art/Map/UWardFloorPlan.png` (2296 x 1598 px, 42 x 28 m, about 50 px
  per metre) on the corridor face of the medication room wall (plan y 19.6, centre x 15.0, 1.68 m high, 1.5 m wide),
  with orange `SpriteRenderer` dots and TMP labels (You are here, Room 1A: patient, Reception, Doctor) and a "TASK 1" note
  that `AiShift` shows while the task runs. All static.
- `UWardLayout` (Liam, editor assembly) has the plan: `Width` 42, `Depth` 28, room rectangles (`PatientRoomSpec.Rect`,
  ids like `1A`), corridors (`CorridorLeft`, `CorridorBottom`, `CorridorRight`), core rooms and doors, and
  `ToUnity(x, y[, height])`. Runtime code cannot use it: the builder must bake what the runtime needs (plan rectangles,
  labels, the world-to-plan mapping) into serialized data.
- `TalkStatusHud` (Jalil): a world-space canvas that follows the camera, 1.1 m ahead, 18 degrees above the centre,
  190 x 52 canvas units, overlay materials of the emotion HUD (`EmotionHudSetup.ImageMaterialPath`, `TextMaterialPath`:
  shader `ProCommVR/UI Overlay`, draws on top), colours: background (0.08, 0.09, 0.11, 0.72), listen green
  (0.37, 0.85, 0.5), wait grey (0.75, 0.77, 0.8), speak blue (0.4, 0.65, 1), off red (0.98, 0.42, 0.36); the orange
  accent is `WardMapAndAmbienceSetup.Orange` (1, 0.5, 0.05). Visible only while talking.
- Stages: `AiShift.ShiftStage { Lobby, Running, Report, Finished }`, `PrototypeFlow.Stage { Briefing, Talking, ToDoctor,
  Debrief, Finished }`. `PovController` knows whether the patient view is on. `ScreenFade` and `EndingCard` black out.
- Places in plan coordinates (from `Prototype1SceneBuilder` and the current map): room 1A (3.0, 9.7) and its door
  (6.0, 11.23), reception (21.0, 16.8), doctor (29.3, 16.2) in the briefing room, map (15.0, 20.3).

## Goals / Non-Goals

**Goals:** a readable wall map in the HUD style; live player and target dots; a small GPS that helps to walk to the
target without covering the patient.

**Non-Goals:** voice directions, a full navigation mesh, a map of other floors, a map in the patient view, changes to
`ShiftHospital`.

## Decisions

1. **Wall map from data, as geometry.** The builder draws the plan with quads (rooms, corridors, core rooms; walls as
   thin dark lines) on a dark panel, room numbers as TMP text (large enough: capital height at least 25 mm at 1.5 m
   distance), a title "WARD MAP" and a legend (orange: you are here; green: your target; light: patient rooms; grey:
   corridors). Crisp in VR, no texture, follows `UWardLayout` if Liam changes the ward. About 1.6 x 1.1 m at the same
   wall position. Alternative: regenerate the PNG; rejected: text in a texture blurs in VR.
2. **Runtime component `WardMap`** (`Assets/_Project/Scripts/Navigation/`, namespace `ProCommVR.Navigation`) on the
   map: serialized plan size and the world-to-plan mapping (origin and two axes, baked from `UWardLayout.ToUnity` by
   the builder), the player dot, the target dot and label. `LateUpdate`: the player dot goes to the camera position
   (projected), smoothed with `Vector3.SmoothDamp`; the target dot moves when the target changes. No `new`, LINQ,
   string formatting or `GetComponent` per frame; the label text only changes with the target.
3. **Targets are data:** `WardTarget` entries (id, label, plan point) in a `WardNavigationData` ScriptableObject
   (`Assets/_Project/Settings/Navigation/WardNavigation.asset`) made by the setup: `reception`, `room_1A`, `doctor`.
   `WardNavigation` (runtime, one per scene) picks the current target: `AiShift` Lobby -> reception; Running and
   `PrototypeFlow` Briefing or Talking -> the room of the current task (`AiShiftTask.Room`, mapped to `room_<Room>`);
   ToDoctor or Debrief -> doctor; Report or Finished -> reception. It raises `TargetChanged` only on a change.
4. **Route:** a small graph of route points along the corridor centre lines (baked by the builder from the corridor
   rectangles: lobby, junctions, door fronts of 1A, the briefing room doors, reception) and Dijkstra over at most about
   30 nodes, recomputed only when the target changes or the player's nearest node changes (no per-frame search). The
   route is the list of points from the player's projected position to the target.
5. **GPS minimap** (`GpsMinimap`, a world-space canvas that follows the head like `TalkStatusHud`): 1.1 m ahead, about
   9 degrees above the centre so it sits right under the status line without overlapping it (check both rects at the
   same time in the test), about 150 x 110 canvas units (roughly 9 x 7 degrees), dark rounded panel, a `RectMask2D`
   window on a content rect with the plan quads (same data as the wall map, simplified), heading-up (the content
   rotates with the head yaw, the player's arrow points up), about 16 m across. The route is a few thin UI images
   (segments); when the target is outside the window, an orange arrow on the edge points to it. Uses the overlay
   materials so walls do not hide it; check that the overlay shader supports `RectMask2D` clipping (`_ClipRect`); if
   not, clip in code by hiding segments and room quads outside the window. Visible in the nurse view whenever the shift
   has a target and the player is not in the patient view, not fading, not on the ending card and not in the debrief;
   it fades to 40% alpha while the patient speaks, so it is not in the way of the conversation.
6. **Setup:** `WardMapAndAmbienceSetup.AddMap` makes the new map (same call site in `Prototype1SceneBuilder`), a new
   `WardNavigationSetup.AddToScene(prototype, shift, flow, pov, camera, ...)` adds `WardNavigation` and `GpsMinimap`.
   The "TASK 1" note stays as the label of the target.

## Risks / Trade-offs

- [The minimap covers the patient's face] -> it sits above the centre, under the status line; alpha 40% while the patient
  speaks; screenshot in the test.
- [Plan-to-world mapping is wrong by a mirror] -> the test moves the player to two known places (lobby desk and room 1A)
  and checks the dot lands within 0.5 m (in plan units) of their plan points.
- [GC allocations from TMP or UI rebuilds] -> texts only change with the target; positions change with
  `anchoredPosition`/`localPosition` only; the test measures allocated bytes over 120 frames.
