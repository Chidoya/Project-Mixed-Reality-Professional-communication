"""
Face shape keys for the surgical nurse (change blender-variation-assets, task 4), with the names of Liam's FaceController
(Assets/Hospital/Scripts/Face/FaceController.cs): Blink, EyesWide, EyesNarrow, LookDown, BrowsAngry, BrowsSad,
BrowsRaise, Smile, Frown, MouthOpen, MouthTight, Tears, EyesSqueeze, Grimace.

Used by nurse_surgical.py (add_face_shapes) on the final Body mesh, after the decimation and the weights: shape keys add
no triangles. The face of the nurse is painted in her skin texture, so the shapes move the vertices that carry the
painted eyelids, brows and lips; the texture moves with them. The landmarks are measured on the mesh itself:
- the eyes: the vertices of the eyeballs (joined into the body, passed in as indexes), one centre per side;
- the nose tip: the most forward vertex of the head;
- the mouth: the vertices whose texture colour is red (the lips) below the nose; without a texture: below the eyes, at
  1.1 times the distance between the eyes.
Every shape is a set of offsets with a smooth falloff around its landmark (FALLOFF), sized for a head of this model
(about 21 cm). They are exaggerated on purpose: the face must read as a smile or a stern look from about 1 m in VR.
"""
import math

import numpy as np
from mathutils import Matrix, Vector

SHAPES = ['Blink', 'EyesWide', 'EyesNarrow', 'LookDown', 'BrowsAngry', 'BrowsSad', 'BrowsRaise', 'Smile', 'Frown',
          'MouthOpen', 'MouthTight', 'Tears', 'EyesSqueeze', 'Grimace']


def _falloff(distance, radius):
    if distance >= radius:
        return 0.0
    t = 1.0 - (distance / radius) ** 2
    return t * t


def _texture_colours(mesh, pixels):
    """The texture colour under each vertex (first loop that uses it)."""
    h, w = pixels.shape[:2]
    uv = mesh.uv_layers.active.data
    colours = [None] * len(mesh.vertices)
    for loop in mesh.loops:
        if colours[loop.vertex_index] is None:
            u, v = uv[loop.index].uv
            colours[loop.vertex_index] = pixels[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w))), :3]
    return [c if c is not None else np.zeros(3) for c in colours]


def landmarks(obj, head, eye_indexes, pixels=None):
    mesh = obj.data
    co = [v.co.copy() for v in mesh.vertices]
    eyes = set(eye_indexes)
    sides = {}
    for i in eyes:
        sides.setdefault(1 if co[i].x > head.x else -1, []).append(co[i])
    if len(sides) != 2:
        raise ValueError('nurse_face: the eyes were not found on both sides')
    eye = {s: sum(p, Vector()) / len(p) for s, p in sides.items()}
    eye_front = {s: min(c.y for c in p) for s, p in sides.items()}
    eye_radius = max(max(abs(c.x - eye[s].x) for c in p) for s, p in sides.items())
    distance = (eye[1] - eye[-1]).length
    nose = min((c for i, c in enumerate(co) if i not in eyes and c.z > head.z and abs(c.x - head.x) < 0.03),
               key=lambda c: c.y)
    eye_z = (eye[1].z + eye[-1].z) / 2.0
    mouth_z = eye_z - 1.1 * distance
    lips = []
    if pixels is not None:
        colours = _texture_colours(mesh, pixels)
        for i, c in enumerate(co):
            if i in eyes or abs(c.x - head.x) > 0.6 * distance or c.y > nose.y + 0.035:
                continue
            if not (nose.z - 0.06 < c.z < nose.z - 0.008):
                continue
            red = colours[i][0] - colours[i][1]
            if red > 0.19:
                lips.append(c)
        if len(lips) >= 4:
            mouth_z = sum(c.z for c in lips) / len(lips)
    half_width = max((abs(c.x - head.x) for c in lips), default=0.35 * distance)
    mouth_y = min((c.y for c in co if abs(c.x - head.x) < 0.01 and abs(c.z - mouth_z) < 0.01), default=nose.y + 0.015)
    mouth = Vector((head.x, mouth_y, mouth_z))
    corners = {s: Vector((head.x + s * half_width, mouth_y + 0.012, mouth_z)) for s in (1, -1)}
    return dict(eye=eye, eye_front=eye_front, eye_radius=eye_radius, eye_distance=distance, nose=nose, mouth=mouth,
                corners=corners, mouth_half_width=half_width, lips=len(lips), head=head)


