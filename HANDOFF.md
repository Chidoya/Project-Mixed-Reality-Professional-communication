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

- Last finished change: none yet.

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
