"""Build the Flash 72 modeling source from the upper half of the supplied sheet.

Run with Blender --background --python-exit-code 1 --python <this file>.
Use -- --draft to write to /tmp for visual iteration on the authoring script.
"""
import argparse
import math
import sys
import tempfile
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Core"))
from project_config import ROOT, linear_color

ASSET_ID = "Vehicle_Flash72_01"
SOURCE = ROOT / f"Blender/Assets/Vehicles/Flash72/{ASSET_ID}.blend"
PREVIEWS = ROOT / "Blender/Renders/Vehicles/Flash72"
SIDES = ((-1, "L"), (1, "R"))
AXLES = ((1.36, "Front"), (-1.33, "Rear"))
HALF_TRACK = .755
WHEEL_RADIUS = .411
TIRE_HALF = .145
COLORS = {
    "Body": ("#e9ddcb", .41, .08),
    "Glass_Opaque": ("#171e2b", .35, .02),
    "Seal": ("#21232a", .65, .03),
    "Flare": ("#353b49", .53, .05),
    "Bumper": ("#2b2e37", .57, .12),
    "Grille": ("#1d1f24", .60, .12),
    "Bed": ("#353337", .69, .12),
    "Steel": ("#504c4b", .51, .38),
    "Skid": ("#b4a28f", .46, .38),
    "Tire": ("#242328", .79, .00),
    "Tread": ("#2b292e", .78, .00),
    "Rim": ("#414149", .43, .33),
    "RimLip": ("#bbb0a0", .38, .45),
    "Lamp_Head": ("#f4e3bb", .30, .05),
    "Lamp_Aux": ("#eace9d", .29, .06),
    "Lamp_Marker": ("#df862e", .40, .04),
    "Lamp_Tail": ("#a52b24", .37, .07),
    "Lamp_Stop": ("#d4422a", .31, .04),
    "Tow": ("#b4502d", .49, .21),
}


def collection(name, parent):
    result = bpy.data.collections.new(name)
    parent.children.link(result)
    return result


def empty(name, group, parent=None, location=(0, 0, 0), size=.10):
    result = bpy.data.objects.new(name, None)
    group.objects.link(result)
    result.parent = parent
    result.location = location
    result.empty_display_size = size
    return result


def material(name, color, roughness, metal):
    result = bpy.data.materials.new("M_Flash72_" + name)
    rgba = (*linear_color(color), 1)
    result.diffuse_color = rgba
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metal
    if name == "Glass_Opaque":
        shader.inputs["Specular IOR Level"].default_value = .14
    return result


def walls(count, rows, loop=False, cap=False):
    faces = []
    for i in range(rows if loop else rows - 1):
        a, b = i * count, ((i + 1) % rows) * count
        for j in range(count):
            k = (j + 1) % count
            faces.append((a+j, a+k, b+k, b+j))
    if cap:
        faces.append(tuple(reversed(range(count))))
        faces.append(tuple(range((rows-1)*count, rows*count)))
    return faces


class Mesh:
    def __init__(self):
        self.points, self.faces, self.slots, self.smooth = [], [], [], []

    def add(self, points, faces, slot, smooth=False):
        offset = len(self.points)
        self.points.extend(points)
        self.faces.extend(tuple(offset + i for i in face) for face in faces)
        self.slots.extend([slot] * len(faces))
        self.smooth.extend([smooth] * len(faces))

    def rings(self, rings, slot, loop=False, cap=True, smooth=False):
        self.add([p for ring in rings for p in ring],
                 walls(len(rings[0]), len(rings), loop, cap), slot, smooth)

    def solid_grid(self, rows, offset, slot):
        columns, height = len(rows[0]), len(rows)
        top = [tuple(p) for row in rows for p in row]
        thickness = [tuple(Vector(p) + Vector(offset)) for p in top]
        faces = [(i*columns+j, i*columns+j+1, (i+1)*columns+j+1, (i+1)*columns+j)
                 for i in range(height-1) for j in range(columns-1)]
        n = len(top)
        rim = [*range(columns),
               *(i*columns+columns-1 for i in range(1, height)),
               *((height-1)*columns+j for j in range(columns-2, -1, -1)),
               *(i*columns for i in range(height-2, 0, -1))]
        back = [tuple(n+i for i in reversed(face)) for face in faces]
        side = [(a, b, b+n, a+n) for a, b in zip(rim, rim[1:] + rim[:1])]
        self.add(top + thickness, faces + back + side, slot)

    def prism(self, points, offset, slot):
        self.rings([points, [tuple(Vector(p) + Vector(offset)) for p in points]], slot)

    def y_box(self, x, y, z, width, depth, height, corner, slot, bevel=.012):
        """Three ring pairs give the fascia parts real edge breaks."""
        chamfer = min(bevel, depth*.26, width*.19, height*.19)
        rings = []
        for pos, inset in ((-depth/2, chamfer), (-depth/2+chamfer, 0),
                           (depth/2-chamfer, 0), (depth/2, chamfer)):
            rings.append([(x+a, y+pos, z+b)
                          for a,b in rectangle(width/2-inset, height/2-inset,
                                               max(.001, corner-inset*.4))])
        self.rings(rings, slot)

    def box(self, location, size, slot, bevel=.012):
        x, y, z = location
        a, b, c = (d/2 for d in size)
        bevel = min(a*.3, b*.3, c*.3, bevel)
        self.rings([[(x+u, y+v, z+h) for u,v in rectangle(a-inset, b-inset, bevel*1.2)]
                    for h, inset in ((-c, bevel), (-c+bevel, 0), (c-bevel, 0), (c, bevel))], slot)

    def pipe(self, points, radius, slot, sides=8, loop=False, smooth=False):
        centers = [Vector(p) for p in points]
        count = len(points)
        tangents = []
        for i, center in enumerate(centers):
            before = centers[(i-1)%count] if i or loop else center
            after = centers[(i+1)%count] if i < count-1 or loop else center
            tangents.append(((after-center).normalized()+(center-before).normalized()).normalized())
        guide = Vector((1, 0, 0) if abs(tangents[0].x) < .86 else (0, 0, 1))
        rings = []
        for center, tangent in zip(centers, tangents):
            guide = (guide - guide.dot(tangent)*tangent).normalized()
            cross = tangent.cross(guide)
            rings.append([tuple(center + radius*(guide*math.cos(a) + cross*math.sin(a)))
                          for a in angles(sides)])
        self.rings(rings, slot, loop, not loop, smooth)

    def build(self, name, group, parent, materials):
        data = bpy.data.meshes.new(name)
        data.from_pydata(self.points, [], self.faces)
        if data.validate():
            raise RuntimeError(f"Invalid generated mesh {name}")
        slots = list(dict.fromkeys(self.slots))
        for slot in slots:
            data.materials.append(materials[slot])
        for poly, slot, smooth in zip(data.polygons, self.slots, self.smooth, strict=True):
            poly.material_index = slots.index(slot)
            poly.use_smooth = smooth
        edit = bmesh.new()
        edit.from_mesh(data)
        bmesh.ops.recalc_face_normals(edit, faces=list(edit.faces))
        edit.to_mesh(data)
        edit.free()
        data.update()
        obj = bpy.data.objects.new(name, data)
        group.objects.link(obj)
        obj.parent = parent
        return obj


