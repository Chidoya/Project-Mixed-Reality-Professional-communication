# Design

## Decisions

1. Observation: "He kept staring at his leg and asked how bad the infection really is." It still points to the leg
   and his fear (an open question finds it), without the brother.
2. `forbidden_in_observation` of `losing_leg` gets "brother"; `tests/test_handover.py` already fails a day whose
   handover or night notes contain a forbidden word.
3. `tests/playthroughs.json` round2 closed questions: `opening_contains` "knee" (the opening since roadmap 22:
   "Nurse... is something wrong with my knee? Nobody tells me anything.").
4. The other worries also mention a hint (the date, his house, Anna): kept, they do not tell the worry.

## Data

Only the scenario JSON and the playthrough file.
