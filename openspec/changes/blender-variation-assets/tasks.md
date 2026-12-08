# Tasks

## 1. Blender scripts

- [ ] 1.1 Check Blender runs headless; check whether Liam's characters share one base mesh (vertex count and order)
- [ ] 1.2 `Tools/Blender/character_variants.py` (+ shared helpers if useful): copy Liam's FBX to a temp folder, add
  `Body_Heavy`, `Body_Thin`, `Hair_Short`, `Hair_Full`, export `<Base>_Gen.fbx`; and `<Base>_ShortSleeves.fbx`; verify
  in Blender: same 25 bone names, triangle count unchanged (at most 3,000), face shape keys kept; render a check image
- [ ] 1.3 Document the scripts in `Tools/Blender/README.md`

## 2. Unity

- [ ] 2.1 Import settings for the generated FBX (Humanoid, materials as URP Lit); compare with Liam's model (bone count,
  height within 1 cm, avatar valid); compile check
- [ ] 2.2 `CharacterVariation` blend shape weights and the weight mapping in the applier; compile check
- [ ] 2.3 New catalog variations that use the generated models (at least one per base, one heavier and one thinner
  patient, one with short hair, one bald, one with short sleeves), created by the variations setup
- [ ] 2.4 `CharacterClipping` helper and smoke test `RunGeneratedCharacters`; verify it passes; screenshots

## 3. Wrap up

- [ ] 3.1 `RunCharacterVariations` still passes
- [ ] 3.2 `ARCHITECTURE.md` section 23.3 (Dutch): the scripts, how to make a new variation model, the limits, the test
- [ ] 3.3 Update `HANDOFF.md` with an honest note on the visual quality (what looks off, what could not be made);
  final compile check; commit (`feat: Blender-made character variations (body, hair, sleeves)`); not tested on the Quest 3
