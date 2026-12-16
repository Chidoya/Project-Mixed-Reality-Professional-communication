"""
hospital-kit: takes the furniture for Liam's U-ward out of the hospital download (hospital/source/hospital.glb, a
Sketchfab model, CC-BY; not in git) at full detail, one FBX per piece, and makes its bed electric.

Run (Blender 4.5, from the repository root):
    blender --background --factory-startup --python Tools/Blender/hospital_kit.py -- \
        hospital/source/hospital.glb Assets/ThirdParty/Sketchfab/HospitalKit docs/Screenshots/hospital_kit

What it does:
1. Imports the GLB. Every piece of furniture is a group of meshes under the assembly ("Node_..."); the first instance
   of each kind in PROPS is used. Its meshes are joined (same triangles, same materials; nothing is decimated or
   removed), turned so the group's own rotation is gone and its front looks at -Y (YAW), and put with the middle of
   its footprint on the origin and its lowest point at 0.
2. The bed (group BED_GROUP: the bed and the gas panel on the wall above it). The download's bed is a hand-cranked
   bed with its back rest fixed at ~19 degrees, the mattress in the same triangle soup as the frame. Liam's ElectricBed
   needs a head section that turns around a hinge, flat at 0 degrees:
   - the faces of the back rest (mattress, its frame and the strut under it, HEAD_* below) become Mattress_Head;
   - Mattress_Head is turned down around the hinge (where the back rest meets the flat mattress) until it is flat;
   - the bed is made BED_LENGTH long (2.15 m, a real hospital bed; the download's is 1.71 m with a 1.40 m mattress,
     too short for a lying adult). Length and width get the same factor, the height stays (mattress at 0.57 m);
   - a pillow is added on the head section (the download has none);
   - the gas panel becomes its own piece (BedHeadPanel), for the wall above the bed head.
   The hinge and the rest of ElectricBed (HeadSection, remote, cord, motor) are made in Unity (HospitalKitSetup).
3. Writes the textures the pieces use (the GLB's own images, unchanged) to <out>/Textures and kit.json: per piece its
   FBX, triangles and size, the bed's measures, and per material its colour (sRGB), metallic, roughness, texture and
   whether it is see-through. HospitalKitSetup makes URP materials from it.
4. Check renders in <check dir>: every piece from the front, and the bed (split, flat, raised in Unity later).
"""
import bpy, bmesh, json, math, os, shutil, sys
from mathutils import Vector, Matrix

# Piece -> the group (first instance) in the GLB, and the turn (degrees around Z) that puts its front at -Y.
PROPS = {
    'IVStand': ('Node_8734', 0),
    'BedsideCabinet': ('Node_10030', 0),
    'OfficeChair': ('Node_11339', 0),
    'Monitor': ('Node_11255', -90),
    'Keyboard': ('Node_11675', 0),
    'WaitingBench': ('Node_13255', 0),
}
BED_GROUP = 'Node_1056'
BED_NODE = 'Node_1132'
BED_LENGTH = 2.15
# The back rest, measured on the download's bed (u: from the head end along the bed, w: across, z: up, metres,
# before scaling). The back rest top runs from (u 0.154, z 0.741) to the hinge (u 0.662, z 0.569).
HEAD_U = (0.10, 0.665)
HEAD_W = (0.035, 0.676)
HEAD_DEPTH = 0.12          # faces up to this far below the back rest top belong to it
HINGE_U = 0.662
STRUT_MESH = '3DGeom-48'   # the strut that holds the back rest: turns with it (it would poke through the flat mattress)
PILLOW = (0.52, 0.36, 0.11)  # width, depth, thickness
PILLOW_FROM_HEAD_END = 0.24  # its middle from the head end of the mattress

argv = sys.argv[sys.argv.index('--') + 1:]
GLB, OUT, CHECK = (os.path.abspath(a) for a in argv[:3])  # Blender reads a relative render path from its own folder


def log(msg):
    print('[hospital_kit] ' + msg, flush=True)


