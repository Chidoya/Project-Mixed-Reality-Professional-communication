# Design

## Playthroughs as data

`tests/playthroughs.json` holds a list of playthroughs: `name`, `checklist` (the section of the manual checklist it
replaces), `what` (one sentence), `day` (forced, `mood+body+worry[+person[+start]]`), `lines` (a string is spoken,
`{"event": name}` is a bedside action done in Unity, `{"wait": true}` a silence), `debrief` (true: run the debrief at the
end) and `expect`. Every expectation is a small function in `EXPECTATIONS` (`run_playthroughs.py`), so a new check is one
line. `min_pass` says how many of `--repeat` runs must pass, because the small model answers differently each time.

The runner uses the same `Engine` and `debrief.run_debrief` as the server, so it tests the real rules, without HTTP,
speech or Unity. `--offline` plays with a fake model: it only proves the file is valid and every expectation exists (used
in the fast tests).

## Session report

`tools/session_report.py sessions/<id>.json [...] [--out report.md]` reads the transcript the server saves at the end of a
session. Per session: the day and its parts, end reason, worry discovered and told (turn), bedside and body-language
events, mood shifts, a table per turn (student line, labels, tension and trust before and after, his reply) and the
debrief total and items. `--latest N` takes the newest N sessions.

## What stays manual

Seeing the room, grabbing the cup, readability, the headset, fluency. The PDF report of 2026-12-10 lists per roadmap item
what is automatic and what a person must still test.
