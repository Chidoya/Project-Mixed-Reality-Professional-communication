# Design

## Context

`InnerVoice` (`Assets/Hospital/Scripts/PatientPov/InnerVoice.cs`) listens to `PovController.PovChanged`. On entering
the patient view it waits for the fade, then plays one `InnerVoiceLines.Line`: first the need of the day's worry (once
per conversation), then one line per dominant emotion not heard yet. Lines come from
`Assets/Hospital/Data/PatientPov/InnerVoiceByWorry.json`, which `PatientPovSetup` copies into the `InnerVoiceLines`
asset; clips are made by `Tools/AiServer/tools/gen_inner_voice.py`.

`AiNpc` (`Assets/Hospital/Scripts/AiTalk/AiNpc.cs`) raises `TurnApplied(AiTurn)` after every turn. `AiTurn` already has
`labels` (the classifier labels of the student's sentence) and `phase` (`B1_withdrawn`, `B2_opening_up`,
`B3_considering`, `END`, `ESCALATED`). So no server change is needed.

## Goals / Non-Goals

**Goals**
- Every visit to the patient view tells the player something new and useful: how the last sentence landed (A) and what
  the patient misses now (B).
- All texts in data, editable without Unity knowledge; clips made by the existing generator.

**Non-Goals**
- No LLM-generated thoughts (option C of the explore). Possible later, behind the same "thought" slot.
- No visual clues in the room (option D, belongs to roadmap 9) and no replay of the student's sentence (option E).
- No change to scores, labels, the HUD or the room effects.

## Decisions

### 1. Data: one new file, `InnerThoughts.json`
`Assets/Hospital/Data/PatientPov/InnerThoughts.json`, with arrays so `JsonUtility` can read it:

```json
{
  "reaction_priority": ["unsafe", "false_discharge_promise", "false_promise", "dismissive", "...", "introduced_self"],
  "mistakes": ["unsafe", "false_discharge_promise", "false_promise", "dismissive", "...", "no_response"],
  "reactions": [ { "label": "jargon", "text": "What does that even mean? Just say it in normal words." } ],
  "needs": [ { "worry": "dog", "phase": "B2_opening_up", "text": "Nobody asks who's waiting at home. And I'm still stuck here." } ]
}
```

`unsafe` is not a classifier label but the server's `unsafe` flag of the turn; it comes first. A label without a
reaction line is skipped (the next label in the priority list is tried). `END` and `ESCALATED` have no need line. The
`neutral` set is used without a day and never names a worry. `InnerVoiceByWorry.json` and the emotion thoughts stay:
scenes without the AI conversation (Jalil's Scenario 1 with choice buttons) still use them.

Why one file: the content expert reviews all thoughts in one place, and the priority list is content (which mistake
the patient notices first), not code.

### 2. The asset: `InnerVoiceLines` gets reactions and needs
`InnerVoiceLines` (ScriptableObject) gets two lists, filled by `PatientPovSetup` from the JSON, each entry with text and
clip: `Reactions` (label, line) and `Needs` (worry, phase, line), plus `ReactionPriority` and `Mistakes` (string lists),
`Gap` (pause between A and B, default 0.4 s) and `MaxSeconds` (8). The emotion lists stay in the class for now but are
no longer played.

### 3. Choosing the thoughts (`InnerVoice`)
`InnerVoice` finds the `AiNpc` in the scene (or uses `_npc`) and listens to `TurnApplied` and `ConversationStarting`.
With an `AiNpc` and filled reactions/needs (`FollowsConversation`) it uses the logic below; otherwise the old emotion
thought.

State per conversation (reset on `ScenarioStarted` and a new day, as now):
- `_turnsSeen`: the turn count at the previous visit; `_lastNeedPhase`: the phase whose need was last played.
- On `TurnApplied`: remember the last turn's labels and phase, increase the turn count.

On entering the patient view (after the fade and `Delay`):

```
A = null
if turns > _turnsSeen:
    A = first label in ReactionPriority that is in lastTurn.labels and has a reaction line
B = need(worry, phase)
if B != null and phase == _lastNeedPhase and not (A is a mistake):
    B = null                       # no repeat within a phase, unless he just heard a mistake
play A, Gap, B   (stop early when the player leaves the view)
_turnsSeen = turns; if B played: _lastNeedPhase = phase
```

Before the first turn (Y right at the start) only B plays: the B1 need, which is the existing first thought. When both
are null nothing plays (same as now when nothing is new).

The subtitle shows A, then B (one at a time, same fade and place under the HUD). `LastLine` and `PlayedCount` stay for
the tests; add `LastReaction` and `LastNeed`.

### 4. Length
Lines are written short (A about 2 to 3 s, B about 3 to 4 s). `gen_inner_voice.py` prints the length of every clip and
warns when A plus B of any pair can exceed `MaxSeconds`. No cutting at runtime.

### 5. Clips
`gen_inner_voice.py` reads `InnerThoughts.json` and writes `thought_reaction_<label>.wav` and
`thought_need_<worry>_<phase>.wav` in `Assets/Hospital/Audio/PatientPov/`, with the patient's Piper voice and the
settings it uses now. Piper leaves long silences around short lines, so the generator trims the silence before and
after each clip (0.12 s margin). The old `thought_<worry>_<emotion>.wav` and `thought_<worry>_need.wav` stay for scenes
without the AI conversation.

## Risks / Trade-offs

- **Hints make it easy.** B could become a recipe. Mitigation: B says what he misses, never an action; content expert
  reviews; after a playtest decide whether the Guide on the clipboard says less.
- **Wrong labels give a wrong reaction.** With `qwen3.5:4b` labels are sometimes wrong (36/38 in the run of
  2026-12-10), and a wrong "she's not listening" feels unfair. Mitigation: reactions only for labels that are clear in
  the sentence; `fewer-wrong-labels` already removed the worst cases.
- **Spoiling the worry.** B in B2 and B3 may point at the worry. That is intended (it is his thought, after the student
  built trust), but B1 must stay as vague as the existing need line.
- **Players stay in the view.** The conversation goes on while the player listens; the thoughts are short and stop when
  the player presses Y again.

## Migration Plan

1. Liam chose (2026-12-10) to build this change before `patient-view-follows-day` and `handover-gives-context` are
   archived; archive those two first, then this one.
2. Rebuild Prototype1 (`Prototype1SceneBuilder.BuildScene`). The emotion thoughts and `InnerVoiceByWorry.json` stay for
   scenes without the AI conversation.
3. Rollback: reverting the commit restores the old behaviour.

## Open Questions

- Should a mistake reaction also lower the volume of the room sound or add a short effect? (Not now.)
- Do we want a reaction for a turn with no labels at all ("..."), or silence? Default: silence.
