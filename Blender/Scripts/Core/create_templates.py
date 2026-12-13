"""Create editable Phase 0 templates. Run in Blender with --factory-startup."""
import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from project_config import ROOT, config, linear_color

PALETTE = config("palette")["colors"]
PROFILES = config("lighting")["profiles"]


def material(name, color):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    result.use_fake_user = True
    rgba = (*linear_color(color), 1.0)
    result.diffuse_color = rgba
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = 0.85
    return result


def box(collection, name, center, size, surface, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for previous in list(obj.users_collection):
        previous.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(surface)
    if bevel:
        modifier = obj.modifiers.new("Edge radius", "BEVEL")
        modifier.width = bevel
        modifier.segments = 3
        obj.modifiers.new("Corner normals", "WEIGHTED_NORMAL")
    return obj


def camera(collection, name, position, target, lens=50, ortho=None):
    data = bpy.data.cameras.new(name)
    data.lens = lens
    if ortho:
        data.type = "ORTHO"
        data.ortho_scale = ortho
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = position
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()
    return obj


def add_lighting(scene, profile):
    lights = bpy.data.collections.new(f"LIGHTING_{profile['id']}")
    scene.collection.children.link(lights)
    sun = bpy.data.lights.new("Sun_" + profile["id"], "SUN")
    sun.color = linear_color(profile["sun"])
    sun.energy = profile["intensity"]
    sun.angle = math.radians(35 if profile["id"] == "Overcast" else 4)
    sun_obj = bpy.data.objects.new(sun.name, sun)
    lights.objects.link(sun_obj)
    elevation, azimuth = (math.radians(profile[key]) for key in ("elevation", "azimuth"))
    direction = Vector((math.sin(azimuth) * math.cos(elevation),
                        -math.cos(azimuth) * math.cos(elevation), math.sin(elevation)))
    sun_obj.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()

    world = bpy.data.worlds.new(profile["id"])
    world.use_nodes = True
    scene.world = world
    nodes = world.node_tree.nodes
    links = world.node_tree.links
    ambient = nodes.get("Background")
    ambient.inputs["Color"].default_value = (*linear_color(profile["ambientSky"]), 1)
    ambient.inputs["Strength"].default_value = profile["ambientStrength"]
    # Keep viewport and light values editable. The camera sees a separate sky color.
    background = nodes.new("ShaderNodeBackground")
    coords = nodes.new("ShaderNodeTexCoord")
    height = nodes.new("ShaderNodeSeparateXYZ")
    absolute_height = nodes.new("ShaderNodeMath")
    absolute_height.operation = "ABSOLUTE"
    ramp_node = nodes.new("ShaderNodeValToRGB")
    ramp = ramp_node.color_ramp
    ramp.elements[0].color = (*linear_color(profile["skyHorizon"]), 1)
    ramp.elements[1].position = 0.43
    ramp.elements[1].color = (*linear_color(profile["skyTop"]), 1)
    path = nodes.new("ShaderNodeLightPath")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(coords.outputs["Normal"], height.inputs[0])
    links.new(height.outputs["Z"], absolute_height.inputs[0])
    links.new(absolute_height.outputs[0], ramp_node.inputs[0])
    links.new(ramp_node.outputs["Color"], background.inputs["Color"])
    links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    links.new(ambient.outputs[0], mix.inputs[1])
    links.new(background.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], nodes.get("World Output").inputs[0])


