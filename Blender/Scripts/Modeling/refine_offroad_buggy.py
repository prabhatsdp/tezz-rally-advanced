"""Build a reference-matched Blender modeling revision without modifying the shipped source."""
import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from create_offroad_buggy import (
    ID, RENDERS, ROOT, TAU, Part, atlas_uv, child_collection, interior_and_chassis,
    make_materials, make_studio, node, point_at,
)

SOURCE = ROOT / f"Blender/Assets/Vehicles/OffroadBuggy/{ID}_Refined.blend"
TEXTURE = ROOT / "Blender/Textures/Vehicles/T_OffroadBuggy_Livery_Refined.png"
PREVIEWS = RENDERS / "OffroadBuggy_Refined"
FRONT_AXLE = 1.12
REAR_AXLE = -1.195
TRACK = 1.165
TIRE_RADIUS = .592
WHEEL_POSITIONS = {
    f"{axle}{side}": (sign * TRACK, y, TIRE_RADIUS)
    for axle, y in (("Front", FRONT_AXLE), ("Rear", REAR_AXLE))
    for side, sign in (("Left", -1), ("Right", 1))
}
MARKER = "offroad_buggy_modeling_revision"
REFERENCE = "References/Images/Models/Low-Poly Off-Road Vehicle Collection.png"
VIEWS = {
    "ReferenceAngle": ((-9.75, 11.31, 3.83), (0, .04, 1.13), 105),
    "Front": ((0, 10.3, 2.6), (0, .05, 1.10), 78),
    "Side": ((-11.3, .10, 2.87), (0, .0, 1.15), 85),
    "Rear": ((6.1, -9.9, 3.98), (0, -.12, 1.13), 86),
    "Elevated": ((-6, 9.5, 8.65), (0, .1, 1.17), 78),
    "Cabin": ((-9.1, 6.7, 3.73), (0, -.04, 1.18), 76),
    "WheelDetail": ((-5.05, 4.85, 1.83), (-.97, 1.02, .74), 95),
}


def subdivide_stations(rows, steps):
    """Sample centripetal-looking curves between measured control sections."""
    result = []
    for i in range(len(rows) - 1):
        a, b, c, d = [np.asarray(rows[j]) for j in
                      (max(0, i - 1), i, i + 1, min(i + 2, len(rows) - 1))]
        for step in range(steps):
            t = step / steps
            p = b + .5 * t * ((c - a) + t * ((2*a - 5*b + 4*c - d) + t * (3*b - a - 3*c + d)))
            result.append(tuple(float(value) for value in p))
    return result + [rows[-1]]


def round_loop(points, fraction=.23, steps=4):
    """Round a closed perimeter while keeping its straight spans and endpoints."""
    result = []
    for i, value in enumerate(points):
        corner = Vector(value)
        start = corner.lerp(Vector(points[i - 1]), fraction)
        end = corner.lerp(Vector(points[(i + 1) % len(points)]), fraction)
        for j in range(steps + 1):
            t = j / steps
            result.append(tuple((1-t)**2 * start + 2*t*(1-t)*corner + t*t*end))
    return result


def connect(part, rings, material, uv=None):
    for first, second in zip(rings, rings[1:]):
        for i in range(len(first) - 1):
            part.sheet([first[i], first[i+1], second[i+1], second[i]], material, uv)


def build_skin(rows, material, livery_band=None):
    """Form the convex skin and a rolled flange from parametric body sections."""
    part = Part()
    stations = subdivide_stations(rows, 4)
    min_y, max_y = rows[0][0], rows[-1][0]
    section = [i / 12 for i in range(-12, 13)]
    grid = []
    for y, width, crown, shoulder, sweep in stations:
        grid.append([(width*u, y + sweep*u*u, crown - shoulder * (abs(u)**2.25))
                     for u in section])

    def uv(point):
        x, y, _ = point
        w = np.interp(y, [row[0] for row in rows], [row[1] for row in rows])
        return atlas_uv(livery_band, .5 + .5*x/w, (y-min_y)/(max_y-min_y))

    tx = uv if livery_band is not None else None
    connect(part, grid, material, tx)
    for sign, i in ((-1,0),(1,-1)):
        edge = [row[i] for row in grid]
        rolled = [(x-sign*.009,y,z-.019) for x,y,z in edge]
        hem = [(x-sign*.039,y,z-.052) for x,y,z in edge]
        connect(part,[edge,rolled,hem],material,tx)
    for edge, sign in ((grid[0],1),(grid[-1],-1)):
        soft = [(x*.992,y+sign*.009,z-.018) for x,y,z in edge]
        flange = [(x*.982,y+sign*.019,z-.044) for x,y,z in edge]
        connect(part,[edge,soft,flange],material,tx)
    return part


