# Design

## Context

- `DevClipboard` (`Assets/_Project/Scripts/Testing/DevClipboard.cs`) already has the Dev page and all its controls. In
  `Awake` it drops the last page when the inspector flag `_devMode` is off; Prototype1 is built with it off
  (`DevClipboardSetup`, commit `9ee85f0`).
- The shift starts at the computer on the staff station (`AiShiftStartButton.Press` → `AiShift.StartShift`).
  `PrototypeFlow` waits for that (`_waitForShiftStart`), so blocking the computer blocks the whole game.
- `RunPrototype1` checks that the clipboard has no Dev page (3 pages, none named Dev).

## Goals / Non-Goals

**Goals:**
- One Prototype1 build that serves students (Regular) and the team (Dev), chosen in the headset without the editor.

**Non-Goals:**
- No other dev features in Dev mode (the progress bar and the HUD stay hidden in the nurse view in both modes).
- No password or hidden gesture: the choice is in plain sight. A teacher starts the game for the student.
- `ShiftHospital` and the button version of the scenarios are not changed.

## Decisions

- **A small `SessionMode` component holds the mode** (`None`, `Regular`, `Dev`) with an event `Chosen`, on one object
  in the scene. Listeners (`DevClipboard`, `AiShiftStartButton`) read it. Alternative: a static field; rejected because
  it survives an editor Play session with domain reload off and would break "ask again on every start".
- **The mode lives only in memory**, not in `PlayerPrefs`, so every start asks again (spec `session-mode`).
- **`SessionModeMenu`**: a world-space panel in the lobby, 1.5 m in front of the start spot, with two buttons built
  like `AiShiftStartButton` (`XRSimpleInteractable`, hover colour). Editor shortcuts **F1** (Regular) and **F2** (Dev),
  so they do not clash with the XR simulator keys or push-to-talk. The labels and the one-line explanation are
  inspector fields on the menu (data, no code).
- **`DevClipboard` adds the Dev page on `Chosen(Dev)`** instead of deciding in `Awake`: the page is built in the scene
  as today, kept inactive and outside the page cycle until Dev mode is chosen. The inspector flag `_devMode` stays as
  the mode for scenes without a `SessionMode` (test scenes), so those behave as before.
- **The computer refuses before a mode is chosen**: `AiShiftStartButton.Press` does nothing and shows "Choose a mode
  first" while the mode is `None`. The text is an inspector field. No change in `AiShift` or `PrototypeFlow`.
- **Built by the scene builder**: `Prototype1SceneBuilder` adds the `SessionMode`, the menu and the references, so a
  rebuild of Prototype1 gives the same scene for both developers.

## Risks / Trade-offs

- [A student picks Dev mode by mistake] → The panel explains in one line that Dev mode is for the team; the teacher
  starts the game. Accepted for a prototype.
- [The menu stands where Liam's lobby props are] → Place it from the start spot and the camera direction, not with
  fixed coordinates, and check it with a screenshot in the smoke test.
- [Tests that start the shift directly would now be blocked] → Tests choose Regular mode through the menu first
  (`SessionModeMenu.Choose`), the same path a player takes.
