# patient-needs

## ADDED Requirements

### Requirement: He knows his diagnosis
On every day the patient SHALL know what the doctor told him: an infection around his new knee, antibiotics through
the drip, a few more days in hospital. He SHALL NOT ask what is wrong with his leg as if nobody told him, and his
opening line SHALL NOT say that nobody tells him anything.

#### Scenario: Afraid day opening
- **WHEN** a conversation starts on the afraid day
- **THEN** his first line shows he heard about the infection and asks or worries about what it means, not what it is

#### Scenario: Asked what the doctor said
- **WHEN** the student asks "What did the doctor tell you?"
- **THEN** he answers in his own words that it is an infection around the new knee and that he needs the antibiotics
  for a few more days

### Requirement: He wants to understand his illness
His need to understand SHALL come up as one of his own questions about the diagnosis he already knows (why it takes so
long, whether it is serious, why the drip), in his own words. The need SHALL be met when the student answers his
question honestly and in plain words, without new medical facts. It SHALL be partly met when the student first asks
what he already knows or understood, says honestly that the doctor decides, or gives a concrete moment.

#### Scenario: Honest answer
- **WHEN** he asks why it takes so long and the student says the antibiotics need a few days through the drip to get
  the infection under control
- **THEN** the need is met and he shows he understands it a bit better

#### Scenario: First asks what he knows
- **WHEN** the student asks what the doctor already told him, and does not explain anything after that
- **THEN** the need is partly met, and the debrief advises to also explain it in plain words

#### Scenario: Nothing explained
- **WHEN** the talk ends without an answer to his question
- **THEN** the debrief says he still did not understand his illness and gives a better phrase that explains it

### Requirement: Checklist line for understanding
The needs checklist on the Goal page SHALL name this need as helping him understand his illness, without telling the
answer.

#### Scenario: Goal page
- **WHEN** the student opens the Goal page
- **THEN** the checklist shows the line "Help him understand his illness"
