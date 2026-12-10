# Tools/Blender

Blender scripts that turn downloaded models into Quest-ready assets for Unity. They run without the Blender UI
(background mode) and never change the download: they work on a copy and write their results to
`Assets/_Project/Art/Generated/`. The downloads themselves stay out of Git.

Tested with Blender 4.5.17 (the zip from blender.org, no add-ons needed).

## nurse_surgical.py

Makes the surgical nurse (change `character-variations`) from the download `nurse-surgical-rigged/`
(`source/Nurse_Woman_FBX.fbx` and `textures/`).

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/nurse_surgical.py -- `
  nurse-surgical-rigged `
  Assets/_Project/Art/Generated/Characters/NurseSurgical `
  docs/Screenshots/assets_update/nurse_surgical_blender_check.png
```

| Argument | What |
| --- | --- |
| 1 | The download folder (with `source/` and `textures/`). |
| 2 | The output folder. |
| 3 (optional) | A check image: the nurse with cap, mask and gloves; the same with the left arm 60 degrees down (the weights test); without cap, mask and gloves; close-ups of the head. |

Output (in the output folder):

- `NurseSurgical.fbx`: one armature (`NurseSurgical_Rig`) with Liam's 25 Mixamo bones (`mixamorig:Hips` and so on,
  the same names and hierarchy as the characters in `Assets/Character/`, so his animations play on it) and the parts as
  separate meshes: `Body`, `Hands`, `Hair`, `Top`, `Bottom`, `Shoes`, `Hat`, `Mask`, `Gloves`. At most 3,000 triangles in
  total, at most 4 bone weights per vertex. Meters, Blender's default FBX axes (as Liam's characters).
- `NurseSurgical_<slot>.png`: one diffuse texture per material slot (`Skin` 1024, the rest 512 or smaller). `Top`,
  `Bottom`, `Hat` and `Hair` are grey detail maps: the colour comes from the material (a character variation can
  recolour them).
- `NurseSurgical.json`: triangles per part, the default colour of every material (the mean colour of the original
  texture), the bones and the result of the pose check. `CharacterVariationsSetup` in Unity reads the default colours.

What the script does and why is described at the top of the script. The run takes a few seconds and ends with
`all checks passed`; it exits with code 1 (and `FAILED ...` lines) when the triangle budget, the weights or the pose
check fail.

