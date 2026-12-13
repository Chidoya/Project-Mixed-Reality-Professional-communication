# Design

## Context

The LOD nurse (`Tools/Blender/nurse_lod_variants.py`, `NurseLodVariantsSetup`, `ARCHITECTURE.md` section 39) set the
pattern: a Blender script turns a detailed download into one FBX per look with Liam's 25 Mixamo bones and three skinned
meshes `<name>_LOD0/1/2`, and a Unity setup makes URP Lit specular-workflow materials, a Humanoid import with Liam's
bone mapping, prefabs with a `LODGroup` and catalog variations. `CharacterVariationEditorTools.SwapToVariation` swaps a
character in a scene and keeps its place, pose and components. The doctor download differs from the nurse's: a man
without hair under the cap, a mask, a skin texture with the shadows of the mask and the scrub top painted in, and no
face shapes.

## Decisions

1. **Same pipeline as the nurse, own script.** `Tools/Blender/doctor_lod.py` reuses the nurse helpers
   (`nurse_lod_variants`, `nurse_surgical_lod`, `nurse_face`) and writes `DoctorLOD_<look>.fbx` with the meshes
   `DoctorLOD_<look>_LOD0/1/2` and the material slots `DoctorLOD_Clothes`, `DoctorLOD_Skin`, `DoctorLOD_Gear` and
   `DoctorLOD_Lashes` (only on LOD0). It reads the extracted download (untrusted data, own folder) and never changes it.
   It checks the triangle budget per LOD, the bones, the weights and the lips, and fails with a message.
2. **No mask, repaired skin.** The mask is left out. The skin under it (painted as a grey shadow with strap lines) is
   lifted to the colour around it per region and the strap lines and unpainted texels are filled, so the mouth and chin
   look like skin. The dark band where the scrub top lay on the skin (the V of the neckline and the sleeve edges) is
   found next to the top's mesh and lifted to the skin around it (`lift_cloth_shadow`).
3. **The woman from the man.** One mesh and one skeleton: smooth deformations of all parts and bones (shoulders, bust,
   waist, hips, jaw, nose, lips), longer eyelashes, a rounder cap and a small bun (its own piece of the body texture).
   Her skin texture is the man's without stubble and beard shadow, with his brows filled and thinner arched brows
   painted, a little make-up, smoother skin and brown hair under the cap. Her eyes and her height (catalog) stay
   variations, not new models.
4. **Face shapes that read.** LOD0 gets Liam's 14 FaceController shapes from `nurse_face` (the same code as the nurse).
   Two fixes for a face without mask:
   - `nurse_face` moves every vertex up to 2 mm above the mouth line with the jaw; on this face that was the lower edge
     of the upper lip, which then stretched over the open mouth. `keep_upper_lip` uses the texture to tell the lips apart
     (the dark band of the inner lips lies between them) and keeps the upper lip still in MouthOpen and Grimace. The
     inside of the lips is painted an even dark red with little shine, so the open mouth reads as a mouth.
   - Unity calculates the shape normals (`importBlendShapeNormals = Calculate`, like the LOD nurse). With `None` (Liam's
     low-poly characters) the closed lid kept the normals of the lid rim, which point into the eye socket: Blink was a
     dark smudge. The texture along the upper lid rims is lifted toward the lid skin, because Blink stretches it over the
     closed lid.
5. **Unity setup in one step.** `DoctorLodSetup.Run` (menu **ProCommVR > Setup > Doctor LOD**) sets up the textures and
   materials (through `NurseLodVariantsSetup`), imports the FBX as Humanoid with the nurse's bone mapping, makes the
   prefabs `DoctorLOD_<look>.prefab` with Liam's `Doctor_<look>` Animator Controller, a `LODGroup` (0.26, 0.10, 0.01) and
   the face components of the catalog, and then runs `CharacterVariationsSetup.SetupVariations` so the catalog gets the
   six `LOD_Doctor_*` variations.
6. **The scene copy.** `Prototype1LodSceneBuilder` swaps the two lobby doctors and the head doctor in the copy only. The
   head doctor keeps the name `HeadDoctor` (other code finds her by name), Liam's `DoctorSpeaker` and `DoctorPointer`
   move to the new character, their references are checked to point inside it and `HeadLookAt` keeps a range of 5 m.
7. **Previews as on the Quest.** `DoctorLodSetup.RenderPreviews` renders with the quality level Mobile (the Quest's),
   because the PC level's renderer adds SSAO (radius 0.3 m), which drew a dark patch on the side of the neck that the
   headset does not show. The quality level is set back and `QualitySettings.asset` is not saved again.

## Data

No content data: the looks, skin colours and heights are in `CharacterVariationsSetup.DoctorLodVariations` like the
nurse's. The generated FBX and textures can be made again from the download with the script.

## Risks

- Framerate on the Quest 3 with three more detailed characters (17,500 triangles each up close): not measured.
- The woman is a deformed man: her face still reads somewhat masculine.
- With the PC quality level (the editor when PC is the current level) SSAO darkens the side of the neck: a property of
  the PC renderer, not of the model.
- The mouth corners tear a little at a wide MouthOpen; at speaking weights this is small.
- License of the download not yet known.
