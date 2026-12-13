"""Paint separate Blender copies of the approved Flash 72 wheel-stance model.

Run with Blender --background --python-exit-code 1 --python <this script>.
Uses ImageMagick to rasterize the livery artwork. --draft writes to a scratch
folder and makes smaller renders so the artwork can be checked before delivery.
"""
import argparse
import math
import os
import shutil
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from project_config import ROOT, linear_color

ASSET = ROOT / "Blender/Assets/Vehicles/Flash72"
SOURCE = ASSET / "Vehicle_Flash72_01_WheelStance.blend"
TEXTURES = ROOT / "Blender/Textures/Vehicles/Flash72"
RENDERS = ROOT / "Blender/Renders/Vehicles/Flash72_Liveries"
FONT_DIR = Path("/System/Library/Fonts/Supplemental")
BODY_RED = "#b81e1b"
ATLAS_SIZE = 2048

COLORS = {
    # Paint, hood stripe, rear field, diagonal, highlight, roof, letters, flare.
    "Default": ("#eadccd","#213452","#cf3418","#f85c0b","#ff9e34","#222d40","#141a27","#343e51"),
    "Yellow": ("#ffae04","#1e242e","#e5a00a","#29292d","#ffdc52","#292b31","#1d2127","#39372f"),
    "Olive": ("#53583e","#282d23","#3a4030","#717252","#a69a6c","#33382d","#f4e7cf","#323632"),
    "Blue": ("#449fdb","#193e63","#d74c1a","#f58124","#ffe4a9","#273d58","#183b60","#364653"),
    "Red": ("#292b35","#202633","#be241b","#ed4a23","#ff9b53","#272d39","#f4e7d7","#343a47"),
}
CHARTS = {
    "left": (54,70,1110,240),
    "right": (54,398,1110,240),
    "top": (1250,74,650,1570),
    "front": (54,734,690,238),
    "rear": (54,1064,690,248),
}
UV_NAME = "LiveryUV"


def chart_point(name, a, b):
    x,y,w,h = CHARTS[name]
    if name in ("left","right"):
        u = (.5 - a/4.4) if name == "left" else (.5 + a/4.4)
        v = (1.36-b)/.96
    elif name == "top":
        u,v = .5 + a/1.69, .5 - b/4.42
    else:
        u = .5 + (a/1.61 if name == "front" else -a/1.61)
        v = (1.345-b)/.595
    return (x+u*w, y+v*h)


def draw_polygon(parts, chart, color, points):
    pixels = " ".join(f"{x:.3f},{y:.3f}" for x,y in
                      (chart_point(chart,*point) for point in points))
    parts.append(f'<polygon fill="{color}" points="{pixels}"/>')


def draw_rect(parts, chart, color, a, b, c, d):
    draw_polygon(parts,chart,color,[(a,b),(c,b),(c,d),(a,d)])


def side_art(parts, chart, key, field, slash, edge):
    poly = lambda color, points: draw_polygon(parts,chart,color,points)
    if key == "Red":
        # Red nose and upper shoulders on the charcoal-bodied scheme.
        poly(BODY_RED,[(2.25,.45),(2.25,1.38),(.815,1.38),(.72,1.21),
                       (.92,.96),(.76,.77),(.76,.45)])
        poly("#c52a21",[(.90,1.37),(-.48,1.37),(-.68,1.231),(.65,1.222)])
    if key == "Yellow":
        poly("#e39b0e",[(2.20,.55),(2.20,.92),(.91,.92),(.74,.72),(.74,.55)])
    poly(field,[(.68,.655),(.68,.699),(.12,.724),(-.36,.775),(-.54,.920),(-.87,1.36),
                (-2.21,1.36),(-2.21,.47),(-.77,.47),(-.51,.650),(-.20,.691)])
    poly(slash,[(.67,.660),(.67,.692),(.10,.723),(-.36,.772),(-.537,.924),(-.87,1.36),
                (-1.22,1.36),(-.741,.870),(-.51,.712),(.045,.672)])
    poly(edge,[(-.17,.735),(-.39,.763),(-.555,.892),(-.898,1.36),(-.955,1.36),
               (-.599,.898),(-.417,.751),(-.186,.721)])
    poly(edge,[(-.479,.722),(-.554,.732),(-.714,.865),(-.921,1.137),
               (-.825,.922),(-.632,.742),(-.552,.715)])
    poly(slash,[(-1.453,1.36),(-1.515,1.36),(-1.165,.908),(-1.072,.842)])
    if key in ("Default","Blue","Red"):
        poly(edge,[(-1.487,1.36),(-1.509,1.36),(-1.203,.961),(-1.172,.95)])
    if key == "Yellow":
        poly("#272a31",[(-1.743,1.36),(-2.22,1.36),(-2.22,.87),(-1.963,.998),(-1.672,1.277)])
    if key == "Olive":
        poly("#444837",[(-1.708,1.36),(-2.22,1.36),(-2.22,.77),(-1.909,.818),(-1.527,1.216)])