def body_shell(root, emit):
    hood = build_skin([
        (.625,.793,1.474,.067,.017), (.780,.799,1.456,.097,.008),
        (.99,.779,1.387,.135,-.009), (1.26,.725,1.285,.167,-.036),
        (1.50,.649,1.180,.145,-.052), (1.70,.552,1.063,.098,-.046),
        (1.84,.435,.973,.059,-.037), (1.913,.339,.922,.029,-.020),
    ],"Livery",0)
    emit("Hood",hood,root,smooth=True)

    roof = build_skin([
        (-1.258,.461,1.875,.054,.047), (-1.106,.556,1.986,.092,.025),
        (-.884,.627,2.084,.130,.012), (-.627,.663,2.143,.138,-.012),
        (-.355,.674,2.165,.128,-.023), (-.079,.653,2.148,.114,-.020),
        (.132,.604,2.111,.096,-.026), (.226,.552,2.058,.058,-.042),
    ],"Livery",1)
    emit("Roof",roof,root,smooth=True)

    deck = build_skin([
        (-1.944,.341,.939,.064,.035), (-1.851,.479,1.052,.067,.034),
        (-1.710,.570,1.191,.083,.043), (-1.570,.638,1.339,.103,.036),
        (-1.410,.684,1.469,.112,.032), (-1.253,.654,1.550,.100,.037),
    ],"Cream")
    emit("Rear_EngineLid",deck,root,smooth=True)
    valance = SculptedPart()
    profile = []
    for offset,z,w in ((.003,.917,.355),(-.009,.884,.405),(-.030,.853,.475),(-.034,.825,.513)):
        profile.append([(w*t,-1.928+offset+.058*t*t,z-.033*t*t) for t in
                        (i/12 for i in range(-12,13))])
    connect(valance,profile,"Cream")
    emit("Rear_Valance",valance,root,normal=(0,-1,0),smooth=True)
    vents = Part()
    for i in range(5):
        y = -1.442-i*.070
        z = np.interp(y,[-1.87,-1.71,-1.57,-1.41],[1.036,1.191,1.339,1.469])+.007
        half = .245-i*.019
        vents.path([(-half,y,z-.013),(-.169,y,z-.004),(0,y,z),(.169,y,z-.004),(half,y,z-.013)],
                   .012,"Trim",8)
    vents.box((0,-1.854,1.071),(.104,.052,.031),"Alloy",.014)
    emit("Rear_VentsAndLatch",vents,root)

    floor = Part()
    floor.box((0,0,.713),(1.47,2.66,.20),"Trim",.106)
    floor.box((0,1.477,.762),(1.05,.77,.228),"Steel",.16)
    floor.box((0,-1.53,.804),(1.19,.77,.291),"Trim",.18)
    for sign in (-1,1):
        floor.path([(sign*.71,-1.06,.728),(sign*.843,-.68,.695),
                    (sign*.877,.21,.692),(sign*.832,.65,.707),(sign*.675,1.045,.74)],
                   .053,"Steel",12)
    emit("Floorpan_RockSliders",floor,root)

    for side, sign in (("Left",-1),("Right",1)):
        for name, points in (
            ("Cowl_EndCap", [(.773,.791,1.332),(.779,.674,1.391),(.818,.617,1.392),
                             (.855,.611,1.270),(.864,.679,1.158),(.812,.793,1.184)]),
            ("FrontQuarter", [(.675,.89,1.315),(.758,.61,1.364),(.830,.609,1.323),
                              (.869,.585,.782),(.807,.684,.760),(.688,1.03,.838),(.659,1.18,1.032)]),
            ("RearQuarter", [(.823,-.772,1.405),(.802,-.932,1.408),(.769,-1.161,1.435),
                             (.734,-1.369,1.449),(.663,-1.474,1.348),(.635,-1.651,1.103),(.676,-1.505,.859),(.779,-1.045,.788),
                             (.842,-.759,.814)]),
        ):
            border = round_loop([(sign*x,y,z) for x,y,z in points], .19)
            part = SculptedPart()
            center = (sign*.819,.695,1.283) if name=="Cowl_EndCap" else (
                sign*.779,float(np.mean([p[1] for p in points])),1.086)
            shape_panel(part,border,center,"Cream","Cream",sign,.050)
            emit(f"{name}_{side}",part,root,smooth=True)


def shape_panel(part, border, center, paint, backing, sign, depth, uv=None, surface=None):
    """Crown a panel from the seam inwards, with a constant-thickness edge return."""
    anchor = Vector(center)
    rings = []
    if surface:
        border=[(sign*surface(y,z),y,z) for x,y,z in border]
    average_x = sum(abs(value[0]) for value in border)/len(border)
    for t in (.17,.36,.60,.81,1):
        ring = []
        for value in border:
            p = Vector(value)
            p.y = anchor.y + (p.y-anchor.y)*t
            p.z = anchor.z + (p.z-anchor.z)*t
            # The crown rounds to a shallow roll by the edge rather than a faceted fan.
            if surface:
                p.x = sign*surface(p.y,p.z)
            else:
                p.x = sign*(average_x + (abs(value[0])-average_x)*t + (abs(anchor.x)-average_x)*(1-t*t))
            ring.append(tuple(p))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        part.frame(a,b,paint,uv)
    part.sheet(list(reversed(rings[0])),paint,uv)
    back = [(x-sign*depth,y,z) for x,y,z in border]
    part.frame(border,back,paint,uv)
    part.sheet(back,backing)


class SculptedPart(Part):
    def frame(self, outer, inner, slot, uv=None):
        for i in range(len(outer)):
            j = (i+1) % len(outer)
            self.sheet([outer[i],outer[j],inner[j],inner[i]],slot,uv)


def scaled_loop(points, center, fraction):
    return [tuple(center.lerp(Vector(point),fraction)) for point in points]


def window(name, parent, emit, perimeter, hint, door=False, surface=None):
    """An inset transparent pane, gasket and rounded body-color reveal."""
    domain = perimeter
    center = sum((Vector(point) for point in domain),Vector())/len(domain)
    border = SculptedPart()
    shell_inner = scaled_loop(domain,center,.925 if door else .914)
    gasket_inner = scaled_loop(domain,center,.905 if door else .891)
    direction = Vector(hint).normalized()
    def transform(loop, inset=0):
        mapped = [surface(*point[:2]) if surface else point for point in loop]
        return [tuple(Vector(point)-direction*inset) for point in mapped]
    edge = transform(domain)
    raised = transform(scaled_loop(domain,center,.973),-.008)
    lip = transform(shell_inner,.003)
    gasket_outer = transform(shell_inner,.006)
    seat = transform(gasket_inner,.012)
    border.frame(edge,raised,"Cream")
    border.frame(raised,lip,"Cream")
    border.frame(lip,gasket_outer,"Trim")
    border.frame(gasket_outer,seat,"Steel")
    emit(name+"_Frame",border,parent,normal=hint,smooth=True)

    glass = SculptedPart()
    rings = [transform(scaled_loop(gasket_inner,center,t),.013)
             for t in (.15,.36,.60,.83,1)]
    for a,b in zip(rings,rings[1:]):
        glass.frame(a,b,"Glass")
    glass.sheet(rings[0],"Glass")
    emit(name+"_Glass",glass,parent,normal=hint,smooth=True)


def windshield_point(u, v):
    x = u*(.734-.150*v)
    y = .674-.457*v+.057*(1-u*u)
    z = 1.435+.614*v-.029*u*u
    return (x,y,z)


