"""Author the five conifer silhouettes and their two linked color treatments."""
import argparse
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core")]
from broadleaf_textures import SIZE, png
from create_broadleaf_trees import Geometry, atlas_uv, object_from_mesh, tube
from create_templates import box, camera, material
from project_config import ROOT, config, linear_color

SETTINGS = config("pine")
ASSET_PATH = ROOT / "Blender/Assets/Vegetation/Trees/PineConifers.blend"
NEEDLE_REL = "Blender/Textures/Vegetation/Pine/T_Pine_Needles.png"
BARK_REL = "Blender/Textures/Vegetation/Broadleaf/T_Broadleaf_Bark.png"
BARK, NEEDLES = range(2)


@dataclass(frozen=True)
class Pine:
    height: float
    trunk_radius: float
    lean: tuple
    # Elevation of the skirt, reach from the trunk, skirt rise, and tier offset in % of height.
    tiers: tuple


PINES = (
    Pine(12.40, .265, (.020, .017), (
        (.188,.245,.23,-.015), (.315,.225,.22,.012), (.444,.188,.22,-.009),
        (.571,.159,.196,.010), (.686,.121,.177,-.011), (.795,.087,.146,.009),
        (.867,.054,.133,.002))),
    Pine(9.10, .214, (-.019,.019), (
        (.174,.294,.255,.023), (.300,.280,.238,-.015), (.438,.217,.230,.025),
        (.558,.188,.195,-.020), (.681,.141,.172,.017), (.793,.104,.144,-.008),
        (.873,.062,.127,.007))),
    Pine(10.25, .167, (.022,-.024), (
        (.201,.143,.225,-.007), (.346,.142,.198,.005), (.479,.117,.202,-.009),
        (.608,.102,.178,.004), (.722,.077,.153,-.004), (.823,.057,.177,.008))),
    Pine(7.75, .190, (.058,.028), (
        (.188,.306,.218,-.052), (.301,.270,.211,.029), (.423,.245,.205,.042),
        (.553,.212,.191,-.033), (.676,.139,.162,.006), (.792,.092,.135,.021),
        (.880,.051,.120,.008))),
    Pine(4.30, .098, (-.028,.012), (
        (.180,.222,.273,-.012), (.346,.196,.240,.023), (.489,.152,.227,-.012),
        (.647,.116,.207,.010), (.793,.076,.207,-.006))),
)


