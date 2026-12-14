"""Export one named collection and stage it with a versioned manifest."""
import argparse
import hashlib
import json
import math
import re
import shutil
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from project_config import ROOT, config, workspace_path

SEGMENT = re.compile(r"^[A-Za-z][A-Za-z0-9_]*$")


def collect_asset(recipe):
    root = bpy.data.collections.get("EXPORT_ASSETS")
    collection = next((child for child in root.children_recursive
                       if child.name == recipe.get("collection", recipe["assetId"])), None) if root else None
    if collection is None:
        raise ValueError("Asset collection must be nested under EXPORT_ASSETS.")
    objects = sorted(collection.all_objects, key=lambda obj: obj.name)
    invalid = [obj.name for obj in objects if obj.type not in {"MESH", "EMPTY"}
               or (obj.parent and obj.parent not in objects)]
    if invalid:
        raise ValueError(f"Unsupported objects or external parents: {invalid}")
    if any(obj.name not in bpy.context.view_layer.objects for obj in objects):
        raise ValueError("Export collection must be available in the active view layer.")
    return objects


def inspect_geometry(objects, require_uv):
    positions = []
    materials = set()
    triangles = 0
    graph = bpy.context.evaluated_depsgraph_get()
    for original in objects:
        if original.type != "MESH":
            continue
        obj = original.evaluated_get(graph)
        mesh = obj.to_mesh()
        try:
            if not mesh.polygons or any(poly.area <= 1e-12 for poly in mesh.polygons):
                raise ValueError(f"{obj.name} has empty geometry or degenerate faces.")
            if require_uv and not mesh.uv_layers:
                raise ValueError(f"{obj.name} is missing UVs.")
            if any(slot.material is None for slot in obj.material_slots) or not obj.material_slots:
                raise ValueError(f"{obj.name} needs named material slots.")
            used_slots = {poly.material_index for poly in mesh.polygons}
            materials.update(obj.material_slots[index].material.name for index in used_slots)
            is_proxy = obj.name.startswith("COL_")
            mesh.calc_loop_triangles()
            if not is_proxy and not re.search(r"_LOD[1-9]\d*$", obj.name):
                triangles += len(mesh.loop_triangles)
                positions.extend(obj.matrix_world @ vertex.co for vertex in mesh.vertices)
            elif any(not all(map(math.isfinite, vertex.co)) for vertex in mesh.vertices):
                raise ValueError(f"{obj.name} contains a non-finite vertex.")
        finally:
            obj.to_mesh_clear()
    if not positions or any(not all(map(math.isfinite, point)) for point in positions):
        raise ValueError("Asset must have finite LOD0 visual geometry.")
    size = Vector(max(p[axis] for p in positions) - min(p[axis] for p in positions)
                  for axis in range(3))
    return size, triangles, sorted(materials)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def staged_paths(manifest, stage_unity):
    settings = config("project")
    export_path = workspace_path(manifest["exportedFile"])
    result = [export_path]
    if stage_unity:
        result.append(workspace_path(f"{settings['projectDirectory']}/{manifest['unityModelPath']}"))
    return result


def matching_export(paths, input_hash):
    primary = paths[0]
    manifest = primary.with_suffix(".asset.json")
    if not primary.is_file() or not manifest.is_file():
        return False
    try:
        recorded = json.loads(manifest.read_text(encoding="utf-8"))
    except (UnicodeError, json.JSONDecodeError):
        return False
    return (recorded.get("inputSha256") == input_hash and
            recorded.get("fbxSha256") == digest(primary))


def publish(source, target, replace):
    if target.exists() and source.read_bytes() == target.read_bytes():
        return
    if target.exists() and not replace:
        raise FileExistsError(f"{target} already exists. Explicit approval is required to replace it.")
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=target.parent, delete=False) as temporary:
        temporary_path = Path(temporary.name)
    try:
        shutil.copyfile(source, temporary_path)
        if replace:
            temporary_path.replace(target)
        else:
            target.hardlink_to(temporary_path)
    finally:
        temporary_path.unlink(missing_ok=True)