def tris(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def bounds(objs):
    lo = Vector((1e9,) * 3)
    hi = Vector((-1e9,) * 3)
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            lo = Vector(map(min, lo, w))
            hi = Vector(map(max, hi, w))
    return lo, hi


def group_meshes(group, only=None):
    return [m for m in group.children_recursive if m.type == 'MESH' and (only is None or m in only)]


def group_yaw(group):
    """The group's turn around the vertical (world Z). Its full rotation also holds the GLB's Y-up to Z-up turn, so
    only the heading of one of its horizontal axes is used."""
    r = group.matrix_world.to_quaternion()
    for axis in (Vector((1, 0, 0)), Vector((0, 0, 1)), Vector((0, 1, 0))):
        v = r @ axis
        if abs(v.z) < 0.5:
            return math.atan2(v.y, v.x)
    return 0.0


def bake(meshes, name, yaw):
    """Copies the meshes into one object, world coordinates turned back by the group's heading (yaw, radians)."""
    inv = Matrix.Rotation(-yaw, 4, 'Z')
    copies = []
    for m in meshes:
        data = m.data.copy()
        data.transform(inv @ m.matrix_world)
        if m.matrix_world.determinant() < 0:
            data.flip_normals()
        o = bpy.data.objects.new(m.name + '_copy', data)
        bpy.context.scene.collection.objects.link(o)
        copies.append(o)
    with bpy.context.temp_override(active_object=copies[0], selected_editable_objects=copies,
                                   selected_objects=copies):
        bpy.ops.object.join()
    obj = copies[0]
    obj.name = name
    obj.data.name = name
    return obj


def place(obj, yaw_degrees):
    """Turns the object around Z, then puts the middle of its footprint on the origin and its bottom at 0."""
    obj.data.transform(Matrix.Rotation(math.radians(yaw_degrees), 4, 'Z'))
    lo, hi = bounds([obj])
    obj.data.transform(Matrix.Translation(Vector(((lo.x + hi.x) / -2, (lo.y + hi.y) / -2, -lo.z))))


def split_faces(obj, keep, name):
    """Moves the faces for which keep(vertex) is true for every vertex to a new object. Returns it (or None)."""
    # Every vertex, not the middle: the soup has long faces that run past the hinge, and those must stay with the frame.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    mats = obj.data.materials
    bm.faces.index_update()
    picked_ids = {f.index for f in bm.faces if all(keep(v.co) for v in f.verts)}
    if not picked_ids:
        bm.free()
        return None
    other = bm.copy()
    other.faces.index_update()  # a copy keeps the order of the faces
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in picked_ids], context='FACES')
    bmesh.ops.delete(other, geom=[f for f in other.faces if f.index in picked_ids], context='FACES')
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    other.to_mesh(obj.data)
    other.free()
    for m in mats:
        data.materials.append(m)
    new = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(new)
    return new


