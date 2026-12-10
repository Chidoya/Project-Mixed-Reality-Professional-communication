# Proposal

## Why

A real conversation at the bedside is rarely quiet: a drip pump beeps, a phone rings, the pain flares up, and patients
ask for things themselves. Variation round 2 (C1 interruptions, C2 he asks things himself). It trains the student to
react to the patient and not only follow a script.

## What Changes

- **Interruptions**: per conversation 0, 1 or 2 (weights 3/4/2) between turn 3 and 8: the drip pump beeps, his phone rings
  (not when he was already on the phone), or a pain peak (more often on a high-pain day). He reacts to it in his reply
  (actor note), Unity plays the sound (drip next to the bed, phone on the nightstand), a pain peak shows the Pain face.
  The student's next sentence decides: dealing with it (checking the drip, letting him answer, asking about the pain)
  helps a little, ignoring it costs trust.
- **His own request**: in 6 of 10 conversations he asks once for something, when he trusts the nurse a little (trust 35
  to 38, from turn 3): his glasses (on the nightstand) or a drink (not on a nauseous day). Unity unlocks that item at once;
  handing it to him is an event with a short reaction. Not done within 3 turns: he notices, a little less trust.
- The debrief's day review says what happened (see `debrief-per-day`).
- Not in the score (as the bedside actions).

## Capabilities

### New Capabilities
- `patient-interruptions`: interruptions and the patient's own requests.

### Modified Capabilities
- None.

## Impact

- Server (Liam): `engine.py` (`plan_extras`, `_extras_before_actor`, `_request_now`), scenario JSON (`interruptions`,
  `requests`, rules, events).
- Unity (Liam): `InterruptionSounds` (new, sounds made in code), `HandOverItem` (the cup's behaviour, also for the
  glasses and the tablet; `WaterCup` now inherits it), `BedsideActions` (a request unlocks), builders
  `BedsideActionsSetup` (glasses) and `PatientPresenceSetup` (speakers). Scene: `Prototype1.unity` rebuilt.
- **Content review needed**: the interruption reactions, the request lines and their effects.
