# Spec Delta

## Purpose

Gives an AI character a small set of needs per day, tracks whether the student meets them and picks up the character's
cues, and lets those needs guide how the character talks, so the conversation and the debrief follow the same model.

## ADDED Requirements

### Requirement: Needs of the day
A scenario with days SHALL give the character needs from its data: needs of the base scenario plus needs added by the
day's mood, body and worry. Each need SHALL be open at the start, except the day's hidden worry, which SHALL stay hidden
until the worry is discovered.

#### Scenario: Afraid, high pain, dog
- **WHEN** a session starts with the day afraid + high pain + dog
- **THEN** the patient's needs are: his feeling is seen, he knows why he stays, he has something to do, his pain is
  taken seriously, and the dog (hidden)

#### Scenario: No pain on a fine day
- **WHEN** the day's body is fine
- **THEN** there is no pain need

### Requirement: A need is met or partly met
After each student turn, the server SHALL mark a need as met or partly met when that turn fulfils the need's condition
in the data (labels and/or words), and SHALL remember the first turn and sentence that did so. A need once met SHALL
stay met.

#### Scenario: Explaining why he stays
- **WHEN** the student honestly explains that the infection needs antibiotics here
- **THEN** the need "know why he stays" is met in that turn, with that sentence as evidence

#### Scenario: Deferring without explaining
- **WHEN** the student only says that the doctor decides about going home
- **THEN** the need "know why he stays" is partly met

### Requirement: The named feeling must fit
The need to have his feeling seen SHALL only be met when the student names a feeling that belongs to the patient's mood
at that turn (the day's mood, or the mood after a mood shift). Naming another feeling SHALL count as partly met and SHALL
be remembered with the word the student used.

#### Scenario: Sad for a scared man
- **WHEN** the day's mood is afraid and the student says "I can see you're really sad and disappointed"
- **THEN** the need is partly met and the log keeps that the student named "sad" while he was afraid

#### Scenario: Scared for a scared man
- **WHEN** the day's mood is afraid and the student says "You seem really worried about your knee"
- **THEN** the need is met

### Requirement: Cues and follow-up
When the patient's reply contains a cue word of an open or hidden need, the server SHALL log a cue for that need (at
most one per reply, the most important need first). The student's next sentence SHALL count as following the cue when
it uses one of that need's follow words, meets or partly meets that need, or asks an open question about the cue;
otherwise the cue SHALL be logged as missed.

#### Scenario: The dog is mentioned and missed
- **WHEN** the patient says "I keep thinking about Max at home" and the student's next sentence asks about a birthday
- **THEN** the log has a missed cue for the dog in that student turn

#### Scenario: The dog is mentioned and followed
- **WHEN** the patient says "I keep thinking about Max at home" and the student asks "Who's Max?"
- **THEN** the log has a followed cue for the dog in that student turn

### Requirement: The character speaks from his needs
The actor SHALL get how the character feels and how much he trusts the nurse in words, not as numbers, and the needs
that are still open in his own words, with the instruction never to list them out loud.

#### Scenario: Prompt without numbers
- **WHEN** the actor is asked for a reply
- **THEN** its instructions contain no tension or trust number and do contain the open needs in the character's words

### Requirement: One instruction for this turn
The server SHALL give the actor at most one instruction for this turn from the needs: when a need was met in this turn,
let it show a little; otherwise, when an open need has had no cue for two replies and no other note applies, let that
need show in the reply. Existing notes (too early, repetition, understanding, interruptions, offers) SHALL take
precedence.

#### Scenario: Pain has been quiet
- **WHEN** the day has high pain, the pain need is open and his last two replies had no pain cue
- **THEN** the actor is told to let his pain show in this reply

#### Scenario: A need was just met
- **WHEN** the student's sentence met the need "feel heard"
- **THEN** the actor is told to let it show a little that this helped

### Requirement: Examples of how he talks
The actor SHALL get two or three example exchanges for the current mood from the scenario data, marked as examples from
other moments that must not be copied.

#### Scenario: Angry day
- **WHEN** the day's mood is angry
- **THEN** the actor's instructions contain the angry mood's example exchanges and not those of the sad mood

### Requirement: Scenarios without needs
A scenario without needs data SHALL run its conversation and its debrief exactly as before.

#### Scenario: The angry daughter
- **WHEN** a session of `angry_daughter` runs
- **THEN** no needs or cues are logged and its scores follow its existing rubric rules
