# Tasks

## 1. Blender
- [x] 1.1 `Tools/Blender/doctor_lod.py`: Liam's 25 bones, three LODs per look, material slots, checks (budget, bones,
  weights, lips, upper lip)
- [x] 1.2 Skin: the mask's shadow and strap lines repaired, the cloth shadow at the neckline and sleeves lifted
- [x] 1.3 The woman: deformations, bun, skin texture (no stubble, brows, make-up, smoother skin, hair under the cap)
- [x] 1.4 Face shapes on LOD0 (`nurse_face`), the upper lip kept still in MouthOpen and Grimace, the inside of the lips
  dark with little shine, the lid rims lighter
- [x] 1.5 Renders in Blender (`docs/Screenshots/lod_doctors/doctor_*`), compared with the download

## 2. Unity
- [x] 2.1 `DoctorLodSetup.Run`: textures, materials (specular workflow), Humanoid import, shape normals calculated,
  prefabs with `LODGroup` and face components
- [x] 2.2 `CharacterVariationsSetup.DoctorLodVariations`: six `LOD_Doctor_*` variations in the catalog
- [x] 2.3 `Prototype1LodSceneBuilder`: lobby doctors and head doctor swapped in `Prototype1_LOD`, the head doctor's
  speaker, pointer and head turn checked
- [x] 2.4 Previews in Unity (`unity_*`, `scene_*`), with the quality level Mobile; face shapes of both looks

## 3. Documentation and checks
- [x] 3.1 `ARCHITECTURE.md` section 41, `Tools/Blender/README.md`, `CREDITS.md` (license to check), roadmap item 29
- [ ] 3.2 Smoke tests `RunCharacterVariations` / `RunPrototype1`: not run in this change on Jalil's request (token cost),
  to be run by Jalil
- [x] 3.3 Batchmode compile check; not tested on the Quest 3
