# Spec Delta

## ADDED Requirements

### Requirement: He knows what happened at his bed
Each turn the patient SHALL know his posture (lying flat, sitting up in bed, sitting on the edge) and the bedside
actions already done in this conversation. An offer of an action already done SHALL be answered as done (for example
"I just had some, thanks.") with `accepts: false`; an offer to sit up while he already sits SHALL be answered the same
way.

#### Scenario: Water offered after the drink
- **WHEN** `gave_water` happened and the student says "Would you like some water?"
- **THEN** he says he just had some, `accepts` is false and nothing unlocks again

#### Scenario: Posture in his words
- **WHEN** the bed was raised and he talks about lying in bed
- **THEN** he does not ask to sit up or to get back into bed as if he still lay flat

### Requirement: No copied action reactions
A reply in a spoken turn SHALL NOT be (or contain) a reaction line of a bedside event, and SHALL NOT ask for a bedside
action that was already done. Such a reply SHALL be rejected and the actor asked once more; if it still does, a reserve
line of his mood is used.

#### Scenario: Reaction of sitting up after an offer of water
- **WHEN** he sat up earlier ("Thank you. I can see more of the room now.") and now the student says "Yes, I will give
  you water."
- **THEN** his reply is not "Thank you. I can see more of the room now." but an answer to the offer of water

#### Scenario: Asking for water again
- **WHEN** `gave_water` happened and the model's reply is "I'm thirsty. Could I have some water please?"
- **THEN** that reply is rejected and another line is used
