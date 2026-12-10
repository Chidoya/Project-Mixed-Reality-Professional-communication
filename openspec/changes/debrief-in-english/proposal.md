# Proposal

## Why

The game is in English, but the debrief panel's summary ("Werkpunt: ...") and the key moments ("Je benoemde zijn
gevoel") came out in Dutch. The rubric feedback already had English (`feedback_en`). (Roadmap idea D.)

## What Changes

- The debrief also returns `summary_en` (from `feedback_en`, "To work on:", or an English fallback sentence) and
  `what_happened_en` per key moment (`moment_en` per label, English texts for off topic and no label).
- The panel and the doctor's moments use the English text and fall back to Dutch only when a scenario has no English yet.
- The Dutch fields stay (the session logs and the teachers).

## Capabilities

### New Capabilities
- `debrief-language`: the language of the debrief texts.

### Modified Capabilities
- None.

## Impact

- Server (Liam): `debrief.py`, scenario 1 JSON (English texts). Other scenarios: Dutch moments until someone translates.
- Unity (Liam): `AiTalkData`, `AiDebriefPanel.Summary`, `DebriefData` (moments).
- **Content review needed**: the English moment texts and fallback summaries.
