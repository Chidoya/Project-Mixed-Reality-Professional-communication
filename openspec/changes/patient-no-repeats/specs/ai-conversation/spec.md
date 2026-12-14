# Spec Delta

## ADDED Requirements

### Requirement: The patient does not repeat himself
The patient SHALL NOT say a sentence of four or more words that is (almost) the same as one he already said in this
conversation. When the language model keeps repeating after one retry, the server SHALL drop the repeated sentences,
and when nothing new is left it SHALL use a short line from the scenario's fallback lines that he has not said
yet.

#### Scenario: The model repeats twice
- **WHEN** the patient already said "It feels pointless. Lying here doing nothing makes me feel useless." and both the
  first and the second model reply are that same line
- **THEN** the patient says another line he has not said in this conversation

#### Scenario: Part of the reply is new
- **WHEN** the second reply is "I'm thirsty. Could I have some water please?" and he already said "Could I have some
  water please?"
- **THEN** he only says "I'm thirsty." if it has four or more words, otherwise a fallback line he has not said yet
