"""Reopen Phase 0 Blender templates and assert the shared scene contract."""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from project_config import ROOT, config

expected_collections = set(config("modeling")["collections"]) - {"LIGHTING"}
expected_profiles = {profile["id"] for profile in config("lighting")["profiles"]}

for kind, primary in (("Asset", "Neutral"), ("Showcase", "GoldenHour")):
    path = ROOT / "Blender/Templates" / f"{kind}Template.blend"
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False)
    assert bpy.context.window.scene.name == primary, f"{path.name} has the wrong initial scene."
    assert set(bpy.data.scenes.keys()) == expected_profiles
    for scene in bpy.data.scenes:
        assert scene.unit_settings.system == "METRIC" and scene.unit_settings.scale_length == 1
        assert expected_collections <= set(scene.collection.children.keys())
        assert scene.camera and scene.camera.type == "CAMERA"
        assert scene.render.engine == "CYCLES" and scene.world and scene.world.node_tree
        lighting = scene.collection.children.get(f"LIGHTING_{scene.name}")
        assert lighting and any(obj.type == "LIGHT" and obj.data.type == "SUN" and obj.data.energy > 0
                                for obj in lighting.objects)
        assert not list(scene.collection.children["EXPORT_ASSETS"].all_objects)
        assert not list(scene.collection.children["SOURCE_ASSETS"].all_objects)
        assert scene.collection.children["REFERENCES"].objects.get("5 m ground rule")
        stage = scene.collection.children["REFERENCES"].all_objects
        assert all(obj.data.materials for obj in stage if obj.type == "MESH")
    print(f"TEZZ reopened {path.name}: {primary} default, five profiles, metric stage and clean source/export collections.")
