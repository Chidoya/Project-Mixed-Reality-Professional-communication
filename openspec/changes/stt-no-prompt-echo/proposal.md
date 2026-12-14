# Proposal

## Why

In Liam's playtest of 2026-12-14 (session `53c5da1367ef`) 9 of the 34 student turns were "A nurse talks to a patient
in hospital.", a sentence nobody said. It is the fixed start of the initial prompt `speech.py` gives Whisper; on
silence, breathing or room noise Whisper writes the prompt back. The server treated each one as a student turn, the
patient answered it (often "It feels pointless..."), the meters moved and the debrief judged it. This breaks every
conversation, with every patient, so it comes first (roadmap 32).

## What Changes

- The initial prompt for Whisper no longer starts with a fixed sentence; only the hint words (scenario vocabulary,
  the nurse's name) stay as prompt and hotwords.
- Segments Whisper itself marks as probably no speech (`no_speech_prob` high and `avg_logprob` low) are dropped.
- A transcript that is (almost) only the prompt or only hint words is a phantom: the server answers it like an echo
  (`{"echo": true, "phantom": true}`), so Unity ignores it silently and keeps listening. No turn, no meter change, no
  "could you repeat that". Phantoms are kept in the session file (`phantoms`) to see how often it still happens.

## Capabilities

### New Capabilities

### Modified Capabilities
- `ai-conversation`: speech that was not said (silence or noise turned into text) is never a student turn.

## Impact

- `Tools/AiServer/speech.py` (prompt, segment filter), `Tools/AiServer/server.py` (`/turn/audio` phantom check),
  `Tools/AiServer/engine.py` (`phantoms` in the session transcript). Owner: Liam.
- Unity: none. The existing echo path (`AiTurn.echo` in `AiTalkClient`, Liam) already ignores such a turn.
- Scenes: none (Prototype1 uses it through the AI server).
- No texts, scores or labels change: nothing for the content expert to review.
