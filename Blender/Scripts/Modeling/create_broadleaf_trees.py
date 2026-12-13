"""Author the six Step 1.1 broadleaf trees from hand-placed crown and branch guides."""
import argparse
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core")]
from broadleaf_textures import TEXTURES, paint
from project_config import ROOT, config, linear_color
from create_templates import box, camera, material

ASSET_PATH = ROOT / "Blender/Assets/Vegetation/Trees/BroadleafTrees.blend"
TEXTURE_PATH = ROOT / "Blender/Textures/Vegetation/Broadleaf"
PREFIX = "Tree_Broadleaf_"
SETTINGS = config("broadleaf")
MATERIAL_NAMES = ("M_Broadleaf_Bark", "M_Broadleaf_Crown", "M_Broadleaf_Spray")
WOOD, CROWN, SPRAY = range(3)
Z = Vector((0, 0, 1))


@dataclass(frozen=True)
class Tree:
    title: str
    height: float
    trunk_radius: float
    starter: float
    bend: tuple
    groups: tuple


# Crown centers and radii expressed as (x,y,z, rx,ry,rz) in units of tree height.
# Rows follow the frame of each tree, from its side branches to the top leaders.
TREES = (
    Tree("Spreading", 10.6, .275, .27, (.018, -.006), (
        (-.36,-.06,.64,.13,.135,.125), (-.25,.15,.70,.143,.122,.138),
        (-.29,-.15,.75,.134,.104,.118), (-.13,-.20,.76,.125,.121,.13),
        (-.12,.04,.865,.147,.132,.135), (.055,.115,.87,.13,.121,.124),
        (.095,-.09,.81,.157,.132,.127), (.21,.14,.69,.141,.13,.113),
        (.30,.04,.73,.146,.137,.135), (.363,-.105,.655,.126,.105,.102),
        (.21,-.185,.638,.136,.115,.121), (-.203,.032,.583,.105,.111,.104),
        (.042,.243,.72,.137,.103,.111))),
    Tree("Rounded", 8.4, .255, .29, (-.018, .013), (
        (-.29,-.10,.62,.123,.12,.117), (-.275,.11,.725,.139,.122,.131),
        (-.20,-.175,.762,.137,.125,.135), (-.153,.077,.839,.147,.137,.14),
        (-.025,.14,.88,.148,.123,.12), (.094,-.09,.862,.159,.147,.144),
        (.236,.07,.775,.137,.128,.135), (.31,-.06,.689,.127,.138,.118),
        (.177,-.177,.633,.137,.118,.122), (.174,.179,.656,.156,.132,.116),
        (-.050,-.231,.649,.143,.103,.12), (-.13,.211,.653,.133,.105,.127),
        (.015,-.048,.734,.151,.136,.122))),
    Tree("Narrow", 9.5, .190, .35, (.025, .010), (
        (-.143,-.052,.57,.102,.104,.129), (-.103,.10,.675,.106,.098,.135),
        (.120,.073,.609,.109,.101,.144), (.073,-.121,.685,.110,.091,.116),
        (-.075,-.096,.808,.108,.108,.129), (.079,.064,.847,.11,.104,.138),
        (-.017,.019,.91,.103,.102,.103), (.152,-.016,.768,.090,.093,.128),
        (-.027,.139,.79,.083,.08,.13), (.006,-.043,.511,.102,.092,.108))),
    Tree("Asymmetric", 6.9, .188, .27, (.117, .016), (
        (-.304,-.048,.665,.121,.114,.109), (-.222,.122,.735,.116,.136,.103),
        (-.21,-.10,.80,.104,.107,.115), (-.003,.06,.753,.129,.119,.112),
        (.19,.14,.83,.133,.119,.115), (.27,.018,.878,.152,.128,.125),
        (.378,-.068,.742,.139,.124,.119), (.234,-.188,.663,.134,.115,.097),
        (.066,-.132,.821,.113,.116,.115), (.194,.205,.689,.125,.105,.108))),
    Tree("Young", 4.8, .111, .33, (.047, -.012), (
        (-.22,-.06,.689,.111,.123,.139), (-.105,.127,.777,.135,.109,.127),
        (.029,-.054,.875,.147,.117,.128), (.138,.108,.748,.135,.11,.123),
        (.221,-.072,.671,.121,.113,.112), (-.037,-.147,.696,.122,.092,.108),
        (.007,.042,.67,.119,.109,.113))),
    Tree("Sparse", 4.05, .090, .25, (-.026, .019), (
        (-.31,-.041,.638,.091,.092,.096), (-.193,.10,.772,.097,.095,.114),
        (-.09,-.068,.899,.108,.093,.106), (.09,.08,.792,.117,.1,.109),
        (.305,-.08,.681,.116,.091,.091), (.182,-.167,.572,.094,.084,.094),
        (.11,.188,.668,.103,.089,.094))),
)


