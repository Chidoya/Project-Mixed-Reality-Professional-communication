"""
Makes the surgical nurse with three levels of detail (LOD) from the downloaded "nurse-surgical-rigged" model.

    blender --background --factory-startup --python Tools/Blender/nurse_surgical_lod.py -- <download dir> <output dir> [<screenshot dir>]

<download dir>    the folder with source/Nurse_Woman_FBX.fbx and textures/ (never changed: the script works on a copy)
<output dir>      e.g. Assets/_Project/Art/Generated/Characters/NurseSurgicalLOD
<screenshot dir>  optional: renders of every LOD (front, side, face), a lineup and the source, as JPG

The look is the download as it is: cap, mask, gloves, scrubs. The skeleton and the weights are made exactly as in
nurse_surgical.py (Liam's 25 Mixamo bones, the weights read from the FBX clusters). What differs from nurse_surgical.py:

- Three LODs in one FBX, named for Unity's LOD import: NurseSurgical_LOD0 (close, about 20k triangles),
  NurseSurgical_LOD1 (about 8k) and NurseSurgical_LOD2 (about 3k). Every LOD is ONE skinned mesh with two materials:
  NurseSurgical_LOD_Opaque (skin, eyes, scrubs, cap, mask, gloves, shoes in one texture atlas) and
  NurseSurgical_LOD_Cutout (hair and eyelashes, alpha clipped). So 2 draw calls per character instead of 10.
- Nothing is rebuilt or invented: no hair shell, no generated face shapes. LOD0 keeps the original hair cards that the
  cap does not hide, the eyelashes and the eyes; only the skin that the clothes and gloves always cover, the hair under
  the cap and the inside of the mouth are removed, and the clothes are reduced a little.
- The face keeps its own triangle budget at every LOD (the rest of the body is reduced first).
- Textures: base colour atlas 2048 (JPG), normal map atlas 1024 (JPG), cutout atlas 1024 with alpha (PNG).
"""
import bpy
import bmesh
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
import nurse_surgical as ns  # noqa: E402  (skin reading, rig, helpers)

OUT_NAME = 'NurseSurgical'
FILE_NAME = 'NurseSurgical_LOD'
PREFIX = ns.PREFIX

# Source meshes (Blender's import names) -> part name, and which texture/material they use.
SOURCES = {
    'Body008': 'Body', 'Eyes002': 'Eyes', 'Eyelashes002': 'Lashes', 'Hair002': 'Hair', 'Tops002': 'Top',
    'Bottoms002': 'Bottom', 'Shoes002': 'Shoes', 'Hats002': 'Hat', 'Masks002': 'Mask', 'Gloves002': 'Gloves',
}
CUTOUT_PARTS = {'Hair', 'Lashes'}

# Opaque atlas (2048): tiles in UV units (u0, v0, size). Eyes use the body texture, so the body tile.
OPAQUE_TILES = {
    'Body': (0.0, 0.5, 0.5, 'Body'), 'Eyes': (0.0, 0.5, 0.5, 'Body'),
    'Top': (0.5, 0.5, 0.5, 'Top'),
    'Bottom': (0.0, 0.25, 0.25, 'Bottom'), 'Shoes': (0.25, 0.25, 0.25, 'Shoes'),
    'Hat': (0.5, 0.25, 0.25, 'Hat'), 'Mask': (0.75, 0.25, 0.25, 'Mask'),
    'Gloves': (0.0, 0.0, 0.25, 'Glove'),
}
OPAQUE_SIZE = 2048
NORMAL_SIZE = 1024
CUTOUT_SIZE = 1024
TILE_PAD = 4  # pixels of the tile left free on each side (no bleeding between tiles in the mipmaps)

