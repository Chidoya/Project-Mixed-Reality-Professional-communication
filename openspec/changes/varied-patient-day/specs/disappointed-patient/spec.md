# Spec Delta

## ADDED Requirements

### Requirement: Mood of the day
Patient X SHALL NOT always be sad: his mood of the day (sad, afraid or angry, see `patient-day`) SHALL decide his
opening line, how he speaks and what helps him. In every mood he still has the infected leg and still has to stay. His
granddaughter's birthday is one of the hidden worries; on other days he only talks about it when asked.

#### Scenario: Afraid Patient X
- **WHEN** the day's mood is afraid
- **THEN** Patient X worries out loud about his leg and the drip, and calm explanations help him most

#### Scenario: Same story every day
- **WHEN** any mood is drawn
- **THEN** the case (infected leg, staying for antibiotics) stays the same

#### Scenario: Angry about the birthday
- **WHEN** the day is angry with the birthday worry
- **THEN** he is frustrated about missing the party, not sad, and acknowledging his frustration helps him most
