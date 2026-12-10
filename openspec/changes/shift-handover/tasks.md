# Tasks

## 1. AI server
- [x] 1.1 `handover` templates in `disappointed_patient.json` (intro, per mood, per body: what he took and did not take,
      per start situation, closing); `meta_for` returns `handover: [{text}]` from the drawn day, never the worry
- [x] 1.2 `POST /speak` (Piper, voice + length scale, cached); README endpoint table
- [x] 1.3 Fast test: handover for every mood/body/start combination is 4 to 6 lines, uses the night notes, no worry words

## 2. Unity: briefing (Liam, `Assets/Hospital`)
- [x] 2.1 `BriefingScript` ScriptableObject (steps: speaker, line, clip, condition, hint, timeout, demo trust) and
      `gen_briefing_lines.py` for the fixed clips
- [x] 2.2 `BriefingDirector`: fade to the briefing seat, run the steps, handover (fetch `/speak` during the tutorial,
      subtitles, fallback without voice), fade back to the lobby, then start the task
- [x] 2.3 Tutorial conditions: moved 0.6 m or turned, selected the handover sheet, spoke (microphone level, nothing sent),
      Y in, Y out
- [x] 2.4 Briefing room: seat, 2-3 colleagues and the night nurse (sitting where the prefab allows), handover sheet,
      via `UWardBuilder` / a `BriefingSetup` called once from `LiamPrototype1Setup`
- [x] 2.5 "Replay handover" on the clipboard Case page in the lobby, before the conversation

## 3. Unity: Jalil's code (tell Jalil)
- [x] 3.1 Y in the tutorial: a separate `ColleaguePov` (Liam) on the same Switch Pov action, Jalil's `PovController`
      unchanged (its HUD, room reactions and limits must not react); fixed demo trust; Y does nothing outside the tutorial
- [x] 3.2 `AiShiftStartButton` / `AiShift`: first start goes through the briefing; Try again skips it
- [x] 3.3 Smoke tests that start the shift: skip the briefing (`BriefingDirector.SkipForTests`, set by both launchers),
      plus a new `RunShiftBriefing` that plays it with simulated input (move, select, speech, Y in/out) and checks lobby
      + In progress at the end

## 4. Wrap up
- [x] 4.1 Rebuild Prototype1; update `ARCHITECTURE.md` (new section: briefing) and `README.md` (start of the game)
- [ ] 4.2 ROADMAP row and Notion task; content expert reviews tutorial lines, the colleague's thought and the templates
- [x] 4.3 `openspec validate --all --strict`; batchmode compile check
- [ ] 4.4 Headset: seated start, joystick, grabbing the sheet and Y on the Quest 3 (not tested on the Quest 3 yet)
