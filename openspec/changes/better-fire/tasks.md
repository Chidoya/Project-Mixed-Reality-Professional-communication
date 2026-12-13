# Tasks

## 1. Textures and materials
- [x] 1.1 `FireTextures` (editor): generate `FireFlipbook.png` (8 x 4 frames), `SmokePuff.png` and `Scorch.png` in
  `Assets/_Project/Materials/Emotions/` with a fixed seed, high quality compression (the default one gave coloured
  fringes on the additive flames)
- [x] 1.2 Materials `Particle_Fire` (additive, flipbook), `Particle_Smoke` (alpha blended) and `Scorch` (URP Unlit,
  transparent)

## 2. The fire
- [x] 2.1 `EmotionWorldSetup.AddFire`: four systems (flames, glow, sparks, smoke), on the surface under the point, scorch
  mark as the anchor's grow (no sway), smaller on a small surface
- [x] 2.2 `EmotionEffectAnchor`: flicker from a slow and a fast noise
- [x] 2.3 `Prototype1SceneBuilder`: the fire light 0.8 m above the middle of the fires; the bed fire in the foot-end
  corner on the nightstand's side (not on Patient X's feet); the floor fire with 1.1 m free above it

## 3. Scenes and checks
- [x] 3.1 Before and after renders of the fires in room 1A (`docs/Screenshots/better_fire/`, `FirePreview`)
- [x] 3.2 Rebuild `Prototype1` and then `Prototype1_LOD` with their builders
- [x] 3.3 Update `ARCHITECTURE.md` (sections 18, 20 and the new section 40) and the roadmap (item 28)
- [ ] 3.4 Smoke tests `RunEmotionWorld` / `RunPrototype1` (particle budget, emitting while on): not run in this change on
  Jalil's request (token cost), to be run by Jalil
- [x] 3.5 Batchmode compile check; not tested on the Quest 3
