# Design

## Context

The engine applies label effects per phase, scaled by `repeat_factors` and cancelled by `rules.too_early`. The actor
prompt gets one-turn notes through `session.actor_notes` (already used by interruptions and requests). The persona and
the mood's persona lines hold "he wants to go home / the doctor must decide".

## Decisions

### A session flag, not a new phase
`knows_why` is a flag on the session, set the first turn `explained_why_staying` survives the label checks. A new phase
would interfere with the existing phase conditions (B1 to B3); a flag works in every phase.

### One acknowledgment note, per mood
`rules.understood.note_by_mood` (sad, afraid, angry) holds one actor note each, added to `session.actor_notes` in the
turn the flag is set. Example (angry): "The nurse just explained why you have to stay. Show grudgingly that it makes
sense now, in one short sentence, in your own words. You are still not happy about it."

### Too early no longer cancels
For `explained_why_staying` only, "too early" scales the effect by 0.5 instead of 0, and the acknowledgment still
happens. Other "too early" labels are unchanged.

### Minimum effect of the first explanation
`rules.understood.min_effect` (tension -4, trust +3) applies to the first explanation in every mood when the mood's own
effect is smaller. Repeats keep `repeat_factors`.

### The demand drops from the prompt
The persona lines that push discharge carry a marker (`"until_knows_why": true`); the engine leaves them out of the
actor prompt once the flag is set, and adds "You know why you have to stay; do not ask again when you can go home. You
may still be sad about it."

## Data

`Tools/AiServer/scenarios/disappointed_patient.json`: `rules.understood` (notes per mood, minimum effect), markers on
the persona lines. Debrief text for the moment in `debrief`.

## Testing

Offline engine test: the flag is set once, the note is added once, too early halves but does not cancel, the demand
line is gone after the flag. Live playthrough (`run_playthroughs.py`): in each mood the turn after the explanation
contains an acknowledgment and no later turn asks to go home (judged by keywords, `--repeat 3`).
