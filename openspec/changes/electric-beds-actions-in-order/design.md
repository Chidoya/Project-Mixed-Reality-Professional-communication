# Design

## Context

- Beds: `UWardBuilder.BuildRoomPrefab` places Kenney `bedSingle` (one mesh) per bay in three room prefabs under
  `Assets/Hospital/Prefabs/UWard`, then `AdjustHeight` to `MattressHeight` and `Anchor_Laying` on top. The patient is
  laid with `LyingPoseFit` (Laying state). `BedsideActionsSetup`, `PatientDayCluesSetup`, scene tests and the debrief
  smoke test find the bed as `Furniture/Bed` and measure its bounds.
- Sit up today: `SitUpAction` (a laser button) turns him to the bed edge in the `Sitting` state. `PatientPresence`
  also uses it for the `getting_up` start (`SitWithoutAction`, `LieBack`).
- Water: `HandOverItem` (grab, bring to his hand) + `PatientUsesItem` (`Use.Drink`, `HandToMouthIK`). No posture check.
- Server: `Engine.apply_event` appends `("(description)", reaction)` to `session.history`; the actor prompt has no
  posture and no list of done actions; `_offer_prompt` and `_accepts` know only the day's `declines`;
  `_content_problem` checks repeats of his own lines, facts and names.

## Decisions

1. **Bed built from primitives in an editor builder** (`ElectricBedBuilder`, Liam, `Assets/Hospital/Editor/UWard`):
   frame and legs, foot mattress part, a head section on a hinge pivot (`Bed/HeadSection`), pillow on the head section,
   two side rails, a small control box and a remote (`Bed/Remote`) on a cord (a thin cylinder chain from the rail).
   Same footprint as the Kenney bed (measured once, kept as constants) so `AdjustHeight`, the nightstand, chair and
   curtains stay where they are. URP Lit materials of our own, low poly (under 1,000 triangles). The room prefabs call
   it instead of `PlaceKenney("bedSingle")`. Rejected: the Sketchfab bed (one mesh, no hinge), a new download (asked
   no packages and licences).
2. **`ElectricBed` component** (runtime, `Assets/Hospital/Scripts/BedsideActions`): `Angle` 0..60 degrees, `Move(dir)`
   at about 12 degrees per second, a looping motor clip on an AudioSource at the bed (generated placeholder WAV, like
   `PenStrike.wav`), events `RaisedPastHalf` and `Lowered`. `ResetBed()` sets 0.
3. **`BedRemote`** on the remote: `XRGrabInteractable` (grip). Two buttons on it as `XRSimpleInteractable` children:
   held with the other hand's laser and trigger, they call `Move(+1/-1)` every frame. While held in a hand, the
   thumbstick up/down of that hand does the same (input action from the XRI default input actions, read only while
   grabbed). Released, it hangs back at the rail (return to its rest spot like `HandOverItem`). Only the 1A bed gets the
   components (`BedsideActionsSetup`); the other remotes are plain meshes.
4. **Sitting up in bed without a new animation** (`BedPosture`, on the patient): in `LateUpdate`, after the Animator,
   rotate the hips-to-spine chain around the hinge axis by the bed angle (spine gets most, chest and neck the rest, so
   the back follows the curved head section), then `HeadLookAt` runs as now. Hips and legs stay as `LyingPoseFit` put
   them. `PatientUsesItem` anchors are children of the head bone, so drinking follows. The `getting_up` start keeps
   `SitUpAction.SitWithoutAction`/`LieBack` (the class stays for that, its button is removed from the builder).
5. **Unity decides asked or unasked.** `BedsideActions` gets the bed: on `RaisedPastHalf`, if the `sit_up` binding is
   unlocked (his yes, or he asked) it completes the action (`helped_sit_up`), else it sends `bed_raised_unasked`. Once
   per conversation either way. `Lowered` (back to flat) sends `bed_lowered`. `ResetAll` lowers the bed.
6. **Water order in Unity.** `HandOverItem` for the cup gets a `Func<bool> CanUse`: when the glass reaches his hand
   while `BedPosture` says flat (and he is not on the edge), it does not complete; it sends `water_while_lying` (at most
   once per 10 s) and returns to its rest spot, still unlocked.
7. **Server state.** `Session` gets `posture` (from the day's `start`: `getting_up` = `edge`, else `lying`) and
   `done_actions` (set of action ids, from the `actions.<id>.event` of each event). `apply_event` updates them:
   `helped_sit_up`/`bed_raised_unasked` -> `sitting`, `bed_lowered` -> `lying`. The actor prompt gets one line: "Right
   now you are lying flat / sitting up in your bed / sitting on the edge of your bed. Already done: you had a drink."
8. **Offers of done things.** `_offer_prompt`: an action in `done_actions` (or `sit_up` while not lying) gets "The nurse
   offers to X, but you already ... a moment ago: say so kindly. accepts: false." and `_accepts` returns false with a
   note.
9. **Reply guard.** `_content_problem` gets two checks: the reply contains (normalised, as the repeat check) a reaction
   line of any event in `events.*.reactions` -> "copies the reaction to an action"; the reply asks for a done action
   (an `offer_any` word of that action plus a question or "could I / can I / may I") -> "asks again for X, already
   done". Both use the existing retry, then the reserve line (as `patient-no-repeats`). The event lines stay in
   history (the model needs to know what happened), now marked as an action: `(the nurse gives him a glass of water)`
   stays, the reply is kept.

## Data

- `Tools/AiServer/scenarios/disappointed_patient.json`: new `events` `bed_raised_unasked` (tension +3, trust -3,
  reactions such as "Whoa... warn me first?"), `bed_lowered` (no effect, no reactions), `water_while_lying` (no
  effect, reactions such as "Can you raise my bed first? I'll spill it."); `rules.posture_lines` with the three posture
  sentences and `rules.already_done_lines` per action for the prompt. The `sit_up` action keeps its offer words.
- Unity: inspector fields on `ElectricBed` (max angle, speed, motor clip), `BedRemote` (rest spot), `BedPosture`
  (share per bone); bed sizes and colours as constants in `ElectricBedBuilder` (built, not hand placed).
- Other scenarios: posture and done actions only appear when a scenario has `actions`; without the new events nothing
  changes.

## Risks

- Rebuilding the U-ward and Prototype1 changes many scene and prefab files; Jalil's `Prototype1SceneBuilder` must run
  after the room prefabs change. Mitigation: rebuild in batchmode, run the U-ward scene tests and the Prototype1 smoke
  test, tell Jalil before he opens Prototype1.
- Bone rotation can bend the mesh oddly at high angles; cap at 60 degrees and spread over three bones. If it still
  looks wrong, fall back to the edge-sitting pose at the top (Liam's second option).
- The XRI thumbstick binding must not fight locomotion: read it only while the remote is held (locomotion moves with
  the other hand's stick in our rig; check in the Play mode test).
- 72 fps on Quest: the bed is a handful of primitives; 15 beds add about 15k triangles at most.
