# Tasks

## 1. Code

- [x] 1.1 `NurseName` (static holder, cleaning, reset per Play, `For(settings)`) and `NurseNameEntry` (overlay, laser keys, empty-name hint; no computer keyboard); verify with EditMode tests `NurseNameTests`
- [x] 1.2 `AiTalkClient` sends `NurseName.For(_settings)`; verify in `NurseNameTests` that the start request carries the entered name
- [x] 1.3 `AiShiftStartButton`: optional `_requireNurseName` and `_enterNameText`; the label goes back to Start when the name is set
- [x] 1.4 `NurseNameEntrySetup.AddToClipboard()` builds the overlay on the clipboard canvas and turns on the name check of the start button; called from `LiamPrototype1Setup`

## 2. Scene and tests

- [x] 2.1 Prototype1 smoke tests set a name before starting the shift; `RunPrototype1` checks the name screen at the start, the refusal without a name and that the start works after OK
- [ ] 2.2 Rebuild Prototype1 (`ProCommVR > Setup > 12. Build Prototype 1`) and run the EditMode tests and `RunPrototype1`
- [x] 2.3 Update `ARCHITECTURE.md`, `README.md` (start of the game), the roadmap and the checklist

## 3. Checks

- [x] 3.1 `openspec validate --all --strict` passes
- [ ] 3.2 Batchmode compile check without errors; say explicitly whether it was tested on the Quest 3 (keys with the real laser only in the headset)
