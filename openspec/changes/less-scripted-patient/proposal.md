# Proposal

## Why

Playtest feedback (Liam, 2026-12-07): talking with Patient X feels staged, not like a person. After a few tries a student
knows which sentences work and does it right at once. The reasons are in the engine and the data: every label always has
the same effect, the phases always ask the same steps in the same order, the clipboard goals spell out that recipe, and
the patient has no life of his own beyond the case. Roadmap item 7 ("complexer AI-gesprek") asked what "more complex"
means; this change answers it with two parts the team chose in explore mode: break the recipe (A) and give him more of a
person (C).

## What Changes

- **Repetition works less.** The same helpful technique used again in one conversation lowers the tension less each
  time (factors in the scenario JSON, default 1, 0.5, 0). When it no longer works, the patient may say briefly that it
  feels like a trick.
- **Too early does not land.** Some offers have no effect when they come before he feels heard (for example a small step
  or help for the worry in the first phase; on an angry day also explaining why he stays). Soft: no penalty, the offer just
  does not count yet and the patient says so in his own words.
- **Each mood has its own key.** The mood's label effects are made stronger where they differ (angry: acknowledging,
  afraid: explaining and reassuring, sad: open questions and time).
- **A bit of noise per playthrough.** The tension and trust thresholds of each phase move a few points and a phase may
  need one more turn, drawn once at the start of the session and logged.
- **Less recipe on the clipboard.** The goal list says what a good nurse does in general, without the order and without
  hints like "sit up? a drink?".
- **A person of the day.** Next to mood, body and worry the day draws who he is: his former job, what he is proud of and
  how he talks (quiet, chatty, dry humour). This is data in the `days` block (`persons`).
- Out of scope: a patient who brings in his own moments or questions (B), a non-linear conversation (D), debrief texts
  that explain repetition or timing.

## Capabilities

### New Capabilities
- `natural-conversation`: rules that keep the conversation with a character from being a fixed recipe (diminishing
  repetition, too-early offers, per-session variation) and the person of the day.

### Modified Capabilities
- None. `patient-day` (from the unarchived change `varied-patient-day`) gets the person as a fourth part; that is
  described here as a new requirement so both changes can be archived independently.

## Impact

- Server only (Liam): `Tools/AiServer/engine.py` (labels, phases, day overlay, actor prompt) and
  `scenarios/disappointed_patient.json` (`rules.repeat_factors`, `rules.too_early`, `rules.variation`, mood `too_early`,
  `days.persons`, case goal lines). Other scenarios without these keys work as before.
- Unity: no code change. A forced day (`AiTalkSettings.Force Day`) with three parts still works; the person is then drawn.
  Scene: `Assets/_Project/Scenes/Prototype1.unity` (room 1A) is affected only through the conversation.
- **Content review needed**: the persons, the too-early reactions, the stronger mood effects and the new goal list are
  written by Claude and must be checked by the content expert.