def rectangle(half_width, half_height, corner):
    a, b = half_width, half_height
    c = min(corner, a*.75, b*.75)
    return [(-a+c,-b), (a-c,-b), (a,-b+c), (a,b-c),
            (a-c,b), (-a+c,b), (-a,b-c), (-a,-b+c)]


def angles(count):
    return [i*math.tau/count for i in range(count)]


def toward(points, factor):
    center = sum((Vector(p) for p in points), Vector()) / len(points)
    return [tuple(center + factor*(Vector(p)-center)) for p in points]


def insert_frame(outline, opening, offset, slot):
    frame = Mesh()
    frame.rings([outline, opening,
                 [tuple(Vector(p)+Vector(offset)) for p in opening],
                 [tuple(Vector(p)+Vector(offset)) for p in outline]], slot, loop=True, cap=False)
    return frame


# Longitudinal coordinates were traced from the side view against the 4.20 m length.
# Keeping both lips in shared profiles also keeps the body shell out of the wheel volume.
FRONT_OUTER = [(1.965,.749),(1.820,.807),(1.753,.946),(1.668,1.064),
               (1.105,1.064),(1.038,1.012),(.955,.848),(.804,.484)]
FRONT_INNER = [(1.952,.742),(1.773,.773),(1.703,.908),(1.617,.973),
               (1.132,.973),(1.076,.935),(1.006,.806),(.885,.495)]
REAR_OUTER = [(-.745,.470),(-.879,.812),(-.954,.998),(-1.041,1.062),
              (-1.620,1.062),(-1.708,1.007),(-1.766,.883),(-1.865,.655)]
REAR_INNER = [(-.846,.470),(-.954,.779),(-1.027,.918),(-1.090,.973),
              (-1.581,.973),(-1.647,.925),(-1.705,.818),(-1.776,.655)]


def front_fender_and_hood(emit):
    # Continuous longitudinal strips preserve the bonnet breaklines in the wireframe.
    sections = [
        (2.034,.648,1.133,1.154,1.169,1.171),
        (1.985,.700,1.161,1.193,1.211,1.214),
        (1.850,.733,1.202,1.229,1.251,1.255),
        (1.635,.745,1.226,1.251,1.279,1.282),
        (1.185,.748,1.245,1.267,1.287,1.292),
        (.848,.729,1.249,1.265,1.284,1.287),
        (.746,.705,1.245,1.256,1.272,1.273),
    ]
    hood = Mesh()
    hood.solid_grid([[(x,y,z) for x,z in
                      [(-w,edge),(-w+.085,shoulder),(-.405,crown),(-.286,crown+.005),
                       (0,mid),(.286,crown+.005),(.405,crown),(w-.085,shoulder),(w,edge)]]
                     for y,w,edge,shoulder,crown,mid in sections], (0,0,-.023), "Body")
    emit("Hood_Shell", hood)
    scoop = Mesh()
    rows = [(1.541,.237,1.280,1.299), (1.473,.260,1.287,1.326),
            (1.401,.260,1.287,1.332), (1.202,.224,1.289,1.309),
            (1.104,.185,1.285,1.292)]
    scoop.solid_grid([[(x,y,z) for x,z in
                       [(-w,base),(-w+.036,top),(.0,top+.002),(w-.036,top),(w,base)]]
                      for y,w,base,top in rows], (0,0,-.007), "Body")
    emit("Hood_Scoop", scoop)
    inlet = Mesh()
    inlet.y_box(0,1.484,1.308,.423,.018,.024,.006,"Grille",.003)
    emit("Hood_Scoop_Inlet", inlet)
    for side, tag in SIDES:
        side_shell = Mesh()
        side_shell.solid_grid([[(side*(w-.012),y,low), (side*w,y,edge-.084),
                                (side*(w-.008),y,edge-.038), (side*(w-.019),y,edge-.017)]
                               for y,w,low,edge in (
            (2.024,.682,.748,1.176),(1.965,.711,.749,1.183),
            (1.820,.738,.807,1.207),(1.753,.746,.946,1.220),
            (1.668,.747,1.064,1.228),(1.105,.748,1.064,1.248),
            (1.038,.748,1.012,1.248),(.955,.744,.848,1.249),
            (.804,.738,.484,1.247),(.747,.726,.483,1.247),
        )], (-side*.034,0,0), "Body")
        emit(f"Fender_Front_{tag}", side_shell)
        details = Mesh()
        details.box((side*.382,.918,1.287),(.034,.066,.013),"Steel",.005)
        details.box((side*.415,1.821,1.254),(.037,.048,.014),"Steel",.005)
        emit(f"Hood_Pins_{tag}", details)


def flare(emit, name, side, outer, inner):
    body = Mesh()
    profiles = [
        (.720, outer), (.766, outer),
        (.827, [(.24*a+.76*c,.24*b+.76*d) for (a,b),(c,d) in zip(inner,outer)]),
        (.850, inner),
        (.823, [(y,z-.022) for y,z in inner]),
        (.624, [(y,z-.017) for y,z in inner]),
        (.623, [(.69*a+.31*c,.69*b+.31*d) for (a,b),(c,d) in zip(inner,outer)]),
    ]
    # Along the arch, each station is one closed contour across the flare section.
    contours = [[(side*x, values[i][0], values[i][1]) for x,values in profiles]
                for i in range(len(outer))]
    body.rings(contours, "Flare")
    emit(name, body)