def vector_art(key, palette):
    paint,stripe,field,slash,edge,roof,_,_ = palette
    parts = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{ATLAS_SIZE}" height="{ATLAS_SIZE}" '
             f'viewBox="0 0 {ATLAS_SIZE} {ATLAS_SIZE}">',
             f'<rect width="{ATLAS_SIZE}" height="{ATLAS_SIZE}" fill="{paint}"/>']
    for chart in CHARTS:
        x,y,w,h = CHARTS[chart]
        parts.extend([f'<defs><clipPath id="{chart}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/>'
                      '</clipPath></defs>',f'<g clip-path="url(#{chart})">'])
        if chart in ("left","right"):
            side_art(parts,chart,key,field,slash,edge)
        elif chart == "top":
            if key == "Red":
                draw_rect(parts,chart,BODY_RED,-.85,.71,.85,2.22)
            # Taper the bonnet stripe into the cowl and continue it across the roof.
            draw_polygon(parts,chart,stripe,[(-.265,2.22),(.265,2.22),(.292,1.76),
                         (.292,.79),(.250,.71),(-.250,.71),(-.292,.79),(-.292,1.76)])
            draw_rect(parts,chart,slash,-.123,2.22,-.103,.715)
            draw_rect(parts,chart,edge,-.103,2.22,-.098,.715)
            draw_polygon(parts,chart,roof,[(-.413,.293),(.413,.293),(.482,.192),
                         (.472,-.485),(-.472,-.485),(-.482,.192)])
            draw_rect(parts,chart,slash,-.123,.284,-.103,-.485)
            draw_rect(parts,chart,edge,-.103,.284,-.098,-.485)
        elif chart == "front":
            if key == "Red":
                draw_rect(parts,chart,BODY_RED,-.805,1.35,.805,.75)
            draw_rect(parts,chart,stripe,-.265,1.35,.265,1.086)
            draw_rect(parts,chart,slash,-.123,1.35,-.103,1.087)
            draw_rect(parts,chart,edge,-.103,1.35,-.098,1.087)
        else:
            draw_rect(parts,chart,field,-.805,1.345,.805,.751)
            draw_polygon(parts,chart,slash,[(-.38,1.345),(-.245,1.345),(-.376,1.16),(-.494,1.16)])
            draw_polygon(parts,chart,edge,[(-.224,1.345),(-.196,1.345),(-.321,1.17),(-.346,1.17)])
            draw_polygon(parts,chart,slash,[(.46,.75),(.61,.75),(.79,1.074),(.642,1.074)])
        parts.append("</g>")
    parts.append("</svg>")
    return "\n".join(parts)


