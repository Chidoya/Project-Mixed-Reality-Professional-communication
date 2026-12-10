"""
Makes the Quest-ready surgical nurse from the downloaded "nurse-surgical-rigged" model (change character-variations).

    blender --background --factory-startup --python Tools/Blender/nurse_surgical.py -- <download dir> <output dir> [<check png>]

<download dir>  the folder with source/Nurse_Woman_FBX.fbx and textures/ (never changed: the script works on a copy)
<output dir>    e.g. Assets/_Project/Art/Generated/Characters/NurseSurgical (NurseSurgical.fbx, the textures, NurseSurgical.json)
<check png>     optional: a render of the rest pose and of a posed arm (the weights test), side by side

What it does:
1. Reads the skin of the FBX with Blender's bundled parser (io_scene_fbx.parse_fbx): per Skin deformer the Clusters with
   their Indexes, Weights, the bone (an FBX Null node) and the bind matrices (Transform, TransformLink). Blender's own
   importer turns those Null bones into Empties and drops the weights, so it only gives us the meshes and the UVs.
2. Puts every mesh in its bind pose (the bind matrices of the clusters) and stands it upright: the file's bind pose lies
   on its back (height along -Y), its rest skeleton stands up (height along +Z).
3. Builds an armature with Liam's 25 bones (mixamorig: names and parent chain, as in Assets/Character) at the bind
   positions, and vertex groups from the clusters. Weights of bones Liam's rig does not have (fingers, Biped as hips) go
   to the nearest kept bone. Hair, cap and mask are weighted to the Head only: scaling the Head bone to 0 hides them.
4. Hair: the download's hair is ~100 sparse alpha cards tight to the skull (made for under the cap) that fall apart when
   decimated, so the hair is rebuilt as a shell over the scalp the cap covers, with a hairline and a bun (see PARTS).
5. Removes the eyelashes and the inside of the mouth (teeth, tongue, the mouth bag; the lips are closed), decimates the
   eyes and keeps them in the body (no holes in the face), removes the skin that the top, the trousers and the shoes
   always cover, moves the skin under the gloves to its own part (Hands), and decimates every part to its budget (the
   face and the rest of the body each with their own budget; at most 3,000 triangles in total). Weights: at most 4 per
   vertex, normalized, no vertex without a weight.
6. Textures: only the diffuse map, at most 1024 (body) and 512 (the rest). The clothes, the cap and the hair become a
   grey "detail" map: Unity multiplies it with the colour of the material, so a variation can recolour them (the mean
   colour of the original is written to NurseSurgical.json as the default colour).
7. Exports NurseSurgical.fbx with the same settings as Liam's characters (meters, Blender's default axes), with the
   parts as separate meshes: Body, Hands, Hair, Top, Bottom, Shoes, Hat, Mask, Gloves (materials NurseSurgical_<slot>).
8. Checks: triangles per part and in total, every vertex weighted, a posed left arm moves the sleeve and the glove.
   Exits with code 1 when a check fails.
9. Face (change blender-variation-assets): the 14 face shape keys of Liam's FaceController on the Body (nurse_face.py),
   so Liam's PerceivedNurse can make her smile or look stern. With a check image also <check>_faces.png: the head in
   Liam's expressions (FacePresets).
"""
import bpy
import bmesh
import json
import math
import os
import shutil
import sys
import tempfile
import collections

import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from io_scene_fbx import parse_fbx

sys.dont_write_bytecode = True  # no __pycache__ next to the scripts
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nurse_face  # noqa: E402  (next to this script)

FBX_FILE = os.path.join('source', 'Nurse_Woman_FBX.fbx')
TEXTURE_FILE = os.path.join('textures', 'Nurse Woman1_{}_{}.png')
PREFIX = 'mixamorig:'
OUT_NAME = 'NurseSurgical'
MAX_TRIANGLES = 3000

# Liam's skeleton (Assets/Character/*/*.fbx): 25 bones, parents first.
BONES = [
    ('Hips', None), ('Spine', 'Hips'), ('Spine1', 'Spine'), ('Spine2', 'Spine1'), ('Neck', 'Spine2'),
    ('Head', 'Neck'), ('HeadTop_End', 'Head'),
    ('LeftShoulder', 'Spine2'), ('LeftArm', 'LeftShoulder'), ('LeftForeArm', 'LeftArm'), ('LeftHand', 'LeftForeArm'),
    ('RightShoulder', 'Spine2'), ('RightArm', 'RightShoulder'), ('RightForeArm', 'RightArm'), ('RightHand', 'RightForeArm'),
    ('LeftUpLeg', 'Hips'), ('LeftLeg', 'LeftUpLeg'), ('LeftFoot', 'LeftLeg'), ('LeftToeBase', 'LeftFoot'),
    ('LeftToe_End', 'LeftToeBase'),
    ('RightUpLeg', 'Hips'), ('RightLeg', 'RightUpLeg'), ('RightFoot', 'RightLeg'), ('RightToeBase', 'RightFoot'),
    ('RightToe_End', 'RightToeBase'),
]
KEPT = {name for name, _ in BONES}
# The FBX node of a bone when the name differs (the file's hips are "Biped").
SOURCE_NODE = {'Hips': 'Biped'}
# Bone tails: toward this child (else straight on).
TAIL_TOWARD = {
    'Hips': 'Spine', 'Spine': 'Spine1', 'Spine1': 'Spine2', 'Spine2': 'Neck', 'Neck': 'Head', 'Head': 'HeadTop_End',
    'LeftShoulder': 'LeftArm', 'LeftArm': 'LeftForeArm', 'LeftForeArm': 'LeftHand', 'LeftHand': 'LeftHandMiddle1',
    'RightShoulder': 'RightArm', 'RightArm': 'RightForeArm', 'RightForeArm': 'RightHand', 'RightHand': 'RightHandMiddle1',
    'LeftUpLeg': 'LeftLeg', 'LeftLeg': 'LeftFoot', 'LeftFoot': 'LeftToeBase', 'LeftToeBase': 'LeftToe_End',
    'RightUpLeg': 'RightLeg', 'RightLeg': 'RightFoot', 'RightFoot': 'RightToeBase', 'RightToeBase': 'RightToe_End',
}

