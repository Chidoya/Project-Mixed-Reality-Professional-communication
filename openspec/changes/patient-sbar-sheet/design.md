# Design

## Context

`PatientFilePageSetup` copies Jalil's Case page into a "Patient" page with a `PatientFilePage` that shows
`meta.chart.text` (running text). The page is 220 x 300 canvas units; the body area is about 206 x 226, the page
navigation (`<`, label, `>`) sits at y = -128.

## Decisions

### 1. Data: `sbar` in the scenario JSON
```json
"sbar": {
  "title": "SBAR NURSE REPORT: ROOM 1A",
  "sections": [
    { "letter": "S", "name": "SITUATION", "rows": [ { "label": "Patient", "value": "Mr. X, 51, male, room 1A" } ] },
    { "letter": "B", "name": "BACKGROUND", "rows": [] },
    { "letter": "A", "name": "ASSESSMENT", "rows": [] },
    { "letter": "R", "name": "RECOMMENDATION", "rows": [] }
  ]
}
```
A day part may have `"sbar": { "A": [ { "label": "Pain", "value": "7/10 at 6 am ..." } ] }`: a row with the same label
replaces the base row, a new label is appended. Without a day there is no status of today (no pain, no vitals).

### 2. Server
`Engine.with_day` collects the `sbar` rows of the day parts (like `chart_lines`) into `day.sbar`; `meta_for` sends
`"sbar": {"title", "sections": [{"letter", "name", "rows": [{"label", "value"}]}]}` with the day rows merged in.
`chart` stays.

### 3. Unity
- `AiScenarioMeta.sbar` (`AiSbar`, `AiSbarSection`, `AiSbarRow`), read by `JsonUtility`.
- `PatientFilePage` keeps its role and API (`Text`, `Title`): with `sbar` it renders two blocks per side, without it
  the old running text. `Side` (0 or 1) and `TurnOver()`; `Text` is all rows of both sides (tests search in it).
- Layout by `PatientFilePageSetup`: the copied Case body is hidden; two blocks (top: y 113 to 3, bottom: y -1 to -111),
  each a letter bar (30 wide, colour from the inspector, white letter) and a header strip (light pink, section name in
  the bar colour) above a body text (auto size 5 to 7.5). The title moves to the left of the title row (auto size, one
  line) and a button "Side 1/2 >" sits on its right at (72, 127): the bottom row is full with Jalil's page navigation
  and his "Take (X)" button (seen in the first screenshot, where the button was hidden behind it). Colours are inspector fields of `PatientFilePage` (layout, not content).
- Checked items are written as `[x]` in the data (the default TMP font has no ballot box glyph).

## Risks / Trade-offs

- Small text in the headset: two blocks per side and only filled fields; auto size keeps it in the block.
- The turn-over button is a second navigation on the page; it is labelled with the side so the student sees there is
  more.
