# Design

## Context

`Engine._apply_labels` adds the fixed `tension`/`trust` of every label of a turn; `_advance_phase` checks each phase's
condition (`tension_lt`, `trust_gte`, labels, `min_turns`). A day (`varied-patient-day`) is laid over a copy of the
scenario by `Scenario.with_day`. The actor prompt (`_act`) gets the persona, facts, phase goal, band and how the last
sentence felt (`_felt`).

## Goals / Non-Goals

**Goals:** a student who repeats a recipe gets less out of it; what works depends on the day; small differences between
runs; the patient feels like a person with a life. All numbers and texts in the scenario JSON.

**Non-Goals:** the patient taking initiative (B), a non-linear phase model (D), debrief changes, Unity changes.

## Decisions

1. **Repetition: `rules.repeat_factors`** (list, default absent = no change). The n-th turn in which a label occurs uses
   factor n-1 of the list (the last factor for later turns) on its helpful part only: a negative tension delta and a
   positive trust delta are multiplied and rounded; harmful effects stay whole. Counts live in `Session.label_counts`.
   When the factor is 0 the actor gets a line: the nurse uses the same approach again, it starts to feel like a trick,
   you may say so briefly and politely. *Alternative:* block the label after N uses. Rejected: then the phase conditions
   that need the label could never be met again.
2. **Too early: `rules.too_early`** maps a label to the phases in which it comes too early; a mood may replace entries
   with its own `too_early` (merged by label). A too-early label gives no tension/trust change, is not added to
   `labels_ever`, does not count for this turn's phase condition, and the actor is told the nurse jumps ahead before you
   feel heard, so he reacts to that. It stays in the turn's labels (the debrief still sees what was said) and is listed
   in the turn result as `too_early`. *Alternative:* a penalty. Rejected for now: first-year students would get stuck;
   soft is the chosen default (Liam, 2026-12-07).
3. **Variation: `rules.variation`** `{"threshold": 4, "extra_turns": 1}`. At session start each non-terminal phase gets
   an offset in `[-threshold, +threshold]` for `tension_lt` and `trust_gte` and `0..extra_turns` extra `min_turns`
   (never fewer, so a good path keeps at least the minimum length). Stored in `Session.variation`, saved in the
   transcript. `Engine.vary = False` turns it off for deterministic tests.
4. **Person of the day: `days.persons`**, a fourth part of the day id (`mood+body+worry+person`). Each person has
   `persona` lines (who he is, how he talks), optional `facts` (tier `asked`, so he tells them when asked about himself)
   and `known_names`/`stt_vocabulary`. A forced day with three parts draws the person. `with_day` appends `persona` of
   body, worry and person (the mood still replaces the base mood lines) and accepts a fact as a string (tier `always`) or
   an object with its own tier. *Alternative:* a separate persona file per person. Rejected: the overlay already exists.
5. **Clipboard goals** are plain data in `case.lines`; they lose the order hints and the answer hints.

## Risks / Trade-offs

- [Repetition decay makes a good path too short of helpful labels] → factors only for the same label, many different
  helpful labels exist; `test_conversation_length.py` still has to end resolved per mood.
- [The 4B model overplays "feels like a trick" or "too early"] → one short line, polite; only on the turn it happens.
- [Noise makes tests flaky] → `Engine.vary` off in rule tests; live tests accept the range.
- [Persons clash with the worry (a wife on a dog day)] → persons say nothing about family; family stays in the worries.

## Open Questions

- Are the factors (1, 0.5, 0) and the noise (4 points, 1 turn) right? Tune after a playtest, data only.