def door_and_bed(emit, hinges):
    for side, tag in SIDES:
        # Slightly crowned door faces with narrower sill and a cut behind the fender.
        stations = [
            (.752,.723,.486,1.246),(.718,.744,.470,1.247),(.57,.752,.466,1.248),
            (.13,.755,.465,1.246),(-.267,.756,.465,1.246),(-.451,.748,.467,1.248),
            (-.463,.734,.476,1.249),
        ]
        door, lower = Mesh(), Mesh()
        door.solid_grid([[(side*(x-.028),y,min(bottom+.013,.49)),
                          (side*(x-.007),y,.647),(side*x,y,1.080),
                          (side*(x-.021),y,1.205),(side*(x-.047),y,top)]
                         for y,x,bottom,top in stations], (-side*.042,0,0), "Body")
        lower.solid_grid([[(side*(x-.025),y,bottom), (side*(x+.004),y,.497),
                           (side*(x+.006),y,.621), (side*(x-.002),y,.659)]
                          for y,x,bottom,_ in stations], (-side*.018,0,0), "Flare")
        emit(f"Door_{tag}_Outer", door, hinges[tag])
        emit(f"Door_{tag}_LowerCladding", lower, hinges[tag])
        handle = Mesh()
        handle.box((side*.749,-.184,1.139),(.027,.178,.046),"Seal",.008)
        handle.box((side*.767,-.182,1.143),(.016,.146,.027),"Steel",.006)
        emit(f"Door_{tag}_Handle", handle, hinges[tag])

        bed_side, rail, lower_quarter = Mesh(), Mesh(), Mesh()
        data = ((-.474,.743,.471,1.245),(-.623,.746,.468,1.25),(-.745,.750,.470,1.266),
                (-.879,.751,.812,1.278),(-.954,.751,.998,1.279),
                (-1.041,.751,1.062,1.280),(-1.620,.747,1.062,1.284),
                (-1.708,.744,1.007,1.284),(-1.766,.744,.883,1.280),
                (-1.865,.739,.655,1.276),(-1.972,.725,.708,1.263),(-2.038,.690,.729,1.224))
        bed_side.solid_grid([[(side*(x-.013),y,low), (side*x,y,low+(1.13-low)*.60),
                              (side*(x-.008),y,top-.035),(side*(x-.037),y,top)]
                             for y,x,low,top in data], (-side*.040,0,0), "Body")
        rail.solid_grid([[(side*(x-.036),y,top-.003),(side*(x-.056),y,top+.005),
                          (side*(x-.114),y,top+.003),(side*(x-.131),y,top-.027)]
                         for y,x,_,top in data], (0,0,-.041), "Body")
        lower_quarter.prism([(side*.749,-.472,.642),(side*.763,-.826,.642),
                             (side*.757,-.754,.475),(side*.740,-.473,.475)],(-side*.021,0,0),"Flare")
        emit(f"Bed_OuterQuarter_{tag}", bed_side)
        emit(f"Bed_TopRail_{tag}", rail)
        emit(f"Bed_Sill_{tag}", lower_quarter)
        liner = Mesh()
        liner.solid_grid([[(side*.533,y,.861),(side*.613,y,.907),(side*.635,y,z)]
                          for y,z in ((-.54,1.202),(-.85,1.243),(-1.45,1.250),(-1.97,1.224))],
                         (side*.048,0,0),"Bed")
        emit(f"Bed_InnerLiner_{tag}", liner)
        flare(emit, f"WheelArch_Front_{tag}", side, FRONT_OUTER, FRONT_INNER)
        flare(emit, f"WheelArch_Rear_{tag}", side, REAR_OUTER, REAR_INNER)
        step = Mesh()
        step.pipe([(side*.71,.71,.446),(side*.795,.62,.438),(side*.801,.47,.429),
                   (side*.801,-.341,.429),(side*.779,-.498,.438),(side*.71,-.567,.463)],
                  .044,"Bumper",8)
        step.box((side*.791,.08,.464),(.120,.86,.034),"Grille",.013)
        emit(f"RockSlider_{tag}", step)
    floor = Mesh()
    floor.box((0,-1.275,.845),(1.13,1.49,.098),"Bed",.034)
    floor.y_box(0,-.515,1.043,1.278,.090,.43,.081,"Body",.023)
    for x in (-.47,-.353,-.235,-.118,0,.118,.235,.353,.47):
        floor.box((x,-1.263,.897),(.035,1.380,.022),"Bed",.007)
    emit("Bed_PressedFloor_and_Bulkhead", floor)


