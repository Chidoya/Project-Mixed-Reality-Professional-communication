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

- Last finished change: `merge-liam-rebuild-ward` (commits 7a034fc, aa44eb5, d76229d and its docs commit). Not pushed.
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
- `ARCHITECTURE.md`: this run's section is **30** (23 to 29 are Liam's, they came with the merge). 30.1 is done; the
  next changes use 30.2 to 30.7 where their tasks say 23.2 to 23.7.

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
