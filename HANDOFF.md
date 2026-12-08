# HANDOFF: assets update, overnight run 2026-12-08

Hand-over between the apply subagents of Jalil's overnight task ("update the assets and polish Prototype1"). Every
subagent reads this file, `CLAUDE.md`, `ARCHITECTURE.md` and its own change folder in `openspec/changes/<change>/`
(proposal, design, tasks, specs). At the end of its apply it adds its own section under "Apply log" and updates
"Current state". The main session writes `OVERNIGHT_REPORT.md`, `LATER.md` and pushes at the very end.

## Order of the changes

| # | Change | Effort | What |
| --- | --- | --- | --- |
| 1 | `merge-liam-rebuild-ward` | xhigh | merge `origin/Liam`, rebuild the U-ward and Prototype1, verify, hospital decision |
| 2 | `character-variations` | xhigh | new surgical nurse (Blender), variation data, player avatar, staff, Mr. X |
| 2b | `blender-variation-assets` | high | Blender shape variations of Liam's characters, clipping helper, test |
| 3 | `joy-new-plants` | high | grass kit plants for Joy in room 1A |
| 4 | `ward-map-gps` | high | restyled live wall map and GPS minimap |
| 5 | `working-doors` | high | doors with buttons, sounds and collision on the path |
| 6 | `prototype1-asset-tests` | high | clipping and lying checks for Patient X, combined test, full regression run |

## Rules (from Jalil's task, binding)

- **Git:** work directly on `jalil` (only for this task). Never push: the main session pushes once at the end. Never
  push to or merge into `main`, never push to `Liam` (only `merge-liam-rebuild-ward` merges FROM `origin/Liam`). No force
  push, no rebase, no amend, no reset of commits, no branch deletion. If something committed must go, use `git revert`.
- **Stage explicit paths only**, never `git add -A` or `git add .`. Never commit: the downloads in the project root
  (`hospital/`, `nurse-surgical-rigged/`, `birch-tree-nature-scene-game-ready-pbr-2k/`, `nurse-of-horror/`, `*.zip`),
  `Assets/_Recovery/`, `build*.log` and other logs, `Assets/XR/Settings/OpenXR Editor Settings.asset`. Do not pop
  `stash@{0}`.
- **One commit per change at least** (more is fine), conventional English messages. Before every commit: a batchmode
  compile check without `error CS` and the relevant tests.
- **Three serious attempts:** if a change still fails after three serious attempts, revert that change's work (not
  committed yet: restore its files; committed: `git revert`), write why in this file under the change, and stop; the main
  session goes on with the next change.
- **Liam's files are read-only:** `Assets/Hospital/**`, `Assets/Character/**`, `Assets/Scenes/liam_*.unity`,
  `Assets/ThirdParty/**`, `Tools/AiServer/**`. Use prefab variants, new materials or new files in `Assets/_Project/`.
  Running Liam's own builders is allowed (change 1). A bug in Liam's code is reported here, not fixed.
- **Scenes only through builders** (`Prototype1SceneBuilder` and friends). Never hand-edit or save a scene outside a
  builder: hand edits are lost on the next rebuild.
- **Content:** no real patient data. All in-game text in English. `ARCHITECTURE.md` sections in Dutch, like the rest of
  that file. No em dashes in any text (use commas, colons or periods).
- **Scope:** only what the change says. Ideas go to "Ideas for LATER.md" in your section. The horror nurse
  (`nurse-of-horror/`) is not part of this task.
- Do not change `CLAUDE.md` (write proposals in your section) and do not touch Notion.
- OpenSpec: mark finished tasks `[x]` in the change's `tasks.md`; do not archive the changes (Jalil tests and archives,
  like his other changes). Validate with `& "$env:APPDATA\npm\openspec.cmd" validate <change> --strict`.

## Environment

- Project: `C:\Users\Reavu\Documents\Projects\Project-Mixed-Reality-Professional-communication` (Windows 11, PowerShell
  5.1). `git` only works in WSL:
  `wsl -e bash -lc "cd /mnt/c/Users/Reavu/Documents/Projects/Project-Mixed-Reality-Professional-communication && git status"`.
  For anything with quotes, write a `.sh` file in the scratchpad and run `wsl -e bash /mnt/c/<path>/script.sh`.
- Scratchpad (temporary files, not in Git): `C:\Users\Reavu\AppData\Local\Temp\claude\s\837176234520\scratchpad`.
- Unity 6000.3.9f1: `C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe`. Only one Unity at a time on this
  project. The helper `C:\Users\Reavu\AppData\Local\Temp\claude\s\837176234520\scratchpad\run-unity.ps1` starts it,
  waits, and prints the exit code, every `error CS` line and the end of the log:
  - compile check (about 1 min): `& <helper> -Compile -Log build.log`
  - builder: `& <helper> -Method ProCommVR.Editor.Prototype1SceneBuilder.BuildScene -Quit -Log build_p1.log`
  - smoke test (quits by itself, exit 0 = passed, no `-Quit`):
    `& <helper> -Method ProCommVR.Editor.Testing.PlayModeSmokeTest.RunPrototype1 -Log smoke_p1.log`; add
    `-Screenshots <dir>` to save screenshots (runs with graphics)
  - EditMode tests: `& <helper> -EditModeTests -Log editmode.log` (results in `editmode.xml`)
  Use a long PowerShell timeout (smoke tests with the AI server can take 10 to 20 min) or `run_in_background`.
- Blender 4.5.17 LTS portable (installed 2026-12-08 at user level, no admin):
  `C:\Users\Reavu\AppData\Local\Programs\Blender\blender-4.5.17-windows-x64\blender.exe`
  (`--background --factory-startup --python <script> -- <args>`). FBX and glTF import and export work.
- Python 3 on Windows: `python` (use `-I`). OpenSpec CLI 2.3.0: `& "$env:APPDATA\npm\openspec.cmd"`.
- AI server: `Tools/AiServer/.venv` exists; Ollama runs at `127.0.0.1:11434` with `qwen3.5:4b`; `RunPrototype1` starts
  the server through Liam's `AiServerLauncher`. GPU: RTX 4070 Ti SUPER.
- Downloads in the project root (untracked, no license files): `hospital/source/hospital.glb`,
  `nurse-surgical-rigged/source/Nurse_Woman_FBX.fbx` + `textures/`,
  `birch-tree-nature-scene-game-ready-pbr-2k/source/SM_Scattter.fbx` + `textures/`, `nurse-of-horror/` (out of scope).
  Measurements of each are in the design of the change that uses it.

## State at the start (main session)

- `jalil` = 6974a3c (= `origin/jalil`). Local backup branch `backup/jalil-before-assets` = 6974a3c (not pushed).
- `stash@{0}`: four editor-serialized files (three identical to `origin/Liam`, one TMP atlas) and `.vsconfig`.
- `origin/Liam` = 64fe322; `jalil` is its ancestor, so the merge has no conflicts in content.
- Baseline compile check of `jalil` before the merge: exit 0, no `error CS` (1.1 min).
- The seven proposals are committed on `jalil` and valid (`openspec validate --strict`).

## Current state

(Updated by every apply.)

- Last finished change: `working-doors` (b507254 and its docs commit; before it `ward-map-gps` 6d363b3,
  `joy-new-plants` 0ba183d, `blender-variation-assets`, `character-variations` and `merge-liam-rebuild-ward`: commits
  7a034fc, aa44eb5, d76229d and their docs commits). Not pushed.
- For `prototype1-asset-tests` (from `working-doors`): the door of room 1A is now **closed at the start** of Prototype1
  (a `SwingDoor` with a blocker collider); so are both briefing room doors. `PrototypeFlow` teleports the player, so the
  flow is not blocked, but a test that walks or raycasts from the corridor into 1A must open the door first
  (`SwingDoor.Open()`, or `SetOpenImmediate(1f)`, or press the `DoorButton`). The open leaf now swings around the side
  away from the handle (+x of the holder, plan y 10.58 for 1A), not around -x as the old `OpenDoor` did. Joy plants are on
  the same spots (the builder opens the door while placing the effects). `RunJoyPlants` checks "no plant in front of the
  door" against the door's renderer center, which is now the closed leaf in the doorway (not run). New untested test
  `RunWardDoors` (case `ward-doors`, screenshots from index 60).