def cabin(emit, hinges):
    roof = Mesh()
    roof.solid_grid([[(x,y,z) for x,z in
                      [(-w,lip),(-w+.058,edge),(0,crown),(w-.058,edge),(w,lip)]]
                     for y,w,lip,edge,crown in (
       (.370,.511,1.644,1.666,1.677),(.311,.539,1.675,1.700,1.711),
       (.206,.555,1.689,1.708,1.720),(-.331,.553,1.689,1.710,1.720),
       (-.449,.539,1.664,1.694,1.710),(-.501,.522,1.646,1.664,1.679),
    )], (0,0,-.026), "Body")
    emit("Cab_Roof", roof)

    windshield_outline = [(-.689,.755,1.248),(.689,.755,1.248),(.669,.698,1.298),
                          (.530,.326,1.668),(.479,.309,1.684),(-.479,.309,1.684),
                          (-.530,.326,1.668),(-.669,.698,1.298)]
    win_open = [(-.630,.724,1.276),(.630,.724,1.276),(.612,.692,1.304),
                (.493,.355,1.641),(.457,.340,1.656),(-.457,.340,1.656),
                (-.493,.355,1.641),(-.612,.692,1.304)]
    frame = insert_frame(windshield_outline, win_open, (0,-.047,-.023), "Body")
    emit("Cab_WindshieldFrame", frame)
    opening = toward(win_open,.922)
    seal = insert_frame(win_open, opening, (0,-.015,-.010), "Seal")
    emit("Cab_WindshieldSeal", seal)
    pane = Mesh()
    pane.prism([(x,y-.012,z-.005) for x,y,z in opening], (0,-.014,-.009), "Glass_Opaque")
    emit("Glass_Windshield", pane)

    back_outer = [(-.703,-.527,1.233),(.703,-.527,1.233),(.669,-.522,1.379),
                  (.545,-.492,1.654),(.476,-.486,1.677),(-.476,-.486,1.677),
                  (-.545,-.492,1.654),(-.669,-.522,1.379)]
    back_open = toward(back_outer,.855)
    emit("Cab_BacklightFrame", insert_frame(back_outer,back_open,(0,.052,0),"Body"))
    back_pane = toward(back_open,.95)
    emit("Cab_BacklightSeal", insert_frame(back_open,back_pane,(0,.018,0),"Seal"))
    glass = Mesh()
    glass.prism([(x,y+.010,z) for x,y,z in back_pane], (0,.015,0), "Glass_Opaque")
    emit("Glass_Rear", glass)

    for side, tag in SIDES:
        def side_outline(yz):
            return [(side*(.701-(z-1.250)*.379),y,z) for y,z in yz]
        main = side_outline([(.746,1.245),(.350,1.659),(.298,1.682),(-.222,1.682),
                             (-.267,1.666),(-.283,1.256),(-.250,1.239),(.694,1.238)])
        quarter = side_outline([(-.291,1.245),(-.273,1.657),(-.301,1.683),(-.438,1.674),
                                (-.487,1.647),(-.527,1.261),(-.502,1.246)])
        for name, outline, parent, inset in (
            ("Door",main,hinges[tag],.902), ("Quarter",quarter,None,.776),
        ):
            frame_open = toward(outline,inset)
            emit(f"Cab_{name}Frame_{tag}",insert_frame(outline,frame_open,(-side*.043,0,0),"Body"),
                 parent)
            pane_open = toward(frame_open,.941)
            emit(f"Cab_{name}Seal_{tag}",insert_frame(frame_open,pane_open,(-side*.009,0,0),"Seal"),
                 parent)
            pane = Mesh()
            pane.prism([(x-side*.006,y,z) for x,y,z in pane_open],(-side*.018,0,0),"Glass_Opaque")
            emit(f"Glass_{name}_{tag}", pane, parent)

        mirror = Mesh()
        mirror.box((side*.696,.606,1.277),(.092,.098,.071),"Seal",.013)
        mirror.pipe([(side*.711,.591,1.295),(side*.77,.580,1.326),(side*.809,.571,1.337)],
                    .027,"Bumper",8)
        mirror.y_box(side*.810,.541,1.343,.161,.103,.103,.028,"Bumper",.011)
        emit(f"Mirror_Housing_{tag}", mirror, hinges[tag])
        reflector = Mesh()
        reflector.y_box(side*.810,.485,1.345,.131,.014,.077,.021,"Glass_Opaque",.003)
        emit(f"Mirror_Insert_{tag}", reflector, hinges[tag])
    wipers = Mesh()
    for x in (-.444,.125):
        wipers.pipe([(x,.724,1.273),(x+.061,.713,1.297),(x+.244,.651,1.335)],
                    .010,"Grille",6)
        wipers.pipe([(x+.075,.704,1.307),(x+.329,.664,1.326)], .012,"Grille",6)
    emit("Windshield_Wipers", wipers)


def cage_and_rack(emit):
    cage = Mesh()
    tube = [(-.665,-.595,1.260),(-.627,-.576,1.507),(-.566,-.557,1.739),
            (-.505,-.564,1.812),(-.446,-.582,1.825),(.446,-.582,1.825),
            (.505,-.564,1.812),(.566,-.557,1.739),(.627,-.576,1.507),(.665,-.595,1.260)]
    cage.pipe(tube,.035,"Bumper",10, smooth=True)
    cage.pipe([(-.605,-.602,1.481),(.605,-.602,1.481)],.025,"Bumper",8)
    for side, tag in SIDES:
        brace = Mesh()
        brace.pipe([(side*.503,-.567,1.788),(side*.548,-.766,1.755),
                    (side*.607,-1.299,1.409),(side*.646,-1.504,1.275)],
                   .032,"Bumper",9,smooth=True)
        brace.pipe([(side*.590,-.610,1.478),(side*.618,-1.240,1.461)],
                   .022,"Bumper",8)
        brace.box((side*.646,-1.485,1.272),(.113,.167,.033),"Bumper",.013)
        brace.box((side*.660,-.605,1.267),(.117,.154,.039),"Bumper",.013)
        emit(f"Bed_CageBrace_{tag}", brace)
    emit("Bed_Cage_MainHoop", cage)
    rack = Mesh()
    perimeter = [(-.398,.226,1.780),(.398,.226,1.780),(.490,.155,1.779),
                 (.489,-.327,1.774),(.429,-.416,1.773),(-.429,-.416,1.773),
                 (-.489,-.327,1.774),(-.490,.155,1.779)]
    rack.pipe(perimeter,.023,"Bumper",8,loop=True,smooth=True)
    for y in (-.330,.099):
        rack.pipe([(-.485,y,1.775),(.485,y,1.775)],.018,"Bumper",8)
        for sign,_ in SIDES:
            rack.box((sign*.452,y,1.730),(.100,.089,.086),"Bumper",.013)
    rack.y_box(0,.233,1.786,.875,.074,.059,.016,"Bumper",.008)
    emit("Roof_LampRack", rack)


def radial(axis, center, cross_section, count, slot, mesh, close=False, smooth=False):
    """Turn an axial/radial cross-section into quad rings."""
    x, y, z = center
    rings = []
    for offset, radius in cross_section:
        rings.append([(x+offset,y+radius*math.sin(a),z+radius*math.cos(a))
                      if axis == "X" else (x+radius*math.sin(a),y+offset,z+radius*math.cos(a))
                      for a in angles(count)])
    mesh.rings(rings,slot,loop=close,cap=not close,smooth=smooth)


