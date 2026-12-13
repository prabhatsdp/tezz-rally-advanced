"""Author the row-three off-road buggy and its shared livery atlas in Blender."""
import argparse
import math
import struct
import sys
import zlib
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from project_config import ROOT, linear_color

ID = "Vehicle_OffroadBuggy_01"
ASSET = ROOT / f"Blender/Assets/Vehicles/OffroadBuggy/{ID}.blend"
ATLAS = ROOT / "Blender/Textures/Vehicles/T_OffroadBuggy_Livery.png"
RENDERS = ROOT / "Blender/Renders/Vehicles"
TAU = math.tau

MATERIALS = {
    "Livery": ("#FFFFFF", .43, .12),
    "Blue": ("#4886A0", .49, .12),
    "Cream": ("#E8CCA0", .44, .12),
    "Rubber": ("#332F30", .82, 0),
    "Tread": ("#3B3635", .80, 0),
    "Trim": ("#282829", .63, .10),
    "Steel": ("#524A48", .49, .48),
    "Alloy": ("#CCAD83", .39, .46),
    "Gold": ("#D69836", .47, .28),
    "Amber": ("#D86E2D", .55, .12),
    "Seat": ("#5E4940", .80, 0),
    "Insert": ("#857062", .86, 0),
    "Glass": ("#66869B", .22, .02),
    "Headlight": ("#FFF0C9", .29, .08),
    "TailLight": ("#F12719", .36, .12),
    "Marker": ("#FF9C28", .37, .12),
    "Reverse": ("#E7E4D5", .36, .12),
}
EMISSION = {"Headlight": 2.7, "TailLight": 1.75, "Marker": 1.5, "Reverse": .45}
GLASS_ALPHA = .18
WHEELS = {"FrontLeft": (-1.06, 1.14, .495), "FrontRight": (1.06, 1.14, .495),
          "RearLeft": (-1.06, -1.17, .495), "RearRight": (1.06, -1.17, .495)}


def make_atlas(path):
    """Paint three UV regions with rally stripes, warm pinstripes and fine wear."""
    size = 1024
    row, col = np.mgrid[0:size, 0:size]
    u, v = (col + .5) / size, 1 - (row + .5) / size
    rng = np.random.default_rng(914)
    cream, blue, gold, pale = [(235, 210, 168), (62, 119, 149), (228, 155, 48), (252, 228, 187)]
    pixels = np.full((size, size, 3), cream, dtype=np.float32)
    for region in range(3):
        local = (v - region / 3) * 3
        inside = (local >= 0) & (local < 1)
        x = (u - .045) / .91
        y = (local - .09) / .82
        if region != 2:
            center = abs(x - .5)
            pixels[inside & (center >= .127) & (center <= .275)] = blue
            pixels[inside & (abs(center - .287) <= .008)] = pale
            gold_width = .059 if region == 0 else .104
            pixels[inside & (center < gold_width)] = gold
            if region == 0:
                # Stencil segments taper along the leading edge of the hood.
                cut = (y > .17) & (y < .77) & (center > (.055 - .035 * y))
                pixels[inside & cut & (center < gold_width)] = cream
                for start, end in ((.23, .28), (.48, .50), (.66, .685)):
                    pixels[inside & (y > start) & (y < end) & (center < .067)] = pale
        else:
            diagonal = x + .38 * y
            pixels[inside & (((diagonal > .25) & (diagonal < .42)) |
                              ((diagonal > .55) & (diagonal < .87)))] = blue
            pixels[inside & (diagonal > .94) & (diagonal < 1.13)] = gold
            pixels[inside & (y < .12)] *= .82
        grain = rng.normal(0, 1.15, (size, size)) + 1.4 * np.sin(u * 43 + v * 21)
        pixels[inside] += grain[inside, None]
        for _ in range(170):
            xx, yy = int(rng.integers(12, size - 12)), int(rng.integers(1, size - 2))
            if inside[yy, xx]:
                pixels[yy, xx:xx + rng.integers(1, 9)] += rng.uniform(-17, 21)
    data = np.clip(pixels, 0, 255).astype("uint8")

    def chunk(name, payload):
        return struct.pack(">I", len(payload)) + name + payload + struct.pack(">I", zlib.crc32(name + payload))

    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" +
                     chunk(b"IHDR", struct.pack(">2I5B", size, size, 8, 2, 0, 0, 0)) +
                     chunk(b"sRGB", b"\x00") +
                     chunk(b"IDAT", zlib.compress(b"".join(b"\x00" + line.tobytes() for line in data), 6)) +
                     chunk(b"IEND", b""))


def make_materials():
    atlas = bpy.data.images.load(str(ATLAS))
    atlas.filepath = "//../../../Textures/Vehicles/" + ATLAS.name
    materials = {}
    for key, (color, roughness, metal) in MATERIALS.items():
        material = bpy.data.materials.new("M_OffroadBuggy_" + key)
        rgba = (*linear_color(color), GLASS_ALPHA if key == "Glass" else 1)
        material.diffuse_color = rgba
        material.use_nodes = True
        shader = material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value = rgba
        shader.inputs["Roughness"].default_value = roughness
        shader.inputs["Metallic"].default_value = metal
        if key == "Livery":
            texture = material.node_tree.nodes.new("ShaderNodeTexImage")
            texture.image = atlas
            texture.location = (-330, 270)
            material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
        if key == "Glass":
            shader.inputs["Alpha"].default_value = GLASS_ALPHA
            shader.inputs["Coat Weight"].default_value = .08
            material.surface_render_method = "BLENDED"
        if key in EMISSION:
            shader.inputs["Emission Color"].default_value = rgba
            shader.inputs["Emission Strength"].default_value = EMISSION[key]
        materials[key] = material
    return materials