def rear_glass_point(u, v):
    x = u*(.692-.154*v)
    return (x,-1.447+.351*v-.031*(1-u*u),1.447+.529*v-.029*u*u)


def cabin(root, pivots, emit):
    outline = round_loop([(-1,0,0),(1,0,0),(1,1,0),(-1,1,0)],.17,7)
    window("Windshield",root,emit,outline,(0,1,.47),surface=windshield_point)
    window("RearWindow",root,emit,outline,(0,-1,.52),surface=rear_glass_point)
    trim = Part()
    lower = [windshield_point(i/12,0) for i in range(-12,13)]
    upper = [(x*.996,y-.015,z-.010) for x,y,z in lower]
    front = [(x*1.05,y+.040,z-.066) for x,y,z in lower]
    rear = [(x*.986,y-.094,z-.085) for x,y,z in lower]
    connect(trim,[rear,upper,front],"Cream")
    wipers = Part()
    for x in (-.36, .29):
        base = (x,.728,1.464)
        end = (x+.070,.697,1.541)
        wipers.tube(base,end,.012,"Trim",8)
        wipers.tube((end[0]-.135,end[1]-.003,end[2]+.012),
                    (end[0]+.122,end[1],end[2]-.005),.010,"Trim",8)
    emit("Wipers",wipers,root)
    for name, sign in (("Left",-1),("Right",1)):
        points = [(sign*x,y,z) for x,y,z in [
            (.815,.624,1.377),(.874,.610,1.294),(.909,.489,.823),(.868,.326,.735),
            (.842,-.502,.735),(.842,-.723,.834),(.861,-.765,1.277),(.838,-.772,1.405),
            (.862,-.315,1.420),(.858,.267,1.400)]]
        outer = round_loop(points,.18,5)
        door = SculptedPart()

        def uv(vec):
            _,y,z = vec
            return atlas_uv(2,(.63-y)/1.405,(z-.73)/.69)

        def door_crown(y,z):
            vertical=(z-1.088)/.385
            longitudinal=(y+.090)/.76
            return .911-.047*vertical**2-.027*longitudinal**2-.010*vertical-.009*longitudinal

        shape_panel(door,outer,(sign*.910,-.092,1.088),"Livery","Trim",sign,.057,uv,door_crown)
        emit("Door_"+name+"_Panel",door,pivots[name],smooth=True)
        hardware = Part()
        hardware.box((sign*.894,-.43,1.339),(.056,.143,.036),"Trim",.014)
        hardware.box((sign*.921,-.442,1.344),(.026,.097,.019),"Steel",.008)
        hardware.box((sign*.827,-.184,1.117),(.055,.538,.118),"Seat",.026)
        hardware.path([(sign*.873,.471,1.422),(sign*.932,.481,1.456),(sign*.978,.464,1.477)],
                      .019,"Steel",10)
        hardware.box((sign*.997,.447,1.476),(.132,.100,.092),"Steel",.031)
        hardware.box((sign*.997,.391,1.476),(.106,.018,.067),"Alloy",.015)
        emit("Door_"+name+"_Hardware",hardware,pivots[name],smooth=False)

        side_opening = [(sign*x,y,z) for x,y,z in [
            (.822,.620,1.390),(.746,.480,1.697),(.645,.226,1.993),(.626,.053,2.055),
            (.641,-.450,2.047),(.675,-.666,1.988),(.755,-.725,1.874),(.835,-.774,1.403)]]
        window("Door_"+name+"_Window",pivots[name],emit,round_loop(side_opening,.24,6),(sign,0,0),door=True)
        quarter = [(sign*x,y,z) for x,y,z in [
            (.825,-.800,1.403),(.739,-.773,1.880),(.675,-.724,1.983),(.632,-.874,2.004),
            (.615,-1.073,1.920),(.646,-1.248,1.748),(.710,-1.366,1.501),(.746,-1.352,1.422)]]
        window("Quarter_"+name+"_Window",root,emit,round_loop(quarter,.24,6),(sign,0,0),door=True)
        # Closed jambs bridge the curved window frame to the roof and lower body.
        trim.path(subdivide_stations([(sign*.775,.651,1.373),(sign*.784,.606,1.433),
                                      (sign*.728,.512,1.624),(sign*.665,.375,1.823),
                                      (sign*.596,.234,1.997),(sign*.562,.141,2.050)],3),
                  .038,"Cream",10)
        pillar_join = Part()
        wind_edge = [windshield_point(sign,v) for v in (.02,.13,.29,.46,.63,.81,.92)]
        pillar_edge = subdivide_stations([(sign*.787,.619,1.376),(sign*.743,.533,1.582),
                                         (sign*.669,.388,1.818),(sign*.602,.231,1.983)],2)
        bridge = [tuple(Vector(a).lerp(Vector(b),.58)) for a,b in zip(wind_edge,pillar_edge)]
        connect(pillar_join,[wind_edge,bridge,pillar_edge],"Cream")
        emit("Windshield_PillarBlend_"+name,pillar_join,root,normal=(sign,.6,0),smooth=True)
        filled_corner = Part()
        cowl_outline = round_loop([(sign*x,y,z) for x,y,z in (
            (.636,.694,1.397),(.739,.680,1.388),(.768,.630,1.402),
            (.734,.618,1.482),(.696,.647,1.464),(.666,.677,1.425))],.15,4)
        filled_corner.sheet(cowl_outline,"Cream")
        emit("Windshield_CornerSeal_"+name,filled_corner,root,normal=(sign*.15,1,.27),smooth=True)
        trim.path(subdivide_stations([(sign*.814,.590,.788),(sign*.832,.595,1.106),
                                      (sign*.805,.615,1.357)],3),.021,"Trim",8)
        trim.path(subdivide_stations([(sign*.820,-.782,.808),(sign*.819,-.788,1.368),
                                      (sign*.752,-.773,1.690),(sign*.717,-.756,1.897)],3),
                  .024,"Steel",9)
        trim.path(subdivide_stations([(sign*.565,.182,2.044),(sign*.613,.067,2.052),
                                      (sign*.647,-.244,2.047),(sign*.651,-.529,2.034),
                                      (sign*.646,-.788,1.997),(sign*.591,-1.015,1.93),
                                      (sign*.593,-1.240,1.765),(sign*.668,-1.402,1.445)],4),
                  .040,"Cream",12)
    emit("Cabin_Jambs",trim,root,smooth=True)


