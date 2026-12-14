"""Author and inspect the original Modern Rally Coupe from its two reference sheets."""
import argparse
import bmesh
import bpy
import json
import math
import os
from pathlib import Path
import sys
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
ID = "Vehicle_ModernRallyCoupe_01"
FAMILY = "ModernRallyCoupe"
RADIUS = .3747  # 0.2032 m bead radius + .245 m * .70
HUB = RADIUS
options = argparse.ArgumentParser(description=__doc__)
options.add_argument("--output", type=Path, required=True)
options.add_argument("--renders", type=Path, required=True)
options.add_argument("--review", choices=("draft", "full"), default="draft")
args = options.parse_args(sys.argv[sys.argv.index("--") + 1:])
scene = bpy.context.scene
for previous in list(bpy.data.objects):
    bpy.data.objects.remove(previous, do_unlink=True)

def collection(name, parent):
    result = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if result.name not in parent.children:
        parent.children.link(result)
    return result

source = collection("SOURCE_ASSETS", scene.collection)
export = collection("EXPORT_ASSETS", scene.collection)
asset = collection(ID, source)
export.children.link(asset)
panels = collection("01_Body_Panels", asset)
cabin = collection("02_Glazing_and_Cabin", asset)
fascias = collection("03_Fascias_and_Lighting", asset)
aero = collection("04_Aero_and_External_Hardware", asset)
running = collection("05_Wheels_and_Suspension", asset)
floor = collection("06_Underbody", asset)
lods = collection("LOD_VARIANTS", asset)
colliders = collection("COLLIDER_PROXIES", asset)
studio = collection("INSPECTION_STUDIO", scene.collection)

def material(label, srgb, roughness, metal=0, opacity=1, emission=0):
    name = f"M_{FAMILY}_{label}"
    mat = bpy.data.materials.new(name)
    def to_linear(value):
        return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4
    values = tuple(to_linear(int(srgb[i:i + 2], 16) / 255) for i in (0, 2, 4))
    mat.diffuse_color = (*values, opacity)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*values, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metal
    if opacity != 1:
        shader.inputs["Alpha"].default_value = opacity
        mat.surface_render_method = "DITHERED"
    if emission:
        shader.inputs["Emission Color"].default_value = (*values, 1)
        shader.inputs["Emission Strength"].default_value = emission
    entry = {"baseColor": f"#{srgb}{round(opacity * 255):02x}", "finish": {
        "surface": "Transparent" if opacity != 1 else "Opaque", "smoothness": 1 - roughness,
        "metallic": metal, "emission": emission}}
    return mat, entry

definitions = {
    "TestPaint": ("B7B9BC", .34, .10), "Trim": ("363B43", .52, .06),
    "Rubber": ("303237", .68), "Intake": ("1A1E24", .58),
    "Alloy": ("79818C", .33, .52), "Machined": ("B0B5BA", .35, .64),
    "Cabin": ("42464C", .63), "Seat": ("555962", .71),
    "Glass": ("91A3B0", .22, .0, .12), "Lamp": ("CBD4DF", .27, .12),
    "DRL": ("E6EFF7", .27, .0, 1, .65), "Tail": ("A23035", .32, .0, 1, .38),
}
materials = {}
specs = {}
for label, values in definitions.items():
    mat, spec = material(label, *values)
    materials[label] = mat
    specs[mat.name] = spec

texture_relative = f"Blender/Textures/Vehicles/{FAMILY}/T_{FAMILY}_TestPaint.png"
texture = ROOT / texture_relative
if not texture.exists():
    flat = bpy.data.images.new(texture.stem, width=16, height=16, alpha=False)
    color = materials["TestPaint"].diffuse_color
    flat.pixels = tuple(color) * 256
    flat.filepath_raw = str(texture)
    flat.file_format = "PNG"
    flat.save()
    bpy.data.images.remove(flat)
flat = bpy.data.images.load(str(texture), check_existing=True)
paint = materials["TestPaint"]
paint_image = paint.node_tree.nodes.new("ShaderNodeTexImage")
paint_image.name = "Plain test paint"
paint_image.image = flat
paint.node_tree.links.new(paint_image.outputs["Color"], paint.node_tree.nodes.get("Principled BSDF").inputs["Base Color"])
specs[paint.name].update(baseColor="#FFFFFFFF", unityBaseTexturePath=f"Assets/TezzRally/Art/Textures/Vehicles/{FAMILY}/{texture.name}")