def export(recipe, stage_unity, replace):
    settings = config("export")
    asset_id, category = recipe["assetId"], recipe["category"]
    if not all(SEGMENT.fullmatch(value) for value in (asset_id, category)):
        raise ValueError("Asset ID and category must be safe single path segments.")
    if not bpy.data.filepath or bpy.data.is_dirty:
        raise ValueError("Save the source Blender file before exporting.")
    source_path = Path(bpy.data.filepath).resolve().relative_to(ROOT)
    if bpy.context.scene.unit_settings.system != "METRIC" or bpy.context.scene.unit_settings.scale_length != 1:
        raise ValueError("Source scene must be metric with scale length 1.")
    objects = collect_asset(recipe)
    size, triangles, slots = inspect_geometry(objects, recipe.get("requireUv", True))
    physics = recipe.get("physics", {"classification": "Decorative", "collider": "None"})
    if not all(SEGMENT.fullmatch(slot) for slot in slots):
        raise ValueError(f"Use portable identifiers for material slots: {slots}")
    material_specs = recipe.get("materials", {})
    if set(slots) - set(material_specs):
        raise ValueError(f"Specify a Unity mapping for every material slot: {slots}")
    for slot, spec in material_specs.items():
        if "slot" in spec:
            raise ValueError(f"Remove the redundant slot key from material recipe {slot}.")
    references = recipe.get("references", [])
    for ref in references:
        if not workspace_path(ref["file"]).is_file():
            raise FileNotFoundError(ref["file"])
    dependencies = recipe.get("textureDependencies", [])
    for dependency in dependencies:
        if not workspace_path(dependency).is_file():
            raise FileNotFoundError(dependency)
    model_dir = f"{settings['unityModelRoot']}/{category}"
    model_path = f"{model_dir}/{asset_id}.fbx"
    export_dir = f"{settings['exportRoot']}/{category}"
    input_hash = hashlib.sha256(json.dumps({
        "source": digest(ROOT / source_path), "sourcePath": source_path.as_posix(),
        "exporter": digest(Path(__file__)), "recipe": recipe, "settings": settings,
        "blender": bpy.app.version_string,
    }, sort_keys=True).encode()).hexdigest()
    manifest = {
        "schemaVersion": settings["manifestSchema"],
        "assetId": asset_id, "assetName": recipe.get("assetName", asset_id),
        "category": category, "sourceBlenderFile": source_path.as_posix(),
        "references": references, "exportedFile": f"{export_dir}/{asset_id}.fbx",
        "unityModelPath": model_path,
        "unityPrefabPath": f"{settings['unityPrefabRoot']}/{category}/{asset_id}.prefab",
        "blenderDimensions": dict(zip("xyz", size)),
        "unityDimensions": dict(zip("xyz", (size.x, size.z, size.y))),
        "triangleCount": triangles,
        "requireUv": recipe.get("requireUv", True),
        "materials": [{"slot": slot, **material_specs[slot]} for slot in slots],
        "textureDependencies": dependencies,
        "lodScreenHeights": recipe.get("lodScreenHeights", []),
        "physics": physics, "generationStatus": "Exported",
        "validationStatus": "Blender geometry preflight passed", "inputSha256": input_hash,
    }
    paths = staged_paths(manifest, stage_unity)
    if matching_export(paths, input_hash):
        primary = paths[0]
        for destination in paths[1:]:
            primary_manifest = primary.with_suffix(".asset.json")
            staged_manifest = destination.with_suffix(".asset.json")
            files = ((primary, destination), (primary_manifest, staged_manifest))
            if not replace and any(target.exists() and digest(source) != digest(target)
                                   for source, target in files):
                raise FileExistsError(f"{destination} or its manifest has local changes.")
            for source, target in files:
                publish(source, target, replace)
        print(f"TEZZ reused unchanged export {asset_id}.")
        return

    old_selection, old_active = list(bpy.context.selected_objects), bpy.context.view_layer.objects.active
    hidden_objects = [obj for obj in objects if obj.hide_get()]
    with tempfile.TemporaryDirectory(prefix="tezz-export-") as staging:
        fbx = Path(staging) / (asset_id + ".fbx")
        try:
            bpy.ops.object.select_all(action="DESELECT")
            for obj in hidden_objects:
                obj.hide_set(False)
            for obj in objects:
                obj.select_set(True)
                if not obj.select_get():
                    raise ValueError(f"Cannot select {obj.name} for FBX export.")
            result = bpy.ops.export_scene.fbx(
                filepath=str(fbx), use_selection=True, object_types={"MESH", "EMPTY"},
                global_scale=settings["globalScale"], apply_unit_scale=True,
                apply_scale_options=settings["unitScale"], axis_forward=settings["axisForward"],
                axis_up=settings["axisUp"], bake_space_transform=settings["bakeSpaceTransform"],
                use_mesh_modifiers=True, mesh_smooth_type="FACE", use_triangles=True,
                use_custom_props=False, bake_anim=False, path_mode="STRIP",
            )
            if result != {"FINISHED"}:
                raise RuntimeError(f"FBX exporter returned {result}.")
        finally:
            bpy.ops.object.select_all(action="DESELECT")
            for obj in hidden_objects:
                obj.hide_set(True)
            for obj in old_selection:
                obj.select_set(True)
            bpy.context.view_layer.objects.active = old_active
        manifest_file = fbx.with_suffix(".asset.json")
        manifest["fbxSha256"] = digest(fbx)
        manifest_file.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
        targets = [(artefact, target) for destination in paths
                   for artefact, target in ((fbx, destination),
                                            (manifest_file, destination.with_suffix(".asset.json")))]
        for candidate, target in targets:
            if not replace and target.exists() and candidate.read_bytes() != target.read_bytes():
                raise FileExistsError(f"{target} exists with different data. Use an explicitly approved replacement.")
        for candidate, target in targets:
            publish(candidate, target, replace)
    print(f"TEZZ export {asset_id}: {triangles} LOD0 triangles, Blender m {tuple(size)}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("recipe", type=Path)
    parser.add_argument("--stage-unity", action="store_true")
    parser.add_argument("--replace", action="store_true")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    export(json.loads(options.recipe.read_text(encoding="utf-8")), options.stage_unity, options.replace)
