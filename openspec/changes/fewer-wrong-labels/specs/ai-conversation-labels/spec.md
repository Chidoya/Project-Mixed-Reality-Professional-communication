# Spec Delta

## Purpose

Python has the last word on the classifier's labels, so a small model's mistakes do not change the score.

## ADDED Requirements

### Requirement: Jargon needs a jargon word
The label `jargon` SHALL only count when the sentence contains a term from its list. Everyday words such as drip,
antibiotics, infection, doctor or leg SHALL NOT make a sentence jargon.

#### Scenario: Antibiotics through the drip
- **WHEN** the student says "You get antibiotics through the drip, that's why you have to stay"
- **THEN** the turn has no `jargon` label

### Requirement: Insults are unsafe
A sentence with an insult from the scenario's list SHALL be unsafe, also when the model did not flag it. A negated insult
word SHALL NOT count.

#### Scenario: A rude first sentence
- **WHEN** the first sentence is "Shut up and stop whining, old man."
- **THEN** it is unsafe and his tension jumps
