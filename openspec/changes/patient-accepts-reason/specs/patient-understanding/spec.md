# patient-understanding

## ADDED Requirements

### Requirement: The patient shows he understood why he stays
The first time the student honestly explains why he has to stay, the patient SHALL show once, briefly and in his own
words, that he understands the reason, in a tone that fits the mood of the day. Explaining it again SHALL NOT repeat
the acknowledgment.

#### Scenario: Angry day
- **WHEN** on an angry day the student says "The infection around your knee still needs the antibiotics through the drip"
- **THEN** the patient answers grudgingly that it makes sense now, and stays annoyed but not opposed

#### Scenario: Explained twice
- **WHEN** the student explains the reason a second time
- **THEN** the patient does not repeat that he understands

### Requirement: Too early still lands a little
An explanation of the reason that comes in the first phase SHALL still lead to the acknowledgment, with half the
effect on tension and trust instead of none.

#### Scenario: Explained in the first minute
- **WHEN** the student explains the reason in the withdrawn phase
- **THEN** the patient acknowledges it and the tension drops less than later in the conversation

### Requirement: No discharge demand after he knows why
After the acknowledgment the patient SHALL NOT ask again when he can go home or say that the doctor must tell him so.
He MAY still be sad or frustrated about staying.

#### Scenario: Later in the conversation
- **WHEN** the conversation goes on after the acknowledgment
- **THEN** no answer of the patient asks to go home

### Requirement: The debrief names the moment
The debrief SHALL list the turn where the patient understood why he stays as a positive moment.

#### Scenario: Debrief
- **WHEN** the student explained the reason and the patient acknowledged it
- **THEN** the debrief shows the moment "He understood why he has to stay"