# Triangle budgets per LOD and part. None = keep as it is (after the removals); 0 = left out of this LOD.
# 'Face' is the budget of the front of the head inside 'Body'. Inflate: pushed out along the normals (m), so the
# reduced skin under it does not poke through.
LODS = [
    dict(name='LOD0', budgets=dict(Body=9000, Face=4000, Eyes=None, Lashes=None, Hair=None, Top=None, Bottom=1500,
                                   Shoes=1000, Hat=None, Mask=None, Gloves=1200), inflate=dict()),
    dict(name='LOD1', budgets=dict(Body=3600, Face=1300, Eyes=240, Lashes=0, Hair=0, Top=800, Bottom=700, Shoes=400,
                                   Hat=600, Mask=450, Gloves=600), inflate=dict(Hat=0.003, Mask=0.003, Gloves=0.001)),
    dict(name='LOD2', budgets=dict(Body=1250, Face=380, Eyes=60, Lashes=0, Hair=0, Top=340, Bottom=300, Shoes=150,
                                   Hat=250, Mask=200, Gloves=240), inflate=dict(Hat=0.006, Mask=0.006, Gloves=0.002)),
]
LOD_TARGETS = dict(LOD0=(15000, 22000), LOD1=(6500, 9000), LOD2=(2400, 3200))


def log(message):
    print(f'[nurse_surgical_lod] {message}', flush=True)


# ---- Building the rigged source --------------------------------------------------------------------------------------

def build_source(fbx, failures):
    """Imports the FBX, puts the meshes in their upright bind pose, builds Liam's armature and the weights (as
    nurse_surgical.py does). Returns (rig, parts by part name, bone heads)."""
    skins, bone_binds = ns.read_skin(fbx)
    bpy.ops.import_scene.fbx(filepath=fbx)
    empties = {o.name: o for o in bpy.data.objects if o.type == 'EMPTY'}
    empty_world = {name: o.matrix_world.translation.copy() for name, o in empties.items()}

    objects = {}
    for model, skin in skins.items():
        obj = bpy.data.objects[model]
        if len(obj.data.vertices) != skin['points']:
            failures.append(f'{model}: {len(obj.data.vertices)} vertices in Blender, {skin["points"]} in the FBX')
            continue
        obj.parent = None
        obj.data.transform(ns.UPRIGHT @ skin['bind'])
        obj.matrix_world = Matrix.Identity(4)
        objects[model] = obj
    if failures:
        return None, None, None

    heads = {}
    for name, _ in ns.BONES:
        node = ns.SOURCE_NODE.get(name, name)
        if node in bone_binds:
            heads[name] = (ns.UPRIGHT @ bone_binds[node]).translation.copy()
    for name, parent in ns.BONES:
        if name not in heads:
            heads[name] = heads[parent] + (empty_world[name] - empty_world[ns.SOURCE_NODE.get(parent, parent)])
    extra = {f'{s}HandMiddle1': (ns.UPRIGHT @ bone_binds[f'{s}HandMiddle1']).translation.copy() for s in ('Left', 'Right')}

    data = bpy.data.armatures.new(f'{OUT_NAME}_Rig')
    rig = bpy.data.objects.new(f'{OUT_NAME}_Rig', data)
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

    for model, obj in objects.items():
        groups = {}
        for bone, indexes, weights in skins[model]['clusters']:
            target = PREFIX + ns.kept_bone(bone, empties)
            if target not in groups:
                groups[target] = obj.vertex_groups.new(name=target)
            for i, w in zip(indexes, weights):
                if w > 0.0:
                    groups[target].add([i], float(w), 'ADD')
    for o in list(bpy.data.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o)

    parts = {}
    for model, obj in objects.items():
        part = SOURCES[model]
        obj.name = obj.data.name = f'Source_{part}'
        parts[part] = obj
    return rig, parts, heads


