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

## doctor_lod.py

The LOD doctor (2026-12-11, change `lod-doctors`): a man and a woman from the download `doctorsurgeon-breathing-idle/`
("Breathing Idle", Mixamo character Ch16: `source/Breathing Idle.fbx` and `textures/Ch16_*`). Same pattern as
`nurse_lod_variants.py` (it imports its helpers and `nurse_face.py`), but without the mask, so the doctors can talk.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/doctor_lod.py -- `
  doctorsurgeon-breathing-idle `
  Assets/_Project/Art/Generated/Characters/DoctorLOD `
  docs/Screenshots/lod_doctors `
  [--only Male,Female] [--debug <folder>]
```

Output (about 12 MB, the run takes about 90 s):
- `DoctorLOD_Male.fbx`, `DoctorLOD_Female.fbx`: Liam's 25 bones and three skinned meshes `DoctorLOD_<look>_LOD0/1/2`
  (man 17,427, 6,613 and 2,435 triangles; woman 17,652, 6,730 and 2,481), material slots `DoctorLOD_Clothes`,
  `DoctorLOD_Skin`, `DoctorLOD_Gear` and `DoctorLOD_Lashes` (LOD0 only), the 14 face shapes on LOD0.
- Textures at the size of the download: `DoctorLOD_Male_Albedo.jpg` (4096, skin and scrubs), `DoctorLOD_Female_Skin.jpg`
  (4096), `DoctorLOD_Body_Normal.jpg` (4096), `DoctorLOD_Body_SpecGloss.png` (2048), `DoctorLOD_Gear_Albedo.jpg` and
  `_Normal.jpg` (2048, cap and shoes), `DoctorLOD_Gear_SpecGloss.png` (1024), `DoctorLOD_Lashes.png` (512, alpha).
- `DoctorLOD.json`: triangles per LOD and part, the repairs (texels, gains) and the face landmarks.

What it does to the texture (all from a position map of the head and the meshes, nothing by hand):
- **Under the mask**: the grey shadow is lifted to the skin colour around it, the strap lines and unpainted texels are
  filled.
- **Cloth shadow**: the dark band where the scrub top lay on the skin (the V of the neckline, the sleeve edges) is found
  next to the top's mesh and lifted to the skin around it.
- **Eyes and mouth**: the band along the upper lid rims is lifted toward the lid skin (Blink stretches it over the
  closed lid); the inside of the lips becomes an even dark red with little shine (MouthOpen shows it).
- **The woman**: no stubble or beard shadow, his brows filled and thinner arched ones painted, a little make-up (lash
  line, lids, cheeks, lips), smoother skin, brown hair under the cap. Her shape is a smooth warp of all parts and bones
  (shoulders, bust, waist, hips, jaw, nose, lips), longer lashes, a rounder cap and a small bun.

Face shapes: `nurse_face.add_face_shapes`, then `keep_upper_lip`: `nurse_face` moves every vertex up to 2 mm above the
mouth line with the jaw, which on this face was the lower edge of the upper lip; the texture tells the lips apart (the
dark band of the inner lips lies between them), and the upper lip stays still in MouthOpen and Grimace.

Checks: triangles per LOD, 25 bones, every vertex weighted, the lips and the upper lip found. `all checks passed` at the
end, otherwise it stops with `FAILED ...`. With `--debug` it writes images of every repair (before and after).

Unity side: `ProCommVR > Setup > Doctor LOD` (`ProCommVR.Editor.DoctorLodSetup.Run`), then `13. Build Prototype 1 LOD`
(`ARCHITECTURE.md` section 41).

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

## gps_sign.py

Makes the GPS sign for the top of the view (`GpsSign`, 2026-12-15): a round blue road sign with a white rim and a white
arrow, after a reference picture from Jalil. Everything is built from code (no download).

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/gps_sign.py -- `
  Assets/_Project/Art/Generated/Navigation `
  docs/Screenshots/gps_sign
```

| Argument | What |
| --- | --- |
| 1 | The output folder. |
| 2 (optional) | A folder for two check images (PNG, 800 x 800): the sign from the front in flat colours (to compare with the picture) and at three quarters with the arrow turned 40 degrees to the right. The copies in the repo are `docs/Screenshots/gps_sign/blender_gps_sign_*.png`. |

Output: `GpsSign.fbx` with three meshes, 1 m across (Unity scales it to 64 mm): `Disc` (the blue plate, 3 cm thick),
`Rim` (the white ring, 6 mm proud, bevelled) and `Arrow` (6 mm proud, bevelled, its origin in the middle of the sign so
Unity can turn it around the centre). Front towards -Y in Blender, exported with Apply Transform (Y-up mesh data, no
rotation on the objects). 2,704 triangles, flat normals. The shape is measured from the picture in units of the outer
radius R: rim 0.046 R; arrow tip 0.70 R up; barbs 0.38 R to each side with rounded tips; shaft 0.248 R wide, 0.70 R down.
Blue #1F429F.

Unity side: `GpsSignSetup` (called by `WardNavigationSetup.AddToScene`) imports only the meshes and gives them the
overlay materials. See `ARCHITECTURE.md` section 36.5.

## door_trigger_hint.py

Makes the picture on the door hint signs (2026-12-16): a generic VR controller from the side with its trigger in orange
and a curved arrow that pulls the trigger. Built from code (no download, no brand), rendered flat (Workbench, flat
colours, an outline) on a transparent background.

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/door_trigger_hint.py -- `
  Assets/_Project/Art/Generated/Navigation/DoorHint_Trigger.png `
  docs/Screenshots/door_click/blender_door_hint.png
