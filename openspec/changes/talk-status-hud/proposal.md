# Proposal

## Why

With the hands-free microphone the student cannot see when the patient is listening and when to wait. Today that status
is only a line on a sign in room 1A, which the player only sees when looking at it, so students talk over the patient
or wait without knowing the AI is still thinking (roadmap item 3).

## What Changes

- A small status HUD at the top of the player's view during the conversation: an icon with one word for what the
  patient does now: **Getting ready**, **Listening**, **Hearing you**, **Thinking**, **Speaking**, or **Microphone off**.
- Shown in the nurse view and in the patient view, only while a conversation runs; hidden in the lobby, at the doctor
  and during the debrief.
- It only shows whose turn it is, never trust, emotion or how well the conversation goes, so the rule "no feedback in
  the nurse view" still holds.
- The sign in room 1A keeps only the tips (talk in English, Y: patient view, hold B: finish); the microphone status
  moves to the HUD.

## Capabilities

### New Capabilities
- `talk-status`: shows the player whose turn it is in the voice conversation (getting ready, listening, hearing you,
  thinking, speaking, microphone off), where and when it is visible, and that it carries no feedback on the conversation.

### Modified Capabilities
(none: the existing requirements of `ai-conversation` and `patient-view` stay true. The hint that the patient is getting
ready, required by `ai-conversation`, is now given by the HUD.)

## Impact

- Scene: `Assets/_Project/Scenes/Prototype1.unity`, rebuilt by `Prototype1SceneBuilder` (owner Jalil). Code in
  `Assets/_Project` only: a new HUD component, `PrototypeFlow` (the sign without the status line). Liam's `AiNpc` is
  only read (`IsSpeaking`, `Busy`, conversation started or ended), not changed.
- Built on `feature/jalil/dev-mode-start-choice` (not yet in `jalil`), because both touch the scene builder and
  `RunPrototype1`.
- No scenario texts, scores or AI labels change; the six status words are UI text, so nothing needs a review by the
  content expert.
