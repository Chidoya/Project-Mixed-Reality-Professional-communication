"""
Makes the doctors with three levels of detail (LOD) from the downloaded Mixamo surgeon "Ch16"
(doctorsurgeon-breathing-idle): a man and a woman, without the mask, with the cap.

    blender --background --factory-startup --python Tools/Blender/doctor_lod.py -- <download dir> <output dir> [<screenshot dir>] [--only Male,Female] [--debug <dir>]

<download dir>    the folder with "source/Breathing Idle.fbx" and textures/ (never changed: the script works on a copy)
<output dir>      e.g. Assets/_Project/Art/Generated/Characters/DoctorLOD
<screenshot dir>  optional: per look the front, side and face of LOD0, the three LODs of the man, and the download's
                  face (with the mask) next to the man's and the woman's (same light and camera), as JPG
--only            optional: only these looks (the shared textures are always made)
--debug           optional: a folder for check images of the skin repair (not for Git)

As the LOD nurse (nurse_lod_variants.py), whose helpers are used: Liam's 25 Mixamo bones (the weights of the fingers go
to the hands), the faces that are never seen removed (skin under the clothes, the cap and the shoes, the inside of the
mouth), three LODs per look in one FBX, the face with its own budget, textures at the size of the download. What is new:

- The download is a normal Mixamo armature: Blender's FBX importer reads it, the rest pose is the T-pose, and the meshes
  are baked in it in meters (z up, the face toward -y, the source coordinates of the nurse scripts).
- No mask: the doctors talk to the student. Under the mask the download's skin texture is a grey shadow, with the lines
  of the ear loops, a pale film on the cheeks the loops enclose and a few spots that were never painted. The script
  repairs it in texture space, guided by 3D (every texel's position and normal): the work zone is the mask's pad (a ray
  from the texel along its normal hits it), the loops and the skin they enclose; the expected colour there is the clean
  skin around it carried smoothly over it. The painted shadow itself (much darker than expected, in one piece) is lifted
  by a smooth gain measured well inside it, its soft edge by a local one; the enclosed skin gets a gentle gain both ways;
  the shadow's edge, the loop lines and the light spots are filled from the skin around them, with the pores of the
  skin next to them. The lips, the nostrils and the ears are left as they are.
- The skin texture also has a dark band painted where the scrub top lies on the skin (neckline and sleeves). The T-pose
  hides it, but with the arms down the top moves a little and it showed as dark patches on the neck in Unity: the band
  is lifted to the skin around it the same way (a smooth gain per channel, only on the skin within 4 cm of the top).
- Four materials: DoctorLOD_Clothes (scrubs and eyes, the body texture), DoctorLOD_Skin (the same texture, so a
  variation can tint the skin and not the scrubs; the woman has her own skin texture), DoctorLOD_Gear (cap and shoes, the
  second texture) and DoctorLOD_Lashes (alpha clipped, LOD0 only). Specular workflow: the download's specular maps are a
  flat 0.22 (sRGB); its gloss maps are not in the download, so the smoothness is set per region (skin, lips, eyes,
  scrubs, cap, shoes) in a specular-gloss map.
- The woman: the same mesh and skeleton reshaped by smooth deformations measured on him (thinner arms, smaller hands,
  narrower shoulders, a bust under the scrub top, a narrower waist, wider hips, a thinner neck without Adam's apple, a
  narrower jaw, a smaller chin and nose, a flatter brow ridge, fuller lips, longer eyelashes, a rounder cap over her
  hair), a bun at the back of her head under the cap (a small mesh on the head bone, textured in a part of the body
  texture no mesh uses) and her own skin texture: no stubble and no beard shadow, smoother skin, his brows taken out and
  thinner arched ones painted, a little make-up (lash line, lids, cheeks, lips) and brown hair pulled back under the cap
  (just under it at the forehead, more at the temples, around the ears and down to the nape; strands toward the bun).
  One deformation moves every part and the bones together, so the scrubs stay over the skin and the animations fit.
- Liam's 14 face shapes (nurse_face.py) on LOD0, so FaceController moves the mouth, eyes and brows (the head doctor).
- Height is not made here: CharacterVariation.HeightScale scales the whole character in Unity.
"""
import bmesh
import bpy
import collections
import json
import math
import os
import shutil
import sys
import tempfile

import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nurse_face  # noqa: E402  (Liam's face shapes)
import nurse_lod_variants as nlv  # noqa: E402  (warp helpers, images, specular wiring, LOD join)
import nurse_surgical as ns  # noqa: E402  (bones, decimation, helpers)
import nurse_surgical_lod as lod  # noqa: E402  (face budget, weights, render helpers)

FBX_FILE = os.path.join('source', 'Breathing Idle.fbx')
TEXTURE = os.path.join('textures', 'Ch16_{}_{}.png')  # tile (1001 body, 1002 cap/mask/shoes), kind (Diffuse, Normal)
PREFIX = ns.PREFIX
FILE = 'DoctorLOD'
LOOKS = ('Male', 'Female')
SOURCES = collections.OrderedDict([('Ch16_Body1', 'Body'), ('Ch16_Shirt', 'Top'), ('Ch16_Pants', 'Bottom'),
                                   ('Ch16_Shoes', 'Shoes'), ('Ch16_Cap', 'Hat'), ('Ch16_Eyelashes', 'Lashes')])
MASK = 'Ch16_Mask'
MATERIALS = ('Clothes', 'Skin', 'Gear', 'Lashes')  # material order in every LOD mesh
PART_MATERIAL = dict(Body='Skin', Eyes='Clothes', Top='Clothes', Bottom='Clothes', Shoes='Gear', Hat='Gear', Lashes='Lashes',
                     Bun='Skin')
BODY_SIZE, GEAR_SIZE, LASHES_SIZE = 4096, 2048, 512
SPECGLOSS_BODY, SPECGLOSS_GEAR = 2048, 1024
SPECULAR = 0.22  # the download's specular maps (sRGB), the same everywhere
SMOOTHNESS = dict(skin=0.40, lips=0.55, eyes=0.85, scrubs=0.22, cap=0.18, shoes=0.55, mouth_inside=0.25)

# Triangle budgets per LOD and part. None = keep as it is (after the removals); 0 = left out of this LOD. 'Face' is the
# budget of the front of the head inside 'Body'. Inflate: pushed out along the normals (m), so the reduced skin under it
# does not poke through.
LODS = [
    dict(name='LOD0', budgets=dict(Body=9000, Face=4200, Eyes=600, Top=3000, Bottom=2000, Shoes=1000, Hat=None, Lashes=None,
                                   Bun=None),
         inflate=dict()),
    dict(name='LOD1', budgets=dict(Body=3600, Face=1400, Eyes=200, Top=1200, Bottom=850, Shoes=400, Hat=500, Lashes=0,
                                   Bun=120),
         inflate=dict(Top=0.002, Hat=0.002)),
    dict(name='LOD2', budgets=dict(Body=1250, Face=400, Eyes=60, Top=450, Bottom=350, Shoes=160, Hat=220, Lashes=0, Bun=48),
         inflate=dict(Top=0.004, Hat=0.004)),
]
LOD_TARGETS = lod.LOD_TARGETS
LUMA = np.array([0.299, 0.587, 0.114], dtype=np.float32)
EAR_RED = 0.16  # red minus green (sRGB, a little blurred) of the ears; the skin of the face is less red
EAR_CORE_RED = 0.24  # the inside of the ears is redder still (and darker)


def log(message):
    print(f'[doctor_lod] {message}', flush=True)


# ---- The rigged source ---------------------------------------------------------------------------------------------------

def build_source(fbx):
    """Imports the FBX, bakes the meshes in the rest pose (meters, z up, face toward -y), builds Liam's 25-bone rig and
    gives it the weights (a bone that is not kept gives its weights to its nearest kept ancestor). Returns (rig, parts,
    bone heads, mask object)."""
    bpy.ops.import_scene.fbx(filepath=fbx)
    source = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    if source.animation_data:
        source.animation_data.action = None
    source.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    to_world = source.matrix_world.copy()
    bones = source.data.bones

    def kept(name):
        bone = bones.get(name)
        while bone is not None:
            short = bone.name[len(PREFIX):] if bone.name.startswith(PREFIX) else bone.name
            if short in ns.KEPT:
                return short
            bone = bone.parent
        return 'Hips'

    heads = {name: to_world @ bones[PREFIX + name].head_local for name, _ in ns.BONES}
    extra = {f'{s}HandMiddle1': to_world @ bones[f'{PREFIX}{s}HandMiddle1'].head_local for s in ('Left', 'Right')}

    def bake(obj):
        matrix = obj.matrix_world.copy()
        for m in list(obj.modifiers):
            obj.modifiers.remove(m)
        obj.parent = None
        obj.data.transform(matrix)
        obj.matrix_world = Matrix.Identity(4)

    parts = {}
    for model, part in SOURCES.items():
        obj = bpy.data.objects[model]
        n = len(obj.data.vertices)
        target = {g.index: kept(g.name) for g in obj.vertex_groups}
        weights = collections.defaultdict(lambda: np.zeros(n))
        for v in obj.data.vertices:
            for g in v.groups:
                if g.weight > 0.0:
                    weights[target[g.group]][v.index] += g.weight
        bake(obj)
        obj.vertex_groups.clear()
        for bone, w in weights.items():
            group = obj.vertex_groups.new(name=PREFIX + bone)
            for i in np.nonzero(w > 0.0)[0]:
                group.add([int(i)], float(w[i]), 'REPLACE')
        obj.name = obj.data.name = f'Source_{part}'
        parts[part] = obj
    mask = bpy.data.objects[MASK]
    bake(mask)
    mask.vertex_groups.clear()
    mask.name = 'Source_Mask'
    for o in list(bpy.data.objects):
        if o.type != 'MESH' or (o not in parts.values() and o is not mask):
            bpy.data.objects.remove(o)

    data = bpy.data.armatures.new(f'{FILE}_Rig')
    rig = bpy.data.objects.new(f'{FILE}_Rig', data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    edit = {}
    for name, parent in ns.BONES:
        bone = data.edit_bones.new(PREFIX + name)
        bone.head = heads[name]
        toward = ns.TAIL_TOWARD.get(name)
        target = heads.get(toward) if toward in heads else extra.get(toward)
        if target is not None and (target - heads[name]).length > 1e-4:
            bone.tail = target
        else:
            direction = heads[name] - heads[parent] if parent else Vector((0, 0, 1))
            bone.tail = heads[name] + direction.normalized() * 0.05
        if parent:
            bone.parent = edit[parent]
        bone.use_connect = False
        edit[name] = bone
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig, parts, heads, mask


def islands_of(bm):
    """The vertex islands of a bmesh (lists of BMVerts)."""
    seen, result = set(), []
    for start in bm.verts:
        if start.index in seen:
            continue
        island, stack = [], [start]
        seen.add(start.index)
        while stack:
            v = stack.pop()
            island.append(v)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
        result.append(island)
    return result


def split_eyes(parts, heads):
    """The eyeballs are two islands of the body mesh: they become the part 'Eyes' (the Clothes material, so a skin tint
    leaves them white). Returns the two eye centres."""
    body = parts['Body']
    eyes = lod.copy_part(body, 'Source_Eyes')
    head = heads['Head']
    bm = bmesh.new()
    bm.from_mesh(body.data)
    eye_verts = set()
    centres = []
    for island in islands_of(bm):
        co = np.array([v.co[:] for v in island])
        size = co.max(axis=0) - co.min(axis=0)
        centre = co.mean(axis=0)
        if size.max() < 0.04 and centre[2] > head.z + 0.05 and abs(centre[0] - head.x) < 0.06:
            eye_verts.update(v.index for v in island)
            centres.append(Vector(centre))
    if len(centres) != 2:
        raise SystemExit(f'expected two eyeballs in the body, found {len(centres)}')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index in eye_verts], context='VERTS')
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    bm = bmesh.new()
    bm.from_mesh(eyes.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in eye_verts], context='VERTS')
    bm.to_mesh(eyes.data)
    bm.free()
    eyes.data.update()
    parts['Eyes'] = eyes
    centres.sort(key=lambda c: c.x)
    log(f'eyes: {len(eyes.data.vertices)} vertices, centres {[tuple(round(c, 3) for c in e) for e in centres]}')
    return centres


