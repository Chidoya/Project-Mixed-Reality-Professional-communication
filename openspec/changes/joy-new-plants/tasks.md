# Tasks

## 1. Assets

- [ ] 1.1 `Tools/Blender/plants_grasskit.py`: 8 foliage meshes and a 1024 RGBA texture into
  `Assets/_Project/Art/Generated/Plants/`; verify triangle counts and sizes against the design table; README entry
- [ ] 1.2 Unity import, material `GrassKit.mat` (URP Lit, cutout, both faces, no shadows) and the three cluster prefabs
  through an editor setup (batchmode method); CREDITS.md entry (to check); compile check

## 2. Prototype1

- [ ] 2.1 `EmotionWorldSetup.AddPlant` overload with a prefab; `Prototype1SceneBuilder.BuildEffects` uses the clusters
  with their footprint; rebuild Prototype1; verify the log shows 3 plants placed
- [ ] 2.2 Extend `RunPrototype1` (or a test without the AI server that sets Joy directly) : the three Joy plants are the
  new clusters, grow to full size and sway, the bottom of each is within 2 cm of the floor, none intersects furniture,
  walls or the bed beyond 2 cm (`CharacterClipping`-style bounds check or renderer bounds), extra realtime lights at most
  1, particles at most 200, no shadow casting; screenshot `prototype1-joy-plants`

## 3. Wrap up

- [ ] 3.1 `ARCHITECTURE.md` section 23.4 (Dutch) and section 20 (Joy effects) updated
- [ ] 3.2 Update `HANDOFF.md`; final compile check and tests; commit (`feat: wild plants for Joy in room 1A`); not tested
  on the Quest 3