def bumper(emit, front):
    direction = 1 if front else -1
    label = "Front" if front else "Rear"
    outline = [(-.710,1.839),(-.784,1.825),(-.782,1.943),(-.739,2.011),(-.678,2.071),
               (-.526,2.100),(-.419,2.092),(.419,2.092),(.526,2.100),(.678,2.071),
               (.739,2.011),(.782,1.943),(.784,1.825),(.710,1.839)]
    shape = Mesh()
    low, high = (.622,.804) if front else (.610,.793)
    shape.rings([[(x*scale,direction*(1.94+(y-1.94)*scale),z) for x,y in outline]
                 for z,scale in ((low,.927),(low+.021,1),(high-.024,1),(high,.982))],
                "Bumper")
    emit(label+"_Bumper",shape)
    for side,tag in SIDES:
        trim, lens, tow = Mesh(), Mesh(), Mesh()
        trim.y_box(side*.588,direction*2.078,(low+high)/2,.120,.023,.062,.014,"Grille",.008)
        lens.y_box(side*.588,direction*2.090,(low+high)/2,.083,.015,.036,.010,"Lamp_Marker",.004)
        emit(f"{label}_BumperMarkerHousing_{tag}",trim)
        emit(f"Lens_{label}_BumperMarker_{tag}",lens)
        tow.box((side*.519,direction*1.970,.607),(.123,.115,.080),"Grille",.016)
        ring = [(side*.520+x,direction*(2.00+.22*z),.554+z)
                for x,z in rectangle(.034,.047,.022)]
        tow.pipe(ring,.013,"Tow",7,loop=True,smooth=True)
        emit(f"TowEye_{label}_{tag}",tow)


def front_skid(emit):
    # Model all six perforations with boundary walls in the same sheet.
    xs = [-.46,-.371,-.283,-.175,-.116,0,.116,.175,.283,.371,.46]
    rows = [(2.095,.652,1),(2.091,.612,1),(2.078,.568,1),(2.041,.519,.992),
            (1.985,.448,.966),(1.941,.420,.945),(1.879,.380,.904),(1.843,.372,.862)]
    holes = {(1,1),(1,8),(5,1),(5,3),(5,6),(5,8)}
    pts = [(x*scale,y-(.014 if abs(x)>.372 else 0),z+.023*(abs(x)/.46)**5)
           for y,z,scale in rows for x in xs]
    c, r = len(xs), len(rows)
    faces = [(i*c+j,i*c+j+1,(i+1)*c+j+1,(i+1)*c+j)
             for i in range(r-1) for j in range(c-1) if (i,j) not in holes]
    boundaries = {}
    for face in faces:
        for a,b in zip(face,face[1:]+face[:1]):
            key = tuple(sorted((a,b)))
            if key in boundaries:
                boundaries.pop(key)
            else:
                boundaries[key] = (a,b)
    n = len(pts)
    inside = [(x,y-.025,z+.013) for x,y,z in pts]
    reverse = [tuple(i+n for i in reversed(face)) for face in faces]
    returns = [(a,b,b+n,a+n) for a,b in boundaries.values()]
    skid = Mesh()
    skid.add(pts+inside, faces+reverse+returns, "Skid")
    emit("Front_SkidPlate_Perforated",skid)


def fascias_and_lights(emit):
    bumper(emit, True)
    bumper(emit, False)
    front_skid(emit)
    header = Mesh()
    header.y_box(0,1.942,.984,1.394,.126,.344,.065,"Body",.025)
    header.y_box(0,1.988,1.123,1.280,.089,.089,.029,"Body",.012)
    emit("Front_HeadlampPanel",header)
    grille = Mesh()
    grille.y_box(0,1.985,.991,.950,.081,.299,.065,"Seal",.019)
    grille.y_box(0,2.024,.993,.780,.027,.194,.050,"Grille",.010)
    for z,w in ((.921,.685),(.975,.722),(1.033,.744)):
        grille.y_box(0,2.045,z,w,.031,.023,.006,"Bumper",.004)
    grille.y_box(0,2.065,1.017,.120,.019,.043,.011,"Skid",.006)
    emit("Front_RecessedGrille",grille)

    tailgate = Mesh()
    tailgate.y_box(0,-1.980,1.024,1.420,.147,.511,.065,"Body",.027)
    tailgate.y_box(0,-2.050,1.046,1.153,.045,.298,.028,"Seal",.010)
    tailgate.y_box(0,-2.072,1.035,1.102,.020,.246,.020,"Grille",.008)
    tailgate.y_box(0,-2.084,1.157,.145,.028,.054,.012,"Grille",.008)
    tailgate.y_box(0,-2.086,.707,.330,.022,.107,.014,"Grille",.007)
    emit("Bed_Tailgate_and_Insert",tailgate)

    for side,tag in SIDES:
        x = side*.563
        bezel, lens, marker, side_marker, housing = Mesh(), Mesh(), Mesh(), Mesh(), Mesh()
        bezel.y_box(x,2.003,.975,.307,.116,.280,.027,"Bumper",.012)
        bezel.y_box(x,2.064,.979,.241,.025,.226,.018,"Skid",.007)
        lens.y_box(x,2.084,.979,.207,.024,.193,.014,"Lamp_Head",.007)
        marker.y_box(side*.701,2.045,.972,.050,.028,.175,.012,"Lamp_Marker",.006)
        side_marker.box((side*.727,1.878,1.023),(.024,.070,.054),"Lamp_Marker",.009)
        emit(f"Headlamp_Housing_{tag}",bezel)
        emit(f"Lens_Headlamp_{tag}",lens)
        emit(f"Lens_Front_CornerMarker_{tag}",marker)
        emit(f"Lens_Front_FenderMarker_{tag}",side_marker)
        aux, aux_lens = Mesh(), Mesh()
        aux.y_box(side*.319,2.024,.902,.104,.087,.133,.026,"Bumper",.011)
        aux.y_box(side*.319,2.072,.902,.088,.025,.107,.026,"Skid",.006)
        aux_lens.y_box(side*.319,2.087,.902,.069,.017,.084,.019,"Lamp_Aux",.006)
        emit(f"Front_AuxHousing_{tag}",aux)
        emit(f"Lens_Front_Aux_{tag}",aux_lens)
        housing.y_box(side*.638,-2.021,1.022,.164,.101,.302,.025,"Seal",.015)
        emit(f"TailLamp_Housing_{tag}",housing)
        carrier = Mesh()
        carrier.y_box(side*.648,-2.066,1.022,.139,.038,.273,.020,"Lamp_Tail",.009)
        carrier.prism([(side*.708,-2.078,.900),(side*.713,-2.033,.908),
                       (side*.714,-2.033,1.141),(side*.708,-2.078,1.151)],(-side*.009,0,0),"Lamp_Tail")
        emit(f"Lens_Tail_Backplate_{tag}",carrier)
        for index,(z,height,slot) in enumerate(((1.106,.046,"Lamp_Stop"),(1.031,.044,"Lamp_Marker"),
                                               (.956,.044,"Lamp_Stop")),1):
            strip = Mesh()
            strip.y_box(side*.648,-2.089,z,.104,.020,height,.011,slot,.004)
            emit(f"Lens_Tail_{tag}_Segment{index}",strip)

    for index,x in enumerate((-.327,-.109,.109,.327),1):
        barrel, lens = Mesh(), Mesh()
        barrel.box((x,.221,1.814),(.079,.104,.083),"Bumper",.012)
        radial("Y",(x,.224,1.899),[(-.103,.062),(-.082,.081),(-.016,.085),
                                  (.043,.085),(.063,.075)],16,"Bumper",barrel,smooth=True)
        radial("Y",(x,.224,1.899),[(.054,.077),(.071,.077),(.080,.071),
                                  (.073,.063),(.058,.064)],16,"Skid",barrel,close=True,smooth=True)
        radial("Y",(x,.224,1.899),[(.061,.064),(.073,.064),(.083,.055)],
              16,"Lamp_Aux",lens,smooth=True)
        emit(f"Roof_Pod_{index:02d}_Housing",barrel)
        emit(f"Lens_Roof_Pod_{index:02d}",lens)


