"""Check the four Flash 72 off-road tire sizes against the exterior body.

Open the existing Default ClearGlass blend in background mode and run this
script with --python-exit-code 1. The source blend is read without edits.
"""
from math import cos, radians

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree


TIRES = (
    ('All-Terrain', .455, .33),
    ('Road', .446, .299),
    ('Sand Flotation', .45, .36),
    ('Mud Terrain', .454, .331),
)
CHASSIS_LIFT = .16
BED_LINER_LIFT = .065


def tree(obj, extra):
    matrix = extra @ obj.matrix_world
    return BVHTree.FromPolygons(
        [matrix @ vertex.co for vertex in obj.data.vertices],
        [polygon.vertices[:] for polygon in obj.data.polygons],
    )


def check():
    count = 0
    hits = []
    for axle in ('Front', 'Rear'):
        for side in ('L', 'R'):
            wheel = bpy.data.objects[f'Wheel_{axle}_{side}']
            pivot = wheel.matrix_world.translation
            tires = [part for part in wheel.children if part.type == 'MESH' and 'Rim' not in part.name]
            exterior = [f'WheelArch_{axle}_{side}']
            exterior += [f'Fender_{axle}_{side}'] if axle == 'Front' else [f'Bed_OuterQuarter_{side}', f'Bed_InnerLiner_{side}']
            obstacles = []
            for name in exterior:
                lift = CHASSIS_LIFT + (BED_LINER_LIFT if name.startswith('Bed_InnerLiner') else 0)
                obstacles.append((name, tree(bpy.data.objects[name], Matrix.Translation((0, 0, lift)))))

            for profile, radius, width in TIRES:
                shape = Matrix.Diagonal((width / .33, radius / .455, radius / .455, 1))
                for travel in (-.24, -.18, -.10, 0, .06, .085, .125, .15, .175, .20):
                    for axle_roll in (-10, 0, 10):
                        roll_angle = radians(axle_roll)
                        hub_inset = pivot.x * (cos(roll_angle) - 1)
                        shift = Matrix.Translation(pivot + Vector((hub_inset, 0, travel)))
                        roll = Matrix.Rotation(roll_angle, 4, 'Y')
                        for steering in ((-30, -15, 0, 15, 30) if axle == 'Front' else (0,)):
                            yaw = Matrix.Rotation(radians(steering), 4, 'Z')
                            for spin in (0, 8, 18, 32):
                                spin_matrix = Matrix.Rotation(radians(spin), 4, 'X')
                                pose = shift @ roll @ yaw @ spin_matrix @ shape @ Matrix.Translation(-pivot)
                                count += 1
                                for obj in tires:
                                    tire = tree(obj, pose)
                                    for name, body in obstacles:
                                        if tire.overlap(body):
                                            hits.append((axle, side, profile, travel, axle_roll, steering, spin, name))
    print(f'Off-road tire clearance: {count} poses, {len(hits)} overlaps.')
    if hits:
        raise RuntimeError(f'First tire overlaps: {hits[:12]}')


if __name__ == '__main__':
    check()
