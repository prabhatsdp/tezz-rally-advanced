"""Check the conifer family and stage its five FBX assets for Unity."""
import json
import shutil
import sys
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core"), str(HERE.parent / "Modeling")]
from create_pine_conifers import ASSET_PATH, BARK_REL, SETTINGS
from convert_tree_canopies import NEEDLE_ATLAS
from export_broadleaf_trees import has_linked_texture, validate
from export_asset import export
from project_config import ROOT, config

UNITY_TEXTURE = "TezzRally/Assets/TezzRally/Art/Textures/Vegetation/Pine/T_Pine_NeedleCards.png"
MATERIALS = {
    "M_Pine_Bark": {"unityMaterialPath":"Assets/TezzRally/Art/Materials/Vegetation/Broadleaf/M_Broadleaf_Bark.mat"},
    "M_Pine_Needles": {"unityMaterialPath":"Assets/TezzRally/Art/Materials/Vegetation/Pine/M_Pine_Needles.mat"},
}


def main():
    if Path(bpy.data.filepath).resolve() != ASSET_PATH:
        raise RuntimeError("Open the saved PineConifers.blend family file for export.")
    for dependency in (BARK_REL, NEEDLE_ATLAS):
        path = ROOT / dependency
        if not has_linked_texture(path):
            raise RuntimeError(f"Invalid relative texture link {dependency}")
        if not path.is_file():
            raise FileNotFoundError(path)
    target = ROOT / UNITY_TEXTURE
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists():
        shutil.copyfile(ROOT / NEEDLE_ATLAS, target)
    elif target.read_bytes() != (ROOT / NEEDLE_ATLAS).read_bytes():
        raise FileExistsError(f"Preserving a changed Unity texture {target}")
    bpy.context.window.scene = bpy.data.scenes["Export"]
    registry = {entry["assetId"]: entry for entry in config("asset_registry")["meshes"]}
    stats = []
    for spec in SETTINGS["trees"]:
        identifier = spec["id"]
        counts = validate(bpy.data.collections[identifier], (400, 1500))
        height = spec["capsuleHeight"]
        export({
            "assetId": identifier,
            "assetName": spec["label"] + " pine",
            "category": "Vegetation",
            "references": registry[identifier]["references"],
            "materials": MATERIALS,
            "textureDependencies": [BARK_REL, NEEDLE_ATLAS],
            "lodScreenHeights": SETTINGS["lodScreenHeights"],
            "physics": {
                "classification":"Static", "collider":"Capsule", "surface":"Wood",
                "primitive": {"center":{"x":0,"y":height/2-.035,"z":0},
                              "height":height,"radius":spec["capsuleRadius"]},
            },
        }, stage_unity=True, replace=False)
        manifest = json.loads((ROOT/f"Blender/Exports/Vegetation/{identifier}.asset.json").read_text())
        stats.append({"id":identifier,"triangles":counts,"dimensions":manifest["unityDimensions"]})
        print(f"TEZZ {identifier} validated triangle counts {counts}")
    print("TEZZ_PINE_DATA "+json.dumps(stats))


if __name__=="__main__":
    main()
