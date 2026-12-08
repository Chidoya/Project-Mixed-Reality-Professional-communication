# Proposal

## Why

Patient X is the same in every playthrough: always sad, always the same opening and always the same way to a good end.
After one try a student knows the answers, so a second try trains memory instead of listening and observing. Roadmap
item 5 (actions at the bed) also needs the patient's state of the day, because what he accepts depends on how he feels.

## What Changes

- Every playthrough of scenario 1 draws a **day** for Patient X: a **mood** (sad, afraid or angry), a **body today**
  (pain level, slept badly or not, nauseous or not) and a **hidden worry**: what really bothers him today (the
  granddaughter's birthday, his dog alone at home, his wife with dementia alone at home, or the fear of losing his leg
  like his brother). A dev setting can force a day for tests and demos.
- The mood changes his opening line, how he speaks, the emotions he may show and **what helps**: cheering up and a
  positive offer (sad), reassurance and explaining what comes next (afraid), acknowledging his frustration (angry).
  The last phase asks for the step that fits the mood instead of always a small step or a video call.
- The body today adds facts he can tell (for example that he feels sick) and limits what he will accept (a nauseous
  patient does not want a drink).
- **Clues before he talks**: the clipboard briefing gets notes of the night shift that match the day ("refused
  breakfast", "slept badly", "pain 7/10 at 6 am"), and room 1A shows the mood with a few props (untouched breakfast
  tray, curtains closed, tray pushed away, bedside lamp on).
- The hidden worry is not in the briefing: he only tells it after an open question and enough trust, so the student has
  to ask and listen (rubric item 7). Offering help for that worry (arrange someone for the dog, ask family or the social
  service to check on his wife, ask the doctor to explain the leg tonight, a video call for the birthday) counts as the
  positive offer that can end the conversation well. The birthday is one of the four worries, not part of every day: on
  other days the card stays on his nightstand and he talks about it only when asked (playtest 2026-12-07: he talked about
  his granddaughter on every day and sounded sad on every day).
- Try again draws a new day.
- Out of scope for now: a mood that changes during the talk (C3) and a debrief adapted to the day (D1).

## Capabilities

### New Capabilities
- `patient-day`: the varied state of Patient X per playthrough (mood, body today and hidden
  worry), how it is drawn or forced, how it shapes the conversation and which clues show it before he speaks.

### Modified Capabilities
- `disappointed-patient`: Patient X is no longer always sad; his opening and what helps depend on the mood of
  the day, and what really bothers him depends on the hidden worry of the day.

## Impact

- Server (Liam): `Tools/AiServer` engine and server (`/scenarios/{id}/meta` draws a day, `/session/start` takes it),
  `disappointed_patient.json` gets a `days` block. Other scenarios without `days` keep working unchanged.
- Unity: `AiTalkClient`/`AiNpc` (Liam, `Assets/Hospital`) send the day; the clipboard briefing (`ScenarioBriefing`,
  Jalil, `Assets/_Project`) shows the notes; room clues are built by Liam's `PatientPovSetup` with one call from
  `Prototype1SceneBuilder` (Jalil's builder, scene `Assets/_Project/Scenes/Prototype1.unity`). Ask Jalil before
  touching his builder.
- **Content review needed**: the three moods, the four worries and what helps for each, their openings,
  the night notes, the changed phase conditions and the per-mood feedback texts are written by Claude and must be checked by the content expert.
