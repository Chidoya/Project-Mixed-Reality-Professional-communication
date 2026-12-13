# Proposal

## Why

Explore session 2026-12-12 (Jalil): the AI patient answers flat and generic, sometimes ignores what the student just
said, and sometimes misunderstands the student. The session logs (46 sessions, 102 turns) show concrete, small causes
that can be fixed without redesigning the conversation: in 14 of 32 spoken turns the "student sentence" was the
patient's own opening line (echo), in 94 of 102 turns Python had to correct an animation the model picked, an insult or
off-topic sentence gets a random fixed line, the critical reaction talks about a party on days without one, the patient
called the nurse "Mr. X" on 2026-12-08, one sentence often gets two overlapping labels, and 12 of 102 turns needed a
second classifier call (about 1.7 s) because the quote came back with extra text. These fixes come first, so the
bigger change `patient-needs-debrief` starts from a clean, measured baseline.

## What Changes

- **Echo guard on the server.** A spoken sentence that is (almost) one of the patient's own recent lines is dropped:
  no turn, no change in tension or trust, no "say that again". Unity ignores it silently and logs it. The Unity cause
  (why the opening line passes the microphone block) is investigated and fixed when found.
- **Never "X" for the nurse.** "Mr. X", "Mister X" and "nurse X" are no longer allowed in a reply. A vocative X is cut
  from the reply in Python; any other X asks the model once more.
- **A critical reaction that fits the day.** The patient's fixed reaction to a false discharge promise no longer
  mentions a party on days without one. The words come from the day's worry once it is known, otherwise a neutral line;
  the emotion comes from the mood of the day.
- **A real reaction to insults and off-topic talk.** Instead of a random fallback line ("I'd rather be at home."), the
  patient reacts to what kind of sentence it was: hurt or curt after an insult, a short redirection after off-topic
  talk. Lines per mood in the scenario JSON, never the same line twice in a row.
- **Animation from the emotion.** The language model no longer picks an animation; the server derives it from the
  emotion and the band. Fewer tokens and no correction notes every turn.
- **A stronger label replaces its weaker partner.** Data per label (`replaces`): `named_emotion` removes
  `named_emotion_partial` in the same sentence, a concrete offer removes generic `offered_support`.
- **Quote clean-up instead of a second classifier call.** The classifier's quote is cleaned in Python (cut at extra
  text) and matched to the sentence; only when that fails is the whole sentence used, without asking the model again.
- **Baseline measurement.** The label test set (`tests/disappointed_patient.jsonl`) gets the echo sentence and runs
  before and after this change; the results are written down.

## Capabilities

### New Capabilities
- None.

### Modified Capabilities
- `ai-conversation`: new requirements for the echo guard, reactions to insults and off-topic talk, a critical reaction
  that fits the day, animation from the emotion, overlapping labels and the quote clean-up; the requirement "The
  student's name" gets an explicit scenario for "Mr. X".

## Impact

- **Server (Liam's area, coordinate with Liam):** `Tools/AiServer/engine.py` (`_content_problem`, `_classify`,
  `_filter_labels`, `run_turn` step 2 and 2b, `ActorOutput`, `_act`, `_finish`), `Tools/AiServer/server.py`
  (`/turn/audio`), `Tools/AiServer/scenarios/disappointed_patient.json` (`reactions`, `replaces`, critical reactions per
  worry and mood), `Tools/AiServer/tests/` (rules tests and the label set). Other scenarios without the new keys keep
  their old behaviour.
- **Unity:** `Assets/Hospital/Scripts/AiTalk/AiTalkData.cs`, `AiTalkClient.cs`, `AiNpc.cs` (Liam: an echo response is
  ignored silently) and `Assets/_Project/Scripts/AiTalk/VoiceActivityTalk.cs` (Jalil: diagnosis of the echo). No scene
  is rebuilt; `Assets/_Project/Scenes/Prototype1.unity` (room 1A) is affected only through the conversation.
- **Overlap with open changes:** `fewer-wrong-labels` (labels, unsafe words), `less-scripted-patient` and
  `patient-reacts-more` (actor notes) touch the same functions. Build this on top of `jalil` at `5b3cde5` or later, where
  all of them are merged.
- **Content review needed:** the new reaction lines (insult, off-topic), the critical reactions per worry and mood and
  the `replaces` pairs are written by Claude and must be checked by the content expert.
