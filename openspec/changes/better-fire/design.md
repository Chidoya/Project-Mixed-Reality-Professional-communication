# Design

## Context

`EmotionWorldSetup.AddFire(parent, name, position, size)` makes an `EmotionEffectAnchor` (Anger, kind `Fire`) with one
additive particle system that uses `Particle_Additive.mat` (shader `ProCommVR/Particle`: texture times vertex colour,
no lighting) and the 64 x 64 `SoftDot.png`. The anchor emits in proportion to the emission weight and switches its
content off at weight 0. Builders of Prototype1, Scenario 1 and the shift call it.

## Decisions

1. **Textures are generated, not downloaded.** `FireTextures` (editor) writes three PNGs once, with a fixed seed:
   - `FireFlipbook.png`, 512 x 512: 8 columns x 4 rows of 64 x 128 frames. Each row is one flame tongue that licks and
     breaks up over 8 frames (value noise that scrolls upward, a teardrop outline that sways, the top eroded). The
     colour is baked in (white-yellow core, orange, red edge); alpha is the density.
   - `SmokePuff.png`, 128 x 128: a soft, slightly lumpy white puff (tinted dark by the particle colour).
   - `Scorch.png`, 256 x 256: a dark, irregular burn mark with a soft brown edge.
   Why: the team has no fire asset, a downloaded effect would need a licence check, and generated textures stay small.
2. **Four particle systems per fire**, all in the anchor's `_particles` (so the existing weight scaling and the smoke
   test checks apply): `Flames` (flipbook, vertical billboard, pivot at the bottom, about 18 alive), `Glow` (soft dot,
   at the base, about 3 alive), `Sparks` (soft dot, stretched by speed, noise, about 15 alive) and `Smoke` (alpha
   blended puffs above the flames, about 12 alive). Every system emits over time (the smoke test expects a rate above
   0 while on).
3. **Vertical billboards for the flames.** A normal billboard rolls with the head in VR, so the flames would tilt when
   the player tilts their head. A vertical billboard stays upright and still faces the player.
4. **On the surface.** `AddFire` casts a ray down from just above the given point (5 cm up, 40 cm down) and puts the
   fire on the first surface that faces up. Found: the fire stands on it and a scorch mark (a quad, URP Unlit,
   transparent, 3 mm above the surface) grows with the weight (the anchor's `_grow`, sway 0). Not found: the fire stays
   where it was given and gets no scorch mark.
5. **One light, nearer.** Prototype1 places the fire light 0.8 m above the middle of the fires that were made, instead of
   1.4 m above the middle of the room. Its flicker becomes `1 - flicker * (0.6 * slow noise + 0.4 * fast noise)`, with
   the slow noise at 0.4 x and the fast at 1.9 x the flicker speed: a breathing flame with small fast changes.
6. **Budget.** At most 60 particles alive per fire over four systems (limit 200 per system), additive and alpha blended
   quads of at most about 0.5 m, no soft particles (they need the depth texture), no distortion (needs an extra pass).

## Data

No new content data: sizes, rates and colours are in `EmotionWorldSetup` like the other effects. The generated textures
can be deleted to make them again; the materials are rewritten on every build.

## Risks

- Overdraw on the Quest when the player puts their head in the fire: small quads and low smoke alpha keep it limited.
  Not measured on the Quest 3.
- A surface without a collider: the fire stays at the given point, as before.
