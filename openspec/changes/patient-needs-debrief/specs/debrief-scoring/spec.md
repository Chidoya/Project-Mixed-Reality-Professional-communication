# Spec Delta

## Purpose

Turns a logged conversation into rubric scores and a few concrete feedback points with rules from the scenario data,
so the score reflects what the patient needed and the feedback names the moments that mattered, without a language
model deciding the score.

## ADDED Requirements

### Requirement: Rubric levels as data
A rubric item MAY list levels, each with a score and conditions from the scenario data (needs met or partly met, cues
followed or missed, labels, worry discovered or helped, trust or tension at the end, number of student turns). The
item's score SHALL be the highest level whose conditions all hold, lowered by any cap of the item whose condition holds.

#### Scenario: Jargon caps the explanation
- **WHEN** the student explained why he stays (level 2) but also used jargon, and the item has a cap "jargon: at most 1"
- **THEN** the item scores 1 and its feedback is the cap's text

#### Scenario: Old rubric format
- **WHEN** a rubric item has the old `scoring` rules instead of levels
- **THEN** it is scored exactly as before

### Requirement: No points without doing it
An item SHALL only score above 0 when the student showed the behaviour in this conversation, or when the conversation
had at least the item's minimum number of student turns for an item about avoiding a mistake.

#### Scenario: Silence
- **WHEN** a conversation of the disappointed patient ends after one student turn without labels
- **THEN** the total score is 0 out of 18

#### Scenario: A long, careful conversation
- **WHEN** the student never promised a discharge in a conversation of eight turns
- **THEN** the item "Stays within the nursing role" scores 2

### Requirement: Scores follow the day
For a scenario with needs, an item about acknowledging his feeling SHALL score full only when the named feeling fits
his mood, and an item about helping with what matters most SHALL score full only when the help was for the day's own
worry.

#### Scenario: The 2026-12-08 dog day
- **WHEN** the logged turns of that session are scored (sad named for a scared man, a video call for a party offered on a
  dog day, the dog hint missed)
- **THEN** "Acknowledges his emotion" scores 1, "Offers help for what matters most" scores at most 1, the item about his
  hints scores at most 1, and the total is below 18

### Requirement: Feedback points chosen by the server
The debrief SHALL contain at most three feedback points, in this order: the critical error (if any), the most important
thing to improve, and one thing done well. The thing to improve SHALL be chosen by a priority list in the scenario data,
not by the order of the rubric. Praise SHALL only go to an item with evidence from this conversation.

#### Scenario: A missed worry comes first
- **WHEN** the student missed the dog cue and also never offered a small step
- **THEN** the point to improve is the missed dog cue

#### Scenario: Nothing done well
- **WHEN** no item has evidence from the conversation
- **THEN** there is no praise point

### Requirement: A feedback point names the moment
Each feedback point SHALL say what happened in which turn (the patient's line or the student's own words), what it did,
and what the student could have said at that moment, built from templates and fixed phrases in the scenario data. It
SHALL also carry a sticky-note text of at most eight words.

#### Scenario: Missed cue
- **WHEN** the point to improve is the missed dog cue in turn 4
- **THEN** its text says that in turn 3 he talked about Max and the student moved on, its better phrase asks about Max,
  and its note is short, for example "Ask about what he hints at"

#### Scenario: Wrong feeling
- **WHEN** the point to improve is that the student named sadness while he was afraid
- **THEN** its text names both feelings and one clue of his fear from the day (for example the night notes)

### Requirement: Feedback points have a voice
The AI server SHALL return each feedback point's text and better phrase with audio in the doctor's voice from the
scenario data, rendered when the debrief is requested.

#### Scenario: Debrief response
- **WHEN** Unity requests the debrief of a disappointed patient conversation
- **THEN** every feedback point has its text, better phrase, note and the audio for the text and the better phrase
