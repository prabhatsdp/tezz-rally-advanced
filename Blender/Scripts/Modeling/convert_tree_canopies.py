"""Convert the authored Step 1 tree canopies to editable alpha-cutout cards.

The authored crown islands serve as layout guides. Only foliage meshes are
remapped, so bark geometry, asset pivots, variants and scene edits are retained.
"""
import argparse
import math
import random
import re
import sys
from collections import defaultdict
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core")]
from create_broadleaf_trees import Geometry, atlas_uv
from project_config import ROOT
from tree_card_atlas import paint_needle_cards

NEEDLE_ATLAS = "Blender/Textures/Vegetation/Pine/T_Pine_NeedleCards.png"
LEAF_ATLAS = "Blender/Textures/Vegetation/Broadleaf/T_Broadleaf_Spray.png"
Z = Vector((0, 0, 1))
GOLDEN_TURN = math.pi * (3 - math.sqrt(5))


def bounds(points):
    return (
        Vector(tuple(min(point[axis] for point in points) for axis in range(3))),
        Vector(tuple(max(point[axis] for point in points) for axis in range(3))),
    )


def islands(mesh):
    """Read the authored closed crown islands without using vertex order as a layout assumption."""
    neighbors = defaultdict(set)
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    marked = set()
    result = []
    for seed in range(len(mesh.vertices)):
        if seed in marked:
            continue
        marked.add(seed)
        queue = [seed]
        points = []
        while queue:
            index = queue.pop()
            points.append(mesh.vertices[index].co.copy())
            for neighbor in sorted(neighbors[index]):
                if neighbor not in marked:
                    marked.add(neighbor)
                    queue.append(neighbor)
        low, high = bounds(points)
        result.append(((low + high) / 2, (high - low) / 2))
    return result


def card(geo, root, tip, side, widths, tile, folded):
    """Add an open plane or two connected quads with a shallow bend."""
    shape = [(root, widths[0], .0)]
    if folded:
        normal = side.cross(tip - root).normalized()
        center = root.lerp(tip, .53) + normal * (tip - root).length * .076
        shape.append((center, widths[1], .53))
    shape.append((tip, widths[2], 1.0))
    rows = []
    for center, width, v in shape:
        rows.append((geo.vertex(center - side * width / 2),
                     geo.vertex(center + side * width / 2), v))
    for lower, upper in zip(rows, rows[1:]):
        geo.face((lower[0], lower[1], upper[1], upper[0]),
                 tuple(atlas_uv(tile, u, v) for u, v in ((0, lower[2]), (1, lower[2]),
                                                        (1, upper[2]), (0, upper[2]))), 0)


def broadleaf_cards(groups, index, level, has_spray):
    wood_size = index < 5
    counts = (24 if wood_size else 20, 12 if wood_size else 10, 5)[level]
    interior, sprays = Geometry(), Geometry()
    for island, (center, radii) in enumerate(groups):
        rng = random.Random(index * 3241 + island * 721)
        phase = rng.uniform(0, math.tau)
        radius = sum(radii) / 3
        for position in range(counts):
            bearing = phase + position * GOLDEN_TURN
            z = -.89 + 1.78 * (position + .5) / counts
            equator = math.sqrt(1 - z*z)
            normal = Vector((math.cos(bearing) * equator, math.sin(bearing) * equator, z))
            side = Z.cross(normal).normalized()
            side = Quaternion(normal, rng.uniform(-1.1, 1.1)) @ side
            along = normal.cross(side).normalized()
            edge = position % 3 != 0
            offset = (.64 if edge else .30) * rng.uniform(.84, 1.18)
            spot = center + Vector(tuple(a*b*offset for a, b in zip(normal, radii)))
            width = radius * rng.uniform(1.26, 1.68) * (1.10 if level == 2 else 1)
            height = width * rng.uniform(.87, 1.12)
            target = sprays if has_spray and edge and position % 2 else interior
            card(target, spot - along * height / 2, spot + along * height / 2, side,
                 (width*.91, width, width*.92), (position + island) % 4, level == 0)
    return {"Crown": interior, "Spray": sprays} if has_spray else {"Crown": interior}


def pine_cards(tiers, index, level):
    geometry = Geometry()
    for tier, (center, radii) in enumerate(sorted(tiers, key=lambda item: item[0].z)):
        rng = random.Random(773 * index + tier * 1771)
        phase = rng.uniform(0, math.tau)
        radius = (radii.x + radii.y) / 2
        height = radii.z * 2
        lower = center.z - radii.z
        outer, fill = ((20, 7), (12, 5), (7, 3))[level]
        for branch in range(outer):
            angle = phase + math.tau * branch / outer + rng.uniform(-.085, .085)
            radial = Vector((math.cos(angle), math.sin(angle), 0))
            side = Z.cross(radial).normalized()
            root = center + radial * radius * rng.uniform(.02, .16)
            root.z = lower + height * rng.uniform(.62, .78)
            tip = center + Vector((radial.x * radii.x, radial.y * radii.y, 0)) * rng.uniform(.93, 1.14)
            tip.z = lower + height * rng.uniform(.08, .25)
            side = Quaternion((tip - root).normalized(), rng.uniform(-.63, .63)) @ side
            width = radius * rng.uniform(.64, .94)
            card(geometry, root, tip, side, (width*.78, width, width*.78),
                 (branch + tier) % 4, level == 0)
        for branch in range(fill):
            angle = phase + branch * GOLDEN_TURN
            radial = Vector((math.cos(angle), math.sin(angle), 0))
            side = Z.cross(radial).normalized()
            root = center + radial * radius * .10
            root.z = lower + height * rng.uniform(.13, .30)
            tip = center + radial * radius * rng.uniform(.22, .49)
            tip.z = lower + height * rng.uniform(.77, 1.015)
            width = radius * rng.uniform(.53, .73)
            card(geometry, root, tip, side, (width*.88, width, width*.82),
                 (branch + tier + 2) % 4, level == 0)
    return {"Needles": geometry}


