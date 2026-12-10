# Proposal

## Why

Liam could not keep up with testing: seven changes waited for a manual test in the headset (2026-12-10). Most checks on
`docs/checklist_roadmap5.md` are about what the AI patient says and when (opening, hidden worry, accepting a drink, the
debrief title), not about what you see. Those can run without a person. And after a playtest the session logs in
`Tools/AiServer/sessions/` are long JSON files nobody reads.

## What Changes

- **Scripted playthroughs** (`Tools/AiServer/tests/run_playthroughs.py` + `tests/playthroughs.json`): a forced day, the
  student's lines, optional bedside events and expectations per playthrough, played with the real model. One per round
  of the manual checklist (rounds 1 to 3, 4b to 4e) plus escalation and the critical error. `--repeat N` because the model
  is not fixed, `--report` writes a readable Markdown report with every transcript.
- **Session report** (`Tools/AiServer/tools/session_report.py`): turns one or more `sessions/*.json` into a short
  Markdown summary (day, how it ended, worry found and told, actions, mood shifts, trust and tension per turn, debrief score).
- The manual checklist keeps only what needs a person in the headset.

## Capabilities

### New Capabilities
- `test-tools`: automatic playthroughs and readable session reports for the AI conversation.

### Modified Capabilities
- None.

## Impact

- Server tools only (Liam): `Tools/AiServer/tests/`, `Tools/AiServer/tools/`. No Unity scene, no game code.
- No content review needed: the playthrough lines are test input, the expectations copy the existing checklist.