def fenders(root, emit):
    for axle, center, angles in (
        ("Front",FRONT_AXLE,(32,159)),
        ("Rear",REAR_AXLE,(10,170)),
    ):
        for side, sign in (("Left",-1),("Right",1)):
            part = SculptedPart()
            sections = []
            for i in range(29):
                t = i/28
                angle = math.radians(angles[0]+(angles[1]-angles[0])*t)
                crown = math.sin(math.pi*t)
                # A wide molded crown rolls into a narrow lip. The tyre sidewall
                # projects beyond it while the tread clears the inside return.
                profiles = [
                    (.642+.084*crown,.721),(.755+.044*crown,.739),
                    (.884,.748), (1.036,.742), (1.177,.732),
                    (1.283,.727), (1.334+.030*crown,.719),
                    (1.358+.028*crown,.704), (1.371+.027*crown,.685),
                    (1.362+.020*crown,.666), (1.319+.018*crown,.653),
                    (1.221,.650), (1.029,.650), (.824+.045*crown,.653),
                    (.655+.083*crown,.667),
                ]
                # Blend the reinforced inner shoulder into the nose and quarter.
                flare = .025*crown if axle == "Rear" else 0
                sections.append([
                    (sign*(x+flare*(1-(x-.64)/.82)),
                     center+math.cos(angle)*r*(1.032 if axle=="Rear" else 1.012),
                     TIRE_RADIUS+.011+math.sin(angle)*r+.013*math.cos(angle))
                    for x,r in profiles
                ])
            for a,b in zip(sections,sections[1:]):
                for j in range(len(a)):
                    k = (j+1) % len(a)
                    part.sheet([a[j],a[k],b[k],b[j]],"Blue" if j <= 8 or j == len(a)-1 else "Trim")
            part.sheet(sections[0],"Blue")
            part.sheet(sections[-1],"Blue")
            emit(f"Fender_{axle}{side}",part,root,smooth=True)
            apron = SculptedPart()
            if axle=="Front":
                # This swage closes the visual hole between the hood shoulder
                # and the inboard arch while keeping a separate fender seam.
                rows = [
                    (.598,.731,1.347,.780,1.380),(.815,.730,1.329,.812,1.389),
                    (1.079,.697,1.272,.793,1.348),(1.315,.642,1.157,.758,1.299),
                    (1.508,.577,1.081,.727,1.226),(1.681,.504,.972,.693,1.124),
                    (1.829,.440,.906,.633,.999),
                ]
            else:
                rows = [
                    (-1.906,.39,.927,.653,.858),(-1.736,.519,1.050,.716,1.012),
                    (-1.514,.599,1.195,.767,1.210),(-1.283,.651,1.328,.787,1.330),
                    (-1.064,.689,1.369,.799,1.376),(-.862,.735,1.313,.837,1.330),
                    (-.706,.776,1.174,.836,1.213),
                ]
            contour=[]
            for y,origin,h0,tip,h1 in subdivide_stations(rows,4):
                contour.append([(sign*x,y,z) for x,z in (
                    (origin,h0),(origin+.32*(tip-origin),h0+.34*(h1-h0)+.016),
                    (origin+.69*(tip-origin),h0+.72*(h1-h0)+.013),(tip,h1),(tip-.017,h1-.060),
                    (origin-.012,h0-.095))])
            for first,second in zip(contour,contour[1:]):
                for index in range(len(first)):
                    nxt=(index+1)%len(first)
                    apron.sheet([first[index],first[nxt],second[nxt],second[index]],
                                "Blue" if index<4 and axle=="Front" else "Cream")
            apron.sheet(contour[0],"Trim")
            apron.sheet(contour[-1],"Trim")
            emit(f"FenderBridge_{axle}{side}",apron,root,smooth=True)


def lathe(part, profile, segments):
    """Build a multi-material wheel section around the local X axle."""
    rings = [
        [(x,r*math.cos(TAU*i/segments),r*math.sin(TAU*i/segments)) for i in range(segments)]
        for x,r,_ in profile
    ]
    for i in range(len(rings)):
        part.frame(rings[i],rings[(i+1)%len(rings)],profile[i][2])


