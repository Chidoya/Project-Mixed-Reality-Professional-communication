# Tasks

## 1. Status and HUD

- [x] 1.1 Add `TalkStatus` (the six states and the pure function `From(npcSpeaking, npcBusy, conversationStarted, micState)` with the priority of the spec) in `Assets/_Project/Scripts/AiTalk` and verify with a batchmode compile check
- [x] 1.2 Add `TalkStatusHud`: head-following world-space canvas at the top centre (1.1 m, about 18 degrees up, smoothed), icon from simple shapes plus one word, words and colours as inspector fields, a state shown only after it held 0.15 s, redraw only on change; visible only while `PrototypeFlow` is `Talking` and the conversation has not ended; verify with a compile check
- [x] 1.3 Build the HUD in Prototype1 through a small setup class called from `Prototype1SceneBuilder`, rebuild Prototype1 and verify the HUD object and its references are in the saved scene

## 2. The sign in room 1A

- [x] 2.1 `PrototypeFlow`: stop adding the microphone status to the "Talk Hint" sign (tips and "Finishing the conversation..." stay; `VoiceActivityTalk.StatusText` stays for the Dev page); verify in the smoke test of 3.1 that the sign has no status line

## 3. Tests and documentation

- [x] 3.1 New smoke test `RunTalkStatusHud` (no AI server): HUD hidden in the lobby, after choosing a mode and starting the shift and moving to the patient it shows Getting ready at the top centre of the view, the sign shows only the tips, the HUD stays at the top when the head turns; check first whether starting a conversation without the server logs errors and, if so, drive the stage without starting it; screenshot; verify it passes
- [ ] 3.2 `RunPrototype1` (AI server): check Speaking while the patient talks, Listening after it, Thinking after a sent sentence, still visible in the patient view (screenshot with the emotion HUD, no overlap) and hidden at the doctor; Liam runs it if the server is not available here (code done; needs the AI server, Liam runs it)
- [x] 3.3 Run the regression smoke tests without the AI server (`RunPrototype1DevMode`, `RunScenario1Patient`, `RunMemoryReplay`, `RunDebriefReflection`, `RunDebriefFeedback`) and verify they pass
- [x] 3.4 Update `ARCHITECTURE.md` (Prototype1 section: the status HUD, its states and priority, where the sign's status went) and verify it matches the spec `talk-status`
- [x] 3.5 Run the Unity batchmode compile check and verify `build.log` has no compiler errors; state in the report whether it was tested on the Quest 3

## Workflow follow-up

- Set roadmap item 3 to `bezig` when the apply starts and to `klaar` after the archive (`openspec/ROADMAP.md`).
- In Notion, "Roadmap 3" is In progress without an Assignee: set the Assignee before starting.
- Archive with `/openspec-archive-change` after `dev-mode-start-choice`, so the specs land in order.
