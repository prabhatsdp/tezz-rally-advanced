"""Export the five saved clear-glass liveries and stage Unity paint masks."""
import json
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import zlib
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Core"), str(HERE.parent / "Modeling")]
from export_asset import collect_asset, export, publish
from paint_flash_72_variants import ATLAS_SIZE, BODY_RED, CHARTS, COLORS, TEXTURES, vector_art
from project_config import ROOT

SOURCE = ROOT / "Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass"
UNITY_TEXTURES = "Assets/TezzRally/Art/Textures/Vehicles/Flash72"
UNITY_MATERIALS = "Assets/TezzRally/Art/Materials/Vehicles/Flash72"
REFERENCE = "References/Images/Models/Flash 72 and Pulse 27 Reference Sheet.png"
COLLECTION = "Vehicle_Flash72_01"
MAGICK = shutil.which("magick") or "/opt/homebrew/bin/magick"
REGION_COUNT = 8


def srgb(linear):
    return 12.92 * linear if linear <= .0031308 else 1.055 * linear ** (1 / 2.4) - .055


def color_hex(color):
    return "#" + "".join(f"{round(255 * min(1, max(0, value))):02x}"
                         for value in (*map(srgb, color[:3]), color[3]))


def material_spec(material, variant):
    short = material.name.removeprefix("M_Flash72_")
    if short.startswith("Livery_"):
        return {"unityMaterialPath": f"{UNITY_MATERIALS}/{material.name}.mat"}
    if short == "Glass_Clear":
        return {"baseColor": "#d6e7f31c", "finish": {
            "surface": "Transparent", "smoothness": .83, "metallic": 0, "emission": 0}}
    shader = material.node_tree.nodes.get("Principled BSDF")
    item = {"baseColor": color_hex(material.diffuse_color), "finish": {
        "surface": "Opaque", "smoothness": 1 - shader.inputs["Roughness"].default_value,
        "metallic": shader.inputs["Metallic"].default_value,
        "emission": shader.inputs["Emission Strength"].default_value}}
    if short in ("Body", "Flare"):
        item["unityMaterialPath"] = f"{UNITY_MATERIALS}/{material.name}_{variant}.mat"
    return item


def classify_vector(artwork, palette, channels):
    paint, stripe, field, sweep, accent, roof, *_ = palette
    base = {paint: 0, stripe: 1, roof: 3, BODY_RED: 7, "#c52a21": 7, "#e39b0e": 7,
            "#272a31": 4, "#444837": 4}
    chart = None
    for line in artwork.splitlines():
        if line.startswith("<g clip-path"):
            chart = line.split("#")[1].split(")")[0]
        elif line == "</g>":
            chart = None
        one = dict(base)
        if chart in ("top", "front"):
            one.update({sweep: 2, accent: 2})
        elif chart:
            one.update({field: 4, sweep: 5, accent: 6})
        def color(match):
            key = match.group(1)
            if key not in one:
                raise ValueError(f"No paint mask for {key} in {chart}")
            index = one[key]
            rgb = [255 if component == index else 0 for component in channels]
            return 'fill="#' + "".join(f"{v:02x}" for v in (rgb + [0, 0])[:3]) + '"'
        yield re.sub(r'fill="(#[a-fA-F0-9]{6})"', color, line)


def read_pixels(path):
    raw = subprocess.check_output([MAGICK, str(path), "-colorspace", "sRGB",
                                   "-depth", "8", "rgb:-"])
    return np.frombuffer(raw, dtype=np.uint8).reshape(ATLAS_SIZE, ATLAS_SIZE, 3)


def raster(svg, tmp):
    vector = tmp / "mask.svg"
    vector.write_text(svg)
    raw = subprocess.check_output([MAGICK, "-background", "none", "-density", "192", str(vector),
                                   "-resize", f"{ATLAS_SIZE}x{ATLAS_SIZE}", "-colorspace", "sRGB",
                                   "-depth", "8", "rgb:-"])
    return np.frombuffer(raw, dtype=np.uint8).reshape(ATLAS_SIZE, ATLAS_SIZE, 3)


