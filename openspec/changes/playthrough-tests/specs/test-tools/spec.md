# Spec Delta

## Purpose

Lets the team check the AI conversation without playing it in the headset, and read what happened in a playtest.

## ADDED Requirements

### Requirement: Scripted playthroughs
The AI server SHALL have a test runner that plays scripted conversations from a data file with the real model and checks
expectations about the opening, the hidden worry, bedside actions, the ending and the debrief. A new playthrough SHALL be
data only. The runner SHALL exit with a failure when a playthrough fails, and SHALL be able to write a readable report with
every transcript.

#### Scenario: Round 3 of the checklist without the headset
- **WHEN** the runner plays the angry, nauseous day with the dog worry
- **THEN** it checks that "calm down" raised his tension, acknowledging lowered it, he refused the drink and the debrief
  item 1 is about his frustration

#### Scenario: The model answers differently
- **WHEN** a playthrough is run three times with `--repeat 3` and `min_pass` 2
- **THEN** it passes when at least two runs meet all expectations

### Requirement: Readable session report
A tool SHALL turn saved session transcripts into a short readable report with the day, the ending, the worry, the events,
mood shifts, the trust and tension per turn and the debrief score.

#### Scenario: After a playtest
- **WHEN** a tester runs the tool with `--latest 1`
- **THEN** they get one page with what happened in the last conversation, turn by turn
