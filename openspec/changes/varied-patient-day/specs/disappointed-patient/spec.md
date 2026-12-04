# Spec Delta

## ADDED Requirements

### Requirement: Mood of the day
Patient X SHALL NOT always be sad: his mood of the day (sad, afraid or angry, see `patient-day`) SHALL decide his
opening line and what helps him. In every mood he still has the infected leg, still has to stay and still misses his
granddaughter's birthday.

#### Scenario: Afraid Patient X
- **WHEN** the day's mood is afraid
- **THEN** Patient X worries out loud about his leg and the drip, and calm explanations help him most

#### Scenario: Same story every day
- **WHEN** any mood is drawn
- **THEN** the case (infected leg, staying for antibiotics, missing the birthday) stays the same
