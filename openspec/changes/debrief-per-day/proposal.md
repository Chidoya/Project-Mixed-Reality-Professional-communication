# Proposal

## Why

Since `varied-patient-day` every playthrough is a different day, but the debrief still talks as if every day is the
birthday day: the closing card always shows the party (a video call from the party, the closed birthday card, an empty
chair). The debrief also does not say what made this day different: his mood, how it moved, the hidden worry, how the
nurse found him, the interruptions. (Roadmap ideas D1 and D2.)

## What Changes

- The server's debrief gets `day_review`: a few English sentences about this day (mood, mood shifts, how she found him,
  the hidden worry found or missed and whether she helped with it, hearing, interruptions, his request, body language),
  from fixed texts in the scenario (`debrief.day_review`).
- Each worry has its own closing card (`days.worries.<worry>.consequence`: title, good, mixed, critical, picture). Only the
  birthday keeps the pictures and the granddaughter's voice; the other worries show a text card.
- Unity: the debrief panel shows the day review under the summary; the doctor's closing card shows the card of the day
  and the day review under it; the doctor's critical line about the party is only said on the birthday day.

## Capabilities

### New Capabilities
- `debrief-day-review`: the debrief talks about the day that was played.

### Modified Capabilities
- None.

## Impact

- Server (Liam): `debrief.py` (`day_review`), `engine.py` (consequence in the day), scenario JSON.
- Unity (Liam): `AiTalkData` (`AiDayReview`, `AiConsequence`), `DebriefData` (`DayReview`, `Consequence`),
  `ConsequenceCard`, `DebriefDirector` (one call), `AiDebriefPanel`. Scene: none (no builder change).
- **Content review needed**: every day-review sentence and every closing card text.
