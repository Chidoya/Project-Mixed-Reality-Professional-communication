# patient-file

## ADDED Requirements

### Requirement: The patient file is an SBAR sheet
The Patient page SHALL show the patient file as an SBAR nurse report sheet with two sides: side 1 with Situation and
Background, side 2 with Assessment and Recommendation. Each section SHALL have its letter in a coloured bar (S purple,
B brown, A pink, R green) and short rows `Label: value`. A button on the page SHALL turn the sheet over; the clipboard
SHALL keep the same number of pages.

#### Scenario: Reading side 1
- **WHEN** the student opens the Patient page
- **THEN** the sheet shows S with the diagnosis (infection of the right knee replacement) and B with the medication

#### Scenario: Turning the sheet over
- **WHEN** the student presses the side button on the Patient page
- **THEN** the sheet shows A and R, and the clipboard still has the same pages

### Requirement: The SBAR sheet follows the day
The Assessment SHALL show this morning's pain and vitals of the drawn day, and day parts MAY add rows (nausea, sleep,
fall risk, hearing). The sheet SHALL NOT name the hidden worry or the person of the day. Without a day it SHALL show no
status of today.

#### Scenario: A day with much pain
- **WHEN** the day has much pain
- **THEN** the Assessment shows pain 7/10 and the extra painkiller, and no word about his worry