def add_face_shapes(obj, head, eye_indexes, pixels=None, log=print):
    """Adds the 14 shape keys of Liam's FaceController to the body. Returns the landmarks and the largest offset per
    shape (mm)."""
    mesh = obj.data
    lm = landmarks(obj, head, eye_indexes, pixels)
    co = [v.co.copy() for v in mesh.vertices]
    eyes = set(eye_indexes)
    n = len(co)
    front_limit = lm['nose'].y + 0.06  # only the front of the face moves
    up, down = Vector((0, 0, 1)), Vector((0, 0, -1))

    def blank():
        return [Vector() for _ in range(n)]

    r = lm['eye_radius']
    # The decimated face has few vertices between the eye and the brow: the painted brow sits on the first ring of
    # skin above the eye opening. So the regions are measured from the eyeballs: the upper lid is the skin from the
    # centre to the top of the eyeball, the brow the band just above it.
    eye_side = {s: [i for i in eyes if (co[i].x > lm['head'].x) == (s == 1)] for s in (1, -1)}
    eye_top = {s: max(co[i].z for i in eye_side[s]) for s in (1, -1)}
    eye_bottom = {s: min(co[i].z for i in eye_side[s]) for s in (1, -1)}

    def lid_weights(s):
        """Per vertex: (upper lid, lower lid, brow band) weight around the eye on side s (skin only)."""
        e = lm['eye'][s]
        upper, lower, band = [0.0] * n, [0.0] * n, [0.0] * n
        top, bottom = eye_top[s] - e.z, e.z - eye_bottom[s]
        for i, c in enumerate(co):
            if i in eyes or c.y > front_limit:
                continue
            dx = abs(c.x - e.x)
            if dx > r * 1.4:
                continue
            across = _falloff(dx, r * 1.4) ** 0.5
            dz = c.z - e.z
            if -0.2 * top <= dz <= 0.6 * top:
                upper[i] = across
            elif 0.6 * top < dz < 1.6 * top:
                band[i] = across * _falloff(dz - 0.6 * top, top)
            elif -bottom - 0.004 < dz < -0.2 * top:
                lower[i] = across * _falloff(-dz, bottom + 0.004)
        return upper, lower, band

    lids = {s: lid_weights(s) for s in (1, -1)}

    def lids_move(upper_dz, lower_dz, forward=0.0, close=0.0, squash=1.0):
        """Moves the lids up/down; close (0..1) brings the upper lid down to the closing line just under the centre
        (the brow band follows a quarter); squash scales the eyeball's height around its centre (the painted iris
        becomes a line when the eye closes)."""
        out = blank()
        for s in (1, -1):
            e = lm['eye'][s]
            upper, lower, band = lids[s]
            closing = e.z - 0.45 * (eye_top[s] - e.z)
            for i in range(n):
                if upper[i]:
                    dz = upper_dz + close * (closing - co[i].z)
                    out[i] += Vector((0, -forward, dz)) * upper[i]
                if band[i]:
                    dz = upper_dz * 0.6 + close * 0.25 * (closing - co[i].z)
                    out[i] += Vector((0, 0, dz)) * band[i]
                if lower[i]:
                    out[i] += Vector((0, -forward, lower_dz)) * lower[i]
            if squash != 1.0:
                middle = closing if squash < 1.0 else e.z
                for i in eye_side[s]:
                    out[i] += Vector((0.0, 0.002 * (1.0 - squash) if squash < 1.0 else 0.0, (co[i].z - middle) * (squash - 1.0)))
        return out

    shapes = {}
    # Eyes: Blink closes the upper lid onto the lower one (a little forward, so it covers the eyeball) and flattens the
    # eyeball, so the eye reads as closed even where the low-poly lid does not cover it all.
    shapes['Blink'] = lids_move(0.0, 0.1 * r, forward=0.002, close=1.0, squash=0.08)
    shapes['EyesWide'] = lids_move(0.25 * r, -0.12 * r, squash=1.15)
    shapes['EyesNarrow'] = lids_move(0.0, 0.15 * r, close=0.45, squash=0.55)
    shapes['EyesSqueeze'] = lids_move(0.0, 0.3 * r, forward=0.003, close=1.0, squash=0.05)
    # LookDown: the eyeballs turn down 20 degrees around their centre (the painted iris moves), the upper lid follows.
    look = lids_move(0.0, 0.0, close=0.3)
    for s in (1, -1):
        e = lm['eye'][s]
        turn = Matrix.Rotation(math.radians(-20.0), 3, 'X')
        for i in eyes:
            if (co[i].x > lm['head'].x) == (s == 1):
                look[i] = (e + turn @ (co[i] - e)) - co[i]
    shapes['LookDown'] = look

    # Brows: the band of skin just above each eyeball (the painted brow), fading up into the forehead and down into
    # the upper lid. inner = toward the middle of the face.
    def brows(inner_dz, outer_dz, inward=0.0, all_dz=0.0):
        out = blank()
        for s in (1, -1):
            e = lm['eye'][s]
            top = eye_top[s] - e.z
            line = e.z + 0.8 * top
            for i, c in enumerate(co):
                if i in eyes or c.y > front_limit:
                    continue
                dz = c.z - line
                dx = c.x - e.x
                if abs(dx) > 2.0 * r or not (-0.4 * top < dz < 0.03):
                    continue
                w = _falloff(abs(dx), 2.1 * r) ** 0.5 * (_falloff(-dz, 0.4 * top) if dz < 0 else _falloff(dz, 0.03))
                inner = max(0.0, min(1.0, 0.5 - s * dx / (1.6 * r)))  # 1 at the inner end, 0 at the outer end
                dzv = inner_dz * inner + outer_dz * (1.0 - inner) + all_dz
                out[i] += Vector((-s * inward * inner, 0.0, dzv)) * w
        return out

    shapes['BrowsAngry'] = brows(-0.008, 0.002, inward=0.004)
    shapes['BrowsSad'] = brows(0.007, -0.002)
    shapes['BrowsRaise'] = brows(0.0, 0.0, all_dz=0.007)

    # Mouth: around the corners, and the lips.
    m, hw = lm['mouth'], lm['mouth_half_width']

    def corners(dx, dy, dz, radius=1.4):
        out = blank()
        for s in (1, -1):
            k = lm['corners'][s]
            for i, c in enumerate(co):
                if i in eyes or c.y > front_limit:
                    continue
                w = _falloff((c - k).length, radius * hw)
                if w:
                    out[i] += Vector((s * dx, dy, dz)) * w
        return out

    def lips(gap, inward=0.0):
        """Upper lip and lower lip toward (gap < 0) or away from (gap > 0) the mouth line."""
        out = blank()
        for i, c in enumerate(co):
            if i in eyes or c.y > front_limit:
                continue
            dx, dz = abs(c.x - m.x), c.z - m.z
            if dx > 1.3 * hw or abs(dz) > 0.9 * hw:
                continue
            w = _falloff(dx, 1.35 * hw) * _falloff(abs(dz), 0.9 * hw)
            out[i] += Vector((-math.copysign(inward, c.x - m.x), 0.0, math.copysign(gap, dz))) * w
        return out

    def jaw(drop):
        out = blank()
        for i, c in enumerate(co):
            if i in eyes or c.y > front_limit:
                continue
            dz = m.z - c.z
            if dz < -0.002 or abs(c.x - m.x) > 2.2 * hw or dz > 2.6 * hw:
                continue
            w = _falloff(abs(c.x - m.x), 2.3 * hw) * (1.0 if dz < 1.2 * hw else _falloff(dz - 1.2 * hw, 1.4 * hw))
            out[i] += Vector((0.0, 0.0, -drop)) * w
        return out

    def add(*parts):
        out = blank()
        for part in parts:
            for i in range(n):
                out[i] += part[i]
        return out

    # Smile: corners up, out and back, the cheeks up a little (the lower lids follow).
    shapes['Smile'] = add(corners(0.30 * hw, 0.12 * hw, 0.55 * hw, radius=1.5), lids_move(0.0, 0.2 * r))
    shapes['Frown'] = corners(0.05 * hw, 0.0, -0.35 * hw)
    shapes['MouthOpen'] = jaw(0.45 * hw)
    shapes['MouthTight'] = add(lips(-0.12 * hw, inward=0.15 * hw), corners(-0.12 * hw, 0.0, 0.0, radius=1.0))
    shapes['Grimace'] = add(corners(0.30 * hw, 0.05 * hw, -0.12 * hw), jaw(0.15 * hw))
    # Tears: the skin under each eye a little forward (Liam's TearDrops bakes its tear path from the moved vertices).
    tears = blank()
    for s in (1, -1):
        e = lm['eye'][s]
        for i, c in enumerate(co):
            if i in eyes or c.y > front_limit:
                continue
            if abs(c.x - e.x) < 0.8 * r and -2.6 * r < c.z - e.z < -0.4 * r:
                tears[i] = Vector((0.0, -0.0015, 0.0))
    shapes['Tears'] = tears

    if mesh.shape_keys is None:
        obj.shape_key_add(name='Basis', from_mix=False)
    sizes = {}
    for name in SHAPES:
        offsets = shapes[name]
        existing = mesh.shape_keys.key_blocks.get(name)
        if existing is not None:
            obj.shape_key_remove(existing)
        key = obj.shape_key_add(name=name, from_mix=False)
        for i, offset in enumerate(offsets):
            key.data[i].co = co[i] + offset
        sizes[name] = dict(max_mm=round(max(o.length for o in offsets) * 1000.0, 1),
                           vertices=sum(1 for o in offsets if o.length > 1e-5))
    info = dict(eye_distance_mm=round(lm['eye_distance'] * 1000, 1), eye_radius_mm=round(r * 1000, 1),
                mouth_z=round(m.z, 4), mouth_half_width_mm=round(hw * 1000, 1), lip_vertices=lm['lips'],
                nose=[round(c, 4) for c in lm['nose']], shapes=sizes)
    log(f'face: eyes {info["eye_distance_mm"]} mm apart, mouth {info["mouth_half_width_mm"] * 2:.0f} mm wide '
        f'({info["lip_vertices"]} lip vertices from the texture), ' +
        ', '.join(f'{k} {v["max_mm"]} mm/{v["vertices"]}' for k, v in sizes.items()))
    return info
