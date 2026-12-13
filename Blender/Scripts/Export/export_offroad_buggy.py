"""Validate the reopened buggy, then publish its FBX and material manifest."""
import json
import math
import shutil
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core"), str(HERE.parent / "Modeling")]
from create_offroad_buggy import ASSET, ATLAS, EMISSION, GLASS_ALPHA, ID, MATERIALS, WHEELS
from export_asset import export
from project_config import ROOT, config

REFERENCE = "References/Images/Models/Low-Poly Off-Road Vehicle Collection.png"
UNITY_ATLAS = "Assets/TezzRally/Art/Textures/Vehicles/T_OffroadBuggy_Livery.png"
BUDGETS = (12500, 5600)


def validate():
    if Path(bpy.data.filepath).resolve() != ASSET:
        raise RuntimeError("Open the saved OffroadBuggy .blend file before exporting.")
    texture = bpy.data.images[ATLAS.name]
    if not texture.filepath.startswith("//") or Path(bpy.path.abspath(texture.filepath)).resolve() != ATLAS:
        raise ValueError("Authoring atlas must have a portable source link.")
    if not texture.has_data:
        texture.reload()
    if tuple(texture.size) != (1024, 1024):
        raise ValueError("Source texture failed to load.")
    totals = [0, 0]
    rooms = bpy.data.collections[ID]
    for obj in rooms.all_objects:
        obj.hide_set(False)
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        if len({frozenset(face.vertices) for face in mesh.polygons}) != len(mesh.polygons):
            raise ValueError(f"Duplicate polygon in {obj.name}")
        if not mesh.uv_layers or any(not all(map(math.isfinite, loop.uv))
                                     for loop in mesh.uv_layers.active.data):
            raise ValueError(f"Invalid UV for {obj.name}")
        if any(not all(map(math.isfinite, poly.normal)) or poly.normal.length < .995
               for poly in mesh.polygons):
            raise ValueError(f"Invalid normal on {obj.name}")
        if obj.name.startswith("COL_"):
            if tuple(round(m, 5) for m in obj.rotation_euler) != (0, 0, 0) or len(mesh.polygons) != 6:
                raise ValueError(f"{obj.name} must be an axis-aligned box.")
        else:
            totals[int(obj.name[-1])] += len(mesh.loop_triangles)
    bpy.context.view_layer.update()
    for name, expected in WHEELS.items():
        pivot = bpy.data.objects["Wheel_" + name]
        if (pivot.matrix_world.translation - Vector(expected)).length > 1e-5:
            raise ValueError(f"{pivot.name} is off the axle center.")
        if len(pivot.children) != 4 or any(obj.location.length > 1e-5 for obj in pivot.children):
            raise ValueError(f"Expected concentric tire and rim meshes at both LODs for {pivot.name}.")
    for side in ("Left", "Right"):
        hinge = bpy.data.objects[f"Door_{side}_Hinge"]
        if not hinge.children or abs(hinge.location.y - .580) > .001:
            raise ValueError(f"Door hinge is missing from {side}.")
    if not (0 < totals[1] < totals[0]) or any(count > budget for count,budget in zip(totals,BUDGETS)):
        raise ValueError(f"LOD triangle counts {totals} exceed budgets {BUDGETS}.")
    print(f"TEZZ OFFROAD LOD TRIANGLES {totals}")


def vector(x, y, z):
    return {"x":x, "y":y, "z":z}


def recipe():
    materials = {}
    for name, (color, roughness, metal) in MATERIALS.items():
        slot = {
            "baseColor": color + f"{round(GLASS_ALPHA*255):02X}" if name == "Glass" else color,
            "finish": {
                "surface": "Transparent" if name == "Glass" else "Opaque",
                "smoothness": 1 - roughness,
                "metallic": metal,
                "emission": EMISSION.get(name, 0),
            },
        }
        if name == "Livery":
            slot["unityBaseTexturePath"] = UNITY_ATLAS
        materials["M_OffroadBuggy_" + name] = slot
    beams = []
    for group, labels, reach, angle, intensity in (
        ("Headlight", ("Left","Right"), 28, 43, 3),
        ("BumperLamp", ("Left","Right"), 17, 57, 2),
        ("RoofLamp", ("Left","Center","Right"), 35, 36, 3),
    ):
        for label in labels:
            beams.append({"lens":f"{group}_{label}_Lens","color":"#FFF1D4",
                          "range":reach,"angle":angle,"intensity":intensity})
    return {
        "assetId": ID, "assetName": "Off-road rally buggy", "category": "Vehicles",
        "references": [{"file": REFERENCE, "rowAndApproximateX": "3 1–19", "slot": 11}],
        "materials": materials, "textureDependencies": [ATLAS.relative_to(ROOT).as_posix()],
        "lodScreenHeights": [.20,.022],
        "physics": {
            "classification":"Vehicle", "collider":"CompoundBox", "surface":"Metal", "mass":940,
            "compound":["COL_Chassis","COL_Cabin","COL_Nose","COL_Tail"],
            "vehicle":{"wheelPrefix":"Wheel_", "wheelRadius":.495, "suspensionDistance":.20,
                       "centerOfMass":vector(0,.66,-.05), "beams":beams},
        },
    }


if __name__ == "__main__":
    validate()
    staged = ROOT / config("project")["projectDirectory"] / UNITY_ATLAS
    staged.parent.mkdir(parents=True, exist_ok=True)
    replace = "--replace" in sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else False
    if staged.exists() and staged.read_bytes() != ATLAS.read_bytes() and not replace:
        raise FileExistsError(f"Preserving the edited Unity atlas {staged}.")
    export(recipe(), stage_unity=True, replace=replace)
    if not staged.exists() or replace:
        shutil.copyfile(ATLAS, staged)
    manifest = ROOT / f"Blender/Exports/Vehicles/{ID}.asset.json"
    print("TEZZ OFFROAD EXPORT " + json.dumps(json.loads(manifest.read_text())["unityDimensions"]))
