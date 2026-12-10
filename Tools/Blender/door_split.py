"""
Splits a door model into a frame and a leaf (change `working-doors`), so the leaf can swing on its own in Unity.

    blender --background --factory-startup --python Tools/Blender/door_split.py -- \
        <source fbx> <output dir> [<check jpg>]

The source is Liam's door (`Assets/ThirdParty/Sketchfab/HospitalDoor_anasrar/source/untitled.fbx`). The script works on
a copy in a temp folder; the source never changes. Steps:

1. Import the copy and cut every mesh into its loose parts (connected vertices).
2. The leaf slab is the loose part with the largest face (width x height, the two largest extents of the model). The
   other parts are measured against it: a part that reaches outside the slab's width or height (more than 1 cm) is a
   frame part (a jamb around the leaf); everything inside the slab's outline (a vision panel, its glass, the handles,
   which may stick out in depth) belongs to the leaf.
3. Frame parts found: export `HospitalDoor_Split.fbx` to the output dir with two objects, `Frame` and `Leaf`; the leaf's
   origin is on the hinge axis (the slab edge closest to the model's own origin, at the middle of the slab's depth), so
   Unity can turn the leaf around its own pivot. Meters, Blender's default FBX axes.
   No frame parts: nothing is exported (`RESULT no-split`): the whole model is the leaf, and Unity turns the whole model
   around the same hinge (the fallback of the design).
4. Optional: a small check image (Workbench, JPEG): the model from the front and from above, coloured by role (leaf slab,
   vision panel frame, glass, handles, frame parts) with a red bar on the hinge axis.

Exit code 0 for both results; 1 (and `FAILED ...`) when the model cannot be read.
"""
import bpy
import bmesh
import math
import os
import shutil
import sys
import tempfile

from mathutils import Vector

OUT_NAME = 'HospitalDoor_Split.fbx'
OUTSIDE_TOLERANCE = 0.01  # meters: a part this far outside the slab outline is a frame part

ROLE_COLORS = {
    'slab': (0.80, 0.80, 0.78, 1.0),
    'panel frame': (0.35, 0.55, 0.85, 1.0),
    'glass': (0.55, 0.90, 0.95, 1.0),
    'handle': (0.95, 0.75, 0.20, 1.0),
    'frame': (0.60, 0.30, 0.70, 1.0),
    'leaf part': (0.70, 0.70, 0.70, 1.0),
}


def log(message):
    print(f'[door_split] {message}', flush=True)


def fail(message):
    print(f'[door_split] FAILED {message}', flush=True)
    sys.exit(1)


def import_copy(source):
    temp = tempfile.mkdtemp(prefix='door_split_')
    copy = os.path.join(temp, os.path.basename(source))
    shutil.copyfile(source, copy)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=copy)
    shutil.rmtree(temp, ignore_errors=True)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    if not meshes:
        fail(f'no mesh in {source}')
    return meshes


