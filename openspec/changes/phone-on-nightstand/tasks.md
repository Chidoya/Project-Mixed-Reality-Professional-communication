## 1. Server

- [x] 1.1 Scenario JSON: `actions.video_call` offer words and `offer_text` (phone, no tablet), `events.video_call`
      description, new `events.answered_phone` (description, 3 reactions, no effect of its own)
- [x] 1.2 `engine.apply_event`: `answered_phone` marks the last unhandled `phone_ring` interruption handled, applies its
      `handled_effect` once, clears it when pending
- [x] 1.3 `tests/test_patient_phone.py`: offer phrases without "video" give `offered_action` `video_call`; no prompt text
      contains "tablet"; `answered_phone` after a ring = handled once (also late, never double); all server tests green
- [x] 1.4 `test_conversation_length.py`: lines that bring a tablet speak of his phone

## 2. Unity

- [ ] 2.1 `BedsideActionsSetup`: tablet removed; the phone as a `HandOverItem` on the nightstand of 1A (body, screen as
      `OnWhenDone`, hint), bindings `video_call` and `answer_phone`
- [ ] 2.2 `BedsideActions`: remember which binding unlocked an item and send its event; unlock `answer_phone` on a
      `phone_ring` interruption
- [ ] 2.3 `PatientPresenceSetup` / `PatientPresence`: no own phone prop or nightstand spot; borrow the phone item for
      `on_phone` (in hand, back home after the opening)
- [ ] 2.4 `InterruptionSounds`: the ring plays from the phone
- [ ] 2.5 Rebuild Prototype1 (Unity closed)

## 3. Tests and docs

- [ ] 3.1 Smoke tests: `RunPatientPresence` checks the phone (on the nightstand on a lying day, in hand then nightstand
      on `on_phone`, locked, unlocked after a yes, screen on after the hand-over); a ring unlocks it
- [ ] 3.2 EditMode test for `BedsideActions`: two bindings on one item send the event of the binding that unlocked it
- [ ] 3.3 ARCHITECTURE.md (bedside actions and patient presence: the phone instead of the tablet), ROADMAP 50, STATUS
- [ ] 3.4 Batchmode compile check; not tested on the Quest 3 until Liam plays it over Quest Link
