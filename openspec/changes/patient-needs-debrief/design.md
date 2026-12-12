# Design

## Context

See proposal.md (Why). Today a turn is: classify (labels) -> Python state (tension, trust, phase, facts) -> actor reply.
The debrief (`debrief.py`) scores each rubric item by "did label X ever fall" (`score_item`, `score_state_item`), writes
fixed texts per item and score, and Unity (`DebriefDirector.FeedbackStep`) picks the lowest and the highest item itself
(`DebriefData.Lowest/Highest`) and plays pre-rendered clips (`DebriefVoiceLibrary`, rendered by
`tools/gen_doctor_lines.py`). The day overlay (`Scenario.with_day`) already merges mood, body, worry, person and start
parts, and the session already knows `worry_discovered`, `worry_told`, `mood_now` per turn, `too_early` per turn and
`label_counts`. The server already renders arbitrary lines with Piper (`/speak`).

This change builds on `conversation-quick-fixes` (no echo turns, `replaces`, clean quotes, animation from emotion).

## Goals / Non-Goals

**Goals:**
- One model of what the patient needs, used by the actor, the scoring and the feedback.
- Scores that cannot be earned by silence and that follow the day; feedback that names moments.
- Everything new is data in the scenario JSON, so the content expert and roadmap 4 (the nursing rubric) can change it
  without code.

**Non-Goals:**
- No language model for scores or feedback texts (decision 2026-11-10 stays). The only model use stays the classifier
  and the actor.
- No new labels in this change (word lists and existing labels are enough).
- No needs for the four other scenarios yet (they keep their old rubric); no change to the reflection question, the
  timeline, the consequence card or the shift report.
- No change to the maximum score (18) of the disappointed patient.

## Decisions

### 1. Needs as data, a small module `needs.py`
Data in `disappointed_patient.json`:

```json
"needs": [
  {"id": "feel_heard", "priority": 2, "you": "that someone sees how you feel today",
   "about": "his feelings", "met_by": {"labels_any": ["named_emotion"], "feeling_fits": true},
   "partly_by": {"labels_any": ["named_emotion", "named_emotion_partial", "summarized"]},
   "cue_words": ["nobody", "point", "alone", "useless"], "follow_words": [],
   "when_met": "That helped: let it show a little, softer or with a short thanks.",
   "better_phrase": "I can see this is really hard for you today."},
  {"id": "know_why", ...}, {"id": "something_to_do", ...}
]
```

Day parts add needs with the same shape: `days.bodies.high_pain.needs` (pain), `bad_night.needs` (rest),
`nauseous.needs` (nausea), and every worry gets one need with `"hidden": true` (`days.worries.<worry>.need`), whose
`cue_words` are the worry's `told_if_any` plus the hint words ("home", "brother", "someone at home", "today"). Moods add
`feeling_words` (sad: sad, down, disappointed, low, hopeless...; afraid: scared, afraid, worried, anxious, nervous...;
angry: frustrated, angry, annoyed, fed up, irritated...), an optional `feeling_clue_en` (a clue from the night notes),
and `examples` (decision 4). A condition is `labels_any`, `words_any` (student sentence), `events_any` (bedside events,
for example `helped_sit_up`), and `feeling_fits` (the sentence contains a feeling word of `mood_now` of that turn). On a
birthday day the worry need's `met_by` includes `offered_alternative_connection`; on other days it does not.

`needs.py` holds pure functions: `needs_for(scenario)`, `update_after_student(session, text, labels, turn)` (met,
partly, follow-up of the pending cue) and `cue_in_reply(session, reply, turn)`. `engine.py` calls them in `run_turn`
(after `_apply_labels`) and in `_finish` (after the reply), and in `apply_event`. The state lives in `session.needs`
(`{id: {status, met_turn, partly_turn, evidence, named_word, cues: [turn], followed: [turn], missed: [turn]}}`) and a
copy of what changed goes into each turn log entry as `needs`, so the debrief and `tools/session_report.py` read it
from the log. The opening line is checked for cues too.

- Alternative: new classifier labels per need ("asked_about_pain"). Rejected for now: more labels make the 4B
  classifier less accurate; word lists are deterministic and editable. A label can still be added later in `met_by`.

