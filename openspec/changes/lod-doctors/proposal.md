# Proposal

## Why

In `Prototype1_LOD` the nurses in the lobby are detailed characters with three levels of detail (roadmap, LOD nurse),
but the doctors are still Liam's low-poly models: the two doctors in the lobby and the head doctor who gives the debrief.
Jalil asked for doctors in the same quality and placed a download of a rigged surgeon in the project root
(`doctorsurgeon-breathing-idle.zip`: "Breathing Idle", Mixamo character "Ch16", a young man in teal scrubs with cap,
mask and shoes, about 58,000 triangles, textures of 4096 and 2048).

## What Changes

- **Doctor model with three LODs** made by a Blender script (`Tools/Blender/doctor_lod.py`) from the extracted
  download, as the LOD nurse: Liam's 25 Mixamo bones (the finger weights go to the hands), LOD0 about 17,500 triangles,
  LOD1 about 6,700, LOD2 about 2,450, textures at the size of the download. The download itself is never changed or
  committed.
- **No mask**: the doctors talk to the student, so the mask is left out. Under the mask the download's skin texture is a
  grey shadow with strap lines: the script repairs that skin (lighter to the colour around it, the strap lines and
  unpainted spots filled), so the mouth and chin are visible. The dark band that the scrub top cast on the skin (the
  neckline and the sleeves) is lifted to the skin around it. The cap stays (the model has no hair and no top of the
  skull).
- **A man and a woman**: the woman is the same mesh and skeleton reshaped by smooth deformations (narrower shoulders, a
  bust, wider hips, a smaller jaw and nose, fuller lips, longer eyelashes, a rounder cap) and her own skin texture:
  without stubble, thinner arched brows, a little make-up (lash line, lids, cheeks, lips), smoother skin, brown hair
  under the cap and a small bun at the back.
- **Face shapes** on LOD0 (Liam's 14 FaceController shapes, as the nurse face): the head doctor's mouth moves with her
  voice and her face can smile or frown. MouthOpen keeps the upper lip in place and shows a dark mouth; Blink closes
  the lids without a dark smudge (shape normals calculated by Unity, the texture along the lid rims lighter).
- **Unity**: URP Lit materials in the specular workflow, Humanoid with Liam's bone mapping, prefabs with a LODGroup and
  Liam's doctor Animator Controllers, and catalog variations `LOD_Doctor_*` (skin colour and height).
- **Prototype1_LOD**: the lobby doctor (man), the lobby doctor (woman) and the head doctor become LOD doctors. The head
  doctor keeps her voice, subtitles, pointing and head turn (the swap moves her components and references).

## Capabilities

### Modified Capabilities

- `characters`: doctors with levels of detail, without mask, with working face shapes.

## Impact

- Scenes: `Prototype1_LOD.unity` (owner Jalil) is rebuilt by `Prototype1LodSceneBuilder`. `Prototype1.unity` does not
  change. Liam's prefabs, controllers and debrief data do not change.
- Data: new variations in the character catalog (`LOD_Doctor_*`). No texts, scores or labels change: nothing to review
  by the content expert.
- Assets: about 12 MB of new FBX and textures in Git without LFS (open question in CLAUDE.md).
- License: Mixamo character; source and license of the download still to check (CREDITS.md).
- Not tested on the Quest 3: framerate with three more detailed characters, the face in the headset.
