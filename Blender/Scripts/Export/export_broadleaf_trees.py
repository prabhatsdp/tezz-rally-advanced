"""Validate, stage and export each approved broadleaf asset from the family source."""
import json
import math
import shutil
import sys
from collections import Counter, defaultdict
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core"), str(HERE.parent / "Modeling")]
from project_config import ROOT, config
from export_asset import export
TEXTURES = ("T_Broadleaf_Bark", "T_Broadleaf_Spray")

SETTINGS = config("broadleaf")
TEXTURE_PATH = "Blender/Textures/Vegetation/Broadleaf"
UNITY_TEXTURE_PATH = "Assets/TezzRally/Art/Textures/Vegetation/Broadleaf"
SOURCE = ROOT / "Blender/Assets/Vegetation/Trees/BroadleafTrees.blend"


def has_linked_texture(path):
    return any(image.source == "FILE" and image.filepath.startswith("//") and
               Path(bpy.path.abspath(image.filepath)).resolve() == path.resolve()
               for image in bpy.data.images)


def check_outward_winding(mesh):
    directions = Counter()
    neighbors = defaultdict(set)
    for polygon in mesh.polygons:
        vertices = list(polygon.vertices)
        for a, b in zip(vertices, vertices[1:] + vertices[:1]):
            directions[tuple(sorted((a, b)))] += 1 if a < b else -1
            neighbors[a].add(b)
            neighbors[b].add(a)
    assert not any(directions.values()), mesh.name + " has inconsistent edge winding"

    # Check each sealed branch or crown section separately. Their intersections are intentional.
    anchor = {}
    for seed in neighbors:
        if seed in anchor:
            continue
        anchor[seed] = seed
        pending = [seed]
        while pending:
            for neighbor in neighbors[pending.pop()]:
                if neighbor not in anchor:
                    anchor[neighbor] = seed
                    pending.append(neighbor)

    mesh.calc_loop_triangles()
    terms = defaultdict(list)
    for triangle in mesh.loop_triangles:
        key = anchor[triangle.vertices[0]]
        origin = mesh.vertices[key].co
        a, b, c = [mesh.vertices[index].co - origin for index in triangle.vertices]
        terms[key].append(a.dot(b.cross(c)))
    assert all(math.fsum(values) > 0 for values in terms.values()), mesh.name + " has inward shells"


def check_open_cards(mesh):
    """A card is one quad or two edge-connected quads. Every card has an open boundary."""
    edge_faces = defaultdict(list)
    for polygon in mesh.polygons:
        assert len(polygon.vertices) == 4, mesh.name + " has a non-quad card face"
        for edge in polygon.edge_keys:
            edge_faces[edge].append(polygon.index)
    shared = Counter()
    for owners in edge_faces.values():
        assert len(owners) <= 2, mesh.name + " has a nonmanifold card edge"
        if len(owners) == 2:
            shared.update(owners)
    assert all(count == 1 for count in shared.values()), mesh.name + " has joined cards or enclosed foliage"

def validate(collection, budget=None):
    levels = Counter()
    for obj in collection.objects:
        mesh = obj.data
        level = int(obj.name[-1])
        assert obj.location.length < 1e-7 and obj.rotation_euler.to_quaternion().angle < 1e-7
        assert all(abs(value - 1) < 1e-7 for value in obj.scale)
        assert mesh.uv_layers.active and all(math.isfinite(component) for uv in mesh.uv_layers.active.uv
                                              for component in uv.vector)
        assert all(math.isfinite(component) for vertex in mesh.vertices for component in vertex.co)
        keys = {tuple(round(component, 7) for component in vertex.co) for vertex in mesh.vertices}
        assert len(keys) == len(mesh.vertices), obj.name + " has coincident vertices"
        faces = {tuple(sorted(polygon.vertices)) for polygon in mesh.polygons}
        assert len(faces) == len(mesh.polygons), obj.name + " has duplicate faces"
        edge_use = Counter(key for polygon in mesh.polygons for key in polygon.edge_keys)
        assert all(polygon.area > 1e-8 and abs(polygon.normal.length - 1) < .0001
                   for polygon in mesh.polygons), obj.name + " has invalid faces"
        if "_Bark_" in obj.name:
            assert set(edge_use.values()) == {2}, obj.name + " has open bark geometry"
            check_outward_winding(mesh)
        else:
            check_open_cards(mesh)
        mesh.calc_loop_triangles()
        levels[level] += len(mesh.loop_triangles)
    assert len(levels) == 3 and levels[0] > levels[1] > levels[2]
    minimum, maximum = budget or ((800, 2500) if int(collection.name[-2:]) < 5 else (300, 900))
    assert minimum <= levels[0] <= maximum, f"{collection.name} LOD0: {levels[0]} vs {minimum}..{maximum}"
    for profile, ratio in ((1, .66), (2, .40)):
        assert levels[profile] / levels[0] <= ratio, f"{collection.name} LOD{profile} is too dense"
    return [levels[level] for level in range(3)]


def main():
    if Path(bpy.data.filepath).resolve() != SOURCE:
        raise RuntimeError("Open the saved BroadleafTrees.blend family file for export.")
    for texture in TEXTURES:
        filename = texture + ".png"
        source = ROOT / TEXTURE_PATH / filename
        if not source.is_file() or not has_linked_texture(source):
            raise FileNotFoundError(f"Missing relative Blender texture {filename}")
        target = ROOT / "TezzRally" / UNITY_TEXTURE_PATH / filename
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.exists():
            shutil.copyfile(source, target)
        elif source.read_bytes() != target.read_bytes():
            raise FileExistsError(f"Preserving a changed Unity texture {target}")
    bpy.context.window.scene = bpy.data.scenes["Export"]
    registry = {entry["assetId"]: entry for entry in config("asset_registry")["meshes"]}
    material_paths = {
        "M_Broadleaf_" + part: {"unityMaterialPath": f"Assets/TezzRally/Art/Materials/Vegetation/Broadleaf/M_Broadleaf_{part}.mat"}
        for part in ("Bark", "Crown", "Spray")
    }
    rows = []
    for tree in SETTINGS["trees"]:
        tree_id = tree["id"]
        collection = bpy.data.collections[tree_id]
        counts = validate(collection)
        radius, height = tree["capsuleRadius"], tree["capsuleHeight"]
        export({
            "assetId": tree_id,
            "assetName": tree["label"] + " broadleaf",
            "category": "Vegetation",
            "references": registry[tree_id]["references"],
            "materials": material_paths,
            "textureDependencies": [f"{TEXTURE_PATH}/{name}.png" for name in TEXTURES],
            "lodScreenHeights": SETTINGS["lodScreenHeights"],
            "physics": {
                "classification": "Static", "collider": "Capsule", "surface": "Wood",
                "primitive": {"center": {"x": 0, "y": height / 2 - .035, "z": 0},
                              "height": height, "radius": radius},
            },
        }, stage_unity=True, replace=False)
        manifest = json.loads((ROOT / f"Blender/Exports/Vegetation/{tree_id}.asset.json").read_text())
        rows.append({"id": tree_id, "triangles": counts, "dimensions": manifest["unityDimensions"]})
        print(f"TEZZ {tree_id} validated triangle counts {counts}")
    print("TEZZ_BROADLEAF_DATA " + json.dumps(rows))


if __name__ == "__main__":
    main()
