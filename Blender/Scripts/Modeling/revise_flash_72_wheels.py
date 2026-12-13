"""Copy an editable Flash 72 file and revise the stance of its four road wheels.

Open the original with Blender --background <original.blend> and run this
script with --python. Use -- <copy.blend> to provide another output path.
"""
import math
from pathlib import Path
import sys

import bpy

RADIUS = .455
TRACK = 1.58
HALF_WIDTH = .165
BEAD_RADIUS = .211


def taper(value, low, high):
    return max(0, min(1, (value - low) / (high - low)))


def resize_road_wheel(pivot, adjusted_meshes, old_radius, width_scale):
    for obj in pivot.children:
        mesh = obj.data
        if mesh in adjusted_meshes:
            continue
        adjusted_meshes.add(mesh)
        for vertex in mesh.vertices:
            point = vertex.co
            point.x *= width_scale
            if "_Rim_" not in obj.name:
                radius = math.hypot(point.y, point.z)
                # Keep the bead at the original rim diameter and add sidewall above it.
                factor = 1 + taper(radius, BEAD_RADIUS, old_radius) * (RADIUS - old_radius) / radius
                point.y *= factor
                point.z *= factor
        mesh.update()


def retarget_running_gear(objects, axle, shift_x, shift_z):
    housing = objects[f"Axle_{axle}_Housing"]
    hubs = objects[f"Axle_{axle}_Hubs"]
    housing.location.z += shift_z
    hubs.location.z += shift_z
    for vertex in housing.data.vertices:
        point = vertex.co
        point.x += math.copysign(taper(abs(point.x), .21, .63) * shift_x, point.x)
    for vertex in hubs.data.vertices:
        vertex.co.x += math.copysign(shift_x, vertex.co.x)
    for side in ("L", "R"):
        suspension = objects[f"Suspension_{axle}_{side}"]
        for vertex in suspension.data.vertices:
            point = vertex.co
            influence = 1 - taper(point.z, .42, .81)
            point.x += math.copysign(taper(abs(point.x), .47, .59) * shift_x, point.x)
            point.z += influence * shift_z
        suspension.data.update()
    housing.data.update()
    hubs.data.update()


def clear_wheel_opening(flare, panel, axle_y):
    flare_points = [vert.co for vert in flare.data.vertices]
    front = axle_y > 0
    inner_direction = -1 if front else 1
    min_y = min(p.y for p in flare_points) - .001
    max_y = max(p.y for p in flare_points) + .001
    panel_floor = {}
    for vert in panel.data.vertices:
        point = vert.co
        panel_floor[point.y] = min(panel_floor.get(point.y, point.z), point.z)

    def reshape(point):
        point.y += inner_direction * .10 * max(0, inner_direction * (point.y - axle_y))
        point.z += .032 * taper(point.z, .71, .98)

    for point in flare_points:
        reshape(point)
    for vertex in panel.data.vertices:
        point = vertex.co
        if min_y <= point.y <= max_y and point.z == panel_floor[point.y]:
            reshape(point)
    flare.data.update()
    panel.data.update()


def main():
    source = Path(bpy.data.filepath).resolve(strict=True)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    copy = Path(args[0]).resolve() if args else source.with_name(source.stem + "_WheelStance.blend")
    if copy.exists():
        raise FileExistsError(f"Preserve the current model at {copy}. Choose a new output path.")

    objects = bpy.data.objects
    root = objects["Vehicle_Flash72_01"]
    old_track = root["track_m"]
    old_radius = objects["Wheel_Front_L"]["tread_radius_m"]
    casing = objects["Front_Tire_L"]
    width_scale = HALF_WIDTH / max(abs(vertex.co.x) for vertex in casing.data.vertices)
    shift_x = (TRACK - old_track) / 2
    shift_z = RADIUS - old_radius
    adjusted_meshes = set()
    for axle in ("Front","Rear"):
        for side in ("L","R"):
            pivot = objects[f"Wheel_{axle}_{side}"]
            knuckle = pivot.parent
            knuckle.location.x += math.copysign(shift_x, knuckle.location.x)
            knuckle.location.z += shift_z
            pivot["tread_radius_m"] = RADIUS
            resize_road_wheel(pivot,adjusted_meshes,old_radius,width_scale)
            panel = f"Fender_{axle}_{side}" if axle == "Front" else f"Bed_OuterQuarter_{side}"
            clear_wheel_opening(objects[f"WheelArch_{axle}_{side}"], objects[panel],
                                knuckle.location.y)
        retarget_running_gear(objects,axle,shift_x,shift_z)

    for side in ("L", "R"):
        liner = objects[f"Bed_InnerLiner_{side}"].data
        for vertex in liner.vertices:
            point = vertex.co
            amount = .024 * taper(abs(point.x), .56, .66) * (1 - taper(point.z, .92, 1.12))
            point.x -= math.copysign(amount, point.x)
        liner.update()

    steering = objects["Front_SteeringLinkage"].data
    for vertex in steering.vertices:
        point = vertex.co
        point.x += math.copysign(taper(abs(point.x), .45, .60) * shift_x, point.x)
        point.z += (1 - taper(point.z, .475, .56)) * shift_z
    steering.update()
    transmission = objects["Driveshafts_TransferCase"].data
    for vertex in transmission.vertices:
        point = vertex.co
        point.z += taper(abs(point.y), .44, 1.12) * shift_z
    transmission.update()

    root["track_m"] = TRACK
    root["model_revision"] = "Wheel stance"
    scene = bpy.context.scene
    scene.name = "Flash 72 | Wheel Stance"
    scene.render.filepath = "//../../../Renders/Vehicles/Flash72_WheelStance/"
    copy.parent.mkdir(parents=True,exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(copy),compress=True)


if __name__ == "__main__":
    main()
