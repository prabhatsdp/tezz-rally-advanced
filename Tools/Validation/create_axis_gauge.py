"""Create the isolated Blender-to-Unity validation fixture."""
from pathlib import Path
import bpy

directory = Path(__file__).resolve().parents[2] / "Blender/Tests/Pipeline"
target = directory / "AxisGauge.blend"
if target.exists():
    raise FileExistsError(target)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
root = bpy.data.collections.new("EXPORT_ASSETS")
scene.collection.children.link(root)
asset = bpy.data.collections.new("AxisGauge")
root.children.link(asset)

# 2 m width, 5 m depth, 3 m height. Forward is the pair of raised +Y vertices.
verts = [(x, y, 0) for x, y in [(-1, -2), (1, -2), (1, 3), (-1, 3)]]
verts += [(-1, -2, 2.75), (1, -2, 3), (1, 3, 1), (-1, 3, 1)]
faces = [(3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6),
         (3, 0, 4, 7), (4, 5, 6, 7)]
mesh = bpy.data.meshes.new("AxisGaugeMesh")
mesh.from_pydata([(x, -y, z) for x, y, z in verts], [], [tuple(reversed(face)) for face in faces])
mesh.update()
obj = bpy.data.objects.new("AxisGaugeVisual", mesh)
asset.objects.link(obj)
for name in ("M_GaugeBody", "M_GaugeForward"):
    mesh.materials.append(bpy.data.materials.new(name))
mesh.polygons[5].material_index = 1
uv = mesh.uv_layers.new(name="UVMap")
face_uvs = [(0.13, 0.24), (0.81, 0.24), (0.81, 0.77), (0.13, 0.77)]
for face in mesh.polygons:
    for loop, coord in zip(face.loop_indices, face_uvs):
        uv.data[loop].uv = coord
bpy.ops.wm.save_as_mainfile(filepath=str(target))