def build_bed():
    group = bpy.data.objects[BED_GROUP]
    bed_node = bpy.data.objects[BED_NODE]
    rotation = group_yaw(group)
    bed_meshes = group_meshes(bed_node)
    panel_meshes = [m for m in group_meshes(group) if m not in bed_meshes]
    # The strut by its source mesh: it is not part of the back rest's region.
    strut = [m for m in bed_meshes if m.name.split('.')[0] == STRUT_MESH]
    frame = bake([m for m in bed_meshes if m not in strut], 'Frame', rotation)
    strut_obj = bake(strut, 'Strut', rotation) if strut else None
    panel = bake(panel_meshes, 'BedHeadPanel', rotation)

    # Turn so the head end (towards the panel) is at +Y, the foot end (the front) at -Y.
    flo, fhi = bounds([frame])
    plo, phi = bounds([panel])
    centre = (flo + fhi) / 2
    to_panel = ((plo + phi) / 2 - centre)
    to_panel.z = 0
    yaw = math.degrees(math.atan2(to_panel.x, to_panel.y))  # angle from +Y to the panel direction
    yaw = round(yaw / 90.0) * 90.0  # the panel is not exactly behind the middle; the bed is square to its group
    turn = Matrix.Rotation(math.radians(yaw), 4, 'Z')
    for o in [frame, panel] + ([strut_obj] if strut_obj else []):
        o.data.transform(turn)
    flo, fhi = bounds([frame])
    length, width = fhi.y - flo.y, fhi.x - flo.x
    log(f'bed {length:.3f} x {width:.3f} x {fhi.z - flo.z:.3f} m (turned {yaw:.1f} deg)')
    if length < width:
        raise SystemExit('the bed is not along Y after the turn')

    def u_of(p):  # from the head end along the bed
        return fhi.y - p.y

    def w_of(p):
        return p.x - flo.x

    def z_of(p):
        return p.z - flo.z

    def top_at(u):  # the back rest top
        return 0.569 + (HINGE_U - u) * (0.741 - 0.569) / (HINGE_U - 0.154)

    def in_back_rest(p):
        u, w, z = u_of(p), w_of(p), z_of(p)
        return HEAD_U[0] <= u <= HEAD_U[1] and HEAD_W[0] <= w <= HEAD_W[1] and z >= top_at(u) - HEAD_DEPTH

    # The mattress top is one polygon from the head end to the foot end, triangulated across the hinge: cut every face
    # on the hinge line first, so the back rest's faces end there.
    hinge_y = fhi.y - HINGE_U
    for o in [frame] + ([strut_obj] if strut_obj else []):
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), dist=1e-5,
                               plane_co=Vector((0.0, hinge_y, 0.0)), plane_no=Vector((0.0, 1.0, 0.0)))
        bm.to_mesh(o.data)
        bm.free()
    head = split_faces(frame, in_back_rest, 'Mattress_Head')
    if strut_obj is not None:
        strut_head = split_faces(strut_obj, lambda p: u_of(p) <= HEAD_U[1] and z_of(p) > 0.40, 'StrutHead')
        if strut_head is not None:
            with bpy.context.temp_override(active_object=head, selected_editable_objects=[head, strut_head],
                                           selected_objects=[head, strut_head]):
                bpy.ops.object.join()
        if len(strut_obj.data.polygons):
            with bpy.context.temp_override(active_object=frame, selected_editable_objects=[frame, strut_obj],
                                           selected_objects=[frame, strut_obj]):
                bpy.ops.object.join()
        else:
            bpy.data.objects.remove(strut_obj)
    log(f'back rest: {tris(head)} triangles, frame {tris(frame)}')

    # Flat: turn the back rest down around the hinge line (across the bed, at the top of the mattress).
    hinge = Vector((0.0, fhi.y - HINGE_U, flo.z + 0.569))
    angle = math.atan2(0.741 - 0.569, HINGE_U - 0.154)
    # Head end is +Y: turning around +X by -angle brings +Y points down.
    down = Matrix.Translation(hinge) @ Matrix.Rotation(-angle, 4, 'X') @ Matrix.Translation(-hinge)
    head.data.transform(down)
    log(f'back rest turned flat by {math.degrees(angle):.1f} deg')

    # Real length: length and width by the same factor, the height as it is.
    factor = BED_LENGTH / length
    c = Vector(((flo.x + fhi.x) / 2, (flo.y + fhi.y) / 2, 0))
    grow = Matrix.Translation(c) @ Matrix.Diagonal((factor, factor, 1.0, 1.0)) @ Matrix.Translation(-c)
    for o in (frame, head):
        o.data.transform(grow)
    log(f'bed scaled x{factor:.3f} in length and width')

    # Origin: the middle of the footprint, on the floor.
    lo, hi = bounds([frame, head])
    shift = Matrix.Translation(Vector(((lo.x + hi.x) / -2, (lo.y + hi.y) / -2, -lo.z)))
    for o in (frame, head):
        o.data.transform(shift)
    lo, hi = bounds([frame, head])
    hlo, hhi = bounds([head])

    # The pillow: a soft block on the head section, near the head end of the mattress.
    mattress_top = hhi.z
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(PILLOW), verts=bm.verts)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.045, segments=4, affect='EDGES', profile=0.6)
    data = bpy.data.meshes.new('Pillow')
    bm.to_mesh(data)
    bm.free()
    for p in data.polygons:
        p.use_smooth = True
    pillow = bpy.data.objects.new('Pillow', data)
    bpy.context.scene.collection.objects.link(pillow)
    mattress_head_end = max(v.co.y for v in head.data.vertices if v.co.z > mattress_top - 0.03)
    data.transform(Matrix.Translation(Vector((0.0, mattress_head_end - PILLOW_FROM_HEAD_END, mattress_top + PILLOW[2] / 2 - 0.015))))
    mat = bpy.data.materials.new('Kit_Pillow')
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes['Principled BSDF']
    bsdf.inputs['Base Color'].default_value = (0.92, 0.93, 0.94, 1.0)
    bsdf.inputs['Roughness'].default_value = 0.9
    data.materials.append(mat)

    # Footboard: the highest point in the last 8 cm of the foot end (-Y), and the outside of the foot end.
    foot = [v.co for v in frame.data.vertices if v.co.y < lo.y + 0.25]
    footboard_top = max(p.z for p in foot)
    place(panel, 0)
    measures = {
        'length': round(hi.y - lo.y, 4), 'width': round(hi.x - lo.x, 4), 'height': round(hi.z - lo.z, 4),
        'mattress_top': round(mattress_top, 4),
        'footboard_top': round(footboard_top, 4),
        'foot_end_y': round(lo.y, 4),
        'scale': round(factor, 4),
        'back_rest_degrees': round(math.degrees(angle), 2),
        'panel_bottom': 0.823,
    }
    log(f'bed measures {measures}')
    return [frame, head, pillow], panel, measures