def fit_bounds(parts, original):
    old_min, old_max = bounds(original)
    low, high = bounds([vertex for part in parts.values() for vertex in part.vertices])
    scale = [(old_max[axis] - old_min[axis]) / (high[axis] - low[axis]) for axis in range(3)]
    for geo in parts.values():
        geo.vertices = [Vector(tuple(old_min[axis] + (vertex[axis] - low[axis]) * scale[axis]
                                     for axis in range(3))) for vertex in geo.vertices]


def set_clip_material(material, image):
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    mapping = next(node for node in nodes if node.type == "TEX_IMAGE")
    mapping.image = image
    shader = nodes.get("Principled BSDF")
    clipping = next((node for node in nodes if node.type == "MATH" and node.operation == "GREATER_THAN"), None)
    if clipping is None:
        clipping = nodes.new("ShaderNodeMath")
        clipping.operation = "GREATER_THAN"
    clipping.name = "Foliage alpha cutoff"
    clipping.inputs[1].default_value = .42
    links.new(mapping.outputs["Alpha"], clipping.inputs[0])
    links.new(clipping.outputs[0], shader.inputs["Alpha"])
    shader.inputs["Subsurface Weight"].default_value = 0
    material.use_backface_culling = False


def replace_mesh(obj, geometry, materials):
    old = obj.data
    name = old.name
    users = [item for item in bpy.data.objects if item.type == "MESH" and item.data == old]
    overrides = [(item, item.material_slots[0].material) for item in users if item.material_slots[0].link == "OBJECT"]
    old.name = name + "_OldVolume"
    replacement = geometry.mesh(name, 1.0, [old.materials[0]])
    replacement["tezz_foliage_cards"] = True
    old.user_remap(replacement)
    for user, material in overrides:
        user.material_slots[0].link = "OBJECT"
        user.material_slots[0].material = material
        materials.add(material)
    materials.add(replacement.materials[0])
    bpy.data.meshes.remove(old)


def convert(family, relative_paths=True):
    root = bpy.data.collections["EXPORT_ASSETS"]
    prefix = "Tree_Broadleaf_" if family == "broadleaf" else "Tree_Pine_"
    collections = sorted((child for child in root.children if child.name.startswith(prefix)), key=lambda child: child.name)
    if len(collections) != (6 if family == "broadleaf" else 5):
        raise ValueError(f"Unexpected {family} export collection count.")
    if any(obj.data.get("tezz_foliage_cards") for collection in collections for obj in collection.objects):
        raise ValueError("The source already has foliage cards.")

    materials = set()
    for collection in collections:
        index = int(collection.name[-2:])
        core_part = "Crown" if family == "broadleaf" else "Needles"
        for level in range(3):
            suffix = f"_LOD{level}"
            foliage = {obj.name.removesuffix(suffix).split("_")[-1]: obj for obj in collection.objects
                       if obj.name.endswith(suffix) and "_Bark_" not in obj.name}
            components = islands(foliage[core_part].data)
            # Keep every canopy cluster and tier where it was authored in the prior meshes.
            parts = (broadleaf_cards(components, index, level, "Spray" in foliage) if family == "broadleaf"
                     else pine_cards(components, index, level))
            fit_bounds(parts, [v.co for obj in foliage.values() for v in obj.data.vertices])
            for part, geometry in parts.items():
                replace_mesh(foliage[part], geometry, materials)
        print("TEZZ converted", collection.name, "to foliage cards")

    path = ROOT / (LEAF_ATLAS if family == "broadleaf" else NEEDLE_ATLAS)
    if family == "pine":
        paint_needle_cards(path)
    resolved = path.resolve()
    alpha_atlas = next((image for image in bpy.data.images if image.source == "FILE" and image.filepath and
                        Path(bpy.path.abspath(image.filepath)).resolve() == resolved), None)
    if alpha_atlas is None:
        alpha_atlas = bpy.data.images.load(str(resolved), check_existing=True)
    if relative_paths and bpy.data.filepath:
        start = Path(bpy.data.filepath).resolve().parent
        alpha_atlas.filepath = bpy.path.relpath(str(resolved), start=str(start))
    for material in materials:
        set_clip_material(material, alpha_atlas)

    notes = bpy.data.texts.new("Foliage card revision")
    notes.write("All foliage uses open, double-sided, alpha-cutout cards. Only trunks and branches use closed mesh volume.\n"
                "Crown shapes and tier placement follow the authored guide geometry. The exported meshes share data with the source and color previews.\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("family", choices=("broadleaf", "pine"))
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    convert(args.family)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