def remove_hidden(parts, heads):
    """Removes what is never seen in this look: the inside of the mouth, the skin under the scrubs, the shoes and the
    gloves, and the hair cards under the cap."""
    body = parts['Body']
    pieces, vertices = ns.keep_largest_island(body)
    hidden, filled = ns.remove_mouth_inside(body, heads['Head'])
    log(f'Body: mouth interior removed ({pieces} pieces, {vertices} vertices, {hidden} faces), {filled} faces close the lips')
    depsgraph = bpy.context.evaluated_depsgraph_get()
    trees = [BVHTree.FromObject(parts[p], depsgraph) for p in ('Top', 'Bottom', 'Shoes', 'Gloves')]
    removed, before = ns.remove_faces(body, trees)
    log(f'Body: removed {removed} of {before} faces under the scrubs, shoes and gloves')
    # Hair: a card is hidden when the cap covers it (a ray outward along the normal, or inward, hits the cap within
    # 3 cm). Cards are thin, so test both directions and keep every card that has one visible vertex.
    cap = BVHTree.FromObject(parts['Hat'], depsgraph)
    hair = parts['Hair']
    bm = bmesh.new()
    bm.from_mesh(hair.data)
    bm.normal_update()
    head = heads['Head']
    covered = set()
    for v in bm.verts:
        outward = (v.co - Vector((head.x, head.y, head.z + 0.05))).normalized()
        if cap.ray_cast(v.co + outward * 0.001, outward, 0.03)[0] is not None:
            covered.add(v.index)
    doomed = [f for f in bm.faces if all(v.index in covered for v in f.verts)]
    before = len(bm.faces)
    bmesh.ops.delete(bm, geom=doomed, context='FACES_ONLY')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(hair.data)
    bm.free()
    hair.data.update()
    log(f'Hair: removed {len(doomed)} of {before} faces under the cap')


# ---- Textures ----------------------------------------------------------------------------------------------------------

def image_pixels(path):
    image = bpy.data.images.load(path)
    w, h = image.size
    pixels = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(h, w, 4)


def resized(pixels, w, h):
    image = bpy.data.images.new('resize', pixels.shape[1], pixels.shape[0], alpha=True)
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.scale(w, h)
    out = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(out)
    bpy.data.images.remove(image)
    return out.reshape(h, w, 4)


def save(pixels, path, jpeg=False):
    h, w = pixels.shape[:2]
    image = bpy.data.images.new(os.path.basename(path), w, h, alpha=not jpeg)
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = 'JPEG' if jpeg else 'PNG'
    if jpeg:
        try:
            image.save(quality=92)
        except TypeError:
            image.save()
    else:
        image.save()
    bpy.data.images.remove(image)


def tile_rect(u0, v0, size, atlas):
    """Pixel rectangle of a tile, inside the padding."""
    x0, y0 = int(round(u0 * atlas)) + TILE_PAD, int(round(v0 * atlas)) + TILE_PAD
    s = int(round(size * atlas)) - 2 * TILE_PAD
    return x0, y0, s


def remap_uv(obj, u0, v0, size, atlas):
    """Puts the part's UVs (0..1 of its own texture) into its tile of the atlas (inside the padding)."""
    pad = TILE_PAD / atlas
    inner = size - 2 * pad
    for loop_uv in obj.data.uv_layers[0].data:
        u, v = loop_uv.uv
        loop_uv.uv = (u0 + pad + u * inner, v0 + pad + v * inner)


def lashes_crop(parts):
    """The UV box of the eyelashes in the body texture (with a margin)."""
    uvs = [l.uv for l in parts['Lashes'].data.uv_layers[0].data]
    margin = 0.004
    return (max(0.0, min(u.x for u in uvs) - margin), max(0.0, min(u.y for u in uvs) - margin),
            min(1.0, max(u.x for u in uvs) + margin), min(1.0, max(u.y for u in uvs) + margin))


