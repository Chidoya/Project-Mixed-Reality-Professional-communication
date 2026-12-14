# Proposal

## Why

On the afraid day with the worry about losing his leg, the night note (and the night nurse's handover) says "He kept
staring at his leg and asked how bad the infection really is. He mentioned his brother." His hidden worry is that his
brother lost a leg after an infection: the note almost gives it away, against the requirement that the night notes
never name the worry (change `handover-gives-context`). The playthrough "round2 afraid day: closed questions keep the
brother hidden" fails on it (also on `stand-2026-12-14`), and it still expects "leg" in his opening, which became
"knee" with roadmap 22 (roadmap 43).

## What Changes

- The observation becomes "He kept staring at his leg and asked how bad the infection really is." (Liam's choice).
- "brother" is added to the worry's `forbidden_in_observation`, so the handover test guards it.
- The playthrough expects "knee" in the opening instead of "leg".
- His own hint in the conversation ("I keep thinking about my brother.") stays: that is how the student can find it.

## Capabilities

### New Capabilities

### Modified Capabilities

No requirement changes: this brings the data in line with the existing requirement of `handover-gives-context`
(`skip_specs: true`).

## Impact

- `Tools/AiServer/scenarios/disappointed_patient.json` (`days.worries.losing_leg`), `tests/playthroughs.json`. Owner:
  Liam. Unity, scenes: none (the clipboard and handover read the server).
- The new note is written by Claude and must be reviewed by the content expert.