def child_collection(name, parent):
    collection = bpy.data.collections.new(name)
    parent.children.link(collection)
    return collection


def node(name, collection, parent=None, position=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    collection.objects.link(obj)
    obj.parent = parent
    obj.location = position
    obj.empty_display_size = .14
    return obj


def atlas_uv(region, u, v):
    return .045 + .91 * u, (region + .09 + .82 * v) / 3


class Part:
    """One independently editable assembly mesh with optional per-face atlas UVs."""
    def __init__(self):
        self.vertices, self.faces, self.slots, self.uvs = [], [], [], []

    def add(self, verts, faces, slot, uv=None):
        offset = len(self.vertices)
        self.vertices.extend(verts)
        for face in faces:
            self.faces.append(tuple(offset + index for index in face))
            self.slots.append(slot)
            self.uvs.append(tuple(uv(verts[index]) for index in face) if uv else None)

    def sheet(self, points, slot, uv=None):
        self.add(points, [tuple(range(len(points)))], slot, uv)

    def strip(self, rings, slot, caps=False, uv=None):
        count = len(rings[0])
        faces = []
        if caps:
            faces.append(tuple(reversed(range(count))))
        for index in range(len(rings) - 1):
            for col in range(count):
                nxt = (col + 1) % count
                a, b = index * count, (index + 1) * count
                faces.append((a + col, a + nxt, b + nxt, b + col))
        if caps:
            faces.append(tuple(range((len(rings) - 1) * count, len(rings) * count)))
        self.add([p for ring in rings for p in ring], faces, slot, uv)

    def box(self, center, size, slot, chamfer=0):
        x, y, z = center
        a, b, c = (value / 2 for value in size)
        corners = [(-a, -b), (a, -b), (a, b), (-a, b)]
        if chamfer:
            d = min(a * .8, b * .8, chamfer)
            corners = [(-a + d, -b), (a - d, -b), (a, -b + d), (a, b - d),
                       (a - d, b), (-a + d, b), (-a, b - d), (-a, -b + d)]
        self.strip([[(x + px, y + py, z + h) for px, py in corners]
                    for h in (-c, c)], slot, True)

    def tube(self, start, end, radius, slot, sides=8, radius_end=None):
        a, b = Vector(start), Vector(end)
        axis = (b - a).normalized()
        u = axis.cross(Vector((0, 0, 1) if abs(axis.z) < .9 else (0, 1, 0))).normalized()
        v = axis.cross(u)
        rings = []
        for center, r in ((a, radius), (b, radius_end or radius)):
            rings.append([tuple(center + r * (math.cos(TAU*i/sides)*u + math.sin(TAU*i/sides)*v))
                          for i in range(sides)])
        self.strip(rings, slot, True)

    def path(self, points, radius, slot, sides=7):
        centers = [Vector(point) for point in points]
        closed = (centers[0] - centers[-1]).length < 1e-6
        edges = [(b - a).normalized() for a, b in zip(centers, centers[1:])]
        reference = Vector((1, 0, 0)) if abs(edges[0].x) < .82 else Vector((0, 0, 1))
        u = edges[0].cross(reference).normalized()
        rings = []
        for i, center in enumerate(centers[:-1] if closed else centers):
            before = edges[i - 1] if i or closed else edges[0]
            after = edges[min(i, len(edges) - 1)]
            tangent = (before + after).normalized()
            u = (u - u.dot(tangent) * tangent).normalized()
            v = tangent.cross(u)
            rings.append([tuple(center + radius * (math.cos(TAU*j/sides)*u + math.sin(TAU*j/sides)*v))
                          for j in range(sides)])
        self.strip(rings + rings[:1] if closed else rings, slot, not closed)

    def frame(self, outline, opening, slot):
        for i in range(len(outline)):
            j = (i + 1) % len(outline)
            self.sheet([outline[i], outline[j], opening[j], opening[i]], slot)

    def build(self, name, parent, collection, materials, normal_hint=None):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        if mesh.validate():
            raise ValueError(f"Invalid generated mesh {name}")
        keys = list(dict.fromkeys(self.slots))
        for key in keys:
            mesh.materials.append(materials[key])
        uv_layer = mesh.uv_layers.new(name="UVMap")
        for face, key, authored_uv in zip(mesh.polygons, self.slots, self.uvs, strict=True):
            face.material_index = keys.index(key)
            if authored_uv:
                coordinates = authored_uv
            else:
                points = [mesh.vertices[index].co for index in face.vertices]
                axes = sorted(range(3), key=lambda i: abs(face.normal[i]))[:2]
                coordinates = [(float(point[axes[0]]) * .19 + .5, float(point[axes[1]]) * .19 + .5)
                               for point in points]
            for index, uv in zip(face.loop_indices, coordinates):
                uv_layer.data[index].uv = uv

        editable = bmesh.new()
        editable.from_mesh(mesh)
        bmesh.ops.remove_doubles(editable, verts=list(editable.verts), dist=.000005)
        bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
        if normal_hint is not None:
            for face in editable.faces:
                if face.normal.dot(Vector(normal_hint)) < 0:
                    face.normal_flip()
        editable.to_mesh(mesh)
        editable.free()
        mesh.update()
        mesh.calc_loop_triangles()
        if any(poly.area < 1e-8 for poly in mesh.polygons):
            raise ValueError(f"Degenerate polygon in {name}")
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj.parent = parent
        return obj


def panel(part, points, slot, inset, uv=None):
    """A shallow solid panel with perimeter thickness and no broad bevel modifier."""
    back = [tuple(Vector(point) + Vector(inset)) for point in points]
    part.strip([back, points], slot, True, uv)


def top_skin(part, rows, slot, region, start, end):
    """Crowned sheet metal defined by longitudinal stations."""
    factors = (-1, -.87, -.57, 0, .57, .87, 1)
    drop = (1, .45, .12, 0, .12, .45, 1)
    rings = [[(x * width, y, crown - amount * fall) for x, amount in zip(factors, drop)]
             for y, width, crown, fall in rows]
    if region is None:
        uv = None
    else:
        uv = lambda p: atlas_uv(region, .5 + p[0] / (2 * np.interp(
            p[1], [r[0] for r in rows], [r[1] for r in rows])), (p[1] - start) / (end - start))

    for first, second in zip(rings, rings[1:]):
        for i in range(len(first) - 1):
            part.sheet([first[i], first[i+1], second[i+1], second[i]], slot, uv)
        for i in (0, -1):
            a, b = Vector(first[i]), Vector(second[i])
            inset = Vector((-.025 if i == -1 else .025, 0, -.10))
            part.sheet([a, b, b + inset, a + inset], slot, uv)
    for ring, direction in ((rings[0], .022), (rings[-1], -.022)):
        for a, b in zip(ring, ring[1:]):
            offset = Vector((0, direction, -.09))
            part.sheet([a, b, Vector(b) + offset, Vector(a) + offset], slot, uv)


def shell(root, emit, detail):
    frame = Part()
    frame.box((0, 0, .65), (1.52, 2.68, .18), "Trim", .10)
    frame.box((0, 1.42, .72), (1.27, .98, .25), "Steel", .17)
    frame.box((0, -1.45, .77), (1.38, 1.02, .35), "Trim", .18)
    for side in (-1, 1):
        frame.box((side*.70, 0, .69), (.20, 2.23, .20), "Steel", .045)
        frame.tube((side*.83, -.81, .62), (side*.83, .76, .62), .046, "Steel")
        front_cheek = [(side*x,y,z) for x,y,z in (
            (.785,.605,1.368),(.785,.925,1.329),(.727,1.229,1.234),
            (.707,1.284,.825),(.758,.79,.780),(.854,.602,.803))]
        rear_cheek = [(side*x,y,z) for x,y,z in (
            (.828,-.791,1.356),(.769,-1.328,1.432),(.658,-1.559,1.25),
            (.689,-1.722,.875),(.791,-1.232,.803),(.852,-.798,.817))]
        panel(frame,front_cheek,"Cream",(-side*.08,0,0))
        panel(frame,rear_cheek,"Cream",(-side*.08,0,0))
        frame.path([(side*.861,.561,1.342),(side*.745,.490,1.686),
                    (side*.628,.289,2.066),(side*.626,.150,2.102),
                    (side*.647,-.527,2.115),(side*.609,-.83,2.078),
                    (side*.547,-1.061,2.008)],.039,"Cream",7)
        frame.path([(side*.848,-.769,.811),(side*.827,-.789,1.353),
                    (side*.742,-.758,1.914)],.028,"Trim",6)
        frame.path([(side*.859,.560,.786),(side*.855,.586,1.342)],
                   .022,"Trim",6)
        a_pillar_fill = [(side*x,y,z) for x,y,z in (
            (.735,.684,1.354),(.689,.494,1.769),(.611,.312,2.059),
            (.623,.293,2.057),(.759,.478,1.685),(.851,.591,1.351))]
        panel(frame,a_pillar_fill,"Cream",(-side*.040,-.021,0))
    emit("Floorpan_RockSliders", frame, root)

    hood = Part()
    top_skin(hood, [(.60, .784, 1.43, .072), (.78, .792, 1.422, .085),
                    (1.035, .762, 1.367, .094), (1.365, .703, 1.265, .105),
                    (1.64, .637, 1.136, .10), (1.85, .540, 1.002, .08),
                    (1.95, .455, .939, .066)], "Livery", 0, .60, 1.95)
    hood.box((0, 1.88, .845), (.89, .16, .16), "Cream", .075)
    emit("Hood", hood, root)

    roof = Part()
    top_skin(roof, [(-1.12, .449, 2.005, .045), (-.91, .579, 2.129, .068),
                    (-.58, .639, 2.199, .077), (-.25, .659, 2.218, .078),
                    (.05, .641, 2.19, .072), (.294, .575, 2.12, .060)],
             "Livery", 1, -1.12, .294)
    emit("Roof", roof, root)

    rear = Part()
    top_skin(rear, [(-1.92, .42, .943, .066), (-1.82, .52, 1.084, .07),
                    (-1.64, .63, 1.244, .078), (-1.37, .699, 1.465, .079),
                    (-1.22, .711, 1.546, .092)], "Cream", None, 0, 1)
    if detail:
        for i in range(5):
            y = -1.43 - i * .061
            z = 1.43 - i * .052
            rear.box((0, y, z), (.46 - i*.029, .028, .027), "Trim", .010)
        rear.box((0, -1.833, 1.111), (.15, .05, .039), "Alloy", .009)
    emit("Rear_EngineLid", rear, root)

    for name, outward, opening in (
        ("Windshield", [(-.735,.684,1.354),(.735,.684,1.354),(.691,.494,1.769),
                        (.611,.312,2.059),(.487,.268,2.133),(-.487,.268,2.133),
                        (-.611,.312,2.059),(-.691,.494,1.769)],
         [(-.650,.665,1.423),(.650,.665,1.423),(.622,.487,1.765),(.552,.335,2.015),
          (.459,.298,2.07),(-.459,.298,2.07),(-.552,.335,2.015),(-.622,.487,1.765)]),
        ("RearWindow", [(.704,-1.292,1.426),(-.704,-1.292,1.426),(-.620,-1.224,1.732),
                        (-.502,-1.063,2.032),(.502,-1.063,2.032),(.620,-1.224,1.732)],
         [(.617,-1.279,1.493),(-.617,-1.279,1.493),(-.553,-1.207,1.732),
          (-.459,-1.095,1.987),(.459,-1.095,1.987),(.553,-1.207,1.732)]),
    ):
        body = Part()
        body.frame(outward, opening, "Cream")
        seal_and_glass(name, root, emit, body, opening, "Steel",
                       (0, 1, .5) if name == "Windshield" else (0, -1, .5), has_frame=True)

    if detail:
        wipers = Part()
        for x in (-.35, .32):
            wipers.tube((x,.682,1.431), (x+.055,.629,1.51), .013, "Trim", 5)
            wipers.tube((x-.118,.645,1.49), (x+.165,.627,1.526), .013, "Trim", 5)
        emit("Wipers", wipers, root)


def seal_and_glass(name, parent, emit, trim, opening, slot, normal, has_frame=False):
    center = sum((Vector(p) for p in opening), Vector()) / len(opening)
    inner = [tuple(center.lerp(Vector(point), .953)) for point in opening]
    trim.frame(opening, inner, slot)
    emit(name + "_Frame", trim, parent, None if has_frame else normal)
    glass = Part()
    # Triangulated fan conforms to the windshield crown without a bent n-gon.
    glass.add([tuple(center), *inner], [(0, i+1, (i+1) % len(inner)+1)
                                       for i in range(len(inner))], "Glass")
    emit(name + "_Glass", glass, parent, normal)


def doors(root, pivots, emit, detail):
    for side, name in ((-1, "Left"), (1, "Right")):
        door = Part()
        outline = [(side*x, y, z) for x,y,z in (
            (.862,.582,1.346),(.887,.551,.858),(.876,.343,.739),(.868,-.544,.737),
            (.857,-.732,.856),(.818,-.785,1.344),(.855,-.354,1.372),(.874,.205,1.378))]
        # Slightly convex exterior with the whole diagonal stripe mapped in door space.
        uv = lambda p: atlas_uv(2, (.61-p[1])/1.4, (p[2]-.74)/.638)
        center = (side*.890, -.09, 1.079)
        inner = [(x-side*.055,y,z) for x,y,z in outline]
        door.add([center, *outline], [(0,i+1,(i+1)%len(outline)+1) for i in range(len(outline))],
                 "Livery", uv)
        door.frame(outline, inner, "Cream")
        door.sheet(inner, "Trim")
        door.box((side*.882,-.45,1.315), (.037,.177,.043), "Steel", .012)
        if detail:
            door.box((side*.811,-.15,1.11), (.04,.69,.09), "Seat", .026)
            door.box((side*.813,-.443,1.246), (.054,.132,.038), "Alloy", .012)
            door.tube((side*.86,.49,1.39),(side*.995,.47,1.429),.023,"Steel",6)
            door.box((side*1.005,.464,1.455),(.148,.095,.105),"Steel",.028)
            door.box((side*1.005,.410,1.455),(.115,.018,.078),"Alloy",.018)
        emit("Door_" + name + "_Panel", door, pivots[name])

        outer = [(side*x,y,z) for x,y,z in (
            (.822,.588,1.345),(.641,.298,2.062),(.633,.112,2.102),(.646,-.594,2.063),
            (.737,-.749,1.966),(.824,-.797,1.363))]
        opening = [(side*x,y,z) for x,y,z in (
            (.813,.522,1.405),(.659,.259,2.008),(.649,.103,2.046),(.666,-.565,2.013),
            (.735,-.701,1.938),(.811,-.747,1.414))]
        rim = Part()
        rim.frame(outer, opening, "Cream")
        seal_and_glass("Door_"+name+"_Window", pivots[name], emit, rim, opening, "Steel", (side,0,0))

        outer = [(side*x,y,z) for x,y,z in (
            (.835,-.799,1.347),(.745,-.765,1.966),(.675,-.850,2.045),(.565,-1.090,1.962),
            (.637,-1.267,1.718),(.745,-1.339,1.410))]
        opening = [(side*x,y,z) for x,y,z in (
            (.815,-.852,1.406),(.748,-.820,1.934),(.679,-.871,1.983),(.608,-1.061,1.926),
            (.658,-1.202,1.704),(.740,-1.252,1.453))]
        rim = Part()
        rim.frame(outer, opening, "Cream")
        seal_and_glass("Quarter_"+name+"_Window", root, emit, rim, opening, "Steel", (side,0,0))


def fenders(root, emit, detail):
    for side, side_name in ((-1, "Left"), (1,"Right")):
        for axle_name, y in (("Front",1.14),("Rear",-1.17)):
            fender, trim = Part(), Part()
            front = axle_name == "Front"
            angles = [20, 37, 57, 81, 104, 128, 151, 165] if front else [7,28,51,76,102,126,149,163]
            if not detail:
                angles = angles[::2] + [angles[-1]]
            sections = []
            for angle in angles:
                t = math.radians(angle)
                positions = []
                for x, r, h in ((.694,.587,.05),(.83,.642,.094),(1.251,.615,.08),
                                (1.315,.580,.044),(1.331,.536,.022),(1.299,.517,.015)):
                    positions.append((side*x,y+math.cos(t)*r,.51+math.sin(t)*r+h))
                sections.append(positions)
            for a, b in zip(sections, sections[1:]):
                for i in range(4):
                    fender.sheet([a[i],a[i+1],b[i+1],b[i]], "Blue")
                trim.sheet([a[4],a[5],b[5],b[4]], "Trim")
                fender.sheet([a[5],a[0],b[0],b[5]], "Trim")
            for end in (sections[0],sections[-1]):
                fender.sheet(end, "Blue")
            # Short painted mounting tabs meet the narrower center shell.
            fender.box((side*.73, y + (.20 if front else -.19), .97), (.25,.30,.22), "Blue", .055)
            if detail:
                for angle in (47, 95, 139):
                    t = math.radians(angle)
                    point = (side*1.290,y+math.cos(t)*.59,.57+math.sin(t)*.59)
                    fender.tube(point, (point[0]+side*.014,point[1],point[2]),.014,"Alloy",5)
            emit("Fender_"+axle_name+side_name, fender, root)
            emit("ArchLiner_"+axle_name+side_name, trim, root, (side,0,0))


def wheel_renderers(pivots, emit, detail, collection):
    tire = Part()
    segments = 16 if detail else 12

    def lathe(part, profile, slot):
        rings = [[(x,r*math.cos(TAU*i/segments),r*math.sin(TAU*i/segments))
                  for i in range(segments)] for x,r in profile]
        part.strip(rings + rings[:1], slot)

    crown = .475 if detail else .495
    tire_profile = [(-.209,.265),(-.213,.368),(-.179,.441),(-.119,crown),(.117,crown),
                    (.184,.444),(.219,.376),(.218,.265),(.160,.251),(-.148,.251)]
    if not detail:
        tire_profile = [tire_profile[i] for i in (0,1,3,4,6,7,9)]
    lathe(tire, tire_profile, "Rubber")
    if detail:
        for i in range(segments):
            angle = TAU*i/segments
            for j, x in enumerate((-.133,0,.133)):
                if j == 1 and i % 2:
                    continue
                theta = angle + (j-1)*(.071 if i % 2 else -.071)
                width = .107 if j != 1 else .137
                points = [(x-width*.5,theta-.104),(x+width*.5,theta-.095),
                          (x+width*.46,theta+.087),(x-width*.44,theta+.109)]
                rings = [[(a, r*math.cos(t), r*math.sin(t)) for a,t in points]
                         for r in ((.449,.474) if j != 1 else (.463,.495))]
                tread_faces = [(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
                tire.add(rings[0]+rings[1],tread_faces,"Tread")
    rim = Part()
    rim_profile = [(-.195,.248),(.158,.248),(.190,.266),(.219,.274),(.237,.266),
                   (.237,.239),(.218,.227),(.132,.195),(-.195,.189)]
    if not detail:
        rim_profile = [rim_profile[i] for i in (0,3,5,7,8)]
    lathe(rim, rim_profile, "Alloy")
    if detail:
        rim.tube((-.175,0,0),(.132,0,0),.196,"Steel",segments)
    else:
        rim.sheet([(.133,.196*math.cos(TAU*i/segments),.196*math.sin(TAU*i/segments))
                   for i in range(segments)],"Steel")
    rim.tube((.129,0,0),(.230,0,0),.087,"Alloy",10 if detail else 6)
    for i in range(5):
        angle = TAU*i/5
        y,z = math.cos(angle)*.104,math.sin(angle)*.104
        if detail:
            rim.tube((.132,y,z),(.153,y,z),.019,"Steel",6)
            rim.tube((.141,y*1.51,z*1.51),(.149,y*1.51,z*1.51),.027,"Trim",7)
        if detail:
            rim.tube((.15,y*.60,z*.60),(.162,y*2.02,z*2.02),.022,"Alloy",5)
    meshes = {}
    for key, part in (("Tire",tire),("Rim",rim)):
        for name,pivot in pivots.items():
            if key not in meshes:
                obj = emit(key+"_"+name, part, pivot)
                meshes[key] = obj.data
            else:
                suffix = "_LOD0" if detail else "_LOD1"
                obj = bpy.data.objects.new(key+"_"+name+suffix, meshes[key])
                collection.objects.link(obj)
                obj.parent = pivot
            if name.endswith("Left"):
                obj.rotation_euler.z = math.pi


def lamp(housing, lens, x, y, z, radius, direction, material, sides):
    profile = ((-.078,.99),(.020,1.07),(.043,1.07),(.043,.85))
    rings = [[(x + radius*r*math.cos(TAU*i/sides),y+d*direction,
               z + radius*r*math.sin(TAU*i/sides)) for i in range(sides)] for d,r in profile]
    housing.sheet(rings[0],"Steel")
    housing.strip(rings[:2],"Steel")
    housing.strip(rings[1:],"Alloy")
    front = [(x+radius*.86*math.cos(TAU*i/sides),y+.055*direction,
              z+radius*.86*math.sin(TAU*i/sides)) for i in range(sides)]
    lens.strip([rings[-1],front],material)
    lens.sheet(front,material)


def bumpers_and_lamps(root, emit, detail):
    front, skid, rack, rear = Part(), Part(), Part(), Part()
    front.box((0,1.887,.738),(1.46,.239,.179),"Steel",.066)
    front.box((0,1.968,.854),(.48,.115,.112),"Trim",.042)
    for x in (-.24,.24):
        front.box((x,2.012,.838),(.05,.040,.096),"Alloy",.012)
    front.tube((-.7,1.982,.775),(.7,1.982,.775),.041,"Steel",7)
    rear.box((0,-1.94,.759),(1.46,.206,.15),"Steel",.088)
    rear.path([(-.78,-1.83,.833),(-.66,-2.01,.825),(.66,-2.01,.825),(.78,-1.83,.833)],
              .039,"Steel",7)
    rear.box((0,-2.047,.805),(.37,.027,.099),"Trim",.014)
    rear.box((0,-2.063,.809),(.26,.018,.068),"Alloy",.009)
    for side in (-1,1):
        rack.path([(side*.62,.28,2.062),(side*.535,.223,2.265),(side*.562,-.628,2.299),
                   (side*.60,-.944,2.241),(side*.685,-1.469,1.657)],
                  .036,"Steel",7 if detail else 5)
        rack.path([(side*.685,-1.469,1.657),(side*.697,-1.493,1.478),
                   (side*.652,-1.490,1.354)],.036,"Steel",6 if detail else 5)
        rack.box((side*.651,-1.484,1.366),(.133,.166,.071),"Steel",.025)
        rear.box((side*.59,-1.832,1.028),(.305,.115,.124),"Trim",.04)
    for y,z in ((.215,2.27),(-.54,2.30),(-.89,2.25)):
        rack.tube((-.551,y,z),(.551,y,z),.034,"Steel",8 if detail else 6)

    # Folded gold sump plate with modeled cooling ports.
    def plate_point(x, t):
        return (x*(1-.22*t), 2.132-.325*t, .755-.350*t)

    if detail:
        for i in range(6):
            for j in range(2):
                left, right = (i-3)*.192,(i-2)*.192
                top,bottom = j*.42+.06,(j+1)*.42+.06
                outer = [(left,top),((left+right)/2,top),(right,top),(right,(top+bottom)/2),
                         (right,bottom),((left+right)/2,bottom),(left,bottom),(left,(top+bottom)/2)]
                center = ((left+right)/2,(top+bottom)/2)
                if j == 1 and i in (1, 4):
                    skid.sheet([plate_point(*p) for p in outer],"Gold")
                    continue
                hole = [(center[0] + (x-center[0])*sx,center[1] + (t-center[1])*st)
                        for (x,t),(sx,st) in zip(outer,[(.53,.55),(1,.65),(.53,.55),(.61,1),
                                                       (.53,.55),(1,.65),(.53,.55),(.61,1)])]
                perimeter = [plate_point(*p) for p in hole]
                skid.frame([plate_point(*p) for p in outer],perimeter,"Gold")
                skid.frame(perimeter,[(x,y-.028,z+.012) for x,y,z in perimeter],"Steel")
        for a,b in ((0,.06),(.90,1)):
            skid.sheet([plate_point(x,t) for x,t in ((-.576,a),(.576,a),(.576,b),(-.576,b))],"Gold")
    else:
        skid.sheet([plate_point(x,t) for x,t in ((-.576,0),(.576,0),(.576,1),(-.576,1))],"Gold")
    for side in (-1,1):
        a,b = (Vector(plate_point(side*.576,t)) for t in (0,1))
        skid.sheet([a,a+Vector((side*.11,-.10,.034)),b+Vector((side*.10,-.16,.057)),b],"Gold")
        if detail:
            for t in (.05,.89):
                x,y,z = plate_point(side*.54,t)
                skid.tube((x,y,z),(x,y+.017,z-.019),.028,"Alloy",7)
    emit("Front_Bumper",front,root)
    emit("Front_SkidPlate",skid,root,(0,1,-1))
    emit("Rear_Bumper",rear,root)
    emit("Roof_LightRack",rack,root)

    sides = 10 if detail else 7
    for name,x,y,z,r in (
        ("Headlight_Left",-.653,1.688,1.081,.140),("Headlight_Right",.653,1.688,1.081,.140),
        ("BumperLamp_Left",-.337,2.038,.911,.109),("BumperLamp_Right",.337,2.038,.911,.109),
        ("RoofLamp_Left",-.305,.269,2.417,.134),("RoofLamp_Center",0,.269,2.417,.134),
        ("RoofLamp_Right",.305,.269,2.417,.134),
    ):
        housing,lens = Part(),Part()
        lamp(housing,lens,x,y,z,r,1,"Headlight",sides)
        if name.startswith("Roof"):
            housing.box((x,y-.041,z-.136),(.122,.107,.052),"Steel",.022)
        emit(name+"_Housing",housing,root)
        emit(name+"_Lens",lens,root)
    for side, name in ((-1,"Left"),(1,"Right")):
        markers, shell = Part(),Part()
        for x,y,z in ((side*.59,2.003,.735),(side*.747,1.68,.911)):
            shell.box((x,y-.012,z),(.108,.038,.059),"Trim",.011)
            markers.box((x,y+.009,z),(.075,.016,.032),"Marker",.009)
        emit("Marker_"+name+"_Housing",shell,root)
        emit("Marker_"+name+"_Lens",markers,root)
        tail, reverse = Part(),Part()
        tail.box((side*.621,-1.899,1.043),(.183,.036,.077),"TailLight",.018)
        reverse.box((side*.497,-1.901,1.044),(.045,.035,.065),"Reverse",.010)
        emit("TailLight_"+name+"_Lens",tail,root)
        emit("ReverseLight_"+name+"_Lens",reverse,root)


def interior_and_chassis(root, emit, detail):
    cabin = Part()
    cabin.box((0,.501,1.305),(1.441,.242,.233),"Trim",.065)
    cabin.box((0,.34,1.245),(.344,.143,.276),"Steel",.052)
    cabin.box((0,-.266,.832),(.222,1.089,.268),"Trim",.055)
    cabin.box((0,-.943,.969),(1.371,.18,.40),"Trim",.052)
    for side in (-1,1):
        x=side*.374
        cabin.box((x,-.317,.864),(.448,.544,.158),"Seat",.061)
        cabin.box((x,-.265,.948),(.307,.399,.055),"Insert",.05)
        back = [(x+dx,y,z) for dx,y,z in ((-.210,-.514,.872),(.210,-.514,.872),
                 (.209,-.626,1.41),(.124,-.664,1.574),(-.124,-.664,1.574),(-.209,-.626,1.41))]
        panel(cabin,back,"Seat",(0,-.131,0))
        middle = [(x+dx,y,z) for dx,y,z in ((-.112,-.508,.935),(.112,-.508,.935),
                                            (.104,-.613,1.405),(-.104,-.613,1.405))]
        panel(cabin,middle,"Insert",(0,-.02,0))
        if detail:
            for dx in (-.107,.103):
                cabin.tube((x+dx,-.624,1.442),(x+dx,-.31,.952),.016,"Trim",5)
    cabin.tube((-.370,.44,1.217),(-.372,.224,1.349),.030,"Steel",7)
    steer = Part()
    wheel_center = Vector((-.372,.216,1.350))
    vertical = Vector((0,.42,.907))
    wheel_steps = 12 if detail else 8
    wheel_points = [tuple(wheel_center+Vector((.159*math.cos(TAU*i/wheel_steps),0,0)) +
                          vertical*(.159*math.sin(TAU*i/wheel_steps))) for i in range(wheel_steps+1)]
    steer.path(wheel_points,.018,"Trim",6 if detail else 4)
    for index in (0,wheel_steps//2,3*wheel_steps//4):
        steer.tube(tuple(wheel_center),wheel_points[index],.021,"Steel",5)
    steer.tube((-.372,.255,1.34),(-.372,.183,1.363),.056,"Trim",9)
    emit("Steering_Wheel",steer,root)
    cabin.tube((0,.124,.937),(0,.059,1.09),.015,"Steel",6)
    cabin.tube((0,.059,1.067),(0,.045,1.118),.034,"Trim",8)
    if detail:
        for x,r in ((-.37,.064),(-.24,.04),(-.486,.04)):
            cabin.tube((x,.398,1.358),(x,.370,1.360),r,"Alloy",10)
            cabin.tube((x,.371,1.36),(x,.362,1.36),r*.84,"Trim",10)
            cabin.tube((x,.361,1.351),(x+r*.30,.361,1.384),.006,"Cream",4)
    emit("Cabin_Seats_Dashboard",cabin,root)

    underside = Part()
    skid = [(-.468,-1.35,.487),(.468,-1.35,.487),(.551,-.540,.468),(.497,.809,.47),
            (.350,1.495,.508),(-.350,1.495,.508),(-.497,.809,.47),(-.551,-.540,.468)]
    panel(underside,skid,"Steel",(0,0,.074))
    underside.box((0,-1.193,.552),(.566,.666,.268),"Steel",.076)
    underside.box((0,.375,.531),(.59,.795,.145),"Trim",.075)
    for y in (-1.17,1.14):
        underside.tube((-.70,y,.524),(.70,y,.524),.054,"Steel",7)
        for side in (-1,1):
            underside.tube((side*.57,y,.514),(side*.99,y,.495),.036,"Steel",7)
            for dy in (-.177,.177):
                underside.tube((side*.59,y+dy,.591),(side*.986,y,.501),.028,"Steel",6)
            underside.tube((side*.864,y,.479),(side*.714,y,.886),.047,"Steel",7)
            if detail:
                points = []
                for i in range(17):
                    t = i/16
                    angle = TAU*3*t
                    points.append((side*(.841-.107*t)+.055*math.cos(angle),
                                   y+.052*math.sin(angle),.524+.302*t))
                underside.path(points,.012,"Gold",4)
    emit("Underbody_Suspension",underside,root)

    exhaust = Part()
    exhaust.path([(.286,-.64,.527),(.461,-1.153,.526),(.459,-1.59,.489),
                  (.528,-1.885,.61),(.532,-2.007,.636)],.039,"Steel",8 if detail else 6)
    exhaust.tube((.446,-1.19,.525),(.462,-1.53,.490),.078,"Steel",9 if detail else 6)
    exhaust.tube((.532,-1.984,.635),(.532,-2.041,.641),.059,"Alloy",10 if detail else 6)
    exhaust.tube((.532,-2.038,.641),(.532,-2.044,.642),.044,"Trim",10 if detail else 6)
    emit("Exhaust",exhaust,root)

    cargo = Part()
    cargo.box((.405,-1.645,1.411),(.29,.263,.323),"Amber",.045)
    cargo.box((.406,-1.648,1.572),(.278,.243,.035),"Amber",.037)
    cargo.path([(.327,-1.644,1.56),(.342,-1.638,1.630),(.476,-1.638,1.630),
                (.49,-1.644,1.560)],.023,"Amber",6)
    cargo.tube((.479,-1.731,1.560),(.479,-1.738,1.601),.037,"Trim",8)
    cargo.box((.406,-1.782,1.414),(.058,.025,.267),"Steel",.012)
    emit("Rear_FuelCan",cargo,root)


def make_vehicle(scene, materials):
    source = child_collection("SOURCE_ASSETS",scene.collection)
    exports = child_collection("EXPORT_ASSETS",scene.collection)
    asset = child_collection(ID,exports)
    # The source collection and export collection share the same editable asset.
    source.children.link(asset)
    lods = child_collection("LOD_VARIANTS",asset)
    proxy_collection = child_collection("COLLIDER_PROXIES",asset)
    root = node("Buggy_Rig",asset)
    wheels = {name:node("Wheel_"+name,asset,root,point) for name,point in WHEELS.items()}
    doors_by_side = {name:node("Door_"+name+"_Hinge",asset,root,(s*.817,.580,1.22))
                     for s,name in ((-1,"Left"),(1,"Right"))}
    for detail, collection, suffix in ((True,asset,"_LOD0"),(False,lods,"_LOD1")):
        def emit(name, part, parent, normals=None):
            if parent in doors_by_side.values():
                part.vertices = [tuple(Vector(point)-parent.location) for point in part.vertices]
            return part.build(name+suffix,parent,collection,materials,normals)

        shell(root,emit,detail)
        doors(root,doors_by_side,emit,detail)
        fenders(root,emit,detail)
        wheel_renderers(wheels,emit,detail,collection)
        bumpers_and_lamps(root,emit,detail)
        interior_and_chassis(root,emit,detail)

    for name, center, size in (
        ("Chassis",(0,0,.728),(1.45,2.63,.32)),
        ("Cabin",(0,-.294,1.341),(1.42,1.619,.90)),
        ("Nose",(0,1.50,.872),(1.16,.72,.34)),
        ("Tail",(0,-1.545,.883),(1.24,.78,.31)),
    ):
        proxy = Part()
        proxy.box(center,size,"Trim")
        obj = proxy.build("COL_"+name,root,proxy_collection,materials)
        obj.display_type = "WIRE"
        obj.hide_render = True
        obj.hide_set(True)
    for obj in lods.objects:
        obj.hide_render = True
    scene.view_layers[0].update()
    return root, lods


def point_at(obj, point):
    obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z","Y").to_euler()


def make_studio(scene):
    studio = child_collection("SHOWCASE_STUDIO",scene.collection)
    ground = bpy.data.meshes.new("Studio_Ground")
    ground.from_pydata([(-200,-200,-.012),(200,-200,-.012),(200,200,-.012),(-200,200,-.012)],
                       [],[(0,1,2,3)])
    floor = bpy.data.objects.new("Studio_Ground",ground)
    studio.objects.link(floor)
    material = bpy.data.materials.new("M_Studio_WarmSlate")
    material.diffuse_color = (.105,.093,.090,1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = material.diffuse_color
    shader.inputs["Roughness"].default_value = .86
    ground.materials.append(material)

    def area(name, location, energy, size, color):
        data = bpy.data.lights.new(name,"AREA")
        data.energy,data.shape,data.size,data.color = energy,"DISK",size,color
        obj = bpy.data.objects.new(name,data)
        studio.objects.link(obj)
        obj.location = location
        point_at(obj,(0,0,1))

    area("Key", (3.4,4.5,7.6), 1475, 5, (1,.90,.79))
    area("Fill", (-5,2.8,4.0), 950, 5.0, (.75,.85,1))
    area("Rim", (1.2,-5.1,6.6), 1725, 4.4, (1,.94,.83))
    scene.world = bpy.data.worlds.new("Buggy_Studio")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes.get("Background").inputs["Color"].default_value = (.25,.265,.28,1)
    scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value = .41

    camera_data = bpy.data.cameras.new("Inspect")
    camera = bpy.data.objects.new("Inspect",camera_data)
    studio.objects.link(camera)
    camera_data.type = "ORTHO"
    scene.camera = camera
    aim_camera(scene,"Front")
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 36
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 1024
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    return studio


VIEWS = {
    "Front": ((-5.65,7.2,3.38),(0,.10,1.14),5.38),
    "Rear": ((-5.55,-6.8,3.75),(0,-.05,1.18),5.42),
    "Cabin": ((-6.4,2.2,2.64),(0,.02,1.34),4.8),
    "Elevated": ((4.9,7.0,7.8),(0,0,1),6.14),
    "Underbody": ((5.6,7.1,-3.46),(0,0,.96),5.72),
}


def aim_camera(scene, view):
    location, target, width = VIEWS[view]
    scene.camera.location = location
    scene.camera.data.ortho_scale = width
    point_at(scene.camera,target)


def render(scene, views):
    RENDERS.mkdir(parents=True,exist_ok=True)
    lods = bpy.data.collections["LOD_VARIANTS"]
    asset = bpy.data.collections[ID]
    is_mesh_lod = [obj for obj in asset.objects if obj.name.endswith("_LOD0")]
    for view in views:
        camera_view = "Front" if view == "LOD1" else view
        aim_camera(scene,camera_view)
        scene.render.resolution_percentage = 82 if view in ("Underbody","Cabin","LOD1") else 100
        scene.render.filepath = str(RENDERS/f"{ID}_{view}.png")
        bpy.data.objects["Studio_Ground"].hide_render = view == "Underbody"
        bpy.data.objects["Fill"].location.z = -3 if view == "Underbody" else 4
        point_at(bpy.data.objects["Fill"], (0,0,.7))
        right = bpy.data.objects["Door_Right_Hinge"]
        left = bpy.data.objects["Door_Left_Hinge"]
        left.rotation_euler.z = math.radians(-56) if view == "Cabin" else 0
        right.rotation_euler.z = math.radians(41) if view == "Cabin" else 0
        for obj in is_mesh_lod:
            obj.hide_render = view == "LOD1"
        for obj in lods.objects:
            obj.hide_render = view != "LOD1"
        bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--render", nargs="*", choices=(*VIEWS,"LOD1"))
    parser.add_argument("--render-only",action="store_true")
    parser.add_argument("--replace",action="store_true")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    if args.render_only:
        bpy.ops.wm.open_mainfile(filepath=str(ASSET))
        render(bpy.context.scene,args.render or VIEWS)
        return
    if (ASSET.exists() or ATLAS.exists()) and not args.replace:
        raise FileExistsError("The buggy source or texture already exists. Preserve any authored edits.")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = ID
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1
    make_atlas(ATLAS)
    materials = make_materials()
    make_vehicle(scene,materials)
    make_studio(scene)
    # Display a clean, textured LOD0 model when the native file opens.
    for obj in bpy.data.collections["LOD_VARIANTS"].objects:
        obj.hide_set(True)
    for obj in bpy.data.collections["SHOWCASE_STUDIO"].objects:
        obj.hide_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                region = area.spaces.active.region_3d
                region.view_location = (0,0,1.1)
                region.view_rotation = scene.camera.rotation_euler.to_quaternion()
                region.view_distance = 6.3
                region.view_perspective = "ORTHO"
                area.spaces.active.shading.color_type = "MATERIAL"
                area.spaces.active.overlay.show_floor = False
                area.spaces.active.overlay.show_extras = False
    ASSET.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(ASSET),relative_remap=False)
    if args.render is not None:
        render(scene,args.render or VIEWS)


if __name__ == "__main__":
    main()
