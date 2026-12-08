# Design

## Context

`POST /session/{id}/event` already exists (used for the curtain in scenario 5): it applies an effect from the scenario's
`events` and logs it like a turn, without a reply. The actor returns `ActorOutput` (reply, emotion, animation, pose,
facts_used) as strict JSON. Patient X lies in the `Laying` state; the character controllers also have `Sitting`.

## Goals / Non-Goals

**Goals:** offer and acceptance decided in the same turn (no extra model call), all texts and keywords in data, actions
reusable for other scenarios later.

**Non-Goals:** scoring actions (roadmap 4), the tablet and video call, animating the drinking itself.

## Decisions

1. **Which action was offered: keywords in Python, not the model.** Scenario JSON gets
   ```json
   "actions": {
     "give_water": { "offer_any": ["drink", "water", "sip", "glass of"], "event": "gave_water",
                     "reactions": ["Thank you. That's better.", "Just a sip... thanks."] },
     "sit_up":     { "offer_any": ["sit up", "sit you up", "raise the bed", "prop you up"], "event": "helped_sit_up",
                     "reactions": ["Oh... that's a bit better."] }
   }
   ```
   plus matching `events` entries with tension 0 and trust 0. A negation guard reuses `_negated`. *Alternative:* a
   classifier label per action. Rejected: labels already carry the score; mixing would make actions count twice.
2. **Acceptance by the actor.** `ActorOutput` gets `accepts: bool`. Only when an action was offered this turn the actor
   prompt adds: "The nurse offers to <action>. Decide if you accept (accepts), and say so in your reply." Python then
   forces `accepts = false` when the day's body `declines` the action, when the band is VERY_HIGH, or when the reply
   clearly says no (`no`, `not now`, `don't want`). With no offer, `accepts` is ignored and returned as false. The turn
   result gets `offered_action` (id or "") and `accepts`.
3. **Event with a reaction.** `apply_event` returns `reply` (a random line from the action's `reactions`, never the same
   twice in a row) and the server adds `audio_wav_base64` with the character's voice. The logged event keeps
   `kind: "event"`, so the debrief and the rubric ignore it as a student sentence.
4. **Unity.** `BedsideActions` (Liam, `Assets/Hospital/Scripts/AiTalk/`) listens to `AiNpc` turns, unlocks an action
   on `accepts`, sends the event once when it is done and plays the reaction through `AiNpc`. `WaterCup` uses an
   `XRGrabInteractable` that is disabled until unlocked, plus a trigger at the patient's right hand. The sit-up button is
   a world-space bubble above the bed (same style as `DialogueBubble`), select with the trigger. Sitting up switches
   `CharacterPose` to `Sitting` and moves the patient to a measured spot on the mattress (same measuring as `LayOn`).
   Labels and texts of the button are inspector fields.
5. **Reset.** On `AiNpc` conversation start every action locks again, the cup returns and the pose returns to `Laying`.

## Risks / Trade-offs

- [Keyword miss: "fancy a cuppa?"] → keywords are data; add misses after the playtest. The student can offer again.
- [Sitting pose clips through the bed or the backrest] → measured on a copy like the lying pose; check visually per
  playtest and adjust an inspector offset.
- [The actor says yes but `accepts` is false, or the other way] → the Python check on the reply text wins and the
  mismatch is logged in `notes`; a Tools/AiServer test covers yes, no and nauseous.
