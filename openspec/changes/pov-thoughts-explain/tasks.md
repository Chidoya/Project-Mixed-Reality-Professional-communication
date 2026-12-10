# Tasks

## 0. Before building
- [ ] 0.1 Archive `patient-view-follows-day` and `handover-gives-context` (they own the current inner voice). Liam chose
      2026-12-10 to build first; archive them before this change

## 1. Content (Liam, `Assets/Hospital/Data/PatientPov`)
- [x] 1.1 `InnerThoughts.json`: `reaction_priority`, `mistakes`, one reaction per label that is clear in a sentence,
      needs per worry (neutral, birthday, dog, wife_dementia, losing_leg) and phase (B1, B2, B3); B1 = the existing need
      lines; needs say what he misses, never an action
- [x] 1.2 `gen_inner_voice.py` reads `InnerThoughts.json`, writes `thought_reaction_<label>.wav` and
      `thought_need_<worry>_<phase>.wav`, prints the lengths and warns when a reaction plus a need can exceed 8 s

## 2. Unity (Liam, `Assets/Hospital/Scripts/PatientPov`, `Assets/Hospital/Editor`)
- [x] 2.1 `InnerVoiceLines`: `Reactions`, `Needs`, `ReactionPriority`, `Mistakes`, `Gap`, `MaxSeconds`; lookups
      `GetReaction(labels)` and `GetNeed(worry, phase)`
- [x] 2.2 `InnerVoice`: listen to `AiNpc.TurnApplied`; choose A and B as in the design (skip A without a new turn, no B
      repeat within a phase unless A was a mistake); play A, gap, B with the subtitle; stop on leaving the view; no
      emotion thoughts; `LastReaction`, `LastNeed` for tests
- [x] 2.3 `PatientPovSetup` fills the asset from `InnerThoughts.json` (`InnerVoice` finds the `AiNpc` in the scene); rebuild Prototype1
      (`Prototype1SceneBuilder.BuildScene`)

## 3. Tests
- [x] 3.1 EditMode: the choice (priority, mistake wins, no labels, no new turn, same phase, new phase, mistake repeats
      B, neutral day names no worry)
- [x] 3.2 Play mode smoke test (patient view): Y before the first turn plays the B1 need; after a scripted `jargon` turn
      the reaction plays first; Y again without a turn plays nothing; leaving the view stops the thought
- [x] 3.3 Data check: every need for every worry and phase has text and a clip; no need line contains "you should",
      "tell him", "ask him" or other instructions; no neutral line names a worry

## 4. Wrap up
- [x] 4.1 `ARCHITECTURE.md`: patient view section (inner thoughts: reaction and need, data file, generator)
- [x] 4.2a ROADMAP row 26 and Notion "Roadmap 26"
- [ ] 4.2b Content expert reviews all reactions and needs
- [ ] 4.3 After the playtest: decide whether the Guide on the clipboard can say less (overlap with B)
- [x] 4.4 `openspec validate --all --strict`; batchmode compile check; EditMode 18/18, `RunPatientDayLive`,
      `RunScenario1Patient` and `RunPatientPovPlayThrough` pass; NOT tested on the Quest 3