def wheel_geometry():
    tire, rim = SculptedPart(), SculptedPart()
    # The sidewall swells out past the bead and the shoulders ease into the crown.
    outside = [
        (-.250,.274),(-.273,.336),(-.282,.390),(-.279,.449),(-.261,.500),
        (-.233,.542),(-.195,.573),(-.147,.588),(-.093,.591),(0,.593),
        (.093,.591),(.147,.588),(.195,.573),(.233,.542),(.261,.500),
        (.279,.449),(.286,.390),(.278,.337),(.263,.287),
    ]
    radial_scale = TIRE_RADIUS / .605
    outside = [(x,r*radial_scale if r>.33 else r) for x,r in outside]
    tread_segments = 56
    lathe(tire,[(x,r,"Rubber") for x,r in outside+[(.226,.265),(-.226,.265)]],tread_segments)

    def rubber_surface(x, theta, relief):
        r = float(np.interp(x,[p[0] for p in outside],[p[1] for p in outside]))+relief
        return (x,r*math.cos(theta),r*math.sin(theta))

    # The blocks follow the rounded casing. Small edge chamfers keep the tread
    # visually continuous without the tall square studs of the previous tire.
    pitch = TAU/24
    for i in range(24):
        phase = i*pitch
        flip = -1 if i%2 else 1
        for col, shift, width, depth in ((-.173,-.24,.156,.015),(0,.04,.174,.014),
                                        (.176,.29,.164,.015)):
            cx, cy = col,phase+shift*pitch*flip
            a,b = width/2,pitch*.389
            cells = [(cx-a,cy-b*.77),(cx-a*.80,cy-b),(cx+a*.84,cy-b*.91),
                     (cx+a,cy-b*.48),(cx+a*.86,cy+b*.87),(cx+a*.49,cy+b),
                     (cx-a*.77,cy+b*.76),(cx-a,cy+b*.45)]
            inset = [(cx+(x-cx)*.91,cy+(y-cy)*.93) for x,y in cells]
            shoulder = abs(cx) > .140
            peak = depth+(.002 if shoulder else 0)
            expected_max = TIRE_RADIUS
            boundary = [rubber_surface(x,y,-.004) for x,y in cells]
            crest = [rubber_surface(x,y,min(peak,expected_max-float(
                np.interp(x,[p[0] for p in outside],[p[1] for p in outside])))) for x,y in inset]
            tire.frame(boundary,crest,"Tread")
            mid = rubber_surface(cx,cy,min(peak,expected_max-float(
                np.interp(cx,[p[0] for p in outside],[p[1] for p in outside]))))
            for j in range(len(crest)):
                tire.sheet([mid,crest[j],crest[(j+1)%len(crest)]],"Tread")

    # Recessed steel wheel with a sand-colored rolled rim, dish and compact hub.
    lathe(rim,[
        (-.247,.269,"Steel"),(.092,.269,"Steel"),(.229,.278,"Alloy"),
        (.263,.293,"Alloy"),(.289,.292,"Alloy"),(.298,.283,"Alloy"),
        (.298,.265,"Alloy"),(.281,.255,"Alloy"),(.253,.242,"Alloy"),
        (.207,.223,"Steel"),(.180,.193,"Steel"),(.174,.155,"Steel"),
        (.173,.094,"Steel"),(.190,.069,"Steel"),(.151,.054,"Trim"),
        (-.246,.069,"Steel"),
    ],48)
    rim.tube((.165,0,0),(.237,0,0),.087,"Steel",22,.070)
    rim.tube((.234,0,0),(.255,0,0),.071,"Alloy",22,.064)
    for i in range(5):
        angle = TAU*i/5+.28
        y,z = math.cos(angle), math.sin(angle)
        rim.tube((.181,y*.114,z*.114),(.197,y*.114,z*.114),.020,"Alloy",8)
        # Five shallow shadowed pockets imitate a stamped wheel center.
        ring = [(.177,
                 y*(.168+.024*math.cos(TAU*j/12))-z*.032*math.sin(TAU*j/12),
                 z*(.168+.024*math.cos(TAU*j/12))+y*.032*math.sin(TAU*j/12))
                for j in range(12)]
        rim.sheet(ring,"Trim")
    return tire,rim


def wheels(pivots, emit, assembly):
    for part, name in zip(wheel_geometry(),("Tire","Rim")):
        mesh = None
        for corner,pivot in pivots.items():
            if mesh is None:
                obj = emit(name+"_"+corner,part,pivot,smooth=True)
                mesh = obj.data
            else:
                obj = bpy.data.objects.new(name+"_"+corner+"_LOD0",mesh)
                assembly.objects.link(obj)
                obj.parent = pivot
            if corner.endswith("Left"):
                obj.rotation_euler.z = math.pi


def lamp(name, root, emit, x, y, z, radius, style):
    case, glass = SculptedPart(), SculptedPart()

    def circle(depth, ratio):
        return [(x+radius*ratio*math.cos(TAU*i/24),y+depth,z+radius*ratio*math.sin(TAU*i/24))
                for i in range(24)]

    profile = [(-.117,.60,"Steel"),(-.107,.78,"Steel"),(-.080,.955,"Steel"),
               (-.042,1.02,"Steel"),(-.009,1.02,"Trim"),(.010,.97,"Gold"),
               (.021,.90,"Gold"),(.017,.843,"Steel")]
    rings = [circle(depth,r) for depth,r,_ in profile]
    case.sheet(rings[0],"Steel")
    for i,(a,b) in enumerate(zip(rings,rings[1:])):
        case.frame(a,b,profile[i][2])
    lens = [circle(.020,.845),circle(.038,.814),circle(.043,.615),circle(.046,.336)]
    for first,second in zip(lens,lens[1:]):
        glass.frame(first,second,"Headlight")
    glass.sheet(lens[-1],"Headlight")
    if style == "Roof":
        case.tube((x,y-.05,z-radius-.040),(x,y-.05,z-radius+.020),.041,"Trim",10)
    emit(name+"_Housing",case,root,smooth=True)
    emit(name+"_Lens",glass,root,normal=(0,1,0),smooth=True)


