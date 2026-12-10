# Tasks

## 1. Playthroughs

- [x] 1.1 `tests/run_playthroughs.py`: run a playthrough with the engine, expectations as functions, `--only`, `--repeat`, `--report`, `--offline`
- [x] 1.2 `tests/playthroughs.json`: rounds 1 to 3, 4b to 4e of the checklist, escalation, critical error
- [x] 1.3 `--offline` run in the fast checks; live run with Ollama (`qwen3.5:9b`) and a report

## 2. Session report

- [x] 2.1 `tools/session_report.py`: one or more transcripts to Markdown, `--latest N`, `--out`
- [x] 2.2 Verify on sessions made by the playthroughs

## 3. Checks

- [x] 3.1 Document both tools in `Tools/AiServer/README.md` and `ARCHITECTURE.md`
- [x] 3.2 `openspec validate --all --strict` passes
- [x] 3.3 No Unity code: no compile check needed. Not tested on the Quest 3 (server tools)
