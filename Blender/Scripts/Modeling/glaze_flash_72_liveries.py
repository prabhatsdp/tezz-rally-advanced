"""Create clear-glass copies of the five painted Flash 72 sources.

Run with Blender --background --python-exit-code 1 --python <this script>.
Use -- --draft <directory> for a scratch copy and smaller preview renders.
"""
import argparse
import math
import os
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from create_flash_72 import Mesh, angles, material, rectangle
from paint_flash_72_variants import ASSET, COLORS, camera_pose

ASSET_ID = "Vehicle_Flash72_01"
SOURCE = ASSET / "Liveries"
DESTINATION = SOURCE / "ClearGlass"
RENDERS = ASSET.parents[2] / "Renders/Vehicles/Flash72_ClearGlass"

GLASS = ("Glass_Windshield", "Glass_Rear", "Glass_Door_L", "Glass_Door_R",
         "Glass_Quarter_L", "Glass_Quarter_R")

CABIN_COLORS = {
    "Floor": ("#29292d",.83,0),
    "Dash": ("#43434a",.67,.01),
    "Trim": ("#5b5550",.55,.08),
    "Cloth": ("#74685c",.84,0),
    "Bolster": ("#51474a",.72,0),
    "Gauge": ("#1f242a",.52,.02),
    "Mark": ("#d8c4a6",.55,.06),
    "Metal": ("#9e8d7b",.45,.38),
}


def clear_glass():
    opaque = bpy.data.materials["M_Flash72_Glass_Opaque"]
    glass = opaque.copy()
    glass.name = "M_Flash72_Glass_Clear"
    glass.diffuse_color = (.85,.92,.96,.16)
    glass.surface_render_method = "BLENDED"
    nodes = glass.node_tree.nodes
    nodes.clear()
    transparent = nodes.new("ShaderNodeBsdfTransparent")
    transparent.inputs["Color"].default_value = (.970,.985,.990,1)
    transparent.location = (-300,90)
    sheen = nodes.new("ShaderNodeBsdfGlossy")
    sheen.inputs["Color"].default_value = (.40,.48,.55,1)
    sheen.inputs["Roughness"].default_value = .085
    sheen.location = (-300,-90)
    # A thin pane treatment keeps the cabin readable under large studio highlights.
    mix = nodes.new("ShaderNodeMixShader")
    mix.inputs[0].default_value = .0075
    output = nodes.new("ShaderNodeOutputMaterial")
    output.location = (245,0)
    links = glass.node_tree.links
    links.new(transparent.outputs[0],mix.inputs[1])
    links.new(sheen.outputs[0],mix.inputs[2])
    links.new(mix.outputs[0],output.inputs["Surface"])
    for name in GLASS:
        mesh = bpy.data.objects[name].data
        for index, slot in enumerate(mesh.materials):
            if slot == opaque:
                mesh.materials[index] = glass


def cabin_shell():
    shell = Mesh()
    shell.box((0,.077,.771),(1.307,1.23,.084),"Floor",.035)
    shell.y_box(0,-.456,1.004,1.281,.081,.437,.072,"Dash",.019)
    shell.y_box(0,.618,.961,1.281,.110,.439,.050,"Dash",.019)
    shell.box((0,.090,.864),(.196,.777,.212),"Trim",.039)
    return shell


def dashboard():
    panel = Mesh()
    panel.solid_grid([
        [(-.625,.655,1.218),(-.497,.673,1.236),(0,.684,1.247),(.497,.673,1.236),(.625,.655,1.218)],
        [(-.621,.546,1.239),(-.491,.532,1.264),(0,.525,1.254),(.491,.532,1.264),(.621,.546,1.239)],
        [(-.601,.393,1.205),(-.490,.380,1.234),(0,.352,1.229),(.490,.380,1.234),(.601,.393,1.205)],
        [(-.565,.351,1.159),(-.490,.324,1.160),(0,.302,1.171),(.490,.324,1.160),(.565,.351,1.159)],
    ],(0,0,-.104),"Dash")
    panel.y_box(-.279,.389,1.234,.282,.144,.126,.039,"Trim",.013)
    panel.y_box(-.279,.310,1.244,.246,.019,.070,.018,"Gauge",.004)
    for x in (-.357,-.281,-.205):
        center = Vector((x,.298,1.244))
        ring = [tuple(center+Vector((.021*math.cos(a),0,.021*math.sin(a)))) for a in angles(12)]
        panel.pipe(ring,.0028,"Mark",6,loop=True)
        panel.pipe([(x,.294,1.242),(x+.009,.294,1.255)],.0024,"Metal",5)
    panel.y_box(.037,.306,1.134,.186,.026,.126,.013,"Gauge",.005)
    for z in (1.151,1.171):
        panel.y_box(.037,.289,z,.150,.012,.006,.002,"Metal",.001)
    panel.y_box(.353,.332,1.153,.330,.018,.085,.013,"Trim",.004)
    return panel


def wheel_and_controls():
    controls = Mesh()
    center = Vector((-.283,.192,1.216))
    u = Vector((1,0,0))
    v = Vector((0,.43,.903)).normalized()
    normal = u.cross(v)
    rim = [tuple(center+.149*(math.cos(a)*u+math.sin(a)*v)) for a in angles(22)]
    controls.pipe(rim,.016,"Gauge",9,loop=True,smooth=True)
    controls.pipe([tuple(center-.032*normal),tuple(center-.175*normal)],.034,"Trim",10)
    controls.y_box(center.x,center.y,center.z,.097,.049,.082,.020,"Trim",.008)
    for angle in (math.radians(30),math.radians(150),math.radians(270)):
        direction = u*math.cos(angle)+v*math.sin(angle)
        controls.pipe([tuple(center+.038*direction),tuple(center+.139*direction)],.008,
                      "Metal",6)
    controls.pipe([(-.025,.095,.886),(-.025,.085,.973),(-.019,.058,1.070)],.013,"Metal",8)
    controls.box((-.019,.058,1.072),(.052,.047,.049),"Gauge",.011)
    controls.pipe([(.041,-.120,.929),(.043,-.013,.962)],.013,"Gauge",7)
    return controls


