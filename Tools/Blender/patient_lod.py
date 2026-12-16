"""
Makes Patient X with three levels of detail (LOD), from the LOD nurse (nurse_lod_variants.py's output, the man of the
older look). One look, after the case (Assets/Hospital/Data/Case_1A.asset): Mr. X, 51, in for a new right knee, the skin
around it infected, antibiotics through a drip, bed rest. A man in his fifties in hospital pyjamas.

    blender --background --factory-startup --python Tools/Blender/patient_lod.py -- <nurse LOD dir> <output dir> [<screenshot dir>]

<nurse LOD dir>   Assets/_Project/Art/Generated/Characters/NurseLOD (NurseLOD_Male_Older.fbx and its textures; only read)
<output dir>      Assets/_Project/Art/Generated/Characters/PatientLOD
<screenshot dir>  optional: LOD0 front, side, face (front and three quarters), the hands, and the three LODs side by side

Why from the generated nurse and not from the download: the download (nurse-surgical-rigged) is no longer on this
machine; the generated man already has the 25 bones of Liam's characters (his animations play on it), the male body, the
age lines and the three LOD budgets. What changes:

- Off: the cap and the mask (their tiles of the clothes atlas) and the nurse's hair cards (only the remains around the
  ears were left under the cap). Under them the mesh has the bald scalp and the whole face. The hands: the nurse
  pipeline cut most of the fingers' skin away under the gloves, so the gloves stay and become the hands (their tile in
  the colour of his forearms, almost flat, not shiny), and the bits of hand skin under them go.
- Hair: short hair, brown going grey, painted into the skin texture from the 3D position of every texel (a position map
  of LOD0's head): the hairline a little high at the temples, over the ears, down to the nape, a little thinner on the
  crown. Painted, not modelled: it costs no triangles and is the same on every LOD.
- A day's stubble on the jaw, chin, cheeks and upper lip (the lips stay clean), also in the skin texture.
- Clothes: the scrubs become pale blue hospital pyjamas (the tiles of the top and the trousers recoloured, the fabric's
  shading kept), the shoes grey hospital socks. Only the patient's own copy of the atlas changes.
- Liam's 14 face shapes on LOD0 (nurse_face.py), so his FaceController moves the eyes, brows and mouth.

Output: PatientLOD.fbx (rig PatientLOD_Rig, meshes PatientLOD_LOD0, _LOD1, _LOD2; materials PatientLOD_Clothes,
PatientLOD_Skin, PatientLOD_Lashes (LOD0 only, alpha clipped)), PatientLOD_Clothes_Albedo.jpg (4096 x 2048),
PatientLOD_Skin.jpg (2048), copies of the nurse's normal and specular-gloss maps, and PatientLOD.json (triangles per LOD,
what was removed, the landmarks, the face shapes). Exit code 1 and FAILED lines when a check fails.
"""
import bmesh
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
import nurse_face  # noqa: E402  (Liam's face shapes)
import nurse_lod_variants as nlv  # noqa: E402  (images, position map)
import nurse_surgical_lod as lod  # noqa: E402  (render helpers)

SOURCE = 'NurseLOD_Male_Older'
FILE = 'PatientLOD'
SKIN_SIZE = 2048
ATLAS_W, ATLAS_H = 4096, 2048
TILES = {  # the nurse's clothes atlas (x0, y0, width, height) in pixels, y from the bottom (nurse_lod_variants.py)
    'Top': (0, 0, 1024, 1024), 'Bottom': (1024, 0, 1024, 1024), 'Shoes': (2048, 0, 1024, 1024),
    'Mask': (3072, 0, 1024, 1024), 'Gloves': (0, 1024, 1024, 1024), 'Hat': (1024, 1024, 512, 512),
    'Eyes': (1536, 1024, 512, 1024),
}
REMOVED_TILES = ('Hat', 'Mask')
HAND_BONES = ('mixamorig:LeftHand', 'mixamorig:RightHand')
PYJAMA_SRGB = (176, 202, 226)   # pale hospital blue
SOCKS_SRGB = (196, 200, 206)    # pale grey hospital socks
HAIR_DARK_SRGB = (98, 86, 76)   # brown
HAIR_GREY_SRGB = (172, 168, 162)
GREY_SHARE = 0.36               # salt and pepper at 51: more brown than grey
STUBBLE_SRGB = (70, 64, 60)
SCLERA_FIX = 0.7               # how far the pink edge of the eyeballs goes towards white
HAND_SHADE = 0.93              # the gloves catch more light than the forearm: their colour a little darker
SEAM_STRETCH = 4.0              # a triangle with an edge this many times denser in texels than the head's median spans
                                # a UV seam (the faces that close the lips) and is skipped in the position map


def log(message):
    print(f'[patient_lod] {message}', flush=True)


def srgb(colour):
    """0..255 to the 0..1 values of an 8-bit image as Blender reads and writes its pixels (sRGB encoded, not linear)."""
    return np.array(colour, dtype=np.float32) / 255.0


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def interp_angle(theta, table):
    """Piecewise linear over |theta| in degrees (the head is symmetric)."""
    a = np.abs(np.degrees(theta))
    keys = np.array([k for k, _ in table], dtype=np.float64)
    values = np.array([v for _, v in table], dtype=np.float64)
    return np.interp(a, keys, values)


# ---- Mesh ----------------------------------------------------------------------------------------------------------

def tile_of(u, v):
    x, y = u * ATLAS_W, v * ATLAS_H
    for name, (x0, y0, w, h) in TILES.items():
        if x0 <= x < x0 + w and y0 <= y < y0 + h:
            return name
    return None


def eye_centres(obj):
    """The two eye centres: the Clothes faces in the eye tile, split by side."""
    mesh = obj.data
    clothes = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    uv = mesh.uv_layers.active.data
    points = {1: [], -1: []}
    ids = set()
    head_x = HEAD.x
    for p in mesh.polygons:
        if p.material_index != clothes:
            continue
        u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
        v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
        if tile_of(u, v) != 'Eyes':
            continue
        points[1 if p.center.x > head_x else -1].append(p.center.copy())
        ids.update(p.vertices)
    if not points[1] or not points[-1]:
        raise SystemExit(f'{obj.name}: the eyes were not found')
    return {s: sum(c, Vector()) / len(c) for s, c in points.items()}, sorted(ids)


