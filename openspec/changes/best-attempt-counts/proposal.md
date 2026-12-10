# Proposal

## Why

With Try again the shift report and the end screen showed the score of the last attempt. A student who did well first and
then tried something worse lost the good score. (Roadmap idea K.)

## What Changes

- `AiShift` remembers per task the best score of all attempts and whether a try ever ended well.
- The shift total uses the best attempt; the report shows "(your best of N tries counts: X / Y)" when the last try was
  lower.

## Capabilities

### New Capabilities
- `shift-best-attempt`: which attempt counts in the shift.

### Modified Capabilities
- None.

## Impact

- **Jalil's code**: `Assets/_Project/Scripts/AiTalk/AiShift.cs` (three fields, a few lines in `Record`, the total and the
  report line). Jalil must review this.
- No scene change.
