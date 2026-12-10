# Tasks

## 1. AI server (Liam, `Tools/AiServer`)
- [x] 1.1 `rules.understood` in the scenario: acknowledgment note per mood, minimum effect; markers on the discharge
      persona lines
- [x] 1.2 `engine.py`: flag `knows_why`, one actor note, too early at half effect for this label, demand lines left
      out after the flag
- [x] 1.3 `debrief.py`: moment "He understood why he has to stay"
- [x] 1.4 Offline test (flag once, note once, half effect, demand gone) and the existing fast tests
- [x] 1.5 Live playthroughs per mood (`--repeat 3`): acknowledgment after the explanation, no later discharge demand

## 2. Wrap up
- [x] 2.1 `ARCHITECTURE.md`: the flag and the data
- [ ] 2.2 ROADMAP row; content expert reviews the acknowledgment notes
- [ ] 2.3 `openspec validate --all --strict`; no Unity change (no compile check needed); not tested on the Quest 3