def tire_and_rim(side):
    tire, tread, rim = Mesh(), Mesh(), Mesh()
    profile = [(-.116,.211),(-TIRE_HALF,.305),(-.143,.346),(-.126,.375),
               (-.098,.388),(-.051,.392),(0,.393),(.051,.392),(.098,.388),
               (.126,.375),(.143,.346),(TIRE_HALF,.305),(.116,.211)]
    teeth = 28
    radial("X",(0,0,0),profile,teeth,"Tire",tire,close=True,smooth=True)
    for row,(x,r,span,phase) in enumerate(
        ((-.109,.396,.057,.28),(-.038,.411,.072,.05),
         (.038,.411,.072,.53),(.109,.396,.057,.78))
    ):
        slope = .014 if row in (0,2) else -.014
        for i in range(teeth):
            # Four staggered rows. Each lug is a single convex, beveled block.
            turn = (i+phase)*math.tau/teeth
            points = []
            for radius,a,b,c in ((r-.029,span/2,.034,.009),(r,span*.44,.027,.008)):
                outline = [(-a+c,-b),(a,-b),(a,b-c),(a-c,b),(-a,b),(-a,-b+c)]
                for a,b in outline:
                    bend = b + slope*a/span
                    angle = turn + bend/.40
                    crown = radius - (0 if abs(x)<.08 else .13*abs(a+x)-.014)
                    points.append((x+a, crown*math.sin(angle),crown*math.cos(angle)))
            tread.add(points,walls(6,2,cap=True),"Tread")

    radial("X",(0,0,0),[(-.121,.217),(-.122,.230),(-.105,.232),(.108,.232),
                       (.123,.230),(.123,.216),(.104,.203),(-.105,.203)],
           24,"Rim",rim,close=True,smooth=True)
    radial("X",(0,0,0),[(side*x,r) for x,r in
                       ((.115,.226),(.130,.223),(.136,.213),(.132,.197),
                        (.116,.190),(.100,.192),(.107,.211))],
           24,"RimLip",rim,close=True,smooth=True)
    radial("X",(0,0,0),[(side*x,r) for x,r in
                       ((-.087,.192),(-.032,.200),(.015,.186),(.021,.181))],
           24,"Grille",rim,smooth=True)
    for i in range(6):
        a = (i+.05)*math.tau/6
        spoke = [(.056,-.027),(.108,-.022),(.193,-.034),(.198,-.018),
                 (.194,.025),(.106,.025),(.052,.032)]
        rings = []
        for inset in (0,.021):
            rings.append([(side*(.079+.19*(r-.056)-inset),
                           r*math.sin(a)+t*math.cos(a),r*math.cos(a)-t*math.sin(a)) for r,t in spoke])
        rim.rings(rings,"Rim")
    radial("X",(0,0,0),[(side*x,r) for x,r in
                       ((.048,.071),(.085,.071),(.114,.056),(.123,.040))],16,"Rim",rim,smooth=True)
    radial("X",(0,0,0),[(side*x,r) for x,r in
                       ((.118,.032),(.137,.029),(.141,.023))],12,"Steel",rim,smooth=True)
    for a in angles(6):
        radial("X",(0,.047*math.sin(a),.047*math.cos(a)),
               [(side*.114,.0095),(side*.124,.0082)],6,"Skid",rim)
    return tire, tread, rim


def wheels(asset, chassis, bed_root, materials):
    seen = {}
    for y,axle in AXLES:
        steering = collection(axle + "_Wheels", asset)
        for side,tag in SIDES:
            location = (side*HALF_TRACK, y, WHEEL_RADIUS)
            knuckle = empty(f"Knuckle_{axle}_{tag}",steering,chassis,location,.09)
            knuckle["purpose"] = "Steering and suspension pose. Local Z is upright."
            wheel = empty(f"Wheel_{axle}_{tag}",steering,knuckle,size=.13)
            wheel["local_spin_axis"] = "X"
            wheel["tread_radius_m"] = WHEEL_RADIUS
            if tag not in seen:
                meshes = tire_and_rim(side)
                seen[tag] = [part.build(f"{axle}_{name}_{tag}",steering,wheel,materials).data
                             for name,part in zip(("Tire","Tread","Rim"),meshes)]
            else:
                for name,data in zip(("Tire","Tread","Rim"),seen[tag]):
                    obj = bpy.data.objects.new(f"{axle}_{name}_{tag}",data)
                    steering.objects.link(obj)
                    obj.parent = wheel
    pivot = empty("Bed_SpareMount",asset,bed_root,(0,-.994,1.265))
    pivot.rotation_euler.z = -math.pi/2
    pivot.scale = (.88,.91,.91)
    for name,part in zip(("Tire","Tread","Rim"),tire_and_rim(1)):
        part.build("Spare_"+name,asset,pivot,materials)


