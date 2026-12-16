"""
Renders the picture of the door hint sign: a generic VR controller seen from the side, its trigger orange, with an
orange arrow that shows the finger pulling it (`ClickableDoor`, change door-click). The sign on every working door of
Prototype1 shows this picture next to the text "Pull the trigger to open".

    blender --background --factory-startup --python Tools/Blender/door_trigger_hint.py -- \
        <output png> [<check image>]

Everything is made from code (no download) and the controller is a plain shape of our own, no brand's model: a rounded
head with a thumbstick on top, a grip under it, the trigger under the front of the head. Rendered with Workbench
(studio light, flat material colours, a dark outline), orthographic, 512 x 512, transparent background, view transform
Standard (the colours are what is written below, in sRGB).

Output: the PNG (RGBA, straight alpha). Optional: a check image, the same picture on the sign's white plate. Exit code
0 and `RESULT ok`; 1 (and `FAILED ...`) when the picture is almost empty, has no orange trigger or touches its edge.
"""
import bpy
import math
import os
import sys

import numpy as np
from mathutils import Euler, Vector

SIZE = 512
BODY_SRGB = (92, 98, 110)       # the controller: grey (the dark outline must still show on it)
STICK_SRGB = (40, 42, 48)       # the thumbstick: darker
TRIGGER_SRGB = (255, 150, 20)   # the trigger and the arrow: orange
PLATE_SRGB = (245, 247, 250)    # the sign's plate (for the check image only)


def log(message):
    print(f'[door_trigger_hint] {message}', flush=True)


def fail(message):
    print(f'FAILED {message}', flush=True)
    sys.exit(1)


def linear(srgb):
    """sRGB 0..255 to the linear 0..1 Blender keeps in its colours."""
    def one(c):
        c = c / 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (one(srgb[0]), one(srgb[1]), one(srgb[2]), 1.0)


def material(name, srgb):
    m = bpy.data.materials.new(name)
    m.diffuse_color = linear(srgb)
    m.roughness = 0.6
    return m


def ellipsoid(name, centre, radii, rotation_deg, mat, parent):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=1.0, location=(0, 0, 0))
    o = bpy.context.object
    o.name = name
    o.scale = radii
    o.rotation_euler = Euler([math.radians(a) for a in rotation_deg])
    o.location = centre
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    o.parent = parent
    return o


def cylinder(name, centre, radius, depth, rotation_deg, mat, parent, vertices=40):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=(0, 0, 0))
    o = bpy.context.object
    o.name = name
    o.rotation_euler = Euler([math.radians(a) for a in rotation_deg])
    o.location = centre
    o.data.materials.append(mat)
    bevel = o.modifiers.new('Bevel', 'BEVEL')
    bevel.width = min(radius, depth) * 0.3
    bevel.segments = 4
    bpy.ops.object.shade_smooth()
    o.parent = parent
    return o