def srgb(c):
    c = max(0.0, min(1.0, c))
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def material_info(mat):
    info = {'name': mat.name, 'color': [1, 1, 1, 1], 'metallic': 0.0, 'roughness': 0.5, 'texture': None,
            'transparent': False}
    if not mat.use_nodes:
        return info
    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is None:
        return info
    base = bsdf.inputs['Base Color']
    col = list(base.default_value)
    info['color'] = [round(srgb(col[0]), 4), round(srgb(col[1]), 4), round(srgb(col[2]), 4), 1.0]
    alpha = bsdf.inputs['Alpha']
    a = alpha.default_value if not alpha.is_linked else 1.0
    info['color'][3] = round(a, 4)
    info['metallic'] = round(bsdf.inputs['Metallic'].default_value, 3) if not bsdf.inputs['Metallic'].is_linked else 0.0
    info['roughness'] = round(bsdf.inputs['Roughness'].default_value, 3) if not bsdf.inputs['Roughness'].is_linked else 0.5
    info['transparent'] = a < 0.999 or getattr(mat, 'surface_render_method', 'DITHERED') == 'BLENDED' and a < 0.999
    if base.is_linked:
        node = base.links[0].from_node
        while node.type not in ('TEX_IMAGE',) and node.inputs and any(i.is_linked for i in node.inputs):
            node = next(i for i in node.inputs if i.is_linked).links[0].from_node
        if node.type == 'TEX_IMAGE' and node.image:
            info['texture'] = node.image.name
            info['color'][:3] = [1.0, 1.0, 1.0]
            vec = node.inputs['Vector']
            if vec.is_linked and vec.links[0].from_node.type == 'MAPPING':
                mp = vec.links[0].from_node
                info['mapping'] = {'location': list(mp.inputs['Location'].default_value)[:2],
                                   'scale': list(mp.inputs['Scale'].default_value)[:2],
                                   'rotation': mp.inputs['Rotation'].default_value[2]}
    return info


def write_image(img, folder):
    ext = {'JPEG': '.jpg', 'PNG': '.png'}.get(img.file_format, '.png')
    path = os.path.join(folder, img.name + ext)
    if img.packed_file is not None:
        with open(path, 'wb') as f:
            f.write(img.packed_file.data)
    else:
        img.filepath_raw = path
        img.save()
    return os.path.basename(path)


def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='OFF',
                             add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, path_mode='STRIP',
                             axis_forward='-Z', axis_up='Y')


