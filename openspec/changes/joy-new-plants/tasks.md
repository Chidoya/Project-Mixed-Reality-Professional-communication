# Tasks

## 1. Assets

- [x] 1.1 `Tools/Blender/plants_grasskit.py`: 8 foliage meshes and a 1024 RGBA texture into
  `Assets/_Project/Art/Generated/Plants/`; verify triangle counts and sizes against the design table; README entry
- [x] 1.2 Unity import, material `GrassKit.mat` (URP Lit, cutout, both faces, no shadows) and the three cluster prefabs
  through an editor setup (batchmode method); CREDITS.md entry (to check); compile check

## 2. Prototype1

- [x] 2.1 `EmotionWorldSetup.AddPlant` overload with a prefab; `Prototype1SceneBuilder.BuildEffects` uses the clusters
  with their footprint; rebuild Prototype1; verify the log shows 3 plants placed
- [ ] 2.2 Extend `RunPrototype1` (or a test without the AI server that sets Joy directly) : the three Joy plants are the
  new clusters, grow to full size and sway, the bottom of each is within 2 cm of the floor, none intersects furniture,
  walls or the bed beyond 2 cm (`CharacterClipping`-style bounds check or renderer bounds), extra realtime lights at most
  1, particles at most 200, no shadow casting; screenshot `prototype1-joy-plants`
  - Not run: skipped on Jalil's request (2026-12-08), to test next time. The test code exists (`RunJoyPlants` in
    `PlayModeSmokeTest.JoyPlants.cs` and the tightened Joy checks in `RunPrototype1`); `RunJoyPlants`, `RunPrototype1`
    and `RunEmotionWorld` had already passed on the final code before the request (see `HANDOFF.md`), and the
    screenshot was made then. No further test runs; the test pass is left to Jalil.

## 3. Wrap up

- [x] 3.1 `ARCHITECTURE.md` section 23.4 (Dutch) and section 20 (Joy effects) updated (done as 30.4, plus sections 18
  and 20)
- [x] 3.2 Update `HANDOFF.md`; final compile check and tests; commit (`feat: wild plants for Joy in room 1A`); not tested
  on the Quest 3 (final tests: only the compile check, see 2.2)
