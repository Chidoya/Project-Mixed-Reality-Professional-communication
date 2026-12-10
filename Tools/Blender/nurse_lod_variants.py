"""
Makes the surgical nurse in six looks, each with three levels of detail (LOD), from the downloaded
"nurse-surgical-rigged" model: female and male, each young, adult and older.

    blender --background --factory-startup --python Tools/Blender/nurse_lod_variants.py -- <download dir> <output dir> [<screenshot dir>] [--only Female_Young,Male_Older] [--debug <dir>]

<download dir>    the folder with source/Nurse_Woman_FBX.fbx and textures/ (never changed: the script works on a copy)
<output dir>      e.g. Assets/_Project/Art/Generated/Characters/NurseLOD
<screenshot dir>  optional: per look the front, side and face of LOD0, lineups of the six looks, the three LODs of the
                  young woman, and the download next to the young woman's LOD0 (same light and camera), as JPG
--only            optional: only these looks (the shared textures are always made)
--debug           optional: a folder for check images of the skin texture work (not for Git)

The geometry of every LOD is made as in nurse_surgical_lod.py, whose helpers are used: Liam's 25 bones with the weights
from the FBX clusters, the faces that are never seen removed (skin under the clothes, hair under the cap, the inside of
the mouth), the same triangle budgets, the face with its own budget. What is new:

- Textures at the resolution of the download, nothing scaled down (nurse_surgical_lod.py halved the face and quartered
  the normal maps, which flattened the light on the cloth and the skin): the clothes, shoes, cap, mask, gloves and the
  eyes in one atlas of 4096 x 2048 (base colour, normal map, and the download's gloss map at half size as smoothness),
  the skin in its own textures of 2048 (base colour and normal map per look, gloss 1024), the hair and the eyelashes in
  a cutout texture of 1024.
- Three materials, so a look can change the colour of the skin and the hair in Unity without touching the rest:
  NurseLOD_Clothes (opaque, also the eyes), NurseLOD_Skin (opaque, a texture per look) and NurseLOD_Hair (alpha
  clipped, LOD0 only). The hair texture is a grey detail map: its colour comes from the material.
- The male body: the same mesh and skeleton, reshaped by smooth deformations measured on her body (flatter chest,
  broader shoulders, thicker arms and neck, a straighter waist, narrower hips, a flatter seat, a stronger brow ridge,
  shorter eyelashes), and thicker, darker brows in his skin texture. A deformation is one function of the position
  that moves every part and the bones together, so the scrubs stay over the skin and the animations still fit.
- Age: adult and older get a rounder belly and waist (an older woman also a lower bust) and lines in the skin texture
  (forehead, between the brows, crow's feet, under the eyes), in the base colour and as grooves in the normal map,
  greyer brows, a less even skin tone, and the older looks age spots on the forearms. The lines are placed by the 3D
  position of every texel (a position map baked from the UVs), so they continue over the UV seams.
- Height is not made here: CharacterVariation.HeightScale scales the whole character in Unity.
"""
import bpy
import json
import math
import os
import shutil
import sys
import tempfile

import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nurse_surgical as ns  # noqa: E402  (skin reading, rig, decimation, helpers)
import nurse_surgical_lod as lod  # noqa: E402  (rigged source, hidden faces, LOD budgets, render helpers)

FILE = 'NurseLOD'
VARIANTS = [('Female', 'Young'), ('Female', 'Adult'), ('Female', 'Older'),
            ('Male', 'Young'), ('Male', 'Adult'), ('Male', 'Older')]
AGE = dict(Young=0.0, Adult=0.5, Older=1.0)
MATERIALS = ('Clothes', 'Skin', 'Hair')            # material order in every LOD mesh
PART_MATERIAL = dict(Body='Skin', Hair='Hair', Lashes='Hair')  # every other part: Clothes

# The clothes atlas (4096 x 2048): every texture of the download at its own size. (x0, y0, width, height, texture key)
# in pixels, y from the bottom (v up). The eyes get their box of the body texture, pixel for pixel, at EYE_TILE.
ATLAS_W, ATLAS_H = 4096, 2048
CLOTHES_TILES = {
    'Top': (0, 0, 1024, 1024, 'Top'), 'Bottom': (1024, 0, 1024, 1024, 'Bottom'),
    'Shoes': (2048, 0, 1024, 1024, 'Shoes'), 'Mask': (3072, 0, 1024, 1024, 'Mask'),
    'Gloves': (0, 1024, 1024, 1024, 'Glove'), 'Hat': (1024, 1024, 512, 512, 'Hat'),
}
EYE_TILE = (1536, 1024, 512, 1024)
SKIN_SIZE = 2048
SKIN_GLOSS_SIZE = 1024
HAIR_SIZE = 1024
TILE_PAD = 4  # the cutout texture keeps nurse_surgical_lod.py's layout (hair above, eyelashes below)
SPEC_MAX = 0.30  # the highest specular value (sRGB) kept from the download's specular maps

# How much of every age mark a look gets (0..1). Forehead: the three lines from the brows up.
AGE_MARKS = {
    'Young': None,
    'Adult': dict(forehead=(0.40, 0.28, 0.0), glabella=0.25, crows=0.35, crease=0.20, shade=0.20, spots=0.0,
                  brow_grey=0.12, desaturate=0.04, depth=0.00025),
    'Older': dict(forehead=(0.75, 0.65, 0.45), glabella=0.65, crows=0.75, crease=0.50, shade=0.45, spots=1.0,
                  brow_grey=0.50, desaturate=0.10, depth=0.00035),
}
LINE_COLOUR = np.array([0.74, 0.65, 0.62], dtype=np.float32)   # a line multiplies the skin by this
SHADE_COLOUR = np.array([0.88, 0.83, 0.88], dtype=np.float32)  # under the eyes: a little darker and purple
SPOT_COLOUR = np.array([0.82, 0.70, 0.56], dtype=np.float32)   # age spots: brown


def log(message):
    print(f'[nurse_lod_variants] {message}', flush=True)


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def bump(r2):
    """1 at the centre, 0 at and beyond r2 = 1 (r2 is a squared, scaled distance), smooth."""
    return np.where(r2 < 1.0, (1.0 - np.minimum(r2, 1.0)) ** 2, 0.0)


def wave(t, seed):
    """A smooth pseudo-random curve in 0..1 (three sines)."""
    rng = np.random.default_rng(seed)
    f = rng.uniform(0.7, 1.4, 3)
    p = rng.uniform(0.0, 2 * math.pi, 3)
    s = 0.5 * np.sin(t * f[0] + p[0]) + 0.3 * np.sin(t * f[1] * 2.3 + p[1]) + 0.2 * np.sin(t * f[2] * 5.1 + p[2])
    return 0.5 + 0.5 * s


def variant_name(gender, age):
    return f'{gender}_{age}'


# ---- Images ------------------------------------------------------------------------------------------------------------

