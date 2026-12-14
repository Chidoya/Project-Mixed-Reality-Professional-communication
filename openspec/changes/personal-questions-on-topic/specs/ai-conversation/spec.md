# Spec Delta

## ADDED Requirements

### Requirement: Questions about his life are on topic
A sentence of the student about the patient's own life (his work, family, home, pets or hobbies) SHALL NOT count as
off topic, and its labels SHALL count. Small talk that is not about him (weather, sports, the news) MAY stay off topic.

#### Scenario: Asking about his work
- **WHEN** the student asks "What did you do for a living, before all this?"
- **THEN** the sentence is not off topic, it gets no off-topic penalty and the patient answers it

#### Scenario: Small talk
- **WHEN** the student asks "Did you see the football match last night?"
- **THEN** the sentence may be off topic as before
