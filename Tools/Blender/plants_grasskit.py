"""
Wild plants and grass for Joy in room 1A (change `joy-new-plants`), from the downloaded nature kit
`birch-tree-nature-scene-game-ready-pbr-2k/` (`source/SM_Scattter.fbx` and `textures/`, made in Unreal).

    blender --background --factory-startup --python Tools/Blender/plants_grasskit.py -- \
        <download dir> <output dir> [<check png>]

The download is a foliage scatter: 899 objects, of which 8 unique foliage meshes instanced many times under the
empties `FoliageInstancedStaticMeshComponent_0` to `_7`, all with the material `M_Grasskit`. The script works on a
copy (in a temp folder) and the download never changes. Steps:

1. Import the copy. Per foliage parent keep the first instance (sorted by name): its mesh in its own size (the scale of
   the instance, so the sizes match the design table), without its rotation and position, the pivot at the centre of
   its base (x and y centred, the lowest point at z 0).
2. Export `GrassKit.fbx` with the 8 meshes `Foliage_0` ... `Foliage_7` (meters, Y up in Unity, the axis conversion baked
   into the meshes, one material `GrassKit`).
3. Write `GrassKit_BaseColor.png`: 1024 x 1024 RGBA, the base colour with the opacity map in alpha (URP Lit reads the
   alpha for alpha clipping from the base map). No normal, AO or roughness maps (Quest budget).
4. Write `GrassKit.json` (per mesh: source parent, instances in the scene, triangles, vertices, size) and check the
   triangle counts and the sizes against the design (exit code 1 and `FAILED ...` lines when they differ).
5. Optional: a check image of the 8 meshes, textured with alpha clipping (Workbench), side by side.
"""
import bpy
import json
import math
import os
import shutil
import sys
import tempfile

import numpy as np
from mathutils import Matrix, Vector

FBX_FILE = os.path.join('source', 'SM_Scattter.fbx')
BASE_COLOR = os.path.join('textures', 'M_Grasskit_BaseColor.png')
OPACITY = os.path.join('textures', 'M_Grasskit_Opacity.png')
PARENT_PREFIX = 'FoliageInstancedStaticMeshComponent_'
OUT_NAME = 'GrassKit'
TEXTURE_SIZE = 1024

# The design table (measured on 2026-12-08): triangles and the size of the first instance (sorted, in meters).
EXPECTED = {
    0: (54, (0.18, 0.22, 0.24)),
    1: (90, (0.30, 0.34, 0.25)),
    2: (200, (0.30, 0.36, 0.29)),
    3: (264, (0.18, 0.21, 0.21)),
    4: (471, (0.41, 0.39, 0.13)),
    5: (180, (0.35, 0.60, 0.31)),
    6: (116, (0.19, 0.25, 0.12)),
    7: (40, (0.35, 0.45, 0.03)),
}
SIZE_TOLERANCE = 0.05  # meters, per axis (the table is rounded and was measured with the rotation)


def log(message):
    print(f'[plants_grasskit] {message}', flush=True)


def load_pixels(path, size):
    image = bpy.data.images.load(path)
    if image.size[0] != size:
        image.scale(size, size)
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


def parent_index(name):
    """`FoliageInstancedStaticMeshComponent_4.001` -> 4 (Blender adds .001 for a duplicate name)."""
    return int(name[len(PARENT_PREFIX):].split('.')[0])


def extract(parent, index):
    """A new object `Foliage_<index>` with a copy of the first instance's mesh: scaled as that instance, not turned,
    the pivot at the centre of its base."""
    instances = sorted((c for c in parent.children if c.type == 'MESH'), key=lambda o: o.name)
    first = instances[0]
    scale = first.matrix_world.to_scale()
    mesh = first.data.copy()
    mesh.name = f'Foliage_{index}'
    mesh.transform(Matrix.Diagonal((*scale, 1.0)))
    xs = [v.co for v in mesh.vertices]
    low = Vector((min(v.x for v in xs), min(v.y for v in xs), min(v.z for v in xs)))
    high = Vector((max(v.x for v in xs), max(v.y for v in xs), max(v.z for v in xs)))
    mesh.transform(Matrix.Translation(Vector((-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z))))
    obj = bpy.data.objects.new(mesh.name, mesh)
    triangles = sum(len(p.vertices) - 2 for p in mesh.polygons)
    size = high - low
    return obj, {
        'source': parent.name,
        'instances': len(instances),
        'triangles': triangles,
        'vertices': len(mesh.vertices),
        'size': [round(size.x, 3), round(size.y, 3), round(size.z, 3)],
        'uv_layers': [uv.name for uv in mesh.uv_layers],
    }


