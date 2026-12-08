# Proposal

## Why

The floor plan on the corridor wall is a static picture with orange dots: "You are here" is printed where the map hangs,
the room numbers are hard to read and the style does not match the HUD. Once the student walks away from the map, there
is no help to find room 1A or the doctor. Jalil asks for a clean map with live dots and a small GPS in the view.

## What Changes

- **Restyled wall map**, built from the ward data instead of a picture: dark panel and colours of the game's HUD, room
  outlines, clear room numbers, a title and a legend (you, your target, rooms, corridors).
- **Live dots:** "You are here" follows the player in real time (smoothed); a target dot shows the current goal of the
  shift: the reception desk before the shift starts, room 1A while task 1 is open, the doctor after the conversation,
  the reception desk after the shift. No allocations per frame.
- **GPS minimap** in the view, just under the talk status line at the top: a compact, round-cornered map around the
  player (turning with the head), with the player's dot, the target dot and a simple route line through the corridors
  (or an arrow at the edge when the target is outside the minimap). Drawn on top like the other hints, small, hidden in
  the patient view, during black screens and the debrief.
- Targets and route points are data (plan positions and labels), not code.

## Capabilities

### New Capabilities
- `ward-navigation`: the live floor plan, the targets per shift stage and the GPS minimap.

### Modified Capabilities
- `hospital-ward`: the floor plan on the wall shows the live position of the player and the current target.

## Impact

- Scene `Assets/_Project/Scenes/Prototype1.unity` (rebuilt by `Prototype1SceneBuilder`, owner Jalil). Code in
  `Assets/_Project` only (new runtime scripts in `Scripts/Navigation/`, editor code in `WardMapAndAmbienceSetup` and a
  new setup). Liam's `UWardLayout` is only read at build time.
- The existing map picture `Art/Map/UWardFloorPlan.png` stays in the repository but is no longer used by Prototype1.
- UI words only ("You are here", room labels, legend): English, no content review needed.
