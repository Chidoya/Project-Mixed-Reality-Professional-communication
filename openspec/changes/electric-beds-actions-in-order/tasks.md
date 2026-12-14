# Tasks

## 1. Server (roadmap 34)

- [x] 1.1 `engine.py` `Session`: `posture` from the day's start (`getting_up` = edge, else lying) and `done_actions`;
  `apply_event` updates both (`helped_sit_up`, `bed_raised_unasked` -> sitting, `bed_lowered` -> lying); saved in the
  transcript (also: `kept_him_safe` on the edge -> lying, `rules.bed.lie_back_labels`; flat again makes `sit_up` offerable)
- [x] 1.2 Actor prompt: one line with posture and done actions (`rules.posture_lines`, `rules.already_done_lines`)
- [x] 1.3 `_offer_prompt` / `_accepts`: a done action, or `sit_up` while not lying, is answered as done, `accepts` false
- [x] 1.4 `_content_problem`: reject a reply that contains an event reaction line, or asks for a done action; retry,
  then the reserve line (as `patient-no-repeats`) (only reactions said in this conversation, so a normal "Thank you,
  that's better" is not refused)
- [x] 1.5 Scenario JSON: events `bed_raised_unasked`, `bed_lowered`, `water_while_lying` with reactions; the posture
  and already-done lines
- [x] 1.6 New `tests/test_actions_in_order.py` (no Ollama, stub actor): session `53c5` replayed: no "I can see more of
  the room now" on the water offer, no new ask for water after `gave_water`, water offered after the drink gives
  `accepts` false; `bed_raised_unasked` costs trust; run the existing server tests and the playthroughs

## 2. Electric bed (roadmap 36)

- [x] 2.1 `ElectricBedBuilder` (editor): frame, foot mattress, hinged `HeadSection` with pillow, rails, control box,
  `Remote` on a cord; same footprint and mattress height as the Kenney bed (measured with a probe: 2.00 x 1.02 m); the
  hinge at the mattress top, 0.30 m from the middle towards the head (just past his lower spine), so his back stays on the
  raised mattress (checked with screenshots at 0, 30 and 60 degrees); `MakeInteractive` adds motor and remote (step 3)
- [x] 2.2 `UWardBuilder.BuildRoomPrefab`: the electric bed in every bay (names unchanged); rebuild the three room
  prefabs and `liam_u_afdeling.unity`; U-ward scene tests pass (bed bounds, nightstand, `Anchor_Laying`) (16/16; the
  prefabs are also in Prototype1, Prototype1_LOD and liam_ai_gesprek_test, so those get the new beds too)
- [x] 2.3 Runtime `ElectricBed` (angle 0..60, speed, motor sound, `RaisedPastHalf`, `Lowered`, `ResetBed`) and a
  generated motor hum WAV (`tools/gen_bed_motor.py` -> `Assets/Hospital/Audio/Bed/BedMotor.wav`, loops)
- [x] 2.4 `BedRemote`: grab with grip, two laser buttons (hold = move), thumbstick up/down while held; back to the footboard (it hangs there, towards the student)
  when released
- [x] 2.5 `BedPosture` on the patient: upper body follows the head section in `LateUpdate` (spine, chest, neck), head
  look and face keep working; `LyingPoseFit` unchanged (shares 0.75 / 0.2 / 0.05: most of the turn at the lowest bone)

## 3. Actions in order in Unity (roadmap 34 + 36)

- [x] 3.1 `BedsideActions`: bed raised past half -> `helped_sit_up` when `sit_up` is unlocked, else event
  `bed_raised_unasked`; flat again -> `bed_lowered`; `ResetAll` lowers the bed (new `RaiseBedAction` = `sit_up`, a glow
  on the remote after his yes; flat again makes `sit_up` offerable and doable again; no bed events while he sits on the
  edge; `ResetAll` also lays him back from the edge, as before)
- [x] 3.2 Water: the cup does not complete while he lies flat; it sends `water_while_lying` (at most every 10 s) and
  goes back, still unlocked (`HandOverItem.CanHandOver` / `Refused`); `HandToMouthIK` aims at the point before
  `BedPosture`'s turn (`BedPosture.Unrotate`), else the glass missed his mouth by 0.29 m when sitting up in bed
- [x] 3.3 `BedsideActionsSetup`: the bed components on room 1A instead of the "Help him sit up" button; `SitUpAction`
  stays only for the `getting_up` start (`PatientPresence`, found as a child of the bedside root)
- [x] 3.4 Rebuild Prototype1 (`Prototype1SceneBuilder`, Jalil's builder, via `LiamPrototype1Setup`); tell Jalil
  (Prototype1_LOD gets the electric beds through the room prefabs, but not the working remote until it is rebuilt).
  Smoke tests: `RunBedsideActions` (rewritten for the bed, 3/3), `RunPatientPresence` (also fixed a pre-existing glasses
  bounds error), `RunScenario1Patient`, `RunBedsideActionsLive` with the AI server: all pass

## 4. Tests and docs

- [x] 4.1 EditMode tests: bed angle limits and events; asked vs unasked raise; cup refused while flat; reset lowers
  (`ElectricBedTests`, 9 tests; all EditMode 87/87)
- [x] 4.2 Play mode smoke test (Prototype1, room 1A): raise with the remote after a yes -> `helped_sit_up`; glass
  while flat -> `water_while_lying`, after raising -> `gave_water`; debrief smoke test still finds `Furniture/Bed`
- [x] 4.3 `ARCHITECTURE.md`: the electric bed (builder, components, events) and the action order; `docs/STATUS.md` line
- [x] 4.4 Unity batchmode compile check: 0 errors
- [ ] 4.5 Not tested on the Quest 3 by Claude: Liam tests on the Quest (remote in the hand, thumbstick vs locomotion,
  his back following the bed, 72 fps)