def render_check(path, objects, texture):
    """The 8 meshes side by side (front, a little from above), textured, alpha clipped, on a grey ground."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x, scene.render.resolution_y = 1280, 420
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 85
    scene.world = bpy.data.worlds.new('World')
    x = 0.0
    placed = []
    for obj in objects:
        width = obj.dimensions.x
        obj.location = (x + width / 2, 0.0, 0.0)
        placed.append(obj)
        x += width + 0.12
    ground = bpy.data.meshes.new('Ground')
    ground.from_pydata([(-0.2, -1, 0), (x + 0.1, -1, 0), (x + 0.1, 1, 0), (-0.2, 1, 0)], [], [(0, 1, 2, 3)])
    ground_obj = bpy.data.objects.new('Ground', ground)
    scene.collection.objects.link(ground_obj)
    camera_data = bpy.data.cameras.new('Check Camera')
    camera_data.type = 'ORTHO'
    camera_data.ortho_scale = x + 0.3
    camera = bpy.data.objects.new('Check Camera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.location = (x / 2, -4.0, 1.2)
    camera.rotation_euler = (Vector((x / 2, 0.0, 0.18)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(ground_obj)
    bpy.data.objects.remove(camera)
    for obj in placed:
        obj.location = (0.0, 0.0, 0.0)
    log(f'check image {path}')


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(argv) < 2:
        raise SystemExit('usage: blender --background --factory-startup --python plants_grasskit.py -- '
                         '<download dir> <output dir> [<check png>]')
    download, out_dir = os.path.abspath(argv[0]), os.path.abspath(argv[1])
    check_png = os.path.abspath(argv[2]) if len(argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    failures = []

    # ---- 1. A copy of the download --------------------------------------------------------------------------------
    work = tempfile.mkdtemp(prefix='plants_grasskit_')
    fbx = os.path.join(work, 'scatter.fbx')
    shutil.copyfile(os.path.join(download, FBX_FILE), fbx)
    base_file = os.path.join(work, 'base.png')
    opacity_file = os.path.join(work, 'opacity.png')
    shutil.copyfile(os.path.join(download, BASE_COLOR), base_file)
    shutil.copyfile(os.path.join(download, OPACITY), opacity_file)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    parents = sorted((o for o in bpy.data.objects if o.name.startswith(PARENT_PREFIX)), key=lambda o: parent_index(o.name))
    log(f'imported {len(bpy.data.objects)} objects, {len(parents)} foliage parents')
    if [parent_index(p.name) for p in parents] != list(range(8)):
        failures.append(f'expected the foliage parents 0 to 7, found {[p.name for p in parents]}')

    # ---- 2. One mesh per foliage parent ---------------------------------------------------------------------------
    report = {'meshes': {}, 'texture': f'{OUT_NAME}_BaseColor.png', 'texture_size': TEXTURE_SIZE}
    extracted = []
    for parent in parents:
        index = parent_index(parent.name)
        obj, info = extract(parent, index)
        extracted.append(obj)
        report['meshes'][obj.name] = info
        triangles, size = EXPECTED.get(index, (None, None))
        if triangles is not None and info['triangles'] != triangles:
            failures.append(f'{obj.name}: {info["triangles"]} triangles, the design says {triangles}')
        if size is not None:
            # Compare height and the two footprint sides (sorted: the instance was turned in the scene).
            got = sorted(info['size'][:2]) + [info['size'][2]]
            want = sorted(size[:2]) + [size[2]]
            if any(abs(a - b) > SIZE_TOLERANCE for a, b in zip(got, want)):
                failures.append(f'{obj.name}: size {info["size"]}, the design says {list(size)}')
        log(f'{obj.name} from {info["source"]} ({info["instances"]} instances): {info["triangles"]} triangles, '
            f'{info["vertices"]} vertices, size {info["size"]} m, uv {info["uv_layers"]}')

    # Only the extracted meshes stay; one shared material.
    for obj in list(bpy.data.objects):
        if obj not in extracted:
            bpy.data.objects.remove(obj)
    for mesh in list(bpy.data.meshes):
        if not mesh.name.startswith('Foliage_'):
            bpy.data.meshes.remove(mesh)
    material = bpy.data.materials.new(OUT_NAME)
    material.use_nodes = True
    for obj in extracted:
        bpy.context.scene.collection.objects.link(obj)
        obj.data.materials.clear()
        obj.data.materials.append(material)
        if len(obj.data.uv_layers) == 1:
            obj.data.uv_layers[0].name = 'UVMap'

    # ---- 3. Texture: base colour with the opacity in alpha ---------------------------------------------------------
    base = load_pixels(base_file, TEXTURE_SIZE)
    opacity = load_pixels(opacity_file, TEXTURE_SIZE)
    base[:, :, 3] = opacity[:, :, 0]
    texture_path = os.path.join(out_dir, report['texture'])
    save_pixels(base, texture_path)
    coverage = float((base[:, :, 3] > 0.4).mean())
    report['alpha_coverage'] = round(coverage, 3)
    log(f'texture {texture_path}: {TEXTURE_SIZE} px, {coverage:.0%} of the pixels opaque (alpha > 0.4)')
    if not 0.05 < coverage < 0.95:
        failures.append(f'texture alpha looks wrong: {coverage:.0%} opaque')

    node = material.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = bpy.data.images.load(texture_path)
    bsdf = material.node_tree.nodes.get('Principled BSDF')
    material.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
    material.node_tree.links.new(node.outputs['Alpha'], bsdf.inputs['Alpha'])
    if hasattr(material, 'blend_method'):
        material.blend_method = 'CLIP'

    if check_png:
        render_check(check_png, extracted, texture_path)

    # ---- 4. Export ---------------------------------------------------------------------------------------------------
    out_fbx = os.path.join(out_dir, f'{OUT_NAME}.fbx')
    bpy.ops.export_scene.fbx(
        filepath=out_fbx, use_selection=False, object_types={'MESH'}, bake_anim=False, use_mesh_modifiers=False,
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, path_mode='STRIP', mesh_smooth_type='OFF',
        axis_forward='-Z', axis_up='Y')
    report['fbx'] = os.path.basename(out_fbx)
    report['total_triangles'] = sum(m['triangles'] for m in report['meshes'].values())
    with open(os.path.join(out_dir, f'{OUT_NAME}.json'), 'w', encoding='utf-8') as f:
        json.dump(report, f, indent=2)
    log(f'exported {out_fbx}: {len(extracted)} meshes, {report["total_triangles"]} triangles')
    shutil.rmtree(work, ignore_errors=True)

    if failures:
        for f in failures:
            log('FAILED ' + f)
        sys.exit(1)
    log('all checks passed')


main()