def fascia(root,emit):
    rack = Part()
    for sign in (-1,1):
        rack.path(subdivide_stations([
            (sign*.539,.149,2.039),(sign*.509,.167,2.239),(sign*.527,-.275,2.243),
            (sign*.551,-.622,2.183),(sign*.558,-.933,2.058),(sign*.621,-1.207,1.808),
            (sign*.657,-1.386,1.427)],4),.033,"Steel",12)
        rack.box((sign*.654,-1.386,1.430),(.114,.113,.045),"Trim",.028)
    rack.path(subdivide_stations([(-.512,.173,2.223),(-.363,.210,2.242),
                                  (.363,.210,2.242),(.512,.173,2.223)],4),.034,"Steel",12)
    rack.path(subdivide_stations([(-.553,-.649,2.17),(-.406,-.638,2.214),
                                  (.406,-.638,2.214),(.553,-.649,2.17)],4),.031,"Steel",12)
    emit("Roof_LightRack",rack,root,smooth=True)

    front = Part()
    front.box((0,1.846,.820),(1.41,.245,.167),"Trim",.105)
    front.path(subdivide_stations([(-.837,1.798,.781),(-.750,1.934,.776),(-.600,1.982,.776),
                                   (0,2.023,.791),(.600,1.982,.776),(.750,1.934,.776),
                                   (.837,1.798,.781)],3),.045,"Steel",12)
    front.path(subdivide_stations([(-.49,1.918,.933),(-.405,2.012,.924),(0,2.035,.916),
                                   (.405,2.012,.924),(.49,1.918,.933)],3),.029,"Trim",12)
    for x in (-.173,.173):
        front.tube((x,2.010,.810),(x,2.016,.907),.017,"Steel",10)
    emit("Front_Bumper",front,root,smooth=True)

    fairing = SculptedPart()
    fairing_border = round_loop([(-.589,1.774,.914),(-.385,1.930,.883),(.385,1.930,.883),
                                (.589,1.774,.914),(.654,1.735,1.062),(.580,1.772,1.085),
                                (.365,1.924,.969),(-.365,1.924,.969),(-.580,1.772,1.085),
                                (-.654,1.735,1.062)],.15,4)
    fairing.sheet(fairing_border,"Blue")
    emit("Front_NoseValance",fairing,root,normal=(0,1,.15),smooth=True)
    skid_plate(root,emit)

    rear = Part()
    rear.path(subdivide_stations([(-.761,-1.855,.817),(-.679,-1.982,.803),(-.451,-2.036,.798),
                                  (.451,-2.036,.798),(.679,-1.982,.803),(.761,-1.855,.817)],3),
              .055,"Steel",12)
    rear.box((0,-2.001,.788),(1.202,.165,.15),"Trim",.092)
    rear.box((0,-2.081,.833),(.263,.027,.076),"Alloy",.017)
    emit("Rear_Bumper",rear,root,smooth=True)

    for side, sign in (("Left",-1),("Right",1)):
        lamp("Headlight_"+side,root,emit,sign*.666,1.785,1.098,.134,"Main")
        lamp("BumperLamp_"+side,root,emit,sign*.312,2.021,.902,.109,"Bumper")
        lamp("RoofLamp_"+side,root,emit,sign*.337,.222,2.366,.126,"Roof")
        tail_mount = Part()
        tail_mount.box((sign*.558,-1.838,1.006),(.224,.128,.105),"Trim",.031)
        emit("TailLight_"+side+"_Housing",tail_mount,root)
        tail = Part()
        tail.box((sign*.593,-1.903,1.011),(.139,.026,.071),"TailLight",.025)
        emit("TailLight_"+side+"_Lens",tail,root)
        reverse = Part()
        reverse.box((sign*.495,-1.904,1.012),(.053,.023,.059),"Reverse",.015)
        emit("ReverseLight_"+side+"_Lens",reverse,root)
        marker = Part()
        marker.box((sign*.665,1.928,.790),(.075,.029,.041),"Marker",.015)
        marker.tube((sign*.729,1.745,.974),(sign*.729,1.769,.974),.022,"Marker",10)
        emit("Marker_"+side+"_Lens",marker,root)
    lamp("RoofLamp_Center",root,emit,0,.227,2.381,.127,"Roof")


def skid_plate(root,emit):
    part = SculptedPart()

    def plate(x,t):
        return (x*(1-.18*t),2.097-.294*t-.048*t*t-.074*(x/.67)**2,.752-.296*t-.037*t*t)

    # The plate is one continuous shell with rolled edges and six recessed ports.
    edge_x = [-.655,-.559,-.388,-.192,0,.192,.388,.559,.655]
    edge_t = [0,.12,.49,.84,1]
    for row in range(len(edge_t)-1):
        for col in range(len(edge_x)-1):
            x0,x1 = edge_x[col:col+2]
            t0,t1 = edge_t[row:row+2]
            perimeter = [(x0,t0),((x0+x1)/2,t0),(x1,t0),(x1,(t0+t1)/2),
                         (x1,t1),((x0+x1)/2,t1),(x0,t1),(x0,(t0+t1)/2)]
            exterior = [plate(x,t) for x,t in perimeter]
            if (row,col) not in {(1,1),(1,2),(1,5),(1,6),(2,2),(2,5)}:
                part.sheet(exterior,"Gold")
                continue
            mx,mt = (x0+x1)/2,(t0+t1)/2
            rx,rt = (x1-x0)*.306,(t1-t0)*.333
            angles = (225,270,315,0,45,90,135,180)
            opening = [plate(mx+rx*math.cos(math.radians(a)),mt+rt*math.sin(math.radians(a))) for a in angles]
            inset = [(x,y-.025,z+.015) for x,y,z in opening]
            part.frame(exterior,opening,"Gold")
            part.frame(opening,inset,"Steel")
    for side in (-1,1):
        samples = sorted(set(edge_t + [(a+b)/2 for a,b in zip(edge_t,edge_t[1:])]))
        edge = [plate(side*.655,t) for t in samples]
        outer = [(x+side*.044,y-.084,z+.028) for x,y,z in edge]
        connect(part,[edge,outer],"Gold")
        for t in (.080,.821):
            x,y,z = plate(side*.590,t)
            part.tube((x,y,z),(x,y+.012,z-.010),.020,"Alloy",9)
    emit("Front_SkidPlate",part,root,normal=(0,1,-.5),smooth=False)


