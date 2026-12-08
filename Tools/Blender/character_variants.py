"""
Makes shape variations of Liam's characters (change blender-variation-assets).

    blender --background --factory-startup --python Tools/Blender/character_variants.py -- <character dir> <output dir> [<check png>] [--only A,B]

<character dir>  Liam's characters, Assets/Character (only read: every FBX is copied to a temp folder and Blender opens the copy)
<output dir>     e.g. Assets/_Project/Art/Generated/Characters/Variants (<Base>_Gen.fbx, <Base>_ShortSleeves.fbx, Variants.json)
<check png>      optional: every base in every state (Basis, Body_Heavy, Body_Thin, Hair_Short, Hair_Full, short sleeves), from the
                 front and from the side, one row per base
--only A,B       optional: only these bases

What it does, per base (BASES):
1. Imports the copy of Liam's FBX: one mesh (his six material slots, 14 face shape keys) on an armature with his 25 Mixamo
   bones. Nothing of the rig, the weights, the UVs, the materials or the face shape keys changes.
2. Adds four shape keys (offsets from the rest pose, so they also work in every animation):
   - Body_Heavy / Body_Thin: every vertex moves along its normal (the normal averaged over the faces around it), by an
     amount per body region that comes from the bone weights: torso (Hips, Spine, Spine1, Spine2), shoulders, upper arms,
     forearms, thighs and calves. Head, neck, hands and feet do not move (their bones are not in the table). Heavy also
     pushes the belly forward. Amounts scale with the height of the character (REGION, BELLY).
   - Hair_Short: the hair vertices that only belong to hair faces move toward the skull (a ray toward the middle of the
     head), to HAIR_SHORT_GAP above it; without skull behind them (long hair) toward the head until they are at the mean
     skull radius. Bald = Hair_Short plus the hair colour of the skin (data in Unity, no mesh).
   - Hair_Full: the same vertices move outward along their normal (HAIR_FULL), the back and the lower part more, and down.
   Vertices on the edge of the hair (shared with the skin or the face) do not move, so no hole opens.
3. Exports <Base>_Gen.fbx with the same settings as nurse_surgical.py (meters, Blender's default axes, no leaf bones).
4. Bases with sleeves=True also get <Base>_ShortSleeves.fbx: the same mesh (with the four shape keys) where the faces of
   the top whose strongest bone is a forearm or a hand use the skin slot. A face can only have one material, so short
   sleeves are a model of their own, not a shape key.
5. Checks every export by importing it again: 25 bones with Liam's names, the same triangle count (at most 3,000), Liam's
   material slots in the same order, his 14 face shape keys plus the four new ones. Exits with code 1 when a check fails.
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
from mathutils.bvhtree import BVHTree

PREFIX = 'mixamorig:'
MAX_TRIANGLES = 3000
FACE_SHAPES = ['Blink', 'EyesWide', 'EyesNarrow', 'LookDown', 'BrowsAngry', 'BrowsSad', 'BrowsRaise', 'Smile', 'Frown',
               'MouthOpen', 'MouthTight', 'Tears', 'EyesSqueeze', 'Grimace']
NEW_SHAPES = ['Body_Heavy', 'Body_Thin', 'Hair_Short', 'Hair_Full']

# The bases (design decision 3). sleeves: also export <Base>_ShortSleeves.fbx (Nurse_Male_Scrubs already has short
# sleeves; the older patients keep long sleeves).
BASES = {
    'Patient_Male_Old': dict(sleeves=False),
    'Patient_Male': dict(sleeves=True),
    'Patient_Female': dict(sleeves=True),
    'Patient_Female_Old': dict(sleeves=False),
    'Nurse_Male_Scrubs': dict(sleeves=False),
}

# Offsets along the normal per region (meters for a character of 1.80 m), heavy and thin. A vertex gets the sum over its
# bones of weight times amount.
REGION = {
    'Hips': (0.030, -0.014), 'Spine': (0.034, -0.016), 'Spine1': (0.030, -0.015), 'Spine2': (0.022, -0.012),
    'LeftShoulder': (0.014, -0.008), 'RightShoulder': (0.014, -0.008),
    'LeftArm': (0.014, -0.007), 'RightArm': (0.014, -0.007),
    'LeftForeArm': (0.007, -0.004), 'RightForeArm': (0.007, -0.004),
    'LeftUpLeg': (0.022, -0.011), 'RightUpLeg': (0.022, -0.011),
    'LeftLeg': (0.009, -0.005), 'RightLeg': (0.009, -0.005),
}
# Heavy: the belly forward (front of the torso between the hips and Spine1), heavy and thin, at most.
BELLY = (0.030, -0.008)
HAIR_SHORT_GAP = 0.005
HAIR_FULL = 0.014
SLEEVE_BONES = {PREFIX + b for b in ('LeftForeArm', 'RightForeArm', 'LeftHand', 'RightHand')}


def log(message):
    print(f'[character_variants] {message}', flush=True)


def slot_of(material):
    return material.name.split('_')[-1] if material else ''


def triangles(mesh):
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def import_copy(path, work):
    """Imports a copy of the FBX (the original is only read). Returns (mesh object, armature object)."""
    copy = os.path.join(work, os.path.basename(path))
    shutil.copyfile(path, copy)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=copy)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    rigs = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    if len(meshes) != 1 or len(rigs) != 1:
        raise SystemExit(f'{path}: expected one mesh and one armature, found {len(meshes)} and {len(rigs)}')
    return meshes[0], rigs[0]


def position_normals(mesh):
    """Per vertex: the area-weighted normal of the faces around it (the mesh is flat shaded, so this is the smooth
    normal of the shape)."""
    normals = [Vector((0.0, 0.0, 0.0)) for _ in mesh.vertices]
    for p in mesh.polygons:
        for v in p.vertices:
            normals[v] += p.normal * p.area
    return [n.normalized() if n.length > 1e-9 else Vector((0.0, 0.0, 1.0)) for n in normals]


def bone_weights(obj):
    names = {g.index: g.name for g in obj.vertex_groups}
    return [{names[g.group]: g.weight for g in v.groups} for v in obj.data.vertices]


def add_shapes(obj, rig):
    """Adds Body_Heavy, Body_Thin, Hair_Short and Hair_Full. Returns a report (max offsets, moved vertices)."""
    mesh = obj.data
    bones = rig.data.bones
    head = bones[PREFIX + 'Head'].head_local
    top = bones[PREFIX + 'HeadTop_End'].head_local
    hips = bones[PREFIX + 'Hips'].head_local
    spine1 = bones[PREFIX + 'Spine1'].head_local
    height = max(v.co.z for v in mesh.vertices) - min(v.co.z for v in mesh.vertices)
    scale = height / 1.8
    basis = [v.co.copy() for v in mesh.vertices]
    normals = position_normals(mesh)
    weights = bone_weights(obj)
    slots = [slot_of(m) for m in mesh.materials]
    report = dict(height=round(height, 3))

    # ---- Body ----------------------------------------------------------------------------------------------------
    heavy, thin = [], []
    for i, co in enumerate(basis):
        w = weights[i]
        amount_heavy = sum(w.get(PREFIX + b, 0.0) * a[0] for b, a in REGION.items()) * scale
        amount_thin = sum(w.get(PREFIX + b, 0.0) * a[1] for b, a in REGION.items()) * scale
        offset_heavy = normals[i] * amount_heavy
        offset_thin = normals[i] * amount_thin
        torso = sum(w.get(PREFIX + b, 0.0) for b in ('Hips', 'Spine', 'Spine1'))
        front = -normals[i].y  # Blender's front is -Y
        if torso > 0.0 and front > 0.2 and hips.z - 0.08 * scale < co.z < spine1.z + 0.04 * scale:
            # a bump: strongest halfway between the hips and Spine1
            middle = (hips.z + spine1.z) / 2.0
            span = (spine1.z - hips.z) / 2.0 + 0.08 * scale
            bump = max(0.0, 1.0 - ((co.z - middle) / span) ** 2) * min(1.0, (front - 0.2) / 0.5) * min(1.0, torso)
            offset_heavy += Vector((0.0, -1.0, 0.0)) * BELLY[0] * scale * bump
            offset_thin += Vector((0.0, -1.0, 0.0)) * BELLY[1] * scale * bump
        heavy.append(offset_heavy)
        thin.append(offset_thin)
    report['body_heavy_max_mm'] = round(max(o.length for o in heavy) * 1000, 1)
    report['body_thin_max_mm'] = round(max(o.length for o in thin) * 1000, 1)

    # ---- Hair ----------------------------------------------------------------------------------------------------
    used = [set() for _ in mesh.vertices]
    for p in mesh.polygons:
        for v in p.vertices:
            used[v].add(slots[p.material_index])
    hair = [i for i, s in enumerate(used) if s == {'Hair'}]
    centre = Vector((head.x, head.y + 0.01 * scale, head.z + 0.42 * (top.z - head.z)))
    # The skull: the faces of the head that are not hair (skin and face), as a BVH in the rest pose.
    skull_faces = [p for p in mesh.polygons if slots[p.material_index] != 'Hair'
                   and weights[p.vertices[0]].get(PREFIX + 'Head', 0.0) > 0.5]
    skull_verts = sorted({v for p in skull_faces for v in p.vertices})
    index = {v: k for k, v in enumerate(skull_verts)}
    tree = BVHTree.FromPolygons([basis[v] for v in skull_verts], [[index[v] for v in p.vertices] for p in skull_faces])
    radius = float(np.mean([(basis[v] - centre).length for v in skull_verts])) if skull_verts else 0.1
    short = [Vector((0.0, 0.0, 0.0)) for _ in basis]
    full = [Vector((0.0, 0.0, 0.0)) for _ in basis]
    hits = 0
    for i in hair:
        co = basis[i]
        to_centre = centre - co
        distance = to_centre.length
        direction = to_centre.normalized()
        location, _, _, depth = tree.ray_cast(co, direction, distance)
        if location is not None:
            hits += 1
            target = location - direction * HAIR_SHORT_GAP * scale
            if depth > HAIR_SHORT_GAP * scale:
                short[i] = target - co
        else:
            wanted = radius + HAIR_SHORT_GAP * scale
            if distance > wanted:
                short[i] = direction * (distance - wanted)
        back = max(0.0, min(1.0, (co.y - head.y) / (0.08 * scale)))       # 0 in front, 1 at the back of the head
        low = max(0.0, min(1.0, (centre.z - co.z) / (0.12 * scale)))       # 1 under the middle of the head
        full[i] = normals[i] * HAIR_FULL * scale * (1.0 + 0.6 * back) + Vector((0.0, 0.0, -1.0)) * 0.02 * scale * back * low
    report['hair_vertices'] = len(hair)
    report['hair_short_on_skull'] = hits
    report['hair_short_max_mm'] = round(max((o.length for o in short), default=0.0) * 1000, 1)
    report['hair_full_max_mm'] = round(max((o.length for o in full), default=0.0) * 1000, 1)

    # ---- Shape keys ----------------------------------------------------------------------------------------------
    if mesh.shape_keys is None:
        obj.shape_key_add(name='Basis', from_mix=False)
    for name, offsets in (('Body_Heavy', heavy), ('Body_Thin', thin), ('Hair_Short', short), ('Hair_Full', full)):
        existing = mesh.shape_keys.key_blocks.get(name)
        if existing is not None:
            obj.shape_key_remove(existing)
        key = obj.shape_key_add(name=name, from_mix=False)
        key.slider_min, key.slider_max = 0.0, 1.0
        for i, offset in enumerate(offsets):
            key.data[i].co = basis[i] + offset
    return report


def short_sleeves(obj):
    """The faces of the top whose strongest bone is a forearm or a hand get the skin slot. Returns the count."""
    mesh = obj.data
    slots = [slot_of(m) for m in mesh.materials]
    top, skin = slots.index('Top'), slots.index('Skin')
    weights = bone_weights(obj)
    changed = 0
    for p in mesh.polygons:
        if p.material_index != top:
            continue
        total = {}
        for v in p.vertices:
            for bone, w in weights[v].items():
                total[bone] = total.get(bone, 0.0) + w
        if total and max(total, key=total.get) in SLEEVE_BONES:
            p.material_index = skin
            changed += 1
    return changed


def export(path):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=False, use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP',
        use_armature_deform_only=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y')


def verify(path, source, work, failures):
    """Imports the export again and compares it with Liam's file."""
    def describe(p):
        obj, rig = import_copy(p, work)
        mesh = obj.data
        keys = [k.name for k in mesh.shape_keys.key_blocks] if mesh.shape_keys else []
        return dict(bones=[b.name for b in rig.data.bones], heads=[tuple(round(c, 4) for c in b.head_local) for b in rig.data.bones],
                    triangles=triangles(mesh), vertices=len(mesh.vertices), slots=[m.name for m in mesh.materials], keys=keys,
                    groups=sorted(g.name for g in obj.vertex_groups))
    liam = describe(source)
    mine = describe(path)
    name = os.path.basename(path)
    if mine['bones'] != liam['bones'] or len(mine['bones']) != 25:
        failures.append(f'{name}: bones differ from Liam\'s ({len(mine["bones"])})')
    if mine['heads'] != liam['heads']:
        failures.append(f'{name}: bone positions differ from Liam\'s')
    if mine['triangles'] != liam['triangles'] or mine['triangles'] > MAX_TRIANGLES:
        failures.append(f'{name}: {mine["triangles"]} triangles (Liam {liam["triangles"]}, budget {MAX_TRIANGLES})')
    if mine['vertices'] != liam['vertices']:
        failures.append(f'{name}: {mine["vertices"]} vertices (Liam {liam["vertices"]})')
    if mine['slots'] != liam['slots']:
        failures.append(f'{name}: material slots {mine["slots"]} (Liam {liam["slots"]})')
    if mine['groups'] != liam['groups']:
        failures.append(f'{name}: vertex groups differ from Liam\'s')
    missing = [k for k in FACE_SHAPES + NEW_SHAPES if k not in mine['keys']]
    if missing:
        failures.append(f'{name}: shape keys missing: {missing}')
    log(f'verified {name}: {len(mine["bones"])} bones as Liam\'s, {mine["triangles"]} triangles, {mine["vertices"]} vertices, '
        f'slots {[s.split("_")[-1] for s in mine["slots"]]}, {len(mine["keys"]) - 1} shape keys')
    return dict(triangles=mine['triangles'], vertices=mine['vertices'], shape_keys=mine['keys'][1:])