# The parts of the export (one mesh each), in this order. source: the model in the download; slot: the material
# suffix (NurseSurgical_<slot>, the slot a variation colours); budget: triangles; texture: key in the download's file
# names; size: max texture size; recolor: grey detail map + default colour (a variation can recolour it); head_only:
# weighted to the Head only (hidden with the head); inflate: pushed out along the normals (meters), so the decimated
# skin under it does not poke through; split_by: the skin of the source that this part covers (the hands under the
# gloves): a variation with gloves hides "Hands", one without gloves hides "Gloves"; shell_from: the hair of the
# download is ~100 sparse alpha cards tight to the skull (made for under the cap): decimated to a few hundred
# triangles they fall apart, so the hair becomes the scalp that the cap covers (the skin under shell_from, the front
# cut at the hairline), pushed out by inflate, with a bun of this radius at the back, spherical UVs and a generated
# strand texture (grey, recoloured by the variation; the default colour is the mean of the original hair). The cap
# sits where the hair is: a variation with the cap hides "Hair".
PARTS = collections.OrderedDict([
    ('Body', dict(source='Body008', slot='Skin', budget=1200, texture='Body', size=1024, recolor=False)),
    ('Hands', dict(source='Body008', slot='Skin', budget=220, split_by='Gloves002')),
    ('Hair', dict(source='Hair002', slot='Hair', budget=300, texture='Hair', size=256, recolor=True, head_only=True,
                  shell_from='Hats002', inflate=0.008, bun=0.036)),
    ('Top', dict(source='Tops002', slot='Top', budget=250, texture='Top', size=512, recolor=True)),
    ('Bottom', dict(source='Bottoms002', slot='Bottom', budget=220, texture='Bottom', size=512, recolor=True)),
    ('Shoes', dict(source='Shoes002', slot='Shoes', budget=130, texture='Shoes', size=512, recolor=False)),
    ('Hat', dict(source='Hats002', slot='Hat', budget=150, texture='Hat', size=512, recolor=True, head_only=True, inflate=0.006)),
    ('Mask', dict(source='Masks002', slot='Mask', budget=110, texture='Mask', size=512, recolor=False, head_only=True, inflate=0.006)),
    ('Gloves', dict(source='Gloves002', slot='Gloves', budget=280, texture='Glove', size=512, recolor=False, inflate=0.002)),
])
EYES = 'Eyes002'          # decimated and joined into the body (same material): no holes in the face
EYES_BUDGET = 60
REMOVED = ['Eyelashes002']
# The skin under these parts is never seen (they are never hidden): removed before decimation.
COVERING = ['Tops002', 'Bottoms002', 'Shoes002']
COVER_DISTANCE = 0.07
# The face (front of the head) keeps more triangles when the body is decimated: it is seen up close without the mask.
# The body is decimated in two stages (the face first, then the rest), each with the other region protected: the
# collapse decimation would otherwise take most of the face, which holds most of the source triangles.
FACE_BUDGET = 500

# The bind pose lies on its back (height along -Y): this stands it up (height along +Z, face toward -Y).
UPRIGHT = Matrix.Rotation(math.radians(-90.0), 4, 'X')


def log(message):
    print(f'[nurse_surgical] {message}', flush=True)


# ---- FBX skin --------------------------------------------------------------------------------------------------------

def _find(elem, name):
    for child in elem.elems:
        if child.id == name:
            return child
    return None


def _matrix(elem, name):
    values = list(_find(elem, name).props[0])
    return Matrix([values[0:4], values[4:8], values[8:12], values[12:16]]).transposed()


def read_skin(path):
    """Per mesh model: control point count, the bind matrix of the mesh and the clusters (bone, indexes, weights);
    plus the bind matrix of every bone that has a cluster."""
    root, version = parse_fbx.parse(path)
    objects = _find(root, b'Objects')
    by_uid = {}
    for e in objects.elems:
        name = e.props[1].split(b'\x00\x01')[0].decode('utf-8', 'replace') if len(e.props) > 1 and isinstance(e.props[1], bytes) else ''
        kind = e.props[2].decode() if len(e.props) > 2 and isinstance(e.props[2], bytes) else ''
        by_uid[e.props[0]] = (e.id.decode(), name, kind, e)
    parents = collections.defaultdict(list)
    children = collections.defaultdict(list)
    for c in _find(root, b'Connections').elems:
        if c.props[0] in (b'OO', b'OP'):
            parents[c.props[1]].append(c.props[2])
            children[c.props[2]].append(c.props[1])

    meshes, bones = {}, {}
    for uid, (kind, _, sub, elem) in by_uid.items():
        if kind != 'Deformer' or sub != 'Skin':
            continue
        geometry = next(p for p in parents[uid] if by_uid.get(p, ('',))[0] == 'Geometry')
        owner = next(by_uid[p][1] for p in parents[geometry] if by_uid.get(p, ('',))[0] == 'Model')
        points = len(_find(by_uid[geometry][3], b'Vertices').props[0]) // 3
        clusters, binds = [], []
        for c in children[uid]:
            if by_uid.get(c, ('', '', ''))[2] != 'Cluster':
                continue
            celem = by_uid[c][3]
            bone = next(by_uid[x][1] for x in children[c] if by_uid.get(x, ('',))[0] == 'Model')
            indexes = _find(celem, b'Indexes')
            weights = _find(celem, b'Weights')
            link = _matrix(celem, b'TransformLink')
            bones[bone] = link
            binds.append(link @ _matrix(celem, b'Transform'))
            if indexes is not None and weights is not None:
                clusters.append((bone, list(indexes.props[0]), list(weights.props[0])))
        # Every cluster of a skin must agree on the bind matrix of the mesh.
        spread = max(max(abs(a - b) for ra, rb in zip(m, binds[0]) for a, b in zip(ra, rb)) for m in binds)
        meshes[owner] = dict(points=points, bind=binds[0], clusters=clusters, spread=spread)
    log(f'FBX {version}: {len(meshes)} skins, {sum(len(m["clusters"]) for m in meshes.values())} clusters, '
        f'{len(bones)} bones with a cluster')
    return meshes, bones