def loose_parts(obj):
    """Loose parts of a mesh in world space: (vertex indices, material indices, min, max)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    matrix = obj.matrix_world
    seen = set()
    parts = []
    for start in bm.verts:
        if start.index in seen:
            continue
        stack, indices = [start], []
        seen.add(start.index)
        while stack:
            vert = stack.pop()
            indices.append(vert.index)
            for edge in vert.link_edges:
                other = edge.other_vert(vert)
                if other.index not in seen:
                    seen.add(other.index)
                    stack.append(other)
        index_set = set(indices)
        materials = sorted({f.material_index for f in bm.faces if f.verts[0].index in index_set})
        points = [matrix @ bm.verts[i].co for i in indices]
        low = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
        high = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
        parts.append({'object': obj, 'indices': indices, 'materials': materials, 'min': low, 'max': high})
    bm.free()
    return parts


def material_name(obj, index):
    slots = obj.data.materials
    return slots[index].name if index < len(slots) and slots[index] else ''


def role_of(part, is_frame):
    if is_frame:
        return 'frame'
    names = [material_name(part['object'], i).lower() for i in part['materials']]
    if any('glass' in n for n in names):
        return 'glass'
    if any('handle' in n for n in names):
        return 'handle'
    if any('frame' in n for n in names) and not any('door' in n for n in names):
        return 'panel frame'
    return 'leaf part'


def analyse(meshes):
    parts = [p for obj in meshes for p in loose_parts(obj)]
    size = Vector((max(p['max'][k] for p in parts) - min(p['min'][k] for p in parts) for k in range(3)))
    height_axis = max(range(3), key=lambda k: size[k])
    # The slab: the part with the largest face across the two largest extents of the whole model.
    order = sorted(range(3), key=lambda k: -size[k])
    face_axes = order[:2]
    slab = max(parts, key=lambda p: (p['max'][face_axes[0]] - p['min'][face_axes[0]]) *
                                    (p['max'][face_axes[1]] - p['min'][face_axes[1]]))
    depth_axis = min(range(3), key=lambda k: slab['max'][k] - slab['min'][k])
    width_axis = 3 - height_axis - depth_axis
    unit = (slab['max'][height_axis] - slab['min'][height_axis]) / 2.1  # the scene fits the leaf to 2.1 m
    tolerance = OUTSIDE_TOLERANCE * unit
    for part in parts:
        outside = any(part['min'][k] < slab['min'][k] - tolerance or part['max'][k] > slab['max'][k] + tolerance
                      for k in (width_axis, height_axis))
        part['is_frame'] = part is not slab and outside
        part['role'] = 'slab' if part is slab else role_of(part, part['is_frame'])
    # The hinge: the slab edge closest to the model origin (Liam: "hinge at its origin").
    origin = meshes[0].matrix_world.translation
    left, right = slab['min'][width_axis], slab['max'][width_axis]
    hinge_width = left if abs(left - origin[width_axis]) <= abs(right - origin[width_axis]) else right
    hinge = Vector((0.0, 0.0, 0.0))
    hinge[width_axis] = hinge_width
    hinge[depth_axis] = (slab['min'][depth_axis] + slab['max'][depth_axis]) / 2
    hinge[height_axis] = slab['min'][height_axis]
    return parts, slab, (width_axis, height_axis, depth_axis), hinge, unit


def report(parts, axes, hinge, unit):
    names = 'xyz'
    width_axis, height_axis, depth_axis = axes
    log(f'axes: width {names[width_axis]}, height {names[height_axis]}, depth {names[depth_axis]}; '
        f'1 m = {unit:.3f} model units (slab height = 2.1 m)')
    for part in sorted(parts, key=lambda p: -len(p['indices'])):
        mats = ', '.join(material_name(part['object'], i) for i in part['materials'])
        size = [(part['max'][k] - part['min'][k]) / unit for k in (width_axis, height_axis, depth_axis)]
        log(f'  part {part["role"]:<11} {len(part["indices"]):>4} vertices, materials [{mats}], '
            f'w x h x d {size[0]:.2f} x {size[1]:.2f} x {size[2]:.3f} m')
    log(f'hinge axis at {names[width_axis]} = {hinge[width_axis]:.3f}, {names[depth_axis]} = {hinge[depth_axis]:.3f}')


def split_and_export(parts, hinge, out_dir):
    """Frame parts into `Frame`, the rest into `Leaf` (origin on the hinge), exported as one FBX."""
    bpy.ops.object.select_all(action='DESELECT')
    sources = {p['object'] for p in parts}
    pieces = {'Frame': [], 'Leaf': []}
    for obj in sources:
        frame_indices = {i for p in parts if p['object'] is obj and p['is_frame'] for i in p['indices']}
        # Two copies of the object: delete the leaf vertices from one and the frame vertices from the other.
        for name, keep_frame in (('Frame', True), ('Leaf', False)):
            mesh = obj.data.copy()
            bm = bmesh.new()
            bm.from_mesh(mesh)
            bm.verts.ensure_lookup_table()
            drop = [v for v in bm.verts if (v.index in frame_indices) != keep_frame]
            bmesh.ops.delete(bm, geom=drop, context='VERTS')
            bm.to_mesh(mesh)
            bm.free()
            if not mesh.polygons:
                bpy.data.meshes.remove(mesh)
                continue
            copy = bpy.data.objects.new(f'{name}_{obj.name}', mesh)
            copy.matrix_world = obj.matrix_world.copy()
            bpy.context.scene.collection.objects.link(copy)
            pieces[name].append(copy)
        bpy.data.objects.remove(obj)
    for name, objects in pieces.items():
        bpy.ops.object.select_all(action='DESELECT')
        for obj in objects:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = objects[0]
        if len(objects) > 1:
            bpy.ops.object.join()
        bpy.context.view_layer.objects.active.name = name
    frame, leaf = bpy.data.objects['Frame'], bpy.data.objects['Leaf']
    bpy.ops.object.select_all(action='DESELECT')
    for obj in (frame, leaf):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)
    # The leaf's origin on the hinge axis.
    bpy.context.scene.cursor.location = hinge
    leaf.select_set(True)
    bpy.context.view_layer.objects.active = leaf
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, OUT_NAME)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             bake_space_transform=False, add_leaf_bones=False, bake_anim=False)
    log(f'wrote {path}: Frame ({len(frame.data.polygons)} faces) and Leaf ({len(leaf.data.polygons)} faces)')


def render_check(path, parts, axes, hinge, unit):
    width_axis, height_axis, depth_axis = axes
    scene = bpy.context.scene
    # One coloured copy per part, so every role has its own colour.
    materials = {}
    for role, color in ROLE_COLORS.items():
        mat = bpy.data.materials.new(f'Check {role}')
        mat.diffuse_color = color
        materials[role] = mat
    for obj in {p['object'] for p in parts}:
        obj.hide_render = True
    for n, part in enumerate(parts):
        obj = part['object']
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.verts.ensure_lookup_table()
        keep = set(part['indices'])
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep], context='VERTS')
        mesh = bpy.data.meshes.new(f'Check part {n}')
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.clear()
        mesh.materials.append(materials[part['role']])
        copy = bpy.data.objects.new(f'Check part {n}', mesh)
        copy.matrix_world = obj.matrix_world.copy()
        scene.collection.objects.link(copy)
    # A red bar on the hinge axis.
    height = (max(p['max'][height_axis] for p in parts) - min(p['min'][height_axis] for p in parts))
    bar = Vector(hinge)
    bar[height_axis] += height / 2
    bpy.ops.mesh.primitive_cylinder_add(radius=0.012 * unit, depth=height * 1.08, location=bar)
    hinge_bar = bpy.context.active_object
    axis_rotation = {0: (0.0, math.pi / 2, 0.0), 1: (math.pi / 2, 0.0, 0.0), 2: (0.0, 0.0, 0.0)}[height_axis]
    hinge_bar.rotation_euler = axis_rotation
    red = bpy.data.materials.new('Check hinge')
    red.diffuse_color = (0.9, 0.1, 0.1, 1.0)
    hinge_bar.data.materials.append(red)

    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 720, 480
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 80
    low = Vector((min(p['min'][k] for p in parts) for k in range(3)))
    high = Vector((max(p['max'][k] for p in parts) for k in range(3)))
    center = (low + high) / 2
    camera_data = bpy.data.cameras.new('Check Camera')
    camera_data.type = 'ORTHO'
    # The ortho scale covers the image width: the whole height plus a margin must fit in the (shorter) image height.
    camera_data.ortho_scale = height * 1.2 * scene.render.resolution_x / scene.render.resolution_y
    scene.world = bpy.data.worlds.new('Check World')
    scene.world.color = (0.18, 0.2, 0.24)
    camera = bpy.data.objects.new('Check Camera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    # Three quarter view from the front, a little from above, so the depth of the handles shows.
    view = Vector((0.0, 0.0, 0.0))
    view[depth_axis] = -1.0
    view[width_axis] = -0.6
    view[height_axis] = 0.35
    camera.location = center + view.normalized() * height * 3
    # The importer gives Blender's Z up; the camera's own Y points up.
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = path
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    log(f'check image {path} ({os.path.getsize(path) // 1024} KB)')


def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(args) < 2:
        fail('usage: door_split.py -- <source fbx> <output dir> [<check jpg>]')
    source, out_dir = args[0], args[1]
    check = args[2] if len(args) > 2 else None
    if not os.path.isfile(source):
        fail(f'source not found: {source}')
    meshes = import_copy(source)
    parts, slab, axes, hinge, unit = analyse(meshes)
    report(parts, axes, hinge, unit)
    frames = [p for p in parts if p['is_frame']]
    if check:
        render_check(check, parts, axes, hinge, unit)
    if frames:
        split_and_export(parts, hinge, out_dir)
        log(f'RESULT split: {len(frames)} frame part(s), {len(parts) - len(frames)} leaf part(s)')
    else:
        log('RESULT no-split: every part lies inside the leaf slab (no door frame in this model). '
            'Nothing exported: the whole model is the leaf and turns around the hinge (design decision 5).')


main()
