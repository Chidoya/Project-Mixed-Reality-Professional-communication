# patient-case

## ADDED Requirements

### Requirement: An infected knee replacement is why he stays
The scenario SHALL give one reason for the stay everywhere: an infection around his right knee replacement that needs
antibiotics through a drip for a few more days. The Case page, the Patient file, the handover, the persona, the facts
and the debrief SHALL name the knee and SHALL NOT name a wound on the shin or cellulitis.

#### Scenario: Student asks what is wrong
- **WHEN** the student asks the patient why he is here
- **THEN** he talks about the infection in his knee, the one they replaced, in everyday words

#### Scenario: Clipboard and handover agree
- **WHEN** the player reads the Case and Patient pages and hears the handover
- **THEN** all three name the infected knee replacement

### Requirement: Nursing terms for the knee count as jargon
The label `jargon` SHALL count "prosthetic joint infection", "PJI", "arthroplasty" and "periprosthetic" said to the
patient. "Knee", "knee replacement", "infection", "antibiotics" and "drip" SHALL NOT count as jargon.

#### Scenario: Everyday words
- **WHEN** the student says "The infection around your new knee needs a few more days of antibiotics"
- **THEN** `jargon` is not labelled

### Requirement: The previous shifts report the evening meal
Night notes and handover lines SHALL report what he ate or refused at dinner last night, never breakfast, because the
previous shifts do not serve breakfast.

#### Scenario: Low appetite day
- **WHEN** the day has a low appetite note
- **THEN** the clipboard and the night nurse say he left his dinner untouched last night, and no line mentions breakfast

### Requirement: One age for Patient X
The scenario SHALL use the age 51 everywhere and SHALL NOT describe him as an older man.

#### Scenario: Fast test
- **WHEN** the scenario test reads the persona, case, file and handover
- **THEN** every age is 51 and "older man" does not appear
