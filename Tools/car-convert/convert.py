# Runs inside Blender (no window): car_light.glb -> car.fbx (+ texture files next to it).
import bpy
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

bpy.ops.export_scene.fbx(
    filepath=dst,
    use_selection=False,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',
    bake_space_transform=True,
    axis_forward='-Z',
    axis_up='Y',
    use_triangles=True,
    path_mode='COPY',
    embed_textures=False,
)
print("[convert] done:", dst)