def anchor(name, group, parent=None, pivot=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    group.objects.link(obj)
    obj.empty_display_size = .09
    obj.empty_display_type = "PLAIN_AXES"
    obj.parent = parent
    origin = parent.matrix_world.translation if parent else Vector()
    obj.location = Vector(pivot) - origin
    bpy.context.view_layer.update()
    return obj

root = anchor(ID, asset)
visual = anchor("Chassis", asset, root)

def mesh(name, points, faces, finish, group, parent=visual, pivot=None, smooth=False, uv_axes=None):
    origin = Vector(pivot) if pivot is not None else (parent.matrix_world.translation.copy() if parent else Vector())
    data = bpy.data.meshes.new(name)
    data.from_pydata([Vector(point) - origin for point in points], [], faces)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    uv = data.uv_layers.new(name="UVMap")
    for face in data.polygons:
        face.use_smooth = smooth
        normal = face.normal
        axis = max(range(3), key=lambda index: abs(normal[index]))
        u, v = uv_axes or ((1, 2), (0, 2), (0, 1))[axis]
        direction = -1 if normal[axis] < 0 and uv_axes is None else 1
        for loop in face.loop_indices:
            point = data.vertices[data.loops[loop].vertex_index].co
            uv.data[loop].uv = (direction * point[u] / 4.5 + .5, point[v] / 4.5 + .5)
    obj = bpy.data.objects.new(name, data)
    group.objects.link(obj)
    obj.parent = parent
    obj.location = origin - (parent.matrix_world.translation if parent else Vector())
    obj.data.materials.append(materials[finish] if isinstance(finish, str) else finish)
    return obj

def skin(name, rows, depth, finish, group, parent=visual, uv_axes=None, smooth=False):
    columns = len(rows[0])
    count = len(rows) * columns
    points = [point for row in rows for point in row]
    faces = []
    for row in range(len(rows) - 1):
        for column in range(columns - 1):
            index = row * columns + column
            faces.append((index, index + 1, index + 1 + columns, index + columns))
    border = (list(range(columns)) + list(range(2 * columns - 1, count, columns))
              + list(range(count - 2, count - columns - 1, -1))
              + list(range(count - 2 * columns, 0, -columns)))
    solid = faces + [tuple(index + count for index in reversed(face)) for face in faces]
    for start, end in zip(border, border[1:] + border[:1]):
        solid.append((start, start + count, end + count, end))
    return mesh(name, points + [Vector(point) + Vector(depth) for point in points], solid,
                finish, group, parent, uv_axes=uv_axes, smooth=smooth)

def prism(name, outline, depth, finish, group, parent=visual, bevel=0, uv_axes=None):
    count = len(outline)
    faces = [tuple(range(count)), tuple(range(count, count * 2))]
    faces.extend((i, (i + 1) % count, (i + 1) % count + count, i + count) for i in range(count))
    obj = mesh(name, outline + [Vector(p) + Vector(depth) for p in outline], faces,
               finish, group, parent, uv_axes=uv_axes)
    if bevel:
        roundover = obj.modifiers.new("Edge radius", "BEVEL")
        roundover.width = bevel
        roundover.segments = 1
    return obj

def rail(name, loops, finish, group, parent=visual, closed=False, smooth=False):
    length = len(loops[0])
    face_list = []
    sections = len(loops) if closed else len(loops) - 1
    for index in range(sections):
        start = index * length
        following = (index + 1) % len(loops) * length
        face_list.extend((start + k, start + (k+1) % length, following + (k+1) % length, following + k)
                         for k in range(length))
    if not closed:
        face_list.extend([tuple(range(length)), tuple(range(sections * length, (sections + 1) * length))])
    return mesh(name, [point for loop in loops for point in loop], face_list, finish, group, parent, smooth=smooth)

def box(name, center, size, finish, group, parent=visual, bevel=0):
    x,y,z = center
    a,b,c = (value / 2 for value in size)
    return prism(name, [(x-a,y-b,z+c),(x+a,y-b,z+c),(x+a,y+b,z+c),(x-a,y+b,z+c)],
                (0,0,-2*c), finish, group, parent, bevel)

def rod(name, start, end, radius, finish, group, parent=visual, sides=8):
    first, last = Vector(start), Vector(end)
    direction = (last - first).normalized()
    axis_a = direction.cross((1, 0, 0) if abs(direction.x) < .9 else (0, 1, 0)).normalized()
    axis_b = direction.cross(axis_a)
    ring = [radius * (axis_a * math.cos(angle) + axis_b * math.sin(angle))
            for angle in (math.tau * n / sides for n in range(sides))]
    return rail(name, [[base + offset for offset in ring] for base in (first, last)], finish, group, parent)

def lerp(a, b, t):
    return a + (b - a) * t

def sample(y, stations):
    for a, b in zip(stations, stations[1:]):
        if y <= b[0]:
            t = min(1, max(0, (y-a[0])/(b[0]-a[0])))
            return tuple(lerp(left, right, t) for left, right in zip(a[1:], b[1:]))
    return stations[-1][1:]

# The body-side shoulder controls the ends of all the adjoining hood, roof and deck cross-sections.
shoulder = [
    (-2.19,.76,.84),(-2.05,.86,.94),(-1.83,.91,.985),(-1.54,.957,1.022),
    (-1.30,.961,1.047),(-1.06,.941,1.053),(-.74,.903,1.047),(-.55,.882,1.027),
    (-.24,.858,1.001),(.24,.866,.994),(.60,.886,.990),(.80,.918,.981),
    (1.05,.954,.978),(1.30,.963,.942),(1.50,.951,.908),(1.75,.919,.855),
    (1.96,.881,.793),(2.09,.837,.748),(2.165,.747,.721),
]
body_break = [-2.19,-1.90,-.745,-.730,.676,.691,.796,1.93,2.165]
arch_r = .437

def lower_z(y):
    difference = min(abs(y - 1.30), abs(y + 1.30))
    opening = HUB + math.sqrt(max(0, arch_r**2 - difference**2)) if difference < arch_r else .385
    return max(.387, opening)

def flank(x_sign, y):
    width, top = sample(y, shoulder)
    bottom = lower_z(y)
    return [(x_sign*(width+dx), y, lerp(bottom, top, t))
            for dx,t in ((-.091,0),(-.027,.23),(.012,.48),(.013,.75),(0,1))]

def stations_between(start, end, extra):
    return sorted({start, end} | {round(value, 6) for value in extra if start < value < end})

arch_samples = [center + arch_r * math.cos(math.pi * j / 16)
                for center in (-1.30,1.30) for j in range(17)]
body_samples = [section[0] for section in shoulder] + arch_samples
for side, label in ((-1,"L"),(1,"R")):
    hinge = anchor(f"Door_{label}_Hinge", panels, visual, (side*.84,.688,.76))
    for name, start, end, parent in [
        ("RearQuarter",-2.010,-.745,visual),("Door",-.730,.676,hinge),("FrontFender",.691,1.963,visual)]:
        points = stations_between(start,end,body_samples)
        skin(f"{name}_{label}", [flank(side,y) for y in points], (-side*.023,0,0), "TestPaint",
             panels, parent, uv_axes=(1,2))
    prism(f"SideSkirt_{label}", [(side*x,y,z) for x,y,z in
            [(.876,-.87,.405),(.918,-.63,.448),(.897,.53,.454),(.91,.82,.39),
             (.89,.69,.348),(.897,-.66,.342)]], (-side*.085,0,.018), "Trim", panels)
    prism(f"DoorHandle_{label}", [(side*x,y,z) for x,y,z in
            [(.895,-.60,.967),(.887,-.455,.954),(.884,-.448,.929),(.898,-.597,.938)]],
            (-side*.023,0,0),"Trim",panels,hinge,bevel=.003)
    for y,axle_name in ((1.30,"Front"),(-1.30,"Rear")):
        angles = [math.radians(-5 + index*190/14) for index in range(15)]
        def flare_point(angle, radius, x):
            return (side*x, y + radius * math.cos(angle), HUB + radius * math.sin(angle))
        ring = [[flare_point(angle,radius,x) for radius,x in
                 ((.442,1.009),(.454,1.030),(.505,1.014),(.530,.956),(.539,.915),(.450,.923))]
                for angle in angles]
        rail(f"{axle_name}_ArchFlare_{label}", ring, "Trim", panels)
        liner = [[flare_point(angle,.439,1.004),flare_point(angle,.445,.670)] for angle in angles]
        skin(f"{axle_name}_Wheelhouse_Liner_{label}", liner, (0,0,.008), "Intake", panels)
        if axle_name == "Rear":
            box(f"Rear_Mudflap_{label}", (side*.888,y-.450,.265), (.225,.028,.236), "Rubber", panels, bevel=.012)

def horizontal_panel(name, rows, material_id="TestPaint", group=panels, depth=.016):
    return skin(name, rows, (0,0,-depth), material_id, group, uv_axes=(0,1))

# Bonnet crown, front shoulder drops and deck are attached to the same flank offsets.
deck_profile = [
    (.70,.992,1.029),(.83,.981,1.031),(1.03,.979,1.027),(1.29,.943,.986),
    (1.51,.904,.936),(1.74,.858,.872),(1.96,.790,.801),(2.087,.750,.756),(2.169,.722,.736)]
def hood_row(y):
    shoulder_width, _ = sample(y,shoulder)
    inset, = sample(y,[(.70,0),(1.6,.016),(1.74,.091),(1.96,.273),(2.169,.313)])
    width = shoulder_width-inset
    edge,crown = sample(y,deck_profile)
    return [(width * u, y + .03 * (1-abs(u)) * max(0,(y-1.6)/.57),
             lerp(crown,edge,abs(u)**1.7))
            for u in (-1,-.82,-.58,-.32,0,.32,.58,.82,1)]
horizontal_panel("Bonnet_Shell", [hood_row(y) for y,_,_ in deck_profile])
deck_rear = [(-2.19,.846),(-2.05,.949),(-1.85,.994),(-1.62,1.03),(-1.42,1.076),(-1.31,1.09)]
horizontal_panel("Rear_Deck_and_Hatch", [[(u*(sample(y,shoulder)[0]-sample(y,[(-2.19,.285),(-2.05,.265),(-1.85,.122),(-1.64,0)])[0]),y,z + .024*(1-u*u))
                 for u in (-1,-.76,-.4,0,.4,.76,1)] for y,z in deck_rear])

def duct(name, z, y, half_width, length, group):
    front, rear = y + length/2, y - length/2
    outer = [[(-half_width*.92,front,z-.055),(-half_width*.81,front,z+.035),
              (half_width*.81,front,z+.035),(half_width*.92,front,z-.055)],
             [(-half_width,rear,z-.044),(-half_width*.86,rear,z+.021),
              (half_width*.86,rear,z+.021),(half_width,rear,z-.044)]]
    skin(name + "_Fairing", outer, (0,-.012,-.014), "TestPaint", group)
    outline = [(-half_width*.77,front+.001,z-.034),(-half_width*.69,front+.001,z+.014),
               (half_width*.69,front+.001,z+.014),(half_width*.77,front+.001,z-.034)]
    prism(name + "_DarkInlet", outline, (0,-.022,0), "Intake", group, bevel=.003)
duct("Bonnet_Scoop",1.025,1.11,.292,.48,aero)

# Cabin cross-sections stop at the window rubber and keep the rear hatch visibly raked.
cowl_y, cowl_z = .685,1.018
front_roof = [(-.588,.090,1.418),(-.41,.106,1.446),(0,.111,1.455),(.41,.106,1.446),(.588,.090,1.418)]
rear_roof = [(-.576,-.643,1.375),(-.41,-.682,1.408),(0,-.695,1.420),(.41,-.682,1.408),(.576,-.643,1.375)]
roof_rows = [front_roof, [tuple(lerp(a,b,.45)+(.012 if axis==2 else 0) for axis,(a,b) in enumerate(zip(f,r)))
                       for f,r in zip(front_roof,rear_roof)], rear_roof]
horizontal_panel("Roof_PressPanel",roof_rows, group=cabin, depth=.022)
duct("Roof_FreshAirScoop",1.484,-.195,.205,.38,aero)

def windshield(name, top, bottom):
    rows = []
    for t in (0,.25,.5,.75,1):
        rows.append([tuple(lerp(a,b,t) for a,b in zip(upper,lower)) for upper, lower in zip(top,bottom)])
    skin(name+"_Glass",rows,(0,-.009,-.010),"Glass",cabin,uv_axes=(0,2))
    for suffix, band in (("Header",top),("Sill",bottom)):
        skin(name+"_"+suffix,[band,[(x,y + (.017 if suffix=="Header" else -.022),z+.012)
                                    for x,y,z in band]],(0,0,-.015),"Trim",cabin,uv_axes=(0,2))

wind_bottom = [(-.759,cowl_y,cowl_z),(-.47,cowl_y+.025,cowl_z+.007),(0,cowl_y+.032,cowl_z+.012),
               (.47,cowl_y+.025,cowl_z+.007),(.759,cowl_y,cowl_z)]
back_bottom = [(-.779,-1.365,1.081),(-.47,-1.403,1.097),(0,-1.421,1.106),
               (.47,-1.403,1.097),(.779,-1.365,1.081)]
windshield("Windshield",front_roof,wind_bottom)
windshield("Backlight",rear_roof,back_bottom)

for side,label in ((-1,"L"),(1,"R")):
    hinge = bpy.data.objects[f"Door_{label}_Hinge"]
    def body_strap(name, sections):
        skin(f"{name}_{label}", [[(side*x,y,z) for x,y,z in section] for section in sections],
             (0,0,-.018), "TestPaint", panels, uv_axes=(0,1))
    body_strap("Front_Fender_Headlamp_Brow", [
        [(.921,1.574,.888),(.937,1.574,.891)],[(.818,1.743,.858),(.919,1.743,.855)],
        [(.704,1.875,.824),(.905,1.865,.826)],[(.593,1.973,.790),(.878,1.926,.846)]
    ])
    body_strap("Rear_Quarter_Lamp_Shoulder", [
        [(.91,-1.627,1.034),(.945,-1.627,1.014)],[(.788,-1.850,1.008),(.916,-1.849,.987)],
        [(.710,-1.919,.989),(.903,-1.919,.981)],[(.595,-2.034,.962),(.866,-1.983,.978)]
    ])
    body_strap("Cowl_Corner_Closeout", [
        [(.801,.488,1.002),(.849,.488,.996)],[(.760,.649,1.018),(.895,.649,.988)],
        [(.751,.709,1.011),(.905,.709,.988)]])
    body_strap("Hatch_SailPanel_Closeout", [
        [(.794,-1.40,1.075),(.925,-1.40,1.038)],[(.805,-1.262,1.060),(.960,-1.262,1.049)],
        [(.851,-1.060,1.044),(.941,-1.060,1.052)],[(.872,-.822,1.031),(.916,-.822,1.05)],
        [(.860,-.710,1.028),(.897,-.710,1.041)]])
    outer = [(.771,.685,1.006),(.600,.094,1.428),(.591,-.344,1.424),
             (.613,-.687,1.391),(.687,-1.014,1.256),(.797,-1.388,1.077),
             (.854,-1.153,1.032),(.864,-.655,1.021),(.843,.302,.994)]
    inner = [(.778,.581,1.037),(.638,.055,1.377),(.629,-.308,1.383),
             (.652,-.653,1.353),(.714,-.942,1.226),(.793,-1.230,1.100),
             (.832,-1.090,1.062),(.836,-.624,1.049),(.822,.260,1.023)]
    def mirrored(poly):
        return [(side*x,y,z) for x,y,z in poly]
    facade = [[outer[i],inner[i],(inner[i][0]-.018,*inner[i][1:]),(outer[i][0]-.028,*outer[i][1:])]
              for i in range(len(outer))]
    rail(f"Cabin_WindowFrame_{label}", [mirrored(section) for section in facade],
         "TestPaint", cabin, closed=True)
    boundary = [(.645,-.552,1.367),(.826,-.515,1.058)]
    front_pane = [inner[0],inner[1],inner[2],boundary[0],boundary[1],inner[-1]]
    quarter_pane = [(.650,-.609,1.36),inner[3],inner[4],inner[5],inner[6],inner[7],(.837,-.577,1.053)]
    for name, outline, parent in (("Door",front_pane,hinge),("Quarter",quarter_pane,visual)):
        middle = Vector(tuple(sum(p[index] for p in outline)/len(outline) for index in range(3)))
        loops = []
        for vertex in outline:
            v = Vector(vertex)
            inset = v.lerp(middle,.055)
            loops.append(mirrored([v,inset,inset+Vector((-.012,0,0)),v+Vector((-.014,0,0))]))
        rail(f"{name}_GlassSeal_{label}", loops, "Trim", cabin, parent, closed=True)
        prism(f"{name}_Glass_{label}",mirrored(outline),(-side*.009,0,0),"Glass",cabin,parent,uv_axes=(1,2))
    prism(f"B_Pillar_{label}",mirrored([boundary[0],(.647,-.610,1.360),(.851,-.578,1.023),boundary[1]]),
          (-side*.023,0,0),"Trim",cabin)
    rod(f"Mirror_Stalk_{label}",(side*.775,.467,1.060),(side*.948,.446,1.111),.023,"Trim",aero,hinge)
    mirror_outline = mirrored([(.905,.439,1.109),(.922,.416,1.161),(.990,.406,1.176),
                               (1.023,.396,1.148),(1.012,.398,1.101),(.936,.420,1.090)])
    prism(f"Mirror_Housing_{label}",mirror_outline,(0,.097,-.018),"TestPaint",aero,hinge,bevel=.012)
    prism(f"Mirror_Insert_{label}",mirrored([(.925,.410,1.111),(.937,.390,1.152),(.989,.384,1.160),
                  (1.007,.381,1.140),(1,.384,1.112),(.949,.397,1.105)]),(0,.010,0),"Machined",aero,hinge)

# The front bumper is a set of real openings with inset rear walls, plus removable lamp units.
def face(name, outline, depth, finish="Trim", group=fascias, bevel=.004):
    return prism(name,outline,(0,depth,0),finish,group,bevel=bevel,uv_axes=(0,2))

face("Fascia_UpperGrille_Brow",[(-.55,2.161,.738),(.55,2.161,.738),
      (.575,2.151,.651),(.43,2.184,.615),(-.43,2.184,.615),(-.575,2.151,.651)],-.045)
face("Fascia_UpperGrille_Recess",[(-.465,2.112,.660),(.465,2.112,.660),
      (.390,2.147,.569),(-.390,2.147,.569)],-.027,"Intake")
face("Fascia_Intake_UpperBridge",[(-.69,2.093,.558),(-.440,2.168,.6),(.440,2.168,.6),
      (.69,2.093,.558),(.612,2.154,.516),(-.612,2.154,.516)],-.067)
face("Fascia_Splitter",[(-.889,2.002,.347),(-.585,2.165,.330),(-.345,2.210,.309),
      (.345,2.210,.309),(.585,2.165,.330),(.889,2.002,.347),(.863,1.978,.294),
      (.550,2.143,.276),(-.550,2.143,.276),(-.863,1.978,.294)],-.128)
face("Fascia_Intake_Backwall",[(-.640,2.001,.525),(.640,2.001,.525),(.510,2.069,.321),
      (-.510,2.069,.321)],-.027,"Intake")
for index in range(6):
    x = (index-2.5)*.153
    face(f"Radiator_Vane_{index:02}",[(x-.014,2.035,.511),(x+.014,2.035,.511),
           (x+.013,2.096,.334),(x-.013,2.096,.334)],-.034,"Alloy",bevel=.001)
for side,label in ((-1,"L"),(1,"R")):
    def mirror(poly):
        return [(side*x,y,z) for x,y,z in poly]
    def lamp_front(outline, offset=0):
        return mirror([(x,2.177-.525*(x-.460)+.30*(z-.685)+offset,z) for x,z in outline])
    housing = [(.417,.703),(.888,.850),(.927,.820),(.872,.714),(.610,.610),(.478,.626)]
    lens = [(.455,.703),(.883,.831),(.902,.814),(.849,.728),(.606,.634),(.504,.646)]
    brow_front = lamp_front([(.567,.758),(.716,.810),(.891,.853)],-.005)
    brow_back = mirror([(.583,1.933,.802),(.724,1.875,.829),(.884,1.859,.830)])
    skin(f"Headlight_{label}_FenderBridge",[brow_back,brow_front],(0,0,-.024),
         "TestPaint",panels,uv_axes=(0,1))
    face(f"Headlight_{label}_Housing",lamp_front(housing),-.078,"Intake",bevel=.006)
    face(f"Headlight_{label}_Lens",lamp_front(lens,.010),-.018,"Trim",bevel=.004)
    face(f"Headlight_{label}_Projector",lamp_front([(.631,.667),(.684,.688),(.709,.740),
          (.681,.734),(.645,.707)],.016),-.009,"Lamp",bevel=.002)
    drl_points = lamp_front([(.490,.704),(.875,.814),(.824,.738),(.610,.650),(.525,.665)],.020)
    for index,(start,end) in enumerate(zip(drl_points,drl_points[1:])):
        rod(f"DRL_{label}_{index}",start,end,.008,"DRL",fascias,sides=6)
    face(f"Bumper_{label}_SculptedBlade",mirror([(.851,1.967,.717),(.600,2.122,.615),(.477,2.155,.593),
         (.547,2.185,.535),(.657,2.149,.393),(.564,2.168,.347),(.748,2.090,.361),
         (.815,2.011,.491),(.892,1.904,.640)]),-.091,"TestPaint",bevel=.009)
    face(f"Bumper_{label}_OuterVent",mirror([(.915,1.852,.681),(.905,1.943,.648),(.796,2.046,.438),
         (.733,2.091,.394),(.881,1.980,.389),(.941,1.876,.549)]),-.069,"Trim")
    for index in range(3):
        z=.438+index*.057
        face(f"BrakeDuct_{label}_{index}",mirror([(.821,2.052,z),(.918,1.923,z+.060),
             (.906,1.916,z+.035),(.819,2.044,z-.021)]),-.027,"Intake",bevel=.002)
    def lamp_rear(outline, offset=0):
        return mirror([(x,-2.179+.481*(x-.455)-.13*(z-.88)+offset,z) for x,z in outline])
    rear_lamp = [(.474,.924),(.829,.979),(.919,.981),(.893,.914),(.807,.847),(.533,.873)]
    housing = [(.450,.941),(.825,.998),(.929,1.003),(.913,.914),(.818,.830),(.519,.854)]
    face(f"Taillight_{label}_Housing",lamp_rear(housing),.079,"Intake")
    face(f"Taillight_{label}_Lens",lamp_rear(rear_lamp,-.009),.022,"Tail")
    signature = lamp_rear([(.514,.917),(.860,.966),(.894,.965),(.799,.866),(.656,.891)],-.018)
    for index,(start,end) in enumerate(zip(signature,signature[1:])):
        rod(f"TailStrip_{label}_{index}",start,end,.007,"Tail",fascias,sides=6)
    face(f"Rear_Bumper_{label}_Corner",mirror([(.555,-2.155,.866),(.805,-2.086,.867),(.924,-1.921,.882),
         (.954,-1.843,.731),(.908,-1.918,.473),(.700,-2.101,.387),(.594,-2.150,.470),
         (.695,-2.164,.560)]),.122,"Trim",bevel=.010)
    face(f"Rear_Trim_{label}_Bevel",mirror([(.903,-1.941,.561),(.833,-2.033,.504),(.711,-2.118,.503),
         (.738,-2.114,.532),(.880,-1.954,.597)]),.014,"TestPaint")
    # Open exhaust tips with a dark inner wall.
    outer,inner = .063,.051
    x,z=side*.516,.437
    loops = [[(x+math.cos(a)*r,y,z+math.sin(a)*r)
              for a in (math.tau*k/16 for k in range(16))]
             for y,r in ((-2.127,outer),(-2.145,outer),(-2.145,inner),(-2.048,inner),(-2.048,outer))]
    rail(f"Exhaust_Tip_{label}",loops,"Machined",floor,closed=True,smooth=True)

face("Rear_Hatch_Fascia",[(-.48,-2.137,.977),(.48,-2.137,.977),(.511,-2.142,.875),
       (.525,-2.169,.775),(-.525,-2.169,.775),(-.511,-2.142,.875)],.096,"TestPaint")
face("Rear_Bumper_Crossmember",[(-.745,-2.085,.777),(.745,-2.085,.777),(.696,-2.128,.620),
       (.506,-2.190,.572),(-.506,-2.190,.572),(-.696,-2.128,.620)],.108,"Trim")
face("Rear_Bumper_Closure",[(-.774,-2.072,.686),(-.536,-2.190,.671),(.536,-2.190,.671),
      (.774,-2.072,.686),(.688,-2.148,.535),(.467,-2.172,.509),(-.467,-2.172,.509),
      (-.688,-2.148,.535)],.073,"Trim",bevel=.014)
face("Rear_License_Trim",[(-.182,-2.197,.624),(.182,-2.197,.624),(.174,-2.197,.537),
      (-.174,-2.197,.537)],.023,"Intake",bevel=.008)
face("Rear_Diffuser",[(-.675,-2.085,.493),(-.471,-2.139,.595),(.471,-2.139,.595),(.675,-2.085,.493),
      (.540,-2.109,.344),(-.540,-2.109,.344)],.248,"Intake")
for index in (-2,-1,0,1,2):
    x=index*.198
    prism(f"Diffuser_Fin_{index+3}",[(x,-2.126,.427),(x,-1.619,.406),(x,-1.579,.327),
          (x,-2.057,.302)],(.021,0,0),"Trim",floor,bevel=.004)

# Wing has hollow visual clearance under its chord and distinct mounts and endplates.
wing_profile = [(-1.79,1.429),(-1.86,1.449),(-2.004,1.458),(-2.104,1.488),
                (-2.105,1.469),(-2.037,1.438),(-1.900,1.415),(-1.795,1.417)]
rail("Rear_Wing_Airfoil", [[(x,y,z+offset) for y,z in wing_profile]
     for x,offset in ((-.927,.012),(-.558,0),(0,-.005),(.558,0),(.927,.012))], "Trim", aero)
for side,label in ((-1,"L"),(1,"R")):
    prism(f"Wing_Endplate_{label}",[(side*x,y,z) for x,y,z in
          [(.922,-1.784,1.463),(.929,-1.873,1.492),(.934,-2.129,1.52),
           (.945,-2.135,1.410),(.941,-2.017,1.357),(.925,-1.820,1.392)]],
          (-side*.019,0,0),"Trim",aero,bevel=.007)
    prism(f"Wing_Pylon_{label}",[(side*.515,y,z) for y,z in
          [(-1.569,1.048),(-1.739,1.024),(-2.016,1.435),(-1.881,1.448),(-1.804,1.319)]],
          (-side*.044,0,0),"Trim",aero,bevel=.006)
    rod(f"Wiper_Blade_{label}",(side*.53,.525,1.131),(side*.128,.559,1.132),.008,"Rubber",cabin,sides=6)
    rod(f"Wiper_Arm_{label}",(side*.368,.662,1.048),(side*.297,.544,1.136),.009,"Trim",cabin,sides=6)

box("Cabin_Enclosed_Tub",(0,-.02,.568),(1.507,2.497,.305),"Cabin",cabin,bevel=.076)
box("Cabin_Rear_Bulkhead",(0,-1.105,.805),(1.50,.23,.538),"Cabin",cabin,bevel=.065)
box("Dashboard_Upper",(0,.492,.915),(1.465,.391,.178),"Cabin",cabin,bevel=.065)
box("Dashboard_InstrumentCluster",(-.349,.334,.968),(.339,.095,.083),"Intake",cabin,bevel=.024)
box("Dashboard_Display",(.064,.298,.914),(.254,.030,.142),"Intake",cabin,bevel=.010)
box("Cabin_Console",(0,.052,.715),(.213,.938,.156),"Trim",cabin,bevel=.032)
rod("Gear_Selector",(.078,.012,.732),(.079,.078,.914),.015,"Machined",cabin)
box("Gear_Knob",(.079,.078,.910),(.059,.064,.045),"Intake",cabin,bevel=.018)
for index in range(3):
    box(f"Pedal_{index+1}",(-.51+index*.126,.56,.639),(.073,.034,.113),"Alloy",cabin,bevel=.007)
for side,label in ((-1,"L"),(1,"R")):
    box(f"Seat_{label}_Cushion",(side*.359,-.324,.682),(.484,.520,.124),"Seat",cabin,bevel=.061)
    prism(f"Seat_{label}_Back",
          [(side*.621,-.549,.688),(side*.097,-.549,.688),(side*.117,-.613,1.077),
           (side*.234,-.632,1.221),(side*.484,-.632,1.221),(side*.589,-.611,1.071)],
          (0,-.129,.013),"Seat",cabin,bevel=.032)
    for x in (.264,.449):
        prism(f"Harness_{label}_{x:.3f}",[(side*x-.022,-.571,.864),(side*x+.022,-.571,.864),
              (side*x+.022,-.634,1.198),(side*x-.022,-.634,1.198)],(0,-.011,0),"Intake",cabin)
    rod(f"Cage_MainHoop_{label}",(side*.651,-.671,.519),(side*.529,-.682,1.365),
        .022,"Alloy",cabin)
    rod(f"Cage_Stay_{label}",(side*.529,-.682,1.365),(side*.677,-1.35,.746),.022,"Alloy",cabin)
    rod(f"Cage_DoorBar_{label}",(side*.609,.585,.599),(side*.626,-.654,.842),.019,"Alloy",cabin)
rod("Cage_MainHoop_Crossbar",(-.529,-.682,1.365),(.529,-.682,1.365),.022,"Alloy",cabin)
steering_anchor = anchor("SteeringWheel_Pivot",cabin,visual,(-.348,.237,.930))
wheel_center = steering_anchor.matrix_world.translation
def steering_point(r, a, depth=0):
    return wheel_center + Vector((math.cos(a)*r, .28*math.sin(a)*r+depth, .96*math.sin(a)*r))
ring = [[steering_point(.129+.014*math.cos(k*math.tau/6),a,.014*math.sin(k*math.tau/6))
         for k in range(6)] for a in (j*math.tau/24 for j in range(24))]
rail("SteeringWheel_Rim",ring,"Rubber",cabin,steering_anchor,closed=True,smooth=True)
for index in range(3):
    angle = index*math.tau/3 + .1
    rod(f"SteeringWheel_Spoke_{index}",wheel_center,steering_point(.122,angle),
        .013,"Alloy",cabin,steering_anchor)
box("SteeringWheel_Center",wheel_center,(.100,.060,.083),"Trim",cabin,steering_anchor,bevel=.018)
# Driver-side safety net. The passenger side remains clear for the cockpit inspection.
for index in range(5):
    y=.175-.133*index
    z=1.328-abs(y+.18)*.15
    rod(f"WindowNet_Vertical_{index}",(-.675,y,z),(-.800,y-.012,1.060),.005,"Rubber",cabin,sides=4)
for index in range(4):
    z=1.078+index*.070
    x=-.790+index*.031
    rod(f"WindowNet_Horizontal_{index}",(x,-.400,z),(x,.248-index*.055,z),.005,"Rubber",cabin,sides=4)

# Separate skid plates, plausible arms and struts from the mechanical sheet.
box("Center_Belly_Pan",(0,-.048,.314),(1.360,1.94,.078),"Alloy",floor,bevel=.026)
box("Front_Subframe",(0,1.293,.428),(1.293,.414,.166),"Trim",floor,bevel=.041)
box("Rear_Subframe",(0,-1.33,.420),(1.295,.390,.165),"Trim",floor,bevel=.035)
for end,label in ((1,"Front"),(-1,"Rear")):
    prism(f"{label}_SkidPlate",[(x,end*y,z) for x,y,z in
          [(-.620,1.53,.305),(.620,1.53,.305),(.661,1.805,.325),(.591,2.062,.381),
           (-.591,2.062,.381),(-.661,1.805,.325)]],(0,0,-.033),"Machined",floor,bevel=.012)
    for side,hand in ((-1,"L"),(1,"R")):
        rod(f"{label}_Exhaust_and_Tunnel_{hand}",(side*.42,end*1.74,.394),
            (side*.258,end*.46,.374),.037,"Machined",floor,sides=10)
        y=end*1.30
        for i,dy in enumerate((-.19,.18)):
            rod(f"{label}_ControlArm_{hand}_{i}",(side*.449,y+dy,.407),
                (side*.762,y,.332),.026,"Alloy",running)
        rod(f"{label}_Halfshaft_{hand}",(side*.113,y,.432),(side*.840,y,HUB),.024,"Alloy",running)
        rod(f"{label}_Damper_{hand}",(side*.753,y,.416),(side*.638,y+.027,.822),.035,"Alloy",running)
        coil_start=Vector((side*.73,y,.535))
        coil_end=Vector((side*.649,y+.026,.784))
        coil_path=[]
        for i in range(37):
            a=i/36*math.tau*4.5
            coil_path.append(coil_start.lerp(coil_end,i/36)+Vector((math.cos(a)*.054,math.sin(a)*.054,0)))
        turns = [[point + Vector((math.cos(k*math.tau/5)*.007,math.sin(k*math.tau/5)*.007,
                                 math.sin(k*math.tau/5)*.003)) for k in range(5)] for point in coil_path]
        rail(f"{label}_Coil_{hand}",turns,"Trim",running)

def radial_mesh(name, center, direction, profile, count, finish, group, parent):
    x,y,z = center
    loops = [[(x+direction*distance, y+radius*math.cos(angle), z+radius*math.sin(angle))
              for angle in (index*math.tau/count for index in range(count))]
             for distance,radius in profile]
    obj = rail(name,loops,finish,group,parent,closed=True,smooth=True)
    uv = obj.data.uv_layers.active
    # Continuous toroidal strip. The two seam loops receive their far-edge UV.
    for polygon in obj.data.polygons:
        section = polygon.index // count
        segment = polygon.index % count
        for loop_index in polygon.loop_indices:
            vertex = obj.data.loops[loop_index].vertex_index
            row, column = divmod(vertex,count)
            v = len(profile) if section == len(profile)-1 and row == 0 else row
            u = count if segment == count-1 and column == 0 else column
            uv.data[loop_index].uv = (u/count,v/len(profile))
    return obj

def tread_geometry(name, center, sign, spin, detail=True, group=running):
    x,y,z = center
    points,faces = [],[]
    count = 26 if detail else 20
    bands = ((-.074,.036,0),(0,.042,.48),(.074,.036,0)) if detail else ((0,.100,0),)
    for slot in range(count):
        for row,(width, half, phase) in enumerate(bands):
            a = (slot+phase)*math.tau/count
            start = len(points)
            for radius,mult in ((.346,1.0),(RADIUS,.83)):
                for tx,ta in ((-1,-1),(1,-1),(1,1),(-1,1)):
                    angle = a + (ta*(.073 if detail else .111) + tx*(.026 if row%2 else -.026))*mult
                    points.append((x+sign*(width+half*tx*mult),y+radius*math.cos(angle),z+radius*math.sin(angle)))
            faces.extend(tuple(start+k for k in indices) for indices in
              ((0,1,2,3),(4,5,6,7),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)))
    return mesh(name,points,faces,"Rubber",group,spin)