def render_front(objs, path, size=600):
    scene = bpy.context.scene
    hidden = []
    for o in scene.objects:
        if o.type == 'MESH' and o not in objs:
            o.hide_render = True
            hidden.append(o)
    lo, hi = bounds(objs)
    centre = (lo + hi) / 2
    r = max((hi - lo).length / 2, 0.05)
    cam = scene.camera
    cam.data.type = 'PERSP'
    cam.data.lens = 50
    d = r / math.tan(math.radians(17)) * 1.15
    # From the front (-Y), a little from the right and above.
    cam.location = centre + Vector((0.45, -1.0, 0.45)).normalized() * d
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for o in hidden:
        o.hide_render = False


def render_side(objs, path, frame_objs):
    """From the side (+X), orthographic, framed on frame_objs: the bed's parts on the same scale."""
    scene = bpy.context.scene
    hidden = []
    for o in scene.objects:
        if o.type == 'MESH' and o not in objs:
            o.hide_render = True
            hidden.append(o)
    lo, hi = bounds(frame_objs)
    centre = (lo + hi) / 2
    cam = scene.camera
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(hi.y - lo.y, hi.z - lo.z) * 1.1
    cam.location = centre + Vector((5.0, 0.0, 0.0))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.resolution_x, scene.render.resolution_y = 900, 450
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for o in hidden:
        o.hide_render = False


def setup_render():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE_NEXT'
    scene.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new('W')
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.55, 0.57, 0.6, 1)
    world.node_tree.nodes['Background'].inputs[1].default_value = 0.6
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.0
    so = bpy.data.objects.new('sun', sun)
    scene.collection.objects.link(so)
    so.rotation_euler = (0.8, 0.2, -0.4)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    scene.collection.objects.link(cam)
    cam.data.clip_start = 0.01
    scene.camera = cam


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=GLB)
    source = [o for o in bpy.context.scene.objects]
    models = os.path.join(OUT, 'Models')
    textures = os.path.join(OUT, 'Textures')
    for d in (models, textures, CHECK):
        os.makedirs(d, exist_ok=True)

    pieces = {}
    for name, (node, yaw) in PROPS.items():
        group = bpy.data.objects[node]
        obj = bake(group_meshes(group), name, group_yaw(group))
        place(obj, yaw)
        pieces[name] = [obj]
    bed_parts, panel, bed = build_bed()
    pieces['Bed'] = bed_parts
    pieces['BedHeadPanel'] = [panel]

    # Only the pieces stay: the rest of the download is not exported (and not rendered).
    keep = {o for objs in pieces.values() for o in objs}
    for o in source:
        if o.type == 'MESH' and o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    setup_render()

    report = {'source': 'hospital/source/hospital.glb (Sketchfab, CC-BY)', 'pieces': [], 'bed': bed, 'materials': {}}
    for name, objs in pieces.items():
        lo, hi = bounds(objs)
        path = os.path.join(models, name + '.fbx')
        export(objs, path)
        piece = {'name': name, 'fbx': f'Models/{name}.fbx', 'triangles': sum(tris(o) for o in objs),
                 'size_xyz': [round(v, 4) for v in hi - lo], 'objects': [o.name for o in objs],
                 'materials': sorted({m.name for o in objs for m in o.data.materials if m})}
        report['pieces'].append(piece)
        for o in objs:
            for m in o.data.materials:
                if m and m.name not in report['materials']:
                    report['materials'][m.name] = material_info(m)
        render_front(objs, os.path.join(CHECK, f'kit_{name}.png'))
        if name == 'Bed':
            for part in objs:
                render_side([part], os.path.join(CHECK, f'kit_Bed_{part.name}_side.png'), objs)
            render_side(objs, os.path.join(CHECK, 'kit_Bed_side.png'), objs)
        log(f'{name}: {piece["triangles"]} triangles, {piece["size_xyz"]}')

    for info in report['materials'].values():
        if info['texture']:
            info['texture'] = 'Textures/' + write_image(bpy.data.images[info['texture']], textures)
    report['materials'] = list(report['materials'].values())  # lists: Unity's JsonUtility reads no dictionaries
    with open(os.path.join(OUT, 'kit.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=1)
    log(f'{len(pieces)} pieces, {len(report["materials"])} materials, '
        f'{sum(p["triangles"] for p in report["pieces"])} triangles in all')
    print('RESULT ok')


main()