def build_textures(work, out_dir, parts):
    """Writes the three atlases and moves every part's UVs into its tile. Returns the file names."""
    tex = lambda key, kind: os.path.join(work, ns.TEXTURE_FILE.format(key, kind))
    opaque = np.zeros((OPAQUE_SIZE, OPAQUE_SIZE, 4), dtype=np.float32)
    opaque[:, :, 3] = 1.0
    normal = np.zeros((NORMAL_SIZE, NORMAL_SIZE, 4), dtype=np.float32)
    normal[:, :, 0] = normal[:, :, 1] = 0.5
    normal[:, :, 2] = normal[:, :, 3] = 1.0
    done = set()
    for part, (u0, v0, size, key) in OPAQUE_TILES.items():
        if key in done:
            continue
        done.add(key)
        for target, atlas, kind in ((opaque, OPAQUE_SIZE, 'diffuse'), (normal, NORMAL_SIZE, 'normal')):
            x0, y0, s = tile_rect(u0, v0, size, atlas)
            source = image_pixels(tex(key, kind))
            target[y0:y0 + s, x0:x0 + s, :3] = resized(source, s, s)[:, :, :3]
        log(f'atlas: {key} in a {int(round(size * OPAQUE_SIZE))} px tile (source {image_pixels(tex(key, "diffuse")).shape[1]} px)')

    cutout = np.zeros((CUTOUT_SIZE, CUTOUT_SIZE, 4), dtype=np.float32)
    # Hair: the upper three quarters (the hair texture is square: it is squeezed a little in v, no visible loss).
    hair_rect = (0.0, 0.25, 1.0, 0.75)
    x0, y0 = TILE_PAD, int(0.25 * CUTOUT_SIZE) + TILE_PAD
    w, h = CUTOUT_SIZE - 2 * TILE_PAD, int(0.75 * CUTOUT_SIZE) - 2 * TILE_PAD
    hair = image_pixels(tex('Hair', 'diffuse'))
    hair[:, :, 3] = image_pixels(tex('Hair', 'opacity'))[:, :, 0]
    cutout[y0:y0 + h, x0:x0 + w] = resized(hair, w, h)
    # Eyelashes: their box of the body texture (diffuse + the body's opacity map) in the lower left quarter.
    lu0, lv0, lu1, lv1 = lashes_crop(parts)
    body = image_pixels(tex('Body', 'diffuse'))
    body[:, :, 3] = resized(image_pixels(tex('Body', 'opacity')), body.shape[1], body.shape[0])[:, :, 0]
    bh, bw = body.shape[:2]
    crop = body[int(lv0 * bh):int(math.ceil(lv1 * bh)), int(lu0 * bw):int(math.ceil(lu1 * bw))]
    s = int(0.25 * CUTOUT_SIZE) - 2 * TILE_PAD
    cutout[TILE_PAD:TILE_PAD + s, TILE_PAD:TILE_PAD + s] = resized(crop, s, s)

    names = dict(opaque=f'{FILE_NAME}_Albedo.jpg', normal=f'{FILE_NAME}_Normal.jpg', cutout=f'{FILE_NAME}_Cutout.png')
    save(opaque, os.path.join(out_dir, names['opaque']), jpeg=True)
    save(normal, os.path.join(out_dir, names['normal']), jpeg=True)
    save(cutout, os.path.join(out_dir, names['cutout']))

    # UVs into the tiles.
    for part, obj in parts.items():
        if part in OPAQUE_TILES:
            u0, v0, size, _ = OPAQUE_TILES[part]
            remap_uv(obj, u0, v0, size, OPAQUE_SIZE)
        elif part == 'Hair':
            pad = TILE_PAD / CUTOUT_SIZE
            for l in obj.data.uv_layers[0].data:
                u, v = l.uv
                l.uv = (pad + u * (1.0 - 2 * pad), 0.25 + pad + v * (0.75 - 2 * pad))
        elif part == 'Lashes':
            pad = TILE_PAD / CUTOUT_SIZE
            inner = 0.25 - 2 * pad
            for l in obj.data.uv_layers[0].data:
                u, v = l.uv
                l.uv = (pad + (u - lu0) / (lu1 - lu0) * inner, pad + (v - lv0) / (lv1 - lv0) * inner)
    return names


