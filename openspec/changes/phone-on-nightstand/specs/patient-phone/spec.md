## ADDED Requirements

### Requirement: His phone lies on the nightstand

In room 1A of Prototype1 the patient's phone SHALL lie on his nightstand at the start of every conversation, whatever
the day. On a day that starts `on_phone` the phone SHALL be in his hand until his opening line and SHALL then lie on
the nightstand. The ring of the `phone_ring` interruption SHALL sound from the phone. There SHALL be no tablet.

#### Scenario: A day without a phone call
- **WHEN** a conversation starts on a day whose start is `lying`, `asleep`, `getting_up` or `crying`
- **THEN** his phone lies on the nightstand

#### Scenario: Found on the phone
- **WHEN** the day starts `on_phone`
- **THEN** the phone is in his hand, and after his opening line it lies on the nightstand

### Requirement: The phone is handed over only after his yes

The phone SHALL be locked (cannot be taken) until the patient accepts a call offer (`video_call`) or his phone rings.
Unlocked, it SHALL glow; handed to his hand it SHALL stay there with its screen lit. Released anywhere else it SHALL go
back to the nightstand.

#### Scenario: He says yes to a call
- **WHEN** the student offers to call his family and he accepts
- **THEN** the phone glows, and handing it to him sends the event `video_call` once and lights its screen

#### Scenario: No yes
- **WHEN** the student grabs the phone before he accepted a call and it is not ringing
- **THEN** it cannot be taken

### Requirement: Handing the ringing phone answers it

When the `phone_ring` interruption happens, the phone SHALL unlock. Handing it to him SHALL send the event
`answered_phone`; the server SHALL then count the interruption as handled (its `handled_effect`, once), also when the
student's next sentence did not answer it in words.

#### Scenario: The student hands him the ringing phone
- **WHEN** his phone rings and the student hands it to him before or after the next sentence
- **THEN** the event `answered_phone` is logged and the interruption counts as handled once

### Requirement: The server speaks of his phone

The scenario SHALL describe the video call as a call on his phone (offer text, event description); no prompt text SHALL
mention a tablet. The `video_call` offer SHALL also be recognised with "call", "phone" or "ring" phrases ("set up a
call", "with my phone", "call her").

#### Scenario: A call offer without the word video
- **WHEN** the student says "Do you want me to set up a call with your granddaughter?" and he accepts
- **THEN** the turn has `offered_action` `video_call` and `accepts` true