def write_atlas(key, palette, destination, magick):
    with TemporaryDirectory(prefix="flash72-art-") as tmp:
        svg = Path(tmp) / "artwork.svg"
        svg.write_text(vector_art(key,palette))
        drawing = [magick,"-background","none","-density","192",str(svg),
                   "-resize",f"{ATLAS_SIZE}x{ATLAS_SIZE}"]
        for side in ("left","right"):
            ink = palette[6]
            number = "#fffbeb" if key != "Yellow" else "#ffe99b"
            for label, y, z, width, height, color in (
                ("PULSE", .091, .993, .891, .194, ink),
                ("RALLY TEAM", .095, .829, .654, .069, ink),
                ("27", -1.853, 1.169, .258, .154, number),
            ):
                x_px,y_px = chart_point(side,y,z)
                w = round(width*CHARTS[side][2]/4.4)
                h = round(height*CHARTS[side][3]/.96)
                font = FONT_DIR / ("Arial Bold Italic.ttf" if label=="RALLY TEAM" else "Arial Black.ttf")
                drawing.extend(["(","-background","none","-font",str(font),"-fill",color,
                                "-pointsize","240",f"label:{label}"])
                if label != "RALLY TEAM":
                    drawing.extend(["-shear","-13x0"])
                drawing.extend(["-trim","+repage","-resize",f"{w}x{h}!",")","-geometry",
                                f"+{round(x_px-w/2)}+{round(y_px-h/2)}","-composite"])
        drawing.extend(["-colorspace","sRGB","-depth","8",f"PNG24:{destination}"])
        subprocess.run(drawing,check=True)


def exterior_chart(name):
    if name.startswith(("Fender_Front_","Door_")) and (
        name.startswith("Fender") or name.endswith("_Outer")
    ):
        return "left" if "_L" in name else "right"
    if name.startswith(("Bed_OuterQuarter_","Bed_TopRail_")):
        return "left" if name.endswith("_L") else "right"
    if name in ("Hood_Shell","Hood_Scoop","Cab_Roof"):
        return "top"
    return {"Front_HeadlampPanel":"front","Bed_Tailgate_and_Insert":"rear"}.get(name)


def finish_panel(obj, chart, livery, original_paint):
    mesh = obj.data
    uv = mesh.uv_layers.new(name=UV_NAME)
    mesh.uv_layers.active = uv
    uv.active_render = True
    for poly in mesh.polygons:
        if mesh.materials[poly.material_index] != original_paint:
            continue
        for loop_index in poly.loop_indices:
            vertex = mesh.vertices[mesh.loops[loop_index].vertex_index]
            x,y,z = obj.matrix_world @ vertex.co
            a,b = (y,z) if chart in ("left","right") else ((x,y) if chart=="top" else (x,z))
            atlas_x,atlas_y = chart_point(chart,a,b)
            uv.data[loop_index].uv = (atlas_x/ATLAS_SIZE,1-atlas_y/ATLAS_SIZE)
    for i,material in enumerate(mesh.materials):
        if material == original_paint:
            mesh.materials[i] = livery


def change_color(material, color):
    rgba = (*linear_color(color),1)
    material.diffuse_color = rgba
    material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = rgba


def apply_paint(key, palette, atlas):
    paint = bpy.data.materials["M_Flash72_Body"]
    body_color = BODY_RED if key=="Red" else palette[0]
    change_color(paint,body_color)
    base = paint.copy()
    base.name = f"M_Flash72_Livery_{key}"
    shader = base.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Coat Weight"].default_value = .19
    shader.inputs["Coat Roughness"].default_value = .34
    shader.inputs["Roughness"].default_value = .42
    nodes = base.node_tree.nodes
    image = bpy.data.images.load(str(atlas),check_existing=True)
    image.name = atlas.stem
    image.colorspace_settings.name = "sRGB"
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = UV_NAME
    uv.location = (-595,245)
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    nodes.active = tex
    tex.extension = "EXTEND"
    tex.location = (-365,245)
    base.node_tree.links.new(uv.outputs["UV"],tex.inputs["Vector"])
    base.node_tree.links.new(tex.outputs["Color"],shader.inputs["Base Color"])
    for obj in bpy.data.collections["Vehicle_Flash72_01"].all_objects:
        chart = exterior_chart(obj.name) if obj.type=="MESH" else None
        if chart:
            finish_panel(obj,chart,base,paint)
    change_color(bpy.data.materials["M_Flash72_Flare"],palette[-1])
    glass = bpy.data.materials["M_Flash72_Glass_Opaque"]
    change_color(glass,"#101621")
    glass.node_tree.nodes.get("Principled BSDF").inputs["Specular IOR Level"].default_value = .055
    for part, color, strength in (
        ("Head","#ffb84c",3.0), ("Aux","#ffad42",3.9),
        ("Marker","#ffaa45",.7), ("Stop","#fa5225",.85),
    ):
        light = bpy.data.materials[f"M_Flash72_Lamp_{part}"].node_tree.nodes.get("Principled BSDF")
        light.inputs["Emission Color"].default_value = (*linear_color(color),1)
        light.inputs["Emission Strength"].default_value = strength
    return image