class Geometry:
    def __init__(self):
        self.vertices, self.faces, self.uvs, self.slots = [], [], [], []

    def vertex(self, point):
        self.vertices.append(Vector(point))
        return len(self.vertices) - 1

    def face(self, ids, uvs, slot):
        self.faces.append(tuple(ids))
        self.uvs.append(tuple(uvs))
        self.slots.append(slot)

    def mesh(self, name, scale_z, materials):
        mesh = bpy.data.meshes.new(name)
        coordinates = [(vertex.x, vertex.y, vertex.z * scale_z) for vertex in self.vertices]
        mesh.from_pydata(coordinates, [], self.faces)
        mesh.update()
        if mesh.validate():
            raise RuntimeError(f"{name}: Blender found invalid topology")
        for slot in sorted(set(self.slots)):
            mesh.materials.append(materials[slot])
        local_slots = {slot: index for index, slot in enumerate(sorted(set(self.slots)))}
        uv = mesh.uv_layers.new(name="UVMap")
        for poly, slot, coords in zip(mesh.polygons, self.slots, self.uvs):
            poly.use_smooth = True
            poly.material_index = local_slots[slot]
            for loop, coord in zip(poly.loop_indices, coords):
                uv.uv[loop].vector = coord
        return mesh


def tube(geometry, path, radii, sides, seed, flare=False):
    """Tapered rings share edges along each limb, with extra fluting at the root."""
    rings = []
    distance = 0
    lengths = [0]
    for index, (center, radius) in enumerate(zip(path, radii)):
        axis = (path[min(index + 1, len(path)-1)] - path[max(index-1, 0)]).normalized()
        side = axis.cross(Vector((0, 1, 0))).normalized()
        up = axis.cross(side).normalized()
        phase = seed * .11 + index * .12
        ring = []
        if index:
            distance += (center - path[index - 1]).length / 1.8
            lengths.append(distance)
        for step in range(sides):
            angle = math.tau * step / sides
            shape = 1 + .095 * math.sin(3 * angle + phase) + .045 * math.cos(5 * angle - phase)
            if flare and index < 2:
                shape += (.48 if index == 0 else .20) * max(0, math.cos(5 * angle + phase))
            point = center + (math.cos(angle) * side + math.sin(angle) * up) * radius * shape
            if flare and index == 0:
                point.z = 0
            ring.append(geometry.vertex(point))
        rings.append(ring)
    for index, (bottom, top) in enumerate(zip(rings, rings[1:])):
        for step in range(sides):
            nxt = (step + 1) % sides
            u0, u1 = step / sides, (step + 1) / sides
            geometry.face((bottom[step], bottom[nxt], top[nxt], top[step]),
                          ((u0,lengths[index]), (u1,lengths[index]),
                           (u1,lengths[index+1]), (u0,lengths[index+1])), WOOD)
    for ring in (list(reversed(rings[0])), rings[-1]):
        coordinates = [(0.5 + .12 * math.cos(math.tau * step / sides),
                        0.5 + .12 * math.sin(math.tau * step / sides)) for step in range(sides)]
        geometry.face(ring, coordinates, WOOD)


def trunk_position(tree, fraction):
    x, y = tree.bend
    wobble = math.sin(fraction * 5.2) * fraction
    return Vector((tree.height * (x * fraction**1.55 + wobble * .033),
                   tree.height * (y * fraction + wobble * .025), tree.height * fraction))


