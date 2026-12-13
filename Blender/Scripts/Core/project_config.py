"""Load the workspace's shared pipeline configuration."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def config(name):
    return json.loads((ROOT / "Config" / f"{name}.json").read_text(encoding="utf-8"))


def linear_color(hex_color):
    channels = [int(hex_color[index:index + 2], 16) / 255 for index in (1, 3, 5)]
    return tuple(value / 12.92 if value <= 0.04045
                 else ((value + 0.055) / 1.055) ** 2.4 for value in channels)


def workspace_path(relative_path):
    path = (ROOT / relative_path).resolve()
    if not path.is_relative_to(ROOT):
        raise ValueError(f"Path is outside the workspace: {relative_path}")
    return path