wheel_points=[]
for axle,y in (("Front",1.30),("Rear",-1.30)):
    for side,hand in ((-1,"Left"),(1,"Right")):
        label=axle+hand
        center=(side*.885,y,HUB)
        wheel_points.append((label, center))
        steer=anchor(f"Knuckle_{label}",running,visual,center)
        spin=anchor("Wheel_"+label,running,steer,center)
        radial_mesh(f"Tire_{label}",center,side,
                    [(-.078,.197),(-.111,.245),(-.1225,.306),(-.108,.344),(-.081,.357),
                     (-.039,.360),(.039,.360),(.081,.357),(.108,.344),(.1225,.306),
                     (.111,.245),(.078,.197)],32,"Rubber",running,spin)
        tread_geometry(f"Tread_{label}",center,side,spin,True)
        radial_mesh(f"Rim_{label}",center,side,[(.075,.197),(.103,.208),(.118,.207),(.121,.196),
                 (.113,.177),(.093,.175),(-.086,.178),(-.094,.190),(-.083,.198)],32,"Alloy",running,spin)
        radial_mesh(f"Bead_Ring_{label}",center,side,[(.113,.184),(.124,.188),(.124,.200),(.112,.202)],
                    32,"Machined",running,spin)
        radial_mesh(f"BrakeRotor_{label}",center,side,[(.020,.047),(.016,.148),(.036,.149),(.043,.048)],
                    24,"Machined",running,steer)
        x,wy,wz=center
        box(f"BrakeCaliper_{label}",(x+side*.035,wy-.143,wz+.005),(.065,.061,.113),
            "Trim",running,steer,bevel=.011)
        for index in range(8):
            a=index*math.tau/8
            def hub_point(distance,r,offset):
                return (x+side*distance, wy+r*math.cos(a+offset), wz+r*math.sin(a+offset))
            spoke=[hub_point(.094,.054,-.29),hub_point(.101,.174,-.115),hub_point(.106,.179,.069),
                   hub_point(.097,.122,.101),hub_point(.095,.054,.22)]
            prism(f"RimSpoke_{label}_{index}",spoke,(-side*.035,0,0),"Alloy",running,spin)
            stud=hub_point(.124,.190,0)
            rod(f"Bead_Bolt_{label}_{index}",stud,hub_point(.131,.190,0),.008,"Alloy",running,spin,sides=6)
        rod(f"Hub_{label}",(x+side*.049,wy,wz),(x+side*.116,wy,wz),.059,"Alloy",running,spin,sides=12)
        for index in range(5):
            a=index*math.tau/5
            point=(wy+.039*math.cos(a),wz+.039*math.sin(a))
            rod(f"Lug_{label}_{index}",(x+side*.113,*point),(x+side*.125,*point),.009,"Machined",running,spin,sides=6)

