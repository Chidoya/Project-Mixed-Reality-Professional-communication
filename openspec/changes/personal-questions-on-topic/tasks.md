# Tasks

## 1. Label test

- [x] 1.1 `tests/run_label_tests.py`: a line may have `"off_topic": true|false`; a mismatch is a problem
- [x] 1.2 `tests/disappointed_patient.jsonl`: "What did you do for a living, before all this?" (expect
  `asked_open_question`, off_topic false), "Do you have grandchildren?" (off_topic false, allow `asked_open_question`),
  "Did you see the football match last night?" (off_topic true)
- [x] 1.3 Run the label test BEFORE the change and note the result (baseline)

## 2. Engine

- [x] 2.1 Classifier instruction (design decision 1): tried, reverted (side effect), see design
- [x] 2.2 `about_him_words` in `labels_common.json`, guard in `_classify` (design decision 2)

## 3. Tests

- [x] 3.1 FakeLlm test (`tests/test_personal_questions.py`): the model says off_topic for the job question -> the turn is
  not off topic, no penalty, labels kept; the football question stays off topic; an unsafe sentence about his family
  stays unsafe
- [x] 3.2 Label test again (compare with 1.3), playthrough "round4c he talks about his job when asked": 39/43 -> 41/43
  (the 2 wrong were already wrong: insults also labelled dismissive), round4c 3/3
- [x] 3.3 All server tests

## 4. Docs and check

- [x] 4.1 `ARCHITECTURE.md` section 45: cause and fix
- [x] 4.2 Unity batchmode compile check (no C# changes expected): 0 errors
- [ ] 4.3 Not tested on the Quest 3 by Claude: Liam asks the patient about his work over Quest Link
