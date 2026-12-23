import bpy, sys

argv = sys.argv[sys.argv.index("--") + 1:]
dst = argv[0]
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB")
print("EXPORTED", dst)