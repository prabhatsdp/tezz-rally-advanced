"""Build the continuous, reference-aligned version of the Modern Rally Coupe."""
import argparse
import collections
import json
import math
import os
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt

ROOT = Path(__file__).resolve().parents[3]
BASE = "Vehicle_ModernRallyCoupe_01"
ID = BASE + "_Refined"
FAMILY = "ModernRallyCoupe"
HUB = .405
TRACK = .885
AXLE = 1.30
RANGE = (-2.027, 2.151)

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--previews", type=Path, required=True)
parser.add_argument("--draft", action="store_true")
parser.add_argument("--no-render", action="store_true")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
scene = bpy.context.scene
asset = bpy.data.collections[BASE]
for obj in list(asset.all_objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for child in list(asset.children):
    bpy.data.collections.remove(child)
asset.name = ID
recipe = json.loads((ROOT / "Config" / f"{BASE}.json").read_text())
materials = {mat.name.removeprefix(f"M_{FAMILY}_"): mat for mat in bpy.data.materials
             if mat.name.startswith(f"M_{FAMILY}_")}

tail_signature = materials["Tail"].copy()
tail_signature.name = f"M_{FAMILY}_TailSignature"
materials["TailSignature"] = tail_signature
shader = tail_signature.node_tree.nodes.get("Principled BSDF")
shader.inputs["Base Color"].default_value = (.55,.014,.018,1)
shader.inputs["Emission Color"].default_value = (.80,.016,.025,1)
shader.inputs["Emission Strength"].default_value = .82
recipe["materials"][tail_signature.name] = {"baseColor":"#C63642FF","finish":{
    "surface":"Opaque","smoothness":.62,"metallic":0,"emission":.82}}

glass = materials["Glass"].copy()
glass.name = f"M_{FAMILY}_RefinedGlass"
materials["RefinedGlass"] = glass
shader = glass.node_tree.nodes.get("Principled BSDF")
shader.inputs["Base Color"].default_value = (.118,.161,.198,1)
shader.inputs["Alpha"].default_value = .27
shader.inputs["Roughness"].default_value = .16
recipe["materials"][glass.name] = {"baseColor":"#60708045","finish":{
    "surface":"Transparent","smoothness":.84,"metallic":0,"emission":0}}

def collection(name):
    group = bpy.data.collections.new(name)
    asset.children.link(group)
    return group

body_group = collection("Body_and_Glazing")
detail_group = collection("Aero_and_Interior")
running = collection("Wheel_Assemblies")
lod_group = collection("LOD_VARIANTS")
collision = collection("COLLIDER_PROXIES")

def origin(obj):
    return obj.matrix_world.translation.copy() if obj else Vector((0, 0, 0))

def empty(name, group, parent=None, position=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    group.objects.link(obj)
    obj.parent = parent
    obj.location = Vector(position) - origin(parent)
    obj.empty_display_type = "PLAIN_AXES"
    obj.empty_display_size = .085
    bpy.context.view_layer.update()
    return obj

root = empty(ID, asset)
chassis = empty("Chassis", asset, root)
mat_order = ["TestPaint", "Trim", "Intake", "RefinedGlass", "Rubber", "Alloy", "Machined",
             "Cabin", "Seat", "Lamp", "DRL", "Tail", "TailSignature"]

def make_mesh(name, positions, polygons, finishes, group, parent=chassis, smooth=False):
    parent_offset = origin(parent)
    data = bpy.data.meshes.new(name)
    data.from_pydata([Vector(point)-parent_offset for point in positions], [], polygons)
    if isinstance(finishes, str):
        finishes = [finishes]*len(polygons)
    for finish in mat_order:
        if finish in finishes:
            data.materials.append(materials[finish])
    slot_map = {mat.name.removeprefix(f"M_{FAMILY}_"): i for i, mat in enumerate(data.materials)}
    for polygon, finish in zip(data.polygons, finishes):
        polygon.material_index = slot_map[finish]
        polygon.use_smooth = smooth
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    uv = data.uv_layers.new(name="UVMap")
    for polygon in data.polygons:
        axis = max(range(3), key=lambda index: abs(polygon.normal[index]))
        u, v = ((1, 2), (0, 2), (0, 1))[axis]
        for index in polygon.loop_indices:
            point = data.vertices[data.loops[index].vertex_index].co + parent_offset
            uv.data[index].uv = (point[u]/4.4+.5, point[v]/4.4+.5)
    obj = bpy.data.objects.new(name, data)
    group.objects.link(obj)
    obj.parent = parent
    return obj

def strip_faces(rows, size, wrap=False, caps=True):
    faces = []
    for row in range(rows if wrap else rows-1):
        start, end = row*size, (row+1)%rows*size
        faces.extend((start+k, start+(k+1)%size, end+(k+1)%size, end+k) for k in range(size))
    if not wrap and caps:
        faces.extend([tuple(range(size)), tuple(range((rows-1)*size, rows*size))])
    return faces

def tube(name, sections, finish, group=detail_group, parent=chassis, loop=False, smooth=False):
    return make_mesh(name, [point for ring in sections for point in ring],
                     strip_faces(len(sections), len(sections[0]), loop), finish, group, parent, smooth)

def prism(name, shape, offset, finish, group=detail_group, parent=chassis):
    return tube(name, [shape, [Vector(p)+Vector(offset) for p in shape]], finish, group, parent)

def cuboid(name, center, size, finish, group=detail_group, parent=chassis):
    x,y,z = center
    w,l,h = (n*.5 for n in size)
    return prism(name, [(x-w,y-l,z-h),(x+w,y-l,z-h),(x+w,y+l,z-h),(x-w,y+l,z-h)],
                 (0,0,2*h), finish, group, parent)

def rod(name, start, end, radius, finish, group=detail_group, parent=chassis, sides=6):
    normal = (Vector(end)-Vector(start)).normalized()
    a = normal.cross((1,0,0) if abs(normal.x)<.85 else (0,1,0)).normalized()
    b = normal.cross(a)
    circle = [(a*math.cos(i*math.tau/sides)+b*math.sin(i*math.tau/sides))*radius for i in range(sides)]
    return tube(name, [[Vector(p)+offset for offset in circle] for p in (start,end)], finish, group, parent)

def sample(stations, y):
    for first, second in zip(stations, stations[1:]):
        if y <= second[0]:
            fraction = max(0, (y-first[0])/(second[0]-first[0]))
            return [a+(b-a)*fraction for a,b in zip(first[1:],second[1:])]
    return stations[-1][1:]

# Longitudinal stations are in metres. Each defines shoulder width and height,
# the edge of the cabin or bonnet, the upper shoulder height, and crown height.
sections = [
    (-2.027,.839,1.024,.676,1.122,1.142),
    (-1.87,.908,1.044,.709,1.155,1.180),
    (-1.65,.950,1.067,.702,1.163,1.190),
    (-1.51,.973,1.089,.678,1.204,1.224),
    (-1.39,.977,1.101,.658,1.255,1.283),
    (-1.25,.976,1.109,.628,1.323,1.352),
    (-1.10,.967,1.113,.608,1.386,1.414),
    (-.94,.942,1.115,.592,1.453,1.483),
    (-.80,.909,1.114,.583,1.510,1.538),
    (-.68,.879,1.110,.580,1.543,1.568),
    (-.48,.852,1.103,.574,1.565,1.592),
    (-.32,.846,1.100,.572,1.568,1.595),
    (-.15,.850,1.097,.578,1.566,1.593),
    (.055,.856,1.092,.591,1.551,1.577),
    (.18,.865,1.088,.612,1.518,1.546),
    (.24,.873,1.085,.630,1.469,1.498),
    (.39,.890,1.078,.668,1.356,1.386),
    (.56,.911,1.067,.708,1.226,1.266),
    (.72,.931,1.062,.749,1.100,1.139),
    (.90,.951,1.056,.752,1.094,1.129),
    (1.10,.972,1.051,.748,1.084,1.117),
    (1.30,.979,1.043,.731,1.066,1.098),
    (1.49,.973,1.026,.710,1.038,1.067),
    (1.70,.944,.995,.693,1.002,1.035),
    (1.87,.913,.959,.676,.976,1.010),
    (2.02,.878,.925,.655,.963,.991),
    (2.151,.842,.919,.636,.958,.982),
]
arch = [
    (-.545,.374),(-.478,.529),(-.432,.686),(-.326,.808),(-.205,.891),
    (.198,.891),(.330,.804),(.430,.685),(.480,.525),(.548,.374),
]
rocker = [(-2.07,.391),(-1.60,.414),(-.80,.461),(.82,.455),(1.62,.406),(2.16,.352)]
extra = [-1.485,-1.455,-.771,-.59,-.369,-.336,.63,.67,.699,.751]
positions_y = sorted({row[0] for row in sections} | set(extra)
                     | {round(center+y,5) for center in (-AXLE,AXLE) for y,_ in arch
                        if RANGE[0] < center+y < RANGE[1]})

def wrap_y(y,x,z):
    """Rake the fascia and wrap its corners over several longitudinal rows."""
    if y>=1.64:
        recession, = sample([(.27,.020),(.39,0),(.49,.037),(.64,.092),(.81,.110),(1.0,.135)], z)
        falloff=(y-1.64)/(RANGE[1]-1.64)
        return y-falloff*(recession+.102*(x/.86)**2)
    if y<=-1.53:
        recession, = sample([(.26,.064),(.47,.058),(.70,0),(.94,.037),(1.14,.060)], z)
        falloff=(-y-1.53)/(-RANGE[0]-1.53)
        return y+falloff*(recession+.089*(x/.86)**2)
    return y

def cross_section(y, sign):
    width, belt, eave_x, eave_z, crown = sample(sections, y)
    skid, = sample(rocker, y)
    q = min((y+AXLE,y-AXLE), key=abs)
    cut, = sample(arch, q)
    floor_z = max(skid, cut) if arch[0][0] < q < arch[-1][0] else skid
    arch_weight = max(0, min(1,(.58-abs(q))/.159))
    # Small chamfer rows share vertices with the shoulder, flare and undercut.
    # Across a wheel the dark guard forms a real return into the same wheelhouse.
    end = abs(y-RANGE[0]) < .001 or abs(y-RANGE[1]) < .001
    inner_z = .329 if end else .319+.159*max(0,min(1,(.444-abs(q))/.235))
    lip_x = width+.051*arch_weight-.047*(1-arch_weight)
    cross = [
        (0,crown),(.362,crown-.010),(eave_x-.028,eave_z+.003),(eave_x,eave_z),
        (eave_x+(width-eave_x)*.10,eave_z+(belt-eave_z)*.10),
        (width-(width-eave_x)*.13,belt+(eave_z-belt)*.14),
        (width,belt),(width+.011,belt*.73+floor_z*.27),
        (lip_x-.026,floor_z+(belt-floor_z)*.29),
        (lip_x-.008,floor_z+(belt-floor_z)*.135),(lip_x,floor_z),
        (lip_x-.034,floor_z-.012),(.657,floor_z-.016),(.613,inner_z),(.39,inner_z-.003),(0,inner_z-.003),
    ]
    # The last station wraps each corner back slightly to avoid a full-width flat slab.
    return [(sign*x,wrap_y(y,x,z),z) for x,z in cross]

def outside_finish(y, zone):
    if zone in (13,14):
        in_axle_bay = min(abs(y-AXLE),abs(y+AXLE)) < .435
        return "Intake" if in_axle_bay else "Trim" if zone==13 else "Alloy"
    if zone in (11,12):
        return "Intake"
    nearest = min(abs(y-AXLE),abs(y+AXLE))
    if zone in (9,10):
        return "Trim"
    if zone == 8 and nearest < .53:
        return "Trim"
    if zone in (0,1):
        if -1.485 < y < -.771 or .249 < y < .700:
            return "RefinedGlass"
        if -1.51 < y < -1.455 or -.800 < y < -.77 or .23 < y < .25 or .699 < y < .752:
            return "Trim"
    if zone == 4 and -1.39 < y < .67:
        return "Trim" if -.369 < y < -.335 else "RefinedGlass"
    if zone in (3,5) and -1.455 < y < .699:
        return "Trim"
    return "TestPaint"

def outline_winding(indices, coords):
    cross = sum(coords[a].cross(coords[b]) for a,b in zip(indices, indices[1:]+indices[:1]))
    return indices if cross>0 else list(reversed(indices))

def space_faces(points, faces, finishes, ring, front, sign):
    """Constrain shared fascia edges and the nested physical light and intake pockets."""
    coords = [Vector((abs(points[i][0]),points[i][2])) for i in ring]
    mask = list(range(len(coords)))
    polygons = [outline_winding(mask, coords)]
    slots = ["TestPaint"]
    recess = [None]*len(coords)
    terminal = RANGE[1] if front else RANGE[0]
    def zone(shape, slot, depth=0):
        local = []
        for x,z in shape:
            local.append(len(coords))
            coords.append(Vector((x,z)))
            recess.append(depth)
        polygons.append(outline_winding(local,coords))
        slots.append(slot)

    def scale_shape(shape, center, sx, sz):
        return [(center[0]+(x-center[0])*sx,center[1]+(z-center[1])*sz) for x,z in shape]

    if front:
        lamp = [(.380,.836),(.756,.922),(.796,.897),(.765,.785),(.524,.724)]
        center=(.62,.819)
        zone(lamp,"Intake")
        zone(scale_shape(lamp,center,.86,.80),"DRL",.026)
        zone(scale_shape(lamp,center,.72,.64),"Trim",.029)
        zone([(.559,.798),(.614,.802),(.658,.842),(.620,.840)],"Lamp",.026)
        zone([(0,.816),(.355,.817),(.434,.702),(0,.690)],"Intake",.038)
        zone([(0,.665),(.398,.679),(.548,.430),(0,.398)],"Trim")
        zone([(0,.636),(.365,.648),(.472,.457),(0,.429)],"Intake",.077)
        zone([(.543,.671),(.755,.726),(.799,.663),(.754,.470),(.618,.470),(.577,.553)],
             "Trim")
        zone([(.633,.621),(.755,.654),(.778,.629),(.743,.514),(.658,.505)],"Intake",.046)
    else:
        lamp = [(.309,1.009),(.788,1.008),(.815,.978),(.793,.881),(.711,.867),(.638,.914),(.332,.946)]
        center=(.615,.955)
        zone(lamp,"Intake")
        zone(scale_shape(lamp,center,.92,.84),"TailSignature",.016)
        zone(scale_shape(lamp,center,.79,.63),"Tail",.019)
        zone([(0,.983),(.278,.985),(.315,.946),(.543,.897),(.605,.830),(.514,.748),(0,.745)],"Trim",.039)
        zone([(0,.670),(.475,.669),(.626,.493),(.590,.416),(0,.414)],"Intake",.043)
        zone([(.663,.729),(.735,.761),(.749,.715),(.735,.601),(.679,.569)],"Trim",.034)

    out_coords, _, out_faces, originals, _, memberships = delaunay_2d_cdt(coords, [], polygons, 1, 1e-6)
    indices = []
    for coord, inputs in zip(out_coords,originals):
        old = next((index for index in inputs if index < len(ring)), None)
        if old is not None:
            indices.append(ring[old])
            continue
        x,z = coord
        depth = max([recess[index] for index in inputs if recess[index] is not None] or [0])
        # Match the slight corner wrap of both adjacent body sections.
        y = wrap_y(terminal,x,z)-(1 if front else -1)*depth
        indices.append(len(points))
        points.append((sign*x,y,z))
    for polygon, owners in zip(out_faces,memberships):
        if 0 not in owners:
            continue
        faces.append(tuple(indices[i] for i in polygon))
        finishes.append(slots[max(owners)])

def shell(name, detailed, group):
    positions = []
    polygons = []
    finishes = []
    row_size = len(cross_section(0,1))
    rows = positions_y if detailed else [y for i,y in enumerate(positions_y)
        if i%2==0 or y in extra or y in RANGE or abs(min((y+AXLE,y-AXLE),key=abs)) < .55]
    for sign in (1,-1):
        offset = len(positions)
        for y in rows:
            positions.extend(cross_section(y,sign))
        for row,(start,end) in enumerate(zip(rows,rows[1:])):
            center = (start+end)*.5
            start = offset+row*row_size
            end = start+row_size
            for zone in range(row_size-1):
                polygons.append((start+zone,start+zone+1,end+zone+1,end+zone))
                finishes.append(outside_finish(center,zone))
        for front, boundary in ((False,offset),(True,offset+(len(rows)-1)*row_size)):
            space_faces(positions,polygons,finishes,[boundary+k for k in range(row_size)],front,sign)
    obj = make_mesh(name,positions,polygons,finishes,group)
    # Join the exact plane of symmetry and merge the common endcap center edges.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-6)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.normal_update()
    for face in bm.faces:
        face.smooth = True
    for edge in bm.edges:
        # Carry normals across shallow construction facets. Retain crisp rims,
        # material borders and the larger changes in direction of the sculpt.
        if not edge.is_manifold:
            edge.smooth = False
            continue
        first, second = edge.link_faces
        edge.smooth = (first.material_index == second.material_index
                       and edge.calc_face_angle() < math.radians(12))
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return obj

body = shell("Continuous_Exterior_LOD0",True,body_group)
if not args.draft:
    low_body = shell("Continuous_Exterior_LOD1",False,lod_group)
    planar = low_body.modifiers.new("Reduce coplanar patches at distance","DECIMATE")
    planar.decimate_type = "DISSOLVE"
    planar.angle_limit = math.radians(2.6)
    planar.delimit = {"MATERIAL"}

def kit(group, suffix, compact=False):
    def piece(name, outline, offset, finish):
        return prism(name+suffix,outline,offset,finish,group)
    def block(name, center, size, finish):
        return cuboid(name+suffix,center,size,finish,group)
    # The cropped rear reference sets the wing span, rather than the visually wider roof.
    wing_profile = [(-1.730,1.447),(-1.808,1.465),(-1.943,1.477),(-2.011,1.493),
                    (-2.015,1.479),(-1.935,1.448),(-1.748,1.430)]
    tube("Wing_Airfoil"+suffix,[[(x,y,z+lift) for y,z in wing_profile]
         for x,lift in ((-.693,.006),(0,-.010),(.693,.006))],"Trim",group)
    for side,label in ((-1,"L"),(1,"R")):
        piece("Wing_Endplate_"+label,[(side*x,y,z) for x,y,z in
              [(.690,-1.747,1.465),(.700,-1.855,1.506),(.702,-2.016,1.510),
               (.705,-2.009,1.443),(.697,-1.945,1.404),(.691,-1.751,1.414)]],
              (-side*.022,0,0),"Trim")
        piece("Wing_Mount_"+label,[(side*.477,y,z) for y,z in
              [(-1.577,1.160),(-1.730,1.158),(-1.920,1.444),(-1.801,1.452),(-1.655,1.341)]],
              (-side*.034,0,0),"Trim")
        piece("Mirror_"+label,[(side*x,y,z) for x,y,z in
               [(.829,.490,1.200),(.879,.460,1.250),(1.009,.452,1.255),
                (1.031,.430,1.227),(1.011,.402,1.184),(.890,.428,1.185)]],
              (0,.088,-.012),"TestPaint")
        rod("Mirror_Stalk_"+label+suffix,(side*.830,.460,1.196),(side*.907,.450,1.208),
            .019,"Trim",group)
        piece("DoorHandle_"+label,[(side*x,y,z) for x,y,z in
                [(.850,-.415,1.097),(.850,-.266,1.095),(.856,-.262,1.072),(.861,-.417,1.069)]],
              (-side*.018,0,0),"Trim")
        block("SeatBase_"+label,(side*.337,-.291,.703),(.427,.489,.164),"Seat")
        piece("SeatBack_"+label,[(side*x,y,z) for x,y,z in
               [(.126,-.432,.727),(.553,-.432,.727),(.556,-.533,1.097),
                (.467,-.548,1.289),(.222,-.548,1.289),(.126,-.533,1.101)]],
              (0,-.114,0),"Seat")
        rod("RollBar_"+label+suffix,(side*.628,-.520,.560),(side*.508,-.523,1.488),
            .019,"Alloy",group)
        # Dark end face bounds a modeled round pipe below the integrated diffuser.
        tube("Exhaust_"+label+suffix,
             [[(side*.575+.056*math.cos(a),y,.444+.056*math.sin(a)) for a in
               (math.tau*i/10 for i in range(10))] for y in (-1.944,-1.829)],"Machined",group)
        tube("Exhaust_Bore_"+label+suffix,
             [[(side*.575+.041*math.cos(a),y,.444+.041*math.sin(a)) for a in
               (math.tau*i/10 for i in range(10))] for y in (-1.946,-1.844)],"Intake",group)
        for j in (0,1):
            rod(f"Control_Arm_{label}_{j}"+suffix,(side*.433,(-1 if j==0 else 1)*1.39,.420),
                (side*.775,(-1 if j==0 else 1)*1.30,.395),.025,"Alloy",group)
    rod("Cage_Crossbar"+suffix,(-.508,-.523,1.488),(.508,-.523,1.488),.019,"Alloy",group)
    for name,y,z,width,length,height in (("Bonnet_Scoop",1.141,1.107,.518,.407,.064),
                                         ("Roof_Scoop",-.233,1.574,.410,.426,.071)):
        x=width*.5
        front,rear=y+length*.5,y-length*.5
        tube(name+suffix,[[(-x*.96,front,z-.022),(-x*.79,front,z+height), (x*.79,front,z+height),
                          (x*.96,front,z-.022)],
                         [(-x,rear,z-.028),(-x*.91,rear,z+.019),(x*.91,rear,z+.019),(x,rear,z-.028)]],
             "TestPaint",group)
        piece(name+"_Slot",[(-x*.732,front+.002,z+.014),(x*.732,front+.002,z+.014),
              (x*.681,front+.003,z+height-.016),(-x*.681,front+.003,z+height-.016)],
              (0,-.008,0),"Intake")

    if not compact:
        for side,label in ((-1,"L"),(1,"R")):
            for axle,y in (("Front",AXLE),("Rear",-AXLE)):
                rod(f"{axle}_Underbody_Arm_{label}"+suffix,(side*.407,y-.189,.363),
                    (side*.779,y,.378),.020,"Machined",group)
                rod(f"{axle}_Halfshaft_{label}"+suffix,(side*.160,y,.369),
                    (side*.784,y,.411),.019,"Alloy",group)
        for i in range(-5,6):
            x=i*.066
            start=(x,wrap_y(RANGE[1],x,.465)-.066,.465)
            end=(x,wrap_y(RANGE[1],x,.612)-.065,.612)
            rod(f"Radiator_Core_{i+6:02}"+suffix,start,end,.009,"Trim",group,sides=4)
    for index,(y,w,l) in enumerate(((1.600,1.13,.658),(-1.660,1.13,.514))):
        piece(f"End_SkidPlate_{index+1}",[(-w*.41,y-l*.5,.293),(w*.41,y-l*.5,.293),
              (w*.50,y-l*.29,.286),(w*.50,y+l*.29,.286),(w*.37,y+l*.5,.297),
              (-w*.37,y+l*.5,.297),(-w*.50,y+l*.29,.286),(-w*.50,y-l*.29,.286)],
              (0,0,.039),"Alloy")
    block("Dash",(0,.515,.966),(1.400,.386,.180),"Cabin")
    block("Cluster",(-.339,.313,.983),(.293,.075,.086),"Intake")
    block("Console",(0,.034,.644),(.258,.797,.118),"Cabin")
    rod("Gear_Lever"+suffix,(.061,.039,.674),(.069,.075,.852),.014,"Machined",group)
    block("Gear_Knob",(.069,.075,.848),(.045,.050,.042),"Trim")
    center=Vector((-.339,.256,.961))
    rings = [[center+Vector(((.123+.013*math.cos(t))*math.cos(a),
                              math.sin(t)*.013,(.123+.013*math.cos(t))*math.sin(a)))
              for t in (math.tau*k/5 for k in range(5))]
             for a in (math.tau*i/(12 if compact else 18) for i in range(12 if compact else 18))]
    tube("SteeringWheel"+suffix,rings,"Rubber",group,loop=True,smooth=True)
    rod("SteeringWheel_CrossSpoke"+suffix,(-.439,.254,.961),(-.239,.254,.961),.016,"Trim",group)
    if not compact:
        for i in range(3):
            block(f"Pedal_{i+1}",(-.499+i*.105,.553,.672),(.058,.034,.087),"Alloy")
    piece("Center_SkidPlate",[(-.488,-1.016,.295),(.488,-1.016,.295),(.551,-.865,.292),
          (.528,.872,.287),(.399,1.028,.287),(-.399,1.028,.287),(-.528,.872,.287),
          (-.551,-.865,.292)],(0,0,.041),"Trim")
    if not compact:
        for side,label in ((-1,"L"),(1,"R")):
            block("Rocker_Guard_"+label,(side*.583,-.044,.312),(.147,1.680,.043),"Alloy")
            rod("Exhaust_Underfloor_"+label+suffix,(side*.289,-.603,.332),
                (side*.566,-1.832,.425),.037,"Machined",group,sides=8)
        for i in (-1,1):
            rod(f"SkidPlate_Strake_{i+2}"+suffix,(i*.347,-.902,.279),
                (i*.347,.924,.279),.016,"Alloy",group,sides=4)

kit(detail_group,"_LOD0")
if not args.draft:
    kit(lod_group,"_LOD1",True)

def lathe(name, center, side, profile, segments, finish, group, parent, tread=False):
    cx,cy,cz = center
    points = []
    for row, (depth,radius) in enumerate(profile):
        for step in range(segments):
            angle = math.tau*step/segments
            r = radius
            if tread and row in (3,4,5,6):
                r += min(.405-radius,.023) if (step+row//2)%2==0 else -.012
                angle += (.043 if row%2==0 else -.043)
            points.append((cx+side*depth,cy+r*math.cos(angle),cz+r*math.sin(angle)))
    return make_mesh(name,points,strip_faces(len(profile),segments,True),finish,group,parent,smooth=False)

def wheel_parts(label,center,side,spin,knuckle,group,level):
    suffix=f"_{label}_LOD{level}"
    segments=24 if level==0 else 16
    tire = [(-.079,.205),(-.112,.247),(-.124,.341),(-.110,.371),(-.081,.395),
            (.071,.395),(.104,.377),(.124,.341),(.112,.247),(.079,.205)]
    if level:
        tire=[(-.073,.205),(-.122,.332),(-.080,.405),(.080,.405),
              (.122,.332),(.073,.205)]
    lathe("Tire"+suffix,center,side,tire,segments,"Rubber",group,spin,tread=level==0)
    lathe("Rim"+suffix,center,side,[(.130,.197),(.121,.216),(.095,.218),(-.070,.212),
          (-.083,.187),(.104,.176)],segments,"Alloy",group,spin)
    if level==0:
        lathe("Ring"+suffix,center,side,[(.132,.199),(.126,.213),(.118,.212),(.124,.194)],
              segments,"Machined",group,spin)
    cx,cy,cz=center
    spokes=8 if level==0 else 6
    for i in range(spokes):
        base=i*math.tau/spokes
        outline=[]
        for depth,radius,angle in ((.109,.049,-.33),(.109,.175,-.116),(.119,.186,.059),
                                   (.116,.128,.089),(.115,.053,.36)):
            angle += base
            outline.append((cx+side*depth,cy+radius*math.cos(angle),cz+radius*math.sin(angle)))
        prism(f"Spoke_{i:02}"+suffix,outline,(-side*.026,0,0),"Alloy",group,spin)
    rod("Hub"+suffix,(cx+side*.071,cy,cz),(cx+side*.125,cy,cz),.055,"Machined",group,spin,8)
    if level==0:
        lathe("Rotor"+suffix,center,side,[(.042,.050),(.038,.152),(.057,.152),(.062,.050)],
              16,"Machined",group,knuckle)

for axle,y in (("Front",AXLE),("Rear",-AXLE)):
    for side,label in ((-1,"Left"),(1,"Right")):
        key=axle+label
        center=(side*TRACK,y,HUB)
        knuckle=empty("Knuckle_"+key,running,chassis,center)
        spin=empty("Wheel_"+key,running,knuckle,center)
        wheel_parts(key,center,side,spin,knuckle,running,0)
        if not args.draft:
            wheel_parts(key,center,side,spin,knuckle,lod_group,1)

proxies=[]
for label,point,size in (("Sills",(0,-.03,.522),(1.512,3.45,.386)),
                         ("Cab",(0,-.223,1.151),(1.246,1.42,.722)),
                         ("Nose",(0,1.779,.592),(1.443,.60,.433))):
    name=f"COL_{ID}_{label}"
    proxy=cuboid(name,point,size,"Cabin",collision)
    proxy.display_type="WIRE"
    proxy.hide_render=True
    proxies.append(name)

def inspect():
    summary=collections.Counter()
    dg=bpy.context.evaluated_depsgraph_get()
    for obj in asset.all_objects:
        if obj.type!="MESH":
            continue
        graph_obj=obj.evaluated_get(dg)
        data=graph_obj.to_mesh()
        data.calc_loop_triangles()
        summary["Proxy" if obj.name.startswith("COL_") else obj.name[-4:]]+=len(data.loop_triangles)
        bm=bmesh.new()
        bm.from_mesh(data)
        odd=[edge for edge in bm.edges if not edge.is_manifold or not edge.is_contiguous]
        loose = [vertex for vertex in bm.verts if not vertex.link_edges]
        bad=[face for face in bm.faces if face.calc_area()<1e-10]
        if odd or bad or loose:
            print("INVALID",obj.name,"edges",len(odd),"faces",len(bad),"loose vertices",len(loose),
                  [(tuple(round(v,4) for v in e.verts[0].co),len(e.link_faces)) for e in odd[:24]])
        if obj.name.startswith("Continuous_Exterior") and not args.draft:
            assert not odd and not bad and not loose, f"{obj.name} has a break in the shell"
            points = {tuple(round(n,5) for n in vertex.co) for vertex in bm.verts}
            assert points == {(-x,y,z) for x,y,z in points}, f"{obj.name} is not bilateral"
        bm.free()
        graph_obj.to_mesh_clear()
    print("REFINED_AUDIT",dict(summary))

inspect()
for obj in lod_group.objects:
    obj.hide_set(True)
    obj.hide_render=True

args.output.parent.mkdir(parents=True,exist_ok=True)
args.previews.mkdir(parents=True,exist_ok=True)
image=bpy.data.images["T_ModernRallyCoupe_TestPaint.png"]
texture=ROOT/recipe["textureDependencies"][0]
image.filepath="//"+os.path.relpath(texture,args.output.resolve().parent)
camera=scene.camera
camera.data.type="ORTHO"
camera.data.ortho_scale=5.15
camera.location=(4.8,7.3,3.05)
camera.rotation_euler=(Vector((0,.13,.80))-camera.location).to_track_quat("-Z","Y").to_euler()
scene.cycles.device="CPU"
scene.cycles.samples=22
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.render.resolution_x=1400 if not args.draft else 1000
scene.render.resolution_y=910 if not args.draft else 655
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=="VIEW_3D":
            view=area.spaces.active
            view.region_3d.view_distance=6.55
            view.region_3d.view_location=(0,0,.88)
            view.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
            view.overlay.show_extras=False
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(args.output.resolve()),relative_remap=False)
if not args.draft:
    recipe["assetId"]=ID
    recipe["collection"]=ID
    recipe["assetName"]="Modern Rally Coupe 01 – Refined"
    recipe["physics"]["compound"]=proxies
    recipe["physics"]["vehicle"]["wheelRadius"]=HUB
    recipe["physics"]["vehicle"]["suspensionDistance"]=.106
    (ROOT/"Config"/f"{ID}.json").write_text(json.dumps(recipe,indent=2)+"\n")

views=[("Front_ThreeQuarter",(4.8,7.3,3.05),(0,.13,.80)),
       ("Rear_ThreeQuarter",(-5.0,-7.5,3.15),(0,-.12,.83))]
for name,position,target in (() if args.no_render else views):
    camera.location=position
    camera.rotation_euler=(Vector(target)-camera.location).to_track_quat("-Z","Y").to_euler()
    scene.render.filepath=str((args.previews/f"{name}.png").resolve())
    bpy.ops.render.render(write_still=True)