def paint_livery():
    import struct
    import zlib

    size = 1024
    row,col = np.mgrid[:size,:size]
    u,v=(col+.5)/size,1-(row+.5)/size
    x=(u-.045)/.91
    cream=np.asarray((235,210,171))
    blue=np.asarray((65,120,146))
    amber=np.asarray((232,157,43))
    pixels=np.tile(cream.astype("float32"),(size,size,1))
    rng=np.random.default_rng(1103)
    fine=rng.normal(0,1.3,(size,size))
    drift=2.1*np.sin(58*u+29*v)+1.4*np.cos(173*u-194*v)
    for region in range(3):
        band = (v >= region/3)&(v < (region+1)/3)
        t = np.clip((v*3-region-.09)/.82,0,1)
        if region == 0:
            # The visible bonnet carries two blue belts and one tapered gold stencil.
            center=abs(x-.5)
            inner=.118+.025*(1-t)+.008*np.sin(t*math.pi)
            outer=.321+.020*t
            pixels[band&(center>inner)&(center<outer)]=blue
            pin=band&(center>=outer)&(center<=outer+.011)
            pixels[pin]=(246,227,192)
            channel=.50+.012*np.sin(t*15)
            width=.074-.041*t+.017*np.sin(t*math.pi)
            stroke=(abs(x-channel)<width)&(t>.08)&(t<.949)
            pixels[band&stroke]=amber
            for at,w in ((.21,.025),(.49,.017),(.74,.020),(.89,.016)):
                n = band&stroke&(abs(t-at)<w)
                pixels[n]=pixels[n]*.65+cream*.35
        elif region == 1:
            center=abs(x-.5)
            pixels[band&(center>.108)&(center<.167)]=blue
            pixels[band&(center<=.108)]=amber
        else:
            driftline=x-.249*t
            stripes=((driftline>.065)&(driftline<.264))|((driftline>.423)&(driftline<.687))
            pixels[band&stripes]=blue
            pixels[band&(driftline>.742)&(driftline<.938)]=amber
            pixels[band&(t<.10)] *= .86+.14*(t[band&(t<.10),None]/.10)
        pixels[band] += (fine+drift)[band,None]
    for i in range(350):
        yy,xx=int(rng.integers(0,size)),int(rng.integers(8,size-8))
        pixels[yy,xx:xx+rng.integers(1,8)] += rng.uniform(-12,16)

    def chunk(label,payload):
        return struct.pack(">I",len(payload))+label+payload+struct.pack(">I",zlib.crc32(label+payload))

    data=np.clip(pixels,0,255).astype("uint8")
    TEXTURE.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">2I5B",size,size,8,2,0,0,0))+
                        chunk(b"sRGB",b"\x00")+chunk(b"IDAT",zlib.compress(
                            b"".join(b"\x00"+row.tobytes() for row in data),6))+chunk(b"IEND",b""))


def build(scene):
    from project_config import linear_color
    paint_livery()
    materials=make_materials()
    livery=materials["Livery"]
    existing=bpy.data.images.get("T_OffroadBuggy_Livery.png")
    image=bpy.data.images.load(str(TEXTURE))
    image.filepath=f"//../../../Textures/Vehicles/{TEXTURE.name}"
    for item in livery.node_tree.nodes:
        if item.type=="TEX_IMAGE":
            item.image=image
    if existing and not existing.users:
        bpy.data.images.remove(existing)
    for slot,color,roughness,metal in [
        ("Cream","#E8CCA0",.43,.10),("Blue","#4A88A1",.46,.09),
        ("Rubber","#393536",.81,0),("Tread","#3E3938",.81,0),
        ("Steel","#4C4441",.50,.32),("Alloy","#C5A77E",.41,.42),
        ("Gold","#CB8E34",.43,.32),("Glass","#718498",.24,.02),
        ("Headlight","#FFDC94",.33,.01),
    ]:
        material=materials[slot]
        rgba=(*linear_color(color),.22 if slot=="Glass" else 1)
        material.diffuse_color=rgba
        shader=material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value=rgba
        shader.inputs["Roughness"].default_value=roughness
        shader.inputs["Metallic"].default_value=metal
        if slot=="Glass":
            shader.inputs["Alpha"].default_value=.22
        if slot=="Headlight":
            shader.inputs["Emission Color"].default_value=(*linear_color("#FFCA70"),1)
            shader.inputs["Emission Strength"].default_value=2.45

    source=child_collection("SOURCE_ASSETS",scene.collection)
    exports=child_collection("EXPORT_ASSETS",scene.collection)
    assembly=child_collection(ID,exports)
    source.children.link(assembly)
    root=node("Buggy_Rig",assembly)
    root["asset_id"]=ID
    root["design_source"]=REFERENCE
    root["revision"]="Blender modeling revision"
    root["wheel_radius_m"]=TIRE_RADIUS
    root["track_m"]=2*TRACK
    wheel_pivots={name:node("Wheel_"+name,assembly,root,point) for name,point in WHEEL_POSITIONS.items()}
    hinges={name:node("Door_"+name+"_Hinge",assembly,root,(sign*.81,.613,1.225))
            for name,sign in (("Left",-1),("Right",1))}

    def emit(name,part,parent,normal=None,smooth=False):
        if parent in hinges.values():
            part.vertices=[tuple(Vector(point)-parent.location) for point in part.vertices]
        obj=part.build(name+"_LOD0",parent,assembly,materials,normal)
        if smooth:
            for poly in obj.data.polygons:
                poly.use_smooth=True
            obj.data.set_sharp_from_angle(angle=math.radians(53))
        return obj

    def emit_chassis(name,part,parent):
        if name=="Underbody_Suspension":
            updated=[]
            for x,y,z in part.vertices:
                scale=min(1,max(0,(abs(x)-.54)/.42))
                shift=1-min(1,abs(y-(FRONT_AXLE if y>0 else REAR_AXLE))/.43)
                updated.append((x+math.copysign(.105*scale*shift,x),y,z+.11*scale*shift))
            part.vertices=updated
        if name=="Rear_FuelCan":
            part.vertices=[(x,y-.048,z-.065) for x,y,z in part.vertices]
        return emit(name,part,parent,smooth=name in {"Rear_FuelCan","Exhaust","Underbody_Suspension"})

    body_shell(root,emit)
    cabin(root,hinges,emit)
    fenders(root,emit)
    wheels(wheel_pivots,emit,assembly)
    fascia(root,emit)
    interior_and_chassis(root,emit_chassis,True)
    studio=make_studio(scene)
    floor=bpy.data.objects["Studio_Ground"]
    rings = [(15,0),(18,.20),(20,.87),(22,2.1),(23.4,4),(24,6.6),(24,10.5)]
    vertex_rows=[[(r*math.cos(TAU*i/100),r*math.sin(TAU*i/100),z-.012) for i in range(100)]
                 for r,z in rings]
    faces=[tuple(range(100))]
    for k in range(len(rings)-1):
        for i in range(100):
            j=(i+1)%100
            faces.append((100*k+i,100*(k+1)+i,100*(k+1)+j,100*k+j))
    floor.data.clear_geometry()
    floor.data.from_pydata([point for row in vertex_rows for point in row],[],faces)
    for polygon in floor.data.polygons:
        polygon.use_smooth=True
    ground=floor.data.materials[0]
    ground.diffuse_color=(.088,.076,.076,1)
    ground.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=ground.diffuse_color

    for name,location,energy,size,color in [
        ("Key",(-2.7,4.9,6.6),1320,4.2,(1,.89,.77)),
        ("Fill",(2.1,6.1,2.8),510,4.6,(.92,.91,1)),
        ("Rim",(.55,-4.9,6.5),1160,4.0,(1,.92,.79)),
    ]:
        light=bpy.data.objects[name]
        light.location=location
        light.data.energy,light.data.size,light.data.color=energy,size,color
        point_at(light,(0,0,1.02))
    scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value=.28
    scene.camera.data.type="PERSP"
    aim(scene,"ReferenceAngle")
    scene.render.resolution_x=1500
    scene.render.resolution_y=1050
    scene.cycles.samples=44
    for obj in studio.objects:
        obj.hide_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!="VIEW_3D":
                continue
            view=area.spaces.active
            view.region_3d.view_location=(0,0,1.18)
            view.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
            view.region_3d.view_distance=6.50
            view.region_3d.view_perspective="ORTHO"
            view.shading.type="MATERIAL"
            view.shading.use_scene_world=False
            view.shading.use_scene_lights=False
            view.shading.color_type="MATERIAL"
            view.overlay.show_extras=False
            view.overlay.show_floor=False
    scene[MARKER]=True


