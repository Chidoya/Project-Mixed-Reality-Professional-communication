# Proposal

## Why

In the playthrough "round4c he talks about his job when asked" (2026-12-14, fails on `stand-2026-12-14` too) the
nurse asks "What did you do for a living, before all this?". The classifier marks it `off_topic`, so its labels are
dropped, the patient refuses ("I just want to lie here. Not that.") and tension and trust get the off-topic penalty.
Showing interest in the person is good communication with every patient, and the day's person (baker, bus driver, ...)
can only come up through such a question (roadmap 42).

## What Changes

- The classifier instruction says that a question or remark about the patient himself (his life, work, family, home,
  pets, hobbies) is never off topic.
- A rule in Python backs it up: when the sentence speaks to him ("you", "your") and has one of the life words of
  `labels_common.json` (`about_him_words`), `off_topic` is set back to false before the labels are dropped, with a note.
  Small talk without such a word ("Did you see the football last night?") stays off topic.
- The label test can check `off_topic` (`"off_topic": false|true` in a line of the jsonl) and gets three lines.

## Capabilities

### New Capabilities

### Modified Capabilities
- `ai-conversation`: questions about the patient's own life are part of the conversation.

## Impact

- `Tools/AiServer/engine.py` (`_classify`), `Tools/AiServer/labels_common.json` (`about_him_words`),
  `Tools/AiServer/tests/run_label_tests.py`, `tests/disappointed_patient.jsonl`. Owner: Liam.
- Unity, scenes: none.
- The word list is generic (not about this case); no patient texts change. The word list can be reviewed by the content
  expert, nothing else.
