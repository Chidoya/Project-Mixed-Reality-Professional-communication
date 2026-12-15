"""
Builds the GPS sign: a round blue road sign with a white rim and a white arrow (the "mandatory straight ahead" look),
for the GPS at the top of the view in Prototype1 (`GpsSign`). The arrow is its own object, so Unity can turn it in the
plane of the sign to show the way.

    blender --background --factory-startup --python Tools/Blender/gps_sign.py -- \
        <output dir> [<check image folder>]

Everything is made from code (no download). The shape follows the reference picture Jalil gave (2026-12-15), measured
in units of the outer radius R: white rim 0.046 R wide; arrow tip at 0.70 R above the centre; barbs 0.38 R to each
side at 0.11 R up, with rounded tips; shaft 0.248 R wide down to 0.70 R below the centre. Colours: blue #1F429F
(sampled from the picture), white.

Output (in the output dir): `GpsSign.fbx` with three meshes, each object and mesh named the same:

- `Disc`: the blue plate (diameter 1 m, 3 cm thick), front face at y = 0, facing -Y (Blender's front view).
- `Rim`: the white ring on the front, 6 mm proud, with a small bevel on its front edges.
- `Arrow`: the white arrow on the front, 6 mm proud, bevelled. Its origin is the centre of the disc, so turning the
  object turns the arrow around the middle of the sign. At rest it points up (+Z).

One metre across: Unity scales it to the size of the HUD. Triangulated, flat normals. Exported with Apply Transform
(`bake_space_transform`), so the mesh data itself is Y-up and Unity needs no rotation on the objects. Materials
`GpsSign_Blue` and `GpsSign_White` (Unity's setup gives the renderers its own overlay materials).

Optional: two check images (Workbench, PNG): the sign from the front with flat colours (to compare with the picture)
and at three quarters with the arrow turned 40 degrees to the right (to see the depth and the pivot).

Exit code 0 and `RESULT ok`; 1 (and `FAILED ...`) when a part is missing after the build.
"""
import bmesh
import bpy
import math
import os
import sys

from mathutils import Matrix, Vector

OUT_NAME = 'GpsSign.fbx'
RADIUS = 0.5                  # metres: the sign is 1 m across, Unity scales it
THICKNESS = 0.03              # the plate
RAISE = 0.006                 # rim and arrow stand this far in front of the plate
BEVEL = 0.0025                # the front edges of rim and arrow
DISC_SEGMENTS = 128

RIM_WIDTH = 0.046             # in R (the picture: 14 of 302 pixels)
TIP_Y = 0.70                  # in R, the arrow tip above the centre
BARB_X, BARB_Y = 0.412, 0.112  # in R, the barb corner before rounding (rounded, the barbs reach 0.38 R)
BARB_ROUND = 0.03             # in R, the radius of the rounded barb tips
NECK_X, NECK_Y = 0.124, 0.134  # in R, where the barb meets the shaft
SHAFT_BOTTOM = -0.70          # in R

BLUE_SRGB = (31, 66, 159)
WHITE_SRGB = (255, 255, 255)


def log(message):
    print(f'[gps_sign] {message}', flush=True)


def fail(message):
    print(f'[gps_sign] FAILED {message}', flush=True)
    sys.exit(1)


def srgb_to_linear(value):
    c = value / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def material(name, srgb):
    mat = bpy.data.materials.new(name)
    linear = tuple(srgb_to_linear(c) for c in srgb) + (1.0,)
    mat.diffuse_color = linear  # Workbench (check images)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    if bsdf is not None:
        bsdf.inputs['Base Color'].default_value = linear
        bsdf.inputs['Roughness'].default_value = 0.6
    return mat


def fillet(points, index, radius, segments):
    """The corner points[index] of a closed 2D outline as an arc of the given radius (tangent to both edges)."""
    p = points[index]
    a = points[index - 1]
    b = points[(index + 1) % len(points)]
    u = (a - p).normalized()
    v = (b - p).normalized()
    half = math.acos(max(-1.0, min(1.0, u.dot(v)))) / 2
    along = radius / math.tan(half)
    start = p + u * along
    end = p + v * along
    centre = p + (u + v).normalized() * (radius / math.sin(half))
    a0 = math.atan2(start.y - centre.y, start.x - centre.x)
    a1 = math.atan2(end.y - centre.y, end.x - centre.x)
    sweep = a1 - a0
    # The short way round (the arc bulges away from the corner's inside).
    while sweep > math.pi:
        sweep -= 2 * math.pi
    while sweep < -math.pi:
        sweep += 2 * math.pi
    return [centre + Vector((math.cos(a0 + sweep * k / segments), math.sin(a0 + sweep * k / segments))) * radius
            for k in range(segments + 1)]


def arrow_outline():
    """The arrow outline in the XZ plane (x right, z up), counter clockwise seen from the front, in metres."""
    r = RADIUS
    corners = [
        Vector((0.0, TIP_Y)),
        Vector((-BARB_X, BARB_Y)),
        Vector((-NECK_X, NECK_Y)),
        Vector((-NECK_X, SHAFT_BOTTOM)),
        Vector((NECK_X, SHAFT_BOTTOM)),
        Vector((NECK_X, NECK_Y)),
        Vector((BARB_X, BARB_Y)),
    ]
    corners = [c * r for c in corners]
    outline = []
    for i, corner in enumerate(corners):
        if i in (1, 6):  # the barb tips are round in the picture; the arrow tip is sharp
            outline.extend(fillet(corners, i, BARB_ROUND * r, 6))
        else:
            outline.append(corner)
    return outline


