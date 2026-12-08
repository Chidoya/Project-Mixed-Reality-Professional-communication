# Tasks

## 1. Server

- [x] 1.1 Detect the offered action from the `actions` block (keywords, negation guard) and add `offered_action`/`accepts` to the turn result; verify with tests in `tests/test_engine_rules.py` ("Shall I help you sit up?" = sit_up, "I won't make you sit up" = none)
- [x] 1.2 `ActorOutput.accepts` + prompt line only when an action is offered; Python overrides (body declines, VERY_HIGH band, reply says no); verify with a live test: offer water on a nauseous day gives `accepts: false`, on a fine day after trust 50 gives `accepts: true`
- [x] 1.3 `apply_event` returns a reaction line, the server adds audio; actions do not change tension or trust; verify with a test that the event is logged with `kind: event` and the debrief score is unchanged
- [x] 1.4 `disappointed_patient.json`: `actions` and `events` for `give_water` and `helped_sit_up`; update `Tools/AiServer/README.md`

## 2. Unity

- [x] 2.1 `AiTurn` gets `offered_action` and `accepts`; `AiTalkClient.SendEvent` returns the reaction with audio and `AiNpc` plays it; verify with an EditMode test that parses a turn with `accepts`
- [x] 2.2 `BedsideActions`, `WaterCup` (cart with a cup in room 1A, locked grab, hand trigger) and the sit-up button with the `Sitting` pose on the edge of the bed, built by `BedsideActionsSetup` (from `LiamPrototype1Setup`); verify in Play mode with the XR simulator that the cup is locked before an offer and works after one
- [x] 2.3 Reset on Try again; verify in the Play mode smoke test (sit up, Try again, patient lies down, button gone)
- [x] 2.4 Play mode smoke test `RunBedsideActionsLive` with the real AI server: offer to sit up until he accepts, the button shows, sitting up sends `helped_sit_up` once and he reacts with his voice (water with a real grab: headset test)
- [x] 2.5 Update `ARCHITECTURE.md` (bedside actions) and `Status` in `CLAUDE.md`

## 3. Checks

- [x] 3.1 `openspec validate --all --strict` passes
- [x] 3.2 Batchmode compile check without errors; say explicitly whether it was tested on the Quest 3 (grabbing the cup needs a real headset test)

## Workflow follow-up

- Update roadmap item 5 (Status, Change); archive after Liam's test.
