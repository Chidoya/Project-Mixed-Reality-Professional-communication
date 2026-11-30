# Tasks

## 1. Mode and menu

- [x] 1.1 Add `SessionMode` (`None`/`Regular`/`Dev`, event `Chosen`, set once per run, in memory only) under `Assets/_Project/Scripts` (namespace `ProCommVR`) and verify with a batchmode compile check
- [x] 1.2 Add `SessionModeMenu`: world-space panel with Regular mode and Dev mode buttons (laser + trigger, hover colour), F1/F2 in the editor, labels and explanation as inspector fields, hides itself after a choice; verify with a compile check
- [x] 1.3 Build the mode object and the menu in `Prototype1SceneBuilder` (placed from the start spot and the camera, no fixed coordinates), rebuild Prototype1 and verify with a screenshot that the panel is in front of the player and does not overlap the lobby props

## 2. Clipboard and shift start

- [x] 2.1 `DevClipboard`: keep the Dev page out of the page cycle until `Chosen(Dev)`, then add it as the last page; without a `SessionMode` in the scene use `_devMode` as before; verify that `RunPatientPovPlus` (a scene without the menu) still passes
- [x] 2.2 `AiShiftStartButton`: refuse to start and show "Choose a mode first" (inspector field) while the mode is `None`; verify in the smoke test of 3.1
- [x] 2.3 Update the comments in `DevClipboardSetup` and `DevClipboard` about when the Dev page exists

## 3. Tests and documentation

- [ ] 3.1 `RunPrototype1`: check the panel at the start, that the computer refuses before a choice, then choose Regular mode via the menu and keep the existing checks (no Dev page); verify the test passes (needs the AI server, otherwise Liam runs it) (code done; needs the AI server, Liam runs it)
- [x] 3.2 New smoke test `RunPrototype1DevMode` (no AI server needed): choose Dev mode, check 4 pages with Dev last, that a Dev emotion button changes the patient's emotion, that the nurse view still shows no progress bar or HUD, and that Try again keeps Dev mode; verify it passes
- [x] 3.3 Run the regression smoke tests that use Prototype1 without the AI server (`RunScenario1Patient`, `RunMemoryReplay`, `RunDebriefReflection`, `RunDebriefFeedback`) and verify they pass after choosing a mode where needed
- [x] 3.4 Update `ARCHITECTURE.md` (Prototype1 section: the mode panel, `SessionMode`, the Dev page and the refusing computer) and verify it matches the specs of this change
- [x] 3.5 Run the Unity batchmode compile check and verify `build.log` has no compiler errors; state in the report whether it was tested on the Quest 3

## Workflow follow-up

- Set roadmap item 2 to `bezig` when the apply starts and to `klaar` after the archive (`openspec/ROADMAP.md`).
- In Notion, "Roadmap 2" is In progress without an Assignee: set the Assignee before starting.
- Archive the change with `/openspec-archive-change` so the main specs are updated.
