"""Render the same broadleaf tree at all three LODs from a fixed viewpoint."""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from create_templates import box, camera, material

author = bpy.data.scenes["Neutral"]
family = bpy.data.collections["Tree_Broadleaf_01"]
scene = bpy.data.scenes.new("Broadleaf LOD comparison")
scene.world = author.world
scene.render.engine = "CYCLES"
scene.cycles.samples = 28
scene.cycles.use_denoising = True
scene.view_settings.exposure = .64
scene.collection.children.link(author.collection.children["LIGHTING_Neutral"])
bpy.context.window.scene = scene
stage = bpy.data.collections.new("Broadleaf LOD inspection")
scene.collection.children.link(stage)
floor = material("M_LOD_Study_Floor", "#C4B5A1")
ink = material("M_LOD_Study_Ink", "#423C33")
box(stage, "Inspection floor", (0,0,-.37), (300,300,.66), floor)
scene.camera = camera(stage, "LOD camera", (0,-54,21), (0,0,4.4), ortho=45)
scene.render.resolution_x, scene.render.resolution_y = 1550, 780

for level, x in enumerate((-14, 0, 14)):
    triangles = 0
    for source in family.objects:
        if not source.name.endswith(f"_LOD{level}"):
            continue
        obj = bpy.data.objects.new(source.name, source.data)
        obj.location.x = x
        stage.objects.link(obj)
        source.data.calc_loop_triangles()
        triangles += len(source.data.loop_triangles)

    text = bpy.data.curves.new(f"LOD{level} Label", "FONT")
    text.body = f"LOD {level}   {triangles:,} tris"
    text.size = .74
    text.align_x = "CENTER"
    text.materials.append(ink)
    label = bpy.data.objects.new(text.name, text)
    label.location = (x,-5.5,.04)
    stage.objects.link(label)

output = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
scene.render.filepath = str(output)
bpy.ops.render.render(write_still=True)
