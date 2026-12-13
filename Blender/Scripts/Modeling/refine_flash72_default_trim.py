"""Fit mirrors, a flat spare and independent rim finishes to the Default clear-glass source."""
import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "Export")]
from create_flash_72 import Mesh, material, rectangle
from export_flash72_showcase import COLLECTION, REFERENCE, ROOT, SOURCE, TEXTURES, collect_asset, export, material_spec


def write_piece(name, piece, parent, materials):
    old = bpy.data.objects.get(name)
    group = old.users_collection[0] if old else parent.users_collection[0]
    matrix = old.matrix_world if old else parent.matrix_world
    inv = matrix.inverted()
    piece.points = [tuple(inv @ Vector(point)) for point in piece.points]
    if old is None:
        return piece.build(name, group, parent, materials)
    draft = piece.build(name + "_Build", group, parent, materials)
    old_data = old.data
    old.data = draft.data
    bpy.data.objects.remove(draft, do_unlink=True)
    if old_data.users == 0:
        bpy.data.meshes.remove(old_data)
    old.data.name = name
    return old


def mirror(tag, center, normal, width, height, parent, materials):
    center, normal = Vector(center), Vector(normal).normalized()
    across = Vector((0, 0, 1)).cross(normal).normalized()
    up = normal.cross(across).normalized()

    def point(u, v, depth=0):
        return center + across * u + up * v + normal * depth

    def ring(w, h, corner, depth):
        return [tuple(point(u, v, depth)) for u, v in rectangle(w, h, corner)]

    casing = Mesh()
    if tag == "Center":
        casing.pipe([(0, .369, 1.653), (0, .325, 1.615), tuple(point(0, .024, -.025))],
                    .013, "Seal", 8)
        casing.box((0, .369, 1.653), (.061, .038, .025), "Seal", .005)
    else:
        side = -1 if tag == "L" else 1
        casing.box((side * .700, .609, 1.274), (.091, .100, .075), "Seal", .010)
        casing.pipe([(side * .722, .592, 1.301), (side * .793, .577, 1.325),
                     tuple(point(-side * .066, -.042, -.039))], .023, "Bumper", 8)
    w, h = width * .5, height * .5
    casing.rings([ring(w, h, .017, -.004), ring(w + .003, h + .002, .019, -.014),
                  ring(w - .006, h - .005, .015, -.048), ring(w - .016, h - .011, .012, -.058)],
                 "Bumper")
    write_piece("Mirror_Housing_" + tag, casing, parent, materials)

    glass = Mesh()
    half_w, half_h = w - .008, h - .007
    glass.add(ring(half_w, half_h, .012, 0), [tuple(range(8))], "Mirror")
    pane = write_piece("Mirror_Insert_" + tag, glass, parent, materials)
    bpy.context.view_layer.update()
    inv = pane.matrix_world.inverted()
    if (inv.to_3x3().transposed() @ pane.data.polygons[0].normal).dot(normal) < 0:
        edit = bmesh.new()
        edit.from_mesh(pane.data)
        bmesh.ops.reverse_faces(edit, faces=list(edit.faces))
        edit.to_mesh(pane.data)
        edit.free()
        pane.data.update()
    uv = pane.data.uv_layers.new(name="Mirror Surface")
    for p in pane.data.polygons:
        for i in p.loop_indices:
            vertex = pane.matrix_world @ pane.data.vertices[pane.data.loops[i].vertex_index].co
            relative = vertex - center
            uv.data[i].uv = (.5 + relative.dot(across) / (half_w * 2),
                             .5 + relative.dot(up) / (half_h * 2))

    for key, u, v in (("BL", -half_w, -half_h), ("BR", half_w, -half_h), ("TL", -half_w, half_h)):
        name = f"Mirror_{tag}_{key}"
        marker = bpy.data.objects.get(name)
        if marker is None:
            marker = bpy.data.objects.new(name, None)
            pane.users_collection[0].objects.link(marker)
        marker.parent = pane
        marker.location = inv @ point(u, v)
        marker.empty_display_size = .012


def flat_spare(materials):
    pivot = bpy.data.objects["Bed_SpareMount"]
    pivot.location = (0, -1.225, 1.042)
    pivot.rotation_euler = (0, -math.pi / 2, 0)
    cradle = Mesh()
    for x in (-.28, .28):
        cradle.box((x, -1.225, .916), (.136, .54, .042), "Grille", .009)
    cradle.box((0, -1.225, .921), (.61, .154, .056), "Bumper", .012)
    cradle.pipe([(0, -1.225, .941), (0, -1.225, 1.175)], .019, "Steel", 8)
    cradle.y_box(0, -1.225, 1.189, .119, .047, .026, .010, "Skid", .004)
    write_piece("Bed_SpareCarrier", cradle, pivot.parent, materials)