def packed_mask(path, rgba):
    def chunk(label, payload):
        return struct.pack(">I", len(payload)) + label + payload + struct.pack(">I", zlib.crc32(label + payload))
    pixels = b"".join(b"\0" + line.tobytes() for line in rgba)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" +
                     chunk(b"IHDR", struct.pack(">2I5B", ATLAS_SIZE, ATLAS_SIZE, 8, 6, 0, 0, 0)) +
                     chunk(b"IDAT", zlib.compress(pixels, 6)) + chunk(b"IEND", b""))


def pack_masks(variant, palette, atlas, stage, tmp):
    artwork = vector_art(variant, palette)
    undecorated = raster(artwork, tmp)
    # The original atlas uses this same art plus text. Isolate those lettering pixels
    # in both side charts so paint overrides do not recolor the numbers or logos.
    painted = read_pixels(atlas)
    protected = np.zeros((ATLAS_SIZE, ATLAS_SIZE), dtype=bool)
    for chart in ("left", "right"):
        x, y, w, h = CHARTS[chart]
        ys, xs = slice(y, y+h), slice(x, x+w)
        diff = np.abs(painted[ys, xs].astype(np.int16) - undecorated[ys, xs])
        protected[ys, xs] = (diff.max(axis=-1) > 2)
    active = []
    for pack in range(REGION_COUNT // 4):
        first = pack * 4
        rgb = raster("\n".join(classify_vector(artwork, palette, range(first, first+3))), tmp)
        alpha = raster("\n".join(classify_vector(artwork, palette, (first+3,))), tmp)[..., 0]
        mask = np.dstack((rgb, alpha))
        mask[protected] = 0
        active.extend(bool(np.any(mask[:, :, i])) for i in range(4))
        filename = f"T_Flash72_Mask{pack+1}_{variant}.png"
        packed_mask(tmp / filename, mask)
        publish(tmp / filename, stage / filename, False)
    if not all(active[:7]):
        raise ValueError(f"Missing required masks for {variant}: {active}")
    return active[-1]


def run():
    stage = ROOT / "TezzRally" / UNITY_TEXTURES
    defaults = []
    for variant, palette in COLORS.items():
        asset_id = f"{COLLECTION}_{variant}"
        path = SOURCE / f"{COLLECTION}_Livery_{variant}_ClearGlass.blend"
        bpy.ops.wm.open_mainfile(filepath=str(path))
        atlas = TEXTURES / f"T_Flash72_Livery_{variant}.png"
        materials = {}
        recipe = {"assetId": asset_id, "assetName": f"Flash 72 ({variant})", "collection": COLLECTION,
                  "category": "Vehicles", "requireUv": False,
                  "references": [{"file": REFERENCE, "rowAndApproximateX": "Flash 72, upper row"}],
                  "physics": {"classification": "Decorative", "collider": "None"},
                  "textureDependencies": [atlas.relative_to(ROOT).as_posix()], "materials": materials}
        for obj in collect_asset(recipe):
            for slot in obj.material_slots:
                materials[slot.material.name] = material_spec(slot.material, variant)
        publish(atlas, stage / atlas.name, False)
        with tempfile.TemporaryDirectory(prefix="flash72-masks-") as directory:
            nose_mask = pack_masks(variant, palette, atlas, stage, Path(directory))
        defaults.append({"variant": variant, "colors": [palette[i] for i in (0, 1, 4, 5, 2, 3, 4)] +
                         [BODY_RED if variant == "Red" else "#e39b0e"], "nose": nose_mask})
        export(recipe, stage_unity=True, replace=False)
    with tempfile.TemporaryDirectory(prefix="flash72-defaults-") as directory:
        path = Path(directory) / "Flash72PaletteDefaults.json"
        path.write_text(json.dumps({"variants": defaults}, indent=2) + "\n")
        publish(path, stage / path.name, False)


if __name__ == "__main__":
    run()