def create_template(kind, overwrite, render):
    path = ROOT / "Blender" / "Templates" / f"{kind}Template.blend"
    if path.exists() and not overwrite:
        raise FileExistsError(f"{path} exists. Use --overwrite only with permission to replace it.")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 1440, 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = "//../Renders/Showcases/"
    collections = {}
    for name in config("modeling")["collections"]:
        collection = bpy.data.collections.new(name)
        scene.collection.children.link(collection)
        collections[name] = collection
    reference = collections["REFERENCES"]
    floor = material("M_Showcase_Ground", PALETTE["Showcase ground"])
    limestone = material("M_Showcase_Catalog", PALETTE["Showcase catalog"])
    chalk = material("M_Showcase_Marks", PALETTE["Asphalt"])
    grass = material("M_Showcase_Environment", PALETTE["Main grass"])
    for name in ("Deciduous foliage", "Tree trunks", "Light rock", "House walls"):
        material("M_Palette_" + name.replace(" ", "_"), PALETTE[name])
    box(reference, "Stage ground", (0, 0, -0.17), (180, 180, 0.30), floor)
    if kind == "Showcase":
        box(reference, "A Catalog platform", (-7.3, 0, 0.05), (12.8, 12.0, 0.18), limestone, 0.08)
        box(reference, "B Environment platform", (7.3, 0, 0.035), (13.0, 12.0, 0.15), grass, 0.08)
        for column in (-11, -7.3, -3.6):
            for row in (-3.6, 0, 3.6):
                for offset in (-0.14, 0.14):
                    box(reference, "Catalog position mark", (column + offset, row, 0.143),
                        (0.18, 0.035, 0.006), chalk)
        camera(collections["CAMERAS"], "Catalog Orthographic", (-7.3, -11, 15), (-7.3, 0, 0), ortho=16)
        camera(collections["CAMERAS"], "Gameplay Elevated", (12, -10, 11), (7, 0, 0), lens=45)
        camera(collections["CAMERAS"], "Perspective Inspection", (-10, -8, 5), (-7, 0, 1))
        scene.camera = camera(collections["CAMERAS"], "Overview", (12, -34, 23), (0, 0, 0), lens=46)
        camera(collections["CAMERAS"], "Atmosphere Preview", (8, -42, 8), (0, 0, 2), lens=43)
        ruler_start, ruler_y, ruler_z = -12.5, -5.0, 0.147
    else:
        box(reference, "Inspection platform", (0, 0, 0.025), (12, 12, 0.1), limestone, 0.04)
        scene.camera = camera(collections["CAMERAS"], "Asset Preview", (8, -12, 7), (0, 0, 1), lens=52)
        ruler_start, ruler_y, ruler_z = -4.5, -3.0, 0.082

    box(reference, "5 m ground rule", (ruler_start + 2.5, ruler_y, ruler_z), (5, 0.035, 0.009), chalk)
    for metre in range(6):
        tick = 0.30 if metre in (0, 5) else 0.14
        box(reference, f"Rule {metre} m", (ruler_start + metre, ruler_y, ruler_z),
            (0.027, tick, 0.01), chalk)
    text_data = bpy.data.texts.new("Template instructions")
    text_data.write("Metric / 1 unit = 1 m. Blender Z-up, author forward +Y.\n"
                    "Switch the scene to change lighting. Reference stage is shared by all scenes.\n"
                    "Export only a named asset collection below EXPORT_ASSETS using Blender/Scripts/Export/export_asset.py.\n")
    # Copy only the master scene container. Geometry collections and cameras stay linked.
    scenes = [scene] + [scene.copy() for _ in PROFILES[1:]]
    primary = "Neutral" if kind == "Asset" else "GoldenHour"
    profiles = sorted(PROFILES, key=lambda profile: profile["id"] != primary)
    for variant, profile in zip(scenes, profiles):
        variant.name = profile["id"]
        variant.use_fake_user = True
        add_lighting(variant, profile)
    bpy.context.window.scene = scene
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
    if render and kind == "Showcase":
        scene.camera = bpy.data.objects["Atmosphere Preview"]
        scene.view_settings.exposure = 0.55
        scene.render.filepath = str(ROOT / "Blender/Renders/Showcases/Phase0_GoldenHour.png")
        bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--overwrite", action="store_true")
    parser.add_argument("--render", action="store_true")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    for kind in ("Asset", "Showcase"):
        create_template(kind, args.overwrite, args.render)


if __name__ == "__main__":
    main()