- For `working-doors` (from `ward-map-gps`): the wall map now hangs as a world-space UI canvas (no colliders) at plan
  x 14.2..15.8, y 19.6 (corridor face of the medication room wall, 1.07 to 2.17 m high): keep doors and buttons off that
  wall stretch. The route graph (`Settings/Navigation/WardNavigation.asset`, rebuilt by every Prototype1 build from
  `UWardLayout`) has a node 0.8 m behind and 1.2 m in front of every door that is not locked, and draws every door of
  `UWardLayout.Doors()` as an opening on the maps; a door that becomes locked or moves only needs a Prototype1 rebuild.
  The GPS (`GpsMinimap`) is a ZTest-always overlay canvas at the top of the view (13 degrees up, or right under the talk
  status line); door labels or prompts in the view should stay below about 9 degrees up so they do not sit under it.
  `RunPrototype1` now checks the map through `WardMap` (no SpriteRenderers any more).
- **Testing changed on Jalil's request (2026-12-08, during `joy-new-plants`):** no more Play mode smoke tests in this
  run (Jalil tests next time himself). Only the batchmode compile check before each commit, and the builder run when a
  builder changes. Leave test tasks unticked with the note "not run: skipped on Jalil's request (2026-12-08), to test
  next time" and list the tests that were not run in your section. Existing test code stays.
- For `ward-map-gps`: `Prototype1SceneBuilder.BuildEffects` now calls `JoyPlantsSetup.LoadClusters()` (it runs the plant
  setup when a prefab is missing) and logs `Joy plant n: ...` per cluster; nothing near the wall map or the corridors
  changed. Every Prototype1 rebuild gives a ~250k-line fileID diff of `Prototype1.unity` (as before). Batch runs
  re-serialize `Materials/Characters/Variations/*.mat` (float noise) and drop `_EMISSION` from
  `Materials/Player/AvatarWhite.mat`: restore those with `git checkout --` before a commit (as the TMP atlas).
- `jalil` contains `origin/Liam` (64fe322). The committed `liam_u_afdeling.unity` and `Prototype1.unity` are what the
  builders make today (only serialization noise differs); `ShiftHospital` was not rebuilt (`RunShiftLoop` passes).
- Test baseline after change 1 (batchmode, `-nographics`): compile check clean; EditMode 43/43; `RunShiftLoop`,
  `RunPrototype1` (real AI server), `RunPrototype1DevMode`, `RunTalkStatusHud`, `RunScenario1Patient`,
  `RunDebriefReflection`, `RunDebriefFeedback`, `RunMemoryReplay` all pass.
- AI model: Liam's merged `Tools/AiServer/config.json` asks for `qwen3.5:9b` (all three roles). It is now pulled in Ollama
  next to `qwen3.5:4b`. `RunPrototype1` takes about 3 min with it.
- Before `RunTalkStatusHud`: nothing may listen on port 8765 (a warm AI server makes it fail on *Speaking*). Liam's
  `AiServerLauncher` can leave a server running after a batchmode run (see the apply log).
- Every test run rewrites the TMP fallback atlas (`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF -
  Fallback.asset`): restore it with `git checkout --` before a commit, never commit it.
- `ARCHITECTURE.md`: this run's section is **30** (23 to 29 are Liam's, they came with the merge). 30.1 and 30.2 are
  done; the next changes use 30.3 to 30.7 where their tasks say 23.3 to 23.7.
- `character-variations` finished (see its apply log; commit hashes in the line below). Not pushed. Commits:
  a8de8f6 (feat: character variations and the new surgical nurse) and the docs commit with this HANDOFF update.
- After `character-variations`: `RunPatientPovPlus` (Liam) failed 2 face checks of the nurse (no face shape keys).
  **Fixed by `blender-variation-assets`**: it passes 61/61 again.
- `blender-variation-assets` finished: 70306c7 and its docs commit. Not pushed. New: 7 generated models and 8
  `Gen_*` variations (catalog only, no scene uses them), the nurse's face, `CharacterClipping`, `RunGeneratedCharacters`.
- Do not rerun `PlayerAvatarSetup` without rebuilding the scenes that hold the rig: it rewrites
  `XR Origin (ProCommVR).prefab` with a new avatar instance and orphans the scene overrides (`PatientViewTest` then
  fails `RunPatientPovPlus`).

### Notes from `blender-variation-assets` for `joy-new-plants` and `prototype1-asset-tests`