def aim(scene, name):
    location,target,lens=VIEWS[name]
    scene.camera.location=location
    scene.camera.data.lens=lens
    point_at(scene.camera,target)


def render(scene, views, draft):
    PREVIEWS.mkdir(parents=True,exist_ok=True)
    scene.render.resolution_percentage=73 if draft else 100
    scene.cycles.samples=20 if draft else 28
    left=bpy.data.objects["Door_Left_Hinge"]
    right=bpy.data.objects["Door_Right_Hinge"]
    for view in views:
        aim(scene,view)
        left.rotation_euler.z=math.radians(-47) if view=="Cabin" else 0
        right.rotation_euler.z=math.radians(37) if view=="Cabin" else 0
        scene.render.filepath=str(PREVIEWS/(view+".png"))
        bpy.ops.render.render(write_still=True)


def validate(scene):
    graph=bpy.context.evaluated_depsgraph_get()
    assembly=bpy.data.collections[ID]
    bpy.context.view_layer.update()
    point_cloud=[]
    triangles=0
    for item in assembly.all_objects:
        if item.type!="MESH":
            continue
        obj=item.evaluated_get(graph)
        mesh=obj.data
        mesh.calc_loop_triangles()
        if any(poly.area<=1e-8 or not all(map(math.isfinite,poly.normal)) for poly in mesh.polygons):
            raise ValueError(f"Invalid face on {item.name}")
        if len({frozenset(face.vertices) for face in mesh.polygons})!=len(mesh.polygons):
            raise ValueError(f"Duplicate polygon on {item.name}")
        if not mesh.uv_layers or any(not all(map(math.isfinite,loop.uv)) for loop in mesh.uv_layers.active.data):
            raise ValueError(f"Invalid UV on {item.name}")
        points=[obj.matrix_world@vertex.co for vertex in mesh.vertices]
        if any(not all(map(math.isfinite,p)) for p in points):
            raise ValueError(f"Invalid coordinate on {item.name}")
        point_cloud.extend(points)
        triangles+=len(mesh.loop_triangles)
    for name,center in WHEEL_POSITIONS.items():
        wheel=bpy.data.objects["Wheel_"+name]
        tire=bpy.data.objects["Tire_"+name+"_LOD0"]
        if (wheel.matrix_world.translation-Vector(center)).length>.00001 or len(wheel.children)!=2:
            raise ValueError(f"Invalid wheel center {name}")
        lower=min((tire.matrix_world@v.co).z for v in tire.data.vertices)
        if not -.0005<=lower<.007:
            raise ValueError(f"Uneven tire contact on {name}: {lower}")
        side="Left" if name.endswith("Left") else "Right"
        aero="Front" if name.startswith("Front") else "Rear"
        fender=bpy.data.objects[f"Fender_{aero}{side}_LOD0"]
        poke = max(abs((tire.matrix_world@p.co).x) for p in tire.data.vertices)-max(
            abs((fender.matrix_world@p.co).x) for p in fender.data.vertices)
        if not .014<poke<.15:
            raise ValueError(f"Unexpected tread stance on {name}: {poke}")
        high=max((tire.matrix_world@p.co).z for p in tire.data.vertices)
        arch=min((fender.matrix_world@p.co).z for p in fender.data.vertices
                 if abs((fender.matrix_world@p.co).y-center[1])<.05)
        if not .015<arch-high<.10:
            raise ValueError(f"Unexpected crown clearance on {name}: {arch-high}")
        print(f"REFINED {name}: tire contact z={lower:.4f}, sidewall poke={poke:.3f}, arch clearance={arch-high:.3f}")
    sizes=[max(v[i] for v in point_cloud)-min(v[i] for v in point_cloud) for i in range(3)]
    print(f"REFINED evaluated triangles={triangles}, dimensions={sizes}")


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--views",nargs="*",choices=tuple(VIEWS),default=["ReferenceAngle"])
    parser.add_argument("--render-only",action="store_true")
    parser.add_argument("--draft",action="store_true")
    parser.add_argument("--replace-draft",action="store_true")
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    if args.render_only:
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
        scene=bpy.context.scene
        dims=bpy.data.images[TEXTURE.name].size
        if tuple(dims)!=(1024,1024):
            raise ValueError("The relative livery texture link did not resolve")
    else:
        if (SOURCE.exists() or TEXTURE.exists()) and not args.replace_draft:
            raise FileExistsError(f"Preserving the existing source or texture for {ID}.")
        if SOURCE.exists():
            bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
            if bpy.context.scene.get(MARKER)!=True:
                raise ValueError(f"Refusing to replace an unrelated Blender asset {SOURCE}")
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene=bpy.context.scene
        scene.name=ID+" Modeling"
        scene.unit_settings.system="METRIC"
        scene.unit_settings.scale_length=1
        build(scene)
        validate(scene)
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE),relative_remap=False)
    validate(scene)
    if args.views:
        render(scene,args.views,args.draft)


if __name__=="__main__":
    main()
