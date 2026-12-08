# Tasks

## 1. Blender scripts

- [x] 1.1 Check Blender runs headless; check whether Liam's characters share one base mesh (vertex count and order)
- [x] 1.2 `Tools/Blender/character_variants.py` (+ shared helpers if useful): copy Liam's FBX to a temp folder, add
  `Body_Heavy`, `Body_Thin`, `Hair_Short`, `Hair_Full`, export `<Base>_Gen.fbx`; and `<Base>_ShortSleeves.fbx`; verify
  in Blender: same 25 bone names, triangle count unchanged (at most 3,000), face shape keys kept; render a check image
- [x] 1.3 Document the scripts in `Tools/Blender/README.md`

## 2. Unity

- [x] 2.1 Import settings for the generated FBX (Humanoid, materials as URP Lit); compare with Liam's model (bone count,
  height within 1 cm, avatar valid); compile check
- [x] 2.2 `CharacterVariation` blend shape weights and the weight mapping in the applier; compile check
- [x] 2.3 New catalog variations that use the generated models (at least one per base, one heavier and one thinner
  patient, one with short hair, one bald, one with short sleeves), created by the variations setup
- [x] 2.4 `CharacterClipping` helper and smoke test `RunGeneratedCharacters`; verify it passes; screenshots

## 3. Wrap up

- [x] 3.1 `RunCharacterVariations` still passes
- [x] 3.2 `ARCHITECTURE.md` section 23.3 (Dutch; this run uses section 30.3): the scripts, how to make a new variation
  model, the limits, the test
- [x] 3.3 Update `HANDOFF.md` with an honest note on the visual quality (what looks off, what could not be made);
  final compile check; commit (`feat: Blender-made character variations (body, hair, sleeves)`); not tested on the Quest 3

## 4. Extra (added by the main session): the nurse's face

- [x] 4.1 Face shape keys with Liam's names (`FaceController.ShapeNames`) on the new nurse, made by a Blender script in
  `Tools/Blender/` (`nurse_face.py`, called by `nurse_surgical.py`); a smile and a stern face read from about 1 m; no
  extra triangles
- [x] 4.2 Import with blend shapes; the `NurseSurgical` prefab gets Liam's `FaceController` (his `FacePresets`),
  `FaceFromAnimator`, `HeadLookAt` and `TearDrops`; rebuild the scenes whose builders place the nurse (Prototype1)
- [x] 4.3 `RunPatientPovPlus` passes 61/61, `RunCharacterVariations` and `RunPlayerAvatar` pass
