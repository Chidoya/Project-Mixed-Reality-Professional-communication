# Spec Delta

## Purpose

Makes every playthrough of a scenario different by drawing the patient's state of the day (mood, body and hidden worry), so the
student has to observe and listen instead of repeating answers from an earlier try.

## ADDED Requirements

### Requirement: A day is drawn per playthrough
For a scenario that defines days, every playthrough SHALL draw one mood, one body state and one hidden
worry at random. The same day SHALL be used from the clipboard briefing until the debrief. Try again SHALL draw a new day.

#### Scenario: Two playthroughs
- **WHEN** the student plays scenario 1, chooses Try again and plays again
- **THEN** the second playthrough draws its own mood, body state and worry, which may differ from the first

#### Scenario: No same worry twice in a row
- **WHEN** the student chooses Try again
- **THEN** the new day never has the same hidden worry as the playthrough before

#### Scenario: Scenario without days
- **WHEN** a scenario file has no days
- **THEN** the conversation works exactly as before

### Requirement: A day can be forced
A developer SHALL be able to force a specific mood, body state and worry through a setting, so tests
and demos are repeatable.

#### Scenario: Forced angry day
- **WHEN** the setting forces the angry mood
- **THEN** every playthrough uses the angry mood

### Requirement: The mood shapes the conversation
The mood SHALL set the patient's opening line, how he speaks, the emotions he may show and which nursing techniques lower
his tension most: positive offers when sad, reassurance and explaining what comes next when afraid, acknowledging his
frustration when angry.

#### Scenario: Afraid patient is reassured
- **WHEN** the mood is afraid and the student calmly explains what happens next
- **THEN** his tension drops more than for the same sentence on a sad day

#### Scenario: Angry patient opening
- **WHEN** the mood is angry
- **THEN** his opening line sounds frustrated and his face may show anger

### Requirement: The end condition fits the mood
The last phase SHALL end the conversation as resolved only after the step that fits the mood: a small step or another
way to join the birthday (sad), a concrete next step or time (afraid), or a small step after his frustration was
acknowledged (angry).

#### Scenario: Video call on an afraid day
- **WHEN** the mood is afraid and the student only offers a video call without reassuring him
- **THEN** the conversation does not end as resolved on that sentence

### Requirement: The body today limits what he accepts
The body state SHALL add facts the patient may tell (pain level, slept badly, nauseous) and the patient SHALL decline
offers that do not fit it, such as a drink while he is nauseous.

#### Scenario: Nauseous patient
- **WHEN** the body state is nauseous and the student offers him a drink
- **THEN** he declines and may say he feels sick

### Requirement: The hidden worry must be discovered
The hidden worry SHALL NOT be in the briefing or the opening. The patient SHALL only tell it after the student asked an
open question or named his emotion and his trust reached the scenario's threshold. Before that he may only hint at it.

#### Scenario: Closed questions only
- **WHEN** the worry is his dog alone at home and the student only asks closed questions
- **THEN** the patient never mentions the dog

#### Scenario: Open question with enough trust
- **WHEN** the student asks what worries him most today and his trust is above the threshold
- **THEN** the patient tells that his dog is alone at home

### Requirement: Help for the worry counts as a positive offer
An offer that answers the day's hidden worry SHALL count as a positive offer that can end the conversation well. An
offer for another worry SHALL count less. The granddaughter's birthday SHALL only come up by itself on a day whose
worry is the birthday; on other days the patient SHALL only talk about it when the student asks.

#### Scenario: Dog worry
- **WHEN** the worry is the dog and the student offers to call a neighbour or family to look after it
- **THEN** his tension drops clearly and the conversation can end as resolved

#### Scenario: Dog day without the birthday
- **WHEN** the worry is the dog and the student does not ask about the card or his family
- **THEN** the patient does not bring up his granddaughter's birthday

#### Scenario: Birthday offer on a dog day
- **WHEN** the worry is the dog and the student only offers a video call for the birthday
- **THEN** it helps a little, but less than help for the dog

### Requirement: Clues before he speaks
The clipboard briefing SHALL show short night-shift notes that match the day, and room 1A SHALL show the mood with props
before the conversation starts. The clues SHALL NOT name the mood or the hidden worry, and the case text SHALL NOT
point to one worry as the solution.

#### Scenario: Sad day in room 1A
- **WHEN** the student enters room 1A on a sad day
- **THEN** the breakfast tray is untouched and the curtains are closed, and the clipboard notes say he refused
  breakfast

#### Scenario: Goal list on a dog day
- **WHEN** the hidden worry is the dog
- **THEN** the clipboard's goal list asks to find out what worries him most, and does not suggest the birthday as
  the answer

### Requirement: The day is logged
The session log and the debrief data SHALL include the day, so a teacher can see which mood, body state and
worry the student met and whether the worry came up.

#### Scenario: Saved session
- **WHEN** a conversation ends and the session is saved
- **THEN** the saved session names its mood, body state and hidden worry, and whether the worry was discovered