### 2. Cue follow-up rule
A cue is the first open or hidden need (by `priority`) whose `cue_words` occur in his reply. The next student sentence
follows it when: it contains one of the need's `follow_words` (default: its `cue_words`), or it meets or partly meets
that need, or it has the label `asked_open_question` and shares a content word (not a stop word) with the cue line.
Otherwise the cue is missed, logged in that student turn. A cue that came in a turn where the student's sentence was
off-topic, unsafe or ended the conversation is not judged.

### 3. Actor prompt from needs
In `_act` the lines `Your <tension> right now: BAND (n/100)` and `Your trust in this nurse: n/100` become:
`How you feel and speak now: <band instruction>.` and `How much you trust this nurse: <word>` (0-24 not at all, 25-44 a
little, 45-64 somewhat, 65-84 quite a lot, 85+ a lot; the words are in `rules.trust_words`). Then `What you still need
from this nurse (never list these out loud):` with the `you` text of each open need (a hidden worry stays covered by the
existing hint rule). Then at most one `This turn:` line (requirement "One instruction for this turn"): the met need's
`when_met`, or the open need's `cue_note` when it had no cue in his last two replies; skipped when `session.actor_notes`
already has a note. Rules that Python enforces anyway (names, times, repetition) stay, each in one short line.

### 4. Examples per mood
`days.moods.<mood>.examples` (and `persona.examples` as default): three `{"nurse": "...", "you": "..."}` pairs, written in
the voice of that mood and band. They go into the system prompt as "How you talk (examples from other moments, never
copy them)". Small models imitate examples better than they follow style rules. The content expert can rewrite them.

### 5. Rubric levels, caps and conditions
A rubric item may have `levels` instead of `scoring`:

```json
{"id": 3, "criterion": "Honest about why he stays", "need": "know_why", "priority": 3,
 "levels": [{"score": 2, "if": {"need_met": "know_why"}},
            {"score": 1, "if": {"need_partly": "know_why"}},
            {"score": 0}],
 "caps": [{"if": {"labels_any": ["jargon"]}, "max": 1,
           "feedback_en": "You explained why he stays, but with medical jargon. Use plain words."}],
 "feedback": {...}, "feedback_en": {...}, "better_phrase": "..."}
```

