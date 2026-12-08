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

Unity side: `ProCommVR > Setup > Character Variations` imports the FBX (Humanoid), makes the materials and the prefab
`Assets/_Project/Prefabs/Characters/NurseSurgical.prefab`. See `ARCHITECTURE.md` section 30.2.
