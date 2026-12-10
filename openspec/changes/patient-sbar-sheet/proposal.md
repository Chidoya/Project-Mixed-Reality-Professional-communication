# Proposal

## Why

Liam (2026-12-10): the Patient page on the clipboard (`patient-file-page`, roadmap 15) is running text. Nurses hand over
with SBAR (Situation, Background, Assessment, Recommendation); the page should look like an SBAR nurse report sheet
(`docs/detail-page-patient.png`), so the student reads the file the way it is used on a ward.

## What Changes

- The Patient page becomes an **SBAR sheet with two sides**: side 1 shows **S** (Situation) and **B** (Background),
  side 2 shows **A** (Assessment) and **R** (Recommendation). Each block has a coloured letter bar (S purple, B brown,
  A pink, R green, as in the example), a header with the section name and short rows `Label: value`.
- A small button on the page turns the sheet over (side 1/2). The clipboard keeps its 4 pages (Liam chose two pages
  for readability; one clipboard page with two sides keeps Jalil's page count and tests as they are).
- Only filled fields are shown (no empty boxes), checked items as `[x]`.
- The content moves from running text (`chart.lines`) to a structured `sbar` block in the scenario JSON. Day parts
  (body, start, person, mood) add or replace rows (pain, vitals, nausea, sleep, fall risk, hearing), so the sheet
  follows the drawn day. It still never names the hidden worry or the person of the day.
- The AI server sends `sbar` in the scenario meta next to `chart` (kept for older clients and tests).

## Capabilities

### New Capabilities
- (none)

### Modified Capabilities
- `patient-file` (from `patient-file-page`, not archived yet): the file is shown as an SBAR sheet with two sides.

## Impact

- Owner: Liam. Server: `Tools/AiServer/engine.py` (`meta_for`, day merge), `scenarios/disappointed_patient.json`
  (`sbar`, `days.*.sbar`), `tests/test_engine_rules.py`. Unity: `AiTalkData.cs` (`AiSbar`), `PatientFilePage.cs`,
  `PatientFilePageSetup.cs` (layout), Prototype1 rebuild. Jalil's `DevClipboard` and its tests are not changed.
- Scenes: Prototype1.
- Content review: all medical rows are written by Claude (fictional) and must be reviewed by the content expert.
- Depends on `patient-file-page` (built, not archived).