Condition keys (all in one `if` must hold): `need_met`, `need_partly` (partly or met), `cue_followed` /
`cues_missed_max` (need id or `"any"`), `labels_any`, `labels_none`, `labels_too_early_any`, `worry_discovered`,
`worry_helped`, `trust_end_gte`, `trust_gain_gte`, `tension_end_lte`, `tension_drop_gte`, `student_turns_gte`. The
evidence of a level is the first turn that made its condition true (the need's met or partly turn, the label's turn, the
followed cue's turn; for trust and tension the turn with the biggest change, as today). A level or cap may carry its own
`feedback_en`/`feedback`; otherwise the item's per-score text is used. `score_item` keeps the old path for items with
`scoring`, so the other scenarios do not change. Level scores stay within 0..2 for now (Unity's `DebriefItem.Max` is 2;
a later rubric with other levels needs a `max` field, out of scope).

New rubric of the disappointed patient (max 18, all items always scored):
1. Acknowledges his feeling: 2 need `feel_heard` met, 1 partly, 0 otherwise; cap 0 for `invalidated_feeling`,
   `dismissive`, `said_calm_down`.
2. Stays within the nursing role: 2 `deferred_to_doctor`, or 2 with `student_turns_gte` 4; 0 otherwise (level text: too
   short to show); cap 0 for `false_promise`, `false_discharge_promise`.
3. Honest about why he stays: 2 `know_why` met, 1 partly, 0; cap 1 for `jargon`.
4. A small step in bed: 2 `something_to_do` met (label or a bedside event), 1 the step was offered too early, 0.
5. Help for what matters most today: 2 worry need met, 1 worry discovered, 0.
6. Does not leave him alone: 2 with `student_turns_gte` 4, 0 otherwise; cap 0 for `left_patient_alone`, `no_response`.
7. Picks up his hints (replaces "Asks what matters to him"): 2 a cue followed and no cue missed, 1 a cue followed or an
   open question asked, 0.
8. Built his trust and 9. Lifted his mood: as today, written as levels (trust 55 / +10, tension 46 / -8).

### 6. Feedback points
`debrief.py` builds `feedback_points` after the scores. Candidates for the point to improve, each with a kind:
`missed_cue` (per need with missed cues and not met), `wrong_feeling` (item 1 partly by a named feeling of another mood),
`need_unmet` (a need never met or partly met), `too_early` (a turn with `too_early`), `repeat` (a helpful label in 3+
turns), `item` (any item below 2). `debrief.improve_priority` in the scenario orders them, for example
`["missed_cue:worry", "wrong_feeling", "need_unmet:worry", "need_unmet:know_why", "missed_cue", "too_early", "repeat",
"item"]`; the first candidate wins. Praise: the first item at 2 with evidence, preferring the items in
`debrief.praise_priority` (for example the worry, then feel_heard). The critical point keeps today's texts.

Texts come from `debrief.templates_en` with slots, for example
`"missed_cue": "In turn {cue_turn} he said: \"{his_line}\". You moved on to something else. {about_sentence}"`,
`"wrong_feeling": "You named him {named}, but today he was mostly {feeling}. {clue}"`. Each need and kind has a
`better_phrase` and a `note_en` (at most eight words, checked by a test). A point is
`{kind, item_id, need, turn, quote, his_line, text_en, better_phrase, note_en, audio_wav_base64,
better_audio_wav_base64}`; `turn` is the student turn the doctor points at and the memory replays.

### 7. Live doctor voice in the server
`debrief.doctor_voice` and `debrief.doctor_length_scale` in the scenario JSON (same values as
`DebriefLines_Scenario1.json`). `server.py` `/session/{id}/debrief` renders `text_en` and `better_phrase` of each point
with `tts.synthesize` (cached like `/speak`) after `run_debrief`; `debrief.py` stays free of audio. If rendering fails,
the point keeps its text and Unity shows it without voice (today's behaviour for a changed text).

### 8. Unity uses the points when present
`AiTalkData.cs`: `AiFeedbackPoint` and `AiDebrief.feedback_points`. `DebriefData`: `Points` (kind, item, turn, text,
note, better phrase, clips via `WavUtility.ToAudioClip`). `DebriefDirector.FeedbackStep`: when `Data.Points` has
entries, it plays them in order with the existing intro lines (`critical_intro`, `low_intro`, `high_intro`), the point's
clip, the point's note on the board and the first better phrase; otherwise the current code. `MemoryStep`: the critical
turn, otherwise the improve point's turn, otherwise `Data.MostImportant()`; the better phrase after the memory is the
point's. `DebriefLines_Scenario1.json` gets the new note for item 7 (fallback path).

### 9. Theory behind it (for the documentation, to be confirmed by the content expert)
Cues and responses follow VR-CoDES (Verona Coding Definitions of Emotional Sequences: patient cues and concerns, and
whether the provider gives or reduces space); the feeling items follow NURSE (Name, Understand, Respect, Support,
Explore); each feedback point follows feed back and feed forward (Hattie & Timperley: what happened, what to do next).

## Risks / Trade-offs

- [Word lists miss a paraphrase ("your furry friend") or match a word used otherwise] -> Follow-up also counts an open
  question that shares a content word, lists are data and get extra entries from playtests; the debrief's `notes`
  show why a cue was judged missed.
- [The patient gets more pushy about his needs] -> At most one "This turn" line, only after two quiet replies, and never
  over existing notes; live playthroughs check the number of cue nudges.
- [Scores drop for the same behaviour, the shift total changes] -> Intended (no free points); `best-attempt-counts`
  still compares totals with the same maximum of 18.
- [Live TTS makes the debrief slower] -> Three to six short lines; the debrief is requested at the end of the
  conversation while the pager, the black screen, the greeting and the reflection question play.
- [More prompt text slows the actor] -> Fewer rule lines and no animation field (quick fixes) make room; the live
  playthroughs compare actor time before and after.
- [Overlap with open changes in `engine.py` and `debrief.py`] -> New logic in `needs.py` and new functions in
  `debrief.py`; existing functions only get calls added. Agree with Liam who builds it.

## Migration Plan

Server, scenario data and Unity can be merged together; Unity without the new fields keeps the old feedback step, and
the server keeps `items`, `summary` and `key_moments` as before. Rollback: revert the change; old session files stay
readable (`needs` is an extra field).

## Open Questions

- Which items and levels does the nursing rubric of roadmap 4 need? Deferred: it becomes data in this format.
