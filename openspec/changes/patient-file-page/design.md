# Design

## Context

`DevClipboard` (Jalil) shows pages from a serialized list (`_pages`, `_pageNames`); the case text comes from
`ScenarioBriefing.Meta.case`, sent by the AI server.

## Goals / Non-Goals

**Goals:** more context in nursing terms, per day consistent, readable in the headset.
**Non-Goals:** the AI patient quoting his own lab values; a file per worry.

## Decisions

1. **A copy of the case page**, added by `PatientFilePageSetup` after Case: same paper, fonts and auto size, without
   changing Jalil's builder. *Alternative:* more lines on the case page. Rejected: the text already shrinks to 5.5 pt.
2. **Data in the scenario JSON:** `chart.title`, `chart.lines`, and `chart_lines` per body state, merged by
   `with_day` and sent as `meta.chart` (`title`, `text`). Mood and worry add nothing, so the file gives no hint.
3. **`PatientFilePage`** reads `ScenarioBriefing.Meta.chart` and follows a new day (Try again).

## Risks / Trade-offs

- [Values the patient does not know] → the file only holds what fits his facts (infection, drip, a few more days,
  the doctor this evening); the rest is chart detail that he would not quote.