def strip(obj, eyes, report):
    """Removes the cap, the mask, the hair cards (the eyelashes stay) and the skin of the hands: the nurse pipeline cut
    away most of the fingers under the gloves, so the gloves stay as the hands (recoloured to skin, see
    recolour_clothes). Returns the faces removed per part."""
    mesh = obj.data
    names = [m.name for m in mesh.materials]
    clothes = names.index(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    skin = names.index(f'{SOURCE_MATERIAL_PREFIX}Skin')
    hair = names.index(f'{SOURCE_MATERIAL_PREFIX}Hair') if f'{SOURCE_MATERIAL_PREFIX}Hair' in names else -1
    hand_groups = {g.index for g in obj.vertex_groups if g.name in HAND_BONES}
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uvl = bm.loops.layers.uv.active
    deform = bm.verts.layers.deform.active
    kill, counts = [], {n: 0 for n in REMOVED_TILES + ('Hair', 'HandSkin')}
    for f in bm.faces:
        if f.material_index == skin:
            weight = sum(w for v in f.verts for g, w in v[deform].items() if g in hand_groups) / len(f.verts)
            if weight > 0.5:
                kill.append(f)
                counts['HandSkin'] += 1
        elif f.material_index == clothes:
            u = sum(l[uvl].uv[0] for l in f.loops) / len(f.loops)
            v = sum(l[uvl].uv[1] for l in f.loops) / len(f.loops)
            tile = tile_of(u, v)
            if tile in REMOVED_TILES:
                kill.append(f)
                counts[tile] += 1
        elif f.material_index == hair:
            centre = f.calc_center_median()
            if min((centre - e).length for e in eyes.values()) > 0.03:  # not an eyelash
                kill.append(f)
                counts['Hair'] += 1
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    report[obj.name] = counts
    log(f'{obj.name}: removed ' + ', '.join(f'{k} {v}' for k, v in counts.items()) + f' faces, {len(mesh.polygons)} left')
    return counts


def hide_glove_cuffs(obj, bones, report):
    """The gloves are his hands: their cuffs (the vertices that follow the forearm more than the hand) go just under the
    forearm's skin, so the hand comes out of the wrist without a rim."""
    mesh = obj.data
    clothes = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    skin = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Skin')
    uv = mesh.uv_layers.active.data
    glove_verts, skin_verts = set(), set()
    for p in mesh.polygons:
        if p.material_index == skin:
            skin_verts.update(p.vertices)
        elif p.material_index == clothes:
            u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
            v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
            if tile_of(u, v) == 'Gloves':
                glove_verts.update(p.vertices)
    moved = 0
    for side in ('Left', 'Right'):
        a = bones[f'mixamorig:{side}ForeArm'].head_local
        b = bones[f'mixamorig:{side}Hand'].head_local
        axis, length = (b - a).normalized(), (b - a).length
        group = obj.vertex_groups.get(f'mixamorig:{side}Hand')
        if group is None:
            continue

        def along(co):
            t = (co - a).dot(axis)
            return t, (co - a - axis * t)

        ring = []
        for i in skin_verts:
            t, r = along(mesh.vertices[i].co)
            if 0.3 * length < t < 1.05 * length and r.length < 0.08:
                ring.append((t, r.length))
        if not ring:
            continue
        ring = np.array(ring)
        for i in glove_verts:
            vert = mesh.vertices[i]
            t, r = along(vert.co)
            if not (0.3 * length < t < 1.3 * length) or r.length > 0.1:
                continue
            weight = next((g.weight for g in vert.groups if g.group == group.index), 0.0)
            if weight >= GLOVE_CUFF_WEIGHT:  # (more hand: it swings out through the skin when the wrist bends)
                continue
            near = ring[np.abs(ring[:, 0] - t) < 0.012]
            skin_r = float(np.median(near[:, 1])) if len(near) else float(ring[np.argmin(np.abs(ring[:, 0] - t)), 1])
            target = skin_r - 0.0015
            if r.length > target > 0.0:
                vert.co = a + axis * t + r.normalized() * target
                moved += 1
    mesh.update()
    report[obj.name] = moved
    log(f'{obj.name}: {moved} vertices of the glove cuffs moved under the forearms\' skin')


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


# ---- Skin texture: hair and stubble --------------------------------------------------------------------------------

def head_landmarks(lod0, eyes, eye_ids, skin):
    face = nurse_face.landmarks(lod0, HEAD, eye_ids, skin)
    co = np.array([v.co[:] for v in lod0.data.vertices])
    cx = HEAD.x
    above = co[co[:, 2] > HEAD.z + 0.02]
    top_z = float(above[:, 2].max())
    eye_z = float((eyes[1].z + eyes[-1].z) / 2)
    front_y = float(face['nose'].y)
    back_y = float(above[np.abs(above[:, 0] - cx) < 0.03][:, 1].max())
    axis_y = (float((eyes[1].y + eyes[-1].y) / 2) + back_y) / 2  # the head's vertical axis, between the eyes and the back
    # The ears: the widest skin at eye height and below.
    band = co[(co[:, 2] > eye_z - 0.06) & (co[:, 2] < eye_z + 0.03) & (co[:, 1] > front_y + 0.04)]
    ear = {}
    for s in (1, -1):
        side = band[(band[:, 0] - cx) * s > 0]
        wide = side[np.abs(side[:, 0] - cx) > np.abs(side[:, 0] - cx).max() - 0.012]
        ear[s] = dict(x=float(np.abs(wide[:, 0] - cx).mean()), y=float(wide[:, 1].mean()),
                      z0=float(wide[:, 2].min()), z1=float(wide[:, 2].max()))
    chin = co[(np.abs(co[:, 0] - cx) < 0.015) & (co[:, 1] < front_y + 0.05) & (co[:, 2] > HEAD.z - 0.08) & (co[:, 2] < face['mouth'].z)]
    chin_z = float(chin[:, 2].min()) if len(chin) else float(face['mouth'].z - 0.045)
    lm = dict(cx=cx, top_z=top_z, eye_z=eye_z, brow_z=eye_z + 0.03, front_y=front_y, back_y=back_y, axis_y=axis_y,
              nose_z=float(face['nose'].z), mouth_z=float(face['mouth'].z), mouth_y=float(face['mouth'].y),
              mouth_half=float(face['mouth_half_width']), chin_z=chin_z, lips=face['lips'],
              ear_x=(ear[1]['x'] + ear[-1]['x']) / 2, ear_y=(ear[1]['y'] + ear[-1]['y']) / 2,
              ear_z0=(ear[1]['z0'] + ear[-1]['z0']) / 2, ear_z1=(ear[1]['z1'] + ear[-1]['z1']) / 2)
    log('landmarks: ' + ', '.join(f'{k} {v:.4f}' if isinstance(v, float) else f'{k} {v}' for k, v in lm.items()))
    return lm


def noise(shape, seed, blur=1):
    rng = np.random.default_rng(seed)
    n = rng.random(shape).astype(np.float32)
    return nlv.box_blur(n, blur) if blur else n


def noise_3d(pos, cell, seed):
    """Value noise (0..1) on the 3D position of every texel, smooth between lattice points `cell` meters apart. In 3D
    and not in the texture, so the two halves of the head (two UV islands of a different size) look the same."""
    valid = np.isfinite(pos[:, :, 0])
    p = np.where(valid[..., None], pos, 0.0).astype(np.float64) / cell
    base = np.floor(p).astype(np.int64)
    f = p - base
    f = f * f * (3.0 - 2.0 * f)

    def lattice(ix, iy, iz):
        h = (ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791) ^ (seed * 2654435761)
        h = (h ^ (h >> 13)) * 1274126177
        return ((h ^ (h >> 16)) & 0xFFFF).astype(np.float64) / 65535.0

    out = np.zeros(valid.shape)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                wx = f[..., 0] if dx else 1.0 - f[..., 0]
                wy = f[..., 1] if dy else 1.0 - f[..., 1]
                wz = f[..., 2] if dz else 1.0 - f[..., 2]
                out += wx * wy * wz * lattice(base[..., 0] + dx, base[..., 1] + dy, base[..., 2] + dz)
    return out.astype(np.float32)


def position_map(obj, size, keep):
    """The 3D position of every texel of the skin texture covered by a Skin triangle of the object that keep() accepts
    (by its centre); NaN elsewhere. As nurse_lod_variants.position_map, but a triangle with an edge far longer in the
    texture than on the mesh (SEAM_STRETCH times the median) is skipped: such a triangle spans a UV seam (the faces that
    close the lips) and would write the mouth's position over other parts of the texture."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    skin = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Skin')
    co = np.array([v.co[:] for v in mesh.vertices], dtype=np.float64)
    uv_data = mesh.uv_layers.active.data
    pos = np.full((size, size, 3), np.nan, dtype=np.float32)
    tris = []
    for tri in mesh.loop_triangles:
        if tri.material_index != skin:
            continue
        v = co[list(tri.vertices)]
        if not keep(v.mean(axis=0)[None, :])[0]:
            continue
        p = np.array([uv_data[i].uv[:] for i in tri.loops], dtype=np.float64) * size - 0.5
        # Texels per meter along the most stretched edge.
        ratio = max(np.linalg.norm(p[a] - p[b]) / max(np.linalg.norm(v[a] - v[b]), 1e-5) for a, b in ((0, 1), (1, 2), (2, 0)))
        tris.append((v, p, ratio))
    limit = SEAM_STRETCH * float(np.median([r for _, _, r in tris]))
    used = skipped = 0
    for v, p, ratio in tris:
        if ratio > limit:
            skipped += 1
            continue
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
            pos[ys[inside], xs[inside]] = l0[inside, None] * v[0] + l1[inside, None] * v[1] + l2[inside, None] * v[2]
            used += 1
    log(f'position map: {used} triangles, {skipped} skipped (across a seam), {int(np.isfinite(pos[:, :, 0]).sum())} texels')
    return pos


def paint_skin(skin, pos, lm):
    """Short brown-grey hair over the scalp and a day's stubble on the lower face, by the 3D position of every texel."""
    rgb = skin[:, :, :3].copy()
    valid = np.isfinite(pos[:, :, 0])
    x = np.nan_to_num(pos[:, :, 0] - lm['cx'], nan=0.0)
    y = np.nan_to_num(pos[:, :, 1], nan=0.0)
    z = np.nan_to_num(pos[:, :, 2], nan=-9.0)
    theta = np.arctan2(x, -(y - lm['axis_y']))  # 0: the face, +-pi: the back of the head
    h, w = valid.shape

    # Hairline (the lowest z of the hair) around the head, in degrees from the front, measured in the height H from
    # the eyes to the top of the head (11 cm on this head): the front a little more than half way up (a high forehead
    # at 51), higher at the temples, down to the top of the ears at the side and to the nape at the back.
    eye = lm['eye_z']
    H = lm['top_z'] - eye
    hairline = interp_angle(theta, [(0, eye + 0.60 * H), (20, eye + 0.64 * H), (34, eye + 0.62 * H), (50, eye + 0.40 * H),
                                    (64, eye + 0.12 * H), (76, lm['ear_z1'] + 0.004), (102, lm['ear_z1'] + 0.004),
                                    (125, eye - 0.40 * H), (150, eye - 0.66 * H), (180, eye - 0.70 * H)])
    hair = smoothstep(hairline - 0.003, hairline + 0.005, z)
    # Not on the ears: the skin that sticks out at the side, around the ear's height.
    ear = smoothstep(lm['ear_x'] - 0.016, lm['ear_x'] - 0.010, np.abs(x)) * \
        smoothstep(lm['ear_z0'] - 0.008, lm['ear_z0'] - 0.002, z) * smoothstep(lm['ear_z1'] + 0.008, lm['ear_z1'] + 0.002, z) * \
        smoothstep(0.040, 0.030, np.abs(y - lm['ear_y']))
    hair = hair * (1.0 - ear)
    # Short sideburns in front of the ear, down to the middle of the ear.
    sideburn = smoothstep(lm['ear_x'] - 0.026, lm['ear_x'] - 0.018, np.abs(x)) * \
        smoothstep(lm['ear_y'] - 0.036, lm['ear_y'] - 0.028, y) * smoothstep(lm['ear_y'] - 0.008, lm['ear_y'] - 0.016, y) * \
        smoothstep((lm['ear_z0'] + lm['ear_z1']) / 2 - 0.004, (lm['ear_z0'] + lm['ear_z1']) / 2 + 0.004, z)
    hair = np.maximum(hair, sideburn * 0.9)
    # A little thinner on the crown (behind the top).
    crown = np.exp(-((x / 0.04) ** 2 + ((y - (lm['axis_y'] + 0.03)) / 0.045) ** 2)) * smoothstep(lm['top_z'] - 0.04, lm['top_z'], z)
    density = (0.95 - 0.30 * crown) * (0.85 + 0.15 * noise_3d(pos, 0.003, 3))
    hair = np.clip(hair * density, 0.0, 1.0) * valid

    # Salt and pepper: a soft mix of the two colours (blurred noise), with a fine strand texture on top.
    grey = smoothstep(GREY_SHARE + 0.3, GREY_SHARE - 0.3, 0.7 * noise_3d(pos, 0.0011, 7) + 0.3 * noise_3d(pos, 0.006, 8))
    strand = 0.6 * noise_3d(pos, 0.0012, 11) + 0.4 * noise((h, w), 11, 0)
    base = srgb(HAIR_DARK_SRGB) * (1.0 - grey[..., None]) + srgb(HAIR_GREY_SRGB) * grey[..., None]
    hair_colour = base * (0.88 + 0.24 * strand[..., None])
    rgb = rgb * (1.0 - hair[..., None]) + hair_colour * hair[..., None]

    # Stubble: the upper lip under the nose, the chin and the jaw up to the cheeks, into the sideburns; not on the lips.
    upper = interp_angle(theta, [(0, lm['nose_z'] - 0.012), (16, lm['nose_z'] - 0.014), (32, lm['mouth_z'] + 0.010),
                                 (55, lm['mouth_z'] + 0.016), (75, lm['ear_z0'] + 0.004), (90, (lm['ear_z0'] + lm['ear_z1']) / 2)])
    lower = interp_angle(theta, [(0, lm['chin_z'] - 0.022), (35, lm['chin_z'] - 0.012), (60, lm['chin_z'] + 0.012),
                                 (85, lm['ear_z0'] - 0.030)])
    front = smoothstep(98.0, 84.0, np.abs(np.degrees(theta)))
    beard = smoothstep(upper + 0.004, upper - 0.004, z) * smoothstep(lower - 0.010, lower + 0.008, z) * front
    # The lips: an ellipse around the mouth, soft at its edge.
    ellipse = (x / (lm['mouth_half'] + 0.003)) ** 2 + ((z - lm['mouth_z']) / 0.0075) ** 2
    lips = smoothstep(1.35, 0.9, ellipse) * (y < lm['mouth_y'] + 0.025)
    beard = beard * (1.0 - lips) * valid
    rgb *= (1.0 - 0.07 * beard)[..., None]  # the shadow of the stubble
    dots = smoothstep(0.58, 0.68, noise_3d(pos, 0.0007, 19))
    stubble = beard * dots * 0.5
    rgb = rgb * (1.0 - stubble[..., None]) + srgb(STUBBLE_SRGB) * stubble[..., None]

    out = skin.copy()
    out[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return out, dict(hair_texels=int((hair > 0.5).sum()), stubble_texels=int((beard > 0.5).sum()))


def forearm_colour(obj, skin, elbow_x, wrist_x):
    """The colour of the forearms' skin texture (the hands are the recoloured gloves and must match): the median of all
    texels whose 3D position lies on the outer two thirds of a forearm (from the elbow to the wrist, both arms)."""
    lo, hi = sorted((abs(elbow_x) + 0.33 * (abs(wrist_x) - abs(elbow_x)), abs(wrist_x) - 0.02))

    def keep(centres):
        return (np.abs(centres[:, 0] - HEAD.x) > lo) & (np.abs(centres[:, 0] - HEAD.x) < hi)

    pos = position_map(obj, skin.shape[0], keep)
    texels = skin[np.isfinite(pos[:, :, 0])][:, :3]
    if len(texels) < 1000:
        raise SystemExit(f'too little forearm skin for the colour of the hands ({len(texels)} texels)')
    colour = np.median(texels, axis=0)
    log(f'hands: forearm skin colour (sRGB) {np.round(colour * 255).astype(int).tolist()} from {len(texels)} texels')
    return colour

def recolour_clothes(atlas, hand_colour):
    """The top and the trousers to pale blue pyjamas, the shoes to plain grey socks, the gloves to the colour of the
    skin (they are the hands now); the fabric's shading kept, the socks and the hands almost flat."""
    out = atlas.copy()
    jobs = (('Top', srgb(PYJAMA_SRGB), (0.55, 1.35)), ('Bottom', srgb(PYJAMA_SRGB), (0.55, 1.35)),
            ('Shoes', srgb(SOCKS_SRGB), (0.9, 1.06)), ('Gloves', hand_colour * HAND_SHADE, (0.86, 1.08)))
    for tile, colour, (low, high) in jobs:
        x0, y0, w, h = TILES[tile]
        block = out[y0:y0 + h, x0:x0 + w, :3]
        lum = block @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
        used = lum > 0.002
        reference = float(np.median(lum[used])) if used.any() else 0.2
        detail = np.clip(lum / max(reference, 1e-4), low, high)
        out[y0:y0 + h, x0:x0 + w, :3] = np.clip(np.asarray(colour, dtype=np.float32)[None, None, :] * detail[..., None], 0.0, 1.0)
        log(f'clothes: {tile} recoloured (shading kept between {low} and {high} of the fabric, reference {reference:.3f})')
    # The eyeballs: the nurse's sclera turns deep pink at the edge, which reads as purple eyeliner in the corners of
    # the eyes. The pink texels (red well above green, blue about green; not the tan eyelids, where blue is well below green) go towards a
    # slightly warm white, their brightness kept.
    x0, y0, w, h = TILES['Eyes']
    block = out[y0:y0 + h, x0:x0 + w, :3]
    r, g, b = block[..., 0], block[..., 1], block[..., 2]
    pink = smoothstep(0.06, 0.14, r - g) * smoothstep(-0.07, -0.03, b - g)
    lum = block @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    white = np.clip((lum * 1.25)[..., None] * np.array([1.03, 1.0, 0.98], dtype=np.float32), 0.0, 0.92)
    out[y0:y0 + h, x0:x0 + w, :3] = block * (1.0 - SCLERA_FIX * pink[..., None]) + white * SCLERA_FIX * pink[..., None]
    log(f'eyes: {int((pink > 0.5).sum())} pink texels of the sclera lightened')
    return out


def skin_like_gloves(specgloss):
    """The gloves' tile of the specular-gloss map (half the atlas size) as skin: latex shines, skin does not."""
    out = specgloss.copy()
    x0, y0, w, h = (c // 2 for c in TILES['Gloves'])
    out[y0:y0 + h, x0:x0 + w, :3] = srgb((48, 48, 48))
    out[y0:y0 + h, x0:x0 + w, 3] = 0.32
    return out


# ---- The bandaged right leg (the infected knee replacement) --------------------------------------------------------

BANDAGE_NAME = 'Bandage (infected knee)'
BANDAGE_TILE = 'Mask'          # the mask is gone: its tile of the clothes atlas holds the bandage
BANDAGE_SIDES = 12
CUT_ABOVE_KNEE = 0.13          # the right trouser leg is rolled up to this far above the knee
CUFF_HEIGHT = 0.045            # the rolled-up hem
GLOVE_CUFF_WEIGHT = 0.25       # glove vertices with less hand weight than this go under the forearm's skin


def leg_axis(bones):
    """The right leg's bone line (hip, knee, ankle) and a function giving its centre at a height."""
    hip = bones['mixamorig:RightUpLeg'].head_local.copy()
    knee = bones['mixamorig:RightLeg'].head_local.copy()
    ankle = bones['mixamorig:RightFoot'].head_local.copy()

    def centre(z):
        if z >= knee.z:
            t = (z - knee.z) / max(hip.z - knee.z, 1e-4)
            return knee.lerp(hip, min(t, 1.0))
        t = (knee.z - z) / max(knee.z - ankle.z, 1e-4)
        return knee.lerp(ankle, min(t, 1.0))
    return hip, knee, ankle, centre


def face_tile(f, uvl):
    u = sum(l[uvl].uv[0] for l in f.loops) / len(f.loops)
    v = sum(l[uvl].uv[1] for l in f.loops) / len(f.loops)
    return tile_of(u, v), (u, v)


def body_middle(bones):
    return (bones['mixamorig:RightUpLeg'].head_local.x + bones['mixamorig:LeftUpLeg'].head_local.x) / 2


def roll_up_trouser(obj, bones, report):
    """Removes the right trouser leg below the cut (all faces of the trousers' tile on the right side below it).
    Returns the trouser's radius just above the cut and the mean UV of the removed faces (for the hem's colour)."""
    hip, knee, ankle, centre = leg_axis(bones)
    cut_z = knee.z + CUT_ABOVE_KNEE
    mid = body_middle(bones)
    side = 1.0 if hip.x > mid else -1.0
    mesh = obj.data
    clothes = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uvl = bm.loops.layers.uv.active
    kill, uvs, near = [], [], []
    for f in bm.faces:
        if f.material_index != clothes:
            continue
        tile, uv = face_tile(f, uvl)
        if tile != 'Bottom':
            continue
        c = f.calc_center_median()
        if (c.x - mid) * side <= 0:  # the left leg
            continue
        if c.z < cut_z:
            kill.append(f)
            uvs.append((c.z, uv))
        elif c.z < cut_z + 0.03:
            for v in f.verts:
                a = centre(v.co.z)
                near.append(math.hypot(v.co.x - a.x, v.co.y - a.y))
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # On the lower LODs a big face above the cut still reaches below the hem: its low corners go up into the hem.
    lifted = 0
    for f in bm.faces:
        if f.material_index != clothes or face_tile(f, uvl)[0] != 'Bottom' or (f.calc_center_median().x - mid) * side <= 0:
            continue
        for v in f.verts:
            if v.co.z < cut_z - 0.02:
                v.co.z = cut_z - 0.02
                lifted += 1
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    radius = float(np.percentile(near, 85)) if near else 0.085
    # The hem's colour: the UV of the removed face nearest the cut (a texel of real fabric).
    hem_uv = max(uvs)[1] if uvs else (0.375, 0.25)
    report[obj.name] = dict(trouser_faces=len(kill), trouser_radius=round(radius, 4))
    log(f'{obj.name}: right trouser leg rolled up {CUT_ABOVE_KNEE * 100:.0f} cm above the knee ({len(kill)} faces off, '
        f'radius at the cut {radius * 100:.1f} cm, {lifted} corners lifted into the hem)')
    return radius, hem_uv


def sock_top(obj, bones):
    """The top of the right sock (the shoes' tile): its height and its opening's radius."""
    hip, knee, ankle, centre = leg_axis(bones)
    mesh = obj.data
    clothes = mesh.materials.find(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    uv = mesh.uv_layers.active.data
    mid = body_middle(bones)
    side = 1.0 if hip.x > mid else -1.0
    verts = set()
    for p in mesh.polygons:
        if p.material_index != clothes or (p.center.x - mid) * side <= 0:
            continue
        u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
        v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
        if tile_of(u, v) == 'Shoes':
            verts.update(p.vertices)
    co = np.array([mesh.vertices[i].co[:] for i in verts])
    top = float(co[:, 2].max())
    ring = co[co[:, 2] > top - 0.015]
    a = centre(top)
    radius = float(np.median(np.hypot(ring[:, 0] - a.x, ring[:, 1] - a.y)))
    return top, radius


def build_bandage(rig, bones, trouser_radius, hem_uv, sock_z, sock_radius):
    """A skinned bandaged leg from inside the rolled-up trouser leg down into the sock, the rolled-up hem around its top
    and a ring closing the trouser leg under the hem. UVs in the bandage tile (the hem: a small patch of the trousers)."""
    hip, knee, ankle, centre = leg_axis(bones)
    cut_z = knee.z + CUT_ABOVE_KNEE
    top_z, bottom_z = cut_z + 0.03, sock_z - 0.02
    # The bandage's outer radius along the leg: a man's thigh, knee and calf with a few layers of crepe bandage.
    profile = [(top_z, 0.066), (knee.z + 0.06, 0.062), (knee.z, 0.058), (knee.z - 0.11, 0.057),
               (ankle.z + 0.10, 0.042), (bottom_z, min(0.040, sock_radius * 0.92))]

    def radius(z):
        zs = [p[0] for p in profile][::-1]
        rs = [p[1] for p in profile][::-1]
        return float(np.interp(z, zs, rs))

    rows = 14
    x0, y0, w, h = TILES[BANDAGE_TILE]
    verts, faces, uvs = [], [], []
    for r in range(rows + 1):
        z = top_z + (bottom_z - top_z) * r / rows
        c = centre(z)
        for s in range(BANDAGE_SIDES + 1):  # (the last column again for the UV seam)
            a = 2 * math.pi * s / BANDAGE_SIDES
            verts.append((c.x + radius(z) * math.cos(a), c.y + radius(z) * math.sin(a), z))
            uvs.append(((x0 + w * s / BANDAGE_SIDES) / ATLAS_W, (y0 + h * (1.0 - r / rows)) / ATLAS_H))
    cols = BANDAGE_SIDES + 1
    loops_uv = []
    for r in range(rows):
        for s in range(BANDAGE_SIDES):
            a, b, c2, d = r * cols + s, r * cols + s + 1, (r + 1) * cols + s + 1, (r + 1) * cols + s
            faces.append((a, d, c2, b))  # outward
            loops_uv.append([uvs[i] for i in (a, d, c2, b)])

    # The rolled-up hem: a band just wider than the trouser leg, and a ring from its lower edge in to the bandage.
    hem_outer = trouser_radius * 1.03
    hem = [(cut_z + 0.006, hem_outer), (cut_z - CUFF_HEIGHT, hem_outer), (cut_z - CUFF_HEIGHT, radius(cut_z - CUFF_HEIGHT) + 0.002)]
    hem_start = len(verts)
    for z, rad in hem:
        c = centre(z)
        for s in range(BANDAGE_SIDES):
            a = 2 * math.pi * s / BANDAGE_SIDES
            verts.append((c.x + rad * math.cos(a), c.y + rad * math.sin(a), z))
    patch = [(hem_uv[0] + du / ATLAS_W, hem_uv[1] + dv / ATLAS_H) for du, dv in ((0, 0), (6, 0), (6, 6), (0, 6))]
    for ring in range(len(hem) - 1):
        for s in range(BANDAGE_SIDES):
            n = (s + 1) % BANDAGE_SIDES
            a, b = hem_start + ring * BANDAGE_SIDES + s, hem_start + ring * BANDAGE_SIDES + n
            c2, d = hem_start + (ring + 1) * BANDAGE_SIDES + n, hem_start + (ring + 1) * BANDAGE_SIDES + s
            faces.append((a, d, c2, b))
            loops_uv.append(patch)

    mesh = bpy.data.meshes.new(BANDAGE_NAME)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    # (The winding above already faces out: down the leg x around it counter-clockwise from above; the hem's lower ring
    # faces down.)
    for index, poly in enumerate(mesh.polygons):  # round; only the hem's lower ring keeps its edge
        poly.use_smooth = index < (rows + 1) * BANDAGE_SIDES
    layer = mesh.uv_layers.new(name='UVChannel_1')
    for poly, quad in zip(mesh.polygons, loops_uv):
        for li, uv in zip(poly.loop_indices, quad):
            layer.data[li].uv = uv
    material = bpy.data.materials.get(f'{SOURCE_MATERIAL_PREFIX}Clothes')
    mesh.materials.append(material)
    obj = bpy.data.objects.new(BANDAGE_NAME, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = rig
    modifier = obj.modifiers.new('Armature', 'ARMATURE')
    modifier.object = rig
    up = obj.vertex_groups.new(name='mixamorig:RightUpLeg')
    leg = obj.vertex_groups.new(name='mixamorig:RightLeg')
    for v in mesh.vertices:
        w_leg = float(smoothstep(knee.z + 0.04, knee.z - 0.04, v.co.z))
        if w_leg < 1.0:
            up.add([v.index], 1.0 - w_leg, 'REPLACE')
        if w_leg > 0.0:
            leg.add([v.index], w_leg, 'REPLACE')
    log(f'bandage: {len(mesh.polygons) * 2} triangles from {top_z:.3f} to {bottom_z:.3f} m (knee at {knee.z:.3f}), '
        f'radius {radius(knee.z) * 100:.1f} cm at the knee, hem {hem_outer * 100:.1f} cm')
    return obj, dict(top=top_z, bottom=bottom_z, knee=knee.z, rows=rows)


def paint_bandage(atlas, normal, specgloss, geometry):
    """The bandage tile: off-white crepe bandage wound in overlapping turns, a little shading at each turn's edge and a
    small stain of wound fluid with some blood on the front of the knee (the infection). Flat normals, matte."""
    x0, y0, w, h = TILES[BANDAGE_TILE]
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = xs / w, ys / h                    # u around the leg, v from the bottom (ankle) to the top (thigh)
    turn = 0.11                               # one turn of the bandage, as a fraction of the tile's height
    phase = ((v + 0.06 * u) / turn) % 1.0     # the turns climb a little around the leg
    edge = smoothstep(0.0, 0.08, phase) * 0.12 + 0.88
    weave = 0.96 + 0.04 * np.sin(xs * 1.7) * np.sin(ys * 1.3)
    rng = np.random.default_rng(23)
    grain = 0.97 + 0.03 * rng.random((h, w)).astype(np.float32)
    shade = (edge * weave * grain)[..., None]
    colour = srgb((236, 233, 222))[None, None, :] * shade
    # The stain: on the front of the leg (-Y, u = 0.75 on the tube) at the knee.
    span = geometry['top'] - geometry['bottom']
    kv = (geometry['knee'] - geometry['bottom']) / span
    angle = np.arctan2(v - kv - 0.01, u - 0.75)
    wobble = 1.0 + 0.10 * np.sin(3 * angle + 0.7) + 0.05 * np.sin(5 * angle + 2.1)  # not a perfect circle
    d = (((u - 0.75) / 0.075) ** 2 + ((v - kv - 0.01) / 0.07) ** 2) / wobble ** 2
    rim = smoothstep(1.0, 0.55, d) * 0.55
    core = smoothstep(0.45, 0.1, d) * 0.7
    colour = colour * (1 - rim[..., None]) + srgb((196, 170, 112))[None, None, :] * rim[..., None]
    colour = colour * (1 - core[..., None]) + srgb((128, 52, 44))[None, None, :] * core[..., None]
    atlas[y0:y0 + h, x0:x0 + w, :3] = np.clip(colour, 0, 1)
    # Normal and specular-gloss maps (their own sizes): flat and matte.
    for image, flat in ((normal, (128, 128, 255)), (specgloss, (36, 36, 36))):
        sy, sx = image.shape[0] / ATLAS_H, image.shape[1] / ATLAS_W
        ty0, ty1, tx0, tx1 = int(y0 * sy), int((y0 + h) * sy), int(x0 * sx), int((x0 + w) * sx)
        image[ty0:ty1, tx0:tx1, :3] = srgb(flat)
        if image is specgloss and image.shape[2] > 3:
            image[ty0:ty1, tx0:tx1, 3] = 0.25
    log(f'bandage tile painted (stain at the knee, v {kv:.2f})')


# ---- Materials and screenshots -------------------------------------------------------------------------------------

def preview_materials(objs, out_dir):
    textures = {'Clothes': 'PatientLOD_Clothes_Albedo.jpg', 'Skin': 'PatientLOD_Skin.jpg', 'Lashes': 'NurseLOD_Hair.png'}
    for obj in objs:
        for m in obj.data.materials:
            key = m.name.replace('PatientLOD_', '')
            m.use_nodes = True
            nt = m.node_tree
            bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
            for link in list(bsdf.inputs['Normal'].links):  # the imported normal map has no image here (path stripped)
                nt.links.remove(link)
            image = nt.nodes.new('ShaderNodeTexImage')
            path = os.path.join(out_dir, textures[key]) if key != 'Lashes' else os.path.join(NURSE_DIR, textures[key])
            image.image = bpy.data.images.get(os.path.basename(path)) or bpy.data.images.load(path)
            if key == 'Lashes':
                tint = nt.nodes.new('ShaderNodeMix')
                tint.data_type = 'RGBA'
                tint.blend_type = 'MULTIPLY'
                tint.inputs['Factor'].default_value = 1.0
                tint.inputs[7].default_value = (0.05, 0.045, 0.04, 1.0)
                nt.links.new(image.outputs['Color'], tint.inputs[6])
                nt.links.new(tint.outputs[2], bsdf.inputs['Base Color'])
                nt.links.new(image.outputs['Alpha'], bsdf.inputs['Alpha'])
                if hasattr(m, 'surface_render_method'):
                    m.surface_render_method = 'DITHERED'
            else:
                nt.links.new(image.outputs['Color'], bsdf.inputs['Base Color'])
            bsdf.inputs['Roughness'].default_value = 0.6


def screenshots(shot_dir, meshes):
    os.makedirs(shot_dir, exist_ok=True)
    scene, camera = lod.setup_render()
    face = (HEAD.x, HEAD.y, HEAD.z + 0.08)
    for name, obj in meshes.items():
        obj.hide_render = name != 'LOD0'
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_lod0_front.jpg'), (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_lod0_side.jpg'), (5.0, 0.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_face_front.jpg'), (face[0], face[1] - 3.0, face[2]), face, 0.36, (700, 700))
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_face_three_quarter.jpg'),
               (face[0] - 1.6, face[1] - 2.6, face[2] + 0.1), face, 0.38, (700, 700))
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_face_back.jpg'), (face[0] + 1.2, face[1] + 2.8, face[2] + 0.2), face, 0.40, (700, 700))
    hand = HAND_LEFT
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_hand_left.jpg'), (hand.x - 0.1, hand.y - 3.0, hand.z + 0.3),
               (hand.x - 0.1, hand.y, hand.z), 0.45, (700, 700))
    knee = KNEE_RIGHT
    lod.render(scene, camera, os.path.join(shot_dir, 'patient_knee.jpg'), (knee.x - 1.2, knee.y - 2.6, knee.z + 0.4),
               (knee.x, knee.y, knee.z - 0.05), 0.75, (700, 700))
    paths = []
    for level in meshes:
        for name, obj in meshes.items():
            obj.hide_render = name != level
        path = os.path.join(shot_dir, f'patient_{level.lower()}_face.jpg')
        lod.render(scene, camera, path, (face[0] - 1.2, face[1] - 2.8, face[2] + 0.05), face, 0.5, (600, 600))
        paths.append(path)
    nlv.grid(paths, len(paths), os.path.join(shot_dir, 'patient_lods_face.jpg'))
    for path in paths:
        os.remove(path)
    for name, obj in meshes.items():
        obj.hide_render = name != 'LOD0'
    log(f'screenshots in {shot_dir}')


# ---- Main ----------------------------------------------------------------------------------------------------------

SOURCE_MATERIAL_PREFIX = 'NurseLOD_'
HEAD = Vector()
HAND_LEFT = Vector()
KNEE_RIGHT = Vector()
NURSE_DIR = ''


def main():
    global HEAD, HAND_LEFT, KNEE_RIGHT, NURSE_DIR
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(argv) < 2:
        raise SystemExit('usage: ... patient_lod.py -- <nurse LOD dir> <output dir> [<screenshot dir>]')
    NURSE_DIR, out_dir = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    shot_dir = os.path.abspath(argv[2]) if len(argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    failures, report = [], dict(source=f'{SOURCE}.fbx (nurse_lod_variants.py)', case='Mr. X, 51 (Case_1A)')

    work = tempfile.mkdtemp(prefix='patient_lod_')
    fbx = os.path.join(work, f'{SOURCE}.fbx')
    shutil.copyfile(os.path.join(NURSE_DIR, f'{SOURCE}.fbx'), fbx)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    meshes = {o.name.rsplit('_', 1)[1]: o for o in bpy.data.objects if o.type == 'MESH'}
    if sorted(meshes) != ['LOD0', 'LOD1', 'LOD2']:
        raise SystemExit(f'expected LOD0, LOD1 and LOD2 in {SOURCE}.fbx, found {sorted(meshes)}')
    for obj in list(meshes.values()) + [rig]:
        identity = all(abs(obj.matrix_world[r][c] - (1.0 if r == c else 0.0)) < 1e-5 for r in range(4) for c in range(4))
        if not identity:  # the scripts work in object space: it must be the world (z up, meters)
            raise SystemExit(f'{obj.name} has a transform; expected the identity (as nurse_lod_variants.py exports)')
    bones = rig.data.bones
    HEAD = bones['mixamorig:Head'].head_local.copy()
    HAND_LEFT = bones['mixamorig:LeftHand'].head_local.copy()
    KNEE_RIGHT = bones['mixamorig:RightLeg'].head_local.copy()
    report['triangles_before'] = {k: triangles(o) for k, o in meshes.items()}

    # 1. The eyes (for the lashes and the face shapes), then off with the cap, mask, gloves and hair cards.
    eyes, eye_ids = eye_centres(meshes['LOD0'])
    report['removed'] = {}
    for level, obj in meshes.items():
        strip(obj, eyes, report['removed'])
    eyes, eye_ids = eye_centres(meshes['LOD0'])  # the indexes changed

    report['glove_cuffs'] = {}
    for obj in meshes.values():
        hide_glove_cuffs(obj, bones, report['glove_cuffs'])

    # 1b. The right trouser leg rolled up above the knee (every LOD), the bandaged leg under it.
    report['bandage'] = {}
    trouser_radius, hem_uv = None, None
    for level, obj in meshes.items():
        r, uv = roll_up_trouser(obj, bones, report['bandage'])
        if level == 'LOD0':
            trouser_radius, hem_uv = r, uv
    sock_z, sock_radius = sock_top(meshes['LOD0'], bones)
    bandage, bandage_geometry = build_bandage(rig, bones, trouser_radius, hem_uv, sock_z, sock_radius)
    report['bandage'].update(sock_top=round(sock_z, 4), sock_radius=round(sock_radius, 4),
                             triangles=len(bandage.data.polygons) * 2)

    # 2. The skin texture: hair and stubble.
    skin = nlv.load_jpg(os.path.join(NURSE_DIR, f'{SOURCE}_Skin.jpg'))
    if skin.shape[0] != SKIN_SIZE:
        failures.append(f'skin texture {skin.shape[1]} x {skin.shape[0]}, expected {SKIN_SIZE}')
    lm = head_landmarks(meshes['LOD0'], eyes, eye_ids, skin)
    report['landmarks'] = {k: (round(v, 4) if isinstance(v, float) else v) for k, v in lm.items()}
    if lm['lips'] < 4:
        failures.append(f'the lips were not found in the skin texture ({lm["lips"]} vertices)')
    lod0 = meshes['LOD0']

    def keep_head(centres):
        return centres[:, 2] > HEAD.z - 0.10

    # The position map of the head's skin only (the Skin faces of LOD0).
    pos = position_map(lod0, SKIN_SIZE, keep_head)
    painted, paint_report = paint_skin(skin, pos, lm)
    report['skin'] = paint_report
    log(f'skin: hair on {paint_report["hair_texels"]} texels, stubble on {paint_report["stubble_texels"]}')
    if paint_report['hair_texels'] < 20000 or paint_report['stubble_texels'] < 3000:
        failures.append(f'too little hair or stubble painted ({paint_report})')
    nlv.save_image(painted, os.path.join(out_dir, f'{FILE}_Skin.jpg'), jpeg=True, quality=92)

    # 3. The clothes atlas: pyjamas, socks, and the gloves as hands in the colour of his forearms.
    atlas = nlv.load_jpg(os.path.join(NURSE_DIR, 'NurseLOD_Clothes_Albedo.jpg'))
    hand_colour = forearm_colour(lod0, painted, bones['mixamorig:LeftForeArm'].head_local.x, bones['mixamorig:LeftHand'].head_local.x)
    atlas = recolour_clothes(atlas, hand_colour)
    specgloss = skin_like_gloves(nlv.load_jpg(os.path.join(NURSE_DIR, 'NurseLOD_Clothes_SpecGloss.png')))
    normal = nlv.load_jpg(os.path.join(NURSE_DIR, 'NurseLOD_Clothes_Normal.jpg'))
    paint_bandage(atlas, normal, specgloss, bandage_geometry)
    nlv.save_image(atlas, os.path.join(out_dir, f'{FILE}_Clothes_Albedo.jpg'), jpeg=True, quality=92)
    nlv.save_image(specgloss, os.path.join(out_dir, f'{FILE}_Clothes_SpecGloss.png'))
    nlv.save_image(normal, os.path.join(out_dir, f'{FILE}_Clothes_Normal.jpg'), jpeg=True, quality=95)
    copies = {'NurseLOD_Skin_Normal_Older.jpg': f'{FILE}_Skin_Normal.jpg', 'NurseLOD_Skin_SpecGloss.png': f'{FILE}_Skin_SpecGloss.png',
              'NurseLOD_Hair.png': f'{FILE}_Lashes.png'}
    for src, dst in copies.items():
        shutil.copyfile(os.path.join(NURSE_DIR, src), os.path.join(out_dir, dst))

    # 4. Names, then Liam's face shapes on LOD0.
    rig.name = rig.data.name = f'{FILE}_Rig'
    renamed = {}
    for level, obj in meshes.items():
        obj.name = obj.data.name = f'{FILE}_{level}'
        for m in obj.data.materials:
            if m.name.startswith(SOURCE_MATERIAL_PREFIX) and m.name not in renamed:
                new = m.name.replace(SOURCE_MATERIAL_PREFIX, f'{FILE}_').replace('_Hair', '_Lashes')
                renamed[m.name] = new
                m.name = new
    report['materials'] = sorted(renamed.values())
    face = nurse_face.add_face_shapes(lod0, HEAD, eye_ids, pixels=painted, log=log)
    report['face'] = {k: v for k, v in face.items() if isinstance(v, (int, float, str, dict, list))} if isinstance(face, dict) else str(face)
    keys = lod0.data.shape_keys.key_blocks.keys() if lod0.data.shape_keys else []
    missing = [s for s in nurse_face.SHAPES if s not in keys]
    if missing:
        failures.append(f'face shapes missing on LOD0: {missing}')

    # 5. Export and checks.
    report['triangles'] = {k: triangles(o) for k, o in meshes.items()}
    for level, count in report['triangles'].items():
        log(f'{level}: {count} triangles (the nurse: {report["triangles_before"][level]})')
    if not report['triangles']['LOD0'] > report['triangles']['LOD1'] > report['triangles']['LOD2']:
        failures.append(f'the LODs are not in order: {report["triangles"]}')
    for level, obj in meshes.items():
        if any(len(g.groups) == 0 for g in obj.data.vertices[:1]):
            failures.append(f'{level}: vertices without weights')
    out_fbx = os.path.join(out_dir, f'{FILE}.fbx')
    bpy.ops.export_scene.fbx(
        filepath=out_fbx, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=False, use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP',
        use_armature_deform_only=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y')
    lowest = min(v.co.z for o in meshes.values() for v in o.data.vertices)
    highest = max(v.co.z for o in meshes.values() for v in o.data.vertices)
    report['height'] = round(highest - lowest, 3)
    report['bones'] = [b.name for b in bones]
    with open(os.path.join(out_dir, f'{FILE}.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2, default=str)
    log(f'exported {out_fbx}, height {report["height"]} m, {len(bones)} bones')

    if shot_dir:
        preview_materials(list(meshes.values()) + [bandage], out_dir)
        screenshots(shot_dir, meshes)
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            print(f'FAILED {f}', flush=True)
        sys.exit(1)
    print('RESULT ok', flush=True)


if __name__ == '__main__':
    main()
