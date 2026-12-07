# Design

## Context

Prototype1 starts in the lobby with the clipboard (`DevClipboard`, Jalil) in the left hand and a mode panel in front of
the player. The clipboard is a world-space canvas of 220 x 300 design units with pages and a footer. The computer
(`AiShiftStartButton`) already refuses to start until a mode is chosen. `AiTalkClient.StartRequestJson` sends
`AiTalkSettings.nurseName` as `nurse_name`.

## Goals / Non-Goals

**Goals:** a name typed in VR with the existing laser and trigger, no new packages or samples, nothing remembered
between players, testable without a headset.

**Non-Goals:** speech input for the name, a floating keyboard, editing the name after OK.

## Decisions

1. **`NurseName` is a static holder** (`ProCommVR.Hospital.AiTalk`): `Current`, `IsSet`, `Set(text)`, `Changed`. It
   cleans the input (letters, space, apostrophe and hyphen; at most 20 characters; each word starts with a capital) and
   is reset on every Play (`RuntimeInitializeOnLoadMethod`), so a new run never has a name. `For(settings)` returns the
   entered name, else `settings.nurseName`. *Alternative:* PlayerPrefs. Rejected: Liam wants an empty field for every
   new player.
2. **`NurseNameEntry` is an overlay on the clipboard canvas**, the last child, with a paper background that covers the
   pages and the footer and blocks the laser. Keys are UI buttons with a persistent string listener (`Type("A")`),
   plus Space, Backspace and OK. The overlay hides itself after a valid OK. The computer keyboard is not used: in the
   editor its letters already drive the XR simulator (WASD) and the clipboard (C, E, F, R, Space), so typing would move
   things; the simulator's laser works on the keys. Texts (title, hint, empty-name hint) are inspector fields.
3. **Built by Liam's setup.** `NurseNameEntrySetup.AddToClipboard()` finds the `DevClipboard` canvas and the
   `AiShiftStartButton` in the scene being built; `LiamPrototype1Setup` calls it. Jalil's `DevClipboardSetup` is not
   changed. Keys are 19 x 22 design units (about 2.5 cm on the board).
4. **Start condition in `AiShiftStartButton`:** an optional `_requireNurseName` (default off, so other scenes behave as
   before). When on and no name is set, Press shows `_enterNameText` and does nothing. The mode check comes first.
5. **`AiTalkClient`** uses `NurseName.For(_settings)` for `nurse_name`.

## Risks / Trade-offs

- [Small keys are hard to hit with the laser] → large spacing, OK is a wide button; if the headset test shows it is too
  hard, a bigger floating keyboard is the next step.
- [Smoke tests start the shift without a name] → each Prototype1 test sets a name first (one line).
- [The overlay hides the Tasks page in the first screenshot] → that is intended; the existing tests check the clipboard
  state, not what is on top.

## Open Questions

- None.
