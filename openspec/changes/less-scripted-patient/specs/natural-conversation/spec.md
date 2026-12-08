# Spec Delta

## Purpose

Keeps the free conversation with a character from becoming a fixed recipe, so a student has to listen to the person in
front of them instead of repeating sentences that worked before.

## ADDED Requirements

### Requirement: Repeating a technique works less
When a scenario defines repeat factors, the same helpful technique used again in one conversation SHALL lower the
tension and raise the trust less each time. Harmful effects SHALL NOT be reduced. When a technique no longer has any
effect the character MAY say briefly that it feels like a trick.

#### Scenario: Naming the emotion three times
- **WHEN** the student names the patient's emotion in three different turns
- **THEN** the second time helps half as much as the first and the third time does not lower his tension

#### Scenario: Different techniques
- **WHEN** the student names his emotion once and asks an open question once
- **THEN** both have their full effect

### Requirement: An offer that comes too early does not land
When the scenario or the mood of the day marks a technique as too early in a phase, using it in that phase SHALL NOT
change tension or trust and SHALL NOT count for moving to the next phase. The character SHALL react to being rushed.
There SHALL be no extra penalty.

#### Scenario: Small step before he feels heard
- **WHEN** the student suggests sitting up in the first turn, before naming his emotion or asking how he is
- **THEN** his tension and trust stay the same and he says something like that the nurse is not listening yet

#### Scenario: Explaining too early on an angry day
- **WHEN** the mood is angry and the student explains why he must stay before acknowledging his frustration
- **THEN** the explanation has no effect yet

### Requirement: Each playthrough varies a little
When a scenario defines variation, every session SHALL draw small offsets for the tension and trust thresholds of its
phases and possibly an extra turn per phase, and SHALL log them. A good conversation SHALL never need fewer turns than
the scenario's minimum.

#### Scenario: Two sessions with the same day
- **WHEN** two sessions start with the same forced day
- **THEN** their phase thresholds may differ by a few points and both are saved in the session log

### Requirement: A person of the day
For a scenario with persons in its days, every playthrough SHALL also draw who the character is (his former job, what he
is proud of, how he talks). The person SHALL shape how he speaks and what he tells about himself when asked, and SHALL NOT
name family members that belong to a hidden worry.

#### Scenario: Asked about himself
- **WHEN** the student asks what he did for a living
- **THEN** he answers with the job of the day's person, in that person's way of talking

#### Scenario: Forced day without a person
- **WHEN** the forced day names only mood, body and worry
- **THEN** a person is drawn at random

### Requirement: The briefing does not give the recipe
The goal list on the clipboard SHALL describe what a good nurse does in general, without an order of steps and without
naming the answer (such as a drink or sitting up).

#### Scenario: Goal list
- **WHEN** the student reads the case on the clipboard
- **THEN** the goals do not suggest a specific offer and do not list the moods to name