Since `blender-variation-assets` the body also gets the 14 face shape keys of Liam's `FaceController` (`Blink`,
`EyesWide`, `EyesNarrow`, `LookDown`, `BrowsAngry`, `BrowsSad`, `BrowsRaise`, `Smile`, `Frown`, `MouthOpen`,
`MouthTight`, `Tears`, `EyesSqueeze`, `Grimace`), made by `nurse_face.py` (below). With a check image the run also
writes `<check>_faces.png`: the head in Neutral, Happy, Angry, Sad, Surprised, Pain and Blink (Liam's presets).

Unity side: `ProCommVR > Setup > Character Variations` imports the FBX (Humanoid, with the blend shapes), makes the
materials and the prefab `Assets/_Project/Prefabs/Characters/NurseSurgical.prefab` with Liam's face components. See
`ARCHITECTURE.md` sections 30.2 and 30.3.

## nurse_surgical_lod.py

The surgical nurse again, now with three levels of detail and close to the original (2026-12-09, after Jalil's review:
the 3,000-triangle nurse above looked broken up close). Same download, same skeleton and weights as
`nurse_surgical.py` (it imports its helpers), but nothing is rebuilt: no hair shell, no generated face shapes. The look is
the download as it is: cap, mask, gloves.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/nurse_surgical_lod.py -- `
  nurse-surgical-rigged `
  Assets/_Project/Art/Generated/Characters/NurseSurgicalLOD `
  docs/Screenshots/nurse_lod
```

Output: `NurseSurgical_LOD.fbx` with the rig and three meshes `NurseSurgical_LOD0` (17,668 triangles),
`NurseSurgical_LOD1` (7,239) and `NurseSurgical_LOD2` (2,730); each LOD is one skinned mesh with at most two materials
(`NurseSurgical_LOD_Opaque`: one atlas for skin, eyes and clothes; `NurseSurgical_LOD_Cutout`: hair and eyelashes,
LOD0 only). Textures: `NurseSurgical_LOD_Albedo.jpg` (2048), `NurseSurgical_LOD_Normal.jpg` (1024),
`NurseSurgical_LOD_Cutout.png` (1024, alpha). `NurseSurgical_LOD.json`: triangles per LOD and part.

Of the 35,512 source triangles only 21,151 can be seen in this look: the script first removes the skin under the
scrubs, shoes and gloves, the hair cards under the cap and the inside of the mouth. LOD0 then only reduces the trousers,
shoes and gloves a little and keeps the face almost whole. With a screenshot folder it renders the source and every LOD
(front, side, face) and a lineup (JPG).

Unity side: `ProCommVR > Setup > Nurse Surgical LOD` (`ProCommVR.Editor.NurseSurgicalLodSetup.Run`) imports it
(Humanoid, Liam's bone mapping), makes the two URP materials and the prefab
`Assets/_Project/Prefabs/Characters/NurseSurgical_LOD.prefab` with a `LODGroup` (LOD0 up to about 3 m, LOD1 up to about
8 m, LOD2 beyond). `NurseSurgicalLodSetup.RenderPreviews` (with graphics) renders it in Unity into the same screenshot
folder (`unity_*.jpg`). Not used in any scene yet. Superseded by `nurse_lod_variants.py` (below), which keeps the
download's texture sizes and its specular and gloss maps.

## nurse_lod_variants.py

The LOD nurse in six looks (2026-12-10): woman and man, each young, adult and older. It imports the helpers of
`nurse_surgical_lod.py` (same source, same skeleton, same LOD budgets: 17,668, 7,239 and 2,730 triangles).

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/nurse_lod_variants.py -- `
  nurse-surgical-rigged `
  Assets/_Project/Art/Generated/Characters/NurseLOD `
  docs/Screenshots/nurse_lod_variants `
  [--only Female_Young,Male_Older] [--debug <folder>]
```

What it does:
- **Textures at the size of the download** (the first LOD nurse halved the face and quartered the normal maps):
  `NurseLOD_Clothes_Albedo.jpg` and `_Normal.jpg` (an atlas of 4096 x 2048: top, trousers, shoes, mask, gloves, cap and
  the eyes, each tile at its original size), `NurseLOD_Clothes_SpecGloss.png` (2048 x 1024), one skin texture per look
  `NurseLOD_<look>_Skin.jpg` (2048), `NurseLOD_Skin_Normal_<age>.jpg` (2048), `NurseLOD_Skin_SpecGloss.png` (1024) and
  `NurseLOD_Hair.png` (1024, grey with alpha: the colour comes from the material).
- **SpecGloss:** RGB is the download's specular map, alpha its gloss map. That is where the shine of the original comes
  from; Unity uses them in URP Lit's specular workflow. The specular value is capped at 0.3 (sRGB): the download has
  almost white specular on the eyes and up to 0.8 on the gloves, which in a specular workflow makes a mirror.
- **Male:** a smooth warp of every part and the bones together (so the scrubs stay on the skin): wider shoulders
  (joints 0.335 to 0.395 m apart), the bust pulled flat, a straighter waist, narrower hips and a flatter seat, thicker arms
  and neck, a little more brow ridge, shorter lashes, thicker brows in the texture.
- **Age** (Adult, Older): wrinkles painted into the skin texture and its normal map from a position map (forehead,
  frown lines, crow's feet, under the eyes), greyer brows, a little less saturation, age spots on the forearms (older);
  the belly a little forward and the waist wider. Height is not done here: it is the root scale in Unity.
- **Checks:** triangles per LOD, every vertex weighted, 25 bones, the largest move per part (logged). `all checks passed`
  at the end, otherwise it stops.
- **Screenshots** (with a screenshot folder): per look front, side and face, the LODs of `Female_Young`, three lineups,
  and `compare_original_vs_female_young_*.jpg`: the download as it is next to LOD0, with the same light and the same
  material setup (each with its own specular and gloss maps). The comparison of 2026-12-09 was not fair: Blender's FBX
  import gave the original no specular reflection at all, LOD0 had it, so LOD0 looked paler than it is.
- `NurseLOD.json`: per look triangles per LOD and part, how far each part moved, height, shoulder and hip width; the
  textures, the hair colour and the face landmarks found.

Unity side: `ProCommVR > Setup > Nurse LOD Variants` (`ProCommVR.Editor.NurseLodVariantsSetup.Run`), then
`13. Build Prototype 1 LOD` for the copy of Prototype1 with them (`ARCHITECTURE.md` section 31).

## nurse_face.py

A module, not run on its own: `nurse_surgical.py` imports it (the scripts folder is on `sys.path`, no `__pycache__` is
written). `add_face_shapes(body, head_bone, eye_vertex_indexes, skin_pixels)` finds the landmarks on the nurse's head
(the eyeballs, the tip of the nose, the red of the lips in the skin texture) and moves the skin around them with a
smooth falloff: lids and eyeballs (blink, narrow, wide), the brow band just above the eyes, the mouth corners, lips and
jaw. The sizes are measured from the face (distance between the eyes, width of the mouth), not fixed. It logs per shape
how far it moves and how many vertices.

## character_variants.py

Makes the generated variation models (change `blender-variation-assets`) from copies of Liam's characters. Liam's files
are only read.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/character_variants.py -- `
  Assets/Character `
  Assets/_Project/Art/Generated/Characters/Variants `
  docs/Screenshots/assets_update/generated_blender_check.png
```

| Argument | What |
| --- | --- |
| 1 | Liam's character folder (`<Base>/<Base>.fbx` per character). |
| 2 | The output folder. |
| 3 (optional) | A check image: per base a row with Basis, Body_Heavy, Body_Thin, Hair_Short, Hair_Full (front), the short sleeves, and the same five from the side. |
| `--only A,B` (optional) | Only these bases. |

Bases: `Patient_Male_Old`, `Patient_Male`, `Patient_Female`, `Patient_Female_Old`, `Nurse_Male_Scrubs` (all one mesh of
329 to 401 vertices, the same 25 bones, 14 face shape keys). Output per base:

- `<Base>_Gen.fbx`: Liam's model with four more shape keys. `Body_Heavy` and `Body_Thin` move the body along its
  normals, per region from the bone weights (belly and hips most, arms and legs less, head, hands and feet not); at most
  about 6 cm (heavy) and 2.5 cm (thin) for a 1.8 m character. `Hair_Short` pulls the hair onto the skull (bald at 100 if
  the variation gives the hair the skin colour), `Hair_Full` pushes it out (about 1.4 cm, up to 2.4 cm at the back). Only
  vertices that belong to the hair alone move for the hair shapes.
- `<Base>_ShortSleeves.fbx` (only `Patient_Male` and `Patient_Female`; `Nurse_Male_Scrubs` already has short sleeves, the
  older patients keep long sleeves): the faces of the `Top` slot on the forearms move to the `Skin` slot. Same vertices, same shape keys.
- `Variants.json`: per file the triangles, vertices, shape keys and how far each new shape moves.

Every exported file is imported again and compared with Liam's: same 25 bone names and positions, same vertices,
triangles, slots and vertex groups, 18 shape keys. The run ends with `all checks passed` or exits with code 1.

Unity side: `GeneratedCharactersSetup` (called by `ProCommVR > Setup > Character Variations`) imports them with Liam's
avatar and materials and makes prefab variants of his prefabs. See `ARCHITECTURE.md` section 30.3.

## plants_grasskit.py

Extracts the wild plants and grass for Joy in room 1A (change `joy-new-plants`) from the download
`birch-tree-nature-scene-game-ready-pbr-2k/` (`source/SM_Scattter.fbx` and `textures/`, a foliage scatter made in
Unreal). Works on a copy in a temp folder.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/plants_grasskit.py -- `
  birch-tree-nature-scene-game-ready-pbr-2k `
  Assets/_Project/Art/Generated/Plants `
  docs/Screenshots/assets_update/plants_grasskit_blender_check.jpg
```

| Argument | What |
| --- | --- |
| 1 | The download folder (with `source/` and `textures/`). |
| 2 | The output folder. |
| 3 (optional) | A check image (JPG, 1280 x 420): the 8 meshes side by side, textured with alpha clipping. |

Output (in the output folder):

- `GrassKit.fbx`: 8 meshes `Foliage_0` ... `Foliage_7`, one per foliage parent of the scatter (the first instance, in
  its own size, not turned, the pivot at the centre of the base). 0 and 1 grass tufts, 2 and 3 dandelions, 4 and 6
  daisies, 5 tall grass, 7 clover; 40 to 471 triangles each, 1,415 in total. Meters, Y up in Unity (axis conversion
  baked into the meshes), one material `GrassKit`.
- `GrassKit_BaseColor.png`: 1024 x 1024 RGBA, the base colour with the opacity map in alpha (for alpha clipping in
  URP Lit). No normal, AO or roughness maps.
- `GrassKit.json`: per mesh the source parent, the instances in the scene, triangles, vertices and size.

The run checks the triangles and sizes against the design table of the change and ends with `all checks passed` (or
`FAILED ...` and exit code 1). Unity side: `ProCommVR > Setup > Joy Plants` (`JoyPlantsSetup`) makes the material and
the three cluster prefabs. See `ARCHITECTURE.md` section 30.4.

## door_split.py

Splits a door model into a frame and a leaf (change `working-doors`), so the leaf can swing on its own. Works on a copy
of the model in a temp folder.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/door_split.py -- `
  Assets/ThirdParty/Sketchfab/HospitalDoor_anasrar/source/untitled.fbx `
  Assets/_Project/Art/Generated/Doors `
  docs/Screenshots/assets_update/door_split_blender_check.jpg
```

| Argument | What |
| --- | --- |
| 1 | The door model (FBX). |
| 2 | The output folder (only written when there is a frame to split off). |
| 3 (optional) | A check image (JPG, 720 x 480): the model coloured by part (slab grey, glass blue, handles gold, frame parts purple) with a red bar on the hinge axis. |

The script cuts the model into loose parts. The largest flat part is the leaf slab; a part that reaches outside the
slab's width or height is a frame part (a jamb); parts inside the slab's outline (vision panel, glass, handles) belong
to the leaf. With frame parts it writes `HospitalDoor_Split.fbx` with the objects `Frame` and `Leaf` (leaf origin on the
hinge axis, the slab edge nearest the model's origin) and logs `RESULT split`.

**Liam's door (2026-12-08): `RESULT no-split`.** The model has no door frame: it is one leaf of 1.21 x 2.10 m (in the
scene) with a vision panel (the material called `Frame` is the frame of the glass, inside the leaf), the glass and four
handle parts, and the hinge at the edge opposite the handle. Nothing is exported; Unity turns the whole model around the
hinge (`WardDoorSetup`, design decision 5). See `ARCHITECTURE.md` section 30.6.
