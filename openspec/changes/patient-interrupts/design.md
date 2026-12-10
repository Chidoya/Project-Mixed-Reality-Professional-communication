# Design

- `Engine.plan_extras(session, interruptions=None, request=None)` at the start of a session when variation is on (not in
  rule tests); given values force them (tests, playthroughs). Interruptions and requests may filter on `moods`, `bodies`,
  `starts`; a request for an action the day declines is never drawn.
- In `run_turn`, after the state update: (1) a pending interruption is handled when the sentence has one of its
  `handled_if_any` words, then `handled_effect` or `ignored_effect` (+ an actor note); (2) an interruption planned for this
  turn adds its `actor_note`, returns `interruption {id, sound, emotion}` and waits for the next sentence; (3) a request
  asked more than `ignored_after` turns ago and not done gives `ignored_effect` once.
- The request is asked by Python, not the model: its `line` is added to the actor's reply (also to a fallback line) in
  the first turn with enough trust, never in a turn with an interruption. The turn returns `request {id, action, event}`.
  `apply_event` marks it done when its event comes.
- A pain peak forces the reply's emotion and animation (Pain).
- Unity: `InterruptionSounds` plays `drip_beep` or `phone_ring` (AudioClip.Create, placeholder tones) on the turn's
  `interruption`. `BedsideActions` unlocks the binding of `request.action` at once (no offer needed).
- Timing: the sound plays when the turn is applied, together with his reply (not before it). To check in the headset.