def chassis_and_axles(emit, root, bed_root):
    structure = Mesh()
    structure.box((0,.062,.681),(1.171,1.54,.250),"Grille",.035)
    structure.box((0,1.503,.846),(1.143,.959,.247),"Grille",.052)
    structure.box((0,-1.586,.792),(1.146,.717,.137),"Grille",.027)
    for y in (-1.85,-.96,-.19,.66,1.66):
        structure.box((0,y,.641),(.965,.117,.095),"Bumper",.021)
    for side,_ in SIDES:
        # Radius arms, dash crossmembers and differentials are distinct from wheel pivots.
        structure.box((side*.523,-.045,.603),(.125,3.42,.131),"Grille",.021)
        structure.box((side*.414,-.066,.525),(.077,1.55,.047),"Bumper",.012)
        structure.box((side*.435,.475,.677),(.195,.691,.094),"Bumper",.026)
        structure.box((side*.422,-.525,.676),(.247,.536,.119),"Bed",.027)
    emit("Chassis_LadderFrame_and_Floor",structure,root)
    driveline = Mesh()
    driveline.box((0,.144,.545),(.312,.456,.260),"Steel",.049)
    driveline.box((0,.429,.559),(.251,.190,.206),"Grille",.043)
    driveline.pipe([(0,.320,.543),(.024,1.176,.436)],.032,"Steel",10,smooth=True)
    driveline.pipe([(0,-.071,.503),(0,-1.139,.415)],.032,"Steel",10,smooth=True)
    exhaust = Mesh()
    exhaust.pipe([(.207,1.371,.607),(.256,.539,.501),(.362,-.350,.553),(.440,-.688,.591),
                  (.419,-1.029,.600),(.323,-1.310,.587),(.338,-1.845,.555),(.387,-1.967,.536)],
                 .024,"Steel",9)
    exhaust.y_box(.338,-1.674,.556,.147,.304,.101,.035,"Steel",.015)
    emit("Driveshafts_TransferCase",driveline,root)
    emit("Exhaust_and_Silencer",exhaust,root)
    for y,label in AXLES:
        axle = Mesh()
        pinion = .056 if label == "Front" else 0
        radial("X",(pinion,0,0),[(-.150,.091),(-.102,.136),(.065,.142),(.131,.101)],
               12,"Bumper",axle)
        axle.pipe([(-.641,0,0),(-.131+pinion,0,0)],.047,"Steel",10)
        axle.pipe([(.127+pinion,0,0),(.641,0,0)],.047,"Steel",10)
        joints = Mesh()
        for side,tag in SIDES:
            radial("X",(side*.635,0,0),[(side*x,r) for x,r in
                                       ((-.040,.078),(-.004,.102),(.041,.091))],12,"Steel",joints)
            susp = Mesh()
            anchor = Vector((side*.472,y+(.108 if label=="Front" else -.119),.817))
            end = Vector((side*.590,y,.424))
            ramp = end.lerp(anchor,.54)
            susp.pipe([end,ramp],.023,"Steel",9)
            susp.pipe([ramp,anchor],.038,"Bumper",10)
            axis = (anchor-end).normalized()
            v = axis.cross(Vector((1,0,0))).normalized()
            w = axis.cross(v)
            coil = []
            for i in range(29):
                t = i/28
                angle = math.tau*4*t
                coil.append(tuple(end.lerp(anchor,.19+.69*t) +
                                  .053*(v*math.cos(angle)+w*math.sin(angle))))
            susp.pipe(coil,.008,"Steel",6)
            toward_center = -.52 if label=="Front" else .55
            susp.pipe([(side*.582,y,.396),(side*.487,y+toward_center*.89,.513),
                       (side*.466,y+toward_center,.548)],.035,"Bumper",8)
            emit(f"Suspension_{label}_{tag}",susp,root)
        emit(f"Axle_{label}_Housing",axle,root,offset=(0,y,WHEEL_RADIUS))
        emit(f"Axle_{label}_Hubs",joints,root,offset=(0,y,WHEEL_RADIUS))
    steering = Mesh()
    steering.pipe([(-.599,1.427,.432),(-.507,1.479,.469),(.490,1.477,.469),(.593,1.430,.432)],
                  .021,"Steel",8)
    steering.pipe([(-.482,1.474,.470),(.318,1.258,.561)],.018,"Bumper",8)
    emit("Front_SteeringLinkage", steering, root)
    cradle = Mesh()
    for side,_ in SIDES:
        cradle.pipe([(side*.338,-.697,.903),(side*.338,-.855,.996),(side*.302,-.982,1.113)],
                    .024,"Bumper",8)
    cradle.box((0,-.865,1.252),(.315,.041,.088),"Bumper",.018)
    emit("Bed_SpareCarrier",cradle,bed_root)


def construct(scene, materials):
    source = collection("SOURCE_ASSETS",scene.collection)
    export = collection("EXPORT_ASSETS",scene.collection)
    asset = collection(ASSET_ID,export)
    source.children.link(asset)
    root = empty(ASSET_ID,asset,size=.22)
    root["reference_sheet"] = "References/Images/Models/Flash 72 and Pulse 27 Reference Sheet.png"
    root["units"] = "metres"
    root["orientation"] = "+Y forward; +Z up"
    root["wheelbase_m"] = 2.69
    root["track_m"] = 1.51
    visual = empty("Visual",asset,root)
    body = collection("Body_Panels",asset)
    cab = collection("Cab_and_Glass",asset)
    bed = collection("Bed_and_Cage",asset)
    front_rear = collection("Fascias_and_Lamps",asset)
    chassis = collection("Chassis_and_Suspension",asset)
    bed_root = empty("Bed_Hardware",bed,visual)
    hinges = {tag: empty(f"Door_{tag}_Hinge",cab,visual,(side*.684,.703,1.225))
              for side,tag in SIDES}
    def emitter(group):
        def emit(name, mesh, parent=None, offset=None):
            parent = parent or visual
            if parent in hinges.values():
                mesh.points = [tuple(Vector(p)-parent.location) for p in mesh.points]
            is_lens = name.startswith("Lens_")
            if is_lens:
                offset = Vector(tuple((min(p[i] for p in mesh.points) +
                                       max(p[i] for p in mesh.points)) / 2 for i in range(3)))
                mesh.points = [tuple(Vector(p)-offset) for p in mesh.points]
            obj = mesh.build(name,group,parent,materials)
            if offset is not None:
                obj.location = offset
            if is_lens:
                obj["purpose"] = "Independent surface for future emissive light material"
            return obj
        return emit

    front_fender_and_hood(emitter(body))
    door_and_bed(emitter(body),hinges)
    cabin(emitter(cab),hinges)
    cage_and_rack(emitter(bed))
    fascias_and_lights(emitter(front_rear))
    chassis_and_axles(emitter(chassis),visual,bed_root)
    wheels(asset,visual,bed_root,materials)
    return asset