def new_object(name, bm, mat):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(mat)
    for poly in mesh.polygons:
        poly.use_smooth = False
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def extrude_outline(bm, outline, front, back):
    """A prism from a closed outline (x, z) between y = front and y = back (front < back: front faces -Y)."""
    front_verts = [bm.verts.new((p.x, front, p.y)) for p in outline]
    back_verts = [bm.verts.new((p.x, back, p.y)) for p in outline]
    n = len(outline)
    # Seen from -Y (the front), x to the right and z up: a counter clockwise outline gives a normal towards -Y.
    bm.faces.new(front_verts)
    bm.faces.new(list(reversed(back_verts)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front_verts[j], front_verts[i], back_verts[i], back_verts[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])  # a closed prism: every normal outwards
    return front_verts


def circle(radius, segments):
    return [Vector((math.cos(2 * math.pi * k / segments), math.sin(2 * math.pi * k / segments))) * radius
            for k in range(segments)]


def build_disc(mat):
    bm = bmesh.new()
    extrude_outline(bm, circle(RADIUS, DISC_SEGMENTS), 0.0, THICKNESS)
    return new_object('Disc', bm, mat)


def build_rim(mat):
    bm = bmesh.new()
    outer = circle(RADIUS, DISC_SEGMENTS)
    inner = circle(RADIUS * (1 - RIM_WIDTH), DISC_SEGMENTS)
    front, back = -RAISE, 0.0
    of = [bm.verts.new((p.x, front, p.y)) for p in outer]
    ob = [bm.verts.new((p.x, back, p.y)) for p in outer]
    inf = [bm.verts.new((p.x, front, p.y)) for p in inner]
    inb = [bm.verts.new((p.x, back, p.y)) for p in inner]
    n = DISC_SEGMENTS
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((of[i], of[j], inf[j], inf[i]))    # front ring (towards -Y)
        bm.faces.new((ob[j], ob[i], inb[i], inb[j]))    # back ring (lies on the plate)
        bm.faces.new((of[j], of[i], ob[i], ob[j]))      # outer wall
        bm.faces.new((inb[j], inb[i], inf[i], inf[j]))  # inner wall (faces the centre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bevel_front_edges(bm, front)
    return new_object('Rim', bm, mat)


def build_arrow(mat):
    bm = bmesh.new()
    extrude_outline(bm, arrow_outline(), -RAISE, 0.0)
    bevel_front_edges(bm, -RAISE)
    return new_object('Arrow', bm, mat)


def bevel_front_edges(bm, front):
    edges = [e for e in bm.edges if all(abs(v.co.y - front) < 1e-6 for v in e.verts)
             and len(e.link_faces) == 2
             and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.5]
    bmesh.ops.bevel(bm, geom=edges, offset=BEVEL, offset_type='OFFSET', segments=2, profile=0.5, affect='EDGES',
                    clamp_overlap=True)
    bm.normal_update()


def triangulate(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    for poly in obj.data.polygons:
        poly.use_smooth = False


def check_front(obj):
    """Every face whose centre lies on the front plane points to -Y (the front)."""
    mesh = obj.data
    ys = [v.co.y for v in mesh.vertices]
    front = min(ys)
    wrong = sum(1 for p in mesh.polygons if abs(p.center.y - front) < 1e-6 and p.normal.y > -0.99)
    if wrong:
        fail(f'{obj.name}: {wrong} front faces do not face the front')


def export(objects, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, OUT_NAME)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False,
                             bake_anim=False, use_mesh_modifiers=False)
    log(f'wrote {path} ({os.path.getsize(path) // 1024} KB)')


def render_checks(folder, objects):
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.color_type = 'MATERIAL'
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = 800, 800
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Check World')
    scene.world.color = (0.216, 0.216, 0.216)  # grey #808080, like the picture
    camera_data = bpy.data.cameras.new('Check Camera')
    camera_data.type = 'ORTHO'
    camera_data.ortho_scale = RADIUS * 2.5
    camera = bpy.data.objects.new('Check Camera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera

    def shoot(name, location, light):
        scene.display.shading.light = light
        camera.location = location
        camera.rotation_euler = (Vector((0, 0, 0)) - location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(folder, name)
        bpy.ops.render.render(write_still=True)
        log(f'check image {scene.render.filepath}')

    shoot('gps_sign_front.png', Vector((0.0, -3.0, 0.0)), 'FLAT')
    arrow = next(o for o in objects if o.name == 'Arrow')
    arrow.rotation_euler = (0.0, math.radians(40.0), 0.0)  # Y points into the sign: + turns it clockwise from the front
    shoot('gps_sign_three_quarter_turned.png', Vector((-1.6, -2.4, 0.9)), 'STUDIO')
    arrow.rotation_euler = (0.0, 0.0, 0.0)


def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(args) < 1:
        fail('usage: gps_sign.py -- <output dir> [<check image folder>]')
    # Absolute: Blender reads a relative render path from the folder of the .blend file (none here), not the shell's.
    out_dir = os.path.abspath(args[0])
    checks = os.path.abspath(args[1]) if len(args) > 1 else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene.unit_settings.scale_length = 1.0
    blue = material('GpsSign_Blue', BLUE_SRGB)
    white = material('GpsSign_White', WHITE_SRGB)
    objects = [build_disc(blue), build_rim(white), build_arrow(white)]
    for obj in objects:
        triangulate(obj)
        check_front(obj)
        dims = obj.dimensions
        log(f'{obj.name}: {len(obj.data.polygons)} triangles, {dims.x:.3f} x {dims.y:.3f} x {dims.z:.3f} m, '
            f'origin {tuple(round(c, 3) for c in obj.location)}')
    if checks:
        render_checks(checks, objects)
    export(objects, out_dir)
    total = sum(len(o.data.polygons) for o in objects)
    log(f'RESULT ok: Disc, Rim and Arrow, {total} triangles')


main()
