# Design

- `debrief.day_review(session, sc)` runs in `_result`; None without a day. Order: mood, start, shifts, worry (found with
  the turn, or missed with a tip), helped with the worry, hearing (count of half-heard sentences), interruptions (handled
  or ignored), his request (done or ignored), body-language and video-call events (each once).
- Templates are data: `debrief.day_review` per part, `{turn}`, `{from}`, `{to}`, `{count}` filled in by Python.
- `Scenario.with_day` copies the worry's `consequence` into `data.day`, so it survives the session.
- `ConsequenceCard.Show(..., day, review)`: with `day.picture` false the picture quad is a plain paper colour, the caption
  is bigger in the middle, the granddaughter clip and the doctor's party line are skipped. The review is small text below.