# ---- Check image -------------------------------------------------------------------------------------------------

def load_pixels(path):
    image = bpy.data.images.load(path)
    w, h = image.size
    pixels = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(h, w, 4)


def save_pixels(pixels, path):
    h, w = pixels.shape[:2]
    image = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = 'PNG'
    image.save()
    bpy.data.images.remove(image)


def render_row(obj, work, frame_prefix, front_only=False):
    """Front and side views of the base in each state (front_only: only the front view of the basis). Returns the
    frames of one row."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 260, 560
    scene.render.film_transparent = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new('World')
    for material in obj.data.materials:
        if material is None:
            continue
        colour = (0.85, 0.68, 0.58, 1.0)  # the face palette is not loaded: skin-like
        if material.use_nodes and material.node_tree.nodes.get('Principled BSDF') and not material.name.endswith('_Face'):
            colour = tuple(material.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value)
        material.diffuse_color = colour
    height = max(v.co.z for v in obj.data.vertices)
    camera = scene.objects.get('Check Camera')
    if camera is None:
        camera_data = bpy.data.cameras.new('Check Camera')
        camera_data.type = 'ORTHO'
        camera = bpy.data.objects.new('Check Camera', camera_data)
        scene.collection.objects.link(camera)
    camera.data.ortho_scale = height * 1.08
    scene.camera = camera
    keys = obj.data.shape_keys.key_blocks
    states = [('basis', {}), ('heavy', {'Body_Heavy': 1.0}), ('thin', {'Body_Thin': 1.0}),
              ('hair_short', {'Hair_Short': 1.0}), ('hair_full', {'Hair_Full': 1.0})]
    if front_only:
        states = states[:1]
    views = (('front', (0.0, -6.0, height / 2.0)), ('side', (6.0, 0.0, height / 2.0)))
    frames = []
    for view, location in (views[:1] if front_only else views):
        camera.location = location
        camera.rotation_euler = (Vector((0.0, 0.0, height / 2.0)) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()
        for state, values in states:
            for name in NEW_SHAPES:
                keys[name].value = values.get(name, 0.0)
            frame = os.path.join(work, f'{frame_prefix}_{view}_{state}.png')
            scene.render.filepath = frame
            bpy.ops.render.render(write_still=True)
            frames.append(frame)
    for name in NEW_SHAPES:
        keys[name].value = 0.0
    return frames


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = None
    if '--only' in argv:
        i = argv.index('--only')
        only = set(argv[i + 1].split(','))
        argv = argv[:i] + argv[i + 2:]
    if len(argv) < 2:
        raise SystemExit('usage: blender --background --factory-startup --python character_variants.py -- '
                         '<character dir> <output dir> [<check png>] [--only A,B]')
    characters, out_dir = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    check_png = os.path.abspath(argv[2]) if len(argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    work = tempfile.mkdtemp(prefix='character_variants_')
    failures = []
    report = dict(source='Liam\'s characters (Assets/Character), copied before opening', bases={})
    rows = []
    for base, spec in BASES.items():
        if only and base not in only:
            continue
        source = os.path.join(characters, base, base + '.fbx')
        obj, rig = import_copy(source, work)
        info = add_shapes(obj, rig)
        log(f'{base}: height {info["height"]} m, Body_Heavy up to {info["body_heavy_max_mm"]} mm, Body_Thin up to '
            f'{info["body_thin_max_mm"]} mm, {info["hair_vertices"]} hair vertices ({info["hair_short_on_skull"]} over the '
            f'skull), Hair_Short up to {info["hair_short_max_mm"]} mm, Hair_Full up to {info["hair_full_max_mm"]} mm')
        gen = os.path.join(out_dir, f'{base}_Gen.fbx')
        export(gen)
        outputs = {os.path.basename(gen): None}
        frames = render_row(obj, work, base) if check_png else None
        if spec['sleeves']:
            info['short_sleeve_faces'] = short_sleeves(obj)
            log(f'{base}: {info["short_sleeve_faces"]} faces of the top moved to the skin slot (short sleeves)')
            sleeves = os.path.join(out_dir, f'{base}_ShortSleeves.fbx')
            export(sleeves)
            outputs[os.path.basename(sleeves)] = None
            if frames is not None:
                # the short sleeves model from the front, after the five front views
                frames.insert(5, render_row(obj, work, base + '_sleeves', front_only=True)[0])
        if frames is not None:
            rows.append(frames)
        for path in list(outputs):
            outputs[path] = verify(os.path.join(out_dir, path), source, work, failures)
        info['outputs'] = outputs
        report['bases'][base] = info
    if check_png and rows:
        width = max(len(r) for r in rows)
        images = []
        for frames in rows:
            pics = [load_pixels(f) for f in frames]
            blank = np.ones_like(pics[0])
            while len(pics) < width:
                pics.insert(5, blank)  # rows without sleeves: an empty slot where the sleeves would be
            images.append(np.concatenate(pics, axis=1))
        sheet = np.concatenate(images[::-1], axis=0)  # Blender images start at the bottom row
        save_pixels(sheet, check_png)
        log(f'check image {check_png}: per base (rows) basis, Body_Heavy, Body_Thin, Hair_Short, Hair_Full, '
            f'short sleeves (front), then the five states from the side')
    with open(os.path.join(out_dir, 'Variants.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2)
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


if __name__ == '__main__':
    main()
