# Design

## Context

See proposal.md (Why) for the evidence from the session logs. One student turn runs in `Engine.run_turn`
(`Tools/AiServer/engine.py`): classify (`_classify`, with one retry when the quote is not literal), filter labels
(`_filter_labels`), then either the off-topic/unsafe path (step 2: `sc.fallback_line()`), the critical path (step 2b:
the label's fixed `critical_reaction`), or the state update and the actor (`_act`, guarded by `_content_problem`).
`/turn/audio` in `server.py` transcribes first and already returns `{"retry": true}` for short or unsure transcripts,
which Unity turns into a local "say that again" (`AiTalkClient.SendAudio`, `AiNpc.Apply`). In Unity the open microphone
(`VoiceActivityTalk`, Jalil) is blocked while `AiNpc.IsSpeaking` plus `_afterPatientSeconds` (0.4 s), yet the opening line
still reached the server in 14 of 32 spoken turns.

The scenario's day (`Scenario.with_day`) lays mood, body, worry, person and start parts over the base scenario; new
per-day data in this change uses the same overlay.

## Goals / Non-Goals

**Goals:**
- Remove the concrete errors listed in the proposal with small, testable changes, mostly in Python and scenario data.
- Keep every scenario without the new keys working exactly as before.
- Measure the label quality before and after (baseline for `patient-needs-debrief`).

**Non-Goals:**
- No new conversation model, needs, cues or debrief changes (that is `patient-needs-debrief`).
- No new labels and no change in label effects (tension, trust).
- No model change (`qwen3.5:4b` stays, decision 2026-12-10).

## Decisions

### 1. Echo guard in the server, diagnosis in Unity
`/turn/audio` compares the transcript with the patient's own lines in `session.history` (the opening and his last two
replies). It is an echo when the normalized similarity (`_similarity`) is at least `echo_threshold` (config.json,
default 0.85) and the transcript has at least 5 words, or when the normalized transcript is contained in one of those
lines and has at least 5 words. The response is `{"echo": true, "transcript", "timings_ms"}`: no `run_turn`, nothing in
`session.turns`; the server counts it in `session.echoes` (list of `{time, transcript, line}`) which goes into the
saved transcript for diagnosis.

Unity: `AiTurn.echo` (new field). `AiTalkClient.SendAudio` returns a turn with `ignored = true` (like the retry path,
but without the fallback clip). `AiNpc.Apply` returns early for an ignored turn: no clip, no `TurnApplied` event (so
`ConversationRecorder` and the timeline never see it), status back to listening. `VoiceActivityTalk` logs a warning with
the time since the patient stopped speaking, so the Unity cause can be found (suspects: audio output latency over Quest
Link is longer than 0.4 s; the short gap in `AiNpc.StartConversation` between `Busy = false` and the clip starting).

- Alternative: only fix Unity. Rejected as the only fix: the cause is not known yet and the echo also costs a label
  (in November it got `offered_alternative_connection`). The server guard works for every client and every cause.
- Alternative: compare in Unity against the last reply text. Rejected: the server has the full history and the
  normalization already.

### 2. "Mr. X": repair in Python first, retry only when needed
In `_content_problem` the lookbehinds that allow `Mr. X` and `Mister X` go away; the X check ignores `X-ray`
(`\bX\b(?!-)`). Before the check, a Python repair removes a vocative X (`, Mr. X`, `, Mister X`, `, nurse X`, `, X` at
a sentence end) and fixes the punctuation. Only when an X remains is the model asked again (existing retry path).
Rationale: the repair keeps a good reply and saves an extra model call (about 1.3 s).

### 3. Critical reaction per day
Data: the critical label keeps `critical_reaction` as the default, which becomes neutral (no party). A worry part may
have `critical_reactions: {"<label>": {"reply": ...}}` and a mood part may have `critical_emotion` (for example Angry
on an angry day). `Scenario.with_day` stores them on the label as `critical_reaction_worry` and
`critical_reaction_emotion`. In `run_turn` step 2b the worry line is used only when `session.worry_discovered` is set;
the emotion always comes from the mood when given. Data lives in `days.worries.<worry>.critical_reactions` and
`days.moods.<mood>.critical_emotion` of `disappointed_patient.json`.

### 4. Reaction lines for unsafe and off-topic sentences
Data: scenario key `reactions: {"unsafe": [...], "off_topic": [...]}` with an optional per-mood override in
`days.moods.<mood>.reactions` (same shape), plus optional `reaction_emotion: {"unsafe": "...", "off_topic": "..."}`.
Step 2 of `run_turn` picks a random line from the right list that differs from the patient's previous line; without a
`reactions` key it falls back to `sc.fallback_line()` (other scenarios unchanged). Escalation keeps its current actor
path. Fixed lines instead of the model: an insult should never be echoed or answered with a swear word, and the lines
can be reviewed by the content expert.

### 5. Animation out of the actor schema
`ActorOutput` loses `animation`; the prompt line about animations goes away. After the actor, the server sets
`animation = emotion_to_animation[emotion]`, then the existing band filter (first allowed animation of the band). The
JSON response to Unity keeps the `animation` field, so no Unity change is needed. `warm_up` uses the new schema.

### 6. `replaces` on labels
Data: optional `replaces: ["<weaker label>"]` on a label in the scenario's `labels`. At the end of `_filter_labels`
(after the other filters, before `max_labels_per_turn`) a label is dropped when another label of the same sentence
replaces it. First pairs in `disappointed_patient.json`: `named_emotion` replaces `named_emotion_partial`;
`helped_with_worry`, `offered_alternative_connection` and `motivated_small_step` replace `offered_support`. Dropped
labels are not counted in `label_counts`, so they never count as a repetition.

### 7. Quote clean-up instead of a retry
In `_classify` the first quote is cleaned: cut at the first newline, `"`, `}`, `**`, `<br>` or `- **`, strip quotes and
spaces. If the cleaned quote is in the sentence it is used. Otherwise the longest run of at least 3 consecutive words
that the quote and the sentence share is used. Otherwise the whole sentence, with the existing "using the whole
sentence" note (which makes the debrief mark it as uncertain). The second classifier call for the quote is removed.
Rationale: in both logged retries the quote started correctly and only had extra text; the retry cost about 1.7 s.

## Risks / Trade-offs

- [A student who literally repeats the patient's whole line back is treated as an echo] -> Threshold 0.85 and at least
  5 words, only against his own last lines; a reflection with own words stays a turn. The echo is logged, so a wrong
  drop is visible in the session file.
- [Without the quote retry, the classifier's labels are never re-checked] -> They were kept anyway after a failed
  retry; the label test set shows whether accuracy changes (before/after run).
- [Fixed reaction lines feel canned when a student insults often] -> Several lines per mood, never twice in a row; an
  insult also raises tension strongly, so the conversation soon escalates as before.
- [`replaces` hides a label the debrief would have used] -> Only for pairs where one label is the full version of the
  other; the stronger one gives at least the same score.

## Migration Plan

Server and data change together; Unity's `echo` handling is additive (an old client would play the "say that again"
clip for an echo, which is the current behaviour). Rollback: revert the change; the session files stay readable.

## Open Questions

- What is the real Unity cause of the echo? Answered by the diagnosis task; the server guard does not depend on it.
