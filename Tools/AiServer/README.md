# AI server (free conversation with a scenario character)

A small local server that lets a student talk freely (in English) with a character such as
Sarah, the angry daughter. It runs next to Unity on the same PC and uses a local model through
[Ollama](https://ollama.com), speech recognition with
[faster-whisper](https://github.com/SYSTRAN/faster-whisper) and speech with
[Piper](https://github.com/OHF-Voice/piper1-gpl). Nothing is sent to the internet (only the
models are downloaded once).

Per turn: **classify** the student's sentence into labels (model, temperature 0) ->
**update anger/trust/phase** (plain Python, rules from the scenario file) ->
**actor** writes Sarah's reply (model, temperature 0.7) -> **log**.
All model output is forced to JSON with Ollama's `format` (a Pydantic JSON schema) and then
validated with Pydantic. Invalid output is retried once, after that a fallback line is used.

## Install (once)

1. Install Ollama and pull the model:
   ```
   ollama pull qwen3.5:4b
   ```
2. Python 3.11+ (tested with 3.13). In this folder:
   ```
   python -m venv .venv
   .venv\Scripts\pip install -r requirements.txt
   ```
3. The first start downloads the Whisper model `small.en` (about 460 MB) and the Piper voice
   (about 60 MB) into `models/` (not in git).

## Start

1. Make sure Ollama is running (the Ollama app in the tray, or `ollama serve`).
2. Start the server (it warms up the model, the first time takes a few seconds):
   ```
   .venv\Scripts\python server.py
   ```
3. In a second terminal, chat in the terminal:
   ```
   .venv\Scripts\python chat.py
   ```
   Type in English. An empty line counts as silence. `/quit` ends and saves the session.
   After every turn you see the labels, the quote, anger/trust before and after, band, phase and
   the reply.
4. Or talk with your microphone:
   ```
   .venv\Scripts\python test_audio.py
   ```
   Press Enter to start recording, Enter to stop. The reply is played and the waiting time per
   step is printed. `--wav a.wav b.wav` sends existing files instead, `--no-play` stays silent.

Transcripts are saved in `sessions/<id>.json` (not in git).

## Configuration (`config.json`)

| key | default | meaning |
| --- | --- | --- |
| `ollama_url` | `http://127.0.0.1:11434` | Ollama address (use 127.0.0.1, not localhost: on Windows localhost first tries IPv6 and every new connection then loses about 2 s) |
| `model_classifier`, `model_actor`, `model_judge` | `qwen3.5:4b` | model per role |
| `temperature_classifier` / `_actor` / `_judge` | 0 / 0.7 / 0 | temperature per role |
| `keep_alive` | `30m` | how long Ollama keeps the model in memory |
| `request_timeout_seconds` | 120 | timeout per model call |
| `num_predict_classifier` / `_actor` / `_judge` | 200 / 300 / 600 | max output tokens per role |
| `port` | 8765 | server port (listens on 127.0.0.1 only) |
| `stt_model` | `small.en` | faster-whisper model |
| `stt_try_gpu` | true | try CUDA first; falls back to CPU int8 when CUDA/cuDNN is missing |
| `stt_cpu_threads`, `stt_beam_size` | 8, 5 | CPU speech recognition settings |
| `stt_min_words` | 2 | shorter transcripts return `{"retry": true}` |
| `echo_threshold` | 0.85 | a spoken transcript of 5+ words this similar to (or inside) the patient's opening or his last two replies is his own voice heard back: `/turn/audio` returns `{"echo": true}`, no turn, logged in the session's `echoes` (change `conversation-quick-fixes`) |
| `tts_voice` | `en_US-amy-medium` | Piper voice (same voice as Sarah's recorded lines in `Stemmen/`), downloaded when missing |
| `tts_length_scale_by_band` | 0.85 / 0.9 / 1.0 / 1.1 | speaking speed per band (lower = faster) |
| `models_dir` | `models` | where Whisper models and Piper voices are stored |

### Speech recognition on the GPU

On Windows, faster-whisper needs the CUDA 12 cuBLAS and cuDNN 9 DLLs for the GPU. Install them
in the venv (about 1.5 GB, NVIDIA GPU only):
```
.venv\Scripts\pip install -r requirements-gpu.txt
```
The server finds them automatically. If they are missing, it logs which ones and uses the CPU
(int8). `/health` shows the device in use. On an RTX 4070 Laptop: about 0.2-0.6 s per sentence
on the GPU, about 1.9 s on the CPU.

## API

| method | path | body | returns |
| --- | --- | --- | --- |
| GET | `/health` | | `{ok, models, sessions}` |
| POST | `/session/start` | `{scenario_id, nurse_name, day, avoid_worry}` | `{session_id, opening: {reply, emotion, animation, pose, anger, trust, band, phase, day, audio_wav_base64, tts_ms}}`. `day` (default `random`): the `day.id` from the meta, `random`, `none` or `mood+body+worry` |
| POST | `/turn/text` | `{session_id, text}` | one turn (see below) |
| POST | `/turn/audio` | multipart: `session_id`, `audio` (wav, 16 kHz mono) | one turn + `transcript` + `audio_wav_base64`, or `{"retry": true}`, or `{"echo": true}` (his own line heard back: no turn, Unity ignores it) |
| POST | `/session/{id}/end` | optional `{reason}` (e.g. `time_up`) | saves `sessions/<id>.json`, returns `{saved, end_reason, turns}`. The session stays in memory for `/debrief` |
| POST | `/session/{id}/debrief` | (`?force=true` to redo) | rubric scores, key moments, anger/trust curve; also saved in `sessions/<id>.json` |
| POST | `/session/{id}/event` | `{event}` (e.g. `curtain_closed`) | effect of a non-verbal action from the scenario's `events`, logged like a turn |
| GET | `/scenarios` | | id, title, number, character model and tension name of every scenario |
| GET | `/scenarios/{id}/meta` | `?day=random&avoid_worry=dog` (optional) | case, guide and progress limits for the briefing; with `day` also `day: {id, mood, room_clues, declines}` and the night notes in the case text. Send `day.id` back to `/session/start` |
| POST | `/speak` | `{text, voice, length_scale}` | shift-handover: one line spoken with a Piper voice (`audio_wav_base64`, cached), for the night nurse's handover. `meta` also returns `handover: {speaker, voice, length_scale, lines}` from the scenario's `handover` block and the day's `handover` lines (mood, body, start; never the worry) |

### Debrief (`debrief.py`)

The scores are computed in Python from the labels per turn, no model. Every rubric item in the scenario has
a `scoring` rule:
- `positive` labels: 2 if one of them fell (the first label in the list is the preferred evidence);
  `partial` labels: 1 if only those fell;
- `avoid` labels: 2 if they never fell, 0 if they fell (the quote of that turn is the evidence);
  with both positive and avoid labels and neither fell: `score_if_neither`;
- extras: `two_if_anger_never_above` (boundaries not needed), `positive_in_last_turns`,
  `two_if_phase_reached`, `one_if_positive_earlier` (closing agreement).

The quote is the classifier's `evidence_quote` of that turn (the whole sentence if the turn had several
labels). If that turn used the quote fallback, the item is `uncertain` (grey in Unity). Feedback for score
0, 1 and 2 and the better phrase are fixed texts in the scenario (`feedback`, `better_phrase`), to be checked
by a nurse. Key moments: the 3 turns with the biggest change in anger, described with `moment_nl` per label.

With `summary_mode: "model"` only the 2-sentence summary comes from the model (`model_actor`, `summary_num_predict` 150, temperature 0.3).
Python picks the strength (first item with 2 that was really done) and the point to work on (first 0), the
model only phrases them. Not Dutch, not 'je', not 2 sentences: one retry; failed or slower than
`summary_timeout_seconds` (8): a fixed sentence from `summary_fallback`. No strength at all: the fixed
sentence directly. `summary_mode` is `"template"` by default: the summary is built from the fixed feedback of the strength and the point to work on, without a model (instant). Set it to `"model"` to let the actor model phrase it.

Response: `{summary, summary_source (model | fallback | template), items: [{id, criterion_nl, score,
uncertain, evidence_quote, evidence_turn, feedback, better_phrase, why}], total_score, max_score,
key_moments: [{turn_index, what_happened, effect}], anger_curve, trust_curve, notes, timings_ms}`.
Time: 1-2.5 s (the summary), also with the Unity Editor in Play mode.

A turn returns: `reply, emotion, animation, pose, facts_used, labels, evidence_quote,
off_topic, unsafe, before {anger, trust, band, phase}, after {...}, anger, trust, band, phase,
ended (null | "resolved" | "time_up"), fallback_used, notes [...], timings_ms {classify_ms,
state_ms, actor_ms, total_ms}, tokens {classify: {in, out, calls}, actor: {in, out, calls}}`.

For `/turn/audio`, `timings_ms` also has `stt_ms`, `tts_ms` and `request_total_ms`, and these
are saved in the session log too (the audio itself is not). The uploaded wav is only processed in
memory and never written to disk. If the transcript is empty or shorter than `stt_min_words`, no
turn happens and the answer is `{"retry": true, "transcript": ..., "timings_ms": {"stt_ms": ...}}`.

Errors: `400` the upload is not a readable wav, `404` unknown session or scenario, `409` session already ended,
`503 {"error": "llm_unavailable", "detail": ...}` when Ollama is not running or the model is missing.

## Scenarios

Every scenario is a JSON file in `scenarios/` (1 `disappointed_patient`, 2 `angry_daughter`,
3 `doctor_and_family`, 4 `poor_prognosis`, 5 `aggressive_patient`); `GET /scenarios` lists them. Everything
about a scenario is in that file, no code change is needed for a new one:

- `persona`, `student_role`, `opening` (`tension`, `trust`, emotion, animation, `rest_animation` such as
  `Laying` or `Sitting`), `facts` and `fact_tiers`, `facts_instruction`, `fallback_lines`;
- `tension_name` (anger, hopelessness, impatience, distress...) and `tension_name_nl`: the general state of the
  character. Towards Unity the field stays `anger`;
- `bands` (`min_tension`, acting `instruction`, `allowed_emotions`, `animations`): the code corrects the actor's
  emotion and animation to the band (a patient in bed only has `Laying`);
- `voice`: Piper voice and speaking speed per band (downloaded at server start);
- `phases` with conditions (`tension_lt`, `trust_gte`, `labels_ever_any/all`, `labels_this_turn_any`); a
  phase with `terminal: true` ends the conversation as `resolved`;
- `labels`: common labels from `labels_common.json` (only name and effect `tension`/`trust` needed; description,
  example or `moment_nl` may be overridden) and the scenario's own labels (with description);
- `critical: true` on a label: the scenario ends at once (`critical_error`), the character says
  `critical_reaction.reply`, and the debrief shows `critical_title` and `critical_feedback` on top. The label
  only counts if one of `critical_requires_any` is really in the sentence (whole words);
- `events`: non-verbal actions for `POST /session/{id}/event` (effect and optional label);
- `rubric` (`scoring`, Dutch `feedback` per score, English `better_phrase`) and `debrief` settings;
- `persona.mood`: the lines about how the character feels; a day can replace them;
- `days` (optional): a different **day** per playthrough. `moods`, `bodies`, `worries` and `persons`, each option with a
  `weight` (default 1, 0 = never). One of each is drawn (`/scenarios/{id}/meta?day=random`), or forced
  (`day=angry+nauseous+dog+baker`, a part may be `random`, a three-part day draws the person); `avoid_worry` keeps Try again from drawing the same worry twice. What an option may set:
  - mood: `opening`, `persona` (replaces `persona.mood`), `bands` (per band name: `instruction`, `allowed_emotions`),
    `phase_goals`, `label_effects` (`{label: {tension, trust}}`), `final_labels_any` (the labels that may end the last
    phase, plus the worry label), `case_today` (replaces the case line that starts with `<b>Today:</b>`), `rubric`
    (per item id: `criterion_nl`, `feedback`, `feedback_en`, `better_phrase`...);
  - body: `persona` lines, `facts` (a string is always known, `{"text", "tier"}` uses that tier), `declines` (bedside
    actions he says no to);
  - person (`less-scripted-patient`): who he is today: `persona` lines (job, what he is proud of, how he talks) and
    `facts` (tier `asked`), `known_names`, `stt_vocabulary`. Persons name no family: family belongs to the worries;
  - worry: `hint` (the one vague line before he tells it), `fact` (unlocked with the `worry` tier of `fact_tiers`:
    an open question or named emotion AND enough trust), `told_if_any` (words that show he told it), `help` and
    `help_example` (fill in the description of the worry label, `helped_with_worry`), `persona`, `facts`, `rubric`,
    `known_names`, `stt_vocabulary`, `label_effects`;
  - every option: `night_notes` (shown on the clipboard under `night_notes_title`, never the mood word or the worry)
    and `room_clues` (ids of props Unity shows in the room).
  The session log and the debrief have `day`, `worry_discovered` and `worry_told` (turn numbers).
- `fact_tiers` may use `unlock_when_student_said_any` (words the student said, e.g. `card`, `family`): Patient X only
  talks about Emma's card when the student asks about it.
- Against a fixed recipe (`less-scripted-patient`, all optional in `rules`):
  - `repeat_factors` (e.g. `[1, 0.5, 0]`): the n-th turn with the same label gets that part of its helpful effect (less
    tension, more trust); harmful effects stay whole. At 0 the actor may say it feels like a trick;
  - `too_early` (`{label: [phase ids]}`, a mood may add its own `too_early`): such a label has no effect in those phases,
    does not count for the phase condition, and the actor reacts to being rushed. The turn result lists it in `too_early`;
  - `variation` (`{"threshold": 4, "extra_turns": 1}`): per session every phase limit moves up to 4 points and a phase may
    need one more turn (never fewer). Saved as `variation` in the session log. `Engine.vary = False` turns it off.

Checks on every actor reply (in Python, one retry): the character gets its last 3 lines with the rule not to repeat
them or the nurse's question; a reply (or one of its sentences) that is more than 80 % similar to an earlier line
of the character or to the nurse's last sentence is refused. Times, numbers and day names (`two`, `4`, `tomorrow`,
`o'clock`...) may only appear if they are in the unlocked facts or the nurse said them; if the retry still invents
one, a fallback line is used. Names: every name in a reply must be in the scenario's `known_names` or said by the
nurse; the nurse's own name (from "I'm Tom") may only be used to address the nurse ("Thank you, Tom"), never for
someone else. Otherwise one retry, then a fallback line. Sentences are not split after Mr., Mrs., Ms. or Dr.

The scenarios 1, 3, 4 and 5 are drafts based on Jalil's scenario texts; a nursing teacher should review them.
`chat.py <scenario_id> --debrief` plays a scenario in the terminal and prints the debrief.

## Other model providers

All model calls go through `LlmClient.chat_json(system, messages, schema, role) -> dict`
in `llm_client.py`. To use another provider, write a class with the same method and pass it to
`Engine` in `server.py`.

### Bedside actions (`actions`, change `bedside-actions`)

`actions` in a scenario: per action `offer_any` (words that make a sentence an offer; a negated word is no offer),
`offer_text` (how the actor hears the offer) and `event` (sent by Unity when the student did it). Every turn then has
`offered_action` (or `""`) and `accepts`. The actor decides with `accepts` (from `actions_trust_min`, default 50, he is
told to accept a small offer); Python has the last word: no offer, an action in the day's `declines`, the VERY_HIGH band,
or a reply that starts with "no" means `false`. The matching `events` have `tension`/`trust` 0 (no score) and
`reactions`: `/session/{id}/event` then returns one of them (never the same twice in a row) with `audio_wav_base64`, and
logs the event like a turn (`kind: "event"`).

## Tests without the headset (change `playthrough-tests`)

```
.venv\Scripts\python tests\run_playthroughs.py                  all playthroughs (needs Ollama, about 10 minutes)
.venv\Scripts\python tests\run_playthroughs.py --only round1 --repeat 3
.venv\Scripts\python tests\run_playthroughs.py --report out.md  a readable report with every transcript
.venv\Scripts\python tests\run_playthroughs.py --offline        only checks the file (fast, no model)
.venv\Scripts\python tools\session_report.py --latest 1         the last saved conversation, turn by turn
```

A playthrough in `tests/playthroughs.json` is data: a forced day (`mood+body+worry[+person[+start]]`), the student's lines
(a string, `{"event": name}` for a bedside action, `{"wait": true}`), optional `interruptions` and `request`, and
`expect` (every key is a function in `EXPECTATIONS`). `min_pass` with `--repeat`: the model does not answer the same way
every time. Playthroughs never get random interruptions or requests, only the ones they ask for.

## Scenario features since 2026-12-10

| Key | What | Change |
| --- | --- | --- |
| `days.starts` | How the nurse finds him (fifth day part): `opening_prefix`, `opening_emotion`, `moods`, notes, chart lines | `patient-reacts-more` |
| `days.moods.*.shifts` | The mood moves during the conversation: `to`, `like`, `after`, `when`, `actor_note` | `patient-reacts-more` |
| `days.persons.*.hard_of_hearing` | `max_words`, `factor`: long sentences only half heard | `patient-reacts-more` |
| `interruptions`, `rules.interruptions` | Drip pump, phone, pain peak: `actor_note`, `sound`, `handled_if_any`, effects | `patient-interrupts` |
| `requests`, `rules.requests` | He asks for something: `line`, `action`, `event`, `trust_gte`, `ignored_after` | `patient-interrupts` |
| `labels[].requires_any` | A label only counts with one of these words (`jargon`) | `fewer-wrong-labels` |
| `rules.unsafe_words` | Insults: always unsafe (not when negated) | `fewer-wrong-labels` |
| `debrief.day_review`, `days.worries.*.consequence`, `labels[].moment_en` | The debrief about this day, in English | `debrief-per-day`, `debrief-in-english` |
| `reactions` (`unsafe`, `off_topic`), `reaction_emotion` | His line after an insult or off-topic talk (instead of a random fallback line), never twice in a row; `days.moods.*.reactions` / `reaction_emotion` per mood (also after a mood shift). Without `reactions`: `fallback_lines` as before | `conversation-quick-fixes` |
| `days.worries.*.critical_reactions` | `{"<critical label>": {"reply"}}`: his reaction to that critical error once this worry was discovered; before that the label's own (neutral) `critical_reaction` | `conversation-quick-fixes` |
| `days.moods.*.critical_emotion` | The emotion of the critical reaction on that mood's day | `conversation-quick-fixes` |
| `labels[].replaces` | Labels this one replaces in the same sentence (`named_emotion` replaces `named_emotion_partial`): the weaker one is dropped and not counted | `conversation-quick-fixes` |

Since `conversation-quick-fixes` the actor no longer chooses an `animation`: the server sets it from `emotion_to_animation` and
the band's `animations`. A vocative X in a reply ("..., Mr. X.") is cut in Python, any other X asks the model again. The
classifier's `evidence_quote` is cleaned and matched in Python (no second classifier call); without any shared words the
whole sentence is the quote and the debrief marks it as uncertain.

### Needs, hints and the feedback points (change `patient-needs-debrief`)

Only `disappointed_patient` uses these keys; a scenario without `needs` works and scores exactly as before.

| Key | What |
| --- | --- |
| `needs` | What he needs today: `id`, `priority`, `you` (the actor's line), `met_by` / `partly_by` (conditions: `labels_any`, `events_any`, `feeling_fits`, or a list of them), `cue_words`, `follow_words`, `cue_note`, `when_met`, `missed_en`, `unmet_en`, `better_phrase`, `note_en` |
| `days.bodies.*.needs`, `days.worries.*.need` | Needs of the day's body and worry (merged by `Scenario.with_day`); the worry need starts `hidden` and opens when he tells it. `unmet_found_en` = the text when the student knew the worry but did nothing |
| `days.moods.*.feeling_en`, `feeling_words`, `feeling_clue_en`, `feeling_better_phrase` | The feeling of the day: naming another mood's feeling is a `wrong_feeling` point that quotes the night-note clue |
| `persona.examples`, `days.moods.*.examples` | Short nurse/patient pairs in the actor prompt, per mood |
| `rules.trust_words` | `[{min, word}]`: the actor hears "How much you trust this nurse: quite a lot" instead of a number |
| `rubric[].levels`, `caps`, `need`, `kinds`, `note_en` | Level items: the first level whose `if` holds gives the score (keys: `need_met`, `need_partly`, `cue_followed`, `cues_missed_max`, `labels_any`, `labels_none`, `labels_too_early_any`, `worry_discovered`, `worry_helped`, `trust_end_gte`, `trust_gain_gte`, `tension_end_lte`, `tension_drop_gte`, `student_turns_gte`; an unknown key is an error). A `cap` limits the score with its own text. Items with `scoring` keep the old rules |
| `debrief.templates_en` | The texts of the points per kind (`missed_cue`, `wrong_feeling`, `need_unmet`, `too_early`, `repeat`, `item`, `praise`, `praise_no_turn`, `critical`) with slots like `{his_line}` and `{quote}` |
| `debrief.improve_priority`, `praise_priority` | Which point to improve wins (`kind` or `kind:need`, e.g. `missed_cue:worry`; `need_unmet:worry_unseen` = he never even hinted at his worry), and which item is praised first |
| `debrief.notes_en`, `better_phrases`, `too_early_what`, `worry_unseen_en` | Sticky notes (max 8 words), better phrases and texts for the kinds without a need |
| `debrief.doctor_voice`, `doctor_length_scale` | The Piper voice of the head doctor: `/session/{id}/debrief` renders each point's `text_en` and `better_phrase` live (`audio_wav_base64`, `better_audio_wav_base64`, cached; `timings_ms.voice_ms`); a line that cannot be spoken keeps its text with empty audio. The audio is only in the response, not in `sessions/<id>.json` |

The debrief response then also has `feedback_points`: at most three `{role (critical, improve, praise), kind, item_id,
need, turn (0 = none), quote, his_line, text_en, better_phrase, note_en}`, and the session file has `needs` (per need:
status, cues, followed, missed). `tools/session_report.py` shows both. Tests: `tests/test_needs.py` and
`tests/test_debrief_levels.py` (no model). `tools/gen_doctor_lines.py --only-missing` renders a doctor line again when
its text changed in the scenario.

The model in `config.json` is `qwen3.5:4b` (since 2026-12-10, before that `qwen3.5:9b`): `ollama pull qwen3.5:4b` on a new PC. The 9b did not fit in 8 GB VRAM next to Unity (12% on the CPU, 6.2 s vs 2.1 s per short reply); the 4b is about 3x faster but labels a bit less reliably (live playthroughs 19/20, label tests 36/38).
