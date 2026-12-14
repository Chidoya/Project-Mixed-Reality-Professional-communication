# Design

## Context

The need `know_why` in `Tools/AiServer/scenarios/disappointed_patient.json` was written for a patient who was never
told anything: its `cue_note` makes him say "What is actually wrong with my leg?" (with `ask_first: true`, so it is
the first need he brings up), and the afraid and angry days open with "nobody tells me anything". The persona already
says he knows about the infection and the antibiotics, so the model gets two stories. `needs.py` reads all texts from
the JSON; no engine code depends on the wording.

Everything that says he was never told:
- `needs[know_why]`: `you`, `cue_note`, `cue_words` ("nobody tells", "nobody explains", "wrong with"), `missed_en`,
  `unmet_en`, `better_phrase`, `note_en` (checklist line).
- `days.afraid.opening.reply`, `days.afraid.persona[0]`, `days.afraid.examples[0]`, `days.angry.opening.reply`.
- `rules.understood.note_by_mood` (talks about "why you have to stay", still fine but narrower than the new need).
- Rubric item 3 (`Honest about why he stays`): feedback texts and `better_phrase`.
- Unity `InnerVoiceLines.asset` (worry `losing_leg`): "Nobody tells me anything about my own leg." with a Piper clip.

## Goals / Non-Goals

Goals: he knows the diagnosis, his questions are about understanding it, the student is rewarded for answering
honestly and partly for first checking what he knows.

Non-goals: no new medical facts (no lab values, no chance of amputation), no change to the other four scenarios
(`aggressive_patient.json` keeps its own "nobody tells me anything"), no engine changes.

## Decisions

1. **Keep the id `know_why` and the label `explained_why_staying`.** Rubric item 3, the days' `label_effects`,
   `too_early`, the phase conditions, `understood`, playthroughs and fixtures all point to them. Renaming buys nothing
   for the student; only descriptions and texts change.
2. **Widen `explained_why_staying`** to: "Explains his illness or treatment honestly and in plain words (what the
   infection is, why the antibiotics take a few days, why the drip, why he has to stay), without new medical details."
   The example stays "The infection needs a few more days of care here so it heals safely."; the description adds that
   calming him about what happens now or next is `reassured` (label tests showed the two labels mixed up without it).
3. **New label `asked_what_he_knows`** (scenario labels, not `labels_common.json`, since it only makes sense with a
   known diagnosis): "Asks what the doctor already told him or what he understood of it, before explaining."
   Effect small (tension -3, trust +4), in `partly_by` of `know_why` and in the B1 `or_condition` list of listening
   labels. Example: "What did the doctor tell you about your knee?" Risk: overlap with `asked_open_question`; the
   description says it is about what he knows of his illness, and label tests check both directions.
4. **His question rotates by day, through the `cue_note`**: one instruction with the three questions ("why does it take
   so long", "is it serious", "why do I need the drip") and the rule "the doctor already told you it is an infection
   around your new knee; never ask what is wrong". `ask_first` stays: it is still the core of the talk.
5. **New openings** (texts by Claude, for the content expert):
   - afraid: "Nurse... the doctor said it's an infection. Is that bad? Could it get worse?"
   - angry: "Finally someone. The doctor said a few more days. Why does this take so long?"
   - afraid example line: "The doctor said infection. What does that even mean for my knee?"
   - inner voice (worry `losing_leg`, anger): "The doctor said infection and walked off. What does that even mean?"
6. **Facts**: the first fact gets "the doctor told me this morning" so the model can answer "what did the doctor
   tell you?" from the facts.
7. **Debrief texts**: `missed_en` "He wanted to understand his illness. Answer his question in plain words.",
   `unmet_en` "He still did not understand his illness. Explain it simply: the infection needs a few days of
   antibiotics through the drip.", `note_en` "Help him understand his illness", rubric item 3 criterion
   "Helps him understand his illness" (nl "Helpt hem zijn ziekte begrijpen"), feedback 0/1/2 rewritten the same way.
   `better_phrase` of the need and item 3: "The antibiotics need a few days through the drip to get the infection
   under control, that's why you stay."

## Risks / Trade-offs

- The recorded doctor clips for item 3 (`DebriefVoiceLibrary_Scenario1`, `s1_item3_*`) no longer match the text.
  Better phrase: live voice since roadmap 40. Item feedback texts: check during apply whether they use recorded
  clips; if so, regenerate them with `tools/gen_doctor_lines.py` (same as earlier text changes).
- A smarter patient asks harder questions ("is it serious?"); the 4B model may invent an answer itself. The persona
  rule "you never invent medical facts" stays, and his question is asked, not answered.
- Content expert has to read all new lines; until then they are marked "by Claude" in the JSON notes.