def front_seat(x):
    seat = Mesh()
    seat.box((x,-.096,.854),(.402,.373,.085),"Gauge",.029)
    seat.box((x,-.034,.961),(.432,.472,.181),"Bolster",.048)
    seat.box((x,-.025,1.036),(.312,.358,.054),"Cloth",.022)
    back = [(.989,-.227,.205,.055),(1.071,-.220,.235,.065),
            (1.297,-.293,.222,.066),(1.433,-.342,.170,.058),
            (1.476,-.344,.125,.052)]
    seat.rings([[(x+u,y+v,z) for u,v in rectangle(w,d,.027)] for z,y,w,d in back],"Bolster")
    insert = [(1.083,-.171,.135,.016),(1.286,-.240,.135,.019),
              (1.422,-.291,.111,.014)]
    seat.rings([[(x+u,y+v,z) for u,v in rectangle(w,d,.010)] for z,y,w,d in insert],"Cloth")
    seat.y_box(x,-.338,1.473,.231,.112,.150,.036,"Trim",.016)
    seat.y_box(x,-.277,1.467,.164,.029,.078,.020,"Cloth",.007)
    return seat


def door_card(side):
    door = Mesh()
    door.prism([(side*.678,.581,.852),(side*.668,.620,1.081),(side*.653,.467,1.162),
                (side*.677,-.350,1.164),(side*.695,-.403,1.107),(side*.684,-.396,.832)],
               (-side*.031,0,0),"Dash")
    door.box((side*.636,.095,1.042),(.087,.468,.056),"Trim",.017)
    door.box((side*.615,.355,1.101),(.042,.129,.033),"Metal",.006)
    return door


def add_interior():
    asset = bpy.data.collections[ASSET_ID]
    group = bpy.data.collections.new("Cab_Interior")
    asset.children.link(group)
    mats = {key:material(f"Cab_{key}",*value) for key,value in CABIN_COLORS.items()}
    visual = bpy.data.objects["Visual"]
    cabin_shell().build("Cab_Interior_Floor_and_Bulkhead",group,visual,mats)
    dashboard().build("Cab_Interior_Dashboard",group,visual,mats)
    wheel_and_controls().build("Cab_Interior_Driving_Controls",group,visual,mats)
    for side, tag in ((-1,"L"),(1,"R")):
        front_seat(side*.306).build(f"Cab_Interior_Seat_{tag}",group,visual,mats)
        hinge = bpy.data.objects[f"Door_{tag}_Hinge"]
        inverse = hinge.matrix_world.inverted()
        card = door_card(side)
        card.points = [tuple(inverse @ Vector(point)) for point in card.points]
        card.build(f"Cab_Interior_DoorCard_{tag}",group,hinge,mats)


def detail_camera(scene):
    target = Vector((-.075,.115,1.31))
    camera = scene.camera
    camera.location = target + Vector((-3.8,7.85,1.15))
    camera.rotation_euler = (target-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.ortho_scale = 2.48
    scene.render.resolution_x,scene.render.resolution_y = 1170,790


def save_copy(source, destination, preview):
    bpy.ops.wm.open_mainfile(filepath=str(source))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.view_layer.update()
    clear_glass()
    add_interior()
    scene = bpy.context.scene
    scene.name += " | Clear Glass"
    scene["glazing"] = "Clear windshield, side windows and rear window"
    scene.render.filepath = "//"+Path(os.path.relpath(preview,destination.parent)).as_posix()+"/"
    scene.cycles.transparent_max_bounces = 12
    camera_pose(scene,"FrontThreeQuarter")
    for image in bpy.data.images:
        if image.packed_file and image.filepath.startswith("//"):
            external = Path(bpy.path.abspath(image.filepath))
            image.filepath = "//"+Path(os.path.relpath(external,destination.parent)).as_posix()
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.type = "MATERIAL"
                space.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()
    bpy.ops.wm.save_as_mainfile(filepath=str(destination),compress=True,relative_remap=False)
    return scene


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--draft",type=Path)
    parser.add_argument("--schemes",nargs="+",choices=tuple(COLORS))
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    destination = args.draft/"models" if args.draft else DESTINATION
    preview = args.draft/"renders" if args.draft else RENDERS
    schemes = args.schemes or COLORS
    candidates = {key:destination/f"{ASSET_ID}_Livery_{key}_ClearGlass.blend" for key in schemes}
    if any(path.exists() for path in candidates.values()):
        raise FileExistsError("A clear-glass copy already exists. Choose a fresh scratch directory.")
    destination.mkdir(parents=True,exist_ok=True)
    preview.mkdir(parents=True,exist_ok=True)
    for key,path in candidates.items():
        scene = save_copy(SOURCE/f"{ASSET_ID}_Livery_{key}.blend",path,preview)
        scene.cycles.samples = 16 if args.draft else 30
        scene.render.resolution_percentage = 65 if args.draft else 100
        for view in ("FrontThreeQuarter","CabinDetail"):
            if view == "CabinDetail":
                detail_camera(scene)
            scene.render.filepath = str(preview/f"{key}_{view}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
