# Proposal

## Why

The rubric asks the student to "suggest one small thing he can do in bed (sit up? a drink?)", but today that only
exists as words: nothing happens in the room when the patient agrees. Roadmap item 5 asks for real actions at the bed,
sent to the AI server as events so they are logged and can be scored later.

## What Changes

- Two actions at the bed of room 1A in Prototype1: **give water** (a cup from a small cart in the room) and **help him
  sit up** (an action button on the patient).
- An action becomes possible only when the student **offers it in words and the patient says yes**. The AI server
  tells Unity per turn which action was offered and whether the patient accepts. He may decline (for example when
  nauseous or still too withdrawn), and then the action stays locked until it is offered again.
- When the student does the action, Unity sends an event to the AI server (`POST /session/{id}/event`). The server logs
  it like a turn and returns a **short fixed reaction** of the patient with his voice ("Thank you. That helps a bit.").
- Actions do **not** change tension, trust or the rubric score for now; they only show up in the session log (and later
  in the rubric of roadmap item 4).
- Not now: the tablet and a real video call (later roadmap work), actions in other scenarios.

## Capabilities

### New Capabilities
- `bedside-actions`: offering, accepting and doing physical actions at the patient's bed, and how they reach the AI
  server and the log.

### Modified Capabilities
- `ai-conversation`: the reply of a turn also says which bedside action was offered and whether the patient accepts it.

## Impact

- Server (Liam): `ActorOutput` gets `accepts`, the turn result gets `offered_action` and `accepts`; scenario JSON gets
  an `actions` block (offer keywords, event name, reaction lines); `/session/{id}/event` returns a reply with audio.
  Depends on `varied-patient-day` (the body of the day decides what he declines).
- Unity (Liam, `Assets/Hospital`): new `BedsideAction` components (water cup with a grab interactable, sit-up button),
  the patient switches to a sitting pose in bed; `AiNpc` plays the reaction. Room 1A props are built by
  `PatientPovSetup`, called once from `Prototype1SceneBuilder` (Jalil's builder, scene
  `Assets/_Project/Scenes/Prototype1.unity`): ask Jalil before changing it.
- **Content review needed**: the reaction lines and the rules for when he declines are written by Claude.
