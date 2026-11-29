# Runs inside Blender (no window): car_light.glb -> car.obj + car.mtl + PNG textures.
# Blender 5's FBX exporter is broken in the Ubuntu package, so OBJ is used instead.
import bpy
import os
import sys

args = sys.argv[sys.argv.index("--") + 1:]
src, out_dir = args[0], args[1]
os.makedirs(out_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
print("[convert] mesh objects:", len(meshes), " triangles:", tris)
if not meshes:
    print("[convert] ERROR: no meshes found")
    sys.exit(1)

print("[convert] wm operators with obj/fbx:", [n for n in dir(bpy.ops.wm) if "obj" in n or "fbx" in n])
print("[convert] export_scene operators:", [n for n in dir(bpy.ops.export_scene) if not n.startswith("_")])

bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]

# The glTF pictures live inside the Blender file: write them out as PNG files next to the OBJ.
for i, img in enumerate(bpy.data.images):
    if img.size[0] == 0:
        continue
    path = os.path.join(out_dir, f"tex_{i}.png")
    try:
        img.save_render(path)
        img.filepath = path
        print("[convert] texture", os.path.basename(path), img.size[0], "x", img.size[1])
    except Exception as e:
        print("[convert] texture failed:", i, e)

exporter = bpy.ops.wm.obj_export
valid = set(exporter.get_rna_type().properties.keys())
print("[convert] OBJ export options in this Blender:", sorted(valid))

wanted = {
    "filepath": os.path.join(out_dir, "car.obj"),
    "export_selected_objects": True,
    "export_materials": True,
    "export_triangulated_mesh": True,
    "path_mode": 'STRIP',
}
options = {k: v for k, v in wanted.items() if k in valid}
print("[convert] using:", sorted(options))
print("[convert] not available, skipped:", sorted(set(wanted) - set(options)))

try:
    exporter(**options)
except Exception as e:
    print("[convert] export with path_mode failed:", e)
    options.pop("path_mode", None)
    exporter(**options)

obj_path = os.path.join(out_dir, "car.obj")
if not os.path.exists(obj_path):
    print("[convert] ERROR: the OBJ was not written")
    sys.exit(1)
print("[convert] done:", obj_path, os.path.getsize(obj_path), "bytes")