# ---- Helpers ---------------------------------------------------------------------------------------------------------

def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def apply_modifier(obj, modifier):
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
        bpy.ops.object.modifier_apply(modifier=modifier.name)


def _island_list(bm):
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


def remove_mouth_inside(obj, head):
    """Removes the inside of the mouth (the part of the main piece behind the lips: decimated, it pokes through the
    lips) and closes the opening between the lips (the new faces copy the UVs of the lips). Inside = in a box around
    the mouth (measured from the tip of the nose) and hidden from the front, from the front-left, -right, -up and
    -down (a ray from there hits another face first). Returns (removed faces, filled faces)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    nose = min(v.co.y for v in bm.verts if v.co.z > head.z)

    def near_mouth(co):
        return (abs(co.x - head.x) < 0.032 and nose + 0.005 < co.y < nose + 0.09
                and head.z + 0.0 < co.z < head.z + 0.056)

    tree = BVHTree.FromBMesh(bm)
    directions = [Vector(d).normalized() for d in ((0, 1, 0), (0.6, 1, 0), (-0.6, 1, 0), (0, 1, 0.6), (0, 1, -0.6))]
    hidden = []
    for f in bm.faces:
        centre = f.calc_center_median()
        if not near_mouth(centre):
            continue
        seen = False
        for d in directions:
            location, _, index, _ = tree.ray_cast(centre - d * 0.15, d, 0.2)
            if location is None or index == f.index or (location - centre).length < 0.0008:
                seen = True
                break
        if not seen:
            hidden.append(f)
    bmesh.ops.delete(bm, geom=hidden, context='FACES_ONLY')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    opening = [e for e in bm.edges if e.is_boundary and all(near_mouth(v.co) for v in e.verts)]
    filled = bmesh.ops.holes_fill(bm, edges=opening, sides=0)['faces'] if opening else []
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return len(hidden), len(filled)


def islands(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    count = len(_island_list(bm))
    bm.free()
    return count


def keep_largest_island(obj):
    """Removes every piece but the largest (the body's mouth interior: teeth, gums, tongue). Returns the removed
    vertex count."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    pieces = sorted(_island_list(bm), key=len, reverse=True)
    doomed = [v for piece in pieces[1:] for v in piece]
    bmesh.ops.delete(bm, geom=doomed, context='VERTS')
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return len(pieces) - 1, len(doomed)


def decimate(obj, budget, protect=None):
    """Triangulate and collapse to the budget. protect: the name of a vertex group that is not decimated (inverted
    group weight 0: Blender adds the edge length to the collapse cost, far above the shape error)."""
    before = triangles(obj)
    log(f'{obj.name}: {islands(obj)} separate pieces')
    tri = obj.modifiers.new('Triangulate', 'TRIANGULATE')
    apply_modifier(obj, tri)
    ratio = 1.0
    for _ in range(6):
        if triangles(obj) <= budget:
            break
        ratio = budget / triangles(obj) * 0.98
        dec = obj.modifiers.new('Decimate', 'DECIMATE')
        dec.decimate_type = 'COLLAPSE'
        dec.ratio = max(0.001, min(1.0, ratio))
        dec.use_collapse_triangulate = True
        if protect is not None:
            dec.vertex_group = protect
            dec.vertex_group_factor = 1.0
            dec.invert_vertex_group = True
        apply_modifier(obj, dec)
    log(f'{obj.name}: {before} -> {triangles(obj)} triangles (budget {budget})')


def in_face(co, head):
    """The front of the head, from just under the head bone up."""
    return co.z > head.z - 0.02 and co.y < head.y + 0.01


def face_triangles(obj, head):
    obj.data.calc_loop_triangles()
    vs = obj.data.vertices
    return sum(1 for t in obj.data.loop_triangles if all(in_face(vs[i].co, head) for i in t.vertices))


def spherical_uv(obj, head, top):
    """UVs around the head: u = angle around the vertical axis, v = height (the strands of the texture run along v)."""
    mesh = obj.data
    while mesh.uv_layers:
        mesh.uv_layers.remove(mesh.uv_layers[0])
    layer = mesh.uv_layers.new(name='UVMap')
    low, high = head.z - 0.05, top.z + 0.01
    for loop in mesh.loops:
        co = mesh.vertices[loop.vertex_index].co
        u = math.atan2(co.x - head.x, -(co.y - head.y)) / (2.0 * math.pi) + 0.5
        v = (co.z - low) / (high - low)
        layer.data[loop.index].uv = (u, max(0.0, min(1.0, v)))


def hair_shell(objects, spec, heads):
    """The hair as a closed cap: the skin of the body under the cap (front cut at the hairline) plus a bun at the back.
    Replaces the hair cards of the download."""
    body = objects['Body008']
    head, top = heads['Head'], heads['HeadTop_End']
    shell = body.copy()
    shell.data = body.data.copy()
    shell.vertex_groups.clear()
    bpy.context.scene.collection.objects.link(shell)
    depsgraph = bpy.context.evaluated_depsgraph_get()
    # The scalp: the skin under the cap, plus the crown (the cap has gaps there).
    cap = BVHTree.FromObject(objects[spec['shell_from']], depsgraph)
    bm = bmesh.new()
    bm.from_mesh(shell.data)
    bm.normal_update()
    scalp = {v.index for v in bm.verts if v.co.z > top.z - 0.07 or
             cap.ray_cast(v.co + v.normal * 0.002, v.normal, 0.12)[0] is not None}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(v.index in scalp for v in f.verts)], context='FACES_ONLY')
    # The cap comes down to the eyebrows and over the ears: the hairline is a plane, about 5 cm above the eyebrows in
    # front, sloping down to the back (hair combed back into the bun).
    hairline = head.z + 0.67 * (top.z - head.z)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=0.0001,
                           plane_co=Vector((0.0, head.y - 0.06, hairline)),
                           plane_no=Vector((0.0, -0.62, -0.78)).normalized(), clear_outer=True)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    back = max((v.co.y for v in bm.verts if abs(v.co.z - (head.z + 0.09)) < 0.03), default=head.y + 0.09)
    radius = spec['bun']
    bun = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=radius)
    centre = Vector((head.x, back + radius * 0.5, head.z + 0.09))
    for v in bun['verts']:
        v.co = Vector((v.co.x * 1.1, v.co.y * 0.8, v.co.z * 0.9)) + centre
    bm.to_mesh(shell.data)
    bm.free()
    shell.data.update()
    spherical_uv(shell, head, top)
    old = objects[spec['source']]
    bpy.data.objects.remove(old)
    shell.name = spec['source']
    return shell


