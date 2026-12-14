# Tasks

## 1. Data

- [x] 1.1 `disappointed_patient.json` `days.worries.losing_leg`: new observation, "brother" in
  `forbidden_in_observation`
- [x] 1.2 `tests/playthroughs.json`: round2 closed questions expects "knee" in the opening

## 2. Tests

- [x] 2.1 `tests/test_handover.py` (all days pass, the old note would now fail on "brother")
- [x] 2.2 Playthrough "round2 afraid day: closed questions keep the brother hidden" with Ollama: 3/3
- [x] 2.3 All server tests (`test_engine_rules.py` required the brother in the note: updated)

## 3. Docs and check

- [x] 3.1 `ARCHITECTURE.md` section 45: the change of the note
- [x] 3.2 No Unity change (compile check of this branch: 0 errors); not tested on the Quest 3 by Claude
  (Liam reads the night notes of an afraid day on the clipboard)
