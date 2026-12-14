# Proposal

## Why

In the playtest of 2026-12-14 the patient said "It feels pointless. Lying here doing nothing makes me feel useless."
five times, twice in a row, and repeated "Rest is what I need anyway. ... get back into bed?" and "I'm thirsty...
water please?" word for word. "Thank you. I can see more of the room now." (his reaction to sitting up) came back
after "I will give you water". The server already detects a repeated reply and asks the model once more, but when the
second answer repeats too it is kept ("still repeats ...: kept the second reply", 9 times in that session). A patient
who loops feels like a machine and makes every conversation longer (roadmap 33).

## What Changes

- A reply that still repeats an earlier line after the retry is never said as is: first the repeated sentences are
  dropped; if nothing new is left, the patient says a short, non-repeating line from the scenario's fallback lines for
  his mood (`fallback_lines`), choosing one he has not said yet.
- The first-try check no longer counts his opening line as "earlier line" for a reply that only shares a few words
  (fewer wasted retries: 13 of 34 turns asked the model twice).
- Generic for every scenario: no scenario text changes, only which lines are allowed.

## Capabilities

### New Capabilities

### Modified Capabilities
- `ai-conversation`: the patient never says one of his earlier lines again in the same conversation.

## Impact

- `Tools/AiServer/engine.py` (`_actor_reply` after the retry, fallback choice). Owner: Liam.
- Unity, scenes: none.
- Fallback lines are existing scenario texts; no new texts, nothing new for the content expert.
