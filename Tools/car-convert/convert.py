# Runs inside Blender (no window): car_light.glb -> car.fbx (+ texture files next to it).
# Blender 5 changed the FBX exporter, so the options are checked against what it really has.
import bpy
import os
import sys

args = sys.argv[sys.argv.index("--") + 1:]
src, dst = args[0], args[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
print("[convert] mesh objects:", len(meshes), " triangles:", tris)
if not meshes:
    print("[convert] ERROR: no meshes found")
    sys.exit(1)

bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]

exporter = bpy.ops.export_scene.fbx
valid = set(exporter.get_rna_type().properties.keys())
print("[convert] FBX export options in this Blender:", sorted(valid))

wanted = {
    "filepath": dst,
    "use_selection": True,
    "object_types": {'MESH'},
    "apply_scale_options": 'FBX_SCALE_ALL',
    "bake_space_transform": True,
    "axis_forward": '-Z',
    "axis_up": 'Y',
    "use_triangles": True,
    "path_mode": 'COPY',
    "embed_textures": False,
}
options = {k: v for k, v in wanted.items() if k in valid}
skipped = sorted(set(wanted) - set(options))
print("[convert] using:", sorted(options))
print("[convert] not available, skipped:", skipped)

exporter(**options)

if not os.path.exists(dst):
    print("[convert] ERROR: the FBX was not written")
    sys.exit(1)
print("[convert] done:", dst, os.path.getsize(dst), "bytes")
