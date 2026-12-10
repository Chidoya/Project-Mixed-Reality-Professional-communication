# Design

## Context

The medical case is spread over one scenario file: `case` (Case page), `chart` (Patient file page), `handover` (intro of
the night nurse), `persona` and `facts` (what the patient knows), `labels.jargon`, `stt_vocabulary`, `debrief` texts and
`days.*` (night notes, handover lines, clue keys). A fact that changes must change in all of them.

## Decisions

### Infected knee replacement, kept simple
Proposed wording (content expert to review):
- Case: "Why he stays: an infection around his knee replacement, treated with antibiotics through a drip for a few
  more days. Only the doctor decides when he can go home."
- Patient file: "Diagnosis: infection of the right knee replacement (placed 2 years ago)." Treatment, course and plan
  keep the same shape as today (IV antibiotics, CRP going down, reassessment this evening), no new procedures invented.
- Patient's own words: "my knee", "my new knee", "the knee they replaced". He knows it is the infection, not that it
  can mean more surgery (that stays with the doctor; the `losing_leg` worry still fits: his brother lost his leg after
  an infection).
- `jargon`: add "prosthetic joint infection", "PJI", "arthroplasty", "periprosthetic"; "knee replacement" and
  "prosthesis" stay allowed (everyday words).

### Evening meal instead of breakfast
Night notes ("Refused breakfast." becomes "Left his dinner untouched last night."), the two handover lines and the clue
key `breakfast_untouched` (renamed `dinner_untouched` where it is a report, kept for the tray in the room). The tray in
room 1A is the player's own observation this morning and may stay a breakfast tray.

### One source of truth for the age
51 in persona, case, file and handover. A fast test reads the scenario and fails if "older man" or another age
appears.

## Data

All new content lives in `Tools/AiServer/scenarios/disappointed_patient.json`. The dressing position, if it changes,
is an inspector value in Liam's patient look setup.

## Risks

- The model may still say "leg" from habit: the persona and facts say "knee" explicitly; a live playthrough checks it.
- Medical realism: a periprosthetic infection is serious; the texts must not promise a quick recovery. Content review.
