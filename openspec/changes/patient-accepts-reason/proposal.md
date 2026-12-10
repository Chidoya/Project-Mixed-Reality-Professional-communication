# Proposal

## Why

Playtest feedback 2026-12-10 (Liam): the student explains why he cannot go home (the infection), but the patient keeps
saying "the doctor has to tell me I can go home". He never shows that he understood. Exploring the rules showed why:
- In the angry mood `explained_why_staying` only moves tension -2 and trust +2 (sad: -6 / +5).
- In the first phase (`B1_withdrawn`) the explanation is "too early" and does not land at all.
- Repeating it works less and less (`repeat_factors` 1, 0.5, 0), so a second try does nothing.
- Nothing tells the actor "now you know why": his goal still says he wants to go home, so the model repeats it.

The earlier exploration also proposed `patient-can-soften` (he can become content); this change takes that part that
belongs to the reason for staying.

## What Changes

- The first time the student honestly explains why he stays (`explained_why_staying` lands), the session remembers
  `knows_why`. That turn the actor gets one note: show, briefly and in your own words, that you now understand why you
  have to stay ("So it's the infection in my knee... okay. At least now I know why."). The tone follows the mood
  (angry: grudging; afraid: relieved; sad: quiet).
- Also when it is "too early" the patient acknowledges it; "too early" only makes the tension drop smaller, it no
  longer cancels the moment.
- A minimum effect for the first explanation in every mood (tension at least -4, trust at least +3), in the scenario
  data.
- After `knows_why`, the persona no longer pushes the discharge demand: he may still be sad that he has to stay, but he
  does not repeat "the doctor has to tell me I can go home". Explaining again does not repeat the acknowledgment.
- The debrief logs the moment ("He understood why he has to stay") as a positive moment.

## Capabilities

### New Capabilities
- `patient-understanding`: the patient can understand and accept the reason for his stay.

### Modified Capabilities
- (none in `openspec/specs/`; `ai-conversation` keeps its requirements, the new behaviour is data and engine rules)

## Impact

- `Tools/AiServer/engine.py` (session flag, actor note, minimum effect, no repeat of the demand), scenario JSON
  (`rules.understood`: notes per mood, minimum effect, the persona line that drops), `debrief.py` (moment). Liam.
- No Unity scene or C# change; no change to Jalil's code.
- Scores: the existing rubric item "explained why he stays" is unchanged; only the patient's reaction changes.
- Content review: the acknowledgment notes per mood are written by Claude, to be reviewed by the content expert.