def build_wood(tree, centers, tree_number, lod):
    geometry = Geometry()
    large = tree_number < 5
    ring_levels = ((0,.026,.087,.19,.33,.49,.66,.82), (0,.042,.18,.37,.58,.80), (0,.10,.34,.60,.79))[lod]
    scale_radii = ((1.68,1.20,1,.95,.76,.58,.38,.101), (1.64,1.12,.94,.72,.43,.10),
                   (1.55,1,.75,.42,.12))[lod]
    trunk_sides = (9 if large else 7, 7 if large else 6, 5)[lod]
    if not large and lod == 0:
        ring_levels = ring_levels[:2] + ring_levels[3:]
        scale_radii = scale_radii[:2] + scale_radii[3:]
    tube(geometry, [trunk_position(tree, z) for z in ring_levels],
         [tree.trunk_radius * radius for radius in scale_radii], trunk_sides, tree_number, True)

    # Branch toward exposed crown centers. One separate leader stays behind the forks.
    directions = sorted(range(len(centers)), key=lambda index: math.atan2(centers[index].y, centers[index].x))
    branch_count = (5 if large else 4) - (1 if lod == 2 else 0)
    scaffold = []
    for branch in range(branch_count):
        subset = directions[branch * len(directions) // branch_count:(branch+1) * len(directions) // branch_count]
        anchor = max(subset, key=lambda index: centers[index].xy.length)
        tip = centers[anchor].copy()
        center = sum((centers[index] for index in subset), Vector((0,0,0))) / len(subset)
        if len(subset) > 1:
            tip = tip.lerp(center, .19)
        height = tree.starter + .035 * branch + (.055 if tip.y > 0 else 0)
        start = trunk_position(tree, height)
        fork = Vector((tip.x * .54 + start.x * .46, tip.y * .54 + start.y * .46,
                       start.z + (tip.z - start.z) * .64))
        knuckle = start.lerp(fork, .52)
        knuckle.z = start.z + (fork.z - start.z) * .41
        end = tip.copy()
        end.z -= tree.height * .022
        radius = tree.trunk_radius * (.60 - .043 * branch)
        path = [start, knuckle, fork, end] if lod == 0 else [start, fork, end]
        radii = [radius, radius*.79, radius*.46, radius*.11] if lod == 0 else [radius, radius*.52, radius*.13]
        tube(geometry, path, radii, (6 if large else 5,5,4)[lod], token(tree_number, branch))
        scaffold.append((anchor, fork, radius))
    for index, center in enumerate(centers):
        if any(index == anchor for anchor, _, _ in scaffold) or (lod > 0 and index % (lod + 1)):
            continue
        anchor, joint, radius = min(scaffold, key=lambda item: (centers[item[0]] - center).length)
        target = center.copy()
        target.z -= tree.height * .041
        elbow = joint.lerp(target, .57)
        elbow.z -= tree.height * .027
        tube(geometry, [joint, elbow, target], [radius*.40, radius*.23, radius*.067],
             5 if large and lod == 0 else 4, token(tree_number, index))
    return geometry


def token(tree, index):
    return tree * 83 + index * 17


def hull_seed(lod, large):
    if lod == 0 and large:
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
        bm.verts.index_update()
        vertices = [vert.co.copy() for vert in bm.verts]
        faces = [tuple(vert.index for vert in face.verts) for face in bm.faces]
        bm.free()
        return vertices, faces
    sides, rings = ((7, 4), (6, 3), (5, 2))[lod]
    vertices = [Z.copy()]
    for ring in range(1, rings + 1):
        pitch = math.pi * ring / (rings + 1)
        for step in range(sides):
            azimuth = math.tau * (step + (ring % 2) * .27) / sides
            vertices.append(Vector((math.cos(azimuth)*math.sin(pitch), math.sin(azimuth)*math.sin(pitch),
                                    math.cos(pitch))))
    vertices.append(-Z)
    faces = []
    for step in range(sides):
        nxt = (step + 1) % sides
        faces.append((0, 1+step, 1+nxt))
        for ring in range(rings - 1):
            upper, lower = 1+ring*sides, 1+(ring+1)*sides
            faces.extend(((upper+step, lower+step, upper+nxt), (upper+nxt, lower+step, lower+nxt)))
        last = 1+(rings-1)*sides
        faces.append((len(vertices)-1, last+nxt, last+step))
    return vertices, faces


def irregular_radius(unit, phase):
    a = unit.x * 5.2 + unit.y * 2.3 + phase
    b = unit.y * 5.4 - unit.z * 2.6 - phase * .7
    c = unit.z * 5.1 + unit.x * 3.4 + phase
    return 1 + .125 * math.sin(a) + .082 * math.cos(b) + .057 * math.sin(c)


def atlas_uv(index, u, v, invert_y=True):
    row = index // 2
    return ((index % 2) * .5 + .024 + u * .452,
            (1-row if invert_y else row) * .5 + .024 + v * .452)


def crown_surface(geometry, center, radii, lod, large, phase, tile):
    vertices, polygons = hull_seed(lod, large)
    ids = []
    for direction in vertices:
        r = irregular_radius(direction, phase)
        ids.append(geometry.vertex(center + Vector(tuple(axis * length * r for axis, length in zip(direction, radii)))))
    for corners in polygons:
        # Tangent projection per face keeps all islands away from atlas seams.
        units = [vertices[index] for index in corners]
        normal = sum(units, Vector((0,0,0))).normalized()
        tangent = normal.cross(Z if abs(normal.z) < .94 else Vector((0,1,0))).normalized()
        bitangent = normal.cross(tangent)
        u_center = .49 + .18 * math.sin(phase + normal.x * 5)
        v_center = .49 + .18 * math.cos(phase + normal.y * 5)
        coords = [atlas_uv(tile, u_center + unit.dot(tangent)*.39, v_center + unit.dot(bitangent)*.39)
                  for unit in units]
        geometry.face([ids[index] for index in corners], coords, CROWN)


def spray_cards(geometry, center, radii, phase, tile, count, rng, small):
    for index in range(count):
        angle = math.tau * (index * .61803399 % 1) + phase
        z = -.64 + 1.59 * (index + .5) / count
        unit = Vector((math.cos(angle) * math.sqrt(1-z*z), math.sin(angle)*math.sqrt(1-z*z), z))
        fixed_z = z * .73 + .28
        normal = Vector((unit.x, unit.y, fixed_z)).normalized()
        right = normal.cross(Z).normalized()
        up = right.cross(normal).normalized()
        swing = rng.uniform(-.46,.46)
        right, up = (right * math.cos(swing) + up * math.sin(swing),
                     up * math.cos(swing) - right * math.sin(swing))
        r = irregular_radius(unit, phase) * rng.uniform(.88,.99)
        place = center + Vector(tuple(axis * length * r for axis, length in zip(unit, radii)))
        span = (radii.x + radii.y + radii.z) / 3 * rng.uniform(.82,1.26) * (.93 if small else 1.1)
        points = [place + right*x*span*.60 + up*y*span*.61 + normal*span*(.10 if x==0 else 0)
                  for y in (-1,1) for x in (-1,0,1)]
        ids = [geometry.vertex(point) for point in points]
        coords = [atlas_uv(tile, u, v) for v in (0,1) for u in (0,.5,1)]
        for face in ((0,3,4,1), (1,4,5,2)):
            geometry.face([ids[index] for index in face], [coords[index] for index in face], SPRAY)


def build_tree(tree, number, materials):
    centers = [Vector(group[:3]) * tree.height for group in tree.groups]
    lod_meshes = []
    max_z = None
    for lod in range(3):
        bark = build_wood(tree, centers, number, lod)
        canopy, sprays = Geometry(), Geometry()
        for index, (center, group) in enumerate(zip(centers, tree.groups)):
            radii = Vector(group[3:]) * tree.height
            seed = token(number, index)
            rng = random.Random(seed)
            phase = seed * .49
            tile = (3 if center.z > tree.height*.83 and index % 2 == 0
                    else 1 if center.z < tree.height*.70 and index % 2 == 0 else (0 if index % 2 else 2))
            crown_surface(canopy, center, radii * (.92 if lod < 2 else .98), lod, number < 5, phase, tile)
            count = ((14 if number < 5 else 7), (3 if number < 5 else 2), 0)[lod]
            if count:
                spray_cards(sprays, center, radii, phase, tile, count, rng, number >= 5)
        if max_z is None:
            max_z = max(vertex.z for face_set in (bark, canopy, sprays) for vertex in face_set.vertices)
        meshes = {}
        for part, geo in (("Bark", bark), ("Crown", canopy), ("Spray", sprays)):
            if geo.faces:
                name = f"{PREFIX}{number:02d}_{part}_LOD{lod}"
                meshes[part] = geo.mesh(name, tree.height / max_z, materials)
        lod_meshes.append(meshes)
    return lod_meshes


def create_materials():
    paint(TEXTURE_PATH)
    materials = []
    for slot, tex, color in zip(MATERIAL_NAMES, TEXTURES, tuple(SETTINGS["baseColors"][part] for part in ("bark", "crown", "spray"))):
        mat = material(slot, color)
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        image = nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(str(TEXTURE_PATH / f"{tex}.png"), check_existing=True)
        base = nodes.get("Principled BSDF")
        base.inputs["Roughness"].default_value = .87 if slot == MATERIAL_NAMES[0] else .95
        tint = nodes.new("ShaderNodeMixRGB")
        tint.name = "Foliage tint"
        tint.blend_type = "MULTIPLY"
        tint.inputs[0].default_value = 1
        tint.inputs[2].default_value = (*linear_color(color), 1)
        links.new(image.outputs["Color"], tint.inputs[1])
        links.new(tint.outputs[0], base.inputs["Base Color"])
        if slot == MATERIAL_NAMES[SPRAY]:
            clipping = nodes.new("ShaderNodeMath")
            clipping.operation = "GREATER_THAN"
            clipping.inputs[1].default_value = .42
            links.new(image.outputs["Alpha"], clipping.inputs[0])
            links.new(clipping.outputs[0], base.inputs["Alpha"])
        materials.append(mat)
    return materials


def object_from_mesh(name, mesh, collection, origin=(0,0,0)):
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    obj.location = origin
    return obj


def create_catalog(scenes):
    shared = bpy.data.collections.new("Broadleaf Catalog")
    for scene in scenes:
        scene.collection.children.link(shared)
        for child in list(scene.collection.children):
            if child.name in {"REFERENCES","CAMERAS","SOURCE_ASSETS","EXPORT_ASSETS","LOD_VARIANTS"}:
                scene.collection.children.unlink(child)
    floor = material("M_Broadleaf_Catalog_Limestone", "#C4B5A1")
    label = material("M_Broadleaf_Catalog_Ink", "#423C33")
    box(shared, "Catalog limestone surface", (0,0,-.37), (300,300,.66), floor)
    preview = camera(shared, "Broadleaf silhouette study", (0,-60,26), (0,0,4.45), ortho=57)
    coords = [-21,-11,-2.4,5.3,12.7,19.1]
    for index, (x, tree) in enumerate(zip(coords, TREES), start=1):
        curve = bpy.data.curves.new(f"Broadleaf label {index:02d}", "FONT")
        curve.body = f"{index:02d}   {tree.title}"
        curve.align_x = "CENTER"
        curve.size = .66
        curve.materials.append(label)
        obj = object_from_mesh(curve.name, curve, shared, (x,-4.65,.04))
        obj.rotation_euler.z = 0
        for tick in range(-2, 3):
            box(shared, f"Tree {index:02d} ruler tick {tick+2}", (x+tick*.55,-4.04,.005),
                (.024,.19 if not tick else .1,.006), label)
    for scene in scenes:
        scene.camera = preview
        scene.render.resolution_x = 1800
        scene.render.resolution_y = 750
        scene.render.resolution_percentage = 100
        scene.cycles.samples = 36
        scene.view_settings.exposure = .77 if scene.name == "GoldenHour" else .64
    return shared, coords


def create_color_studies(authoring):
    scene = bpy.data.scenes.new("Color Studies")
    scene.use_fake_user = True
    scene.world = authoring.world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.view_settings.exposure = .64
    scene.unit_settings.system = "METRIC"
    scene.render.resolution_x, scene.render.resolution_y = 1550, 790
    scene.render.resolution_percentage = 100
    stage = bpy.data.collections.new("Broadleaf color variants")
    scene.collection.children.link(stage)
    scene.collection.children.link(authoring.collection.children["LIGHTING_Neutral"])
    scene.camera = camera(stage, "Color studies camera", (0,-48,17), (0,0,4.4), ortho=45)
    return scene


def add_color_studies(scene, models, materials):
    stage = scene.collection.children["Broadleaf color variants"]
    bpy.context.window.scene = scene
    floor = bpy.data.materials["M_Broadleaf_Catalog_Limestone"]
    ink = bpy.data.materials["M_Broadleaf_Catalog_Ink"]
    box(stage, "Color study limestone surface", (0,0,-.37), (300,300,.66), floor)
    for x, variant in zip((-14.5,-3.4,7.8,16), SETTINGS["variants"]):
        for part, mesh in models[variant["baseId"]].items():
            obj = object_from_mesh(f'{variant["id"]}_{part}', mesh, stage, (x,0,0))
            if part == "Bark":
                continue
            original = materials[CROWN if part == "Crown" else SPRAY]
            slot = variant[part.lower()]
            name = f"{original.name}_{slot[1:]}"
            tint = bpy.data.materials.get(name)
            if tint is None:
                tint = original.copy()
                tint.name = name
                color = (*linear_color(slot), 1)
                tint.diffuse_color = color
                tint.node_tree.nodes.get("Foliage tint").inputs[2].default_value = color
            obj.material_slots[0].link = "OBJECT"
            obj.material_slots[0].material = tint
        text = bpy.data.curves.new(variant["id"] + " Label", "FONT")
        text.body, text.align_x, text.size = variant["label"], "CENTER", .69
        text.materials.append(ink)
        object_from_mesh(text.name, text, stage, (x,-4.35,.04))


def generate(output, render_directory):
    if output.exists():
        raise FileExistsError(f"Refusing to replace an existing source file: {output}")
    bpy.ops.wm.open_mainfile(filepath=str(ROOT / "Blender/Templates/AssetTemplate.blend"), load_ui=False)
    scenes = list(bpy.data.scenes)
    source = bpy.data.collections["SOURCE_ASSETS"]
    exports = bpy.data.collections["EXPORT_ASSETS"]
    lods = bpy.data.collections["LOD_VARIANTS"]
    catalog, coords = create_catalog(scenes)
    # Source geometry is linked into the clean editor/export scenes and the preview.
    authoring = bpy.data.scenes["Neutral"]
    authoring.collection.children.link(source)
    authoring.collection.children.link(lods)
    authoring.view_layers[0].layer_collection.children[lods.name].exclude = True
    export_scene = bpy.data.scenes.new("Export")
    export_scene.use_fake_user = True
    export_scene.unit_settings.system = "METRIC"
    export_scene.collection.children.link(exports)
    materials = create_materials()
    color_studies = create_color_studies(authoring)
    palette_models = {}
    for index, (tree, x) in enumerate(zip(TREES, coords), start=1):
        asset_id = f"{PREFIX}{index:02d}"
        collection = bpy.data.collections.new(asset_id)
        exports.children.link(collection)
        origin = (x,0,0)
        levels = build_tree(tree, index, materials)
        palette_models[asset_id] = levels[0]
        for lod, meshes in enumerate(levels):
            for part, mesh in meshes.items():
                export = object_from_mesh(mesh.name, mesh, collection)
                export["authoring_height_m"] = tree.height
                source_obj = object_from_mesh(f"Source_{mesh.name}", mesh, source if lod == 0 else lods, origin)
                source_obj["asset_id"] = asset_id
                if lod == 0:
                    linked = object_from_mesh(f"Preview_{mesh.name}", mesh, catalog, origin)
                    linked.hide_select = True
    add_color_studies(color_studies, palette_models, materials)
    # Neutral editor shows the editable source objects. Other lighting scenes use the linked previews.
    author_layer = authoring.view_layers[0]
    # Separate stage geometry from linked previews so the editor render cannot double up geometry.
    preview_collection = bpy.data.collections.new("Linked preview trees")
    catalog.children.link(preview_collection)
    for obj in list(catalog.objects):
        if obj.name.startswith("Preview_"):
            catalog.objects.unlink(obj)
            preview_collection.objects.link(obj)
    author_layer.update()
    author_layer.layer_collection.children[catalog.name].children[preview_collection.name].exclude = True
    notes = bpy.data.texts.new("Broadleaf Trees • authoring notes")
    notes.write("Step 1.1 Broadleaf trees. Neutral displays six editable source trees.\n"
                "Switch to GoldenHour for linked presentation, or enable LOD_VARIANTS in Neutral and hide SOURCE_ASSETS.\n"
                "In Export, all six children share their trunk origins. Isolate a child collection for inspection.\n"
                "Mesh data is shared between source, preview and export objects. Keep export transforms at identity.\n"
                "Textures in Blender/Textures/Vegetation/Broadleaf are stored with relative links.\n")
    bpy.context.window.scene = authoring
    from convert_tree_canopies import convert
    convert("broadleaf", relative_paths=False)
    bpy.context.preferences.filepaths.save_version = 0
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(output), relative_remap=False)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=str(output))
    if render_directory:
        render_directory.mkdir(parents=True, exist_ok=True)
        for name in ("Neutral", "GoldenHour", "Color Studies"):
            bpy.context.window.scene = bpy.data.scenes[name]
            scene = bpy.context.scene
            filename = name.replace(" ", "_")
            scene.render.filepath = str(render_directory / f"Broadleaf_Blender_{filename}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ASSET_PATH)
    parser.add_argument("--render-directory", type=Path)
    options = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    generate(options.output.resolve(), options.render_directory.resolve() if options.render_directory else None)