proxies = []
for label, point, size in (("Floor",(0,-.01,.500),(1.525,3.53,.398)),
                            ("Cab",(0,-.22,1.04),(1.22,1.48,.652)),
                            ("Nose",(0,1.82,.545),(1.46,.66,.439))):
    obj=box(f"COL_{ID}_{label}",point,size,"Cabin",colliders)
    obj.display_type="WIRE"
    obj.hide_render=True
    proxies.append(obj.name)

# Simplify by component so body and glazing outlines do not change at the first switch.
# Wheel meshes in both levels stay under the original knuckle and spin pivots.
def make_lods():
    high=[obj for obj in asset.all_objects if obj.type=="MESH" and not obj.name.startswith("COL_")]
    for original in high:
        name=original.name
        original.name=name+"_LOD0"
        if name.startswith(("Tread_","Bead_Bolt_","Lug_","Coil_","Radiator_Vane_","WindowNet_",
                            "Harness_","Pedal_","BrakeCaliper_","BrakeRotor_","Wiper_","Diffuser_Fin_", "Gear_")):
            continue
        new=original.copy()
        new.name=name+"_LOD1"
        lods.objects.link(new)
        for modifier in list(new.modifiers):
            new.modifiers.remove(modifier)
        if name.startswith(("Tire_","Rim_","Bead_Ring_","Seat_")):
            simpler=new.modifiers.new("Distance mesh reduction","DECIMATE")
            simpler.ratio=.55
        new.hide_render=True
        # Only the review viewport hides LOD1. Export selection can still address it.
        new.hide_set(True)
    for label,center in wheel_points:
        spin=bpy.data.objects["Wheel_"+label]
        coarse=tread_geometry(f"Tread_{label}_LOD1",center,-1 if label.endswith("Left") else 1,
                              spin,detail=False,group=lods)
        coarse.hide_render=True
        coarse.hide_set(True)
    for obj in high:
        obj["LOD"] = 0