def arc_arrow(name, centre, radius, start_deg, end_deg, thickness, mat, parent):
    """An arrow along a circle in the XZ plane (the side view), from start to end angle, the head at the end."""
    steps = 24
    points = []
    for i in range(steps + 1):
        a = math.radians(start_deg + (end_deg - start_deg) * i / steps)
        points.append(Vector((centre[0] + radius * math.cos(a), centre[1], centre[2] + radius * math.sin(a))))
    curve = bpy.data.curves.new(name + '_Shaft', 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = thickness
    curve.bevel_resolution = 6
    curve.use_fill_caps = True
    spline = curve.splines.new('POLY')
    spline.points.add(len(points) - 1)
    for p, v in zip(spline.points, points[:-2]):  # the last bit is the head
        p.co = (v.x, v.y, v.z, 1.0)
    for p in spline.points[len(points) - 2:]:
        p.co = (points[-3].x, points[-3].y, points[-3].z, 1.0)
    shaft = bpy.data.objects.new(name + '_Shaft', curve)
    bpy.context.collection.objects.link(shaft)
    shaft.data.materials.append(mat)
    shaft.parent = parent

    # The head: a cone from the end of the shaft along the tangent.
    tip = points[-1]
    base = points[-3]
    direction = (tip - base).normalized()
    length = (tip - base).length * 1.6
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=thickness * 3.0, radius2=0.0, depth=length, location=(0, 0, 0))
    head = bpy.context.object
    head.name = name + '_Head'
    head.rotation_mode = 'QUATERNION'
    head.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(direction)
    head.location = base + direction * (length / 2.0)
    head.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    head.parent = parent
    return shaft, head


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    body = material('Body', BODY_SRGB)
    stick = material('Stick', STICK_SRGB)
    trigger = material('Trigger', TRIGGER_SRGB)

    # One parent, turned a little so the side view shows some depth.
    bpy.ops.object.empty_add(location=(0, 0, 0))
    root = bpy.context.object
    root.name = 'Controller'

    # Forward is +X (to the right in the picture), up is +Z. A positive turn around Y leans the top of a part forward.
    # Head on top, the grip under its back half with the bottom towards the hand, the thumbstick on top.
    ellipsoid('Head', (0.012, 0.0, 0.026), (0.058, 0.033, 0.027), (0, -6, 0), body, root)
    ellipsoid('Grip', (-0.016, 0.0, -0.032), (0.024, 0.026, 0.062), (0, 18, 0), body, root)
    cylinder('Stick', (0.0, 0.0, 0.058), 0.0065, 0.014, (0, -6, 0), stick, root)
    cylinder('StickCap', (-0.0009, 0.0, 0.066), 0.014, 0.005, (0, -6, 0), stick, root)
    # The trigger: a paddle hanging under the front of the head, its bottom leaning back towards the grip.
    pivot = (0.038, 0.0, 0.006)
    ellipsoid('Trigger', (0.040, -0.004, -0.016), (0.009, 0.011, 0.027), (0, 24, 0), trigger, root)
    # The pull: an arc around the top of the trigger, in front of it, ending in a head that points back to the grip.
    arc_arrow('Pull', (pivot[0], -0.035, pivot[2]), 0.058, -2.0, -72.0, 0.0045, trigger, root)

    root.rotation_euler = Euler((0.0, 0.0, math.radians(-15.0)))

    # Orthographic camera from the front of the picture (-Y), looking at +Y, framed on everything with a margin.
    cam_data = bpy.data.cameras.new('Camera')
    cam_data.type = 'ORTHO'
    cam = bpy.data.objects.new('Camera', cam_data)
    bpy.context.collection.objects.link(cam)
    cam.rotation_euler = Euler((math.radians(90.0), 0.0, 0.0))
    scene.camera = cam
    bpy.context.view_layer.update()
    lo, hi = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for o in scene.objects:
        if o.type not in {'MESH', 'CURVE'}:
            continue
        evaluated = o.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        for v in mesh.vertices:
            w = evaluated.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
        evaluated.to_mesh_clear()
    cam.location = ((lo.x + hi.x) / 2.0, -1.0, (lo.z + hi.z) / 2.0)
    cam_data.ortho_scale = max(hi.x - lo.x, hi.z - lo.z) * 1.12
    log(f'controller {hi.x - lo.x:.3f} x {hi.z - lo.z:.3f} m, ortho scale {cam_data.ortho_scale:.3f}')

    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.render_aa = '32'
    shading = scene.display.shading
    shading.light = 'FLAT'          # the colours exactly as written (a pictogram, the outline shows the parts)
    shading.color_type = 'MATERIAL'
    shading.show_object_outline = True
    shading.object_outline_color = (0.02, 0.02, 0.025)
    shading.show_cavity = True       # a little shading on the edges, so the round parts still read as round
    shading.cavity_type = 'SCREEN'
    shading.curvature_ridge_factor = 1.0
    shading.curvature_valley_factor = 1.0
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'
    scene.render.film_transparent = True
    scene.render.resolution_x = SIZE
    scene.render.resolution_y = SIZE
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.image_settings.color_depth = '8'


def check(path):
    image = bpy.data.images.load(path)
    w, h = image.size
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(image)
    alpha = pixels[..., 3]
    covered = float((alpha > 0.5).mean())
    orange = np.array(TRIGGER_SRGB, dtype=np.float32) / 255.0
    near = np.abs(pixels[..., :3] - orange).max(axis=-1) < 0.25
    trigger_share = float((near & (alpha > 0.5)).mean())
    rows = np.where((alpha > 0.5).any(axis=1))[0]
    cols = np.where((alpha > 0.5).any(axis=0))[0]
    margin = min(rows.min(), cols.min(), h - 1 - rows.max(), w - 1 - cols.max()) if len(rows) else -1
    log(f'picture covers {covered:.1%}, orange (trigger and arrow) {trigger_share:.1%}, margin {margin} px')
    if covered < 0.12:
        fail(f'the picture is almost empty ({covered:.1%})')
    if trigger_share < 0.01:
        fail('no orange trigger in the picture')
    if margin < 4:
        fail(f'the controller touches the edge of the picture (margin {margin} px)')
    return pixels


def write_check(pixels, path):
    """The picture on the white plate (the plate colour is what the sign shows)."""
    h, w = pixels.shape[:2]
    plate = np.array(PLATE_SRGB, dtype=np.float32) / 255.0
    rgb = pixels[..., :3] * pixels[..., 3:4] + plate * (1.0 - pixels[..., 3:4])
    out = bpy.data.images.new('check', w, h, alpha=False)
    out.pixels.foreach_set(np.concatenate([rgb, np.ones((h, w, 1), np.float32)], axis=-1).ravel())
    out.filepath_raw = path
    out.file_format = 'PNG'
    out.save()
    bpy.data.images.remove(out)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if not argv:
        fail('usage: -- <output png> [<check image>]')
    output = os.path.abspath(argv[0])
    check_path = os.path.abspath(argv[1]) if len(argv) > 1 else None
    os.makedirs(os.path.dirname(output), exist_ok=True)

    build()
    bpy.context.scene.render.filepath = output
    bpy.ops.render.render(write_still=True)
    log(f'wrote {output}')
    pixels = check(output)
    if check_path:
        os.makedirs(os.path.dirname(check_path), exist_ok=True)
        write_check(pixels, check_path)
        log(f'wrote {check_path}')
    print('RESULT ok', flush=True)


if __name__ == '__main__':
    main()
