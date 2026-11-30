# Tasks

## 1. Verify the documented behaviour

- [x] 1.1 Run the Python tests `Tools/AiServer/tests/test_v2_fixes.py` and `test_engine_rules.py` (no Ollama needed) and verify they pass (unsure transcription, student's name, refusing a discharge, trust and mood items)
- [ ] 1.2 Run the Play mode smoke tests `RunScenario1Patient`, `RunMemoryReplay` and `RunPatientPovPlus` and verify they pass; note that `RunMemoryReplay` may fail only on the known unstable GC check
- [ ] 1.3 Run `RunPrototype1` and verify the whole loop still passes after the merge (start, conversation, doctor, Try again, Finish shift) (run by Liam on his laptop, needs the AI server)
- [ ] 1.4 Where a test or play-through shows behaviour that differs from the delta specs, correct the delta spec (not the code) and re-run `openspec validate document-scenario1-v2 --strict`

## 2. Documentation and check

- [x] 2.1 Check that `ARCHITECTURE.md` sections 21, 21.1 and 22 match the delta specs (no code changed, so no new sections) and fix any mismatch
- [ ] 2.2 Run the Unity batchmode compile check and verify `build.log` has no compiler errors; state in the report that nothing was tested on the Quest 3

## Workflow follow-up

- Archive the change with `/openspec-archive-change` so the main specs are updated.
- Set roadmap item 1 to `klaar` in `openspec/ROADMAP.md` and "Roadmap 1" to Done in Notion.
