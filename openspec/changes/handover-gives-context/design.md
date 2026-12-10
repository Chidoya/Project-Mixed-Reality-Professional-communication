# Design

## Context

`Engine.handover_of` builds the handover from `handover.intro`, the day's mood, body and start lines and
`handover.closing`; it never reads `days.worries`. The night notes on the clipboard come from the mood and body. The
inner voice per worry lives in `InnerVoiceByWorry.json`, copied into `InnerVoiceLines.asset` by `PatientPovSetup`.

## Decisions

### Observation, not the worry
`days.worries.<id>.observation` holds one line. It describes behaviour the night nurse saw (a question, a look, a name
mentioned), never the fact. A list `days.worries.<id>.forbidden_in_observation` (e.g. "dementia", "alone", "fed")
makes the test explicit per worry. Names (Anna, Max, Emma) MAY appear: hearing a name is a clue, not the worry.

### Order of the handover
intro (who, why he stays) -> state sentence (mood + body in one line) -> mood/body/start lines -> observation ->
closing. 5 to 7 lines. The state sentence comes from `days.moods.<id>.handover_state` and
`days.bodies.<id>.handover_state` joined in one template (`handover.state_template`).

### Night notes
The observation is appended to the night notes of the drawn day, so the clipboard, the handover and Replay handover
agree.

### Inner voice says the need
`InnerVoiceByWorry.json` gets one "need" line per worry, played first when the player enters the patient view; the
emotion lines stay after it. Clips with the existing `gen_inner_voice.py`.

## Data

Scenario JSON for the observation, state sentence and forbidden words; `InnerVoiceByWorry.json` for the needs.

## Testing

`test_handover.py`: every day of 4 worries x moods x bodies x starts: 5 to 7 lines, the observation of that worry is
there, none of its forbidden words, the night notes contain it. `RunShiftBriefing` checks 5 to 7 lines.
`PatientPovPlus` smoke test: the first inner line is the need of the forced worry.
