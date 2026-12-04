# Design

## Context

- `VoiceActivityTalk` (Jalil, `Assets/_Project/Scripts/AiTalk`) already knows the microphone state (`Off`, `Starting`,
  `Waiting`, `Ready`, `Hearing`, `Sending`, `Ended`) and has a `StatusText`. `PrototypeFlow` puts that text on the
  "Talk Hint" sign in room 1A under the tips, only while the stage is `Talking`.
- Liam's `AiNpc` exposes `IsSpeaking`, `Busy`, `ConversationSeconds` and `HasEnded`. It is read, not changed.
- `EmotionHud` is the existing head-locked HUD in the patient view (1.1 m, 22 degrees to the left, overlay materials so
  it draws on top). The new HUD sits at the top centre, so both fit in the patient view.
- The microphone state only updates while microphone frames arrive; in batchmode or without a microphone it stays `Off`.

## Goals / Non-Goals

**Goals:**
- One clear, always visible answer to "may I talk now?" during the conversation, in both views.

**Non-Goals:**
- No change to how the microphone listens or when sentences are sent (`ai-conversation` stays as it is).
- No sound cue for the turn; no status in `ShiftHospital` or the button scenarios.
- No feedback on the conversation in the HUD (spec `talk-status`).

## Decisions

- **New component `TalkStatusHud`** (`Assets/_Project/Scripts/AiTalk`, namespace `ProCommVR.AiTalk`): a small
  world-space canvas that follows the camera with smoothing like `EmotionHud`, 1.1 m ahead and about 18 degrees above the
  centre of the view, using the same overlay text material so walls do not cover it. Alternative: extend `EmotionHud`;
  rejected because that HUD only exists in the patient view and carries feedback, which this one must not.
- **The state is derived in one pure function** `TalkStatus.From(npcSpeaking, npcBusy, conversationStarted, micState)`
  with the priority of the spec: Speaking, Getting ready, Thinking, Microphone off, Hearing you, Listening. Getting ready
  comes before Thinking because `AiNpc.Busy` is already true while it connects to the server.
  The HUD reads `AiNpc` and `VoiceActivityTalk` each frame and only redraws when the state changes (no allocations per
  frame). Deriving Speaking and Thinking from `AiNpc` instead of only the microphone state makes them right even when the
  microphone is off or slow to update.
- **Visible while `PrototypeFlow.Current == Talking` and the conversation has not ended**; hidden otherwise (lobby,
  ending screen, doctor, debrief and memory replay, which run in the `Debrief` stage). It reads the POV only to keep
  working in the patient view; it does not hide there.
- **Icons from simple shapes, no image assets**: Listening a green ring, Hearing you three green bars, Thinking three
  grey dots that pulse, Speaking a blue speech bubble, Getting ready a grey ring that turns, Microphone off a red ring
  with a slash. Built from UI `Image`s with Unity's built-in sprites, so nothing needs a licence and it stays cheap on
  the Quest.
- **Words and colours are inspector fields** on `TalkStatusHud` (data, not code), in English like the rest of the UI.
- **The sign keeps the tips**: `PrototypeFlow` stops appending `_voice.StatusText`; the "Finishing the conversation..."
  text while holding B stays on the sign. `VoiceActivityTalk.StatusText` stays for the Dev page.
- **Built by `Prototype1SceneBuilder`** (a small setup class like `EmotionHudSetup`), so a rebuild gives the same scene
  for both developers.

## Risks / Trade-offs

- [A HUD at the top of the view can feel intrusive in VR] → Small (about 0.18 m wide at 1.1 m), semi-transparent
  background, smoothed following; the angle above centre is an inspector field to tune after a playtest.
- [It overlaps the patient view's emotion HUD] → The emotion HUD is 22 degrees to the left and lower; checked with a
  screenshot in the patient view in the smoke test.
- [States flicker between Listening and Hearing you on noise] → The microphone already needs a short moment of speech
  before Hearing; the HUD shows a new state only after it has held for 0.15 s (inspector field).
- [Can only be checked fully with the AI server] → A smoke test without the server covers the HUD, its place, Getting
  ready and the hidden states; `RunPrototype1` (AI server) checks Speaking, Listening and Thinking in a real conversation.
