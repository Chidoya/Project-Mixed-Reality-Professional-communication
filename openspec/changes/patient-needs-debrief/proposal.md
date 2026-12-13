# Proposal

## Why

Explore session 2026-12-12 (Jalil): the patient talks generically and the doctor's feedback is general and simplistic.
Both have one cause: the system only knows which label fell, not what the patient needed at that moment and whether the
student responded to it. A scripted session of 2026-12-08 (afraid, high pain, dog Max) scored 18/18 although the student
named the wrong feeling ("sad" for a scared man), missed his hint "I keep thinking about Max at home" (and asked about a
birthday instead), never asked about his pain (7/10 on the clipboard) and offered a video call for a party that did not
exist that day. Saying nothing scores 6/18 and the doctor then praises "You stayed within your role". Five of the nine
items can only score 0 or 2, the feedback is one of 27 fixed sentences, and which weak point is named depends on the
order of the rubric. This change gives the patient needs and cues, lets the scoring and the feedback follow them, and
prepares the engine for the nursing rubric of roadmap 4 (items, levels and conditions as data).

## What Changes

- **Needs of the day.** Each day (mood, body, worry) gives the patient a few needs, as data: feel that his feeling is
  seen, know why he stays, have something to do, his pain or nausea taken seriously, and his hidden worry. The server
  tracks per need whether it was met, partly met or not, in which turn and by which sentence.
- **Cues.** When the patient's reply hints at an open need (Max, his leg, "nobody tells me anything"), that is a cue.
  The server checks whether the student's next sentence picks it up, and logs a followed or missed cue.
- **The patient speaks from his needs.** The actor gets how he feels and how much he trusts the nurse in words instead
  of numbers, the needs that are still open (never said out loud), one instruction for this turn from Python (relief when
  a need was met, let a cue show when it has been quiet), and two or three example lines per mood.
- **Scoring by levels with conditions (data).** A rubric item lists levels (2, 1, 0) with conditions such as need met,
  need partly met, cue followed, worry discovered, trust or tension at the end, number of turns, and caps such as
  "jargon: at most 1". The feeling must fit his mood, help must fit today's worry, and doing nothing earns nothing. The
  old `scoring` format keeps working for the other scenarios. The maximum for the disappointed patient stays 18.
- **Feedback points chosen by the server.** At most three: the critical error, the most important thing to improve
  (a missed cue of the worry, a wrong feeling, a need that was never met, an offer that came too early, a repeated
  technique) and praise with evidence. Each point names the moment ("In turn 4 he said ... You asked about the
  birthday."), gives a better phrase that fits that moment and a short sticky-note text.
- **The doctor's voice is rendered live.** The server renders the feedback points with Piper in the doctor's voice,
  like the patient's replies; the pre-rendered clips stay as fallback for scenarios without feedback points.
- **The memory replays the moment of the improvement point** when there is no critical error.

## Capabilities

### New Capabilities
- `patient-needs`: the needs of the patient per day, when they count as met or partly met, cues and their follow-up,
  and how the actor is guided by them.
- `debrief-scoring`: how the AI server turns a conversation into rubric scores (levels, conditions, caps, no free points)
  and chooses and words the feedback points.

### Modified Capabilities
- `doctor-debrief`: "Score, rubric and better phrases" (the doctor uses the server's feedback points, their notes and a
  live voice) and "Memory replay" (the improvement point's moment when there is no critical error).

## Impact

- **Server (Liam's area, coordinate with Liam):** new `Tools/AiServer/needs.py`; `engine.py` (session needs, cue
  tracking, actor prompt, day overlay), `debrief.py` (levels, feedback points), `server.py` (live doctor voice in
  `/session/{id}/debrief`), `scenarios/disappointed_patient.json` (`needs`, `feeling_words`, `examples`, rubric levels,
  `debrief.templates_en`, `debrief.doctor_voice`), `tests/`.
- **Unity (Liam's area):** `Assets/Hospital/Scripts/AiTalk/AiTalkData.cs` (feedback points), `Assets/Hospital/Scripts/
  Debrief/DebriefData.cs`, `DebriefDirector.cs` (feedback step and memory), `Assets/Hospital/Data/Debrief/
  DebriefLines_Scenario1.json` (note for item 7). Scenes `Assets/_Project/Scenes/Prototype1.unity` and
  `Prototype1_LOD.unity` (Jalil) use the debrief; no scene rebuild is needed.
- **Depends on** `conversation-quick-fixes` (clean labels, no echo turns, baseline measurement). Overlaps the open
  changes `debrief-per-day`, `debrief-in-english`, `less-scripted-patient`, `patient-reacts-more` and
  `pov-thoughts-explain` (same functions); build on `jalil` at `5b3cde5` or later.
- **Roadmap 4** (score according to the nursing rubric) can then be filled in as data.
- **Content review needed:** needs, cue words, feeling words, example lines, rubric levels, feedback templates and
  better phrases are written by Claude and must be checked by the content expert or a nursing teacher before the lector
  playtest.
