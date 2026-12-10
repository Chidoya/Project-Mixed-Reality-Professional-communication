# Proposal

## Why

Every patient and every staff member on the ward looks like one of Liam's 18 fixed characters, so the same nurse stands
twice in the lobby and Patient X (Mr. X, 51) is Liam's old man. Jalil downloaded a new rigged nurse in surgical clothes
(`nurse-surgical-rigged/`) and wants it as the player's avatar and for the nurses on the ward, with variations of age,
gender, clothing, hair colour, height and weight, chosen by data, so a scenario or a shift task can pick who appears.

## What Changes

- **Inventory** of what exists: Liam's 18 characters in `Assets/Character/` (including `Nurse_*` and `Surgeon_*`) and the
  new surgical nurse download. Reported in `HANDOFF.md` and the overnight report.
- **New nurse model, Quest-ready:** a Blender script in `Tools/Blender/` turns a copy of the download into a low-poly
  (at most 3,000 triangles) rigged FBX with Liam's skeleton (25 `mixamorig:` bones, same names and scale), small
  textures, and separate parts for cap, mask and gloves. Output in `Assets/_Project/Art/Generated/Characters/`. The
  download itself is never changed and never committed.
- **Variations as data:** a `CharacterVariation` ScriptableObject (base model, category, age group, gender, colours per
  material slot, parts on or off, height, weight, allowed poses, allowed in room 1A) and a catalog asset that lists them.
  One applier sets a variation on a character instance; Liam's prefabs, materials and FBX files stay unchanged.
- **Player avatar:** the nurse the player is (patient view) uses the new nurse model; the head is still hidden from the
  player's own eyes, the white figure and the trust aura still work.
- **Staff in Prototype1:** the female nurses and surgeons on the ward become variations of the new nurse; male staff
  keep Liam's male models with a variation (colours, height). Doctors stay Liam's.
- **Patient X:** the shift task of room 1A picks a variation that fits the case (Mr. X, 51: greying dark hair, a little
  heavier), applied by the builder on Liam's `PatientX_Scenario1` instance (bandage, face, POV props stay).

## Capabilities

### New Capabilities
- `character-variations`: the data that describes how a character looks (base model, colours, parts, height, weight),
  how a scene or a shift task picks it, the new nurse model and its budget.

### Modified Capabilities
- `patient-view`: the student as the patient sees them is the new nurse model (white figure, aura, own head hidden).

## Impact

- Scenes: `Assets/_Project/Scenes/Prototype1.unity` (rebuilt by `Prototype1SceneBuilder`, owner Jalil). The XR rig
  prefab variant gets the new avatar through `PlayerAvatarSetup`, so every scene with the rig changes avatar.
- Code: new `Assets/_Project/Scripts/Characters/` (namespace `ProCommVR.Characters`), editor setup in
  `Assets/_Project/Editor/`, Blender scripts in `Tools/Blender/`. Liam's code and assets are only read.
- Third-party: the surgical nurse comes from a Sketchfab download without a license file: author and license still to
  check (CREDITS.md entry marked "to check").
- No texts, scores or AI labels change. The look of Mr. X (age 51) is a team choice, no content review needed.