def make_materials(out_dir, names):
    def textured(name, color_file, normal_file=None, alpha=False):
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        tree = material.node_tree
        bsdf = tree.nodes.get('Principled BSDF')
        bsdf.inputs['Roughness'].default_value = 0.7
        image = tree.nodes.new('ShaderNodeTexImage')
        image.image = bpy.data.images.load(os.path.join(out_dir, color_file))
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
    return (textured(f'{FILE_NAME}_Opaque', names['opaque'], names['normal']),
            textured(f'{FILE_NAME}_Cutout', names['cutout'], alpha=True))


# ---- LODs --------------------------------------------------------------------------------------------------------------

def copy_part(obj, name):
    c = obj.copy()
    c.data = obj.data.copy()
    c.name = c.data.name = name
    bpy.context.scene.collection.objects.link(c)
    return c


def reduce_body(body, budget, face_budget, head):
    """The face first (to its budget, the rest protected), then the rest (the face protected)."""
    face_ids = [v.index for v in body.data.vertices if ns.in_face(v.co, head)]
    face_set = set(face_ids)
    body.vertex_groups.new(name='Decimate_Face').add(face_ids, 1.0, 'REPLACE')
    body.vertex_groups.new(name='Decimate_Rest').add([v.index for v in body.data.vertices if v.index not in face_set], 1.0, 'REPLACE')
    face_before = ns.face_triangles(body, head)
    if face_before > face_budget:
        ns.decimate(body, ns.triangles(body) - face_before + face_budget, protect='Decimate_Rest')
    if ns.triangles(body) > budget:
        ns.decimate(body, budget, protect='Decimate_Face')
    face_after = ns.face_triangles(body, head)
    for group in ('Decimate_Face', 'Decimate_Rest'):
        body.vertex_groups.remove(body.vertex_groups[group])
    return face_before, face_after


def clean_weights(obj, heads):
    ns.with_active(obj, bpy.ops.object.vertex_group_clean, group_select_mode='ALL', limit=0.01)
    ns.with_active(obj, bpy.ops.object.vertex_group_limit_total, group_select_mode='ALL', limit=4)
    ns.with_active(obj, bpy.ops.object.vertex_group_normalize_all, group_select_mode='ALL', lock_active=False)
    fixed = 0
    for v in obj.data.vertices:
        if sum(g.weight for g in v.groups) < 0.5:
            nearest = min(ns.BONES, key=lambda b: (heads[b[0]] - v.co).length)[0]
            group = obj.vertex_groups.get(PREFIX + nearest) or obj.vertex_groups.new(name=PREFIX + nearest)
            group.add([v.index], 1.0, 'REPLACE')
            fixed += 1
    if fixed:
        ns.with_active(obj, bpy.ops.object.vertex_group_normalize_all, group_select_mode='ALL', lock_active=False)
    return sum(1 for v in obj.data.vertices if abs(sum(g.weight for g in v.groups) - 1.0) > 0.01)