- **Clipping helper** (`Assets/_Project/Editor/Testing/CharacterClipping.cs`, namespace `ProCommVR.Editor.Testing`,
  editor only, works in Play and edit mode):
  - `ClipResult CharacterClipping.Check(GameObject character, IEnumerable<ClipObstacle> obstacles, float tolerance = 0.02f)`:
    bakes every enabled `SkinnedMeshRenderer` (and enabled `MeshFilter`+`MeshRenderer`, e.g. Mr. X's bandage) in the
    current pose, world space. `ClipResult`: `Passed`, `VerticesChecked`, `VerticesOver`, `WorstDepth`, `WorstObstacle`,
    `WorstPoint`, `PerObstacle[name] = (Count, Depth)`, `Summary()` (one line for the log).
  - Obstacles: `ClipObstacle.Floor(y)`; `ClipObstacle.Support(name, surfaceY, worldFootprintBounds, maxDepth)` or
    `Support(name, surfaceY, frameTransform, localFootprint, maxDepth)` (seat, mattress: a vertex over the footprint and
    lower than the surface by at most `maxDepth`); `ClipObstacle.Solid(name, worldBounds)` or
    `Solid(name, frameTransform, localBounds)`; `ClipObstacle.FromCollider(collider)`;
    `ClipObstacle.PartsAbove(furniture, heightY, name, cell = 0.04f)` (mesh parts above a height, e.g. backrest,
    headboard, footboard, each as its own box in the furniture's frame). Helpers: `CharacterClipping.WorldVertices(go)`,
    `LowestOver(go, footprint)`, `RendererBounds(go)`, `Release()` (frees the bake mesh at the end of a test).
  - Example in `PlayModeSmokeTest.GeneratedCharacters.cs` (Liam's `PatientRoom_Single`: seat 0.45 m with `maxDepth`
    0.06, mattress 0.50 m with 0.15, `PartsAbove` 3 cm above each). For Patient X in Prototype1: `Support("mattress",
    Anchor_Laying.y, bed bounds, 0.15f)` plus `PartsAbove(bed, mattress + 0.03f, "bed")`. A plant check could use
    `Solid(name, plantRenderer.bounds)` against the patient or the player avatar.
- Screenshot numbering: `RunGeneratedCharacters` uses 20 and up (names `generated_*`), `RunCharacterVariations` 01 to 05
  and 11 to 14.

### Notes from `character-variations` for `blender-variation-assets`

- **Variation asset format:** `ProCommVR.Characters.CharacterVariation` (ScriptableObject, menu *Create > ProCommVR >
  Characters > Character Variation*), assets in `Assets/_Project/Settings/Characters/Variations/<Id>.asset`. Fields:
  `Id`, `Notes`, `BasePrefab`, `Category` (Patient, Staff, Visitor), `AgeGroup`, `Gender`, `HeightScale` (0.9 to 1.1),
  `Weight` (0.85 to 1.2), `Colors` (slot string + colour; a slot is the material-name suffix after the last `_`),
  `HiddenParts` (child object names), `AllowedPoses` (flags Standing, Sitting, Lying), `AllowedInRoom1A`. The editor setup
  (`CharacterVariationsSetup.SetupVariations`, menu *ProCommVR > Setup > Character Variations*, batchmode
  `ProCommVR.Editor.CharacterVariationsSetup.Run`) creates or updates them from code and validates slots and parts
  against the base prefab: add new variations there (or as assets plus the catalog list).
- **Catalog:** `Assets/_Project/Settings/Characters/CharacterVariations.asset` (`CharacterVariationCatalog`: `Variations`,
  `Find(id)`, `AllowedInRoom1A()` = `MrX_51`, `MrX_51_Heavier`, `MrX_51_Taller`, `OfCategory()`).
- **Applier:** `CharacterVariationApplier.Apply(go, variation)` (static, edit and Play mode, never on a prefab asset):
  hides parts, recolours (edit mode: material assets via `CharacterVariationsSetup.VariationMaterial`, Play mode: cached
  copies), height = root scale, weight = `Hips` bone scale across the spine. `ApplyAroundPivot(go, v, pivot)` keeps a
  point in place (`FeetPivot`, `HipsPivot`, `LyingContactPivot`); `Restore(go)`. The record is the component
  `AppliedCharacterVariation` (`VariationId`, `Variation`, `BaseScale`, `WeightBone`, `HiddenObjects`). Builder helpers in
  `Assets/_Project/Editor/CharacterVariationEditorTools.cs`: `ApplyKeepingPoint` (measures on a probe copy sampled in the
  character's `CharacterPose` state), `SwapToVariation`, `SampledPoint`, `RecordModifications` (prefab overrides).
  A blend-shape based weight (design "later") would plug into `Reshape` in the applier.
- **Where Mr. X's variation is applied:** `Assets/_Project/Editor/Prototype1CharacterSetup.cs`, called by
  `Prototype1SceneBuilder.BuildScene` right after `LiamPrototype1Setup.AddToScene`. It sets task 1's
  `AiShiftTask.PatientVariation` (`_tasks[0]` of `AiShift`, default `MrX_51`) and applies it to the `AiNpc`'s character
  (Patient_1A, Liam's `PatientX_Scenario1`) with `ApplyKeepingPoint(..., LyingContactPivot)`. To try `MrX_51_Heavier` or
  `_Taller`, change `PatientVariationId` there and rebuild Prototype1. The lobby list is `LobbyStaff` in the same file.
- `RunCharacterVariations` (`Editor/Testing/PlayModeSmokeTest.CharacterVariations.cs`) already checks every catalog
  variation in Play mode and Patient X in the saved Prototype1 (contact point 0 to 30 mm above `Anchor_Laying`); a new
  variation is covered automatically. Screenshot numbering: 01 to 05 (Play mode), 11 to 14 (Prototype1, edit mode).

### Notes from the main session for `blender-variation-assets` (extra task: the nurse's face)

- `character-variations` broke Liam's `RunPatientPovPlus` (2 of 61 checks: "Joy: the nurse smiles", "Anger: ... stern",
  both "no face"): the patient's view of the nurse (`PerceivedNurse`, Liam) needs a `FaceController` with blend shapes,
  and the new surgical nurse has none. This is a regression of tonight's work, so fix it in this change, as an extra
  task 4 in your `tasks.md` (Blender work, it fits here; add it there and tick it):
  - In a Blender script in `Tools/Blender/`, add face shape keys to the generated nurse with Liam's names
    (`FaceController.ShapeNames`: `Blink`, `EyesWide`, `EyesNarrow`, `LookDown`, `BrowsAngry`, `BrowsSad`, `BrowsRaise`,
    `Smile`, `Frown`, `MouthOpen`, `MouthTight`, `Tears`, `EyesSqueeze`, `Grimace`) on the mesh that holds the face.
    Read Liam's `blender/scripts/07_gezicht.py` and `docs/gezichten.md` for how he builds them (read only). Shapes may be
    simple (vertex groups around the mouth corners, brows and eyelids found by position on the head); they must read as
    a smile and a stern face from about 1 m, and stay within the triangle budget (shape keys add no triangles).
  - Re-import, give the `NurseSurgical` prefab what Liam's `PatientPovSetup` / `PerceivedNurse` need (a `FaceController`
    with his `FacePresets`; check `PatientPovSetup.cs` line ~210 for how it finds the face), rebuild the scenes whose
    builders place the nurse, and run `RunPatientPovPlus` (must pass 61/61), `RunCharacterVariations`, `RunPlayerAvatar`.
  - If after three serious attempts the face still fails, do not revert the rest of this change: record it in your
    section; `prototype1-asset-tests` will then decide (for example Liam's nurse for the perceived nurse only).
- Small open point from `character-variations`: the player avatar's feet are 11 mm under its root (the lobby builder
  corrects it, `PlayerAvatarSetup` does not). Fix it if you touch `PlayerAvatarSetup` anyway, else leave it.

### Notes from the main session for `character-variations`

- Feasibility probe (2026-12-08, main session): Blender's bundled parser reads the skin of the surgical nurse.
  `from io_scene_fbx import parse_fbx; root, version = parse_fbx.parse(path)` gives FBX 7400 with 10 `Skin` deformers
  and 132 `Cluster` deformers; every cluster is connected (`OO` connection, cluster as parent of the model) to a `Model`
  of type `Null` named like Mixamo without prefix (`Neck`, `Head`, `Spine`, `Spine1`, `Spine2`, `LeftShoulder`,
  `LeftArm`, `RightShoulder`, `RightArm`, `LeftUpLeg`, `RightUpLeg`, and `Biped` as the root/hips cluster), with
  `Indexes` and `Weights` arrays (e.g. `Head`: 4,650 indexes). Skins: 52, 12, 1, 1, 36, 2, 2, 3, 8 and 15 clusters.
  Each skin connects to one `Geometry`; names in the parse come out empty (`b''`), so match geometry to Blender's
  meshes by the control point count. Blender's importer meshes: `Body008` 9,262 verts, `Bottoms002` 1,028,
  `Eyelashes002` 98, `Eyes002` 764, `Gloves002` 1,088, `Hair002` 4,202, `Hats002` 672, `Masks002` 461, `Shoes002` 1,040,
  `Tops002` 808. Blender vertex counts can differ from FBX control points when the importer splits by normals or UVs:
  compare and map through the import's vertex order if they differ. Probe script:
  `C:\Users\Reavu\AppData\Local\Temp\claude\s\837176234520\scratchpad\fbx_clusters_probe.py`.
- Liam's Patient X in Prototype1 is placed by his `LiamPrototype1Setup` (`SwapCharacter`, `LyingPoseFit`): change the
  look of Mr. X from Jalil's builder after that call, do not edit Liam's setup.
- In batchmode the left-hand clipboard is inactive: test lookups need `FindObjectsInactive.Include`.

## Apply log

Template for every apply:

```
### <change>
- Subagent: model <...>, effort <...> (as set by the main session; say so if it could not be set)
- Done:
- Decisions (and why):
- Files touched:
- Tests (command, result, duration):
- Not tested / open problems:
- Commits:
- Proposed CLAUDE.md changes:
- Ideas for LATER.md:
```

### merge-liam-rebuild-ward
- Subagent: model opus (Claude Opus 5.5, same as the main session), effort xhigh, both set by the main session.
- Done: all tasks (1.1 to 4.5). `origin/Liam` merged with `--no-ff` (7a034fc), no conflicts. Liam's U-ward builder,
  the shift check and `Prototype1SceneBuilder` ran; Prototype1 verified with the real AI server and Liam's tests;
  `hospital.glb` assessed and not used; `ARCHITECTURE.md` 30.1, `LATER.md` (hospital options A and B), roadmap item 10
  `bezig`, two renders in `docs/Screenshots/assets_update/`.
- Decisions (and why):
  1. The untracked `.vsconfig` was byte-identical to the one `origin/Liam` adds (and to the copy in `stash@{0}`), so it
     was moved to the scratchpad (`vsconfig_untracked_backup`) to let the merge add it. Nothing lost.
  2. No conflicts: no file was changed on both sides since 6974a3c. Nothing to list in `OVERNIGHT_REPORT.md`.
  3. U-ward rebuild (`UWardBuilder.RunBatch`, with graphics for Liam's screenshots): the scene, his two room prefabs and
     his `u_afdeling_*` screenshots in `docs/Screenshots/` only had noise (fileIDs, the wall clock hands at the build time,
     re-rendered PNGs). Committed versions kept, as the design says. Compared with a script that normalizes the local
     fileIDs and rounds numbers to 4 decimals (`scratchpad/unity_yaml_cmp.py`, `unity_yaml_docdiff.py`).
  4. `ShiftHospital` not rebuilt: `RunShiftLoop` passes on the committed scene.
  5. `Prototype1.unity` rebuilt: it only differs from Liam's committed rebuild (same builder code) by two random input
     action ids, so the committed scene stays and the tests run on exactly what is in Git (no 300k-line noise diff).
     `AvatarWhite.mat` gets `_EMISSION` back: Jalil's `ReputationAuraSetup` sets it on every build; Liam's d22e77f dropped
     it without a code change (editor re-serialization). Committed as the builder makes it.
  6. `ollama pull qwen3.5:9b` (6.6 GB, user level, reversible with `ollama rm`): Liam's merged `config.json` asks for it
     and only `qwen3.5:4b` was installed, so every AI turn would fail with "model not installed". Liam's files unchanged.
  7. Two fixes in Jalil's `PlayModeSmokeTest.Prototype1.cs` (the proposal allows fixes in Jalil's code when the merge
     breaks a test; game code untouched): the name entry lookup includes inactive objects and the name is typed with the
     clipboard on the desk; the Patient page check shows the hidden clipboard for a frame. Details in
     `ARCHITECTURE.md` 30.1 and in commit d76229d. `RunPrototype1` needed three runs (one per failure found).
  8. Stopped a leftover AI server (pid 31148, `server.py`) that Liam's `AiServerLauncher` started during the EditMode
     tests and never stopped; it made the first `RunTalkStatusHud` fail on *Speaking*. Rerun passed.
  9. `ARCHITECTURE.md` section numbered 30 instead of 23 (23 to 29 are Liam's).
- Files touched: `Assets/_Project/Materials/Player/AvatarWhite.mat`,
  `Assets/_Project/Editor/Testing/PlayModeSmokeTest.Prototype1.cs`, `ARCHITECTURE.md`, `LATER.md`,
  `openspec/ROADMAP.md`, `openspec/changes/merge-liam-rebuild-ward/tasks.md`, `HANDOFF.md`,
  `docs/Screenshots/assets_update/hospital_glb_a.png`, `hospital_glb_b.png` (plus the merge itself).
- Tests (command, result, duration), all batchmode with the `run-unity.ps1` helper:
  - `-Compile` after the merge, after each test fix and before the commits: exit 0, no `error CS` (0.2 to 0.4 min).
  - `-EditModeTests`: 43/43 passed (Liam's NurseName, PatientDay, BedsideTurn, InnerVoiceWorry and Debrief tests included).
  - `UWardBuilder.RunBatch`: exit 0, 0.3 min, 82,572 triangles, 40 point lights. `Prototype1SceneBuilder.BuildScene`:
    exit 0, 0.2 min, no warnings.
  - `RunShiftLoop`: passed, 2.1 min. `RunPrototype1DevMode`: passed, 0.4 min. `RunTalkStatusHud`: failed once (warm
    server left running, see decision 8), passed on the rerun, 0.4 min.
  - `RunPrototype1` (real AI server, `qwen3.5:9b`): run 1 failed (5 errors, all from the name entry lookup), run 2 failed
    (1 error, Patient page), run 3 passed, 2.8 min, 112 checks (typed good conversation `resolved` after 12 turns,
    critical error, debrief, Try again, Finish shift with 6 / 18).
  - Liam's `RunScenario1Patient` (0.5 min), `RunDebriefReflection` (0.4 min), `RunDebriefFeedback` (1.3 min),
    `RunMemoryReplay` (1.2 min, GC check included): all passed.
  - `openspec validate merge-liam-rebuild-ward --strict`: valid.
- Not tested / open problems:
  - Not tested on the Quest 3 or via Quest Link (batchmode only, simulated HMD and controllers).
  - The teleport areas are in no smoke test: checked statically (the builder fails on a missing marker; the scene has
    exactly 6 `TeleportationArea` components on Hall, the three corridors, Room_1A and BriefingRoom).
  - For Liam (reported, not fixed, his files): (a) `AiServerLauncher` starts a new server on every Play while port 8765
    does not listen yet, also when the previous one is still warming up, and only remembers the last pid, so a server
    can stay running after Unity quits (EditMode run: 3 starts, 1 stop). (b) `NurseNameEntry.OnEnable` clears the typed
    name every time the name screen is enabled again (clipboard put down, or the left controller loses tracking on the
    Quest): a student can lose a half-typed name. (c) Is `qwen3.5:9b` in `config.json` intended? The README, CLAUDE.md
    and the 2026-11-10 decision still say `qwen3.5:4b`.
- Commits: 7a034fc (merge), aa44eb5 (rebuild: `AvatarWhite.mat`), d76229d (test fixes), and the docs commit that
  contains this section.
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun assets-update, stap 1: `origin/Liam` gemerged in `jalil`
  (7a034fc), U-afdeling en Prototype1 opnieuw gebouwd (enkel ruis), alle tests geslaagd na twee testfixes; `hospital.glb`
  niet gebruikt". Beslissingen: "2026-12-08 | Het gedownloade ziekenhuis (`hospital.glb`) vervangt de U-afdeling niet |
  ander plan, 6,5 miljoen driehoeken, alle ankers zouden verschuiven; opties A en B in `LATER.md`". Technische stack: the
  AI model in `config.json` is now `qwen3.5:9b` (after Liam confirms).
- Ideas for LATER.md: a smoke test that checks the six teleport areas of Prototype1; `AiServerLauncher` could remember
  every pid it started (or wait for the first one) so no server is left running.

### character-variations
- Inventory (task 1.1, 2026-12-08, measured in Blender with `scratchpad/cv_inventory.py`):
  - Liam's 18 characters (`Assets/Character/<name>/<name>.fbx`): each one skinned mesh, the same 25 Mixamo bones
    (`mixamorig:Hips` ... `HeadTop_End`, `Left/RightToe_End`, no fingers), 15 face shape keys (`Blink` and the
    expressions `FaceController` drives), Humanoid import, one Animator Controller per character (states `Idle`,
    `Talking`, `Sitting`, `Laying`, `Sad`, `Angry`, `Crying`). Materials per slot, the slot is the suffix of the material
    name.

    | Character | Triangles | Slots | Height (m) |
    | --- | --- | --- | --- |
    | Doctor_Female | 699 | Bottom, Coat, Shirt, Skin, Hair, Shoes, Face | 1.71 |
    | Doctor_Male | 671 | as Doctor_Female + Tie | 1.80 |
    | Nurse_Female_Scrubs | 531 | Bottom, Top, Skin, Hair, Shoes, Face | 1.68 |
    | Nurse_Female_White | 583 | as Nurse_Female_Scrubs | 1.67 |
    | Nurse_Male_Scrubs / Nurse_Male_White | 531 / 531 | as Nurse_Female_Scrubs | 1.88 / 1.80 |
    | Patient_Boy / Patient_Girl | 531 / 571 | Bottom, Top, Skin, Hair, Shoes, Face | 1.30 / 1.21 |
    | Patient_Female / Patient_Female_Old | 571 / 651 | idem | 1.69 / 1.61 |
    | Patient_Male / Patient_Male_Old | 531 / 531 | idem | 1.82 / 1.80 |
    | Porter | 543 | as Patient + Badge | 1.80 |
    | Surgeon_Female / Surgeon_Male | 654 / 654 | Gown, Skin, Mask, Cap, Bottom, Gloves, Shoes, Face | 1.67 / 1.89 |
    | Visitor_Daughter | 607 | Bottom, Cardigan, Shirt, Skin, Hair, Shoes, Bag, Face | 1.69 |
    | Visitor_Son | 531 | as Patient | 1.82 |
    | Visitor_Wife | 667 | Skirt, Vest, Shirt, Skin, Hair, Legs, Shoes, Face | 1.63 |

    The slot names differ per character (Coat, Gown, Cardigan, Vest, Skirt...), so a variation names its colour slots as
    strings (material-name suffixes), checked against the base prefab, not as a fixed list.
  - The download `nurse-surgical-rigged/` (Sketchfab, author and license still to check): `source/Nurse_Woman_FBX.fbx`
    (FBX 7400, Z-up, centimeters), 10 meshes, about 35,000 triangles (`Body008` 18,306 with face, eyes and teeth;
    `Hair002` 5,600 in ~100 alpha cards; `Tops002` 1,612; `Bottoms002` 1,984; `Shoes002` 1,984; `Hats002` 1,306;
    `Masks002` 926; `Gloves002` 2,168; `Eyes002` 1,520; `Eyelashes002`), a 52-bone skin (Mixamo names without prefix,
    `Biped` as the hips, fingers) whose bind pose lies on its back, and PBR textures at 2048
    (`textures/Nurse Woman1_<part>_<diffuse|normal|specular|gloss|opacity>.png`).
  - What reads the avatar: `PlayerAvatar` (the Animator's Head bone, which it scales to 0 near the camera; all
    renderers, inactive included, which it toggles with `renderer.enabled`; the Animator, which it toggles), Liam's
    `PerceivedNurse` (renderers and the `_BaseColor` of their shared materials in `Awake`, an optional `FaceController`
    in the children, the root's `localScale`), `ReputationAura` (replaces every material of the avatar's renderers with
    `AvatarWhite.mat`) and Liam's `MemoryReplay` (copies the avatar as a white ghost, resets the Head scale). Liam's
    `RunPatientPovPlus` checks the expression of the avatar's `FaceController`.
- Subagent: model opus (Claude Opus 5.5, same as the main session), effort xhigh, both set by the main session. The run
  was interrupted once by the usage limit (during the ARCHITECTURE.md edits) and resumed; nothing was lost.
- Done: all tasks 1.1 to 5.2. The Blender rig worked on the first attempt (no fallback needed).
- Decisions (and why):
  1. **Rig from the FBX clusters** (design decision 1) with Liam's 25 bones; the bind pose of the download lies on its
     back, the script stands it up. Budget per part (Body 1,176, Hands 215, Hair 294, Top 244, Bottom 214, Shoes 126,
     Hat 146, Mask 106, Gloves 274 = 2,853 triangles). The face gets a protected share of the decimation budget (a
     weight-0 vertex group with `invert_vertex_group`), the mouth interior is removed by visibility rays and the hole
     filled, skin under the clothes is removed.
  2. **Hair shell instead of the hair cards:** the ~100 alpha cards fell apart when decimated. The shell is the scalp
     under the cap plus the crown, cut at a hairline, with a bun, inflated 8 mm, with a generated strand texture.
  3. **`Hands` is a separate part** (split from the body under the gloves): variations with gloves hide `Hands`,
     variations without hide `Gloves`. Variations with the cap hide `Hair` (the shell would poke through the cap), so the
     "dark hair" colour of `Nurse_Cap_Green` only shows if someone turns the cap off.
  4. **Skeleton turned to face +Z in the Humanoid description** (`CharacterVariationsSetup.TurnSkeletonToFaceForward`):
     Mecanim reads the description skeleton as a T-pose facing +Z; the FBX bind pose faces -Z (as Liam's; Unity's own
     setup turned his skeletons around). Without it she played Idle backwards with her arms up. Found by the new smoke
     test, fixed on the first try.
  5. **Weight scales the `Hips` bone across the spine** (axis to `Spine` stays 1), not x/z of the root as the design said:
     it works the same for a standing and a lying character, and the bandage on Mr. X's leg scales along. Lying pivot:
     `LyingContactPivot` (under the hips, at the lowest mesh point in the sampled Laying pose), measured on a probe copy.
  6. **Edit-mode colours are material assets** per variation and slot (`Materials/Characters/Variations/`, 23, reused;
     a second setup run changes 0 files), so scenes never embed material copies; Play mode uses one cached copy per
     source material and colour. Liam's materials never change (the smoke test compares all 38).
  7. **Player avatar = `Nurse_NoCap_Blond`** (face visible to the patient). Consequence: the new nurse has no face blend
     shapes (non-goal), so Liam's `PerceivedNurse` cannot smile or frown and **Liam's `RunPatientPovPlus` fails 2 of its
     61 checks** ("Joy: the nurse smiles", "Anger: ... stern", both "no face"). Not hidden or worked around: needs face
     shape keys on the new nurse (see the notes for `blender-variation-assets`) or Liam's decision.
  8. **Lobby swap** with Liam's `SwapCharacter`; it copies his face components to the new nurse. `FaceController`,
     `FaceFromAnimator` and `TearDrops` are removed there (no blend shapes, they would only warn); `HeadLookAt` stays and
     gets its face direction re-baked from the nurse's own Head bone (`CharacterVariationEditorTools.FitFaceComponents`).
  9. **Rebuilt scenes:** `PlayerAvatarSetup` puts a fresh avatar instance in the rig, which orphans the avatar overrides
     in scenes, so `Scenario01_PatientRoom`, `PatientViewTest`, `ShiftHospital` (and `Prototype1`) were rebuilt by their
     builders (large fileID diffs, as with every builder run). Liam's scenes do not reference the avatar.
  10. The builder run of `Scenario01SceneBuilder` left an unreferenced `Materials/PatientRoom/Kit_Door.mat` (no scene or
      prefab uses its guid): deleted, not committed.
- Files touched: new `Tools/Blender/nurse_surgical.py`, `Tools/Blender/README.md`,
  `Assets/_Project/Art/Generated/Characters/NurseSurgical/*`, `Assets/_Project/Scripts/Characters/*` (4 classes),
  `Assets/_Project/Editor/CharacterVariationsSetup.cs`, `CharacterVariationEditorTools.cs`, `Prototype1CharacterSetup.cs`,
  `Editor/Testing/PlayModeSmokeTest.CharacterVariations.cs`, `Materials/Characters/NurseSurgical/*`,
  `Materials/Characters/Variations/*`, `Prefabs/Characters/NurseSurgical.prefab`, `Settings/Characters/*` (catalog and 11
  variations), 10 screenshots in `docs/Screenshots/assets_update/`; changed `AiShift.cs` (`PatientVariation`),
  `PlayerAvatarSetup.cs`, `Prototype1SceneBuilder.cs`, `PlayModeSmokeTest.cs` (one case), `PlayerAvatar_Nurse.prefab`,
  `XR Origin (ProCommVR).prefab`, the four scenes, `CREDITS.md`, `ARCHITECTURE.md` (13, 15, 30.2), `tasks.md`.
- Tests (batchmode, `run-unity.ps1`): compile check clean (also after the last edit). `RunCharacterVariations` passed
  (187 checks, 0.5 min, with screenshots); `RunPlayerAvatar` (0.4), `RunPovSwitch` (0.6), `RunEmotionHud` (0.5),
  `RunPatientViewTest` (0.6), `RunScenario01PatientPov` (0.6), `RunScenario01PatientPovShift` (0.8), `RunShiftLoop` (2.0),
  `RunPrototype1` (real AI server, 112 checks, 2.8), `RunPrototype1DevMode` (0.4), `RunTalkStatusHud` (0.4), Liam's
  `RunScenario1Patient` (0.5), `RunPatientPovPlayThrough` (0.9), `RunPatientPovPlusShift` (0.4), `RunMemoryReplay` (1.2,
  GC check included), `RunDebriefReflection` (0.4): all passed. Liam's `RunPatientPovPlus`: failed, 2 checks (decision
  7). Setup rerun idempotent. `openspec validate character-variations --strict`: valid.
- Not tested / open problems: not tested on the Quest 3 or via Quest Link. Style mismatch (textured realistic nurse next
  to Liam's flat low-poly people) for the team to judge; the reduction shows up close (face, hair shell). The nurse's
  feet are 11 mm under her root in Idle (Liam's 2 mm); the lobby builder measures and corrects it, the player avatar
  does not (only seen in the patient view). Sketchfab author and license of the download still to check (CREDITS.md).
  In edit mode the rig's avatar stands in T-pose at the start (as before with Liam's nurse; hidden in Play mode).
- Commits: a8de8f6 (feat), then the docs commit with this section (`docs: handoff for character-variations`).
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun stap 2 (`character-variations`): nieuwe chirurgische
  verpleegkundige (Blender-script, 2.853 driehoeken, Liam's skelet en animaties), variaties als data (catalogus, 11
  variaties), avatar van de speler is de nieuwe verpleegkundige, lobby van Prototype1 met variaties, Patiënt X draagt
  `MrX_51`; alle tests geslaagd behalve 2 gezichtschecks in Liam's `RunPatientPovPlus`; niet op de Quest 3 getest."
  Beslissingen: "2026-12-08 | Hoe een personage eruitziet is data (`CharacterVariation`), toegepast bij het bouwen | geen
  vaste modellen meer, nieuwe looks zonder code" and "2026-12-08 | Gewicht via de heupen, niet via de root | werkt
  staand en liggend". Open vragen: author and license of `nurse-surgical-rigged`; face shape keys for the new nurse.
- Ideas for LATER.md: face shape keys (Blink, Happy, Angry at least) on the new nurse so `PerceivedNurse` works again;
  correct the 11 mm foot offset of the player avatar; a male variant of the new nurse model; more lobby staff from the
  catalog at random per playthrough (needs runtime swapping, now everything is build time).

### blender-variation-assets
- Subagent: model opus (Claude Opus 5.5, same as the main session), effort high, both set by the main session. The run
  was compacted once (context summary) and resumed; nothing was lost.
- Done: all tasks 1.1 to 3.3 and the extra task 4 (4.1 to 4.3, added to `tasks.md`). Blender worked on the first
  attempt for the variation models; the nurse's face needed two rounds (see decision 6).
- Decisions (and why):
  1. **No shared base mesh** (task 1.1): Liam's characters have 329 to 401 vertices in different orders, so the script
     works per model, with regions from the bone weights (belly and hips most; head, hands and feet never move).
     Bases: `Patient_Male_Old`, `Patient_Male`, `Patient_Female`, `Patient_Female_Old`, `Nurse_Male_Scrubs`; short sleeves
     only for `Patient_Male` and `Patient_Female` (the male nurse already has short sleeves, the older patients keep long).
  2. **Liam's avatar and materials, no copies** (deviation from design 2.1 "materials as URP Lit"): the generated FBX are
     imported as Humanoid with *Copy From Other Avatar* = Liam's avatar of the base (so the skeleton must be his) and his
     material remaps (they already are URP Lit). The setup compares bones, rest pose, bind poses (1 mm), height (1 cm)
     and blend shape count with Liam's model and stops otherwise.
  3. **Prefab variants of Liam's prefabs** (`Assets/_Project/Prefabs/Characters/Generated/<Model>.prefab`): only the
     skinned renderer's mesh changes, so his Animator, face components and materials stay; the poses match his model to
     0.0 mm in the test.
  4. **Weight on a generated model = body blend shape, hips unchanged**: 1.0 none, 1.2 = `Body_Heavy` 100, 0.85 =
     `Body_Thin` 100, linear (`CharacterVariationApplier.BodyShapeWeights`). Other models keep the hips scale. A
     `Body_Heavy`/`Body_Thin` in the variation's `BlendShapes` list wins over the weight.
  5. **Patient X stays Liam's `PatientX_Scenario1`** (bandage, his look); no generated variation is `AllowedInRoom1A`,
     and none is placed in a scene yet (catalog only). Prototype1 content is unchanged except the nurse's face.
  6. **Nurse face** (`Tools/Blender/nurse_face.py`): Liam's `blender/scripts/07_gezicht.py` is not in this repo (not in
     Git, not on `origin/Liam`), only `docs/gezichten.md`, which was read. The landmarks are measured on her head (eyeballs,
     nose tip, the red of the lips in the skin texture). First round: Blink dragged the brows and did not close the eyes,
     brows barely moved (the painted brow sits right above the eye, 1.2 cm, not where a generic face has it). Second round:
     lids and brow band measured from the eyeball top, eyeballs flattened for Blink/Narrow/Squeeze; now Happy reads as a
     (modest) smile and Angry as stern, in Blender and in Unity's patient view.
  7. **Face components on the nurse prefab** (`CharacterVariationsSetup.AddFaceComponents`): Liam's `FaceController`
     (his `FacePresets`), `FaceFromAnimator`, `HeadLookAt` and `TearDrops` (both baked on her face), as his
     `CharacterSetup` does. Blend shapes are imported without their own normals (as Liam's).
  8. **`PlayerAvatarSetup` not rerun**: running it rewrote `XR Origin (ProCommVR).prefab` with a new nested avatar
     instance, which orphaned the overrides in `PatientViewTest` (RunPatientPovPlus then found no parts). Reverted; the
     avatar variant inherits the face components from the nurse prefab without a rerun. The 11 mm feet offset of the
     player avatar is therefore not fixed (HANDOFF said: only if touching `PlayerAvatarSetup` anyway).
  9. **Prototype1 rebuilt** (`Prototype1SceneBuilder.BuildScene`): the three lobby nurses had `HeadLookAt` as an added
     component (from `SwapCharacter`); with the prefab having its own, the saved scene would hold two.
  10. `Gen_OldWoman_FullHair` uses `Hair_Full` 70: at 100 her curls look spiky.
- Files touched: new `Tools/Blender/character_variants.py`, `Tools/Blender/nurse_face.py`,
  `Assets/_Project/Art/Generated/Characters/Variants/*` (7 FBX, `Variants.json`),
  `Assets/_Project/Editor/GeneratedCharactersSetup.cs`, `Editor/Testing/CharacterClipping.cs`,
  `Editor/Testing/PlayModeSmokeTest.GeneratedCharacters.cs`, `Prefabs/Characters/Generated/*` (7), 8 variation assets
  and their colour materials, screenshots `docs/Screenshots/assets_update/generated_*.png`, `nurse_face_*_unity.png`,
  `nurse_surgical_blender_check_faces.png`; changed `Tools/Blender/nurse_surgical.py`, `Tools/Blender/README.md`,
  `NurseSurgical.fbx` (+ meta, json), `NurseSurgical.prefab`, `CharacterVariation.cs`, `CharacterVariationApplier.cs`,
  `AppliedCharacterVariation.cs`, `CharacterVariationsSetup.cs`, `PlayModeSmokeTest.cs` (one case),
  `PlayModeSmokeTest.CharacterVariations.cs`, the catalog and the 11 existing variation assets (new empty field),
  `Prototype1.unity`, `ARCHITECTURE.md` (30.2 note, 30.3), `tasks.md`.
- Tests (batchmode, `run-unity.ps1`): Blender: `character_variants.py` (all checks passed, 7 files) and
  `nurse_surgical.py` (all checks passed, textures byte-identical, 2,853 triangles). Compile check clean (last one after
  the last code edit). `CharacterVariationsSetup.Run` (generated models compared with Liam's: same bones, bind poses,
  heights equal). Final run after the Prototype1 rebuild: `RunGeneratedCharacters` passed (113 checks, 0.3 min; with
  screenshots in a separate run), `RunCharacterVariations` passed (279, 0.4), Liam's `RunPatientPovPlus` passed (61/61,
  1.0; "Joy: the nurse smiles (Happy)", "Anger: ... stern (Angry)"), `RunPlayerAvatar` passed (22, 0.3),
  `RunPrototype1` (real AI server) passed (112, 2.6; also passed once before the rebuild). `openspec validate blender-variation-assets --strict`: valid.
- Not tested / open problems: not tested on the Quest 3 or via Quest Link. Visual quality, honestly: on 531 triangles
  a heavier body is mostly belly and hips, faceted from the side; `Hair_Full` on the older woman is spiky (70 used);
  `Hair_Short` on the older man never reaches his skull (his hair is a thin layer), bald works through the hair colour
  = skin colour; the short sleeves end at the existing mesh edge above the elbow, no hem. The nurse's smile is modest
  and the lips deform a little (few vertices around the mouth); Angry reads clearly. `HeadLookAt` on the player avatar
  turns its (in first person hidden) head toward the camera; in the patient view she looks at the patient. The
  generated models are not used in any scene yet. `generated_blender_check.png` is 4 MB.
- Commits: 70306c7 (feat: Blender-made character variations (body, hair, sleeves)), then the docs commit with this
  section (`docs: handoff for blender-variation-assets`).
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun stap 2b (`blender-variation-assets`): Blender-script maakt
  van kopieën van 5 personages van Liam modellen met zwaarder/dunner lichaam, kort/vol haar (blendshapes) en korte
  mouwen; 8 nieuwe variaties in de catalogus; de chirurgische verpleegkundige heeft Liam's 14 gezichtsvormen, Liam's
  `RunPatientPovPlus` slaagt weer (61/61); nieuwe clipping-check voor tests; niet op de Quest 3 getest." Beslissingen:
  "2026-12-08 | Gewicht op een gegenereerd model is een blendshape (`Body_Heavy`/`Body_Thin`) | geen uitgerekt model,
  heupen blijven" and "2026-12-08 | Gegenereerde modellen zijn prefab variants van Liam's prefabs met enkel een andere
  mesh | zijn animaties, gezicht en materialen blijven".
- Ideas for LATER.md: use the generated variations for visitors and other patients (a builder or shift task picks
  them); a real bald head model for the older man; a sleeve hem (a few extra triangles) for the short sleeves; better
  mouth topology on the nurse (more vertices around the lips) for a clearer smile; a Blender check image per variation
  instead of one 4 MB sheet.

### joy-new-plants
- Subagent: model opus (Claude Opus 5.5, same as the main session), effort high, both set by the main session.
- Done: tasks 1.1, 1.2, 2.1, 3.1, 3.2. Task 2.2 (tests) written and run once, but left unticked with the note "not run:
  skipped on Jalil's request (2026-12-08), to test next time" as the coordinator asked mid-run.
- Decisions (and why):
  1. **Mesh size = the first instance's scale** (not the mesh's authored size): the sizes then match the design table
     exactly (verified by the script). Rotation and position dropped, pivot at the base centre, lowest point at 0 (the
     daisies `Foliage_4` floated 4 cm in the source).
  2. **Axis conversion baked in Blender** (`bake_space_transform`) plus `bakeAxisConversion` in Unity; the setup checks
     every mesh's height and that it starts at y 0, so a wrong axis or unit stops the setup.
  3. **Clusters as data** in `JoyPlantsSetup.Clusters` (mesh, offset, yaw, width scale, height): the vertical stretch of
     grass is larger than the horizontal one, so a 0.3 m tuft becomes 0.9 m tall grass while the footprint stays within
     0.35 m (the setup pulls pieces in if a cluster gets wider). 7 or 8 pieces per cluster instead of the design's 3 to 6:
     with 5 or 6 they looked thin in the first screenshot; still 908 to 1,098 triangles (max 1,500).
  4. **Texture:** RGBA from base colour plus opacity in Blender; in Unity `alphaIsTransparency` (no dark fringes) and
     mipmap coverage at cutoff 0.4 (leaves keep their thickness far away). Material: URP Lit cutout, both faces, no
     shadows received, no specular or reflections.
  5. **Placement:** each cluster gets its own free box (radius + height * sin 3 degrees of sway + 2 cm), the same
     candidate points as before, 1.2 m apart, 0.8 m from the player's spot and a door width plus radius from
     `Door_1A` (so the door of `working-doors` can swing). Result: A and B in the two window corners, C right, mid-room.
  6. **Sway unchanged (3 degrees):** the base edge dips up to about 1.5 cm into the floor, within the spec's 2 cm.
  7. **Test without the AI server** (`RunJoyPlants`): pauses `PatientWorldController` and sets the Joy anchors' weight
     directly. In Play mode the scene objects lost their prefab link (`GetCorrespondingObjectFromSource` gave null), so
     the test matches clusters to the prefabs by piece names and meshes.
  8. Batch runs left float noise in 15 variation materials and dropped `_EMISSION` from `AvatarWhite.mat` (not this
     change's doing): restored with `git checkout --`, not committed.
- Files touched: new `Tools/Blender/plants_grasskit.py`, `Assets/_Project/Art/Generated/Plants/*` (FBX, PNG, JSON),
  `Assets/_Project/Editor/JoyPlantsSetup.cs`, `Materials/Plants/GrassKit.mat`, `Prefabs/Plants/JoyPlant_A/B/C.prefab`,
  `Editor/Testing/PlayModeSmokeTest.JoyPlants.cs`, `docs/Screenshots/assets_update/prototype1-joy-plants.jpg` (55 KB),
  `plants_grasskit_blender_check.jpg` (28 KB); changed `EmotionWorldSetup.cs` (AddPlant overload),
  `Prototype1SceneBuilder.cs`, `PlayModeSmokeTest.cs` (one case), `PlayModeSmokeTest.Prototype1.cs` (Joy checks),
  `Prototype1.unity` (rebuilt), `Tools/Blender/README.md`, `CREDITS.md`, `ARCHITECTURE.md` (18, 20, 30.4), `tasks.md`.
- Tests (command, result, duration):
  - Blender `plants_grasskit.py`: all checks passed (triangles and sizes equal to the design table), a few seconds.
  - `JoyPlantsSetup.Run`: exit 0, 0.3 min (heights checked, 3 prefabs). `Prototype1SceneBuilder.BuildScene`: exit 0,
    0.3 min, log shows 3 Joy plants placed, no warnings.
  - Run before Jalil's request, on the final code: `RunJoyPlants` passed (0.4 min; 1st run failed on the prefab-link
    lookup, test fixed), `RunPrototype1` with the real AI server passed (115 checks, 2.9 min), `RunEmotionWorld`
    passed (0.8 min). Port 8765 free afterwards.
  - Compile check before the commit: exit 0, no `error CS`. `openspec validate joy-new-plants --strict`: valid.
- **Not run** (Jalil's request): no further Play mode tests after the last code edit (none were needed for code, but no
  final regression run); not run at all in this change: `RunPatientViewTest`, `RunScenario01PatientPov`,
  `RunShiftLoop`, EditMode tests, Liam's tests (the other scenes and their Kenney plants are unchanged).
- Not tested / open problems: not tested on the Quest 3 or via Quest Link (alpha-clipped grass may shimmer at a
  distance; frame cost not measured). The plants are a bit dark next to Liam's flat pastel room; the Joy colour grading
  brightens them, but the screenshot is without it (controller paused). Plant A stands partly behind the chair from
  the player's spot. Nature kit author and license still to check (CREDITS.md).
- Commits: 0ba183d (feat: wild plants for Joy in room 1A), then the docs commit with this section
  (`docs: handoff for joy-new-plants`).
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun stap 3 (`joy-new-plants`): bij Joy groeien in kamer 1A van
  Prototype1 drie bosjes wilde planten en gras uit de natuurkit (Blender-script, 1.415 driehoeken, eigen cutout-
  materiaal) in plaats van Kenney-potplanten; enkel compile-check na de laatste wijziging, tests op Jalils vraag
  overgeslagen; niet op de Quest 3 getest." Open vragen: author and license of the nature kit.
- Ideas for LATER.md: use the clusters in `Scenario01_PatientRoom`, `ShiftHospital` and `PatientViewTest` too; a
  slightly brighter base colour or a tint per cluster to match Liam's pastel style; a small ground-cover patch of
  clover that spreads with Joy; per-piece sway (now the whole cluster tilts).

### ward-map-gps
- Subagent: model opus (Claude Opus 5.5), effort high, both set by the main session. The run was interrupted once by the
  usage limit (after the route helper) and resumed; nothing was lost.
- Done: tasks 1.1, 2.1, 4.1 (as ARCHITECTURE.md 30.5, plus the map paragraph of 20 and a note in 20.6), 4.2. Tasks 3.1
  and 3.2: test code written (`RunWardNavigation`) and the map check of `RunPrototype1` updated, left unticked with "not
  run: skipped on Jalil's request (2026-12-08), to test next time".
- Decisions (and why):
  1. **Wall map as a world-space UI canvas** (UI rectangles, TMP UGUI text), drawn by a shared runtime helper
     (`WardPlanDrawing`) that the builder uses for the wall map and `GpsMinimap` uses in Awake: one drawing code, no
     texture (crisp in VR), follows `UWardLayout`. 1.6 x 1.1 m, plan at 28 units per metre, room numbers 40 units (caps
     about 28 mm). Old PNG code removed from `WardMapAndAmbienceSetup` (the PNG and its two materials stay as files).
  2. **Targets are graph nodes** and Dijkstra runs once per target from the target; per frame only the best first node
     (player's area, straight line not through the desk or a lift, plus distance to the target). 60 nodes / 186 edges
     instead of ~30 (two per door so every room works). Checked outside Unity with
     `scratchpad/ward_route_check.py` (routes from 7 places to the 3 targets go through the corridors and the passage).
  3. **Reception target = the start spot** next to the desk (23.85, 15.85, where the computer is), room_1A = the
     conversation spot, doctor = the doctor (DoctorPlan). The target name is shown in the legend ("Your target:") and under
     the GPS, not as a floating label; "TASK 1" stays, now green under the target dot in 1A.
  4. **GPS clipping with a stencil `Mask`**: the overlay shader has no `_ClipRect` (RectMask2D would not clip) but has
     the stencil block. Heading-up, about 16 m across, 150 x 112 mm at 1.1 m.
  5. **GPS position:** rigidly under the talk status line while it shows (same rotation, 14 mm gap, runs after it with
     `DefaultExecutionOrder(100)`), so they can never overlap; otherwise 13 degrees up (design: about 9) so it sits close
     under the status line and away from the patient's face.
  6. **Extra:** the GPS is hidden while the Regular/Dev mode panel shows (it would sit on the panel's title). Edge arrow
     green (target colour), not orange (orange is "you" in the legend). Wall dot snaps on jumps over 4 m (teleports).
- Files touched: new `Assets/_Project/Scripts/Navigation/WardNavigationData.cs`, `WardRoute.cs`, `WardNavigation.cs`,
  `WardPlanDrawing.cs`, `WardMap.cs`, `GpsMinimap.cs`, `Assets/_Project/Editor/WardNavigationSetup.cs`,
  `Editor/Testing/PlayModeSmokeTest.WardNavigation.cs`, `Settings/Navigation/WardNavigation.asset`; changed
  `WardMapAndAmbienceSetup.cs`, `Prototype1SceneBuilder.cs`, `PlayModeSmokeTest.cs` (one case),
  `PlayModeSmokeTest.Prototype1.cs` (map check), `Prototype1.unity` (rebuilt), `ARCHITECTURE.md`, `tasks.md`.
- Tests (command, result, duration): compile check (`-Compile`) after the last code edit: exit 0, no `error CS`, no
  warnings in the new files (0.3 min). `Prototype1SceneBuilder.BuildScene`: exit 0, 0.3 min, log "Ward navigation data:
  54 areas, 3 targets, 60 route nodes, 186 edges", no warnings (no node without an edge), no errors.
  `openspec validate ward-map-gps --strict`: valid.
- **Not run** (Jalil's request): `RunWardNavigation` (new), `RunPrototype1`, `RunTalkStatusHud`, any EditMode test or
  other smoke test. Nothing of this change has run in Play mode yet.
- Not tested / open problems: not tested on the Quest 3 or via Quest Link: readability of the GPS (labels 15 mm at
  1.1 m), whether the stencil mask clips correctly in the headset, the 40% fade while the patient speaks. The patient-view
  part of `RunWardNavigation` only runs when the AI server lets the conversation start (else it checks the rule). The
  route's first leg from the player is a straight line (can cross a wall when the player stands in a spot outside every
  room rectangle). Scene diff of `Prototype1.unity` is large as usual (fileIDs).
- Commits: 6d363b3 (feat: live ward map and GPS minimap in Prototype1), then the docs commit with this section.
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun stap 4 (`ward-map-gps`): de plattegrond in Prototype1 is
  getekend uit de data van de afdeling (HUD-kleuren, kamernummers, legende) met een live punt voor de speler en een groen
  doelpunt (balie, kamer 1A, dokter); nieuwe GPS bovenaan het zicht onder de statuslijn met route; enkel compile-check en
  builder, tests op Jalils vraag niet gedraaid; niet op de Quest 3 getest." Beslissing: "2026-12-08 | Kaart en GPS uit
  data (`WardNavigation.asset`, gebakken uit `UWardLayout`), geen afbeelding | scherp in VR, volgt Liam's afdeling".
- Ideas for LATER.md: a small voice or haptic cue when the target changes; the GPS on/off in the Dev page; route
  avoidance of the briefing table; a pulse on the wall map's "You are here" dot; use the map and GPS in `ShiftHospital`
  (needs its own layout data).

### working-doors
- Subagent: model opus (Claude Opus 5.5), effort high, both set by the main session.
- Done: tasks 1.1, 1.2, 2.1, 2.2, 4.1 (as ARCHITECTURE.md 30.6, plus a line in section 20), 4.2. Tasks 3.1 and 3.2: test
  code written (`RunWardDoors`), left unticked with "not run: skipped on Jalil's request (2026-12-08), to test next time".
- Decisions (and why):
  1. **No split model** (design decision 5, the fallback): `Tools/Blender/door_split.py` finds that Liam's door has no
     frame. It is one leaf (1.21 x 2.10 m in the scene) with a vision panel (his material `Frame` is the frame of the
     glass, inside the leaf), the glass and four handle parts. Nothing exported, no `Art/Generated/Doors/` folder; the
     whole model turns around the hinge. The split path of the script was checked once on a synthetic door with a jamb
     (Frame and Leaf exported, leaf origin on the hinge). Check image `door_split_blender_check.jpg` (8 KB).
  2. **Hinge measured from the handle**, not assumed at -x: the `Handle` submesh of Liam's model sits at -x of the holder,
     so the hinge is at +x. The old `OpenDoor` (Prototype1 and `ShiftHospitalSceneBuilder`) and the comment in Liam's
     `UWardSceneTests.DoorsSwingIntoTheirRoom` assume -x, so those doors turned around their handle side. Prototype1 is
     fixed through `WardDoorSetup`; `ShiftHospital` and Liam's test are not touched (out of scope, his file).
  3. **Button spot is searched**: handle side 0.25 m from the opening at 1.1 m; if a collider (partition wall, card) or a
     renderer without collider (a sign) is in the way, closer to the opening (down to 4 cm), else the hinge side. Room 1A
     inside: the 1A/1B partition is 17 cm from the opening, so the button sits 0.10 m from it. All other buttons at 0.25 m.
     A `ButtonHeight` field was added to the list entry (not in the design) for doors where 1.1 m does not fit.
  4. **Route check in the builder** (`WardDoorSetup.AddDoorsOnRoute`, routes reception to room_1A, reception to doctor,
     room_1A to doctor over the GPS graph): crosses only `Door_1A` and `Door_Briefing_Hall`; no door added.
     `Door_Briefing_Corridor` stays in the list (the design names it).
  5. **Joy plants unchanged**: the builder opens door 1A while it places the effects in the room (the swing area stays
     free as before) and closes it after; the log shows the same three positions as the committed scene.
  6. Button = surface-mounted box 12 x 20 x 3.5 cm (in front of the 2 cm accent stripe), 7.5 cm button, the whole plate
     catches the laser; colours through a property block (no material copies). Sounds ADPCM, decompress on load, mono.
  7. `SwingDoor.Close()` refuses while the player is in the doorway (timer restarts), and a closing door opens again when
     the player steps in, so a door never closes on the player.
- Files touched: new `Tools/Blender/door_split.py`, `Tools/Audio/make_door_sounds.py`,
  `Assets/_Project/Audio/Placeholder/Door_Open.wav`, `Door_Close.wav`, `Scripts/Navigation/SwingDoor.cs`,
  `DoorButton.cs`, `WardDoorList.cs`, `Editor/WardDoorSetup.cs`, `Editor/Testing/PlayModeSmokeTest.WardDoors.cs`,
  `Materials/Doors/DoorButton.mat`, `DoorButtonPlate.mat`, `Settings/Navigation/WardDoors.asset`,
  `docs/Screenshots/assets_update/door_split_blender_check.jpg`; changed `Prototype1SceneBuilder.cs` (`OpenDoor`
  removed), `PlayModeSmokeTest.cs` (one case), `Prototype1.unity` (rebuilt), `Tools/Blender/README.md`,
  `ARCHITECTURE.md` (20, 30.6), `tasks.md`.
- Tests (command, result, duration):
  - Blender `door_split.py` on Liam's door: `RESULT no-split`, exit 0, a few seconds. On a synthetic door: `RESULT split`.
  - `python -I Tools/Audio/make_door_sounds.py`: two files, peak -6.0 dBFS, the same bytes on a second run.
  - Compile check (`-Compile`) after the runtime code, after the setup and test, and before the commit: exit 0, no
    `error CS`, no warnings in the new files (0.2 to 0.3 min).
  - `Prototype1SceneBuilder.BuildScene` (three runs, the last after the last code edit): exit 0, 0.3 min, no warnings;
    log: 3 working doors, all buttons on a free spot, 3 Joy plants at the committed positions.
  - `openspec validate working-doors --strict`: valid.
- **Not run** (Jalil's request): `RunWardDoors` (new), `RunPrototype1`, `RunWardNavigation`, `RunJoyPlants`, any EditMode
  test or other smoke test. Nothing of this change has run in Play mode yet.
- Not tested / open problems: not tested on the Quest 3 or via Quest Link (hitting the button with the laser, the 3D
  sound, the look of the swing). The sounds were never listened to (only levels per 100 ms checked). The door model has
  no frame, so an open doorway shows the bare wall edge, as before. `ShiftHospital` keeps the old `OpenDoor` (around the
  handle side). Liam's `UWardSceneTests` comment says the hinge is at -x (his file, reported, not changed).
- Commits: b507254 (feat: working doors with buttons on the Prototype1 path), then the docs commit with this section.
- Proposed CLAUDE.md changes: Status 2026-12-08: "Nachtrun stap 5 (`working-doors`): in Prototype1 gaan de deur van
  kamer 1A en de twee deuren van de briefingruimte open met een knop ernaast (laser + trigger), sluiten vanzelf na 6 s of
  bij een tweede druk, nooit op de speler, en houden enkel dicht tegen; gegenereerde geluiden; Liam's deurmodel heeft geen
  kozijn (het hele model draait); enkel compile-check en builder, tests op Jalils vraag niet gedraaid; niet op de Quest 3
  getest." Beslissing: "2026-12-08 | Welke deuren werken is data (`WardDoors.asset`), één setup voor elke builder |
  een deur toevoegen zonder code".
- Ideas for LATER.md: use `WardDoorSetup` in `ShiftHospital` (and fix its `OpenDoor` hinge side); a simple door frame
  (jamb) model so an open doorway looks finished; a small haptic pulse on the button press; a "door" icon instead of the
  word on the button; NPCs that open doors; let the route check also add doors for future tasks (other rooms).