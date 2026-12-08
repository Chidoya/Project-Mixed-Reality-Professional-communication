# Tasks

## 1. Merge

- [ ] 1.1 Check the working tree: only the known untracked files (downloads, zips, `Assets/_Recovery/`, logs, OpenXR
  editor settings); the backup branch `backup/jalil-before-assets` exists; `git fetch origin`
- [ ] 1.2 `git merge --no-ff origin/Liam -m "chore: merge origin/Liam (nurse name, patient file, bedside actions, patient day) into jalil"`;
  resolve any conflict with the policy of the design and list it for the report
- [ ] 1.3 Batchmode compile check; verify `build.log` has no `error CS`
- [ ] 1.4 Run the EditMode tests and record the result (Liam's tests included)

## 2. Rebuild

- [ ] 2.1 Run Liam's U-ward builder in batchmode; keep or discard the regenerated `liam_u_afdeling.unity` as the design says
- [ ] 2.2 Run `RunShiftLoop`; only if it fails because of the merge, rebuild `ShiftHospital` and run `RunShiftLoop` and
  `RunShiftTimeout` again
- [ ] 2.3 Run `Prototype1SceneBuilder.BuildScene`; verify the log has no errors and the scene is saved

## 3. Verify Prototype1

- [ ] 3.1 `RunPrototype1` with the real AI server passes (teleport areas, room 1A, signs, ambience, clipboard, the flow
  to the doctor and back)
- [ ] 3.2 `RunPrototype1DevMode` and `RunTalkStatusHud` pass
- [ ] 3.3 Liam's Prototype1 tests: `RunScenario1Patient`, `RunDebriefReflection`, `RunDebriefFeedback`,
  `RunMemoryReplay`; record each result (a failure that also happens on `origin/Liam` is Liam's)

## 4. Hospital assessment and documentation

- [ ] 4.1 Copy the two renders to `docs/Screenshots/assets_update/hospital_glb_a.png` and `hospital_glb_b.png`
- [ ] 4.2 `ARCHITECTURE.md`: new section 23 "Assets-update (nachtrun 2026-12-08)" with 23.1 (merge, rebuild, the
  hospital decision) in Dutch, no em dashes
- [ ] 4.3 `LATER.md`: the new hospital (options A and B); roadmap item 10 to `bezig` with the change names of this run
- [ ] 4.4 Update `HANDOFF.md` (done, decisions, files touched, open problems, effort and model of this apply)
- [ ] 4.5 Final compile check, then commit (`chore: rebuild the U-ward and Prototype1 after merging origin/Liam` and/or
  `docs: ...`); not tested on the Quest 3 (state this in HANDOFF.md)
