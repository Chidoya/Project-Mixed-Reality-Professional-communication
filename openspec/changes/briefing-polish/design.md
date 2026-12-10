# Design

## Context

`BriefingDirector` shows each step's hint on "Left Controller" or "Right Controller" (`BriefingScript.Step.Hint`,
`HintOn`) and the spoken lines on one subtitle panel 1.4 m in front of the camera. The colleagues' head bones are known
(their voice AudioSources sit there).

## Decisions

### Highlight as a separate marker
`BriefingScript.Step.Button` (enum: None, Joystick, Trigger, Grip, Primary, Secondary) says which button. A small
`ControllerButtonHighlight` per controller holds the local offsets of each button on the controller model, filled by
`BriefingSetup` (inspector values, so they can be tuned). The marker is an emissive ring that pulses (unlit, no extra
light, cheap on Quest). If the model exposes a transform per button, the offset is read from it; otherwise the
inspector offsets are used. Haptics: `HapticImpulsePlayer` / `SendHapticImpulse` on the controller, 0.3 amplitude,
0.1 s, at step start and on each repeat.

### Speech bubble per speaker
`SpeechBubble` (world canvas) on each speaking colleague, 0.35 m above the head bone, billboarded to the camera on the
yaw axis. `BriefingDirector` routes each line to the speaker's bubble; text longer than `BriefingScript.BubbleMaxChars`
(about 90) is split at sentence or comma boundaries and the parts follow each other over the clip length. The front
panel stays for the colleague's thought and for Replay handover.

## Data

`BriefingScript.asset` (button per step, bubble max chars, timings) and inspector offsets on
`ControllerButtonHighlight`.

## Testing

`RunShiftBriefing`: the highlight is active on the right controller and button during each control step and off
after; the handover line is in the night nurse's bubble and the front panel is empty; the colleague's thought is on the
front panel. Screenshots of both. The vibration and readability of the bubble need the headset.
