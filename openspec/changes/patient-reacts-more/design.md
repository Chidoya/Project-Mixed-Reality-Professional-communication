# Design

## The start of the day (server)

`DAY_PARTS` gets a fifth part `start` (group `starts`). A start may have `opening_prefix` (put before the mood's opening,
"Mm...? Oh. A nurse."), `opening_emotion`, `opening_pose`, `persona`, `facts`, `night_notes`, `chart_lines` and `moods`
(the moods it fits: no crying or phone call on an angry day). Forced days with three or four parts draw the start; a
five-part id forces it. `public_day` sends `start` and `hard_of_hearing` to Unity. Weights: lying 4, the others 1 each.

## Mood shifts (server)

A mood may list `shifts`: `{id, to, like, after, when, persona, bands, label_effects, phase_goals, actor_note}`. `like`
copies persona, bands (over the scenario's own bands), label effects and phase goals of another mood; written keys win.
`when` knows `labels_ever_any`, `labels_this_turn_any`, `tension_lt`, `tension_gte`, `trust_gte` and `min_turn`. `after`
chains a shift back (afraid -> angry -> afraid). Each shift happens once; the first that fits wins; a first shift only
starts from the mood of the day.

`Scenario.with_day` stores the persona lines of body, person, start and worry (`persona_rest`) next to the mood lines, so
`Scenario.with_mood_shift` can swap only the mood lines. It builds a new `Scenario` from the day scenario's raw data:
labels, phases, facts and the rubric of the day stay, so the session goes on in the same phase with the same unlocked
facts. The actor gets the shift's `actor_note` in that turn.

## Hard of hearing (server)

A person with `hard_of_hearing: {max_words, factor}` copies it to `rules.hard_of_hearing`. A sentence with more words
than `max_words` sets `Session.hearing_factor` for that turn: the helpful effect of every label is multiplied by it (on
top of the repeat factors), harmful effects stay. The actor gets a note to ask for a shorter sentence. The turn has
`asked_to_repeat: true`.

## Body language events (server data)

`events.nurse_at_eye_level` (tension -2, trust +3, no line) and `events.nurse_walked_away` (tension +4, trust -4, a short
line from `reactions`). They are ordinary scenario events (logged like a turn, no score yet).

## PatientPresence (Unity)

On the AI patient in room 1A, built by `PatientPresenceSetup` after the bedside actions:
- `PatientDayState.DayChanged` -> `ApplyStart(day)`: asleep (`FaceController.EyesClosed`, head weight 0), on_phone (phone
  in the right hand, look away), getting_up (`SitUpAction.SitWithoutAction`), crying (`FaceExpression.Crying`, look away).
  `EmotionFaceDriver.GazeSuspended` keeps the emotion gaze from overriding the start. The first `TurnApplied` (his opening)
  ends the start: eyes open, the phone goes to the nightstand, the gaze returns to the emotion driver. Sitting on the edge
  he stays sitting until a turn has the label `kept_him_safe`, then `SitUpAction.LieBack`.
- When a conversation starts, the bedside actions reset his pose; a pending getting_up start sits him up again a frame later.
- Every frame during the conversation: `HeadLookAt.Nod` = 1 while `VoiceActivityTalk` hears speech and trust >= 55.
  `Evaluate(head)` counts seconds the player's head is below 1.3 m and within 1.8 m (eye level, 1.5 s) or further than 4.5
  m (walked away, 4 s) and sends each event once per conversation through `AiNpc.SendEvent`.
- All thresholds are inspector fields. No new animation: sitting is the existing Sitting state, the phone is two boxes.
