# Tasks

## 1. AI server (Liam, `Tools/AiServer`)
- [x] 1.1 `disappointed_patient.json`: `sbar` (S, B, A, R rows) and `sbar` rows in the day parts (bodies, starts,
      persons)
- [x] 1.2 `engine.py`: collect the day's `sbar` rows; `meta_for` sends `sbar` with the day merged in (`chart` stays)
- [x] 1.3 `test_engine_rules.py`: four sections, diagnosis in S, pain 7/10 on a high pain day, no status without a day,
      no worry or person words, fall risk and hearing rows

## 2. Unity (Liam, `Assets/Hospital`)
- [x] 2.1 `AiTalkData.cs`: `AiSbar`, `AiSbarSection`, `AiSbarRow`
- [x] 2.2 `PatientFilePage`: render the two blocks per side, `Side`, `TurnOver()`, `Text` with all rows; fallback to
      the running text
- [x] 2.3 `PatientFilePageSetup`: letter bars, headers, bodies and the side button; rebuild Prototype1

## 3. Tests and wrap up
- [x] 3.1 EditMode: rendering of both sides from a meta, turn over, fallback without `sbar`
- [x] 3.2 Play mode: `RunPrototype1` check that the Patient page shows S/B, turns to A/R and the page count
      stays 4 (existing `RunPrototype1` page checks keep passing)
- [x] 3.3 `ARCHITECTURE.md` section 38, ROADMAP row 27, Notion
- [ ] 3.3b Content expert reviews the SBAR rows (all written by Claude, fictional)
- [ ] 3.5 Quest 3: readability of both sides in the headset (not tested yet)
- [x] 3.4 `openspec validate --all --strict`; batchmode compile check; not tested on the Quest 3 unless stated
