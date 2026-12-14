"""Render the coupe in six metre-aligned elevations for reference comparison."""
import argparse
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("output", type=Path)
parser.add_argument("--previews", type=Path)
args = parser.parse_args(sys.argv[sys.argv.index("--")+1:])
args.output.mkdir(parents=True,exist_ok=True)

scene=bpy.context.scene
camera=scene.camera
camera.data.type="ORTHO"
camera.data.ortho_scale=960/180
camera.data.clip_start=.04
scene.render.resolution_x=960
scene.render.resolution_y=600
scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.render.image_settings.color_mode="RGBA"
scene.render.film_transparent=True
scene.cycles.device="CPU"
scene.cycles.samples=14
scene.cycles.use_denoising=True
bpy.data.objects["Studio_Plane"].hide_render=True
light=bpy.data.lights.new("Bottom inspection","AREA")
light.energy=610
light.shape="RECTANGLE"
light.size=3.75
light.size_y=2.30
fill=bpy.data.objects.new(light.name,light)
scene.collection.objects.link(fill)
fill.location=(1.5,.8,-4.0)
fill.rotation_euler=(Vector((0,0,.4))-fill.location).to_track_quat("-Z","Y").to_euler()

views={
    "Left": ((0,-1,0),(0,0,1),(0,0,.93)),
    "Right": ((0,1,0),(0,0,1),(0,0,.93)),
    "Front": ((-1,0,0),(0,0,1),(0,0,.93)),
    "Rear": ((1,0,0),(0,0,1),(0,0,.93)),
    "Top": ((0,-1,0),(1,0,0),(0,0,.45)),
    "Underside": ((0,-1,0),(-1,0,0),(0,0,.45)),
}
for name,(right,up,target) in views.items():
    right,up=Vector(right),Vector(up)
    back=right.cross(up)
    camera.location=Vector(target)+8*back
    camera.rotation_euler=Matrix((right,up,back)).transposed().to_euler()
    scene.render.filepath=str((args.output/f"{name}.png").resolve())
    bpy.ops.render.render(write_still=True)

if args.previews:
    args.previews.mkdir(parents=True,exist_ok=True)
    fill.hide_render=True
    bpy.data.objects["Studio_Plane"].hide_render=False
    scene.render.film_transparent=False
    scene.render.resolution_x=1400
    scene.render.resolution_y=910
    scene.cycles.samples=22
    camera.data.ortho_scale=5.15
    for name,position,target in (
        ("Front_ThreeQuarter",(4.8,7.3,3.05),(0,.13,.80)),
        ("Rear_ThreeQuarter",(-5.0,-7.5,3.15),(0,-.12,.83)),
    ):
        camera.location=position
        camera.rotation_euler=(Vector(target)-camera.location).to_track_quat("-Z","Y").to_euler()
        scene.render.filepath=str((args.previews/f"{name}.png").resolve())
        bpy.ops.render.render(write_still=True)