def split_rim_finishes(materials):
    completed = set()
    for obj in bpy.data.objects:
        if obj.type != "MESH" or ("_Rim_" not in obj.name and obj.name != "Spare_Rim"):
            continue
        mesh = obj.data
        if mesh in completed:
            continue
        completed.add(mesh)
        if materials["Spoke"] in mesh.materials[:]:
            continue
        roots = list(range(len(mesh.vertices)))

        def find(index):
            while roots[index] != index:
                index = roots[index]
            return index

        for edge in mesh.edges:
            a, b = edge.vertices
            roots[find(b)] = find(a)
        islands = {}
        for poly in mesh.polygons:
            islands.setdefault(find(poly.vertices[0]), []).append(poly)
        spokes = [polys for polys in islands.values()
                  if len({idx for poly in polys for idx in poly.vertices}) == 14 and
                  all(mesh.materials[poly.material_index].name == "M_Flash72_Rim" for poly in polys)]
        if len(spokes) != 6:
            raise RuntimeError(f"Expected six spokes in {obj.name}, found {len(spokes)}.")
        mesh.materials.append(materials["Spoke"])
        for island in spokes:
            for poly in island:
                poly.material_index = len(mesh.materials) - 1
        mesh.materials[mesh.materials.find("M_Flash72_Skid")] = materials["WheelBolt"]


def run():
    parser = argparse.ArgumentParser()
    parser.add_argument("--save", action="store_true", help="Save and export the Default clear-glass source in-place.")
    parser.add_argument("--draft", type=Path, help="Save an editable review copy at this path.")
    parser.add_argument("--center-only", action="store_true", help="Adjust only the previously fitted cabin mirror.")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    if options.save == bool(options.draft):
        parser.error("Choose either --draft PATH or --save.")
    source = SOURCE / f"{COLLECTION}_Livery_Default_ClearGlass.blend"
    bpy.ops.wm.open_mainfile(filepath=str(source))
    materials = {m.name.removeprefix("M_Flash72_"): m for m in bpy.data.materials if m.name.startswith("M_Flash72_")}
    if "Mirror" not in materials:
        materials["Mirror"] = material("Mirror", "#b7c4d1", .065, .98)

    if not options.center_only:
        for tag, original in (("Spoke", "Rim"), ("WheelBolt", "Skid")):
            if tag not in materials:
                materials[tag] = materials[original].copy()
                materials[tag].name = "M_Flash72_" + tag
        for tag, x, n in (("L", -.889, (.33, -1, .035)), ("R", .889, (-.55, -1, .018))):
            mirror(tag, (x, .516, 1.354), n, .219, .113, bpy.data.objects[f"Door_{tag}_Hinge"], materials)
        flat_spare(materials)
        split_rim_finishes(materials)

    center = Vector((0, .303, 1.565))
    # Bisect the direction back to the driver's eye and a level ray straight out the rear window.
    driver_eye = Vector((-.285, -.16, 1.51))
    normal = (driver_eye - center).normalized() + Vector((0, -1, 0))
    mirror("Center", center, normal, .246, .078, bpy.data.objects["Visual"], materials)
    bpy.context.view_layer.update()

    tire = bpy.data.objects["Spare_Tire"]
    spare = [tire.matrix_world @ vertex.co for vertex in tire.data.vertices]
    thickness = max(p.z for p in spare) - min(p.z for p in spare)
    if thickness > .30 or min(p.z for p in spare) < .90 or max(p.z for p in spare) > 1.245:
        raise RuntimeError("The horizontal spare does not fit between the bed floor and the rear window.")
    print(f"TEZZ spare horizontal, vertical range {min(p.z for p in spare):.3f}–{max(p.z for p in spare):.3f} m.")

    bpy.ops.wm.save_as_mainfile(filepath=str(source if options.save else options.draft), compress=True)
    if options.save:
        atlas = TEXTURES / "T_Flash72_Livery_Default.png"
        recipe = {"assetId": COLLECTION + "_Default", "assetName": "Flash 72 (Default)", "collection": COLLECTION,
                  "category": "Vehicles", "requireUv": False,
                  "references": [{"file": REFERENCE, "rowAndApproximateX": "Flash 72, upper row"}],
                  "physics": {"classification": "Decorative", "collider": "None"},
                  "textureDependencies": [atlas.relative_to(ROOT).as_posix()]}
        recipe["materials"] = {slot.material.name: material_spec(slot.material, "Default")
                               for obj in collect_asset(recipe) for slot in obj.material_slots}
        export(recipe, stage_unity=False, replace=True)


if __name__ == "__main__":
    run()