def strand_texture(size, seed=7):
    """A grey map of hair strands (vertical streaks), mean about 0.8: multiplied with the colour of the variation."""
    rng = np.random.default_rng(seed)
    columns = rng.normal(0.0, 1.0, size)
    for _ in range(2):  # soften the streaks a little
        columns = (np.roll(columns, 1) + columns * 2.0 + np.roll(columns, -1)) / 4.0
    columns = (columns - columns.mean()) / (columns.std() + 1e-6)
    rows = np.linspace(0.0, 1.0, size)[:, None]
    grey = 0.8 + 0.12 * columns[None, :] + 0.04 * np.sin(rows * 40.0 + columns[None, :])
    pixels = np.ones((size, size, 4), dtype=np.float32)
    pixels[:, :, 0] = pixels[:, :, 1] = pixels[:, :, 2] = np.clip(grey, 0.0, 1.0)
    return pixels


def remove_faces(obj, trees, keep_covered=False, distance=COVER_DISTANCE):
    """Removes the faces whose vertices are all covered (a ray along the vertex normal hits one of the trees within
    distance), or with keep_covered every other face. Returns (covered faces, faces before)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.normal_update()
    covered = set()
    for v in bm.verts:
        origin = v.co + v.normal * 0.002
        if any(tree.ray_cast(origin, v.normal, distance)[0] is not None for tree in trees):
            covered.add(v.index)
    hit = [f for f in bm.faces if all(v.index in covered for v in f.verts)]
    before = len(bm.faces)
    hit_set = set(hit)
    doomed = [f for f in bm.faces if f not in hit_set] if keep_covered else hit
    bmesh.ops.delete(bm, geom=doomed, context='FACES_ONLY')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return len(hit), before


def with_active(obj, op, **kwargs):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
        op(**kwargs)


def kept_bone(name, empties):
    """The bone of Liam's rig that takes the weights of an FBX node (itself, or its nearest kept ancestor)."""
    node = name
    while node:
        if node == 'Biped':
            return 'Hips'
        if node in KEPT:
            return node
        parent = empties[node].parent if node in empties else None
        node = parent.name if parent is not None else None
    return 'Hips'


# ---- Textures ----------------------------------------------------------------------------------------------------------

def load_pixels(path, size):
    image = bpy.data.images.load(path)
    if image.size[0] > size:
        image.scale(size, size)
    w, h = image.size
    pixels = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(h, w, 4), w, h


def save_pixels(pixels, w, h, path):
    image = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = 'PNG'
    image.save()
    bpy.data.images.remove(image)


def make_texture(work, out_dir, spec):
    """The diffuse map of a part at its size; a grey detail map plus the mean colour for parts that can be recoloured."""
    pixels, w, h = load_pixels(os.path.join(work, TEXTURE_FILE.format(spec['texture'], 'diffuse')), spec['size'])
    rgb = pixels[:, :, :3]
    used = rgb.max(axis=2) > 0.03  # outside the UV islands the maps are black
    opacity_file = os.path.join(work, TEXTURE_FILE.format(spec['texture'], 'opacity'))
    if spec.get('alpha') or (spec.get('shell_from') and os.path.exists(opacity_file)):
        opacity, _, _ = load_pixels(opacity_file, spec['size'])
        if spec.get('alpha'):
            pixels[:, :, 3] = opacity[:, :, 0]
        used &= opacity[:, :, 0] > 0.5
    mean = rgb[used].mean(axis=0) if used.any() else np.array([1.0, 1.0, 1.0])
    color = [1.0, 1.0, 1.0]
    if spec.get('shell_from'):
        # The shell has its own UVs: a generated strand map, the colour of the original hair as the default.
        pixels, w, h = strand_texture(spec['size']), spec['size'], spec['size']
        color = [float(min(1.0, c * 1.25)) for c in mean]
    elif spec['recolor']:
        luminance = rgb @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
        mean_luminance = float(luminance[used].mean()) if used.any() else 1.0
        grey = np.clip(luminance / (mean_luminance * 1.25), 0.0, 1.0)
        pixels[:, :, 0] = pixels[:, :, 1] = pixels[:, :, 2] = grey
        color = [float(min(1.0, c * 1.25)) for c in mean]
    name = f'{OUT_NAME}_{spec["slot"]}.png'
    save_pixels(pixels, w, h, os.path.join(out_dir, name))
    return name, color, [round(float(c), 4) for c in mean]