def save_image(pixels, path, jpeg=False, quality=92):
    h, w = pixels.shape[:2]
    image = bpy.data.images.new(os.path.basename(path), w, h, alpha=not jpeg)
    image.pixels.foreach_set(np.clip(pixels, 0.0, 1.0).astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = 'JPEG' if jpeg else 'PNG'
    if jpeg:
        bpy.context.scene.render.image_settings.quality = quality
        try:
            image.save(quality=quality)
        except TypeError:
            image.save()
    else:
        image.save()
    bpy.data.images.remove(image)


def box_blur(a, radius, axis=None):
    """Box blur over 2 * radius + 1 pixels (both axes, or one)."""
    if radius < 1:
        return a
    out = a
    for ax in ((0, 1) if axis is None else (axis,)):
        acc = np.zeros_like(out)
        for d in range(-radius, radius + 1):
            acc += np.roll(out, d, axis=ax)
        out = acc / (2 * radius + 1)
    return out


# ---- Shared textures ---------------------------------------------------------------------------------------------------

def uv_box(obj, size, margin=0.004):
    """The pixel box (x0, y0, x1, y1) of an object's UVs in a texture of this size, with a margin."""
    uvs = np.array([l.uv[:] for l in obj.data.uv_layers[0].data])
    lo = np.clip(uvs.min(axis=0) - margin, 0.0, 1.0)
    hi = np.clip(uvs.max(axis=0) + margin, 0.0, 1.0)
    return (int(math.floor(lo[0] * size)), int(math.floor(lo[1] * size)),
            int(math.ceil(hi[0] * size)), int(math.ceil(hi[1] * size)))


def build_clothes_atlas(work, out_dir, eye_box, report):
    tex = lambda key, kind: os.path.join(work, ns.TEXTURE_FILE.format(key, kind))
    albedo = np.zeros((ATLAS_H, ATLAS_W, 4), dtype=np.float32)
    albedo[:, :, 3] = 1.0
    normal = np.zeros((ATLAS_H, ATLAS_W, 4), dtype=np.float32)
    normal[:, :, 0] = normal[:, :, 1] = 0.5
    normal[:, :, 2] = normal[:, :, 3] = 1.0
    specgloss = np.zeros((ATLAS_H, ATLAS_W, 4), dtype=np.float32)  # RGB = specular colour, alpha = gloss (smoothness)
    kinds = ((albedo, 'diffuse'), (normal, 'normal'), (specgloss, 'specular'), (specgloss, 'gloss'))
    for part, (x0, y0, w, h, key) in CLOTHES_TILES.items():
        for target, kind in kinds:
            source = lod.image_pixels(tex(key, kind))
            if source.shape[:2] != (h, w):
                log(f'atlas: {key} {kind} is {source.shape[1]} px, scaled to its {w} px tile')
                source = lod.resized(source, w, h)
            if kind == 'gloss':
                target[y0:y0 + h, x0:x0 + w, 3] = source[:, :, 0]
            else:
                target[y0:y0 + h, x0:x0 + w, :3] = source[:, :, :3]
        log(f'atlas: {key} at ({x0}, {y0}), {w} x {h} px (the size of the download)')
    bx0, by0, bx1, by1 = eye_box
    ex, ey, ew, eh = EYE_TILE
    if bx1 - bx0 > ew or by1 - by0 > eh:
        raise SystemExit(f'eye box {bx1 - bx0} x {by1 - by0} px does not fit its tile {ew} x {eh}')
    for target, kind in kinds:
        source = lod.image_pixels(tex('Body', kind))
        crop = source[by0:by1, bx0:bx1]
        if kind == 'gloss':
            target[ey:ey + crop.shape[0], ex:ex + crop.shape[1], 3] = crop[:, :, 0]
        else:
            target[ey:ey + crop.shape[0], ex:ex + crop.shape[1], :3] = crop[:, :, :3]
    log(f'atlas: eyes {bx1 - bx0} x {by1 - by0} px of the body texture at ({ex}, {ey}), pixel for pixel')
    # The download's specular map is almost white on the eyes and up to 0.8 on the gloves: in a specular workflow
    # (Unity's too) that makes a mirror and hides the iris. Capped at 0.3 (sRGB, a reflectance of about 7%), the gloss
    # stays, so the eyes and the gloves still shine.
    specgloss[:, :, :3] = np.minimum(specgloss[:, :, :3], SPEC_MAX)
    names = dict(albedo=f'{FILE}_Clothes_Albedo.jpg', normal=f'{FILE}_Clothes_Normal.jpg',
                 specgloss=f'{FILE}_Clothes_SpecGloss.png')
    save_image(albedo, os.path.join(out_dir, names['albedo']), jpeg=True, quality=92)
    save_image(normal, os.path.join(out_dir, names['normal']), jpeg=True, quality=95)
    save_image(lod.resized(specgloss, ATLAS_W // 2, ATLAS_H // 2), os.path.join(out_dir, names['specgloss']))
    report['clothes'] = dict(names, size=[ATLAS_W, ATLAS_H], specgloss_size=[ATLAS_W // 2, ATLAS_H // 2],
                             tiles={k: v[:4] for k, v in CLOTHES_TILES.items()}, eyes=list(EYE_TILE[:2]) + [bx1 - bx0, by1 - by0])
    return names


def build_hair_texture(work, out_dir, lashes_box, report):
    """The cutout texture as in nurse_surgical_lod.py (hair in the upper three quarters, the eyelashes' box of the body
    texture in the lower left quarter), with the hair as a grey detail map. Returns the file name and the hair colour
    that gives the download's look (the material colour)."""
    tex = lambda key, kind: os.path.join(work, ns.TEXTURE_FILE.format(key, kind))
    cutout = np.zeros((HAIR_SIZE, HAIR_SIZE, 4), dtype=np.float32)
    hair = lod.image_pixels(tex('Hair', 'diffuse'))
    hair[:, :, 3] = lod.image_pixels(tex('Hair', 'opacity'))[:, :, 0]
    used = hair[:, :, 3] > 0.5
    rgb = hair[:, :, :3]
    luminance = rgb @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    mean = rgb[used].mean(axis=0)
    mean_luminance = float(luminance[used].mean())
    grey = np.clip(luminance / (mean_luminance * 1.25), 0.0, 1.0)
    hair[:, :, 0] = hair[:, :, 1] = hair[:, :, 2] = grey
    colour = [round(float(min(1.0, c * 1.25)), 4) for c in mean]
    x0, y0 = TILE_PAD, int(0.25 * HAIR_SIZE) + TILE_PAD
    w, h = HAIR_SIZE - 2 * TILE_PAD, int(0.75 * HAIR_SIZE) - 2 * TILE_PAD
    cutout[y0:y0 + h, x0:x0 + w] = lod.resized(hair, w, h)
    body = lod.image_pixels(tex('Body', 'diffuse'))
    body[:, :, 3] = lod.resized(lod.image_pixels(tex('Body', 'opacity')), body.shape[1], body.shape[0])[:, :, 0]
    bx0, by0, bx1, by1 = lashes_box
    s = int(0.25 * HAIR_SIZE) - 2 * TILE_PAD
    cutout[TILE_PAD:TILE_PAD + s, TILE_PAD:TILE_PAD + s] = lod.resized(body[by0:by1, bx0:bx1], s, s)
    name = f'{FILE}_Hair.png'
    save_image(cutout, os.path.join(out_dir, name))
    report['hair'] = dict(texture=name, size=HAIR_SIZE, color=colour)
    log(f'hair: grey detail map, material colour {colour} (the mean of the download x 1.25)')
    return name, colour


# ---- The skin: position map, landmarks, age and gender marks -----------------------------------------------------------

def position_map(body, size, keep):
    """The 3D position (source coordinates) of every texel of the body texture covered by a triangle that keep()
    accepts (by its centre); NaN elsewhere."""
    mesh = body.data
    mesh.calc_loop_triangles()
    co = np.empty(len(mesh.vertices) * 3, dtype=np.float32)
    mesh.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3).astype(np.float64)
    uv = np.empty(len(mesh.loops) * 2, dtype=np.float32)
    mesh.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2).astype(np.float64)
    n = len(mesh.loop_triangles)
    tri_loops = np.empty(n * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('loops', tri_loops)
    tri_loops = tri_loops.reshape(-1, 3)
    tri_verts = np.empty(n * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('vertices', tri_verts)
    tri_verts = tri_verts.reshape(-1, 3)
    pos = np.full((size, size, 3), np.nan, dtype=np.float32)
    chosen = np.nonzero(keep(co[tri_verts].mean(axis=1)))[0]
    for t in chosen:
        p = uv[tri_loops[t]] * size - 0.5
        v = co[tri_verts[t]]
        x0, x1 = max(int(math.floor(p[:, 0].min())), 0), min(int(math.ceil(p[:, 0].max())), size - 1)
        y0, y1 = max(int(math.floor(p[:, 1].min())), 0), min(int(math.ceil(p[:, 1].max())), size - 1)
        if x1 < x0 or y1 < y0:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        (ax, ay), (bx, by), (cx, cy) = p
        d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-12:
            continue
        l0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / d
        l1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / d
        l2 = 1.0 - l0 - l1
        inside = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
        if inside.any():
            pos[ys[inside], xs[inside]] = (l0[inside, None] * v[0] + l1[inside, None] * v[1] + l2[inside, None] * v[2])
    log(f'position map: {len(chosen)} triangles, {int(np.isfinite(pos[:, :, 0]).sum())} texels')
    return pos


def landmarks(parts, heads, pos, albedo):
    """Where the marks go, measured on her: eyes, brows, the edge of the cap, the mask, the forearms."""
    head = heads['Head']
    cx = float(head.x)
    eyes = np.array([v.co[:] for v in parts['Eyes'].data.vertices])
    side = {}
    for s in (-1, 1):
        e = eyes[(eyes[:, 0] - cx) * s > 0]
        side[s] = dict(x=float(abs(e[:, 0].mean() - cx)), z=float(e[:, 2].mean()), outer=float(np.abs(e[:, 0] - cx).max()),
                       top=float(e[:, 2].max()))
    eye_x = (side[1]['x'] + side[-1]['x']) / 2
    eye_z = (side[1]['z'] + side[-1]['z']) / 2
    eye_outer = (side[1]['outer'] + side[-1]['outer']) / 2
    eye_top = (side[1]['top'] + side[-1]['top']) / 2
    hat = np.array([v.co[:] for v in parts['Hat'].data.vertices])
    front_hat = hat[(np.abs(hat[:, 0] - cx) < 0.03) & (hat[:, 1] < head.y - 0.05)]
    cap_z = float(front_hat[:, 2].min()) if len(front_hat) else eye_top + 0.05
    mask = np.array([v.co[:] for v in parts['Mask'].data.vertices])
    front_mask = mask[(np.abs(mask[:, 0] - cx) < 0.012) & (mask[:, 1] < head.y - 0.05)]
    mask_top = float(front_mask[:, 2].max()) if len(front_mask) else eye_z - 0.02
    gloves = np.array([v.co[:] for v in parts['Gloves'].data.vertices])
    glove_x = float(np.abs(gloves[:, 0] - cx).min())

    # The brows: the darkest height above each eye in the skin texture.
    x, y, z = pos[:, :, 0] - cx, pos[:, :, 1], pos[:, :, 2]
    valid = np.isfinite(z)
    lum = albedo[:, :, :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    with np.errstate(invalid='ignore'):
        band = valid & (np.abs(np.abs(x) - eye_x) < 0.012) & (z > eye_top) & (z < eye_top + 0.035) & (y < head.y - 0.05)
    zs, ls = z[band], lum[band]
    best, brow_z = 9.0, eye_top + 0.012
    for zb in np.arange(eye_top + 0.002, eye_top + 0.033, 0.001):
        sel = np.abs(zs - zb) < 0.0015
        if sel.sum() > 20 and ls[sel].mean() < best:
            best, brow_z = float(ls[sel].mean()), float(zb)
    lm = dict(cx=cx, head_y=float(head.y), eye_x=eye_x, eye_z=eye_z, eye_outer=eye_outer, eye_top=eye_top,
              brow_z=brow_z, cap_z=cap_z, mask_top=mask_top, glove_x=glove_x,
              forearm_x=float(abs(heads['LeftForeArm'].x - cx)))
    log('landmarks: ' + ', '.join(f'{k} {v:.4f}' for k, v in lm.items()))
    return lm


def age_marks(pos, lm, seed=5):
    """Every mark as a map (0..1) over the skin texture."""
    with np.errstate(invalid='ignore'):
        x = np.nan_to_num(pos[:, :, 0] - lm['cx'], nan=9.0)
        y = np.nan_to_num(pos[:, :, 1], nan=9.0)
        z = np.nan_to_num(pos[:, :, 2], nan=-9.0)
    ax = np.abs(x)
    face = smoothstep(lm['head_y'] - 0.02, lm['head_y'] - 0.06, y)     # the front of the head
    temple = smoothstep(lm['head_y'] + 0.01, lm['head_y'] - 0.04, y)  # also the sides (crow's feet)
    brow, cap = lm['brow_z'], lm['cap_z']
    marks = {}
    forehead = []
    for i, dz in enumerate((0.012, 0.0195, 0.027)):
        zc = brow + dz - 0.0022 * (x / 0.045) ** 2 + 0.0005 * np.sin(x * 150.0 + i * 1.7)
        line = np.exp(-((z - zc) / 0.00075) ** 2)
        segments = 0.35 + 0.65 * smoothstep(0.25, 0.6, wave(x * 95.0, seed + i))
        reach = 1.0 - smoothstep(0.022 + 0.004 * i, 0.040 + 0.003 * i, ax)
        forehead.append(line * segments * reach * face * (z < cap - 0.0015))
    marks['forehead'] = forehead
    glabella = np.zeros_like(z)
    for s in (-1, 1):
        d = (x - s * (0.0065 + 0.0018 * (z - brow) / 0.012)) / 0.00055
        along = smoothstep(brow - 0.005, brow - 0.001, z) * (1.0 - smoothstep(brow + 0.007, brow + 0.013, z))
        glabella = np.maximum(glabella, np.exp(-d ** 2) * along)
    marks['glabella'] = glabella * face
    crows = np.zeros_like(z)
    for s in (-1, 1):
        cx, cz = s * (lm['eye_outer'] + 0.004), lm['eye_z']
        dx, dz = x - cx, z - cz
        for k, angle in enumerate((-30.0, -9.0, 13.0)):
            a = math.radians(angle)
            ux, uz = s * math.cos(a), math.sin(a)
            along = dx * ux + dz * uz
            perp = -dx * uz + dz * ux + 0.0010 * (along / 0.015) ** 2 * (1 if angle > 0 else -1)
            line = (np.exp(-(perp / 0.0005) ** 2) * smoothstep(0.001, 0.004, along)
                    * (1.0 - smoothstep(0.009 + 0.002 * k, 0.017, along)))
            crows = np.maximum(crows, line * (x * s > 0))
    marks['crows'] = crows * temple
    crease = np.zeros_like(z)
    shade = np.zeros_like(z)
    for s in (-1, 1):
        ex, ez = s * lm['eye_x'], lm['eye_z']
        r = np.sqrt(((x - ex) / 0.020) ** 2 + ((z - (ez + 0.002)) / 0.021) ** 2)
        lower = smoothstep(ez - 0.004, ez - 0.008, z) * (x * s > 0)
        crease = np.maximum(crease, np.exp(-((r - 1.0) / 0.055) ** 2) * lower)
        shade = np.maximum(shade, (1.0 - smoothstep(0.65, 1.0, r)) * smoothstep(ez - 0.006, ez - 0.011, z) * (x * s > 0))
    marks['crease'] = crease * face
    marks['shade'] = shade * face
    # Age spots: on the forearms (between the elbow and the glove) and a few faint ones at the temples.
    rng = np.random.default_rng(seed)
    spots = np.zeros_like(z)
    arm = (ax > lm['forearm_x'] - 0.06) & (ax < lm['glove_x']) & (z > 1.2)
    if arm.any():
        idx = np.argwhere(arm)
        for _ in range(70):
            r0, c0 = idx[rng.integers(len(idx))]
            centre = np.array([x[r0, c0], y[r0, c0], z[r0, c0]])
            radius = rng.uniform(0.0012, 0.0035)
            strength = rng.uniform(0.35, 1.0)
            rs, re = max(r0 - 60, 0), min(r0 + 61, z.shape[0])
            cs, ce = max(c0 - 60, 0), min(c0 + 61, z.shape[1])
            d = np.sqrt((x[rs:re, cs:ce] - centre[0]) ** 2 + (y[rs:re, cs:ce] - centre[1]) ** 2 + (z[rs:re, cs:ce] - centre[2]) ** 2)
            spots[rs:re, cs:ce] = np.maximum(spots[rs:re, cs:ce], strength * (1.0 - smoothstep(0.45 * radius, radius, d)))
    marks['spots'] = spots
    return marks


def brow_mask(albedo, pos, lm):
    """The painted brows (0..1): darker than the skin around them, in a band around the brow height."""
    with np.errstate(invalid='ignore'):
        x = np.nan_to_num(pos[:, :, 0] - lm['cx'], nan=9.0)
        y = np.nan_to_num(pos[:, :, 1], nan=9.0)
        z = np.nan_to_num(pos[:, :, 2], nan=-9.0)
    band = (np.abs(z - lm['brow_z']) < 0.009) & (np.abs(x) > 0.003) & (np.abs(x) < 0.062) & (y < lm['head_y'] - 0.05)
    lum = albedo[:, :, :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    reference = float(np.percentile(lum[band], 80)) if band.any() else 0.6
    mask = np.clip((reference - lum) / (0.30 * reference), 0.0, 1.0) * band
    return box_blur(mask.astype(np.float32), 1), band


def texel_size(pos, band):
    """The size of one texel in meters around the brows."""
    d = np.linalg.norm(pos[:, 1:] - pos[:, :-1], axis=2)
    sel = band[:, 1:] & np.isfinite(d)
    return float(np.median(d[sel])) if sel.any() else 0.0003


def thicker_brows(rgb, brows, texel, rng):
    """His brows: the painted brows grown up and down (about 1.1 mm) and sideways (0.5 mm), darker, with strands."""
    ry, rx = max(1, int(round(0.0011 / texel))), max(1, int(round(0.0005 / texel)))
    grown = brows.copy()
    for dy in range(-ry, ry + 1):
        for dx in range(-rx, rx + 1):
            fade = 1.0 - 0.35 * abs(dy) / ry
            grown = np.maximum(grown, np.roll(np.roll(brows, dy, axis=0), dx, axis=1) * fade)
    grown = box_blur(grown, 1)
    colour = rgb[brows > 0.5].mean(axis=0) * 0.78 if (brows > 0.5).any() else np.array([0.25, 0.18, 0.13])
    strands = 0.78 + 0.44 * box_blur(rng.random(brows.shape).astype(np.float32), 2, axis=1)
    amount = np.clip(grown * 0.88, 0.0, 1.0)[:, :, None]
    log(f'brows: grown {ry} px up and down, {rx} px sideways (texel {texel * 1000:.2f} mm), colour {np.round(colour, 3)}')
    return rgb * (1.0 - amount) + (colour[None, None, :] * strands[:, :, None]) * amount


def groove_normals(normal, height, pos):
    """Adds the slope of a height map (meters) to a tangent-space normal map (+Y, OpenGL as the download is read)."""
    def diff(a, axis):
        return (np.roll(a, -1, axis=axis) - np.roll(a, 1, axis=axis)) * 0.5
    with np.errstate(invalid='ignore'):
        du = np.linalg.norm(diff(pos, 1), axis=2)
        dv = np.linalg.norm(diff(pos, 0), axis=2)
        ok_u = np.isfinite(du) & (du > 1e-6)
        ok_v = np.isfinite(dv) & (dv > 1e-6)
        su = np.where(ok_u, diff(height, 1) / np.where(ok_u, du, 1.0), 0.0)
        sv = np.where(ok_v, diff(height, 0) / np.where(ok_v, dv, 1.0), 0.0)
    n = normal[:, :, :3] * 2.0 - 1.0
    nx, ny, nz = n[:, :, 0] - su, n[:, :, 1] - sv, n[:, :, 2]
    length = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-8
    out = normal.copy()
    out[:, :, 0] = nx / length * 0.5 + 0.5
    out[:, :, 1] = ny / length * 0.5 + 0.5
    out[:, :, 2] = nz / length * 0.5 + 0.5
    return out


def build_skin_textures(work, out_dir, parts, heads, report, debug_dir=None, only=None):
    """The base colour of every look and the normal map of every age, from the download's body textures."""
    tex = lambda kind: os.path.join(work, ns.TEXTURE_FILE.format('Body', kind))
    albedo = lod.image_pixels(tex('diffuse'))
    normal = lod.image_pixels(tex('normal'))
    if albedo.shape[0] != SKIN_SIZE or normal.shape[0] != SKIN_SIZE:
        albedo, normal = lod.resized(albedo, SKIN_SIZE, SKIN_SIZE), lod.resized(normal, SKIN_SIZE, SKIN_SIZE)
    specgloss = lod.image_pixels(tex('specular'))
    specgloss[:, :, :3] = np.minimum(specgloss[:, :, :3], SPEC_MAX)
    specgloss[:, :, 3] = lod.image_pixels(tex('gloss'))[:, :, 0]
    gloss_name = f'{FILE}_Skin_SpecGloss.png'
    save_image(lod.resized(specgloss, SKIN_GLOSS_SIZE, SKIN_GLOSS_SIZE), os.path.join(out_dir, gloss_name))

    head = heads['Head']

    def keep(centres):
        face = (centres[:, 2] > head.z - 0.04) & (centres[:, 1] < head.y + 0.03)
        arms = np.abs(centres[:, 0] - head.x) > 0.25
        return face | arms

    pos = position_map(parts['Body'], SKIN_SIZE, keep)
    lm = landmarks(parts, heads, pos, albedo)
    marks = age_marks(pos, lm)
    brows, band = brow_mask(albedo, pos, lm)
    texel = texel_size(pos, band)
    rng = np.random.default_rng(21)
    w = np.array([0.299, 0.587, 0.114], dtype=np.float32)

    normals, colours = {}, {}
    for age, spec in AGE_MARKS.items():
        name = f'{FILE}_Skin_Normal_{age}.jpg'
        if spec is None:
            out = normal
        else:
            lines = sum(m * a for m, a in zip(marks['forehead'], spec['forehead']))
            lines = np.maximum(lines, marks['glabella'] * spec['glabella'])
            lines = np.maximum(lines, marks['crows'] * spec['crows'])
            lines = np.maximum(lines, marks['crease'] * spec['crease'])
            out = groove_normals(normal, -np.clip(lines, 0.0, 1.0) * spec['depth'], pos)
        save_image(out, os.path.join(out_dir, name), jpeg=True, quality=95)
        normals[age] = name
    for gender, age in VARIANTS:
        variant = variant_name(gender, age)
        rgb = albedo[:, :, :3].copy()
        if gender == 'Male':
            rgb = thicker_brows(rgb, brows, texel, rng)
        spec = AGE_MARKS[age]
        if spec is not None:
            lines = sum(m * a for m, a in zip(marks['forehead'], spec['forehead']))
            lines = np.maximum(lines, marks['glabella'] * spec['glabella'])
            lines = np.maximum(lines, marks['crows'] * spec['crows'])
            lines = np.clip(np.maximum(lines, marks['crease'] * spec['crease']), 0.0, 1.0)
            rgb = rgb * (1.0 - lines[:, :, None] * (1.0 - LINE_COLOUR))
            rgb = rgb * (1.0 - (marks['shade'] * spec['shade'])[:, :, None] * (1.0 - SHADE_COLOUR))
            rgb = rgb * (1.0 - (marks['spots'] * spec['spots'])[:, :, None] * (1.0 - SPOT_COLOUR))
            # Greyer brows, salt and pepper; thicker brows (his) count as brows too.
            lum = rgb @ w
            brow_now = np.clip((np.percentile(lum[band], 80) - lum) / (0.3 * np.percentile(lum[band], 80)), 0, 1) * band
            salt = (rng.random(brows.shape) > 0.45).astype(np.float32)
            grey = np.clip(np.array([0.62, 0.60, 0.58]) * (0.85 + 0.3 * rng.random(brows.shape))[:, :, None], 0, 1)
            amount = (box_blur(brow_now.astype(np.float32), 1) * salt * spec['brow_grey'])[:, :, None]
            rgb = rgb * (1.0 - amount) + grey * amount
            # A less even, a little less saturated skin.
            lum = rgb @ w
            rgb = rgb * (1.0 - spec['desaturate']) + lum[:, :, None] * spec['desaturate']
            rgb = rgb * np.array([1.0, 0.995, 0.975]) ** (AGE[age] * 1.0)
        out = albedo.copy()
        out[:, :, :3] = np.clip(rgb, 0.0, 1.0)
        name = f'{FILE}_{variant}_Skin.jpg'
        save_image(out, os.path.join(out_dir, name), jpeg=True, quality=92)
        colours[variant] = name
        if debug_dir:
            face = out[int(0.62 * SKIN_SIZE):int(0.98 * SKIN_SIZE), int(0.0 * SKIN_SIZE):int(0.55 * SKIN_SIZE)]
            save_image(face, os.path.join(debug_dir, f'skin_face_{variant}.jpg'), jpeg=True)
    if debug_dir:
        overlay = albedo.copy()
        allm = np.clip(sum(marks['forehead']) + marks['glabella'] + marks['crows'] + marks['crease'], 0, 1)
        overlay[:, :, 0] = np.maximum(overlay[:, :, 0], allm)
        overlay[:, :, 1] = overlay[:, :, 1] * (1 - allm) + brows * 0.0
        overlay[:, :, 2] = np.maximum(overlay[:, :, 2] * (1 - allm), brows)
        overlay[:, :, :3] = np.where(np.isfinite(pos[:, :, :1]), overlay[:, :, :3], overlay[:, :, :3] * 0.5)
        save_image(overlay[::2, ::2], os.path.join(debug_dir, 'skin_marks_overlay.jpg'), jpeg=True)
    report['skin'] = dict(size=SKIN_SIZE, specgloss=gloss_name, specgloss_size=SKIN_GLOSS_SIZE, normals=normals, colours=colours,
                          landmarks={k: round(v, 4) for k, v in lm.items()}, texel_mm=round(texel * 1000, 3))
    return lm, normals, colours, gloss_name


# ---- The male and older bodies -------------------------------------------------------------------------------------------

def body_reference(parts, heads):
    """Measurements of her body that place the deformations (source coordinates: z up, the face toward -y)."""
    cx = float(heads['Head'].x)
    body = np.array([v.co[:] for v in parts['Body'].data.vertices])
    # The front of the body on the middle line, per height (smoothed): the chest of the male lies on it.
    zs = np.arange(0.95, 1.55, 0.01)
    front = []
    for z in zs:
        sel = (np.abs(body[:, 0] - cx) < 0.015) & (np.abs(body[:, 2] - z) < 0.008) & (body[:, 1] < 0.02)
        front.append(body[sel, 1].min() if sel.any() else np.nan)
    front = np.array(front)
    good = np.isfinite(front)
    front = np.interp(zs, zs[good], front[good])
    front = np.convolve(np.pad(front, 2, mode='edge'), np.ones(5) / 5, mode='valid')
    chest = body[(body[:, 2] > 1.2) & (body[:, 2] < 1.42) & (np.abs(body[:, 0] - cx) > 0.04) & (np.abs(body[:, 0] - cx) < 0.14)]
    apex = chest[np.argmin(chest[:, 1])]
    neck = body[(np.abs(body[:, 2] - 1.48) < 0.015) & (np.abs(body[:, 0] - cx) < 0.07) & (body[:, 1] > -0.075)]
    neck_y = float((neck[:, 1].min() + neck[:, 1].max()) / 2) if len(neck) else float(heads['Neck'].y)
    arm = {}
    for bone in ('Arm', 'ForeArm', 'Hand'):
        l, r = heads['Left' + bone], heads['Right' + bone]
        arm[bone] = (float((abs(l.x - cx) + abs(r.x - cx)) / 2), float((l.y + r.y) / 2), float((l.z + r.z) / 2))
    arm_x = [arm['Arm'][0], arm['ForeArm'][0], arm['Hand'][0], 1.2]
    arm_y = [arm['Arm'][1], arm['ForeArm'][1], arm['Hand'][1], arm['Hand'][1]]
    arm_z = [arm['Arm'][2], arm['ForeArm'][2], arm['Hand'][2], arm['Hand'][2]]
    ref = dict(cx=cx, front_z=zs, front_y=front, bust_x=float(abs(apex[0] - cx)), bust_z=float(apex[2]),
               bust_y=float(apex[1]), neck_y=neck_y, arm_x=np.array(arm_x), arm_y=np.array(arm_y), arm_z=np.array(arm_z),
               shoulder_x=arm['Arm'][0], hand_x=arm['Hand'][0])
    log(f'reference: bust apex x {ref["bust_x"]:.3f} z {ref["bust_z"]:.3f} y {ref["bust_y"]:.3f}, front at the bust '
        f'{np.interp(ref["bust_z"], zs, front):.3f}, neck centre y {neck_y:.3f}, shoulder x {ref["shoulder_x"]:.3f}')
    return ref


def make_warp(gender, age, ref, brow_z):
    """The deformation of a look: a function from (N, 3) positions to (N, 3) positions (identity for the young woman)."""
    male = gender == 'Male'
    cx = ref['cx']

    def warp(points):
        p = np.array(points, dtype=np.float64, copy=True)
        x, y, z = p[:, 0], p[:, 1], p[:, 2]
        ax = np.abs(x - cx)
        s = np.where(x >= cx, 1.0, -1.0)
        if male:
            # 1. Thicker arms and hands: scaled around the arm bones (only near the arm, not the torso or the hips).
            ya = np.interp(ax, ref['arm_x'], ref['arm_y'])
            za = np.interp(ax, ref['arm_x'], ref['arm_z'])
            f = (1.0 + 0.13 * smoothstep(0.17, 0.24, ax) * (1.0 - smoothstep(0.56, 0.62, ax))
                 + 0.07 * smoothstep(0.56, 0.62, ax))
            near = 1.0 - smoothstep(0.09, 0.14, np.abs(z - za))
            f = 1.0 + (f - 1.0) * near
            y = ya + (y - ya) * f
            z = za + (z - za) * f
            # 2. A flat chest: whatever lies in front of the middle line of the chest is pulled back toward it (the
            #    order front to back stays, so the scrubs stay over the skin); also the scrubs that hang from the bust.
            yr = np.interp(z, ref['front_z'], ref['front_y']) - 0.006 * bump(((z - ref['bust_z']) / 0.07) ** 2)
            wx = 1.0 - smoothstep(0.10, 0.165, ax)
            wz = smoothstep(1.08, 1.20, z) * (1.0 - smoothstep(ref['bust_z'] + 0.05, ref['bust_z'] + 0.11, z))
            k = 0.85 * wx * wz
            y = np.where(y < yr, yr + (y - yr) * (1.0 - k), y)
            # 3. A straighter waist, narrower hips, a flatter seat.
            torso = 1.0 - smoothstep(0.20, 0.26, ax)
            x = cx + (x - cx) * (1.0 + 0.08 * bump(((z - 1.14) / 0.10) ** 2) * torso)
            x = cx + (x - cx) * (1.0 - 0.06 * bump(((z - 0.93) / 0.12) ** 2) * torso)
            seat = 0.35 * bump(((z - 0.95) / 0.13) ** 2) * torso
            y = np.where(y > 0.035, 0.035 + (y - 0.035) * (1.0 - seat), y)
            # 4. Broader shoulders: the shoulders and the whole arm move out, the chest widens with them.
            shift = (0.030 * smoothstep(0.03, 0.16, ax) * smoothstep(1.12, 1.30, z) * (1.0 - smoothstep(1.47, 1.53, z)))
            x = x + s * shift
            # 5. A thicker neck (and the jaw under the mask a little), around the middle of the neck.
            dist = np.sqrt((x - cx) ** 2 + (y - ref['neck_y']) ** 2)
            f = 1.0 + 0.11 * bump(((z - 1.48) / 0.055) ** 2) * (1.0 - smoothstep(0.055, 0.085, dist))
            x = cx + (x - cx) * f
            y = ref['neck_y'] + (y - ref['neck_y']) * f
            # 6. A stronger brow ridge.
            ridge = bump(((x - cx) / 0.05) ** 2 + ((z - brow_z) / 0.012) ** 2) * smoothstep(-0.04, -0.07, y)
            y = y - 0.0018 * ridge
        if age > 0.0:
            # A rounder belly (only the front moves forward, skin and scrubs together) and a thicker waist.
            belly = bump(((z - 1.08) / 0.15) ** 2) * bump(((x - cx) / 0.16) ** 2) * smoothstep(0.0, -0.06, y)
            y = y - (0.020 if male else 0.014) * age * belly
            torso = 1.0 - smoothstep(0.20, 0.26, np.abs(x - cx))
            x = cx + (x - cx) * (1.0 + 0.05 * age * bump(((z - 1.12) / 0.12) ** 2) * torso)
            if not male:
                # A lower bust.
                for side in (-1.0, 1.0):
                    w = (bump(((x - cx - side * ref['bust_x']) / 0.07) ** 2 + ((z - ref['bust_z']) / 0.08) ** 2)
                         * smoothstep(ref['bust_y'] + 0.035, ref['bust_y'] + 0.015, y))
                    z = z - 0.012 * age * w
        return np.stack([x, y, z], axis=1)

    return warp


def apply_warp(parts, rig, heads, warp):
    """Moves every part, the bones and the bone heads. Returns the largest move per part (mm)."""
    moved = {}
    for part, obj in parts.items():
        n = len(obj.data.vertices)
        co = np.empty(n * 3, dtype=np.float32)
        obj.data.vertices.foreach_get('co', co)
        co = co.reshape(-1, 3).astype(np.float64)
        new = warp(co)
        moved[part] = round(float(np.linalg.norm(new - co, axis=1).max()) * 1000.0, 1)
        obj.data.vertices.foreach_set('co', new.astype(np.float32).ravel())
        obj.data.update()
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for bone in rig.data.edit_bones:
        h, t = warp(np.array([bone.head[:], bone.tail[:]]))
        bone.head, bone.tail = Vector(h), Vector(t)
    bpy.ops.object.mode_set(mode='OBJECT')
    for name in list(heads.keys()):
        heads[name] = Vector(warp(np.array([heads[name][:]]))[0])
    return moved


def shorten_lashes(parts, factor):
    """His eyelashes: every lash vertex toward the nearest point of the eye, so the lashes are shorter."""
    lashes = parts['Lashes'].data
    eyes = np.array([v.co[:] for v in parts['Eyes'].data.vertices])
    for v in lashes.vertices:
        p = np.array(v.co[:])
        root = eyes[np.argmin(((eyes - p) ** 2).sum(axis=1))]
        v.co = Vector(root + (p - root) * factor)
    lashes.update()


def remap_uvs(parts, eye_box, lashes_box):
    """Every part's UVs into its texture: the clothes and the eyes into the atlas, the hair and the eyelashes into the
    cutout texture; the body keeps its own UVs (the skin texture is the download's body texture)."""
    for part, obj in parts.items():
        layer = obj.data.uv_layers[0].data
        uv = np.empty(len(layer) * 2, dtype=np.float32)
        layer.foreach_get('uv', uv)
        uv = uv.reshape(-1, 2).astype(np.float64)
        if part in CLOTHES_TILES or part in ('Eyes', 'Hair', 'Lashes', 'Body'):
            if uv.min() < -0.001 or uv.max() > 1.001:
                raise SystemExit(f'{part}: UVs outside 0..1 ({uv.min():.3f}..{uv.max():.3f}), the atlas would be wrong')
        if part in CLOTHES_TILES:
            x0, y0, w, h, _ = CLOTHES_TILES[part]
            uv = np.stack([(x0 + uv[:, 0] * w) / ATLAS_W, (y0 + uv[:, 1] * h) / ATLAS_H], axis=1)
        elif part == 'Eyes':
            bx0, by0, _, _ = eye_box
            ex, ey, _, _ = EYE_TILE
            uv = np.stack([(ex + uv[:, 0] * SKIN_SIZE - bx0) / ATLAS_W, (ey + uv[:, 1] * SKIN_SIZE - by0) / ATLAS_H], axis=1)
        elif part == 'Hair':
            pad = TILE_PAD / HAIR_SIZE
            uv = np.stack([pad + uv[:, 0] * (1.0 - 2 * pad), 0.25 + pad + uv[:, 1] * (0.75 - 2 * pad)], axis=1)
        elif part == 'Lashes':
            bx0, by0, bx1, by1 = (c / SKIN_SIZE for c in lashes_box)
            pad = TILE_PAD / HAIR_SIZE
            inner = 0.25 - 2 * pad
            uv = np.stack([pad + (uv[:, 0] - bx0) / (bx1 - bx0) * inner, pad + (uv[:, 1] - by0) / (by1 - by0) * inner], axis=1)
        layer.foreach_set('uv', uv.astype(np.float32).ravel())


# ---- Materials, LODs, export -------------------------------------------------------------------------------------------

def wire_specular(tree, bsdf, spec=None, gloss=None, specgloss=None, roughness=0.7):
    """The specular workflow of the download (and of the Unity materials, URP Lit Specular) in a Principled BSDF:
    the specular colour sets the reflectance (F0 = 0.08 x Specular IOR Level), the gloss the roughness (1 - gloss).
    Without maps: a fixed roughness and the default reflectance."""
    bsdf.inputs['Metallic'].default_value = 0.0
    bsdf.inputs['Roughness'].default_value = roughness
    bsdf.inputs['Specular IOR Level'].default_value = 0.5
    if specgloss is None and spec is None:
        return
    node = tree.nodes.new('ShaderNodeTexImage')
    node.image = bpy.data.images.load(specgloss or spec)  # colour data (sRGB), as Unity imports it
    bw = tree.nodes.new('ShaderNodeRGBToBW')
    tree.links.new(node.outputs['Color'], bw.inputs['Color'])
    cap = tree.nodes.new('ShaderNodeMath')  # SPEC_MAX in linear (the original's maps are not capped in their files)
    cap.operation = 'MINIMUM'
    cap.inputs[1].default_value = ((SPEC_MAX + 0.055) / 1.055) ** 2.4
    tree.links.new(bw.outputs['Val'], cap.inputs[0])
    level = tree.nodes.new('ShaderNodeMath')
    level.operation = 'MULTIPLY'
    level.inputs[1].default_value = 12.5
    tree.links.new(cap.outputs['Value'], level.inputs[0])
    tree.links.new(level.outputs['Value'], bsdf.inputs['Specular IOR Level'])
    if specgloss is not None:
        g = node.outputs['Alpha']
    else:
        gnode = tree.nodes.new('ShaderNodeTexImage')
        gnode.image = bpy.data.images.load(gloss)
        gnode.image.colorspace_settings.name = 'Non-Color'
        gbw = tree.nodes.new('ShaderNodeRGBToBW')
        tree.links.new(gnode.outputs['Color'], gbw.inputs['Color'])
        g = gbw.outputs['Val']
    rough = tree.nodes.new('ShaderNodeMath')
    rough.operation = 'SUBTRACT'
    rough.inputs[0].default_value = 1.0
    tree.links.new(g, rough.inputs[1])
    tree.links.new(rough.outputs['Value'], bsdf.inputs['Roughness'])


def blender_materials(out_dir, textures, variant, age):
    """The three materials (for the export names and the screenshots; Unity makes its own)."""
    def textured(name, colour_file, normal_file=None, alpha=False, tint=None, specgloss=None):
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        tree = material.node_tree
        bsdf = tree.nodes.get('Principled BSDF')
        wire_specular(tree, bsdf, specgloss=os.path.join(out_dir, specgloss) if specgloss else None, roughness=0.5)
        image = tree.nodes.new('ShaderNodeTexImage')
        image.image = bpy.data.images.load(os.path.join(out_dir, colour_file))
        colour = image.outputs['Color']
        if tint is not None:
            mix = tree.nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.0
            tree.links.new(colour, mix.inputs[6])
            mix.inputs[7].default_value = (*tint, 1.0)
            colour = mix.outputs[2]
        tree.links.new(colour, bsdf.inputs['Base Color'])
        if alpha:
            tree.links.new(image.outputs['Alpha'], bsdf.inputs['Alpha'])
            if hasattr(material, 'surface_render_method'):
                material.surface_render_method = 'DITHERED'
            material.use_backface_culling = False
        if normal_file:
            n = tree.nodes.new('ShaderNodeTexImage')
            n.image = bpy.data.images.load(os.path.join(out_dir, normal_file))
            n.image.colorspace_settings.name = 'Non-Color'
            nm = tree.nodes.new('ShaderNodeNormalMap')
            tree.links.new(n.outputs['Color'], nm.inputs['Color'])
            tree.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
        return material

    return [textured(f'{FILE}_Clothes', textures['clothes']['albedo'], textures['clothes']['normal'],
                     specgloss=textures['clothes']['specgloss']),
            textured(f'{FILE}_Skin', textures['skin_colours'][variant], textures['skin_normals'][age],
                     specgloss=textures['skin_gloss']),
            textured(f'{FILE}_Hair', textures['hair'], alpha=True, tint=textures['hair_colour'])]


def make_lod(spec, parts, heads, rig, materials, variant, report):
    level = spec['name']
    pieces, info = [], {}
    for part, source in parts.items():
        budget = spec['budgets'][part]
        if budget == 0:
            continue
        obj = lod.copy_part(source, f'{level}_{part}')
        before = ns.triangles(obj)
        if part == 'Body':
            face_before, face_after = lod.reduce_body(obj, budget, spec['budgets']['Face'], heads['Head'])
            info['Face'] = dict(before=face_before, after=face_after)
        elif budget is not None and before > budget:
            ns.decimate(obj, budget)
        inflate = spec['inflate'].get(part)
        if inflate:
            obj.data.update()
            for v in obj.data.vertices:
                v.co += v.normal * inflate
        obj.data.materials.clear()
        for m in materials:
            obj.data.materials.append(m)
        index = MATERIALS.index(PART_MATERIAL.get(part, 'Clothes'))
        for p in obj.data.polygons:
            p.material_index = index
        info[part] = dict(before=before, after=ns.triangles(obj))
        pieces.append(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for p in pieces:
        p.select_set(True)
    main = pieces[0]
    bpy.context.view_layer.objects.active = main
    with bpy.context.temp_override(active_object=main, selected_editable_objects=pieces, selected_objects=pieces):
        bpy.ops.object.join()
    main.name = main.data.name = f'{FILE}_{variant}_{level}'
    # Without hair (LOD1, LOD2) the hair material slot goes: Unity would make an empty submesh for it.
    while len(main.data.materials) > 1 and not any(p.material_index == len(main.data.materials) - 1 for p in main.data.polygons):
        main.data.materials.pop(index=len(main.data.materials) - 1)
    bad = lod.clean_weights(main, heads)
    main.parent = rig
    mod = main.modifiers.new('Armature', 'ARMATURE')
    mod.object = rig
    total = ns.triangles(main)
    used = sorted({MATERIALS[p.material_index] for p in main.data.polygons})
    report[level] = dict(triangles=total, vertices=len(main.data.vertices), materials=used, parts=info,
                         weights_not_normalized=bad)
    log(f'{variant} {level}: {total} triangles, {len(main.data.vertices)} vertices, materials {used}')
    return main


def build_variant(fbx, gender, age, ctx, out_dir, shot_dir, report):
    variant = variant_name(gender, age)
    log(f'==== {variant} ====')
    failures = []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts, heads = lod.build_source(fbx, failures)
    if failures:
        return [f'{variant}: {f}' for f in failures]
    lod.remove_hidden(parts, heads)
    remap_uvs(parts, ctx['eye_box'], ctx['lashes_box'])
    entry = dict(skin=ctx['textures']['skin_colours'][variant], normal=ctx['textures']['skin_normals'][age])
    warp = make_warp(gender, AGE[age], ctx['ref'], ctx['lm']['brow_z'])
    entry['moved_mm'] = apply_warp(parts, rig, heads, warp)
    if gender == 'Male':
        shorten_lashes(parts, 0.62)
    log(f'{variant}: largest move per part (mm) {entry["moved_mm"]}')
    rig.name = rig.data.name = f'{FILE}_{variant}_Rig'
    materials = blender_materials(out_dir, ctx['textures'], variant, age)
    meshes = {}
    for spec in lod.LODS:
        meshes[spec['name']] = make_lod(spec, parts, heads, rig, materials, variant, entry)
        low, high = lod.LOD_TARGETS[spec['name']]
        t = entry[spec['name']]['triangles']
        if not low <= t <= high:
            failures.append(f'{variant} {spec["name"]}: {t} triangles, outside {low} to {high}')
        if entry[spec['name']]['weights_not_normalized']:
            failures.append(f'{variant} {spec["name"]}: {entry[spec["name"]]["weights_not_normalized"]} vertices not fully weighted')
    if len(rig.data.bones) != len(ns.BONES):
        failures.append(f'{variant}: {len(rig.data.bones)} bones, expected {len(ns.BONES)}')
    for obj in list(bpy.data.objects):
        if obj.type == 'MESH' and obj not in meshes.values():
            bpy.data.objects.remove(obj)
    out_fbx = os.path.join(out_dir, f'{FILE}_{variant}.fbx')
    bpy.ops.export_scene.fbx(
        filepath=out_fbx, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=False, use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP',
        use_armature_deform_only=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y')
    lods = list(meshes.values())
    lowest = min(v.co.z for o in lods for v in o.data.vertices)
    highest = max(v.co.z for o in lods for v in o.data.vertices)
    entry['fbx'] = os.path.basename(out_fbx)
    entry['height'] = round(highest - lowest, 3)
    entry['shoulders'] = round((heads['LeftArm'] - heads['RightArm']).length, 3)
    entry['hips'] = round((heads['LeftUpLeg'] - heads['RightUpLeg']).length, 3)
    log(f'{variant}: exported {out_fbx}, height {entry["height"]} m, shoulder joints {entry["shoulders"]} m apart, '
        f'hip joints {entry["hips"]} m')
    if shot_dir:
        variant_screenshots(shot_dir, variant, meshes, heads, full=(variant == 'Female_Young'))
    report['variants'][variant] = entry
    return failures


# ---- Screenshots -------------------------------------------------------------------------------------------------------

def variant_screenshots(shot_dir, variant, meshes, heads, full):
    os.makedirs(shot_dir, exist_ok=True)
    scene, camera = lod.setup_render()
    head = heads['Head']
    face_target = (head.x, head.y, head.z + 0.07)
    levels = list(meshes.keys()) if full else ['LOD0']
    for level in levels:
        for name, obj in meshes.items():
            obj.hide_render = name != level
        stem = os.path.join(shot_dir, f'nurse_{variant.lower()}' + ('' if level == 'LOD0' else f'_{level.lower()}'))
        lod.render(scene, camera, f'{stem}_front.jpg', (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        if level == 'LOD0':
            lod.render(scene, camera, f'{stem}_side.jpg', (5.0, 0.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        lod.render(scene, camera, f'{stem}_face.jpg', (face_target[0] - 0.9, face_target[1] - 3.0, face_target[2] + 0.1),
                   face_target, 0.42, (700, 700))


def load_jpg(path):
    return lod.image_pixels(path)


def grid(paths, columns, out, gap=12):
    images = [load_jpg(p) for p in paths]
    h, w = images[0].shape[:2]
    rows = int(math.ceil(len(images) / columns))
    canvas = np.ones((rows * h + (rows - 1) * gap, columns * w + (columns - 1) * gap, 4), dtype=np.float32)
    for i, image in enumerate(images):
        r, c = divmod(i, columns)
        y0 = (rows - 1 - r) * (h + gap)  # rows from the top (pixel rows count from the bottom)
        canvas[y0:y0 + h, c * (w + gap):c * (w + gap) + w] = image
    save_image(canvas, out, jpeg=True, quality=88)


def compare_with_original(download, out_dir, shot_dir, textures):
    """The download as it is (its own meshes and textures) next to the young woman's LOD0, same light and camera, the
    same material setup for both: base colour, normal map and the specular workflow from each one's own specular and
    gloss maps (as the Unity material). (The comparison of 2026-12-09 rendered the download without any specular
    reflection, an FBX import setting, and LOD0 with it, which made LOD0 look paler than it is.)"""
    bpy.ops.wm.read_factory_settings(use_empty=True)

    def hook(material, diffuse, normal=None, opacity=None, alpha_from_colour=False, tint=None, spec=None, gloss=None,
             specgloss=None):
        material.use_nodes = True
        tree = material.node_tree
        bsdf = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED')
        for link in list(tree.links):
            if link.to_node == bsdf:
                tree.links.remove(link)
        for key in ('Coat Weight', 'Sheen Weight', 'Emission Strength'):
            bsdf.inputs[key].default_value = 0.0
        wire_specular(tree, bsdf, spec=spec, gloss=gloss, specgloss=specgloss, roughness=0.5)
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(diffuse)
        colour = tex.outputs['Color']
        if tint is not None:
            mix = tree.nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.0
            tree.links.new(colour, mix.inputs[6])
            mix.inputs[7].default_value = (*tint, 1.0)
            colour = mix.outputs[2]
        tree.links.new(colour, bsdf.inputs['Base Color'])
        if opacity:
            op = tree.nodes.new('ShaderNodeTexImage')
            op.image = bpy.data.images.load(opacity)
            op.image.colorspace_settings.name = 'Non-Color'
            tree.links.new(op.outputs['Color'], bsdf.inputs['Alpha'])
        elif alpha_from_colour:
            tree.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
        if hasattr(material, 'surface_render_method'):
            material.surface_render_method = 'DITHERED'
        material.use_backface_culling = False
        if normal:
            n = tree.nodes.new('ShaderNodeTexImage')
            n.image = bpy.data.images.load(normal)
            n.image.colorspace_settings.name = 'Non-Color'
            nm = tree.nodes.new('ShaderNodeNormalMap')
            tree.links.new(n.outputs['Color'], nm.inputs['Color'])
            tree.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])

    def bounds(objs):
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
        return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
                Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))

    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(download, ns.FBX_FILE))
    original = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    tex = lambda key, kind: os.path.join(download, ns.TEXTURE_FILE.format(key, kind))
    for material in {s.material for o in original for s in o.material_slots if s.material}:
        key = material.name.split('.')[0]
        if os.path.exists(tex(key, 'diffuse')):
            hook(material, tex(key, 'diffuse'), tex(key, 'normal'),
                 tex(key, 'opacity') if os.path.exists(tex(key, 'opacity')) else None,
                 spec=tex(key, 'specular') if key != 'Hair' else None, gloss=tex(key, 'gloss') if key != 'Hair' else None)
    lo, hi = bounds(original)
    root = bpy.data.objects.new('OriginalRoot', None)
    bpy.context.scene.collection.objects.link(root)
    for o in original:
        if o.parent is None or o.parent.type != 'MESH':
            world = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = world
    size = hi - lo
    if size.z < max(size.x, size.y):
        root.rotation_euler = (math.radians(90.0 if abs(hi.y) > abs(lo.y) else -90.0), 0, 0)
    lo, hi = bounds(original)
    root.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    lo, hi = bounds(original)

    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(out_dir, f'{FILE}_Female_Young.fbx'))
    ours = [o for o in bpy.data.objects if o not in before and o.type == 'MESH' and o.name.endswith('LOD0')]
    for m in {s.material for o in ours for s in o.material_slots if s.material}:
        if m.name.startswith(f'{FILE}_Hair'):
            hook(m, os.path.join(out_dir, textures['hair']), alpha_from_colour=True, tint=textures['hair_colour'])
        elif m.name.startswith(f'{FILE}_Skin'):
            hook(m, os.path.join(out_dir, textures['skin_colours']['Female_Young']),
                 os.path.join(out_dir, textures['skin_normals']['Young']),
                 specgloss=os.path.join(out_dir, textures['skin_gloss']))
        else:
            hook(m, os.path.join(out_dir, textures['clothes']['albedo']), os.path.join(out_dir, textures['clothes']['normal']),
                 specgloss=os.path.join(out_dir, textures['clothes']['specgloss']))
    lo0, hi0 = bounds(ours)

    scene, camera = lod.setup_render()
    scene.render.image_settings.quality = 88
    temp = []
    for label, objs, (blo, bhi) in (('original', original, (lo, hi)), ('lod0', ours, (lo0, hi0))):
        for o in bpy.data.objects:
            if o.type == 'MESH':
                o.hide_render = o not in objs
        cx = (blo.x + bhi.x) / 2
        height = bhi.z - blo.z
        ft = (cx, (blo.y + bhi.y) / 2, blo.z + height * 0.905)
        for view, location, target, ortho, res in (
                ('front', (cx, -5.0, blo.z + height / 2), (cx, 0.0, blo.z + height / 2), height * 1.12, (540, 1000)),
                ('face', (ft[0] - 0.9, ft[1] - 3.0, ft[2] + 0.1), ft, 0.42, (700, 700))):
            path = os.path.join(shot_dir, f'_{label}_{view}.jpg')
            lod.render(scene, camera, path, location, target, ortho, res)
            temp.append(path)
    for view in ('front', 'face'):
        grid([os.path.join(shot_dir, f'_original_{view}.jpg'), os.path.join(shot_dir, f'_lod0_{view}.jpg')], 2,
             os.path.join(shot_dir, f'compare_original_vs_female_young_{view}.jpg'))
    for path in temp:
        os.remove(path)


# ---- Main --------------------------------------------------------------------------------------------------------------

def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only, debug_dir, positional = None, None, []
    i = 0
    while i < len(argv):
        if argv[i] == '--only':
            only = set(argv[i + 1].split(','))
            i += 2
        elif argv[i] == '--debug':
            debug_dir = os.path.abspath(argv[i + 1])
            os.makedirs(debug_dir, exist_ok=True)
            i += 2
        else:
            positional.append(argv[i])
            i += 1
    if len(positional) < 2:
        raise SystemExit('usage: blender --background --factory-startup --python nurse_lod_variants.py -- '
                         '<download dir> <output dir> [<screenshot dir>] [--only A,B] [--debug <dir>]')
    download, out_dir = os.path.abspath(positional[0]), os.path.abspath(positional[1])
    shot_dir = os.path.abspath(positional[2]) if len(positional) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    unknown = (only or set()) - {variant_name(g, a) for g, a in VARIANTS}
    if unknown:
        raise SystemExit(f'unknown looks: {sorted(unknown)}')

    work = tempfile.mkdtemp(prefix='nurse_lod_variants_')
    fbx = os.path.join(work, 'nurse.fbx')
    shutil.copyfile(os.path.join(download, ns.FBX_FILE), fbx)
    os.makedirs(os.path.join(work, 'textures'))
    for f in os.listdir(os.path.join(download, 'textures')):
        shutil.copyfile(os.path.join(download, 'textures', f), os.path.join(work, 'textures', f))

    # Shared: the textures and the measurements, from her (the young woman, the download as it is).
    bpy.ops.wm.read_factory_settings(use_empty=True)
    failures = []
    rig, parts, heads = lod.build_source(fbx, failures)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    report = dict(source='nurse-surgical-rigged (Sketchfab download, author and license to check)',
                  bones=[ns.PREFIX + n for n, _ in ns.BONES], variants={})
    eye_box = uv_box(parts['Eyes'], SKIN_SIZE)
    lashes_box = uv_box(parts['Lashes'], SKIN_SIZE)
    ref = body_reference(parts, heads)  # on the whole body (the skin under the scrubs is removed next)
    lod.remove_hidden(parts, heads)
    clothes = build_clothes_atlas(work, out_dir, eye_box, report)
    hair, hair_colour = build_hair_texture(work, out_dir, lashes_box, report)
    lm, normals, colours, skin_gloss = build_skin_textures(work, out_dir, parts, heads, report, debug_dir, only)
    textures = dict(clothes=clothes, hair=hair, hair_colour=hair_colour, skin_colours=colours, skin_normals=normals,
                    skin_gloss=skin_gloss)
    ctx = dict(eye_box=eye_box, lashes_box=lashes_box, lm=lm, ref=ref, textures=textures)

    for gender, age in VARIANTS:
        if only and variant_name(gender, age) not in only:
            continue
        failures += build_variant(fbx, gender, age, ctx, out_dir, shot_dir, report)

    if shot_dir:
        names = [f'nurse_{variant_name(g, a).lower()}' for g, a in VARIANTS]
        if all(os.path.exists(os.path.join(shot_dir, n + '_front.jpg')) for n in names):
            grid([os.path.join(shot_dir, n + '_front.jpg') for n in names], 6, os.path.join(shot_dir, 'nurse_lineup_front.jpg'))
            grid([os.path.join(shot_dir, n + '_face.jpg') for n in names], 3, os.path.join(shot_dir, 'nurse_lineup_face.jpg'))
            grid([os.path.join(shot_dir, n + '_side.jpg') for n in names], 6, os.path.join(shot_dir, 'nurse_lineup_side.jpg'))
        if not only or 'Female_Young' in only:
            compare_with_original(download, out_dir, shot_dir, textures)
        log(f'screenshots in {shot_dir}')

    report_path = os.path.join(out_dir, f'{FILE}.json')
    if only and os.path.exists(report_path):
        with open(report_path, encoding='utf-8') as f:
            old = json.load(f)
        old.update({k: v for k, v in report.items() if k != 'variants'})
        old.setdefault('variants', {}).update(report['variants'])
        report = old
    with open(report_path, 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2)
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


if __name__ == '__main__':
    main()