def remove_hidden(parts, heads):
    """Removes what is never seen: the inside of the mouth, the skin under the scrubs and the shoes (with the two ankle
    pieces inside the shoes) and the skull under the cap (the download has no hair and no top of the skull: the cap
    always stays on)."""
    body = parts['Body']
    hidden, filled = ns.remove_mouth_inside(body, heads['Head'])
    log(f'Body: mouth interior {hidden} faces removed, {filled} faces close the lips')
    depsgraph = bpy.context.evaluated_depsgraph_get()
    clothes = [BVHTree.FromObject(parts[p], depsgraph) for p in ('Top', 'Bottom', 'Shoes')]
    removed, before = ns.remove_faces(body, clothes)
    log(f'Body: removed {removed} of {before} faces under the scrubs and the shoes')
    cap = [BVHTree.FromObject(parts['Hat'], depsgraph)]
    removed, before = ns.remove_faces(body, cap, distance=0.03)
    log(f'Body: removed {removed} of {before} faces under the cap')
    bm = bmesh.new()
    bm.from_mesh(body.data)
    small = [v for island in islands_of(bm) if len(island) < 200 for v in island]
    if small:
        bmesh.ops.delete(bm, geom=small, context='VERTS')
        bm.to_mesh(body.data)
        body.data.update()
        log(f'Body: removed {len(small)} vertices of small pieces left over')
    bm.free()


# ---- Image helpers -----------------------------------------------------------------------------------------------------

def box(a, r):
    """Box blur of radius r (2r + 1 pixels) along both image axes, the edges clamped (cumulative sums, any radius)."""
    if r < 1:
        return a
    out = a.astype(np.float64)
    for axis in (0, 1):
        pad = [(0, 0)] * out.ndim
        pad[axis] = (r + 1, r)
        c = np.cumsum(np.pad(out, pad, mode='edge'), axis=axis)
        n = out.shape[axis]
        hi = np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=axis)
        lo = np.take(c, np.arange(0, n), axis=axis)
        out = (hi - lo) / (2 * r + 1)
    return out.astype(np.float32)


def norm_blur(values, weight, r):
    """The mean of values over the pixels where weight is set, within radius r (NaN where none)."""
    w = weight.astype(np.float32)
    num = box(values * (w[..., None] if values.ndim == 3 else w), r)
    den = box(w, r)
    with np.errstate(invalid='ignore', divide='ignore'):
        return np.where((den > 1e-4)[..., None] if values.ndim == 3 else den > 1e-4,
                        num / (den[..., None] if values.ndim == 3 else den), np.nan)


def dilate(mask, r):
    return box(mask.astype(np.float32), r) > 1e-3 if r > 0 else mask


def erode(mask, r):
    return ~dilate(~mask, r)