def make_lod(spec, parts, heads, rig, opaque, cutout, report):
    lod = spec['name']
    pieces, info = [], {}
    for part, source in parts.items():
        budget = spec['budgets'][part]
        if budget == 0:
            continue
        obj = copy_part(source, f'{lod}_{part}')
        before = ns.triangles(obj)
        if part == 'Body':
            face_before, face_after = reduce_body(obj, budget, spec['budgets']['Face'], heads['Head'])
            info['Face'] = dict(before=face_before, after=face_after)
        elif budget is not None and before > budget:
            ns.decimate(obj, budget)
        inflate = spec['inflate'].get(part)
        if inflate:
            obj.data.update()
            for v in obj.data.vertices:
                v.co += v.normal * inflate
        obj.data.materials.clear()
        obj.data.materials.append(opaque)
        obj.data.materials.append(cutout)
        index = 1 if part in CUTOUT_PARTS else 0
        for p in obj.data.polygons:
            p.material_index = index
        info[part] = dict(before=before, after=ns.triangles(obj))
        pieces.append(obj)
    # One mesh per LOD.
    bpy.ops.object.select_all(action='DESELECT')
    for p in pieces:
        p.select_set(True)
    main = pieces[0]
    bpy.context.view_layer.objects.active = main
    with bpy.context.temp_override(active_object=main, selected_editable_objects=pieces, selected_objects=pieces):
        bpy.ops.object.join()
    main.name = main.data.name = f'{OUT_NAME}_{lod}'
    bad = clean_weights(main, heads)
    main.parent = rig
    mod = main.modifiers.new('Armature', 'ARMATURE')
    mod.object = rig
    total = ns.triangles(main)
    used_materials = sorted({p.material_index for p in main.data.polygons})
    report[lod] = dict(triangles=total, vertices=len(main.data.vertices), materials=len(used_materials), parts=info,
                       weights_not_normalized=bad)
    log(f'{lod}: {total} triangles, {len(main.data.vertices)} vertices, {len(used_materials)} materials, '
        + ', '.join(f'{k} {v["before"]}->{v["after"]}' for k, v in info.items()))
    return main


# ---- Screenshots -------------------------------------------------------------------------------------------------------

def setup_render():
    scene = bpy.context.scene
    for engine in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE', 'BLENDER_WORKBENCH'):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 85
    scene.render.film_transparent = False
    world = bpy.data.worlds.new('World')
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.55, 0.58, 0.62, 1.0)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.9
    scene.world = world
    for name, rotation, energy in (('Key', (50, 0, -35), 3.0), ('Fill', (60, 0, 140), 1.2)):
        light = bpy.data.lights.new(name, 'SUN')
        light.energy = energy
        obj = bpy.data.objects.new(name, light)
        obj.rotation_euler = tuple(math.radians(a) for a in rotation)
        scene.collection.objects.link(obj)
    camera = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera'))
    scene.collection.objects.link(camera)
    scene.camera = camera
    log(f'render engine {scene.render.engine}')
    return scene, camera


