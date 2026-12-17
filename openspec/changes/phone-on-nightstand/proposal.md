# Proposal

## Why

Playtest 2026-12-17 (session `2e518ebc4543`, angry day, worry: Emma's birthday): from turn 14 he wants to call his
granddaughter. He asks "put my phone on the desk", later "give me the iPad", the student asks "where is your phone?",
and nothing in the room can be handed to him. The talk circles around the call for 15 turns and his anger rises again.

What the code does today:

- His phone only exists on an `on_phone` day (in his hand, then on the nightstand, never grabbable). The `phone_ring`
  interruption never happens on an `on_phone` day, so on exactly the days his phone rings, the nightstand is empty.
- The video call (`video-call-tablet`) uses a dark slab on the cart next to the water. Players do not see it as a
  tablet ("a sort of tablet, confusing").
- The server tells the model "set up a video call with your family on a tablet" (hence "iPad"), and an offer is only
  recognised with words like "video call" or "tablet"; "set up a call for you" or "with my phone" unlock nothing.

## What Changes

- **His phone always lies on the nightstand** of room 1A (on an `on_phone` day first in his hand, after his opening
  back on the nightstand). The ring sounds from the phone itself.
- **The tablet is removed.** The video call is done with his phone.
- **Handing the phone only after his yes**, like the water (Liam's choice): he accepts a call offer (`video_call`), the
  phone glows, the student hands it to him, its screen lights up and he reacts (`video_call` event as today).
- **When his phone rings**, the phone glows too; handing it to him answers it (new event `answered_phone`: the
  interruption counts as handled, same effect as answering in words).
- **Server texts** speak of his phone, never of a tablet; the offer is also recognised with "call", "phone", "ring".

## Capabilities

### New Capabilities
- `patient-phone`: his phone on the nightstand, handed over for a video call after his yes or when it rings.

### Modified Capabilities
- None in `openspec/specs/`. Supersedes the tablet of the unarchived change `video-call-tablet` (its video call
  becomes the phone; archive both together).

## Impact

- Scenes: `Prototype1` (rebuilt). Room 1A only; the other rooms keep no phone.
- Owner: Liam (`Assets/Hospital`: `BedsideActionsSetup`, `BedsideActions`, `PatientPresence(Setup)`,
  `InterruptionSounds`; `Tools/AiServer`: scenario JSON, `engine.apply_event`). No code of Jalil.
- **Content review needed**: the new reaction lines of `answered_phone` and the changed offer text of the video call.
  Scores and labels do not change (`offered_alternative_connection` already scores the offer).