# ---- Main --------------------------------------------------------------------------------------------------------------

def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(argv) < 2:
        raise SystemExit('usage: blender --background --factory-startup --python nurse_surgical.py -- <download dir> <output dir> [<check png>]')
    download, out_dir = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    check_png = os.path.abspath(argv[2]) if len(argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    failures = []

    # A copy of the download: the original is only read.
    work = tempfile.mkdtemp(prefix='nurse_surgical_')
    fbx = os.path.join(work, 'nurse.fbx')
    shutil.copyfile(os.path.join(download, FBX_FILE), fbx)
    os.makedirs(os.path.join(work, 'textures'))
    for spec in PARTS.values():
        if 'texture' not in spec:
            continue
        for kind in ('diffuse', 'opacity'):
            src = os.path.join(download, TEXTURE_FILE.format(spec['texture'], kind))
            if os.path.exists(src):
                shutil.copyfile(src, os.path.join(work, TEXTURE_FILE.format(spec['texture'], kind)))

    bpy.ops.wm.read_factory_settings(use_empty=True)
    skins, bone_binds = read_skin(fbx)
    bpy.ops.import_scene.fbx(filepath=fbx)
    empties = {o.name: o for o in bpy.data.objects if o.type == 'EMPTY'}
    empty_world = {name: o.matrix_world.translation.copy() for name, o in empties.items()}

    # ---- 1. Meshes in their (upright) bind pose -------------------------------------------------------------------
    objects = {}
    for model, skin in skins.items():
        obj = bpy.data.objects[model]
        if len(obj.data.vertices) != skin['points']:
            failures.append(f'{model}: {len(obj.data.vertices)} vertices in Blender, {skin["points"]} control points in the FBX')
            continue
        if skin['spread'] > 1e-3:
            log(f'WARNING {model}: the clusters disagree on the bind matrix (max difference {skin["spread"]:.4f})')
        difference = max(abs(a - b) for ra, rb in zip(obj.matrix_world, skin['bind']) for a, b in zip(ra, rb))
        obj.parent = None
        obj.data.transform(UPRIGHT @ skin['bind'])
        obj.matrix_world = Matrix.Identity(4)
        objects[model] = obj
        log(f'{model}: {skin["points"]} vertices, {len(skin["clusters"])} clusters, bind matrix vs node matrix {difference:.4f}')
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)

    # ---- 2. Bone positions (bind pose, upright) -------------------------------------------------------------------
    heads = {}
    for name, _ in BONES:
        node = SOURCE_NODE.get(name, name)
        if node in bone_binds:
            heads[name] = (UPRIGHT @ bone_binds[node]).translation.copy()
    # End bones have no cluster: their offset from the parent comes from the rest skeleton (the Empties).
    for name, parent in BONES:
        if name not in heads:
            heads[name] = heads[parent] + (empty_world[name] - empty_world[SOURCE_NODE.get(parent, parent)])
    extra = {}
    for side in ('Left', 'Right'):
        node = f'{side}HandMiddle1'
        extra[node] = (UPRIGHT @ bone_binds[node]).translation.copy()

    armature_data = bpy.data.armatures.new(f'{OUT_NAME}_Rig')
    rig = bpy.data.objects.new(f'{OUT_NAME}_Rig', armature_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    edit = {}
    for name, parent in BONES:
        bone = armature_data.edit_bones.new(PREFIX + name)
        bone.head = heads[name]
        toward = TAIL_TOWARD.get(name)
        target = heads.get(toward) if toward in heads else extra.get(toward)
        if target is not None and (target - heads[name]).length > 1e-4:
            bone.tail = target
        else:
            # an end bone: straight on from its parent, 5 cm
            direction = heads[name] - heads[parent] if parent else Vector((0, 0, 1))
            bone.tail = heads[name] + direction.normalized() * 0.05
        if parent:
            bone.parent = edit[parent]
        bone.use_connect = False
        edit[name] = bone
    bpy.ops.object.mode_set(mode='OBJECT')
    hips, head = heads['Hips'], heads['Head']
    log(f'armature: {len(armature_data.bones)} bones, hips {hips.z:.3f} m, head {head.z:.3f} m, '
        f'top of the head {heads["HeadTop_End"].z:.3f} m, left hand x {heads["LeftHand"].x:.3f}')

    # ---- 2b. Hair shell (the cards fall apart when decimated) -------------------------------------------------------
    for name, spec in PARTS.items():
        if spec.get('shell_from'):
            objects[spec['source']] = hair_shell(objects, spec, heads)
            log(f'{name}: the scalp under {spec["shell_from"]} plus a bun, {triangles(objects[spec["source"]])} triangles')

    # ---- 3. Weights from the clusters -------------------------------------------------------------------------------
    source_spec = {spec['source']: spec for spec in PARTS.values() if not spec.get('split_by')}
    for model, obj in objects.items():
        spec = source_spec.get(model, {})
        groups = {}
        if spec.get('head_only'):
            group = obj.vertex_groups.new(name=PREFIX + 'Head')
            group.add(list(range(len(obj.data.vertices))), 1.0, 'REPLACE')
            continue
        for bone, indexes, weights in skins[model]['clusters']:
            target = PREFIX + kept_bone(bone, empties)
            if target not in groups:
                groups[target] = obj.vertex_groups.new(name=target)
            group = groups[target]
            for i, w in zip(indexes, weights):
                if w > 0.0:
                    group.add([i], float(w), 'ADD')

    # ---- 4. Remove, cut and decimate --------------------------------------------------------------------------------
    for model in REMOVED:
        if model in objects:
            bpy.data.objects.remove(objects.pop(model))
    body = objects['Body008']
    pieces, vertices = keep_largest_island(body)
    hidden, filled = remove_mouth_inside(body, heads['Head'])
    log(f'Body: removed the mouth interior ({pieces} pieces, {vertices} vertices) and {hidden} faces behind the lips, '
        f'{filled} faces close the lips')
    depsgraph = bpy.context.evaluated_depsgraph_get()
    removed, before = remove_faces(body, [BVHTree.FromObject(objects[m], depsgraph) for m in COVERING])
    log(f'Body: removed {removed} of {before} faces under the top, trousers and shoes')

    # The skin under the gloves becomes its own part (Hands): shown only without gloves.
    parts = {}
    for name, spec in PARTS.items():
        if spec.get('split_by'):
            split = body.copy()
            split.data = body.data.copy()
            bpy.context.scene.collection.objects.link(split)
            gloves_tree = BVHTree.FromObject(objects[spec['split_by']], depsgraph)
            covered_faces, _ = remove_faces(split, [gloves_tree], keep_covered=True)
            remove_faces(body, [gloves_tree])
            log(f'{name}: {covered_faces} faces of the skin under {spec["split_by"]} moved out of the body')
            parts[name] = split
        else:
            parts[name] = objects[spec['source']]

    eyes = objects.pop(EYES)
    decimate(eyes, EYES_BUDGET)
    head = heads['Head']
    face_ids = [v.index for v in body.data.vertices if in_face(v.co, head)]
    body.vertex_groups.new(name='Decimate_Face').add(face_ids, 1.0, 'REPLACE')
    face_set = set(face_ids)
    body.vertex_groups.new(name='Decimate_Rest').add(
        [v.index for v in body.data.vertices if v.index not in face_set], 1.0, 'REPLACE')
    face_before = face_triangles(body, head)
    decimate(body, triangles(body) - face_before + FACE_BUDGET, protect='Decimate_Rest')
    log(f'Body: face {face_before} -> {face_triangles(body, head)} triangles (budget {FACE_BUDGET})')
    for name, spec in PARTS.items():
        decimate(parts[name], spec['budget'], protect='Decimate_Face' if name == 'Body' else None)
        if spec.get('inflate'):
            obj = parts[name]
            obj.data.update()
            for v in obj.data.vertices:
                v.co += v.normal * spec['inflate']
    log(f'Body: {face_triangles(body, head)} triangles in the face after decimation')
    for group in ('Decimate_Face', 'Decimate_Rest'):
        body.vertex_groups.remove(body.vertex_groups[group])
    # The eyes use the body's texture: one mesh, one material. Joined after the body's vertices (the face shapes need
    # their indexes).
    body_vertices = len(body.data.vertices)
    bpy.ops.object.select_all(action='DESELECT')
    eyes.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    with bpy.context.temp_override(active_object=body, selected_editable_objects=[body, eyes], selected_objects=[body, eyes]):
        bpy.ops.object.join()
    eye_indexes = list(range(body_vertices, len(body.data.vertices)))

    # ---- 5. Clean weights -------------------------------------------------------------------------------------------
    unweighted_total = 0
    for name, spec in PARTS.items():
        obj = parts[name]
        with_active(obj, bpy.ops.object.vertex_group_clean, group_select_mode='ALL', limit=0.01)
        with_active(obj, bpy.ops.object.vertex_group_limit_total, group_select_mode='ALL', limit=4)
        with_active(obj, bpy.ops.object.vertex_group_normalize_all, group_select_mode='ALL', lock_active=False)
        # A vertex without a weight would stay in the T-pose: give it to the nearest bone head.
        fixed = 0
        for v in obj.data.vertices:
            if sum(g.weight for g in v.groups) < 0.5:
                nearest = min(BONES, key=lambda b: (heads[b[0]] - v.co).length)[0]
                group = obj.vertex_groups.get(PREFIX + nearest) or obj.vertex_groups.new(name=PREFIX + nearest)
                group.add([v.index], 1.0, 'REPLACE')
                fixed += 1
        if fixed:
            with_active(obj, bpy.ops.object.vertex_group_normalize_all, group_select_mode='ALL', lock_active=False)
            log(f'{name}: {fixed} vertices without a weight went to the nearest bone')
        unweighted_total += sum(1 for v in obj.data.vertices if sum(g.weight for g in v.groups) < 0.999)
    if unweighted_total:
        failures.append(f'{unweighted_total} vertices are not fully weighted')

    # ---- 6. Materials and textures (one per slot: Body and Hands share the skin) ------------------------------------
    report = dict(source='nurse-surgical-rigged (Sketchfab download, author and license to check)', parts={}, materials={})
    materials = {}
    for name, spec in PARTS.items():
        obj = parts[name]
        slot = spec['slot']
        if slot not in materials:
            texture, color, mean = make_texture(work, out_dir, spec)
            material = bpy.data.materials.new(f'{OUT_NAME}_{slot}')
            material.use_nodes = True
            node = material.node_tree.nodes.new('ShaderNodeTexImage')
            node.image = bpy.data.images.load(os.path.join(out_dir, texture))
            bsdf = material.node_tree.nodes.get('Principled BSDF')
            material.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
            materials[slot] = material
            report['materials'][material.name] = dict(texture=texture, color=[round(c, 4) for c in color], mean=mean,
                                                      alpha_clip=bool(spec.get('alpha')), recolor=spec['recolor'])
        obj.data.materials.clear()
        obj.data.materials.append(materials[slot])
        obj.name = name
        obj.data.name = name

    # ---- 6b. Face shape keys (Liam's names), measured on the body and its skin texture ---------------------------------
    skin_pixels, _, _ = load_pixels(os.path.join(out_dir, f'{OUT_NAME}_Skin.png'), 4096)
    report['face'] = nurse_face.add_face_shapes(parts['Body'], heads['Head'], eye_indexes, skin_pixels, log)

    # ---- 7. Rig: parent, armature modifier ---------------------------------------------------------------------------
    for name in PARTS:
        obj = parts[name]
        obj.parent = rig
        mod = obj.modifiers.new('Armature', 'ARMATURE')
        mod.object = rig
    for o in list(bpy.data.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o)

    total = 0
    for name, spec in PARTS.items():
        t = triangles(parts[name])
        total += t
        report['parts'][name] = dict(triangles=t, vertices=len(parts[name].data.vertices),
                                     material=f'{OUT_NAME}_{spec["slot"]}', head_only=bool(spec.get('head_only')))
    report['triangles'] = total
    lowest = min((v.co.z for o in parts.values() for v in o.data.vertices))
    highest = max((v.co.z for o in parts.values() for v in o.data.vertices))
    report['height'] = round(highest - lowest, 3)
    report['bones'] = [PREFIX + n for n, _ in BONES]
    log(f'total {total} triangles (budget {MAX_TRIANGLES}), height {highest - lowest:.3f} m, feet at {lowest:.3f} m')
    if total > MAX_TRIANGLES:
        failures.append(f'{total} triangles, more than {MAX_TRIANGLES}')

    # ---- 8. Pose check: the left arm down moves the sleeve and the glove ---------------------------------------------
    def evaluated(obj):
        dg = bpy.context.evaluated_depsgraph_get()
        mesh = obj.evaluated_get(dg).to_mesh()
        coords = [v.co.copy() for v in mesh.vertices]
        obj.evaluated_get(dg).to_mesh_clear()
        return coords

    top, gloves, hands = parts['Top'], parts['Gloves'], parts['Hands']
    rest_top, rest_gloves, rest_body = evaluated(top), evaluated(gloves), evaluated(hands)
    pose_bone = rig.pose.bones[PREFIX + 'LeftArm']
    pose_bone.rotation_mode = 'XYZ'
    # Rotate the upper arm down by 60 degrees around the world forward axis.
    arm_world = rig.matrix_world.to_3x3() @ pose_bone.bone.matrix_local.to_3x3()
    axis_local = arm_world.inverted() @ Vector((0, 1, 0))
    pose_bone.rotation_mode = 'AXIS_ANGLE'
    pose_bone.rotation_axis_angle = (math.radians(60.0), *axis_local)
    bpy.context.view_layer.update()
    posed_top, posed_gloves, posed_body = evaluated(top), evaluated(gloves), evaluated(hands)
    left_glove = [(a - b).length for a, b, v in zip(posed_gloves, rest_gloves, rest_gloves) if v.x > 0.3]
    sleeve = [(a - b).length for a, b in zip(posed_top, rest_top) if b.x > 0.2]
    left_hand = [(a - b).length for a, b in zip(posed_body, rest_body) if b.x > 0.55]
    report['pose_check'] = dict(glove_min_move=round(min(left_glove), 3) if left_glove else 0,
                                sleeve_max_move=round(max(sleeve), 3) if sleeve else 0,
                                hand_min_move=round(min(left_hand), 3) if left_hand else 0)
    log(f'pose check (left arm 60 degrees down): glove moved at least {report["pose_check"]["glove_min_move"]} m, '
        f'sleeve at most {report["pose_check"]["sleeve_max_move"]} m, hand skin at least {report["pose_check"]["hand_min_move"]} m')
    if not left_glove or min(left_glove) < 0.2:
        failures.append('the left glove does not follow the arm')
    if not sleeve or max(sleeve) < 0.02:
        failures.append('the left sleeve does not follow the arm')
    if check_png:
        render_check(check_png, pose_bone, parts, report, out_dir)
        pose_bone.rotation_axis_angle = (0.0, 0.0, 1.0, 0.0)
        render_faces(f'{check_png[:-4]}_faces.png', parts)
    pose_bone.rotation_axis_angle = (0.0, 0.0, 1.0, 0.0)
    bpy.context.view_layer.update()

    # ---- 9. Export ---------------------------------------------------------------------------------------------------
    out_fbx = os.path.join(out_dir, f'{OUT_NAME}.fbx')
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.export_scene.fbx(
        filepath=out_fbx, use_selection=False, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=False, use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP',
        use_armature_deform_only=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y')
    report['fbx'] = os.path.basename(out_fbx)
    with open(os.path.join(out_dir, f'{OUT_NAME}.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2)
    log(f'exported {out_fbx}')
    shutil.rmtree(work, ignore_errors=True)
    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


def render_check(path, pose_bone, parts, report, out_dir):
    """Front views, textured (Workbench), the grey maps tinted with their default colour (as in Unity): (1) cap, mask
    and gloves in the rest pose, (2) the same with the left arm 60 degrees down (the weights test), (3) without cap,
    mask and gloves (hair and hands), (4) the head of (1), (5) to (7) the head of (3) from the front, the side and the
    back. The cap views hide the hair, as the variations with a cap do."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x, scene.render.resolution_y = 600, 1000
    scene.world = bpy.data.worlds.new('World')
    # Only for the render: the tinted maps (the exported materials keep the grey map).
    for material in bpy.data.materials:
        info = report['materials'].get(material.name)
        if not info or not info['recolor']:
            continue
        node = next(n for n in material.node_tree.nodes if n.type == 'TEX_IMAGE')
        pixels, w, h = load_pixels(os.path.join(out_dir, info['texture']), 4096)
        pixels[:, :, :3] *= np.array(info['color'], dtype=np.float32)
        tinted = bpy.data.images.new(material.name + ' (tinted)', w, h, alpha=True)
        tinted.pixels.foreach_set(pixels.ravel())
        node.image = tinted
    camera_data = bpy.data.cameras.new('Check Camera')
    camera_data.type = 'ORTHO'
    camera = bpy.data.objects.new('Check Camera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    posed_angle = tuple(pose_bone.rotation_axis_angle)
    views = [
        ('rest', ('Hands', 'Hair'), False, (0.0, -4.0, 0.9), 2.0),
        ('posed', ('Hands', 'Hair'), True, (0.0, -4.0, 0.9), 2.0),
        ('bare', ('Hat', 'Mask', 'Gloves'), False, (0.0, -4.0, 0.9), 2.0),
        ('head', ('Hands', 'Hair'), False, (0.0, -4.0, 1.55), 0.55),
        ('bare_head', ('Hat', 'Mask', 'Gloves'), False, (0.0, -4.0, 1.58), 0.3),
        ('bare_head_side', ('Hat', 'Mask', 'Gloves'), False, (4.0, 0.0, 1.55), 0.55),
        ('bare_head_back', ('Hat', 'Mask', 'Gloves'), False, (0.0, 4.0, 1.55), 0.55),
    ]
    frames = []
    for name, hidden, posed, location, scale in views:
        for part, obj in parts.items():
            obj.hide_render = part in hidden
        pose_bone.rotation_axis_angle = posed_angle if posed else (0.0, 0.0, 1.0, 0.0)
        bpy.context.view_layer.update()
        camera.location = location
        camera.rotation_euler = (Vector((0.0, 0.0, location[2])) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()
        camera_data.ortho_scale = scale
        frame = f'{path[:-4]}_{name}.png'
        scene.render.filepath = frame
        bpy.ops.render.render(write_still=True)
        frames.append(frame)
    for obj in parts.values():
        obj.hide_render = False
    pose_bone.rotation_axis_angle = posed_angle
    images = [load_pixels(f, 4096)[0] for f in frames]
    side = np.concatenate(images, axis=1)
    save_pixels(side, side.shape[1], side.shape[0], path)
    for f in frames:
        os.remove(f)
    log(f'check image {path}: cap, mask and gloves; the left arm 60 degrees down; without cap, mask and gloves; '
        f'the head with and without cap and mask; the back of the head without cap')


FACE_PRESETS = [  # Liam's FacePresets.DefaultPresets (weights 0..100)
    ('Neutral', {}),
    ('Happy', {'Smile': 100, 'BrowsRaise': 25, 'EyesNarrow': 15}),
    ('Angry', {'BrowsAngry': 100, 'EyesNarrow': 60, 'MouthTight': 60, 'Frown': 45}),
    ('Sad', {'BrowsSad': 100, 'Frown': 60, 'EyesNarrow': 25, 'LookDown': 80}),
    ('Surprised', {'BrowsRaise': 100, 'EyesWide': 80, 'MouthOpen': 55}),
    ('Pain', {'EyesSqueeze': 100, 'Grimace': 100, 'BrowsSad': 100}),
    ('Blink', {'Blink': 100}),
]


def render_faces(path, parts):
    """The head without cap and mask in Liam's expressions, from the front, side by side (after render_check, which set
    up the scene, the tinted materials and the camera)."""
    scene = bpy.context.scene
    camera = scene.camera
    scene.render.resolution_x, scene.render.resolution_y = 400, 480
    for part, obj in parts.items():
        obj.hide_render = part in ('Hat', 'Mask', 'Gloves')
    keys = parts['Body'].data.shape_keys.key_blocks
    camera.location = (0.0, -4.0, 1.58)
    camera.rotation_euler = Vector((0.0, 1.0, 0.0)).to_track_quat('-Z', 'Y').to_euler()
    camera.data.ortho_scale = 0.26
    frames = []
    for name, weights in FACE_PRESETS:
        for key in keys[1:]:
            key.value = weights.get(key.name, 0.0) / 100.0
        bpy.context.view_layer.update()
        frame = f'{path[:-4]}_{name}.png'
        scene.render.filepath = frame
        bpy.ops.render.render(write_still=True)
        frames.append(frame)
    for key in keys[1:]:
        key.value = 0.0
    for obj in parts.values():
        obj.hide_render = False
    images = [load_pixels(f, 4096)[0] for f in frames]
    save_pixels(np.concatenate(images, axis=1), sum(i.shape[1] for i in images), images[0].shape[0], path)
    for f in frames:
        os.remove(f)
    log(f'face image {path}: ' + ', '.join(n for n, _ in FACE_PRESETS))


if __name__ == '__main__':
    main()