def render(scene, camera, path, location, target, ortho, size):
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = ortho
    camera.location = location
    camera.rotation_euler = (Vector(target) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ---- Main --------------------------------------------------------------------------------------------------------------

def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(argv) < 2:
        raise SystemExit('usage: blender --background --factory-startup --python nurse_surgical_lod.py -- <download dir> <output dir> [<screenshot dir>]')
    download, out_dir = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    shot_dir = os.path.abspath(argv[2]) if len(argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    failures = []

    work = tempfile.mkdtemp(prefix='nurse_lod_')
    fbx = os.path.join(work, 'nurse.fbx')
    shutil.copyfile(os.path.join(download, ns.FBX_FILE), fbx)
    os.makedirs(os.path.join(work, 'textures'))
    for f in os.listdir(os.path.join(download, 'textures')):
        shutil.copyfile(os.path.join(download, 'textures', f), os.path.join(work, 'textures', f))

    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts, heads = build_source(fbx, failures)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    source_triangles = sum(ns.triangles(o) for o in parts.values())
    log(f'source: {source_triangles} triangles in {len(parts)} parts')

    names = build_textures(work, out_dir, parts)
    opaque, cutout = make_materials(out_dir, names)
    remove_hidden(parts, heads)
    after_removal = {p: ns.triangles(o) for p, o in parts.items()}
    log('after removing the hidden faces: ' + ', '.join(f'{p} {t}' for p, t in after_removal.items())
        + f' (total {sum(after_removal.values())})')

    report = dict(source='nurse-surgical-rigged (Sketchfab download, author and license to check)',
                  source_triangles=source_triangles, after_removal=after_removal, textures=names,
                  bones=[PREFIX + n for n, _ in ns.BONES])
    meshes = {}
    for spec in LODS:
        meshes[spec['name']] = make_lod(spec, parts, heads, rig, opaque, cutout, report)
        low, high = LOD_TARGETS[spec['name']]
        t = report[spec['name']]['triangles']
        if not low <= t <= high:
            failures.append(f'{spec["name"]}: {t} triangles, outside {low} to {high}')
        if report[spec['name']]['weights_not_normalized']:
            failures.append(f'{spec["name"]}: {report[spec["name"]]["weights_not_normalized"]} vertices not fully weighted')

    if shot_dir:
        # The source for comparison: every part as it was imported (before any removal), with the atlas materials.
        source = []
        for part, obj in parts.items():
            obj.data.materials.clear()
            obj.data.materials.append(opaque if part not in CUTOUT_PARTS else cutout)
            source.append(obj)
        group = bpy.data.objects.new('Source', None)
        bpy.context.scene.collection.objects.link(group)
        for obj in source:
            obj.parent = group
        screenshots(shot_dir, group, source, meshes, heads)

    # Export only the rig and the three LOD meshes.
    for obj in list(bpy.data.objects):
        if obj.type == 'MESH' and obj not in meshes.values():
            bpy.data.objects.remove(obj)
    out_fbx = os.path.join(out_dir, f'{FILE_NAME}.fbx')
    bpy.ops.export_scene.fbx(
        filepath=out_fbx, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=False, use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP',
        use_armature_deform_only=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y')
    report['fbx'] = os.path.basename(out_fbx)
    lowest = min(v.co.z for o in meshes.values() for v in o.data.vertices)
    highest = max(v.co.z for o in meshes.values() for v in o.data.vertices)
    report['height'] = round(highest - lowest, 3)
    with open(os.path.join(out_dir, f'{FILE_NAME}.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2)
    log(f'exported {out_fbx}, height {highest - lowest:.3f} m, feet at {lowest:.3f} m')
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


def screenshots(shot_dir, group, source, meshes, heads):
    """Per LOD: front, side and face; the source (every part as imported, the hidden faces removed) front and face;
    a lineup of the source and the three LODs. The source parts are shown and hidden together."""
    class Group:
        def __init__(self, objs):
            self.objs = objs

        @property
        def hide_render(self):
            return self.objs[0].hide_render

        @hide_render.setter
        def hide_render(self, value):
            for o in self.objs:
                o.hide_render = value

        @property
        def location(self):
            return group.location

    items = {'source': Group(source), **meshes}
    os.makedirs(shot_dir, exist_ok=True)
    scene, camera = setup_render()
    head = heads['Head']
    face_target = (head.x, head.y, head.z + 0.07)
    for name, obj in items.items():
        for other in items.values():
            other.hide_render = other is not obj
        stem = os.path.join(shot_dir, f'nurse_{name.lower()}')
        render(scene, camera, f'{stem}_front.jpg', (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        if name != 'source':
            render(scene, camera, f'{stem}_side.jpg', (5.0, 0.0, 0.88), (0.0, 0.0, 0.88), 1.95, (540, 1000))
        render(scene, camera, f'{stem}_face.jpg', (face_target[0] - 0.9, face_target[1] - 3.0, face_target[2] + 0.1),
               face_target, 0.42, (700, 700))
    order = list(items.keys())
    offsets = [(i - (len(order) - 1) / 2) * 0.8 for i in range(len(order))]
    for name, dx in zip(order, offsets):
        items[name].hide_render = False
        items[name].location.x += dx
    render(scene, camera, os.path.join(shot_dir, 'nurse_lod_lineup.jpg'), (0.0, -5.0, 0.88), (0.0, 0.0, 0.88), 3.4, (1400, 900))
    for name, dx in zip(order, offsets):
        items[name].location.x -= dx
    log(f'screenshots in {shot_dir}')


if __name__ == '__main__':
    main()
