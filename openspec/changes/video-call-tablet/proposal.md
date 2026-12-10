# Proposal

## Why

The rubric of the birthday day rewards proposing a video call (`offered_alternative_connection`), but nothing in the room
lets the student do it. A tablet makes the good idea something the student can act out, like the water and sitting up.

## What Changes

- New bedside action `video_call`: offered in words ("a video call on the tablet") and accepted by him (the same rules as
  the other actions: trust 50+, no on a declined day).
- A tablet on the cart's shelf; unlocked it glows, the student hands it to him, its screen lights up (warm, "a call") and
  he reacts with his voice. Event `video_call`: tension -6, trust +6, logged, no score of its own (the rubric already
  scores the offer).
- The debrief's day review mentions it.

## Capabilities

### New Capabilities
- `video-call`: a video call on a tablet as a bedside action.

### Modified Capabilities
- None.

## Impact

- Server (Liam): scenario JSON (`actions.video_call`, `events.video_call`).
- Unity (Liam): `BedsideActionsSetup` (tablet, binding), `HandOverItem` (`OnWhenDone`). Scene rebuilt.
- **Content review needed**: the reactions. Out of scope: real video or the family's faces on the screen.
