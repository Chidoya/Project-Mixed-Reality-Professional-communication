# Later (ideas, not built)

Ideas from the overnight run of 2026-11-23 (feature/jalil/learnable-conversation). Deliberately not built, to keep the
scope tight.

## Gameplay
- **Walking with the patient** (out of bed, to the window, the corridor) as a later step of the scenario. Now every
  walking suggestion is ignored on purpose (`drop_if_any`).
- **Talking to people in the corridor** (other patients, visitors, colleagues) between tasks.
- **More tasks and rooms in the shift**: `AiShift` already has a task list (data). The flow only plays the first task. It
  needs a patient, a room and a conversation spot per task.
- **A critical error with consequences instead of an ending**: keep talking, and the trust collapses in the next shift
  (Jalil's earlier idea, see ARCHITECTURE 20).
- **Best attempt instead of last attempt** in the shift report and the total score.
- **Guide hints that light up** for the patient's current state (now the nurse decides which hint applies, by looking in
  the patient view; that was the request).

## Content
- Translate Liam's debrief panel and its feedback texts (`AiDebriefPanel`, the rubric `feedback`, `critical_feedback`,
  `summary_fallback`) to English, so all in-game text is English.
- Case and guide texts for Liam's other scenarios (the `case` and `guide` sections are optional).
- A real model of a computer on the reception desk instead of the grey box.

## AI
- The 4B model still labels "antibiotics through the drip" as jargon now and then (see OVERNIGHT_REPORT). Options: an
  optional `drop_if_any` for words that are never jargon, or a bigger model.
- A rude first sentence is sometimes labelled dismissive instead of unsafe (it still costs a lot).

## The downloaded hospital (assets update, 2026-12-08)

`hospital/source/hospital.glb` (a download in the project root, not in Git) is **not used** in the overnight run of
2026-12-08 (change `merge-liam-rebuild-ward`, `ARCHITECTURE.md` 30.1). Prototype1 stays in Liam's U-ward until the team
decides otherwise.
- **What it is:** a SimLab (SketchUp) export, 6,498,554 triangles, 10,604 meshes, 22,539 nodes, 181 materials, 59
  embedded textures (several around 4K), units in inches (scale 0.0254). One floor of about 43 x 29 m with another plan
  than the U-ward: two parallel corridors, rows of single rooms, offices with server racks, a canteen. For comparison: the
  whole U-ward is 82,572 triangles. Renders: `docs/Screenshots/assets_update/hospital_glb_a.png` and `hospital_glb_b.png`.
- **Why not now:** the Quest 3 budget for a scene is a few hundred thousand triangles, so it needs more than 95%
  reduction, new collision and new materials, and every gameplay anchor would move (`UWardLayout` plan coordinates in
  Liam's builders, the Prototype1 places, teleport areas, the map, room cards, Liam's room 1A props for the patient view,
  bedside actions and day clues, the debrief room). That is a new level in Liam's builder, not a polish of Prototype1.
- **Option A: the U-ward gets the look of the new building.** Liam's `UWardBuilder` keeps its plan and every anchor; only
  materials, wall and ceiling finish, doors and props move toward the new building. Low risk for Prototype1.
- **Option B: the building is only a source of props.** Single objects (beds, chairs, carts, monitors, signs) are cut out
  in Blender, reduced to a few thousand triangles each, get small textures (1K or 2K, ASTC on Android) and are placed by a
  builder. The building itself is never imported.
- **Before any use:** the download came without a license file. Find the source page and check the license (and add it
  to `CREDITS.md`).

## Assets update (2026-12-08): ideas from the overnight run

Characters
- A male variant of the new surgical nurse; more lobby staff from the catalog, picked at random per playthrough (needs
  runtime swapping, now everything is build time).
- Use the generated variations (`Gen_*`) for visitors and other patients (a builder or shift task picks them).
- A real bald head for the older man; a sleeve hem for the short sleeves; more vertices around the nurse's lips for a
  clearer smile; one Blender check image per variation instead of one 4 MB sheet.
- Correct the 11 mm foot offset of the player avatar (only with a rebuild of every scene that holds the rig).

Joy plants
- Use the clusters in `Scenario01_PatientRoom`, `ShiftHospital` and `PatientViewTest` too; a brighter tint to match
  Liam's pastel style; a small ground cover that spreads with Joy; sway per piece instead of per cluster.

Map and GPS
- A small sound or haptic cue when the target changes; GPS on/off on the Dev page; a pulse on the "You are here" dot;
  the map and GPS in `ShiftHospital` (needs its own layout data).

Doors
- `WardDoorSetup` in `ShiftHospital` (and fix the hinge side of its `OpenDoor`); a simple door frame model; a haptic
  pulse on the button; a door icon on the button; NPCs that open doors.

Tests and tools
- A smoke test for the six teleport areas of Prototype1.
- Liam's `AiServerLauncher` could remember every server it started, so none is left running after Unity quits.
- Git LFS (team decision): tonight's screenshots and generated models add about 20 MB without LFS.
