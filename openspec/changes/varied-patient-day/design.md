# Design

## Context

The scenario file `Tools/AiServer/scenarios/disappointed_patient.json` holds one fixed persona, opening, bands, phases
and labels. Unity reads the briefing before any session through `GET /scenarios/{id}/meta` (`ScenarioBriefing` on the
clipboard) and starts the talk later with `POST /session/start`. So the day must be known before the session exists.

## Goals / Non-Goals

**Goals:** all day content in the scenario JSON; the engine stays generic (any scenario can get `days`); a day is
reproducible in tests.

**Non-Goals:** a mood that changes during the talk (C3), a debrief text per day (D1),
other scenarios.

## Decisions

1. **Days as data in the scenario JSON.** A new optional block:
   ```json
   "days": {
     "moods": {
       "sad":    { "weight": 1, "opening": {...}, "persona_extra": [...], "band_emotions": {...},
                   "label_effects": { "offered_alternative_connection": {"tension": -8, "trust": 8} },
                   "final_labels_any": ["motivated_small_step", "offered_alternative_connection"],
                   "night_notes": ["Refused breakfast."], "room_clues": ["breakfast_untouched", "curtains_closed"],
                   "rubric_feedback": { "1": {...} } },
       "afraid": { ... }, "angry": { ... }
     },
     "bodies": {
       "nauseous": { "weight": 1, "facts": ["I feel sick to my stomach"], "declines": ["give_water"],
                     "night_notes": ["Nauseous since 5 am."] },
       "bad_night": { ... }, "high_pain": { ... }, "fine": { ... }
     },
     "worries": {
       "dog": { "weight": 1, "hint": "I keep thinking about home.",
                "fact": "my dog Max is alone at home and nobody feeds him",
                "help": "arranges someone to look after his dog (a neighbour, family)",
                "help_example": "Shall I call your neighbour so someone feeds Max today?",
                "stt_vocabulary": ["Max", "neighbour"], "night_notes": [] },
       "birthday": { ... }, "wife_dementia": { ... }, "losing_leg": { ... }
     }
   }
   ```
   The engine applies a day as an **overlay** on a copy of the scenario data when the session starts: opening replaced,
   persona lines appended, label effects merged, the condition of the last non-terminal phase gets the mood's
   `final_labels_any`, band `allowed_emotions` replaced per band name. *Alternative:* one scenario file per mood. Rejected:
   triples the content and the rubric, and teammates would have to keep three files in sync.
2. **The hidden worry as a locked fact and one generic label.** The worry's `fact` is added to `facts` with a new tier
   `worry` (unlock when `asked_open_question` or `named_emotion` was ever used AND trust >= 45, both numbers in
   `fact_tiers`). Before that the persona gets only the `hint` line ("you may hint, but never say what it is"). A new
   scenario label `helped_with_worry` has a description that the engine fills per day from `help` and `help_example`, so
   the classifier knows what counts today. It is added to the final phase's `labels_this_turn_any` on every day and has a
   bigger effect than `offered_alternative_connection` when the worry is not the birthday. On a birthday day the worry
   help is the video call itself, so the old path still works. The session marks `worry_discovered` when the worry fact
   is unlocked (and once the actor really used it, through `facts_used`). The `BirthdayCard` also opens on
   `helped_with_worry`. *Alternative:* one label per worry. Rejected: the classifier would see four labels where only one
   can be right, and mislabel more.
3. **The day is drawn by the meta call and passed back at start.** `GET /scenarios/{id}/meta?day=random` (or
   `?day=angry+nauseous+dog`) returns the meta with the day's notes added to the case text, plus `day: {mood, body, id,
   room_clues}`. Unity keeps that `day.id` and sends it as `day` in `/session/start`. Without `day` the start draws one
   itself (old clients still work), `day=none` uses the plain scenario. Unity sends the previous worry as `avoid_worry`,
   so Try again never draws the same worry twice in a row. The case lines that depend on the mood ("feels useless and
   wants to stay in bed") come from the mood's `case_today` line, and the goal line about the birthday becomes "Find
   out what worries him most today and look for a way to help" on every day. *Alternative:* a session created in the lobby.
   Rejected: sessions would start before the shift and change the timers and logs.
4. **New labels only when needed.** Afraid needs `reassured` (calmly says what happens and that he is safe); angry uses
   the existing common labels `apologized_sincerely` and `named_emotion` ("I understand you are frustrated"). `reassured`
   is added to `disappointed_patient.json` with a description and example, so the classifier knows it on every day;
   its effect is small on sad and angry days and large on afraid days (`label_effects`).
5. **Rubric stays the same items and max score (18).** Only the feedback texts of item 1 ("Erkent zijn verdriet") get a
   per-mood version through `rubric_feedback`, so the debrief does not talk about sadness on an angry day.
6. **Room clues in Unity are a list of ids.** `PatientDayClues` (Liam, `Assets/Hospital/Scripts/PatientPov/`) shows or
   hides child objects named after the clue ids (`breakfast_untouched`, `tray_pushed_away`, `curtains_closed`,
   `lamp_on`), built once by `PatientPovSetup`. Unknown ids are ignored with a warning. The forced day is an inspector
   field on `AiTalkSettings` (`Force Day`, empty = random).
7. **Logging.** The session keeps `day` and `worry_discovered`; `transcript()` and the debrief result include it.

8. **The birthday is only a worry (playtest 2026-12-07).** The base persona, facts, phases, bands and case lines no
   longer push the granddaughter's birthday; on every day only one neutral fact (tier `asked`) knows it is her birthday
   and that the card on the nightstand is from her, so a student who asks about the card gets an answer. The birthday
   worry adds the rest (persona line, the call fact). The tone of speech moves from the base persona to each mood
   (sad: slow and flat; afraid: quick, asking; angry: short and sharp). The `Today:` case line comes from the mood only
   and names no worry. Unity props (card, photo, balloon) and the debrief texts stay as they are (D1 is out of scope).

## Risks / Trade-offs

- [The 4B model plays the angry mood too hard (shouting, swearing)] → persona line "you never swear, you stay polite",
  Angry only allowed in HIGH and VERY_HIGH bands, and a Tools/AiServer test that runs 5 angry turns and checks the reply
  rules.
- [Afraid day becomes too easy or too hard] → `test_conversation_length.py` runs a good path per mood and checks it
  still needs at least 10 turns.
- [Unity starts the session without fetching meta first (old scenes)] → the server draws a day itself, so nothing breaks;
  only the clipboard notes are missing.

- [The 4B model blurts out the worry too early or never] → the fact is not in its list before the unlock, only the hint;
  a live test per worry checks that closed questions never reveal it and an open question at trust 50 does.
- [`helped_with_worry` is too broad (any kind offer)] → the per-day description and example, `drop_if_any` for walking,
  and label tests per worry in `tests/disappointed_patient.jsonl`.

## Open Questions

- Weights of the moods (equal for now) can be tuned after a playtest without changing code.
