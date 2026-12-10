# Proposal

## Why

Playtest feedback 2026-12-10 (Liam) on the briefing (`shift-handover`):
- Highlight on the controller which button must be pressed: today there is only a text label next to the controller.
- Show the text above the person who is talking: today the subtitles hang in a panel in front of the camera, so the
  player does not see who speaks.

## What Changes

- **Button highlight:** in each tutorial step with a control, the button to use pulses (a yellow ring or glow at the
  button on the controller model) and the controller gives a short vibration when the step starts and when the hint
  repeats. The text label stays.
- **Speech above the speaker:** the colleague's and the night nurse's lines appear as a world-space speech bubble above
  their head, turned to the player. Long lines are shown in parts so the bubble stays small. Exceptions stay in front
  of the player: the colleague's thought in the colleague view (it is inner) and the Replay handover in the lobby (the
  night nurse is not there).

## Capabilities

### New Capabilities
- (none)

### Modified Capabilities
- `shift-briefing` (from `shift-handover`): adds the button highlight and the speech bubble.

## Impact

- Scene: `Assets/_Project/Scenes/Prototype1.unity` through Liam's `BriefingSetup` (rebuild). Liam's code only
  (`Assets/Hospital/Scripts/Briefing/`); Jalil's code is not touched.
- Uses the controller model of the rig (XRI Starter Assets `UniversalController`); package samples are not edited, the
  highlight is a separate object placed at the button.
- No texts, scores or labels change; no content review needed.
