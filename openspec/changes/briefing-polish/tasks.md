# Tasks

## 1. Unity (Liam, `Assets/Hospital/Scripts/Briefing`)
- [x] 1.1 `BriefingScript.Step.Button` and `BubbleMaxChars`; fill from `BriefingLines.json`
- [x] 1.2 `ControllerButtonHighlight` (pulsing emissive ring, offsets per button) and haptics at step start and repeat
- [x] 1.3 `SpeechBubble` above each speaker; `BriefingDirector` routes lines, splits long ones; front panel only for the
      thought and Replay handover
- [ ] 1.4 `BriefingSetup`: highlights on both controllers, bubbles on the colleagues; rebuild Prototype1

## 2. Tests
- [ ] 2.1 `RunShiftBriefing`: highlight on the right button per step and off after; handover in the bubble, front panel
      empty; thought in front; screenshots

## 3. Wrap up
- [x] 3.1 `ARCHITECTURE.md` (briefing section)
- [ ] 3.2 ROADMAP row
- [ ] 3.3 `openspec validate --all --strict`; batchmode compile check; vibration and bubble readability not tested on the
      Quest 3 until a headset test
