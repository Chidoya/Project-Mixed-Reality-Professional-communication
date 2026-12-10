# Tasks

## 1. AI server (Liam, `Tools/AiServer`)
- [x] 1.1 `days.worries.*.observation` and `forbidden_in_observation`; `handover_state` per mood and body and
      `handover.state_template`
- [x] 1.2 `Engine.handover_of`: intro, state, day lines, observation, closing (5 to 7); night notes get the observation
- [x] 1.3 `test_handover.py`: all days, observation present, no forbidden words, night notes agree

## 2. Unity (Liam, `Assets/Hospital`)
- [ ] 2.1 `InnerVoiceByWorry.json`: one need line per worry, played first; regenerate clips with `gen_inner_voice.py`
- [ ] 2.2 Rebuild Prototype1; `RunShiftBriefing` expects 5 to 7 lines; patient view smoke test checks the first line

## 3. Wrap up
- [x] 3.1 `ARCHITECTURE.md` (briefing section and patient view section)
- [ ] 3.2 ROADMAP row; content expert reviews the observations, the state sentences and the needs
- [ ] 3.3 Archive `shift-handover` before this change (the MODIFIED handover requirement needs the `shift-briefing`
      spec)
- [ ] 3.4 `openspec validate --all --strict`; batchmode compile check; not tested on the Quest 3
