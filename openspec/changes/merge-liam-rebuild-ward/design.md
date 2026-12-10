# Design

## Context

- `git log origin/Liam..jalil` is empty and the merge base is `jalil` itself (6974a3c): Liam merged `jalil` before his
  work, so the merge is a fast-forward in content. Liam's diff touches Jalil's files too: `AiShiftStartButton.cs` (name
  required), `VoiceActivityTalk.cs` (end silence 1.5 s), `PlayModeSmokeTest.Prototype1*.cs`, `TalkStatusHud` test,
  `Prototype1.unity`, `AvatarWhite.mat`. These are Liam's deliberate changes (his roadmap items 13 to 15 ask to warn Jalil)
  and stay as they are.
- Before this run the working tree had four uncommitted editor-serialized files and an untracked `.vsconfig`. They are
  stored in `git stash@{0}` ("pre-assets-update: ..."); three were byte-identical to `origin/Liam`, the fourth is the
  TMP fallback font atlas (runtime noise). Do not pop the stash. The local backup branch `backup/jalil-before-assets`
  points at 6974a3c (not pushed).
- Untracked and never to be committed: the four downloads and their zips in the project root, `Assets/_Recovery/`
  (Unity crash recovery scene), `build*.log`, `Assets/XR/Settings/OpenXR Editor Settings.asset`.
- Builders: Liam's `ProCommVR > Hospital > ...` U-ward builder (`Assets/Hospital/Editor/UWard/UWardBuilder.cs`, it has a
  `RunBatch`), Jalil's `ProCommVR.Editor.ShiftHospitalSceneBuilder.BuildScene` (needs `liam_test_scene.unity`, which
  Liam's diff changed) and `ProCommVR.Editor.Prototype1SceneBuilder.BuildScene` (needs `liam_u_afdeling.unity`, calls
  `LiamPrototype1Setup.AddToScene`).

## Goals / Non-Goals

**Goals:** `jalil` contains Liam's work, compiles, and Prototype1 is rebuilt and passes its smoke tests.

**Non-Goals:** replacing the U-ward with another building; any new feature; editing Liam's scenes or assets by hand.

## Decisions

1. **Merge commit, not a silent fast-forward.** `git merge --no-ff origin/Liam` gives one commit that marks where Liam's
   work came in, like the earlier `c2fe8d1`. Conflict policy (only if one appears): take Liam's version for assets
   (scenes, prefabs, materials, binary files, `Assets/Hospital/**`, `Assets/Character/**`) and Jalil's version for
   scripts in `Assets/_Project/Scripts/{AiTalk,Emotions,Pov,Shift}` and `Assets/_Project/Editor/Prototype1SceneBuilder.cs`;
   then merge Liam's intent back in by hand where it is clear. Every conflict goes in `OVERNIGHT_REPORT.md`.
2. **Rebuild order:** Liam's U-ward builder first. If his rebuilt scene only differs by serialization noise from the
   committed one, keep the committed version (`git checkout -- Assets/Scenes/liam_u_afdeling.unity`) and say so; a real
   difference is kept, because it comes from his own builder. Then the shift tests on the committed `ShiftHospital`; only
   if they fail because of the merge, rebuild `ShiftHospital` and run them again. Then `Prototype1SceneBuilder`.
3. **`hospital.glb` is not integrated now.** Measured on 2026-12-08 (Blender 4.5.17 and a glTF parser):
   SimLab (SketchUp) export, 6,498,554 triangles, 10,604 meshes, 22,539 nodes, 181 materials, 59 embedded textures
   (several around 4K), units in inches scaled by 0.0254, one floor of about 43 x 29 m with a different plan (two
   parallel corridors, rows of single rooms, offices with server racks, a canteen). The Quest 3 budget for a whole scene
   is a few hundred thousand triangles, so it would need more than 95% reduction, new collision and new materials, and
   every gameplay anchor would move: `UWardLayout` plan coordinates in Liam's builders, the Prototype1 places, teleport
   markers, map, room cards, Liam's room 1A props (patient POV, bedside actions), the debrief room. That is a new level
   in Liam's builder, not a polish of Prototype1, and a team decision. Recorded in `LATER.md` with two options: (A) Liam
   gives the U-ward the look of the new building in his builder, (B) the building is used only as a source of props.
   Two Blender renders made during the assessment are kept as evidence in `docs/Screenshots/assets_update/`:
   `C:\Users\Reavu\AppData\Local\Temp\claude\s\837176234520\scratchpad\hospital_renders\persp_a.png` and `persp_b.png`.
4. **Verification** uses the existing tests: `RunPrototype1` (real AI server, started by Liam's `AiServerLauncher`;
   Ollama with `qwen3.5:4b` is installed and reachable at 127.0.0.1:11434), `RunPrototype1DevMode`, `RunTalkStatusHud`,
   and Liam's tests that open Prototype1 (`RunScenario1Patient`, `RunDebriefReflection`, `RunDebriefFeedback`,
   `RunMemoryReplay`, which has a known unstable GC check) plus the EditMode tests. A failure that also happens on
   `origin/Liam` without Jalil's changes is Liam's and is reported, not fixed.

## Risks / Trade-offs

- [Liam's smoke-test edits expect his name entry; `RunPrototype1` may need a typed name] -> his edits are already in the
  test files; run them as they are first.
- [The U-ward builder takes long or needs graphics] -> run it with `-quit`; if it fails in `-nographics`, run it with
  graphics.
- [Rebuilt `Prototype1.unity` is a huge diff] -> expected (300k lines); commit it once, after the tests pass.
