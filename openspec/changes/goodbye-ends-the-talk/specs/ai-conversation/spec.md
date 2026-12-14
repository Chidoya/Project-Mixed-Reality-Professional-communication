# Spec Delta

## MODIFIED Requirements

### Requirement: Conversation endings
A conversation SHALL end when the student says goodbye (resolved when all of the patient's needs on the checklist are
met, otherwise goodbye), when it escalates (tension 100 or trust 0), on a critical error (for example promising a
discharge, confirmed by keywords and a model check) or when the student holds B. A scenario without needs MAY still end
as resolved when it reaches its END phase. Every ending SHALL show a black screen with the reason before the player
goes to the doctor.

#### Scenario: Critical error
- **WHEN** the student promises the patient he can go home
- **THEN** the patient reacts once, the screen goes black with CRITICAL ERROR and the error's explanation, and then the
  player stands at the doctor

#### Scenario: Insult escalates
- **WHEN** the student insults the patient
- **THEN** the patient tells the student to leave and the conversation ends as escalated

## ADDED Requirements

### Requirement: Goodbye ends the conversation
In a scenario with needs, agreeing to a small step SHALL NOT end the conversation. The conversation SHALL end when the
student takes leave of the patient; he SHALL answer with a short goodbye before it ends. A sentence that only leaves
for a moment ("I'll be right back with your water") SHALL NOT end it.

#### Scenario: He agrees to sit up
- **WHEN** the patient says yes to sitting up
- **THEN** the conversation goes on, the student can help him sit up and he reacts to it

#### Scenario: Goodbye with all needs met
- **WHEN** every need on the checklist is met and the student says "Take care, I'll come back this afternoon. Goodbye."
- **THEN** he says goodbye, the conversation ends as resolved and the player goes to the doctor

#### Scenario: Goodbye too early
- **WHEN** the student says goodbye while a need is still open
- **THEN** he says goodbye, the conversation ends as goodbye and the debrief names the open needs

#### Scenario: Leaving for a moment
- **WHEN** the student says "I'll be right back with your water"
- **THEN** the conversation goes on
