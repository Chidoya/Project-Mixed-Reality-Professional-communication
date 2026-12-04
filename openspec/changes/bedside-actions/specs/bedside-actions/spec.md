# Spec Delta

## Purpose

Lets the student do small physical things for the patient at his bed (give water, help him sit up) after the patient
agreed to them in the conversation, and logs them on the AI server.

## ADDED Requirements

### Requirement: Actions unlock only after an accepted offer
A bedside action SHALL be possible only after the student offered it in the conversation and the patient accepted it in
his reply. Before that, the cup SHALL NOT be grabbable and the sit-up button SHALL NOT be shown.

#### Scenario: Offer accepted
- **WHEN** the student asks "Shall I help you sit up a little?" and the patient agrees
- **THEN** a "Help him sit up" button appears on the patient

#### Scenario: No offer
- **WHEN** the student walks to the cart and tries to take the cup without offering a drink
- **THEN** the cup cannot be taken

### Requirement: The patient may decline
The patient SHALL be able to decline an offered action, and SHALL decline when it does not fit his body today (see
`patient-day`). A declined action SHALL stay locked until it is offered again in a later turn.

#### Scenario: Nauseous patient declines water
- **WHEN** the patient is nauseous and the student offers a drink
- **THEN** he says no and the cup stays locked

### Requirement: Give water
After an accepted drink offer, the student SHALL be able to take the cup from the cart in room 1A and bring it to the
patient. When the cup reaches the patient's hand, the action SHALL count as done.

#### Scenario: Bringing the cup
- **WHEN** the student brings the unlocked cup to the patient's hand
- **THEN** the patient holds the cup and says a short thank-you line

### Requirement: Help him sit up
After an accepted sit-up offer, pressing the action button on the patient SHALL move him from lying to sitting up in his
bed, without leaving the bed.

#### Scenario: Sitting up
- **WHEN** the student presses "Help him sit up"
- **THEN** the patient sits up in the bed and says a short reaction line

### Requirement: Actions are events on the AI server
Every done action SHALL be sent once to the AI server as an event of the running session, logged like a turn, and SHALL
return one short reaction line of the patient with his voice. Actions SHALL NOT change tension, trust or the score.

#### Scenario: Logged action
- **WHEN** the student gives him water and the session is saved
- **THEN** the session log has an event "gave_water" and the trust meter did not move because of it

### Requirement: Actions reset with the conversation
Try again SHALL put the patient back lying down, the cup back on the cart and every action locked.

#### Scenario: Try again after sitting up
- **WHEN** the patient sits up and the student chooses Try again
- **THEN** he lies down again and the sit-up button is gone