def camera_pose(scene, view):
    rear = view == "RearThreeQuarter"
    angle = math.radians(38)
    elevation = math.radians(13 if rear else 10)
    aim = Vector((0,-.08 if rear else 0,.985))
    direction = 1 if rear else -1
    camera = scene.camera
    camera.location = aim + 10*Vector((direction*math.sin(angle)*math.cos(elevation),
                                       -direction*math.cos(angle)*math.cos(elevation),
                                       math.sin(elevation)))
    camera.rotation_euler = (aim-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.ortho_scale = 4.92
    scene.render.resolution_x,scene.render.resolution_y = 1250,790


def set_review_style(scene):
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.compositor_device = "CPU"
    for obj in bpy.data.collections["MODEL_REVIEW_Studio"].objects:
        if obj.type == "LIGHT":
            obj.data.energy *= .88
    comp = bpy.data.node_groups.new("Flash 72 Review Bloom","CompositorNodeTree")
    comp.interface.new_socket(name="Image",in_out="OUTPUT",socket_type="NodeSocketColor")
    scene.compositing_node_group = comp
    render = comp.nodes.new("CompositorNodeRLayers")
    glare = comp.nodes.new("CompositorNodeGlare")
    glare.inputs["Type"].default_value = "Fog Glow"
    glare.inputs["Size"].default_value = .38
    glare.inputs["Threshold"].default_value = 1.6
    glare.inputs["Strength"].default_value = .44
    glare.location.x = 230
    output = comp.nodes.new("NodeGroupOutput")
    output.location.x = 450
    comp.links.new(render.outputs["Image"],glare.inputs["Image"])
    comp.links.new(glare.outputs["Image"],output.inputs["Image"])
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.color_type = "TEXTURE"
                space.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--draft",type=Path)
    parser.add_argument("--schemes",nargs="+",choices=tuple(COLORS))
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    magick = shutil.which("magick") or "/opt/homebrew/bin/magick"
    asset_dir = (args.draft/"models") if args.draft else ASSET/"Liveries"
    texture_dir = (args.draft/"textures") if args.draft else TEXTURES
    render_dir = (args.draft/"renders") if args.draft else RENDERS
    variants = {key:asset_dir/f"Vehicle_Flash72_01_Livery_{key}.blend" for key in (args.schemes or COLORS)}
    if any(path.exists() for path in variants.values()):
        raise FileExistsError("A livery copy already exists. Use a fresh draft output directory.")
    for folder in (asset_dir,texture_dir,render_dir):
        folder.mkdir(exist_ok=True,parents=True)
    for key,output in variants.items():
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
        bpy.context.preferences.filepaths.save_version = 0
        bpy.context.view_layer.update()
        atlas = texture_dir/f"T_Flash72_Livery_{key}.png"
        if atlas.exists():
            raise FileExistsError(atlas)
        write_atlas(key,COLORS[key],atlas,magick)
        image = apply_paint(key,COLORS[key],atlas)
        image.pack()
        image.filepath = "//"+Path(os.path.relpath(atlas,output.parent)).as_posix()
        scene = bpy.context.scene
        scene.name = f"Flash 72 | {key} Livery"
        scene["livery"] = f"Pulse 27 - {key}"
        camera_pose(scene,"FrontThreeQuarter")
        set_review_style(scene)
        scene.render.filepath = "//../../../../Renders/Vehicles/Flash72_Liveries/"
        bpy.ops.wm.save_as_mainfile(filepath=str(output),compress=True,relative_remap=False)
        scene.render.resolution_percentage = 64 if args.draft else 100
        scene.cycles.samples = 14 if args.draft else 24
        for view in ("FrontThreeQuarter","RearThreeQuarter"):
            camera_pose(scene,view)
            scene.render.filepath = str(render_dir / f"{key}_{view}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