```

| Argument | What |
| --- | --- |
| 1 | The PNG to write (512 x 512, alpha). |
| 2 (optional) | A check image on a grey background. |

Checks (exit code 1 and `FAILED` when one fails): the drawing covers enough of the picture, the orange trigger is
visible, and there is a margin all around. Last run: covers 32 %, orange 4.6 %, margin 27 px. Unity side:
`WardDoorSetup` puts the picture next to the text "Pull the trigger to open" on both faces of every working door. See
`ARCHITECTURE.md` section 36.6 (update 2026-12-16).

## patient_lod.py

Makes Patient X of Scenario 1 (Mr. X, 51, the infected knee replacement of `Case_1A`) with three levels of detail, from
the older man of the LOD nurse (the output of `nurse_lod_variants.py`; the nurse download is not needed).

```powershell
& "<blender>\blender.exe" --background --factory-startup --python Tools/Blender/patient_lod.py -- `
  Assets/_Project/Art/Generated/Characters/NurseLOD `
  Assets/_Project/Art/Generated/Characters/PatientLOD `
  docs/Screenshots/patient_lod
```

| Argument | What |
| --- | --- |
| 1 | The LOD nurse folder (`NurseLOD_Male_Older.fbx` and its textures; only read). |
| 2 | The output folder. |
| 3 (optional) | A folder for check images: the whole body, the face (front, three quarters, back), a hand, the bandaged knee and the three LODs side by side. |

What it changes: off with the cap, the mask, the hair cards (the lashes stay) and the skin of the hands (the gloves become
the hands, in the colour of his forearms, their cuffs under the forearm's skin); short brown-grey hair and a day's
stubble painted in the skin texture from the 3D position of every texel; the scrubs recoloured to pale blue pyjamas, the
shoes to grey socks; the right trouser leg rolled up above the knee with a skinned, bandaged leg under it (the bandage
texture on the free mask tile, a stain of wound fluid and blood on the knee); Liam's 14 face shapes on LOD0.

Output: `PatientLOD.fbx` (rig `PatientLOD_Rig`, meshes `PatientLOD_LOD0/1/2` and `Bandage (infected knee)`, materials
`PatientLOD_Clothes`, `PatientLOD_Skin`, `PatientLOD_Lashes`), the textures (`PatientLOD_Clothes_Albedo.jpg`, `_Normal`,
`_SpecGloss`, `PatientLOD_Skin.jpg`, `_Normal`, `_SpecGloss`, `PatientLOD_Lashes.png`) and `PatientLOD.json` (what was
removed, the landmarks of the head, the bandage, triangles per LOD). Triangles: LOD0 12,221, LOD1 5,161, LOD2 2,057
(bandage included). Exit code 1 and `FAILED` lines when a check fails (too little hair or stubble, lips not found, face
shapes missing, LODs not in order).

Unity side: `PatientLodSetup` (menu *ProCommVR > Setup > Patient LOD*) makes `PatientX_LOD.prefab`; Prototype1 uses it
for Patient_1A. See `ARCHITECTURE.md` section 46.

## hospital_kit.py

Takes furniture out of the hospital download (a whole hospital floor made with SimLab: 6.5 million triangles in 10,604
meshes, every piece a loose soup of faces) as separate models at full detail: nothing is decimated or simplified.

```
blender --background --factory-startup --python Tools/Blender/hospital_kit.py -- hospital/source/hospital.glb Assets/ThirdParty/Sketchfab/HospitalKit docs/Screenshots/hospital_kit
```

| Argument | What |
| --- | --- |
| 1 | `hospital.glb` of the download (only read; the download is not in Git, see `.gitignore`). |
| 2 | The output folder. |
| 3 (optional) | A folder for check renders (`kit_<piece>.png`, the bed also from the side). |

The pieces are listed in `PROPS` by their group node in the GLB and a turn so their front faces +Y in Blender (+Z in
Unity): the bedside cabinet, the drip stand, the office chair, the monitor, the keyboard and the waiting bench. Every
piece loses only the yaw of its group (the Y-up to Z-up turn of the export stays), gets its footprint centred on the
origin and its bottom on the floor.

The bed (group `Node_1056`: the bed and the gas panel on the wall behind it) is a hand-cranked bed with its back rest
fixed at 18.7 degrees and the mattress in the same soup as the frame. The script cuts the frame on the hinge plane, takes
the back rest (with the mattress part on it and the top of its strut) out as `Mattress_Head`, lays it flat, scales the bed
to 2.15 m long (width with it, height not), adds a pillow and writes the gas panel apart as `BedHeadPanel`. Output parts:
`Frame`, `Mattress_Head`, `Pillow`.

Output: `Models/<piece>.fbx`, the textures the pieces use (`Textures/`) and `kit.json` (pieces with triangles and
materials, the materials with colour, metallic, roughness, texture and see-through, the bed's measures). About 112,000
triangles in all; the bed is 23,762, the gas panel 14,014.

Unity side: `HospitalKitSetup` (menu *ProCommVR > Setup > Hospital Kit*) makes the materials and the prefabs,
`ElectricBedBuilder.BuildKit` makes the bed electric and `UWardBuilder` places the pieces. See `ARCHITECTURE.md`
section 47.