if args.review=="full":
    make_lods()

# Native scale neutral review scene.
scene.unit_settings.system="METRIC"
scene.unit_settings.scale_length=1.0
world=scene.world or bpy.data.worlds.new("Neutral studio")
scene.world=world
world.use_nodes=True
world.node_tree.nodes["Background"].inputs[0].default_value=(.123,.143,.170,1)
world.node_tree.nodes["Background"].inputs[1].default_value=.34
background,_=material("PortableStudio","596169",.83)
ground=box("Studio_Plane",(0,0,-.048),(200,200,.092),background,studio,parent=None)
def aim(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()
def light(name,position,target,power,dimensions):
    data=bpy.data.lights.new(name,"AREA")
    data.energy=power
    data.shape="RECTANGLE"
    data.size,data.size_y=dimensions
    obj=bpy.data.objects.new(name,data)
    studio.objects.link(obj)
    obj.location=position
    aim(obj,target)
light("Softbox_Key",(3.45,3.2,6),(0,0,.55),1410,(4.5,2.3))
light("Softbox_Fill",(-4.2,2.2,3.1),(0,0,.69),680,(4.2,1.5))
light("Softbox_Rake",(0,-4.1,4.7),(0,0,.68),1700,(4.8,1.3))
light("Softbox_Side",(4.0,-3.9,2.8),(0,0,.64),505,(2.6,1.5))
data=bpy.data.cameras.new("Inspection_Camera")
camera=bpy.data.objects.new(data.name,data)
studio.objects.link(camera)
scene.camera=camera
data.type="ORTHO"
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
scene.cycles.samples=26 if args.review=="full" else 16
scene.cycles.use_denoising=True
scene.view_settings.view_transform="AgX"
scene.render.image_settings.file_format="PNG"
scene.render.resolution_percentage=100
scene.render.resolution_x=1480 if args.review=="full" else 1060
scene.render.resolution_y=980 if args.review=="full" else 706
scene.render.film_transparent=False

# Report evaluated topology and object inventory before previewing or publishing.
def audit():
    dg=bpy.context.evaluated_depsgraph_get()
    counts={}
    inventory={}
    problems=[]
    cloud=[]
    for base in asset.all_objects:
        if base.type!="MESH":
            continue
        evaluated=base.evaluated_get(dg)
        data=evaluated.to_mesh()
        data.calc_loop_triangles()
        lod="Collision" if base.name.startswith("COL_") else ("LOD1" if base.name.endswith("_LOD1") else "LOD0")
        counts[lod]=counts.get(lod,0)+len(data.loop_triangles)
        group=base.users_collection[0].name
        inventory[group]=inventory.get(group,0)+len(data.loop_triangles) if lod=="LOD0" else inventory.get(group,0)
        if lod=="LOD0":
            cloud.extend(evaluated.matrix_world@vertex.co for vertex in data.vertices)
        bm=bmesh.new()
        bm.from_mesh(data)
        boundary=sum(edge.is_boundary for edge in bm.edges)
        if (not data.uv_layers or not data.polygons or
            any(not math.isfinite(component) for vertex in data.vertices for component in vertex.co)
            or any(poly.area<=1e-12 for poly in data.polygons)
            or any(len(edge.link_faces)>2 or edge.is_wire for edge in bm.edges)):
            problems.append(base.name)
        if boundary:
            print("Boundary",base.name,boundary)
        bm.free()
        evaluated.to_mesh_clear()
    bounds=[(min(p[i] for p in cloud),max(p[i] for p in cloud)) for i in range(3)]
    print("TEZZ_COUPE_AUDIT",json.dumps({"triangles":counts,"LOD0_by_group":inventory,"bounds_blender":bounds,
                     "object_count":len(asset.all_objects),"hub_positions":wheel_points,"issues":problems}))
    if problems:
        raise ValueError(f"Invalid reviewed geometry: {problems}")

def set_view(location,target,scale):
    camera.location=location
    aim(camera,target)
    data.ortho_scale=scale

shots = {
    "Front_ThreeQuarter": ((5.2,7.6,3.05),(0,.08,.72),5.38),
    "Rear_ThreeQuarter": ((-5.1,-7.1,3.28),(0,-.15,.72),5.36),
    "Side_Profile": ((7,0,.77),(0,0,.77),5.08),
    "Front_Orthographic": ((0,8,.76),(0,0,.76),3.58),
    "Rear_Orthographic": ((0,-8,.76),(0,0,.76),3.58),
    "Top_Orthographic": ((0,0,8),(0,0,.5),5.85),
    "Underbody": ((.4,.8,-7),(0,0,.33),5.45),
    "Elevated_Chase": ((1.25,-7.9,4.8),(0,-.08,.57),6.00),
}
set_view(*shots["Front_ThreeQuarter"])
args.renders.mkdir(parents=True,exist_ok=True)
args.output.parent.mkdir(parents=True,exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
bpy.context.view_layer.update()
audit()
# Set a useful initial modeling view without changing the lighting setup.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=="VIEW_3D":
            view=area.spaces.active
            view.region_3d.view_distance=6.8
            view.region_3d.view_location=(0,0,.76)
            view.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
            view.overlay.show_extras=False
            view.shading.color_type="MATERIAL"
flat.filepath = "//" + os.path.relpath(texture, args.output.resolve().parent)
bpy.ops.wm.save_as_mainfile(filepath=str(args.output), relative_remap=False)
if args.review=="full":
    recipe={"assetId":ID,"assetName":"Modern Rally Coupe 01","category":"Vehicles","collection":ID,
            "references":[{"file":f"References/Images/Models/{FAMILY}/{name}.png",
                           "rowAndApproximateX":where} for name,where in
                 (("ModelReference","Full sheet, exterior views and dimensions"),
                  ("ConstructionReference","Full sheet, exploded assemblies, cockpit and underside"))],
            "textureDependencies":[texture_relative],"requireUv":True,
            "materials":specs,"lodScreenHeights":[.38,.035],
            "physics":{"classification":"Vehicle","collider":"CompoundBox","compound":proxies,
                       "surface":"Metal","mass":1240,
                       "vehicle":{"wheelPrefix":"Wheel_","wheelRadius":RADIUS,"suspensionDistance":.11,
                                  "centerOfMass":{"x":0,"y":.52,"z":0}}}}
    (ROOT/"Config"/f"{ID}.json").write_text(json.dumps(recipe,indent=2)+"\n")
for name, pose in shots.items():
    if args.review=="draft" and name not in ("Front_ThreeQuarter","Rear_ThreeQuarter","Side_Profile"):
        continue
    ground.hide_render=name=="Underbody" or name.endswith("Orthographic") or name=="Side_Profile"
    # An underside fill makes the skid plates and joints legible.
    if name=="Underbody":
        light("Underbody_Inspection_Fill",(1,1,-3),(0,0,.3),980,(3.5,2.1))
    set_view(*pose)
    if name in ("Top_Orthographic","Underbody"):
        right = camera.rotation_euler.to_matrix() @ Vector((1,0,0))
        up = camera.rotation_euler.to_matrix() @ Vector((0,1,0))
        camera.rotation_euler.rotate_axis("Z", math.atan2(up.y,right.y))
    scene.render.filepath=str(args.renders/f"{name}.png")
    bpy.ops.render.render(write_still=True)
if args.review=="full":
    ground.hide_render=False
    set_view(*shots["Front_ThreeQuarter"])
    shader = paint.node_tree.nodes.get("Principled BSDF")
    checker = bpy.data.images.new("Inspection_UV_ColorGrid",1024,1024)
    checker.generated_type = "COLOR_GRID"
    pattern = paint.node_tree.nodes.new("ShaderNodeTexImage")
    pattern.image = checker
    paint.node_tree.links.new(pattern.outputs["Color"],shader.inputs["Base Color"])
    scene.render.filepath=str(args.renders/"UV_Check.png")
    bpy.ops.render.render(write_still=True)
    paint.node_tree.links.new(paint_image.outputs["Color"],shader.inputs["Base Color"])
    curves=bpy.data.curves.new("Editable body panel edges","CURVE")
    curves.dimensions="3D"
    curves.bevel_depth=.0014
    curves.bevel_resolution=0
    ink,_=material("ReviewEdge","202831",.77)
    curves.materials.append(ink)
    wire=bpy.data.objects.new("Body panel edges (review only)",curves)
    studio.objects.link(wire)
    for obj in list(panels.objects)+[bpy.data.objects["Roof_PressPanel_LOD0"]]:
        if obj.type!="MESH":
            continue
        for edge in obj.data.edges:
            spline=curves.splines.new("POLY")
            spline.points.add(1)
            for point,index in zip(spline.points,edge.vertices):
                vertex=obj.data.vertices[index]
                co=obj.matrix_world@(vertex.co+.0015*vertex.normal)
                point.co=(*co,1)
    scene.render.filepath=str(args.renders/"Panel_Topology.png")
    bpy.ops.render.render(write_still=True)
