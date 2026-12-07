# Proposal

## Why

Playtest Liam (2026-12-07): the player knows too little about Patient X before the talk. The case page only says why he
stays and how he is today, and it is full (its text already shrinks to fit). Nursing students know the jargon, so a
patient file in nursing terms gives them real context: what he has and how the infection is doing.

## What Changes

- A new clipboard page **Patient** after **Case**: the patient file (diagnosis, history, treatment, wound, course with
  CRP and fever, plan, mobility, allergies) and **this morning's status** of the drawn day (vitals, pain, nausea).
- The text lives in the scenario JSON (`chart`, `days.bodies.*.chart_lines`); the AI server sends it in the meta.
- The file never names the hidden worry or the person of the day.

## Capabilities

### New Capabilities
- `patient-file`: the patient file page on the clipboard.

### Modified Capabilities
- None.

## Impact

- `Tools/AiServer/engine.py` (meta `chart`), `scenarios/disappointed_patient.json`, tests.
- Unity: `AiScenarioMeta.chart`, new `PatientFilePage` and `PatientFilePageSetup` (called from `LiamPrototype1Setup`;
  Jalil's `DevClipboardSetup` unchanged). Jalil's smoke tests: page counts 4 (5 in Dev mode). Tell Jalil.
- **Content review needed:** the medical values are fictional and written by Claude.
