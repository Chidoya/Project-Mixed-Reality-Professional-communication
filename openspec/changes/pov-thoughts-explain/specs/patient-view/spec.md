# patient-view

## REMOVED Requirements

### Requirement: Inner voice
**Reason**: One thought per emotion, at most once per conversation, left the patient view silent after one or two
visits and did not say why the conversation went well or badly.
**Migration**: Replaced by the three "Inner thoughts" requirements below: a reaction to the last sentence and what he
misses now.

## ADDED Requirements

### Requirement: Inner thoughts on entering the patient view
When the player enters the patient view during the AI conversation, the patient SHALL whisper up to two thoughts, one after the other: first a
reaction to the student's last sentence, then what he misses now. Each thought SHALL have an italic subtitle under the
HUD, together at most about 8 seconds. The thoughts SHALL stop when the player returns to the nurse view, SHALL come
from a data file that can be edited without code, and there SHALL be no thought per emotion in the AI conversation.

#### Scenario: First visit before the student said anything
- **WHEN** the player presses Y before the first turn, on a day with the worry about his wife
- **THEN** only the need of phase B1 is whispered: "Someone has to call Anna. She doesn't know where I am."

#### Scenario: Second visit without a new turn
- **WHEN** the player presses Y twice with no turn in between and the phase did not change
- **THEN** no thought is whispered the second time

#### Scenario: Back to the nurse view
- **WHEN** the player returns to the nurse view
- **THEN** the story objects, clock, heartbeat and sound are exactly as before, and a thought that was playing stops

### Requirement: Inner thoughts react to the last sentence
The first thought SHALL react to the labels the AI server gave the student's last turn. When the turn has several
labels, a mistake (such as a false promise, dismissing him or jargon) SHALL win over a good move. The reaction SHALL be
skipped when there was no new turn since the previous visit.

#### Scenario: Jargon
- **WHEN** the student's last sentence was labelled `jargon` and the player presses Y
- **THEN** the first thought reacts to the jargon (for example "What does that even mean? Just say it in normal words.")

#### Scenario: A mistake wins over a good move
- **WHEN** the last sentence was labelled both `asked_open_question` and `dismissive`
- **THEN** the reaction is the one for `dismissive`

### Requirement: Inner thoughts say what he misses
The second thought SHALL say what the patient misses now, chosen by the conversation phase and the hidden worry of the
day, in his own words and never as an instruction to the student. It SHALL NOT repeat within the same phase, unless the
reaction of this visit was a mistake. Without a day it SHALL NOT name a worry.

#### Scenario: A new phase
- **WHEN** the conversation moved from phase B1 to B2 since the previous visit
- **THEN** the second thought is the need of phase B2, not the one of B1

#### Scenario: The need is not an instruction
- **WHEN** any need line is whispered
- **THEN** it is said as the patient's own thought (what he misses), not as an action for the nurse
