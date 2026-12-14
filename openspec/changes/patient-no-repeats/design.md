# Design

## Context

`Engine._actor_reply` (engine.py ~1640-1720): `_content_problem` flags a reply that is similar (> `REPEAT_THRESHOLD`
0.8) to one of his own lines; `_drop_repeated_sentences` keeps the new part; otherwise one retry; if the retry still
repeats, it is kept ("kept the second reply"). Only invented times or names fall back (`return None` -> fallback line).
`fallback_lines` (one list per scenario) exist in the scenario JSON and are used when the actor fails.

## Decisions

1. **After the retry:** run `_drop_repeated_sentences` on the second reply too; if nothing real is left, `return None`
   so the existing fallback path is used, with the note "still repeats: fallback line".
2. **Fallback without repeats:** the fallback choice skips lines he already said (similarity > 0.8 with any own line);
   if all are used, take the least recent one. A fallback line is generic ("I don't know what to say.") so it fits any
   turn.
3. **Opening line:** the opening stays in `own_lines` (he must not open twice), unchanged.
4. Not chosen: a higher temperature on the retry (less control, the 4B model drifts into invented facts).

## Data

`fallback_lines` in each scenario JSON (existing). No new keys.

## Risks

A fallback line is less specific than a model reply. Measure: in a scripted run, how many turns end in a fallback
(expect a few percent, they were repeats before).
