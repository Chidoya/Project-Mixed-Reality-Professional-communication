# Proposal

## Why

Playtest 2026-12-14 (roadmap 34 and 36). Session `53c5` of the frozen server shows all three action faults:

- He **drank while lying flat**: he asked for a drink, the student handed the glass, nothing asked to raise him first.
- After the drink and after sitting up he **asked for water again** ("I'm thirsty. Metanee, could I have some water
  please?", twice): the actor does not know what already happened at the bed.
- On "Yes, I will give you water" (no water yet) he answered **"Thank you. I can see more of the room now."**, the
  reaction line of `helped_sit_up`. `Engine.apply_event` puts every event reaction into `session.history` as his own
  line, and the 4B model copies it later.

Roadmap 36 adds what the testers asked for: **all beds electric**, sitting up by raising the head end with a remote
control at the bed, and he sits up *in* the bed with it (today "sit up" moves him to the edge of the bed, legs hanging).

Liam's choices (2026-12-14): our own bed model in all 15 rooms (only 1A can be used), he sits up in bed with the
backrest, a remote control on a cord, and the remote always works but raising him without asking counts.

## What Changes

- **Electric hospital bed** built by the ward builder in every room: frame, two-part mattress with a hinged head
  section, side rails, a remote control on a cord at the rail. Replaces the Kenney `bedSingle`; names (`Furniture/Bed`,
  `Anchor_Laying`) stay.
- **Remote control** in room 1A: grab it (grip), hold the up or down button (point at it with the other hand and pull
  the trigger, or the thumbstick up/down while holding it): the head section moves while pressed, between flat and
  about 60 degrees, with a motor hum. Raising it to the top half counts as sitting up.
- **He sits up in the bed**: he keeps his lying pose and his upper body follows the head section (no new animation).
  The old "Help him sit up" button goes away. The `getting_up` start (sitting on the edge, trying to get out) stays as
  it is.
- **Asking first counts**: raising him after he said yes to sitting up is the `helped_sit_up` action (as before).
  Raising him without his yes is a new event `bed_raised_unasked`: a startled line ("Whoa... warn me first?") and a
  small loss of trust. Lowering him flat again is a silent event `bed_lowered`.
- **Drinking needs sitting**: handing the glass while he lies flat makes him say "Can you raise my bed first? I'll
  spill it." (event `water_while_lying`, no effect); he does not take the glass. Once he sits up, the same glass works.
- **The server knows the bed**: his posture (lying, sitting up, on the edge) and the actions already done go into the
  actor's prompt each turn. An offer of something already done is answered as done ("I just had some, thanks"), with
  `accepts: false`. Python rejects a reply that is the reaction line of an event (copied from history) or that asks
  for an action already done, and asks the model once more, else a reserve line.
- Not now: tissues (roadmap 35), an animation for sitting up, a bed that also goes up and down as a whole.

## Capabilities

### New Capabilities

- `electric-bed`: the electric bed, its remote control, his posture in it, and the order of the bedside actions (sit
  up before a drink, asking first).

### Modified Capabilities

- `ai-conversation`: the patient knows his posture and what was done at the bed; he does not ask for it again and does
  not repeat an action's reaction in a normal turn.
- `ward-layout`: every patient room has the electric bed instead of the Kenney bed.

## Impact

- Owner Liam for all code: `Assets/Hospital/Editor/UWard` (room prefabs, new bed builder), `Assets/Hospital/Scripts/
  BedsideActions` (new `ElectricBed`, `BedRemote`, posture in place of the sit-up button), `BedsideActionsSetup`,
  `LyingPoseFit`, `PatientDayCluesSetup` (props measured from the bed), `Tools/AiServer` (`engine.py`, scenario JSON
  `events` and `actions`).
- Scenes: `Assets/Scenes/liam_u_afdeling.unity` (Liam) rebuilt with the new room prefabs; Prototype1
  (`Assets/_Project/Scenes/Prototype1.unity`, Jalil's `Prototype1SceneBuilder`, calls `LiamPrototype1Setup`) must be
  rebuilt: **tell Jalil**, also that `Prototype1_LOD` keeps the old beds until he rebuilds it.
- Tests that look up `Furniture/Bed` (U-ward scene tests, debrief smoke test) are checked against the new bed.
- **Content review needed**: the new lines (startled, raise my bed first, already had it) and the trust cost of
  raising him unasked are written by Claude and need a look from the content expert.