def harmonic_fill(values, known, region, factor=4, iterations=150):
    """Fills values inside region from the known pixels around it: a smooth surface through its edge (repeated
    averaging of the neighbours, coarse to fine: grids 16, 8, 4, 2 and 1 times the given factor). Returns values with
    region filled (the known pixels and the rest unchanged)."""
    h, w = known.shape
    ch = values.shape[2] if values.ndim == 3 else 1
    v = np.nan_to_num(values.reshape(h, w, ch)).astype(np.float64)
    grid = None
    for level in (16, 8, 4, 2, 1):
        f = factor * level
        hs, ws = (h + f - 1) // f, (w + f - 1) // f
        ph, pw = hs * f - h, ws * f - w
        vk = np.pad(np.where(known[..., None], v, 0.0), ((0, ph), (0, pw), (0, 0)))
        k = np.pad(known.astype(np.float64), ((0, ph), (0, pw)))
        ks = k.reshape(hs, f, ws, f).sum(axis=(1, 3))
        vs = vk.reshape(hs, f, ws, f, ch).sum(axis=(1, 3)) / np.maximum(ks, 1e-9)[..., None]
        fixed = ks > 0.25 * f * f
        if grid is None:
            start = vs[fixed].mean(axis=0) if fixed.any() else np.zeros(ch)
            grid = np.broadcast_to(start, (hs, ws, ch)).copy()
        else:
            grid = np.repeat(np.repeat(grid, 2, axis=0), 2, axis=1)
            grid = np.pad(grid, ((0, max(0, hs - grid.shape[0])), (0, max(0, ws - grid.shape[1])), (0, 0)), mode='edge')[:hs, :ws]
        grid = np.where(fixed[..., None], vs, grid)
        for _ in range(iterations):
            p = np.pad(grid, ((1, 1), (1, 1), (0, 0)), mode='edge')
            grid = np.where(fixed[..., None], vs, (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) / 4.0)
    up = np.repeat(np.repeat(grid, factor, axis=0), factor, axis=1)[:h, :w]
    up = box(up, factor // 2 + 1)
    out = np.where(region[..., None], up, v).astype(np.float32)
    return out if values.ndim == 3 else out[..., 0]


def vertex_normals(mesh):
    n = np.empty(len(mesh.vertices) * 3, dtype=np.float32)
    try:
        mesh.vertex_normals.foreach_get('vector', n)
    except AttributeError:
        mesh.vertices.foreach_get('normal', n)
    return n.reshape(-1, 3).astype(np.float64)


def raster_window(obj, size, window, keep):
    """The 3D position and normal of every texel of a texture of this size inside window (x0, y0, x1, y1; y up, as
    Blender's pixel arrays) covered by a triangle that keep() accepts (by its centre); NaN elsewhere."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    co = np.empty(len(mesh.vertices) * 3, dtype=np.float32)
    mesh.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3).astype(np.float64)
    nrm = vertex_normals(mesh)
    uv = np.empty(len(mesh.loops) * 2, dtype=np.float32)
    mesh.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2).astype(np.float64)
    count = len(mesh.loop_triangles)
    tri_loops = np.empty(count * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('loops', tri_loops)
    tri_loops = tri_loops.reshape(-1, 3)
    tri_verts = np.empty(count * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('vertices', tri_verts)
    tri_verts = tri_verts.reshape(-1, 3)
    x0, y0, x1, y1 = window
    w, h = x1 - x0, y1 - y0
    pos = np.full((h, w, 3), np.nan, dtype=np.float32)
    nor = np.zeros((h, w, 3), dtype=np.float32)
    for t in np.nonzero(keep(co[tri_verts].mean(axis=1)))[0]:
        p = uv[tri_loops[t]] * size - 0.5 - np.array([x0, y0])
        lo_x, hi_x = max(int(math.floor(p[:, 0].min())), 0), min(int(math.ceil(p[:, 0].max())), w - 1)
        lo_y, hi_y = max(int(math.floor(p[:, 1].min())), 0), min(int(math.ceil(p[:, 1].max())), h - 1)
        if hi_x < lo_x or hi_y < lo_y:
            continue
        xs, ys = np.meshgrid(np.arange(lo_x, hi_x + 1), np.arange(lo_y, hi_y + 1))
        (ax, ay), (bx, by), (cx, cy) = p
        d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-12:
            continue
        l0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / d
        l1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / d
        l2 = 1.0 - l0 - l1
        inside = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
        if inside.any():
            v, n = co[tri_verts[t]], nrm[tri_verts[t]]
            pos[ys[inside], xs[inside]] = l0[inside, None] * v[0] + l1[inside, None] * v[1] + l2[inside, None] * v[2]
            nor[ys[inside], xs[inside]] = l0[inside, None] * n[0] + l1[inside, None] * n[1] + l2[inside, None] * n[2]
    return pos, nor


def uv_mask(objects, size, keep=None):
    """The texels of a texture of this size covered by the UV triangles of these objects (keep: per triangle centre)."""
    mask = np.zeros((size, size), dtype=bool)
    for obj in objects:
        pos, _ = raster_window(obj, size, (0, 0, size, size), keep or (lambda c: np.ones(len(c), dtype=bool)))
        mask |= np.isfinite(pos[:, :, 0])
    return mask


def save_debug(debug_dir, name, rgb):
    if debug_dir:
        out = np.ones(rgb.shape[:2] + (4,), dtype=np.float32)
        out[:, :, :3] = np.clip(rgb, 0.0, 1.0)
        nlv.save_image(out, os.path.join(debug_dir, name + '.png'))


# ---- The skin under the mask ---------------------------------------------------------------------------------------------

def face_window(body, heads, margin=24):
    """The pixel box of the UVs of the face and the head in front of the ears (with a margin)."""
    head = heads['Head']
    mesh = body.data
    uv = mesh.uv_layers[0].data
    loops = [l for p in mesh.polygons
             if (lambda c: c.z > head.z - 0.09 and c.y < head.y + 0.04)(p.center) for l in p.loop_indices]
    coords = np.array([uv[i].uv[:] for i in loops]) * BODY_SIZE
    return (max(int(coords[:, 0].min()) - margin, 0), max(int(coords[:, 1].min()) - margin, 0),
            min(int(coords[:, 0].max()) + margin + 1, BODY_SIZE), min(int(coords[:, 1].max()) + margin + 1, BODY_SIZE))


def mask_trees(mask):
    """BVH trees of the mask's pad (the largest piece) and its two ear loops."""
    bm = bmesh.new()
    bm.from_mesh(mask.data)
    pieces = sorted(islands_of(bm), key=len, reverse=True)
    trees = []
    for keep in (pieces[0], [v for p in pieces[1:] for v in p]):
        piece = bm.copy()
        piece.verts.ensure_lookup_table()
        keep_ids = {v.index for v in keep}
        bmesh.ops.delete(piece, geom=[v for v in piece.verts if v.index not in keep_ids], context='VERTS')
        trees.append(BVHTree.FromBMesh(piece))
        piece.free()
    bm.free()
    log(f'mask: pad {len(pieces[0])} vertices, ear loops {sum(len(p) for p in pieces[1:])} vertices')
    return trees


def repair_skin(albedo, body, mask, heads, window, debug_dir, report):
    """Lifts the skin under the mask to the colour around it and fills the ear loop lines and the unpainted spots.
    Changes albedo (sRGB, H x W x 4) in place. Returns (pos, lips) of the window: the 3D position of every texel and the
    texels of the lips (for the woman's skin and the smoothness map)."""
    head = heads['Head']
    x0, y0, x1, y1 = window
    pos, nor = raster_window(body, BODY_SIZE, window, lambda c: (c[:, 2] > head.z - 0.09) & (c[:, 1] < head.y + 0.04))
    valid = np.isfinite(pos[:, :, 0])
    pad, loops = mask_trees(mask)
    covered = np.zeros(valid.shape, dtype=bool)
    strap = np.zeros(valid.shape, dtype=bool)
    near = valid & (np.abs(pos[:, :, 0] - head.x) < 0.11) & (pos[:, :, 2] > head.z - 0.06) & (pos[:, :, 2] < head.z + 0.13)
    for r, c in zip(*np.nonzero(near)):
        p = Vector(pos[r, c].tolist())
        n = Vector(nor[r, c].tolist())
        if n.length < 1e-6:
            continue
        n.normalize()
        if pad.ray_cast(p + n * 0.0008, n, 0.045)[0] is not None or pad.find_nearest(p, 0.003)[0] is not None:
            covered[r, c] = True
        elif loops.ray_cast(p + n * 0.0008, n, 0.02)[0] is not None or loops.find_nearest(p, 0.0035)[0] is not None:
            strap[r, c] = True
    log(f'skin repair: window {window}, {int(valid.sum())} texels, {int(covered.sum())} under the mask, '
        f'{int(strap.sum())} under the ear loops')

    rgb = albedo[y0:y1, x0:x1, :3].astype(np.float32).copy()
    before = rgb.copy()
    lum = rgb @ LUMA
    red = rgb[:, :, 0] - rgb[:, :, 1]
    px, py, pz = pos[:, :, 0], pos[:, :, 1], pos[:, :, 2]
    # The mask's pad (small gaps closed, single texels at the edge dropped) and what is not skin: the lips, the dark
    # openings (nostrils, mouth) and the ears (red, at the side of the head).
    region = erode(dilate(covered & valid, 3), 3)
    region = dilate(erode(region, 2), 2) & valid
    nose = nose_tip(body, head)
    mouth_box = valid & (np.abs(px - head.x) < 0.032) & (pz > nose.z - 0.05) & (pz < nose.z - 0.01) & (py < nose.y + 0.05)
    lips = dilate(erode(region & mouth_box & (red > 0.13) & (lum < 0.55), 1), 2)
    dark = valid & (lum < 0.12)
    ear = dilate(ear_mask(rgb, pos, valid, head), 4) & valid
    features = dilate(lips, 2) | dilate(dark, 2) | ear
    # The work zone: the pad, the ear loops and the skin they enclose (between the pad and the ears).
    barrier = dilate(region, 2) | dilate(strap, 4)
    zone = (enclosed(barrier) | dilate(region, 16) | dilate(strap, 10)) & valid
    # The skin colour as it would be without the mask: the clean skin around the zone carried smoothly over it.
    clean = valid & ~dilate(zone, 6) & ~features & (lum > 0.25)
    expect = harmonic_fill(np.nan_to_num(norm_blur(rgb, clean, 6)), clean, dilate(zone, 6))
    skin = zone & ~features
    # How much darker than expected the skin is, nearly per texel (features: from the skin around them).
    near = norm_blur(lum, skin, 2)
    near = harmonic_fill(np.nan_to_num(near), skin & np.isfinite(near), zone & ~(skin & np.isfinite(near)))
    q = np.where(zone, near / np.maximum(expect @ LUMA, 1e-3), 1.0)
    # The painted shadow of the pad: much darker than expected, in one piece (thin lines are not shadow).
    shadow = zone & dilate(region, 12) & (q < 0.84)
    shadow = erode(dilate(shadow, 2), 2)
    shadow = dilate(erode(shadow, 3), 3)
    # Gains toward the expected colour. Well inside the shadow a smooth one (measured there, so no light skin from
    # outside is in the mean; the skin's own shading and stubble stay); near its soft edge, inside and out, a local one
    # (a few texels); on the skin the loops enclose (a little grey and pale) a smooth one, both ways.
    def gain_to(mask, r, lo, hi, over):
        lp = norm_blur(rgb, mask, r)
        has = np.isfinite(lp[:, :, 0])
        g = np.where(has[..., None], np.clip(expect / np.maximum(np.nan_to_num(lp), 1e-3), lo, hi), 1.0)
        return harmonic_fill(g, has, over & ~has)

    g_inner = gain_to(erode(shadow, 10) & skin, 8, 1.0, 3.5, dilate(shadow, 6))
    g_local = gain_to(skin, 3, 0.85, 3.5, zone)
    enclosed_skin = zone & ~dilate(shadow, 4) & ~dilate(region, 4) & skin
    g_soft = gain_to(enclosed_skin & (lum > 0.25), 12, 0.85, 1.25, zone)
    deep = np.clip(box(erode(shadow, 8).astype(np.float32), 6), 0.0, 1.0)[..., None]
    fringe = (nlv.smoothstep(0.985, 0.92, q) * (dilate(shadow, 20) & ~shadow & skin))[..., None]
    feather = np.clip(box(enclosed_skin.astype(np.float32), 6), 0.0, 1.0)[..., None]
    outside = fringe * g_local + (1.0 - fringe) * (1.0 + feather * (g_soft - 1.0))
    gain = np.where(shadow[..., None], deep * g_inner + (1.0 - deep) * g_local, outside)
    rgb = rgb * gain
    mean_gain = gain[shadow].mean(axis=0) if shadow.any() else np.ones(3)
    log(f'skin repair: shadow {int(shadow.sum())} texels, mean gain {np.round(mean_gain, 3).tolist()} (R, G, B)')
    q_after = np.where(zone, np.nan_to_num(norm_blur(rgb @ LUMA, skin, 2), nan=1.0) / np.maximum(expect @ LUMA, 1e-3), 1.0)

    # Holes, filled from the skin around them: the edge of the shadow, the ear loop lines (darker than expected, near
    # the loops) and the light spots that were never painted (lighter than expected).
    lum = rgb @ LUMA
    band = dilate(shadow, 3) & ~erode(shadow, 3)
    lines = dilate(strap, 8) & zone & ~ear & (q_after < 0.9) & ~erode(shadow, 4)
    spots = zone & ~ear & (q_after > 1.1)
    holes = (band | dilate(lines, 2) | dilate(spots, 3)) & valid & ~dilate(lips, 1) & ~dark
    known = valid & ~holes & ~features
    clean = known & ~dilate(region, 2) & ~zone & (lum > 0.35)
    rgb, filled = inpaint(rgb, holes, known, clean, valid)
    log(f'skin repair: {int(holes.sum())} texels filled (shadow edge {int(band.sum())}, loop lines {int(lines.sum())}, '
        f'light spots {int(spots.sum())}), {filled} with pores from the skin nearby')
    for name, m in (('shadow', shadow), ('enclosed', enclosed_skin), ('ear', ear), ('clean', clean)):
        if m.any():
            log(f'skin repair: q in {name}: p10 {np.percentile(q[m], 10):.2f}, median {np.median(q[m]):.2f}, '
                f'p90 {np.percentile(q[m], 90):.2f}; red median {np.median(red[m]):.3f}')
    albedo[y0:y1, x0:x1, :3] = np.clip(rgb, 0.0, 1.0)
    report['skin_repair'] = dict(window=list(window), under_mask=int(covered.sum()), under_loops=int(strap.sum()),
                                 shadow=int(shadow.sum()), filled=int(holes.sum()),
                                 mean_gain=[round(float(g), 3) for g in mean_gain])
    if debug_dir:
        overlay = before.copy()
        tint = lambda m, c, a=0.5: overlay.__setitem__(m, overlay[m] * (1.0 - a) + np.array(c) * a)
        tint(zone & ~shadow, (0.0, 0.6, 0.6), 0.25)
        tint(shadow, (0.6, 0.0, 0.0))
        tint(ear, (1.0, 0.0, 1.0), 0.35)
        tint(dilate(lines, 2), (0.0, 0.0, 1.0), 0.7)
        tint(dilate(spots, 3), (0.0, 1.0, 0.0), 0.7)
        tint(band, (1.0, 1.0, 0.0), 0.5)
        tint(lips, (1.0, 0.5, 0.0), 0.5)
        save_debug(debug_dir, 'skin_before', before)
        save_debug(debug_dir, 'skin_regions', overlay)
        save_debug(debug_dir, 'skin_q', np.repeat(np.clip(q / 1.25, 0.0, 1.0)[..., None], 3, axis=2))
        save_debug(debug_dir, 'skin_after', albedo[y0:y1, x0:x1, :3])
    return pos, lips, ear


def lift_cloth_shadow(albedo, body, top, heads, debug_dir, report):
    """The download's skin texture has a dark band painted where the scrub top lies on the skin: along the neckline and
    the sleeves. In the T-pose the top covers it; with the arms down (Idle in Unity) the shoulders move the top a little
    and the band shows as dark patches on the neck. The band is lifted to the colour of the skin around it, by a smooth
    gain per channel (so the pores stay), only on the skin near the top. Changes albedo in place."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    tree = BVHTree.FromObject(top, depsgraph)
    mesh = body.data
    mesh.calc_loop_triangles()
    co = np.empty(len(mesh.vertices) * 3, dtype=np.float32)
    mesh.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3).astype(np.float64)
    uv = np.empty(len(mesh.loops) * 2, dtype=np.float32)
    mesh.uv_layers[0].data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    count = len(mesh.loop_triangles)
    tri_verts = np.empty(count * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('vertices', tri_verts)
    tri_loops = np.empty(count * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('loops', tri_loops)
    centres = co[tri_verts.reshape(-1, 3)].mean(axis=1)
    near = np.array([tree.find_nearest(Vector(c.tolist()), 0.04)[0] is not None for c in centres])
    cx = heads['Head'].x
    side = centres[:, 0] - cx
    groups = dict(neckline=near & (centres[:, 2] > heads['Neck'].z - 0.12) & (np.abs(side) < 0.13),
                  sleeve_a=near & (side >= 0.13), sleeve_b=near & (side <= -0.13))
    sm = nlv.smoothstep
    lifted = {}
    for name, tris in groups.items():
        if tris.sum() < 10:
            continue
        loops = tri_loops.reshape(-1, 3)[tris].ravel()
        px = uv[loops] * BODY_SIZE
        x0, y0 = max(int(px[:, 0].min()) - 24, 0), max(int(px[:, 1].min()) - 24, 0)
        x1, y1 = min(int(px[:, 0].max()) + 25, BODY_SIZE), min(int(px[:, 1].max()) + 25, BODY_SIZE)
        pos, _ = raster_window(body, BODY_SIZE, (x0, y0, x1, y1), lambda c, t=tris: t)
        valid = np.isfinite(pos[:, :, 0])
        rgb = albedo[y0:y1, x0:x1, :3].copy()
        low = np.nan_to_num(norm_blur(rgb, valid, 3))
        low_l = low @ LUMA
        # The band: much darker than the lighter skin around it (wide: the band is up to 150 px wide; measured again
        # without the band), in one piece (opened: no pores, freckles or small moles).
        bright = valid & (low_l > np.percentile(low_l[valid], 35))
        band = np.zeros_like(valid)
        for _ in range(2):
            ref = np.nan_to_num(norm_blur(low_l, bright & ~band, 120), nan=1.0)
            band = valid & (low_l < 0.8 * ref)
            band = dilate(erode(band, 4), 4) & valid
        if band.sum() < 50:
            continue
        region = dilate(band, 12) & valid
        known = valid & ~dilate(band, 6)
        expect = harmonic_fill(low, known, region)
        q = low_l / np.maximum(expect @ LUMA, 1e-4)
        # (up to a little darker than expected: the thin painted crease along the band's edge goes too)
        w = (sm(0.97, 0.84, q) * region)[..., None]
        gain = np.clip(expect / np.maximum(low, 1e-4), 1.0, 3.0)
        out = np.clip(rgb * (1.0 + (gain - 1.0) * w), 0.0, 1.0)
        albedo[y0:y1, x0:x1, :3] = np.where(valid[..., None], out, rgb)
        lifted[name] = dict(window=[x0, y0, x1, y1], band=int(band.sum()),
                            mean_gain=[round(float(g), 3) for g in gain[band].mean(axis=0)])
        log(f'cloth shadow {name}: {int(band.sum())} texels lifted (mean gain {lifted[name]["mean_gain"]}), window {x0}, {y0} to {x1}, {y1}')
        if debug_dir:
            marked = rgb.copy()
            marked[~valid] *= 0.35
            marked[band] = marked[band] * 0.5 + np.array([0.0, 1.0, 0.0]) * 0.5
            save_debug(debug_dir, f'cloth_{name}', np.concatenate([marked, albedo[y0:y1, x0:x1, :3]], axis=0))
    report['cloth_shadow'] = lifted


def inpaint(rgb, holes, known, donors, valid):
    """Fills the holes from the known texels around them (a smooth surface through their edge) plus the fine detail
    (pores) of smooth donor texels at a fixed offset. Returns (rgb, number of texels that got detail)."""
    base = harmonic_fill(np.nan_to_num(norm_blur(rgb, known, 4)), known, holes, factor=2)
    detail = rgb - np.nan_to_num(norm_blur(rgb, valid, 3))
    donors = donors & (np.abs(detail).max(axis=2) < 0.05)
    filled = np.zeros(holes.shape, dtype=bool)
    noise = np.zeros_like(rgb)
    hh, ww = holes.shape
    for dy, dx in ((0, 40), (0, -40), (40, 0), (-40, 0), (60, 60), (-60, -60), (60, -60), (-60, 60), (0, 90), (0, -90),
                   (90, 0), (-90, 0)):
        ys, xs = np.nonzero(holes & ~filled)
        sy, sx = ys + dy, xs + dx
        ok = (sy >= 0) & (sy < hh) & (sx >= 0) & (sx < ww)
        ys, xs, sy, sx = ys[ok], xs[ok], sy[ok], sx[ok]
        good = donors[sy, sx]
        noise[ys[good], xs[good]] = detail[sy[good], sx[good]]
        filled[ys[good], xs[good]] = True
    edge = box(holes.astype(np.float32), 1)[..., None]
    out = np.where(holes[..., None], base + 0.9 * noise, rgb) * edge + rgb * (1.0 - edge)  # a soft edge of 1 texel
    return out, int(filled.sum())


def ear_mask(rgb, pos, valid, head):
    """The ears: their very red inner parts at the side of the head, grown over the red skin connected to them (so red
    skin elsewhere on the side of the head and the neck is not an ear)."""
    px, py, pz = pos[:, :, 0], pos[:, :, 1], pos[:, :, 2]
    red = np.nan_to_num(norm_blur(rgb[:, :, 0] - rgb[:, :, 1], valid, 4))
    lum = rgb @ LUMA
    side = valid & (np.abs(np.nan_to_num(px) - head.x) > 0.055) & (np.nan_to_num(py) > head.y - 0.04) \
        & (np.nan_to_num(pz) > head.z - 0.04) & (np.nan_to_num(pz) < head.z + 0.12)
    allowed = side & (red > EAR_RED)
    grown = allowed & (red > EAR_CORE_RED) & (lum < 0.5)
    for _ in range(400):
        more = dilate(grown, 2) & allowed
        if np.array_equal(more, grown):
            break
        grown = more
    return grown


def enclosed(barrier, factor=4):
    """The pixels that barrier encloses: not reachable from the border of the image without crossing it (worked out on
    a grid factor times coarser, where a cell with any barrier pixel is barrier, so small gaps close)."""
    h, w = barrier.shape
    hs, ws = (h + factor - 1) // factor, (w + factor - 1) // factor
    b = np.pad(barrier, ((0, hs * factor - h), (0, ws * factor - w))).reshape(hs, factor, ws, factor).any(axis=(1, 3))
    reach = np.zeros_like(b)
    reach[0, :] = reach[-1, :] = True
    reach[:, 0] = reach[:, -1] = True
    reach &= ~b
    while True:
        grown = reach.copy()
        grown[1:] |= reach[:-1]
        grown[:-1] |= reach[1:]
        grown[:, 1:] |= reach[:, :-1]
        grown[:, :-1] |= reach[:, 1:]
        grown &= ~b
        if np.array_equal(grown, reach):
            break
        reach = grown
    inside = ~reach & ~b
    return np.repeat(np.repeat(inside, factor, axis=0), factor, axis=1)[:h, :w]


def nose_tip(body, head):
    co = np.array([v.co[:] for v in body.data.vertices])
    front = co[(co[:, 2] > head.z) & (np.abs(co[:, 0] - head.x) < 0.03)]
    return Vector(front[np.argmin(front[:, 1])].tolist())


def face_landmarks(pos, lips, ear, eyes, heads, parts):
    """Measured on him: the eyes, the brows above them, the nose tip, the mouth, the chin and the ears (source
    coordinates)."""
    head = heads['Head']
    ep = pos[ear & np.isfinite(pos[:, :, 0])]
    if len(ep) < 200:
        raise SystemExit(f'the ears were not found in the skin texture ({len(ep)} texels)')
    body = np.array([v.co[:] for v in parts['Body'].data.vertices])
    front = body[(body[:, 2] > head.z) & (np.abs(body[:, 0] - head.x) < 0.03)]
    nose = front[np.argmin(front[:, 1])]
    lp = pos[lips & np.isfinite(pos[:, :, 0])]
    mouth_z = float(lp[:, 2].mean()) if len(lp) > 20 else float(nose[2] - 0.03)
    mid = body[(np.abs(body[:, 0] - head.x) < 0.006) & (body[:, 2] < mouth_z - 0.012) & (body[:, 2] > head.z - 0.06)
               & (body[:, 1] < head.y - 0.03)]
    chin = mid[np.argmin(mid[:, 1])] if len(mid) else np.array([head.x, nose[1] + 0.02, mouth_z - 0.035])
    eye_top = [float(np.array([v.co[:] for v in parts['Eyes'].data.vertices if (v.co.x > head.x) == (e.x > head.x)])[:, 2].max())
               for e in eyes]
    lm = dict(cx=float(head.x), nose=nose.tolist(), mouth_z=mouth_z, chin=chin.tolist(),
              eyes=[list(e) for e in eyes], eye_top=eye_top, head=list(head),
              ear_top=float(np.percentile(ep[:, 2], 97)), ear_bottom=float(np.percentile(ep[:, 2], 3)),
              ear_front=float(np.percentile(ep[:, 1], 3)), ear_back=float(np.percentile(ep[:, 1], 97)),
              ear_x=float(np.median(np.abs(ep[:, 0] - head.x))))
    log(f'landmarks: nose {np.round(nose, 3).tolist()}, mouth z {mouth_z:.3f} ({len(lp)} lip texels), '
        f'chin {np.round(chin, 3).tolist()}, eye tops {np.round(eye_top, 3).tolist()}, ears z {lm["ear_bottom"]:.3f} to '
        f'{lm["ear_top"]:.3f}, y {lm["ear_front"]:.3f} to {lm["ear_back"]:.3f}')
    return lm


def soften_lid_rims(albedo, pos, window, lm, debug_dir, report):
    """Liam's Blink shape pulls the upper lid down over the eye: the thin band of the texture along the top of each eye
    opening (dark, it shades into the socket) and the top of the opening itself (the inside of the lid) stretch over the
    whole closed lid, which looked like a dark smudge. The band is lifted most of the way to the lid skin above it and
    the top of the opening to a darker lid colour; the lower lid and the eye corners keep their shade. Changes albedo in
    place (both looks: the woman's skin is made from it)."""
    x0, y0, x1, y1 = window
    rgb = albedo[y0:y1, x0:x1, :3].copy()
    valid = np.isfinite(pos[:, :, 0])
    p = np.nan_to_num(pos)
    x, y, z = p[:, :, 0], p[:, :, 1], p[:, :, 2]
    lum = rgb @ LUMA
    sm = nlv.smoothstep
    changed = 0
    marks = []
    for e in lm['eyes']:
        near_eye = valid & (np.abs(x - e[0]) < 0.022) & (np.abs(z - e[2]) < 0.016) & (y < e[1] + 0.02)
        opening = near_eye & (lum < 0.15)
        if opening.sum() < 50:
            continue
        upper = near_eye & (z > e[2] + 0.001)
        band = dilate(opening, 7) & ~opening & upper
        known = upper & ~dilate(opening, 10)
        region = dilate(opening, 9) & near_eye & (z > e[2] - 0.002)
        expect = harmonic_fill(np.nan_to_num(norm_blur(rgb, known, 3)), known, region)
        # Strongest in the middle of the lid, less toward the corners (they stay a little darker, as a real eye).
        middle = sm(0.016, 0.006, np.abs(x - e[0]))
        w_band = (0.75 * middle * band)[..., None]
        top_of_opening = opening & (z > e[2] + 0.002)
        w_open = (0.6 * middle * top_of_opening)[..., None]
        rgb = rgb + (expect - rgb) * w_band + (expect * 0.55 - rgb) * w_open
        changed += int(band.sum() + top_of_opening.sum())
        marks.append((band, top_of_opening))
    albedo[y0:y1, x0:x1, :3] = np.where(valid[..., None], np.clip(rgb, 0.0, 1.0), albedo[y0:y1, x0:x1, :3])
    report['lid_rims'] = dict(texels=changed)
    log(f'lid rims: {changed} texels lifted (the closed lids)')
    if debug_dir and marks:
        overlay = albedo[y0:y1, x0:x1, :3].copy()
        for band, top_of_opening in marks:
            overlay[band] = overlay[band] * 0.6 + np.array([0.0, 1.0, 0.0]) * 0.4
            overlay[top_of_opening] = overlay[top_of_opening] * 0.6 + np.array([1.0, 0.0, 1.0]) * 0.4
        save_debug(debug_dir, 'lid_rims', np.concatenate([overlay, albedo[y0:y1, x0:x1, :3]], axis=0))


# sRGB: the dark red of an open mouth (still red enough for nurse_face, which finds the lips by their red).
MOUTH_INSIDE = np.array([0.28, 0.06, 0.065], dtype=np.float32)


def darken_mouth_inside(albedo, pos, window, lm, debug_dir, report):
    """The inside of the lips (the dark band between them in the texture, with a few light streaks) shows only when the
    mouth opens, and then MouthOpen stretches it over the opening. It is made an even dark mouth colour, a little
    lighter toward the lips, so the open mouth reads as a mouth and not as a lit membrane. Changes albedo in place;
    returns the darkened texels (window) for the specular map: without the lips' shine there."""
    x0, y0, x1, y1 = window
    rgb = albedo[y0:y1, x0:x1, :3].copy()
    valid = np.isfinite(pos[:, :, 0])
    p = np.nan_to_num(pos)
    x, z = p[:, :, 0], p[:, :, 2]
    near = valid & (np.abs(x - lm['cx']) < 0.035) & (np.abs(z - lm['mouth_z']) < 0.012)
    dark = near & (rgb @ LUMA < 0.3)
    band = np.zeros_like(dark)
    for col in np.nonzero(dark.sum(axis=0) >= 3)[0]:
        rows = np.nonzero(dark[:, col])[0]
        band[rows.min():rows.max() + 1, col] = True  # (the light streaks inside the band too)
    band &= near
    # The whole band up to a soft edge of a few texels (MouthOpen stretches the texels at its edges the most), but not
    # the thin corners of the mouth, which show with the mouth closed.
    a = np.abs(x - lm['cx'])
    reach = np.percentile(a[band], 98) if band.any() else 0.0
    w = nlv.smoothstep(0.2, 0.6, box(band.astype(np.float32), 2)) * band * nlv.smoothstep(0.92 * reach, 0.6 * reach, a)
    rgb = rgb + (MOUTH_INSIDE - rgb) * (0.85 * w)[..., None]
    albedo[y0:y1, x0:x1, :3] = np.where(valid[..., None], np.clip(rgb, 0.0, 1.0), albedo[y0:y1, x0:x1, :3])
    report['mouth_inside'] = dict(texels=int(band.sum()))
    log(f'mouth inside: {int(band.sum())} texels darkened')
    if debug_dir:
        save_debug(debug_dir, 'mouth_inside', albedo[y0:y1, x0:x1, :3])
    return w > 0.5


def feminize_skin(albedo, pos, lips, window, lm, debug_dir):
    """Her face: no stubble and no beard shadow, thinner and lighter brows, a little make-up (lash line, lids, cheeks,
    lips). Returns a copy of albedo."""
    out = albedo.copy()
    x0, y0, x1, y1 = window
    rgb = out[y0:y1, x0:x1, :3].astype(np.float32).copy()
    valid = np.isfinite(pos[:, :, 0])
    p = np.nan_to_num(pos)
    x, y, z = p[:, :, 0], p[:, :, 1], p[:, :, 2]
    cx, head = lm['cx'], lm['head']
    sm = nlv.smoothstep
    eye_z = (lm['eyes'][0][2] + lm['eyes'][1][2]) / 2.0
    lum = rgb @ LUMA
    dark = valid & (lum < 0.15)
    # Stubble: the jaw, the chin, the upper lip, the cheeks below the cheekbones, the sideburns and the front of the neck.
    low = sm(eye_z - 0.018, eye_z - 0.04, z)
    side = sm(eye_z + 0.012, eye_z - 0.005, z) * sm(0.045, 0.06, np.abs(x - cx))
    beard = np.clip(np.maximum(low, side), 0.0, 1.0) * sm(head[1] + 0.05, head[1] + 0.02, y) * valid
    beard *= ~dilate(lips, 2) & ~dilate(dark, 2)
    smooth = np.nan_to_num(norm_blur(rgb, valid & ~dark, 3))
    rgb = rgb + (smooth - rgb) * (0.85 * beard)[..., None]
    # The beard shadow: the colour of the lower face (a smooth average) halfway to the colour of her cheekbones.
    cheek = valid & ~dark & (z > eye_z - 0.035) & (z < eye_z - 0.012) & (np.abs(x - cx) > 0.02) & (np.abs(x - cx) < 0.05) \
        & (y < head[1] - 0.05)
    tone = rgb[cheek].mean(axis=0)
    face_only = beard * sm(lm['chin'][2] - 0.025, lm['chin'][2] + 0.005, z)
    lowpass = np.nan_to_num(norm_blur(rgb, valid & ~dilate(lips, 3) & ~dark, 16))
    rgb = rgb + (tone - lowpass) * (0.7 * face_only)[..., None]
    # Brows: his are taken out (filled from the skin around them) and hers painted along the same line: thinner, with an
    # arch two thirds out and a fine tail, in a brown that goes with her hair.
    a = np.abs(x - cx)
    brow_debug = []
    opening = np.zeros_like(valid)
    for e in lm['eyes']:
        opening |= dark & (np.abs(x - e[0]) < 0.017) & (z > e[2] - 0.012) & (z < e[2] + 0.009) & (y < e[1] + 0.02)
    for e, top in zip(lm['eyes'], lm['eye_top']):
        side = (x - cx) * (e[0] - cx) > 0
        # (his brow reaches down to about the top of the eyeball: the zone starts just above the eye opening)
        zone = valid & side & (np.abs(x - e[0]) < 0.036) & (z > e[2] + 0.006) & (z < top + 0.032) & (y < e[1] + 0.03) \
            & ~dilate(opening, 6)
        hair = zone & (lum < np.nan_to_num(norm_blur(lum, zone & (lum > 0.35), 10), nan=1.0) * 0.82)
        if hair.sum() < 30:
            continue
        ha, hz = a[hair], z[hair]
        a0, a1 = np.percentile(ha, 2), np.percentile(ha, 98)
        edges = np.linspace(a0, a1, 9)
        mids, lows, highs = [], [], []
        for lo, hi in zip(edges[:-1], edges[1:]):
            sel = (ha >= lo) & (ha < hi)
            if sel.sum() > 5:
                mids.append((lo + hi) / 2.0)
                lows.append(float(np.percentile(hz[sel], 4)))
                highs.append(float(np.percentile(hz[sel], 96)))
        # Smooth lines through his lowest and highest hairs (a parabola each).
        low = np.polyval(np.polyfit(mids, lows, 2), np.clip(a, a0, a1))
        high = np.polyval(np.polyfit(mids, highs, 2), np.clip(a, a0, a1))
        # His whole brow, from a little under its lowest hairs to a little over its highest.
        band = zone & (a > a0 - 0.003) & (a < a1 + 0.004) & (z > low - 0.003) & (z < high + 0.003)
        holes = dilate(band, 2) & valid & side & ~opening
        known = valid & ~holes & ~opening
        donors = known & (lum > 0.35) & (z > top + 0.025)
        rgb, _ = inpaint(rgb, holes, known, donors, valid)
        t = (a - a0) / max(a1 - a0, 1e-6)
        width = np.interp(t, [0.0, 0.12, 0.5, 0.75, 1.0], [0.0028, 0.0038, 0.0034, 0.0024, 0.0009])
        # Her line: straight from where his lowest hairs are at the inner end to where they are at the outer end (no dip
        # at the inner end), with the arch on it.
        base = lows[0] + (lows[-1] - lows[0]) * np.clip(t, 0.0, 1.0)
        centre = base + 0.0015 + width / 2.0 + np.interp(t, [0.0, 0.35, 0.68, 0.9, 1.0], [0.0, 0.0014, 0.0024, 0.0013, -0.0006])
        d = np.abs(z - centre) / (width / 2.0)
        strands = 0.6 * value_noise(a / 0.0016, (z - centre) / 0.00045, 11) + 0.4 * value_noise(a / 0.004, (z - centre) / 0.001, 12)
        alpha = sm(1.15, 0.55, d + 0.35 * (strands - 0.5)) * sm(-0.06, 0.06, t) * sm(1.04, 0.96, t) * side * valid
        colour = HAIR_COLOUR * 0.72 * (0.75 + 0.5 * strands)[..., None]
        k = (0.82 * alpha)[..., None]
        rgb = rgb * (1.0 - k) + colour * k
        log(f'brow at x {e[0]:+.3f}: {int(hair.sum())} hair texels, from {a0:.3f} to {a1:.3f} m out, his lowest hairs '
            f'{min(lows):.3f} to {max(lows):.3f}, highest {min(highs):.3f} to {max(highs):.3f}, {int(holes.sum())} texels '
            f'filled, hers {int((alpha > 0.5).sum())} texels')
        if debug_dir:
            brow_debug.append((holes, alpha))
    if debug_dir and brow_debug:
        overlay = out[y0:y1, x0:x1, :3].copy()
        for holes, alpha in brow_debug:
            overlay[holes] = overlay[holes] * 0.5 + np.array([0.0, 1.0, 0.0]) * 0.5
            overlay[alpha > 0.5] = np.array([1.0, 0.0, 0.0])
        save_debug(debug_dir, 'brows', overlay)
    # Make-up: a soft lash line along the top of each eye opening (light: Blink stretches this band over the closed lid)
    # and a little colour on the lids above it.
    for e, top in zip(lm['eyes'], lm['eye_top']):
        near_eye = valid & (np.abs(x - e[0]) < 0.022) & (np.abs(z - e[2]) < 0.016) & (y < e[1] + 0.02)
        opening = near_eye & dark
        if opening.sum() < 50:
            continue
        rim = (box(opening.astype(np.float32), 4) > 0.02) & ~opening & near_eye & (z > e[2] + 0.001)
        line = box(rim.astype(np.float32), 1) * sm(e[2], e[2] + 0.004, z)
        rgb *= (1.0 - 0.25 * line)[..., None]
        lid = valid & ~opening & (np.abs(x - e[0]) < 0.02) & (z > e[2]) & (z < top + 0.006) & (y < e[1] + 0.02)
        w = box(lid.astype(np.float32), 5) * sm(top + 0.008, top - 0.002, z)
        rgb *= 1.0 - np.stack([0.06 * w, 0.11 * w, 0.08 * w], axis=2)
    # Cheeks and lips.
    for s in (-1.0, 1.0):
        centre = np.array([cx + s * 0.042, lm['nose'][1] + 0.035, eye_z - 0.034])
        d2 = ((x - centre[0]) / 0.026) ** 2 + ((z - centre[2]) / 0.02) ** 2
        w = nlv.bump(d2) * (y < head[1]) * valid
        rgb *= (1.0 - np.stack([0.0 * w, 0.09 * w, 0.075 * w], axis=2))
    soft_lips = box(lips.astype(np.float32), 1)[..., None]
    rgb = rgb * (1.0 - soft_lips) + rgb * np.array([1.0, 0.82, 0.86], dtype=np.float32) * soft_lips
    # Smoother skin (less of his pores and blemishes), not on the lips, the brows or the eye openings.
    keep = dilate(lips, 2) | dilate(opening, 3)
    for e, top in zip(lm['eyes'], lm['eye_top']):
        keep |= valid & (np.abs(x - e[0]) < 0.04) & (z > e[2] + 0.006) & (z < top + 0.03)
    soft = np.nan_to_num(norm_blur(rgb, valid & ~keep, 2))
    k = (0.35 * (valid & ~keep) * sm(head[1] + 0.05, head[1] + 0.02, y))[..., None]
    rgb = rgb + (soft - rgb) * k
    out[y0:y1, x0:x1, :3] = np.clip(rgb, 0.0, 1.0)
    save_debug(debug_dir, 'skin_female', out[y0:y1, x0:x1, :3])
    return out


HAIR_COLOUR = np.array([0.30, 0.20, 0.13], dtype=np.float32)  # sRGB, medium brown
BUN_RADII = (0.042, 0.026, 0.03)  # m: wide (x), out of the head (y), high (z)
BUN_TEXTURE = (320, 176)  # px: the rectangle of the body texture that the bun uses (around it, pole to pole)


def value_noise(u, v, seed, period=None):
    """Smooth 2D value noise in [0, 1] on a unit grid (hashed corners); with period, it repeats every period cells in u."""
    iu, iv = np.floor(u).astype(np.int64), np.floor(v).astype(np.int64)
    fu, fv = u - iu, v - iv

    def corner(a, b):
        if period:
            a = a % period
        n = (a * 374761393 + b * 668265263 + seed * 2246822519) & 0xFFFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
        return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

    su, sv = fu * fu * (3.0 - 2.0 * fu), fv * fv * (3.0 - 2.0 * fv)
    top = corner(iu, iv) * (1.0 - su) + corner(iu + 1, iv) * su
    bottom = corner(iu, iv + 1) * (1.0 - su) + corner(iu + 1, iv + 1) * su
    return top * (1.0 - sv) + bottom * sv


def cap_edge(hat, cx, cy, bins=72):
    """The height of the lower edge of the cap around the head: a function of the angle around the head (0 in front,
    plus or minus pi at the back; atan2(x - cx, cy - y))."""
    co = np.array([v.co[:] for v in hat.data.vertices])
    theta = np.arctan2(co[:, 0] - cx, cy - co[:, 1])
    index = np.floor((theta + np.pi) / (2.0 * np.pi) * bins).astype(int) % bins
    centres = -np.pi + (np.arange(bins) + 0.5) * 2.0 * np.pi / bins
    lowest = np.array([co[index == b, 2].min() if (index == b).any() else np.nan for b in range(bins)])
    have = np.isfinite(lowest)
    lowest = np.interp(centres, centres[have], lowest[have], period=2.0 * np.pi)
    smooth = (np.roll(lowest, 1) + 2.0 * lowest + np.roll(lowest, -1)) / 4.0
    return lambda t: np.interp(t, centres, smooth, period=2.0 * np.pi)


def hairline(theta, edge, lm, cy):
    """Her hairline (a height) at these angles around the head: just under the cap at the forehead, lower at the temples,
    around the ear and down to the nape at the back."""
    t = np.abs(theta)
    top, bottom, ex = lm['ear_top'], lm['ear_bottom'], lm['ear_x']
    front, back = np.arctan2(ex, cy - lm['ear_front']), np.arctan2(ex, cy - lm['ear_back'])
    under_cap = edge(theta) - np.interp(t, [0.0, 0.6, 1.1, np.pi], [0.007, 0.012, 0.025, 0.025])
    floor = np.interp(t, [0.0, front - 0.2, front - 0.03, front + 0.08, back + 0.05, back + 0.65, np.pi],
                      [9.0, top + 0.012, top - 0.002, top - 0.01, bottom - 0.004, bottom - 0.012, bottom - 0.018])
    return np.minimum(under_cap, floor)


def paint_hair(albedo, body, hat, heads, lm, debug_dir, others=()):
    """Her hair, pulled back under the cap: painted on the scalp from just under the cap (a little at the forehead, more
    at the temples) around the ears and down to the nape, in strands that run toward the bun at the back of her head.
    Changes albedo in place."""
    head = heads['Head']
    keep = lambda c: c[:, 2] > head.z - 0.10
    mesh = body.data
    uv = mesh.uv_layers[0].data
    loops = [l for poly in mesh.polygons if poly.center.z > head.z - 0.10 for l in poly.loop_indices]
    coords = np.array([uv[i].uv[:] for i in loops]) * BODY_SIZE
    x0, y0 = max(int(coords[:, 0].min()) - 8, 0), max(int(coords[:, 1].min()) - 8, 0)
    x1, y1 = min(int(coords[:, 0].max()) + 9, BODY_SIZE), min(int(coords[:, 1].max()) + 9, BODY_SIZE)
    pos, _ = raster_window(body, BODY_SIZE, (x0, y0, x1, y1), keep)
    valid = np.isfinite(pos[:, :, 0])
    p = np.nan_to_num(pos)
    x, y, z = p[:, :, 0], p[:, :, 1], p[:, :, 2]
    cx = lm['cx']
    rgb = albedo[y0:y1, x0:x1, :3].astype(np.float32).copy()
    ear = dilate(ear_mask(rgb, pos, valid, head), 3)
    edge = cap_edge(hat, cx, head.y)
    theta = np.arctan2(x - cx, head.y - y)
    hair = valid & (z > hairline(theta, edge, lm, head.y)) & ~ear
    # Strands: stripes that run toward the bun (constant along each ray from it), in three sizes, and clumps along them.
    d = p - bun_place(body, hat, heads)
    r = np.linalg.norm(d, axis=2)
    phi = np.arctan2(d[:, :, 0], -d[:, :, 1])
    psi = np.arctan2(d[:, :, 2], np.hypot(d[:, :, 0], d[:, :, 1]))
    fine = (0.5 * value_noise(phi / 0.0035, psi / 0.0035, 1) + 0.3 * value_noise(phi / 0.009, psi / 0.009, 2)
            + 0.2 * value_noise(phi / 0.03, psi / 0.03, 3))
    clumps = value_noise(phi / 0.02 + r / 0.03, psi / 0.02, 4)
    shade = 0.5 + 0.85 * fine * (0.7 + 0.6 * clumps)
    colour = HAIR_COLOUR * shade[..., None]
    # A soft hairline with single strands: the mask blurred (over the island only, so it does not fade at the seams),
    # cut by the stripes.
    soft = np.nan_to_num(norm_blur(hair.astype(np.float32), valid, 7))
    alpha = np.clip((soft - 0.5) * 2.6 + 0.5 + 0.7 * (fine - 0.5), 0.0, 1.0) * valid
    alpha *= ~ear
    rgb = rgb * (1.0 - alpha[..., None]) + colour * alpha[..., None]
    # Bleed: the texels just outside the UV islands next to her hair get its colour too, so the seams at the back of the
    # head do not show a light line (filtering mixes them in).
    full = valid & (alpha > 0.9)
    used = np.zeros_like(valid)
    for obj in [body] + list(others):
        o, _ = raster_window(obj, BODY_SIZE, (x0, y0, x1, y1), lambda c: np.ones(len(c), dtype=bool))
        used |= np.isfinite(o[:, :, 0])
    bleed = ~used & dilate(full, 8)
    near_hair = norm_blur(rgb, full, 8)
    rgb = np.where((bleed & np.isfinite(near_hair[:, :, 0]))[..., None], np.nan_to_num(near_hair), rgb)
    albedo[y0:y1, x0:x1, :3] = np.clip(rgb, 0.0, 1.0)
    log(f'hair: {int((alpha > 0.5).sum())} texels (window {x0}, {y0} to {x1}, {y1})')
    if debug_dir:
        save_debug(debug_dir, 'hair', albedo[y0:y1, x0:x1, :3])


# ---- Her bun -------------------------------------------------------------------------------------------------------------

def bun_place(body, hat, heads):
    """The centre of her bun: at the back of the head, its top just under the lower edge of the cap, half in the head."""
    head = heads['Head']
    edge = cap_edge(hat, head.x, head.y)
    rx, ry, rz = BUN_RADII
    zb = float(edge(np.pi)) - rz + 0.002
    co = np.array([v.co[:] for v in body.data.vertices])
    back = co[(co[:, 1] > head.y) & (np.abs(co[:, 0] - head.x) < 0.03) & (np.abs(co[:, 2] - zb) < 0.02)]
    if not len(back):
        raise SystemExit('the back of the head was not found (for the bun)')
    return np.array([head.x, float(back[:, 1].max()) + 0.4 * ry, zb])


def free_rect(objects, size, w, h, near):
    """The corner (x, y; Blender's pixel rows, from the bottom) of a w x h pixel rectangle in a texture of this size that
    no UV triangle of these objects uses (with a margin of 8 pixels), the one nearest to near; None if there is none."""
    f = 4
    small = size // f
    used = dilate(uv_mask(objects, small), 2)
    sw, sh = -(-w // f), -(-h // f)
    table = np.zeros((small + 1, small + 1), dtype=np.int64)
    table[1:, 1:] = used.astype(np.int64).cumsum(axis=0).cumsum(axis=1)
    total = table[sh:, sw:] - table[:-sh, sw:] - table[sh:, :-sw] + table[:-sh, :-sw]
    ys, xs = np.nonzero(total == 0)
    if not len(ys):
        return None
    i = int(np.argmin((xs * f - near[0]) ** 2 + (ys * f - near[1]) ** 2))
    return int(xs[i] * f), int(ys[i] * f)


def paint_bun(albedo, normal, corner):
    """The bun's texture in its rectangle: strands that wind around it (along u, its longitude; seamless there), a
    little darker where it meets the head (v = 0). A flat normal there in the shared normal map."""
    x0, y0 = corner
    w, h = BUN_TEXTURE
    v, u = np.mgrid[0:h, 0:w].astype(np.float64)
    u, v = u / w, v / h
    a = (0.55 * value_noise(u * 40, v * 60, 21, period=40) + 0.3 * value_noise(u * 12, v * 22, 22, period=12)
         + 0.15 * value_noise(u * 4, v * 7, 23, period=4))
    shade = (0.5 + 0.85 * a) * (0.7 + 0.3 * nlv.smoothstep(0.0, 0.3, v))
    albedo[y0:y0 + h, x0:x0 + w, :3] = HAIR_COLOUR * shade[..., None]
    normal[y0:y0 + h, x0:x0 + w, :3] = np.array([0.5, 0.5, 1.0], dtype=np.float32)


def make_bun(parts, heads, square):
    """Her bun: a flattened sphere at the back of her head under the cap, on the head bone, textured from its square."""
    centre = bun_place(parts['Body'], parts['Hat'], heads)
    rx, ry, rz = BUN_RADII
    mesh = bpy.data.meshes.new('Bun')
    bm = bmesh.new()
    layer = bm.loops.layers.uv.new(parts['Body'].data.uv_layers[0].name)
    bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=9, radius=1.0, calc_uvs=True)
    for vert in bm.verts:
        x, y, z = vert.co
        vert.co = Vector((centre[0] + x * rx, centre[1] + z * ry, centre[2] - y * rz))  # its poles along y, out of the head
    x0, y0 = square
    tw, th = BUN_TEXTURE
    pad = 4
    for face in bm.faces:
        face.smooth = True
        for loop in face.loops:
            u, w = loop[layer].uv
            loop[layer].uv = ((x0 + pad + u * (tw - 2 * pad)) / BODY_SIZE, (y0 + pad + w * (th - 2 * pad)) / BODY_SIZE)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new('Bun', mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.vertex_groups.new(name=PREFIX + 'Head').add(list(range(len(mesh.vertices))), 1.0, 'REPLACE')
    log(f'bun: centre {np.round(centre, 3).tolist()}, {len(mesh.polygons)} faces')
    return obj


# ---- Textures ------------------------------------------------------------------------------------------------------------

def build_textures(work, out_dir, parts, heads, mask, eyes, report, debug_dir):
    tex = lambda tile, kind: os.path.join(work, TEXTURE.format(tile, kind))
    albedo = lod.image_pixels(tex(1001, 'Diffuse'))
    if albedo.shape[:2] != (BODY_SIZE, BODY_SIZE):
        raise SystemExit(f'the body texture is {albedo.shape[1]} px, expected {BODY_SIZE}')
    original_alpha = albedo[:, :, 3].copy()
    window = face_window(parts['Body'], heads)
    pos, lips, ear = repair_skin(albedo, parts['Body'], mask, heads, window, debug_dir, report)
    lift_cloth_shadow(albedo, parts['Body'], parts['Top'], heads, debug_dir, report)
    lm = face_landmarks(pos, lips, ear, eyes, heads, parts)
    soften_lid_rims(albedo, pos, window, lm, debug_dir, report)
    mouth_inside = darken_mouth_inside(albedo, pos, window, lm, debug_dir, report)
    female = feminize_skin(albedo, pos, lips, window, lm, debug_dir)
    paint_hair(female, parts['Body'], parts['Hat'], heads, lm, debug_dir,
               others=[parts[p] for p in ('Eyes', 'Top', 'Bottom', 'Lashes')])
    # Her bun's texture: in a rectangle of the body texture that no mesh uses (the eyelashes get their own texture, so
    # their old place is free too), near the head.
    bun_square = free_rect([parts[p] for p in ('Body', 'Eyes', 'Top', 'Bottom')], BODY_SIZE, *BUN_TEXTURE, near=(3000, 3900))
    if bun_square is None:
        raise SystemExit(f'no free rectangle of {BUN_TEXTURE} px in the body texture for the bun')
    normal = lod.image_pixels(tex(1001, 'Normal'))
    paint_bun(female, normal, bun_square)
    log(f'bun texture: {BUN_TEXTURE} px at {bun_square} (pixels, from the bottom left)')
    albedo[:, :, 3] = 1.0
    female[:, :, 3] = 1.0
    names = dict(body=f'{FILE}_Male_Albedo.jpg', female_skin=f'{FILE}_Female_Skin.jpg', body_normal=f'{FILE}_Body_Normal.jpg',
                 body_specgloss=f'{FILE}_Body_SpecGloss.png', gear=f'{FILE}_Gear_Albedo.jpg',
                 gear_normal=f'{FILE}_Gear_Normal.jpg', gear_specgloss=f'{FILE}_Gear_SpecGloss.png', lashes=f'{FILE}_Lashes.png')
    nlv.save_image(albedo, os.path.join(out_dir, names['body']), jpeg=True, quality=92)
    nlv.save_image(female, os.path.join(out_dir, names['female_skin']), jpeg=True, quality=92)
    nlv.save_image(normal, os.path.join(out_dir, names['body_normal']), jpeg=True, quality=95)
    gear = lod.image_pixels(tex(1002, 'Diffuse'))
    gear[:, :, 3] = 1.0
    nlv.save_image(gear, os.path.join(out_dir, names['gear']), jpeg=True, quality=92)
    nlv.save_image(lod.image_pixels(tex(1002, 'Normal')), os.path.join(out_dir, names['gear_normal']), jpeg=True, quality=95)

    # Smoothness per region (alpha), the download's specular (RGB).
    s = SPECGLOSS_BODY
    specgloss = np.zeros((s, s, 4), dtype=np.float32)
    specgloss[:, :, :3] = SPECULAR
    specgloss[:, :, 3] = SMOOTHNESS['skin']
    scrubs = uv_mask([parts['Top'], parts['Bottom']], s)
    specgloss[scrubs, 3] = SMOOTHNESS['scrubs']
    specgloss[uv_mask([parts['Eyes']], s), 3] = SMOOTHNESS['eyes']
    lips_full = np.zeros((BODY_SIZE, BODY_SIZE), dtype=bool)
    x0, y0, x1, y1 = window
    lips_full[y0:y1, x0:x1] = lips
    lips_small = lips_full.reshape(s, BODY_SIZE // s, s, BODY_SIZE // s).any(axis=(1, 3))
    specgloss[lips_small, 3] = SMOOTHNESS['lips']
    # The inside of the mouth (darkened above): little shine, or the open mouth shows a light sheen.
    inside_full = np.zeros((BODY_SIZE, BODY_SIZE), dtype=np.float32)
    inside_full[y0:y1, x0:x1] = mouth_inside
    inside_small = inside_full.reshape(s, BODY_SIZE // s, s, BODY_SIZE // s).mean(axis=(1, 3)) > 0.5
    specgloss[inside_small, :3] = SPECULAR * 0.4
    specgloss[inside_small, 3] = SMOOTHNESS['mouth_inside']
    nlv.save_image(specgloss, os.path.join(out_dir, names['body_specgloss']))
    s = SPECGLOSS_GEAR
    specgloss = np.zeros((s, s, 4), dtype=np.float32)
    specgloss[:, :, :3] = SPECULAR
    specgloss[:, :, 3] = SMOOTHNESS['cap']
    specgloss[uv_mask([parts['Shoes']], s), 3] = SMOOTHNESS['shoes']
    nlv.save_image(specgloss, os.path.join(out_dir, names['gear_specgloss']))

    # The eyelashes: their box of the body texture with its alpha, at least at the size of the download.
    lx0, ly0, lx1, ly1 = nlv.uv_box(parts['Lashes'], BODY_SIZE, margin=0.006)
    crop = lod.image_pixels(tex(1001, 'Diffuse'))[ly0:ly1, lx0:lx1].copy()
    crop[:, :, 3] = original_alpha[ly0:ly1, lx0:lx1]
    pad = 4
    lashes = np.zeros((LASHES_SIZE, LASHES_SIZE, 4), dtype=np.float32)
    lashes[pad:LASHES_SIZE - pad, pad:LASHES_SIZE - pad] = lod.resized(crop, LASHES_SIZE - 2 * pad, LASHES_SIZE - 2 * pad)
    nlv.save_image(lashes, os.path.join(out_dir, names['lashes']))
    lashes_box = (lx0 / BODY_SIZE, ly0 / BODY_SIZE, lx1 / BODY_SIZE, ly1 / BODY_SIZE)
    report['textures'] = dict(names, body_size=BODY_SIZE, gear_size=GEAR_SIZE, specgloss=[SPECGLOSS_BODY, SPECGLOSS_GEAR],
                              lashes_size=LASHES_SIZE, lashes_crop_px=[lx1 - lx0, ly1 - ly0], smoothness=SMOOTHNESS,
                              specular=SPECULAR)
    report['textures']['bun_rect_px'] = [bun_square[0], bun_square[1], *BUN_TEXTURE]
    log(f'textures: body {BODY_SIZE}, gear {GEAR_SIZE}, lashes crop {lx1 - lx0} x {ly1 - ly0} px in {LASHES_SIZE}')
    return names, lashes_box, lm, dict(Male=albedo, Female=female), bun_square


def remap_lashes(parts, lashes_box):
    pad = 4 / LASHES_SIZE
    u0, v0, u1, v1 = lashes_box
    layer = parts['Lashes'].data.uv_layers[0].data
    uv = np.empty(len(layer) * 2, dtype=np.float32)
    layer.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2).astype(np.float64)
    uv = np.stack([pad + (uv[:, 0] - u0) / (u1 - u0) * (1 - 2 * pad), pad + (uv[:, 1] - v0) / (v1 - v0) * (1 - 2 * pad)], axis=1)
    layer.foreach_set('uv', uv.astype(np.float32).ravel())


# ---- The woman -----------------------------------------------------------------------------------------------------------

def measure(parts, heads, lm):
    """Where her deformations go, measured on him."""
    cx = lm['cx']
    top = np.array([v.co[:] for v in parts['Top'].data.vertices])
    bottom = np.array([v.co[:] for v in parts['Bottom'].data.vertices])
    body = np.array([v.co[:] for v in parts['Body'].data.vertices])
    mid = top[np.abs(top[:, 0] - cx) < 0.02]
    chest = mid[np.abs(mid[:, 2] - 1.29) < 0.02]
    chest_front, chest_back = float(chest[:, 1].min()), float(chest[:, 1].max())
    seat = bottom[(np.abs(np.abs(bottom[:, 0] - cx) - 0.07) < 0.03) & (np.abs(bottom[:, 2] - 0.93) < 0.02)]
    neck = body[(np.abs(body[:, 2] - 1.50) < 0.012) & (np.abs(body[:, 0] - cx) < 0.06)]
    arm = {}
    for bone in ('Arm', 'ForeArm', 'Hand'):
        l, r = heads['Left' + bone], heads['Right' + bone]
        arm[bone] = (float((abs(l.x - cx) + abs(r.x - cx)) / 2), float((l.y + r.y) / 2), float((l.z + r.z) / 2))
    ref = dict(cx=cx, chest_z=1.29, chest_front=chest_front, chest_mid=(chest_front + chest_back) / 2,
               seat_back=float(seat[:, 1].max()), neck_y=float((neck[:, 1].min() + neck[:, 1].max()) / 2), neck_z=1.50,
               neck_front=float(neck[:, 1].min()),
               arm_x=np.array([arm['Arm'][0], arm['ForeArm'][0], arm['Hand'][0], 1.2]),
               arm_y=np.array([arm['Arm'][1], arm['ForeArm'][1], arm['Hand'][1], arm['Hand'][1]]),
               arm_z=np.array([arm['Arm'][2], arm['ForeArm'][2], arm['Hand'][2], arm['Hand'][2]]),
               hand_x=arm['Hand'][0], head=list(heads['Head']), **{k: lm[k] for k in ('nose', 'mouth_z', 'chin', 'eyes', 'eye_top')})
    log(f'measure: chest front {chest_front:.3f} back {chest_back:.3f}, seat back {ref["seat_back"]:.3f}, '
        f'neck centre y {ref["neck_y"]:.3f}, front {ref["neck_front"]:.3f}, hand x {ref["hand_x"]:.3f}')
    return ref


def female_warp(ref):
    """Her deformation: a function from (N, 3) positions to (N, 3) positions."""
    cx = ref['cx']
    hx, hy, hz = ref['head']
    nose, chin, mouth_z = ref['nose'], ref['chin'], ref['mouth_z']
    brow_z = max(ref['eye_top']) + 0.012
    sm, bump = nlv.smoothstep, nlv.bump

    def warp(points):
        p = np.array(points, dtype=np.float64, copy=True)
        x, y, z = p[:, 0], p[:, 1], p[:, 2]
        ax = np.abs(x - cx)
        s = np.where(x >= cx, 1.0, -1.0)
        # 1. Thinner arms and smaller hands: toward the arm bones (only near the arm), the hand shorter.
        ya = np.interp(ax, ref['arm_x'], ref['arm_y'])
        za = np.interp(ax, ref['arm_x'], ref['arm_z'])
        near = 1.0 - sm(0.09, 0.14, np.abs(z - za))
        f = 1.0 - 0.10 * sm(0.17, 0.24, ax) * (1.0 - sm(0.56, 0.62, ax)) - 0.07 * sm(0.56, 0.62, ax)
        f = 1.0 + (f - 1.0) * near
        y = ya + (y - ya) * f
        z = za + (z - za) * f
        hand = ref['hand_x']
        ax = np.where(ax > hand, hand + (ax - hand) * (1.0 - 0.08 * near), ax)
        # 2. Narrower shoulders: the shoulders and the whole arm move in, the chest narrows with them.
        ax = ax - 0.028 * sm(0.03, 0.16, ax) * sm(1.15, 1.32, z) * (1.0 - sm(1.48, 1.54, z))
        x = cx + s * ax
        # 3. A bust: the front of the scrub top forward (two rounded shapes and the cloth between them; the cloth hangs
        #    from them, so the falloff is longer below). Only what lies in front of the middle of the chest moves.
        below = z < ref['chest_z']
        dz = (z - ref['chest_z']) / np.where(below, 0.12, 0.075)
        shape = np.zeros_like(x)
        for side in (-1.0, 1.0):
            shape = np.maximum(shape, bump(((x - cx - side * 0.085) / 0.075) ** 2 + dz ** 2))
        shape = np.maximum(shape, 0.75 * bump(((x - cx) / 0.06) ** 2 + dz ** 2))
        front = sm(ref['chest_mid'], ref['chest_mid'] - 0.05, y)
        y = y - 0.034 * shape * front
        # 4. A narrower waist, wider hips, a rounder seat.
        torso = 1.0 - sm(0.20, 0.26, ax)
        x = cx + (x - cx) * (1.0 - 0.05 * bump(((z - 1.10) / 0.10) ** 2) * torso)
        x = cx + (x - cx) * (1.0 + 0.07 * bump(((z - 0.93) / 0.13) ** 2) * torso)
        back = sm(ref['seat_back'] - 0.05, ref['seat_back'] - 0.01, y)
        y = y + 0.015 * bump(((z - 0.93) / 0.12) ** 2) * torso * back
        # 5. A thinner neck, without Adam's apple.
        dist = np.sqrt((x - cx) ** 2 + (y - ref['neck_y']) ** 2)
        f = 1.0 - 0.12 * bump(((z - ref['neck_z']) / 0.05) ** 2) * (1.0 - sm(0.055, 0.08, dist))
        x = cx + (x - cx) * f
        y = ref['neck_y'] + (y - ref['neck_y']) * f
        y = y + 0.003 * bump(((x - cx) / 0.02) ** 2 + ((z - 1.505) / 0.02) ** 2) * sm(ref['neck_y'], ref['neck_front'], y)
        # 6. The face: a narrower jaw and a smaller chin, a flatter brow ridge, a smaller nose, fuller lips.
        face = sm(hy + 0.05, hy + 0.02, y)
        jaw = sm(mouth_z + 0.012, mouth_z - 0.012, z) * (1.0 - sm(chin[2] - 0.03, chin[2] - 0.055, z)) * face
        x = cx + (x - cx) * (1.0 - 0.14 * jaw)
        w = bump(((x - cx) / 0.03) ** 2 + ((y - chin[1]) / 0.03) ** 2 + ((z - chin[2]) / 0.025) ** 2)
        x = cx + (x - cx) * (1.0 - 0.12 * w)
        z = z + 0.005 * w
        y = y + 0.003 * w
        ridge = bump(((x - cx) / 0.05) ** 2 + ((z - brow_z) / 0.012) ** 2) * sm(hy - 0.04, hy - 0.07, y)
        y = y + 0.0025 * ridge
        n = np.array([cx, nose[1] + 0.012, nose[2] - 0.004])
        w = bump(((x - n[0]) ** 2 + (y - n[1]) ** 2 + (z - n[2]) ** 2) / 0.028 ** 2)
        x = n[0] + (x - n[0]) * (1.0 - 0.14 * w)
        y = n[1] + (y - n[1]) * (1.0 - 0.14 * w)
        z = n[2] + (z - n[2]) * (1.0 - 0.14 * w)
        w = bump(((x - cx) / 0.03) ** 2 + ((z - mouth_z) / 0.016) ** 2) * sm(nose[1] + 0.045, nose[1] + 0.02, y)
        z = mouth_z + (z - mouth_z) * (1.0 + 0.11 * w)
        y = y - 0.0008 * w
        # 7. A rounder cap at the back over the bun of her hair: only behind the ears and above them.
        w = sm(hy + 0.03, hy + 0.07, y) * sm(hz + 0.065, hz + 0.12, z)
        c = np.array([cx, hy, hz + 0.07])
        d = np.stack([x - c[0], y - c[1], z - c[2]], axis=1)
        d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        x, y, z = x + 0.02 * w * d[:, 0], y + 0.02 * w * d[:, 1], z + 0.02 * w * d[:, 2]
        return np.stack([x, y, z], axis=1)

    return warp


def lengthen_lashes(parts, factor):
    lashes = parts['Lashes'].data
    eyes = np.array([v.co[:] for v in parts['Eyes'].data.vertices])
    for v in lashes.vertices:
        p = np.array(v.co[:])
        root = eyes[np.argmin(((eyes - p) ** 2).sum(axis=1))]
        v.co = Vector(root + (p - root) * factor)
    lashes.update()


# ---- Materials, LODs, export -------------------------------------------------------------------------------------------

def blender_materials(out_dir, names, look):
    """The four materials (for the export names and the screenshots; Unity makes its own)."""
    def textured(name, colour_file, normal_file=None, specgloss=None, alpha=False):
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        tree = material.node_tree
        bsdf = tree.nodes.get('Principled BSDF')
        nlv.wire_specular(tree, bsdf, specgloss=os.path.join(out_dir, specgloss) if specgloss else None, roughness=0.5)
        image = tree.nodes.new('ShaderNodeTexImage')
        image.image = bpy.data.images.load(os.path.join(out_dir, colour_file))
        tree.links.new(image.outputs['Color'], bsdf.inputs['Base Color'])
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

    skin = names['body'] if look == 'Male' else names['female_skin']
    return [textured(f'{FILE}_Clothes', names['body'], names['body_normal'], names['body_specgloss']),
            textured(f'{FILE}_Skin', skin, names['body_normal'], names['body_specgloss']),
            textured(f'{FILE}_Gear', names['gear'], names['gear_normal'], names['gear_specgloss']),
            textured(f'{FILE}_Lashes', names['lashes'], alpha=True)]


def make_lod(spec, parts, heads, rig, materials, look, report):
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
        index = MATERIALS.index(PART_MATERIAL[part])
        for poly in obj.data.polygons:
            poly.material_index = index
        info[part] = dict(before=before, after=ns.triangles(obj))
        pieces.append(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for piece in pieces:
        piece.select_set(True)
    main = pieces[0]
    bpy.context.view_layer.objects.active = main
    with bpy.context.temp_override(active_object=main, selected_editable_objects=pieces, selected_objects=pieces):
        bpy.ops.object.join()
    main.name = main.data.name = f'{FILE}_{look}_{level}'
    # Without eyelashes (LOD1, LOD2) the Lashes slot goes: Unity would make an empty submesh for it.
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
    log(f'{look} {level}: {total} triangles, {len(main.data.vertices)} vertices, materials {used}, '
        + ', '.join(f'{k} {v["before"]}->{v["after"]}' for k, v in info.items()))
    return main


def add_face_shapes(obj, heads, eyes, pixels):
    """Liam's 14 face shapes on LOD0: the eye vertices are the Clothes faces around the two eye centres."""
    mesh = obj.data
    clothes = MATERIALS.index('Clothes')
    eye_ids = set()
    for poly in mesh.polygons:
        if poly.material_index != clothes:
            continue
        centre = poly.center
        if min((centre - e).length for e in eyes) < 0.02:
            eye_ids.update(poly.vertices)
    info = nurse_face.add_face_shapes(obj, heads['Head'], sorted(eye_ids), pixels=pixels, log=log)
    info['upper_lip_kept'] = keep_upper_lip(obj, heads['Head'].x, info, pixels)
    return info


def keep_upper_lip(obj, cx, info, pixels):
    """nurse_face's jaw (MouthOpen, and a third of it in Grimace) moves every vertex up to 2 mm above the mouth line.
    On this face that is the lower edge of the upper lip: it went down with the jaw and the upper lip stretched over the
    open mouth like a membrane (lit, with Unity's calculated shape normals). The texture tells the lips apart: between
    them lies the dark band of the inner lips, and a vertex whose texture point is above the middle of that band belongs
    to the upper lip, which stays where it is. Returns the number of vertices kept still."""
    mesh = obj.data
    keys = mesh.shape_keys.key_blocks
    n = len(mesh.vertices)
    co = np.empty(n * 3)
    mesh.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)

    def offsets(name):
        a = np.empty(n * 3)
        keys[name].data.foreach_get('co', a)
        return a.reshape(-1, 3) - co

    opened, grimace = offsets('MouthOpen'), offsets('Grimace')
    uv = np.empty(len(mesh.loops) * 2)
    mesh.uv_layers.active.data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    vidx = np.empty(len(mesh.loops), dtype=np.int64)
    mesh.loops.foreach_get('vertex_index', vidx)
    first = np.full(n, -1, dtype=np.int64)
    first[vidx[::-1]] = np.arange(len(vidx))[::-1]  # (the first corner of each vertex, as nurse_face reads it)
    h, w = pixels.shape[:2]
    tex = uv[np.maximum(first, 0)] * np.array([w, h])
    mz, hw = info['mouth_z'], info['mouth_half_width_mm'] / 1000.0
    near = (first >= 0) & (np.abs(co[:, 0] - cx) < 1.3 * hw) & (np.abs(co[:, 2] - mz) < 0.01)
    if near.sum() < 10:
        log('mouth: too few vertices around the mouth, the jaw is left as it is')
        return 0
    # The dark band of the inner lips in the texture, column by column: its middle.
    lo = np.floor(tex[near].min(axis=0)).astype(int) - 8
    hi = np.ceil(tex[near].max(axis=0)).astype(int) + 8
    lo, hi = np.maximum(lo, 0), np.minimum(hi, [w - 1, h - 1])
    lum = pixels[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1, :3] @ LUMA
    dark = lum < 0.3
    middle = np.full(dark.shape[1], np.nan)
    for col in range(dark.shape[1]):
        rows = np.nonzero(dark[:, col])[0]
        if len(rows) >= 3:
            middle[col] = lo[1] + (rows.min() + rows.max()) / 2.0
    kept = 0
    moved = np.linalg.norm(opened, axis=1) > 1e-6
    for i in np.nonzero(near & moved)[0]:
        col = int(round(tex[i, 0])) - lo[0]
        if not 0 <= col < len(middle):
            continue
        window = middle[max(0, col - 3):col + 4]
        if np.isnan(window).all():
            continue  # (beyond the corners of the mouth: the jaw rule stays)
        if tex[i, 1] > np.nanmedian(window):
            grimace[i] -= opened[i] / 3.0  # (Grimace has jaw(0.15) on top of the corners, MouthOpen is jaw(0.45))
            opened[i] = 0.0
            kept += 1
    keys['MouthOpen'].data.foreach_set('co', (co + opened).ravel())
    keys['Grimace'].data.foreach_set('co', (co + grimace).ravel())
    log(f'mouth: {kept} vertices of the upper lip kept still in MouthOpen and Grimace '
        f'(inner-lip band over {int(np.isfinite(middle).sum())} texture columns)')
    return kept


def build_look(fbx, look, ctx, out_dir, shot_dir, report):
    log(f'==== {look} ====')
    failures = []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts, heads, mask = build_source(fbx)
    bpy.data.objects.remove(mask)
    eyes = split_eyes(parts, heads)
    remove_hidden(parts, heads)
    remap_lashes(parts, ctx['lashes_box'])
    entry = dict(skin=ctx['names']['body'] if look == 'Male' else ctx['names']['female_skin'])
    if look == 'Female':
        warp = female_warp(ctx['ref'])
        entry['moved_mm'] = nlv.apply_warp(parts, rig, heads, warp)
        eyes = [Vector(warp(np.array([e[:]]))[0]) for e in eyes]
        lengthen_lashes(parts, 1.35)
        log(f'{look}: largest move per part (mm) {entry["moved_mm"]}')
        parts['Bun'] = make_bun(parts, heads, ctx['bun_square'])
    rig.name = rig.data.name = f'{FILE}_{look}_Rig'
    materials = blender_materials(out_dir, ctx['names'], look)
    meshes = {}
    for spec in LODS:
        meshes[spec['name']] = make_lod(spec, parts, heads, rig, materials, look, entry)
        low, high = LOD_TARGETS[spec['name']]
        t = entry[spec['name']]['triangles']
        if not low <= t <= high:
            failures.append(f'{look} {spec["name"]}: {t} triangles, outside {low} to {high}')
        if entry[spec['name']]['weights_not_normalized']:
            failures.append(f'{look} {spec["name"]}: {entry[spec["name"]]["weights_not_normalized"]} vertices not fully weighted')
    entry['face'] = add_face_shapes(meshes['LOD0'], heads, eyes, ctx['albedo'][look])
    if entry['face']['lip_vertices'] < 4:
        failures.append(f'{look}: the lips were not found in the texture (face shapes from a guessed mouth)')
    if entry['face']['upper_lip_kept'] < 5:
        failures.append(f'{look}: the upper lip was not found (MouthOpen would stretch it over the open mouth)')
    if len(rig.data.bones) != len(ns.BONES):
        failures.append(f'{look}: {len(rig.data.bones)} bones, expected {len(ns.BONES)}')
    for obj in list(bpy.data.objects):
        if obj.type == 'MESH' and obj not in meshes.values():
            bpy.data.objects.remove(obj)
    out_fbx = os.path.join(out_dir, f'{FILE}_{look}.fbx')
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
    log(f'{look}: exported {out_fbx}, height {entry["height"]} m (with the cap), shoulder joints {entry["shoulders"]} m '
        f'apart, hip joints {entry["hips"]} m')
    if shot_dir:
        screenshots(shot_dir, look, meshes, heads, full=(look == 'Male'))
    report['looks'][look] = entry
    return failures


# ---- Screenshots -------------------------------------------------------------------------------------------------------

def screenshots(shot_dir, look, meshes, heads, full):
    os.makedirs(shot_dir, exist_ok=True)
    scene, camera = lod.setup_render()
    head = heads['Head']
    face_target = (head.x, head.y, head.z + 0.07)
    for level in (list(meshes.keys()) if full else ['LOD0']):
        for name, obj in meshes.items():
            obj.hide_render = name != level
        stem = os.path.join(shot_dir, f'doctor_{look.lower()}' + ('' if level == 'LOD0' else f'_{level.lower()}'))
        lod.render(scene, camera, f'{stem}_front.jpg', (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        if level == 'LOD0':
            lod.render(scene, camera, f'{stem}_side.jpg', (5.0, 0.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
            lod.render(scene, camera, f'{stem}_back.jpg', (0.0, 5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        lod.render(scene, camera, f'{stem}_face.jpg', (face_target[0] - 0.9, face_target[1] - 3.0, face_target[2] + 0.1),
                   face_target, 0.42, (700, 700))
        if level == 'LOD0':
            lod.render(scene, camera, f'{stem}_face_front.jpg', (face_target[0], face_target[1] - 3.0, face_target[2]),
                       face_target, 0.34, (700, 700))


def render_download(fbx, work, shot_dir):
    """The download as it is (mask, cap, its own textures, the same light and camera), for the comparison."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts, heads, mask = build_source(fbx)
    parts['Mask'] = mask
    images = {}

    def image(name, colour=True):
        if name not in images:
            images[name] = bpy.data.images.load(os.path.join(work, name))
            if not colour:
                images[name].colorspace_settings.name = 'Non-Color'
        return images[name]

    for part, obj in parts.items():
        tile = 1002 if part in ('Hat', 'Mask', 'Shoes') else 1001
        material = bpy.data.materials.new(f'Download_{part}')
        material.use_nodes = True
        tree = material.node_tree
        bsdf = tree.nodes.get('Principled BSDF')
        nlv.wire_specular(tree, bsdf, roughness=0.5)
        node = tree.nodes.new('ShaderNodeTexImage')
        node.image = image(TEXTURE.format(tile, 'Diffuse'))
        tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
        if part == 'Lashes':
            tree.links.new(node.outputs['Alpha'], bsdf.inputs['Alpha'])
            if hasattr(material, 'surface_render_method'):
                material.surface_render_method = 'DITHERED'
        n = tree.nodes.new('ShaderNodeTexImage')
        n.image = image(TEXTURE.format(tile, 'Normal'), colour=False)
        nm = tree.nodes.new('ShaderNodeNormalMap')
        tree.links.new(n.outputs['Color'], nm.inputs['Color'])
        tree.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
        obj.data.materials.clear()
        obj.data.materials.append(material)
    scene, camera = lod.setup_render()
    head = heads['Head']
    face_target = (head.x, head.y, head.z + 0.07)
    lod.render(scene, camera, os.path.join(shot_dir, 'doctor_download_front.jpg'), (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
    lod.render(scene, camera, os.path.join(shot_dir, 'doctor_download_face.jpg'),
               (face_target[0] - 0.9, face_target[1] - 3.0, face_target[2] + 0.1), face_target, 0.42, (700, 700))
    bpy.data.objects.remove(mask)
    lod.render(scene, camera, os.path.join(shot_dir, 'doctor_download_face_front.jpg'),
               (face_target[0], face_target[1] - 3.0, face_target[2]), face_target, 0.34, (700, 700))


# ---- Main ----------------------------------------------------------------------------------------------------------------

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
        raise SystemExit('usage: blender --background --factory-startup --python doctor_lod.py -- '
                         '<download dir> <output dir> [<screenshot dir>] [--only Male,Female] [--debug <dir>]')
    download, out_dir = os.path.abspath(positional[0]), os.path.abspath(positional[1])
    shot_dir = os.path.abspath(positional[2]) if len(positional) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    unknown = (only or set()) - set(LOOKS)
    if unknown:
        raise SystemExit(f'unknown looks: {sorted(unknown)}')

    work = tempfile.mkdtemp(prefix='doctor_lod_')
    fbx = os.path.join(work, 'doctor.fbx')
    shutil.copyfile(os.path.join(download, FBX_FILE), fbx)
    os.makedirs(os.path.join(work, 'textures'))
    for f in os.listdir(os.path.join(download, 'textures')):
        shutil.copyfile(os.path.join(download, 'textures', f), os.path.join(work, 'textures', f))

    # Shared: the textures and the measurements, on him (the download as it is).
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts, heads, mask = build_source(fbx)
    eyes = split_eyes(parts, heads)
    report = dict(source='doctorsurgeon-breathing-idle (Mixamo character Ch16, Sketchfab download; author and license '
                         'to check)', bones=[PREFIX + n for n, _ in ns.BONES], looks={})
    names, lashes_box, lm, albedo, bun_square = build_textures(work, out_dir, parts, heads, mask, eyes, report, debug_dir)
    ref = measure(parts, heads, lm)
    report['landmarks'] = {k: v for k, v in lm.items()}
    ctx = dict(names=names, lashes_box=lashes_box, ref=ref, albedo=albedo, bun_square=bun_square)

    failures = []
    for look in LOOKS:
        if only and look not in only:
            continue
        failures += build_look(fbx, look, ctx, out_dir, shot_dir, report)

    if shot_dir:
        render_download(fbx, work, shot_dir)
        faces = [os.path.join(shot_dir, f) for f in ('doctor_download_face.jpg', 'doctor_male_face.jpg', 'doctor_female_face.jpg')]
        if all(os.path.exists(f) for f in faces):
            nlv.grid(faces, 3, os.path.join(shot_dir, 'doctor_compare_face.jpg'))
        fronts = [os.path.join(shot_dir, f) for f in ('doctor_download_front.jpg', 'doctor_male_front.jpg', 'doctor_female_front.jpg')]
        if all(os.path.exists(f) for f in fronts):
            nlv.grid(fronts, 3, os.path.join(shot_dir, 'doctor_compare_front.jpg'))
        log(f'screenshots in {shot_dir}')

    report_path = os.path.join(out_dir, f'{FILE}.json')
    if only and os.path.exists(report_path):
        with open(report_path, encoding='utf-8') as f:
            old = json.load(f)
        old.update({k: v for k, v in report.items() if k != 'looks'})
        old.setdefault('looks', {}).update(report['looks'])
        report = old
    with open(report_path, 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2, default=lambda o: o.tolist() if hasattr(o, 'tolist') else str(o))
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


if __name__ == '__main__':
    main()