def paint_needles(path):
    if path.exists():
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    pixels = bytearray(SIZE * SIZE * 4)
    tile = SIZE // 2
    rng = random.Random(139)
    for index, brightness in enumerate((216, 175, 201, 237)):
        left, top = tile * (index % 2), tile * (index // 2)
        for y in range(tile):
            for x in range(tile):
                u, v = math.tau * x / tile, math.tau * y / tile
                slope = 6 * math.sin(5*u+2*v) + 4 * math.cos(4*v-3*u) + 5 * math.cos(9*u+v)
                tone = round(brightness + slope)
                pixel = ((top+y)*SIZE + left+x)*4
                pixels[pixel:pixel+4] = bytes((tone-1, min(255,tone+3), tone-8, 255))
        for _ in range(1600):
            x, y = rng.randrange(tile), rng.randrange(tile)
            reach = rng.randrange(3, 12)
            angle = rng.uniform(-.92,.92)
            delta = rng.choice((-20, -12, -5, 7, 15))
            for step in range(reach):
                x_pos = (x + round(math.sin(angle)*step)) % tile
                y_pos = (y + round(math.cos(angle)*step)) % tile
                offset = ((top+y_pos)*SIZE + left+x_pos)*4
                tint = delta * math.sin(math.pi * (step + .5) / reach)
                for channel in (0,1,2):
                    pixels[offset+channel] = max(0,min(255,round(pixels[offset+channel]+tint)))
    png(path, pixels)


def pine_axis(pine, height):
    return Vector((pine.lean[0] * height ** 1.4 + .014 * math.sin(6*height)*height,
                   pine.lean[1] * height + .016 * math.sin(7*height)*height, height)) * pine.height


# Each sweep runs from a recessed notch over a shoulder to a hanging tip and back.
# Tuples hold position around the lobe, radial reach and vertical offset in the tier.
HEM_PROFILES = (
    ((0.00, .68, .17), (.22, .95, .022), (.35, .85, .112), (.57, 1.11, -.067), (.82, .93, .014)),
    ((0.00, .70, .16), (.49, 1.10, -.064), (.78, .91, .028)),
    ((0.00, .75, .13), (.50, 1.07, -.04)),
)


def scalloped_tier(geometry, creases, center, apex, radius, rise, lobes, phase, lod, seed):
    """Build one continuous folded whorl with an angular, lobed lower edge."""
    profile = HEM_PROFILES[lod]
    rim, shoulder = [], []
    rng = random.Random(seed)
    # The small notch between the shoulder and main tip reads as a second tooth up close.
    # Keep variations coherent along each foliage panel, including its folds and rim.
    spread = [rng.uniform(.88, 1.10) for _ in range(lobes)]
    hang = [rng.uniform(-.050, .041) for _ in range(lobes)]
    twist = [rng.uniform(-.13, .13) for _ in range(lobes)]
    colors = [rng.choice((0, 2, 2, 3)) for _ in range(lobes)]
    for lobe in range(lobes):
        for offset, reach, drop in profile:
            blend = math.sin(math.pi * offset)
            angle = phase + math.tau * (lobe + offset + twist[lobe] * blend) / lobes
            x, y = math.cos(angle), math.sin(angle)
            hem_radius = reach * radius * (1 + (spread[lobe] - 1) * blend)
            rim.append(geometry.vertex(center + Vector((x * hem_radius, y * hem_radius * .92,
                                                        rise * (drop + hang[lobe] * blend)))))
            if lod < 2:
                # The raised fold behind each tip catches a strip of light. Valleys recede into the tier.
                fold_radius = radius * (.29 + .30 * reach + .042 * blend + .024 * x)
                fold_z = rise * (.43 + .09 * blend + .40 * drop)
                shoulder.append(geometry.vertex(center + Vector((x * fold_radius, y * fold_radius * .92, fold_z))))

    bottom = geometry.vertex(center + Vector((0, 0, -rise * .12)))
    top = geometry.vertex(apex)
    step_count = len(rim)
    per_lobe = len(profile)
    for index, here in enumerate(rim):
        next_index = (index + 1) % step_count
        nxt = rim[next_index]
        lobe = index // per_lobe
        tile = colors[lobe]
        left = (index % per_lobe) / per_lobe
        right = left + 1 / per_lobe
        mid = (left + right) / 2

        geometry.face((bottom, nxt, here),
                      (atlas_uv(1, mid, .13), atlas_uv(1, right, .57), atlas_uv(1, left, .57)), NEEDLES)
        if shoulder:
            a, b = shoulder[index], shoulder[next_index]
            geometry.face((here, nxt, b, a),
                          tuple(atlas_uv(tile, u, v) for u, v in ((left, .08), (right, .08),
                                                                 (right, .61), (left, .61))), NEEDLES)
            geometry.face((a, b, top),
                          (atlas_uv(tile, left, .61), atlas_uv(tile, right, .61), atlas_uv(tile, mid, .98)), NEEDLES)
            if index % per_lobe == 0:
                creases.add(tuple(sorted((here, a))))
        else:
            geometry.face((here, nxt, top),
                          (atlas_uv(tile, left, .12), atlas_uv(tile, right, .12), atlas_uv(tile, mid, .98)), NEEDLES)
        creases.add(tuple(sorted((here, nxt))))


def pine_foliage(pine, index, lod):
    geometry = Geometry()
    creases = set()
    for tier, (grade, reach, thickness, drift) in enumerate(pine.tiers):
        seed = index * 127 + tier * 19
        center = pine_axis(pine, grade)
        radius = reach * pine.height
        center.x += drift * pine.height
        center.y += math.sin(2 * tier + index) * radius * .10
        apex = pine_axis(pine, grade + thickness)
        apex.x += drift * pine.height * .45
        wide = (10, 11, 8, 10, 8)[index - 1]
        lower = max(6, wide - max(0, tier - 2))
        if index == 4 and tier >= 4:
            lower -= 1
        lobes = (lower, max(5, lower - 2), max(4, lower // 2 + 1))[lod]
        phase = random.Random(seed).uniform(-math.pi, math.pi)
        scalloped_tier(geometry, creases, center, apex, radius, thickness * pine.height, lobes, phase, lod, seed)
    return geometry, creases


def needle_mesh(name, geometry, creases, vertical_scale, materials):
    mesh = geometry.mesh(name, vertical_scale, materials)
    sharp = mesh.attributes.new("sharp_edge", "BOOLEAN", "EDGE")
    sharp.data.foreach_set("value", [tuple(sorted(edge.vertices)) in creases for edge in mesh.edges])
    return mesh


def pine_meshes(pine, index, materials):
    levels = []
    high_point = None
    for lod in range(3):
        bark = Geometry()
        foliage, creases = pine_foliage(pine, index, lod)
        stem = ((0, .024, .068, .17, .34, .53, .72, .88, .945),
                (0, .041, .16, .36, .60, .86, .94),
                (0, .09, .32, .65, .94))[lod]
        radii = ((1.59, 1.23, 1.05, .93, .78, .58, .39, .19, .067),
                 (1.57, 1.12, .94, .75, .52, .23, .071),
                 (1.55, 1.03, .78, .45, .09))[lod]
        tube(bark, [pine_axis(pine, z) for z in stem],
             [radius * pine.trunk_radius for radius in radii], (8, 6, 5)[lod], index, True)

        if lod == 0 and index in (3, 4):
            # Small exposed branches remain under the two lower tiers on the open forms.
            for tier, (grade, reach, thickness, drift) in enumerate(pine.tiers[:2]):
                rng = random.Random(index * 127 + tier * 19)
                phase = rng.uniform(-math.pi, math.pi)
                center = pine_axis(pine, grade)
                center.x += drift * pine.height
                center.y += math.sin(2 * tier + index) * reach * pine.height * .10
                for limb in range(6 if index == 3 else 7):
                    angle = phase + math.tau * limb / (6 if index == 3 else 7) + rng.uniform(-.17, .17)
                    length = reach * pine.height * rng.uniform(.82, 1.045)
                    rise = thickness * pine.height
                    base = center + Vector((0, 0, rise * rng.uniform(-.095, .08)))
                    # Skip the retired foliage-width and curvature draws to retain the existing twig placement.
                    rng.uniform(.21, .29)
                    rng.uniform(-.12, .12)
                    if limb % 2:
                        continue
                    radial = Vector((math.cos(angle), math.sin(angle), 0))
                    start = pine_axis(pine, max(.03, grade - .065))
                    mid = base + radial * length * .46 + Vector((0, 0, rise * .12))
                    end = base + radial * length * .75 + Vector((0, 0, rise * .14))
                    tube(bark, [start, mid, end], [pine.trunk_radius * radius for radius in (.31, .18, .076)],
                         5, limb + index)

        if high_point is None:
            high_point = max(vertex.z for vertex in foliage.vertices)
        scale = pine.height / high_point
        levels.append({
            "Bark": bark.mesh(f"Tree_Pine_{index:02d}_Bark_LOD{lod}", scale, materials),
            "Needles": needle_mesh(f"Tree_Pine_{index:02d}_Needles_LOD{lod}", foliage, creases, scale, materials),
        })
    return levels


def make_material(name, path, color):
    surface = material(name,color)
    nodes, links = surface.node_tree.nodes,surface.node_tree.links
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(ROOT/path),check_existing=True)
    node = nodes.new("ShaderNodeMixRGB")
    node.blend_type = "MULTIPLY"
    node.inputs[0].default_value = 1
    node.inputs[2].default_value = (*linear_color(color),1)
    shader = nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = .88
    links.new(image.outputs["Color"],node.inputs[1])
    links.new(node.outputs[0],shader.inputs["Base Color"])
    return surface


def add_label(collection, x, text, y=-4.4):
    curve=bpy.data.curves.new(text,"FONT")
    curve.body, curve.align_x, curve.size = text,"CENTER",.66
    curve.materials.append(bpy.data.materials["M_Pine_Preview_Ink"])
    object_from_mesh(curve.name,curve,collection,(x,y,.017))


def setup_studio(scene,collection,ortho,target=5.0):
    bpy.context.window.scene=scene
    box(collection,"Neutral reference surface",(0,0,-.30),(300,300,.59),
        bpy.data.materials["M_Pine_Preview_Floor"])
    scene.camera=camera(collection,"Pine silhouettes",(0,-60,25),(0,0,target),ortho=ortho)
    scene.render.engine="CYCLES"
    scene.cycles.samples=24
    scene.cycles.use_denoising=True
    scene.render.resolution_x,scene.render.resolution_y = 1680,840
    scene.render.resolution_percentage=100
    scene.view_settings.exposure=.74


def generate(output, renders):
    if output.exists():
        raise FileExistsError(f"Preserving existing source {output}")
    bpy.ops.wm.open_mainfile(filepath=str(ROOT / "Blender/Templates/AssetTemplate.blend"),load_ui=False)
    scenes=list(bpy.data.scenes)
    author=bpy.data.scenes["Neutral"]
    exports=bpy.data.collections["EXPORT_ASSETS"]
    sources=bpy.data.collections["SOURCE_ASSETS"]
    lods=bpy.data.collections["LOD_VARIANTS"]
    for scene in scenes:
        for child in list(scene.collection.children):
            if child.name in ("REFERENCES","CAMERAS","SOURCE_ASSETS","EXPORT_ASSETS","LOD_VARIANTS"):
                scene.collection.children.unlink(child)
    author.collection.children.link(sources)
    author.collection.children.link(lods)
    author.view_layers[0].layer_collection.children[lods.name].exclude=True
    export=bpy.data.scenes.new("Export")
    export.use_fake_user=True
    export.unit_settings.system="METRIC"
    export.collection.children.link(exports)
    materials=[make_material("M_Pine_Bark",BARK_REL,"#A78264")]
    paint_needles(ROOT/NEEDLE_REL)
    materials.append(make_material("M_Pine_Needles",NEEDLE_REL,SETTINGS["needleColor"]))
    material("M_Pine_Preview_Floor","#C2B4A4")
    material("M_Pine_Preview_Ink","#3D3731")
    studio=bpy.data.collections.new("Pine catalog stage")
    linked=bpy.data.collections.new("Pine linked preview")
    for scene in scenes:
        scene.collection.children.link(studio)
        scene.collection.children.link(linked)
    author.view_layers[0].layer_collection.children[linked.name].exclude=True
    setup_studio(author,studio,47,5.1)
    for scene in scenes:
        if scene != author:
            scene.camera=author.camera
            scene.render.resolution_x=1680
            scene.render.resolution_y=840
            scene.render.resolution_percentage=100
            scene.cycles.samples=24
            scene.view_settings.exposure=.81
    cached={}
    for index, (pine,x,spec) in enumerate(zip(PINES,(-17,-7.5,1.2,8.7,16.8),SETTINGS["trees"]),1):
        group=bpy.data.collections.new(spec["id"])
        exports.children.link(group)
        add_label(studio,x,f'{index:02d}  {spec["label"]}')
        for level, meshes in enumerate(pine_meshes(pine,index,materials)):
            if level==0:
                cached[spec["id"]]=meshes
            for mesh in meshes.values():
                object_from_mesh(mesh.name,mesh,group)
                object_from_mesh(f"Source_{mesh.name}",mesh,sources if level==0 else lods,(x,0,0))
                if level==0:
                    object_from_mesh(f"Preview_{mesh.name}",mesh,linked,(x,0,0)).hide_select=True
    variants=bpy.data.scenes.new("Color Studies")
    variants.use_fake_user=True
    variants.world=author.world
    variants.collection.children.link(author.collection.children["LIGHTING_Neutral"])
    color_stage=bpy.data.collections.new("Pine colorways")
    variants.collection.children.link(color_stage)
    setup_studio(variants,color_stage,31,4.6)
    for x,spec in zip((-7.5,7.5),SETTINGS["variants"]):
        tint=make_material("M_"+spec["id"],NEEDLE_REL,spec["needleColor"])
        for part,mesh in cached[spec["baseId"]].items():
            obj=object_from_mesh(f'{spec["id"]}_{part}',mesh,color_stage,(x,0,0))
            if part=="Needles":
                obj.material_slots[0].link="OBJECT"
                obj.material_slots[0].material=tint
        add_label(color_stage,x,spec["label"])
    notes=bpy.data.texts.new("Pine conifers • editing")
    notes.write("Neutral contains editable arranged source trees. Enable LOD_VARIANTS for lower levels.\n"
                "GoldenHour and Color Studies reuse source mesh data. Export contains five origin-aligned collections.\n"
                "Isolate an export collection to inspect one tree. Textures are linked relative to this file.\n")
    bpy.context.window.scene=author
    from convert_tree_canopies import convert
    convert("pine", relative_paths=False)
    bpy.context.preferences.filepaths.save_version=0
    output.parent.mkdir(parents=True,exist_ok=True)
    for image in (item for item in bpy.data.images if item.source=="FILE" and item.filepath):
        image.filepath=bpy.path.relpath(image.filepath,start=str(output.parent))
    bpy.ops.wm.save_as_mainfile(filepath=str(output),relative_remap=False)
    if renders:
        renders.mkdir(parents=True,exist_ok=True)
        for scene in (author,bpy.data.scenes["GoldenHour"],variants):
            bpy.context.window.scene=scene
            scene.render.filepath=str(renders/f'Pine_Blender_{scene.name.replace(" ","_")}.png')
            bpy.ops.render.render(write_still=True)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path,default=ASSET_PATH)
    parser.add_argument("--render-directory",type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    generate(args.output.resolve(),args.render_directory.resolve() if args.render_directory else None)
