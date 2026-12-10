# Tasks

## 1. Scenario data (Liam, `Tools/AiServer`)
- [x] 1.1 Case, Patient file, handover intro, persona, facts, debrief texts: infected right knee replacement (see design)
- [x] 1.2 `labels.jargon` and `stt_vocabulary`: knee terms; "knee replacement" stays allowed
- [x] 1.3 Night notes, handover lines, clue key: dinner last night instead of breakfast; tray in 1A stays
- [x] 1.4 Age 51 everywhere, persona without "older man"
- [x] 1.5 Fast test: no "breakfast" in reports, no "shin"/"cellulitis", one age; `test_handover.py`,
      `test_engine_rules.py`, label test for the knee sentences; live playthrough: he names his knee

## 2. Unity (Liam)
- [ ] 2.1 Check the dressing of Patient X in 1A; move it to the right knee if it sits on the shin; rebuild Prototype1
- [ ] 2.2 Regenerate clips that name the infection (inner voice, debrief) with the existing tools

## 3. Wrap up
- [x] 3.1 `ARCHITECTURE.md`: note the case facts in the section of the patient file
- [ ] 3.2 ROADMAP row; content expert reviews the medical lines and the jargon list
- [ ] 3.3 `openspec validate --all --strict`; batchmode compile check if Unity changed; not tested on the Quest 3