def aim(obj, target, up="Y"):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat("-Z",up).to_euler()


VIEWS = {
    "FrontThreeQuarter": ((-6.2,8.6,3.67),(0,0,.97),5.78,(1320,900),False),
    "RearThreeQuarter": ((-5.8,-8.1,4.22),(0,-.10,.97),5.75,(1230,830),False),
    "Side": ((-10,0,1.0),(0,0,1.0),4.86,(1300,650),True),
    "Front": ((0,10,1.01),(0,0,1.01),2.39,(770,800),True),
    "Rear": ((0,-10,1.00),(0,0,1.00),2.38,(770,800),True),
    "Top": ((0,0,10),(0,0,0),4.79,(1220,665),True),
    "Underbody": ((0,0,-10),(0,0,0),4.79,(1220,665),True),
    "Wireframe": ((-6.2,8.6,4.1),(0,0,.95),5.65,(1320,875),False),
}


def set_camera(scene, key):
    location, target, scale, resolution, _ = VIEWS[key]
    scene.camera.location = location
    if key in ("Top","Underbody"):
        scene.camera.rotation_euler = (0,0,-math.pi/2) if key == "Top" else (math.pi,0,-math.pi/2)
    else:
        aim(scene.camera,target)
    scene.camera.data.ortho_scale = scale
    scene.render.resolution_x, scene.render.resolution_y = resolution


def studio(scene):
    studio_group = collection("MODEL_REVIEW_Studio",scene.collection)
    floor = Mesh()
    floor.box((0,0,-.086),(200,200,.174),"Floor",.018)
    surface = floor.build("Review_Ground",studio_group,None,
                          {"Floor": material("Review_Floor","#3b3740",.87,0)})
    surface.hide_set(True)
    for name,location,target,power,size,color in (
        ("Key",(-4,3.6,7),(0,0,.6),1470,4.7,(1.0,.91,.82)),
        ("Fill",(4.2,4,5.5),(0,0,1),990,5.5,(.81,.89,1.0)),
        ("Rim",(2,-5,6),(0,-.2,1),1710,4.5,(1.0,.84,.70)),
        ("Side",(-4,-4.2,3.6),(0,0,1),725,4.2,(.94,.91,1.0)),
    ):
        data = bpy.data.lights.new("Review_"+name,"AREA")
        data.energy, data.shape, data.size, data.color = power,"DISK",size,color
        light = bpy.data.objects.new(data.name,data)
        studio_group.objects.link(light)
        light.location = location
        aim(light,target)
        light.hide_set(True)
    data = bpy.data.cameras.new("Review_Camera")
    data.type = "ORTHO"
    camera = bpy.data.objects.new(data.name,data)
    studio_group.objects.link(camera)
    scene.camera = camera
    camera.hide_set(True)
    scene.world = bpy.data.worlds.new("Flash 72 Review")
    scene.world.color = (.15,.16,.19)
    background = scene.world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (.39,.41,.52,1)
    background.inputs["Strength"].default_value = .37
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 26
    scene.cycles.use_denoising = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.view_settings.view_transform = "AgX"
    set_camera(scene,"FrontThreeQuarter")
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.color_type = "MATERIAL"
                space.shading.show_cavity = True
                space.overlay.show_floor = False
                space.overlay.show_axis_x = False
                space.overlay.show_axis_y = False
                space.overlay.show_extras = False
                space.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
                space.region_3d.view_location = (0,0,.99)
                space.region_3d.view_distance = 5.97
                space.region_3d.view_perspective = "ORTHO"
    return surface


def wire_overlay(asset, scene):
    wire_group = collection("MODEL_REVIEW_Wires",scene.collection)
    line = material("Review_Wires","#293640",.86,0)
    for obj in asset.all_objects:
        if obj.type != "MESH" or obj.name.startswith(("Spare_Tread","Front_Tread","Rear_Tread")):
            continue
        over = obj.copy()
        over.data = obj.data.copy()
        over.data.materials.clear()
        over.data.materials.append(line)
        wire_group.objects.link(over)
        modifier = over.modifiers.new("Review Edges","WIREFRAME")
        modifier.thickness = .0024
        modifier.use_even_offset = False
        modifier.offset = 1
        modifier.use_boundary = True


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--draft",action="store_true")
    parser.add_argument("--views",nargs="+",choices=tuple(VIEWS))
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    draft_dir = Path(tempfile.gettempdir()) / "flash72-model"
    source = draft_dir / SOURCE.name if args.draft else SOURCE
    previews = draft_dir if args.draft else PREVIEWS
    if source.exists() and not args.draft:
        raise FileExistsError(f"Preserve the existing model at {source}. Generate a draft instead.")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.name = "Flash 72 | Modeling"
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.length_unit = "METERS"
    scene.unit_settings.scale_length = 1.0
    materials = {name:material(name,*values) for name,values in COLORS.items()}
    asset = construct(scene,materials)
    floor = studio(scene)
    source.parent.mkdir(parents=True,exist_ok=True)
    previews.mkdir(parents=True,exist_ok=True)
    scene.render.filepath = "//../../../Renders/Vehicles/Flash72/"
    bpy.ops.wm.save_as_mainfile(filepath=str(source),compress=True)
    scene.render.resolution_percentage = 63 if args.draft else 100
    scene.cycles.samples = 14 if args.draft else 26
    for key in args.views or VIEWS:
        if key == "Wireframe":
            wire_overlay(asset,scene)
        set_camera(scene,key)
        floor.hide_render = VIEWS[key][-1]
        if key == "Underbody":
            under = bpy.data.lights.new("Review_Underbody","AREA")
            under.energy,under.size = 1160,5.0
            lamp = bpy.data.objects.new(under.name,under)
            scene.collection.objects.link(lamp)
            lamp.location = (-1,-2,-4)
            aim(lamp,(0,0,.6))
        scene.render.filepath = str(previews / (key+".png"))
        bpy.ops.render.render(write_still=True)
        if key == "Underbody":
            bpy.data.objects.remove(lamp,do_unlink=True)


if __name__ == "__main__":
    main()
