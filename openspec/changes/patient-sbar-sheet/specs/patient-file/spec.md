# patient-file

## ADDED Requirements

### Requirement: The patient file is an SBAR sheet
The Patient page SHALL show the patient file as an SBAR nurse report sheet with Situation, Background, Assessment and
Recommendation on one page, top to bottom, each block as high as its rows need. Each section SHALL have its letter in a
coloured bar (S purple, B brown, A pink, R green) and short rows `Label: value`. The clipboard SHALL keep the same number
of pages. Only a sheet with more sections than blocks MAY get a second side, with a button on the page to turn it over.

#### Scenario: Reading the sheet
- **WHEN** the student opens the Patient page
- **THEN** the sheet shows S with the diagnosis, B with the history, A and R on the same page, without a side button

#### Scenario: Nothing to turn over
- **WHEN** all four sections fit on the page
- **THEN** the sheet has one side and the clipboard still has the same pages

### Requirement: The SBAR sheet follows the day
The Assessment SHALL show this morning's pain and vitals of the drawn day, and day parts MAY add rows (nausea, sleep,
fall risk, hearing). The sheet SHALL NOT name the hidden worry or the person of the day. Without a day it SHALL show no
status of today.

#### Scenario: A day with much pain
- **WHEN** the day has much pain
- **THEN** the Assessment shows pain 7/10 and the extra painkiller, and no word about his worry
