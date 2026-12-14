# Tasks

## 1. Engine

- [x] 1.1 `engine.py` `_actor_reply`: when the retry still repeats, drop the repeated sentences; nothing real left ->
  `return None` (fallback) with the note "still repeats: fallback line" (design decision 1)
- [x] 1.2 Fallback line choice skips lines he already said, else the least recent (design decision 2)

## 2. Tests

- [x] 2.1 New `tests/test_no_repeats.py` (FakeLlm, no Ollama): the model returns the same earlier line twice -> the
  reply is a line not said before; a reply with one repeated and one new sentence keeps the new one; replay the 2026-12-14
  lines ("It feels pointless...", "I can see more of the room now.") -> never said twice
- [x] 2.2 Run the existing server tests (`tests/test_quick_fixes.py`, `tests/test_playtest_2026_12_14.py`,
  `tests/test_natural_replies.py`)
- [x] 2.3 With Ollama: `tests/run_playthroughs.py`; check in the session files that no reply of 4+ words is said twice
  and count the fallback turns. Result 2026-12-14: 20 sessions, 66 replies, no line said twice, 1 fallback turn;
  4 playthroughs fail, the same 4 also fail on `stand-2026-12-14` (not caused by this change)

## 3. Docs and check

- [x] 3.1 `ARCHITECTURE.md` section 45 (Playtest-feedback 2026-12-14): the cause and the fix
- [x] 3.2 Unity batchmode compile check (no C# changes expected): 0 errors, 2026-12-14
- [ ] 3.3 Not tested on the Quest 3 by Claude: Liam tests over Quest Link
