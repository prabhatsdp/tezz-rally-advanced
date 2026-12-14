"""Author the modeling-only Flash 26 rebuild from the updated drawing set."""
from pathlib import Path
import math
import os
import sys

import bpy
from mathutils import Vector

SCRIPT = Path(__file__).resolve()
sys.path.insert(0, str(SCRIPT.parent))
from create_flash_72 import Mesh, collection, empty, insert_frame, radial

ROOT = SCRIPT.parents[3]
SOURCE = ROOT / "Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe_Rebuild.blend"
ASSET = "Flash26_RallyCoupe_Rebuild"
AXLES = (("Front", 1.08), ("Rear", -1.14))
TIRES = (.355, .298)
TRACK = .724
ARCH_CUT = .397
SIDES = ((-1, "L"), (1, "R"))
# Clay values are assigned per modeling assembly to keep the seams and volumes readable.
CLAY = {"Body":.66, "Rubber":.092, "Trim":.205, "Seal":.14, "Grille":.115, "Glass":.084, "Lens":.67,
        "Metal":.41, "Interior":.235, "Seat":.19, "Studio":.18,
        "Underbody":.21, "Skid":.37, "Axle":.32, "Suspension":.53,
        "Linkage":.27, "Exhaust":.43, "Brake":.47}
# y, outer shoulder half-width, outer shoulder z, centerline deck z, fender crown rise.
PROFILE = [
    (-1.950,.567,.697,.731,.010),(-1.909,.674,.735,.763,.018),(-1.850,.743,.773,.804,.024),
    (-1.740,.797,.818,.844,.026),(-1.625,.832,.854,.883,.030),(-1.503,.846,.883,.914,.035),
    (-1.376,.857,.901,.921,.032),(-1.240,.862,.905,.922,.031),(-1.108,.858,.900,.921,.026),
    (-.991,.844,.893,.919,.020),(-.874,.815,.887,.917,.018),(-.765,.795,.882,.917,.016),
    (-.640,.780,.880,.919,.016),(-.469,.774,.880,.921,.014),(-.250,.769,.881,.924,.013),
    (0,.768,.883,.927,.014),(.205,.769,.885,.929,.015),(.391,.773,.884,.929,.018),
    (.560,.781,.882,.930,.022),(.647,.791,.875,.924,.029),(.758,.804,.865,.909,.031),
    (.884,.828,.857,.901,.036),(1.021,.846,.845,.887,.039),(1.160,.851,.831,.870,.049),
    (1.289,.848,.806,.850,.063),(1.409,.835,.780,.818,.076),(1.514,.812,.745,.782,.088),
    (1.629,.786,.705,.735,.099),(1.750,.752,.654,.681,.092),(1.832,.712,.610,.636,.075),
    (1.902,.633,.549,.565,.041),(1.936,.553,.517,.525,.019),
]


def interpolate(rows, x):
    for a, b in zip(rows, rows[1:]):
        if a[0] <= x <= b[0]:
            f = (x-a[0]) / (b[0]-a[0])
            return tuple(i+(j-i)*f for i,j in zip(a[1:],b[1:]))
    return (rows[0] if x < rows[0][0] else rows[-1])[1:]


LIFT = [(-1.95,0),(-1.52,.016),(-.9,.041),(-.35,.043),(.63,.047),(1.42,.060),(1.83,.032),(1.936,0)]
BODY_TUCK = [(-1.950,.022),(-1.740,.038),(-1.240,.038),(-.874,.030),(-.640,.026),
             (0,.023),(.647,.026),(1.160,.035),(1.514,.039),(1.750,.038),(1.936,.022)]
HOOD_CROWN = [(.60,0),(.76,.013),(1.03,.036),(1.34,.062),(1.65,.083),(1.936,.095)]


def section(y):
    width, shoulder, center, crest = interpolate(PROFILE,y)
    lift, = interpolate(LIFT,y)
    tuck, = interpolate(BODY_TUCK,y)
    return width-tuck, shoulder+lift, center+lift, crest


def angles(n):
    return [i*math.tau/n for i in range(n)]


def patch(rows, slot, thickness=None, closed=False, smooth=False):
    shape = Mesh()
    if thickness and closed:
        shape.solid_grid(rows, thickness, slot)
        if smooth:
            count = (len(rows)-1)*(len(rows[0])-1)
            shape.smooth[:count] = [True]*count
    else:
        n, m = len(rows[0]), len(rows)
        points = [p for row in rows for p in row]
        faces = [(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(m-1) for j in range(n-1)]
        if thickness:
            edge = [*range(n), *(i*n+n-1 for i in range(1,m)),
                    *((m-1)*n+j for j in range(n-2,-1,-1)), *(i*n for i in range(m-2,0,-1))]
            back = len(points)
            points += [Vector(points[i])+Vector(thickness) for i in edge]
            faces += [(a,b,back+(i+1)%len(edge),back+i) for i,(a,b) in enumerate(zip(edge,edge[1:]+edge[:1]))]
        shape.add(points,faces,slot)
        if smooth:
            count = (m-1)*(n-1)
            shape.smooth[:count] = [True]*count
    return shape


def box(emit, name, center, size, slot, corner=.009, parent=None):
    mesh = Mesh()
    mesh.box(center,size,slot,corner)
    return emit(name,mesh,parent)


def tube(emit, name, points, radius, slot, parent=None, segments=6):
    mesh = Mesh()
    mesh.pipe(points,radius,slot,segments,smooth=True)
    return emit(name,mesh,parent)


def deck_profile(y, u):
    w, z, middle, crest = section(y)
    crown_distance=min(1,abs(u-.79)/.27)
    angular_crest=(1-crown_distance)**1.1
    rounded_crest=.5+.5*math.cos(math.pi*crown_distance)
    nose_blend=smoothstep((y-.98)/.40)
    horn=(angular_crest+(rounded_crest-angular_crest)*nose_blend)*min(1,(1-u)/.13)
    crown, = interpolate(HOOD_CROWN,y)
    return Vector((w*u,y,middle+(z-middle)*u*u+crest*horn+crown*(1-u*u)**1.65))


def flank_profile(y,z):
    w, shoulder, _, _ = section(y)
    depth = min(1,max(0,(shoulder-z)/.64))
    between_axles = AXLES[1][1] < y < AXLES[0][1]
    distance = min(abs(y-axle) for _,axle in AXLES)
    tuck = .045*smoothstep((distance-.35)/.36)*smoothstep(depth/.68) if between_axles else 0
    return Vector((min(.875,w+.026*math.sin(math.pi*depth)-.070*depth*depth-tuck),y,z))


def smoothstep(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)


def nose_position(y,u):
    return y-.149*smoothstep((y-1.305)/.631)*u*u


ROLL_START = .83
ROLL_JOIN = .61


def shoulder_roll(y):
    """One cubic shoulder section carries the deck tangent into the flank."""
    _, shoulder, _, _ = section(y)
    top = deck_profile(y,ROLL_START)
    bottom = flank_profile(y,shoulder-.135)
    deck_tangent = (deck_profile(y,ROLL_START+.001)-deck_profile(y,ROLL_START-.001)).normalized()
    flank_tangent = (bottom-flank_profile(y,bottom.z+.001)).normalized()
    return top,top+deck_tangent*(bottom.x-top.x)*.59,bottom-flank_tangent*.058,bottom


def roll_point(curve,t):
    a,b,c,d = curve
    s = 1-t
    return a*s**3+3*b*s*s*t+3*c*s*t*t+d*t**3


def outer(y,u,side=1):
    if u <= ROLL_START:
        point = deck_profile(y,u)
    else:
        point = roll_point(shoulder_roll(y),ROLL_JOIN*(u-ROLL_START)/(1-ROLL_START))
    return Vector((side*point.x,nose_position(y,u),point.z))


def side_point(y,z,side):
    curve = shoulder_roll(y)
    if z < curve[-1].z:
        point = flank_profile(y,z)
    elif z >= curve[0].z:
        point = curve[0]
    else:
        lo, hi = 0, 1
        for _ in range(20):
            t = (lo+hi)*.5
            if roll_point(curve,t).z > z:
                lo = t
            else:
                hi = t
        point = roll_point(curve,(lo+hi)*.5)
    return Vector((side*point.x,nose_position(y,1),z))


def shoulder_station(y):
    if y <= 1.305:
        return y
    start,end=y,y+.149
    for _ in range(15):
        mid=(start+end)*.5
        if nose_position(mid,1) < y:
            start=mid
        else:
            end=mid
    return (start+end)*.5


def smooth_shoulder(obj, side):
    """Share the analytic shoulder normal across the separate editable panels."""
    mesh = obj.data
    offset = obj.parent.location if obj.parent.name.startswith("Door_") else Vector()
    normals = [Vector(normal.vector) for normal in mesh.corner_normals]
    for poly in mesh.polygons:
        if not poly.use_smooth:
            continue
        for loop in poly.loop_indices:
            point = mesh.vertices[mesh.loops[loop].vertex_index].co+offset
            y = shoulder_station(point.y)
            curve = shoulder_roll(y)
            junction = roll_point(curve,ROLL_JOIN)
            if abs(point.z-junction.z) > .011 or abs(abs(point.x)-junction.x) > .010:
                continue
            along = roll_point(shoulder_roll(y+.001),ROLL_JOIN)-roll_point(shoulder_roll(y-.001),ROLL_JOIN)
            along.y = nose_position(y+.001,1)-nose_position(y-.001,1)
            across = roll_point(curve,ROLL_JOIN+.001)-roll_point(curve,ROLL_JOIN-.001)
            along.x *= side
            across.x *= side
            normal = across.cross(along).normalized()
            if normal.dot(normals[loop]) < 0:
                normal.negate()
            normals[loop] = normal
    mesh.normals_split_custom_set(normals)
    return obj


def lower_skin(y):
    for _, axle in AXLES:
        if abs(y-axle) <= ARCH_CUT:
            return TIRES[0]+math.sqrt(max(0,ARCH_CUT**2-(y-axle)**2))
    return .254+.059*max(0,abs(y)-1.53)


def step(a, b, n):
    return [a+(b-a)*i/n for i in range(n+1)]


def controlled_surface(emit, label, samples_y, coordinate, columns, slot, thickness=None, smooth=False):
    return emit(label,patch([[coordinate(y,t) for t in columns] for y in samples_y],slot,thickness,smooth=smooth))


def door_cut(y,z):
    front = min(1,max(0,(y+.64)/1.27))
    return y + (1-front)*(.021-.032*(z-.26)/.62) + front*(-.032+.032*(z-.26)/.62)


def flank_station(y,z):
    return door_cut(y,z) if -.665<y<.666 else y


def rear_haunch(y,u,side):
    p=outer(y,u,side)
    p.z += .010*(1-u)
    return p


def body(emit, groups):
    # Common edges are sampled at the same longitudinal stations on adjacent panels.
    hood_start, hood_end = .629, 1.884
    lamp_a, lamp_b = 1.380, 1.892
    lamp_u = (.515,.612,.709,.803,.865,.923,.963,1)
    cuts = [.629,.634,-.634,-.629,-1.456,1.936,-1.950,lamp_a,lamp_b]
    stations = sorted(set([p[0] for p in PROFILE] + cuts +
                          [round(y+ARCH_CUT*math.cos(a),6) for _,y in AXLES for a in step(0,math.pi,10)]))
    lamp_y = [y for y in stations if lamp_a <= y <= lamp_b]
    cabin_door_anchors = {side:groups(f"Door_{tag}_Hinge",(side*.733,.626,.675)) for side,tag in SIDES}
    for side,tag in SIDES:
        def panel(label, y_rows, parent=None):
            rows = []
            for y in y_rows:
                top = outer(y,1).z
                floor = min(top-.052,lower_skin(y))
                row = []
                for s in (0,.30,.62,.80,.91,1):
                    z = floor+(top-floor)*s
                    mapped = flank_station(y,z)
                    point = outer(mapped,1,side) if s == 1 else side_point(mapped,z,side)
                    if parent:
                        point -= parent.location
                    row.append(tuple(point))
                rows.append(row)
            shape=patch(rows,"Body",(-side*.012,0,-.004),closed=bool(parent),smooth=True)
            return smooth_shoulder(emit(label,shape,parent),side)

        panel("Front_Fender_Side_"+tag,[.635]+[y for y in stations if y>.635])
        panel("Rear_Quarter_Side_"+tag,[y for y in stations if y<-.638]+[-.638])
        panel("Door_"+tag,[-.628]+[y for y in stations if -.628<y<.627]+[.627],cabin_door_anchors[side])
        for label,station in (("Front",.631),("Rear",-.633)):
            rows=[]
            for y in (station-.032,station,station+.032):
                row=[]
                for z in (.270,.331,.460,.588,.710,.815,outer(y,1).z):
                    point=side_point(flank_station(y,z),z,side)
                    point.x-=side*.022
                    row.append(point)
                rows.append(row)
            emit(f"Door_Jamb_Return_{label}_{tag}",patch(rows,"Seal",(-side*.009,0,0),smooth=True))
        for axle,y in AXLES:
            rows=[]
            arch_section=((.482,-.004),(.458,.004),(.436,.018),(.415,.039),(.399,.053),(.388,.030))
            for a in step(-.27,math.pi+.27,40):
                row=[]
                for radius,flange in arch_section:
                    sy = y + radius*math.cos(a)
                    z = TIRES[0]+radius*math.sin(a)
                    # The caps taper into the front and rear panel instead of widening the whole shell.
                    end_taper = .30+.70*max(0,math.sin(a))**.70
                    x = min(.875,abs(side_point(sy,z,side).x)+flange*end_taper)
                    row.append((side*x,sy,z))
                rows.append(row)
            arch=patch(rows,"Body",(-side*.023,0,0),smooth=True)
            # The last radial strip is the molded lip along the inside of the arch.
            bands=len(arch_section)-1
            for index in range(bands-1,(len(rows)-1)*bands,bands):
                arch.slots[index] = "Trim"
            emit(f"Fender_Flare_{axle}_{tag}",arch)

        rocker=[]
        for y in (-.865,-.813,-.749,-.660,-.469,-.250,0,.205,.391,.560,.670,.761,.822):
            end=.032*smoothstep((abs(y)-.66)/.23)
            row=[]
            for dx,z in ((-.020,.254),(-.002,.266),(.016,.288),(.023,.317),(.017,.356),(.003,.392),(-.018,.401)):
                x=side_point(y,z,side).x+side*(dx-end)
                row.append((x,y,z))
            rocker.append(row)
        emit(f"Rocker_{tag}",patch(rocker,"Trim",(-side*.018,0,0),closed=True,smooth=True))

        # Hood, fender and lamp cheek share a boundary rule. The cheek maps a quad
        # perimeter into circular edge loops around the opening.
        forward = [hood_start]+[y for y in stations if hood_start<y<lamp_a]+[lamp_a]
        for label, rows in (("Front_Fender_Top",forward),("Nose_Corner",[lamp_b,1.902,1.936])):
            surface=controlled_surface(emit,f"{label}_{tag}",rows,
                                       lambda y,t:outer(y,t,side),lamp_u,"Body",(0,0,-.012),True)
            smooth_shoulder(surface,side)
        rear = [y for y in stations if y<=-1.456]
        surface=controlled_surface(emit,f"Rear_Haunch_{tag}",rear,lambda y,u:rear_haunch(y,u,side),
                                   (.62,.75,.83,.89,.945,1),"Body",(0,0,-.012),True)
        smooth_shoulder(surface,side)
        headlamp(emit,side,tag,lamp_y,lamp_u)
        housing=Mesh()
        housing.y_box(side*.640,1.745,.529,.153,.043,.076,.023,"Trim",.008)
        emit(f"Front_Indicator_Housing_{tag}",housing)
        indicator=Mesh()
        indicator.y_box(side*.640,1.770,.529,.130,.015,.054,.018,"Lens",.004)
        emit(f"Front_Indicator_Lens_{tag}",indicator)
        side_marker=Mesh()
        z=.679
        side_marker.y_box(side*abs(side_point(.732,z,side).x),.733,z,.018,.062,.035,.006,"Lens",.003)
        emit(f"Side_Indicator_{tag}",side_marker)
    hood_rows = sorted(set([hood_start,.647,.758,.884,1.021,1.160,1.289,1.375,*lamp_y,hood_end,1.910,1.936]))
    def hood_line(y,u):
        p=outer(y,abs(u)*.515,1 if u>=0 else -1)
        p.x*=.984
        return p
    hood = emit("Hood",patch([[hood_line(y,u) for u in (-1,-.74,-.38,0,.38,.74,1)] for y in hood_rows],
                             "Body",(0,0,-.014),closed=True,smooth=True))
    # Hinge root is at the rear of the bonnet. The mesh retains the authored world pose.
    groups("Hood_Hinge",(0,hood_start,.928),adopt=hood)
    for side,tag in SIDES:
        for i,(y,u,l,w) in enumerate(((.827,.42,.107,.055),(1.123,.44,.060,.035))):
            local = Mesh()
            point = outer(y,u,side)
            local.box((point.x,y,point.z+.003),(w,l,.017),"Trim",.004)
            details = emit(f"Hood_Vent_{tag}_{i+1}",local)
            # Keep hood vents with the hood when inspecting the cuts in Blender.
            world = details.matrix_world.copy()
            details.parent = hood.parent
            bpy.context.view_layer.update()
            details.matrix_world = world
    deck_rows=[y for y in stations if y < -1.456]+[-1.456]
    controlled_surface(emit,"Rear_Deck_Lid",deck_rows,
                       lambda y,u:outer(y,abs(u)*.62,1 if u>=0 else -1),
                       (-1,-.84,-.54,-.23,0,.23,.54,.84,1),"Body",(0,0,-.015))
    nose=[]
    for u in (-1,-.963,-.923,-.865,-.803,-.709,-.612,-.515,-.35,-.18,0,.18,.35,.515,.612,.709,.803,.865,.923,.963,1):
        upper=outer(1.936,abs(u),1 if u>=0 else -1)
        lower=Vector((upper.x*1.04,upper.y+.018*(1-u*u),.409))
        nose.append((upper,upper.lerp(lower,.37)+Vector((0,.012,0)),lower))
    emit("Front_Apron",patch(nose,"Body",(0,-.013,0),smooth=True))
    fascia=Mesh()
    fascia.rings([[(-.693,-1.865,z),(-.576,-1.947,z),(.576,-1.947,z),(.693,-1.865,z)] for z in (.378,.711)],"Body")
    emit("Rear_Apron",fascia)
    return cabin_door_anchors,stations


def headlamp(emit,side,tag,ys,us):
    domain=[(ys[0],u) for u in us[:-1]]
    domain += [(y,us[-1]) for y in ys[:-1]]
    domain += [(ys[-1],u) for u in us[:0:-1]]
    domain += [(y,us[0]) for y in ys[:0:-1]]
    boundary=[outer(y,u,side) for y,u in domain]
    normal = Vector((side*.255,.780,.572)).normalized()
    center = Vector((side*.587,1.624,.762))-normal*.021
    shell=[]
    for y,u in domain:
        along=outer(y+.040,u,side)-outer(y-.040,u,side)
        across=outer(y,min(1,u+.035),side)-outer(y,u-.035,side)
        n=across.cross(along).normalized()
        shell.append(n if n.dot(normal)>0 else -n)

    # Subdivide along each shared edge so the new samples remain on the fender
    # boundary while the inner ring follows the lens at close, even intervals.
    def subdivide_loop(loop):
        return [a.lerp(b,t) for a,b in zip(loop,loop[1:]+loop[:1]) for t in (0,1/3,2/3)]

    boundary=subdivide_loop(boundary)
    shell=[n.normalized() for n in subdivide_loop(shell)]
    axis_x = Vector((1,0,0))
    axis_x = (axis_x-normal*axis_x.dot(normal)).normalized()
    axis_z = normal.cross(axis_x)
    directions=[]
    for p in boundary:
        diff=p-center
        theta=math.atan2(diff.dot(axis_z),diff.dot(axis_x))
        directions.append(axis_x*math.cos(theta)+axis_z*math.sin(theta))
    def ring(radius,depth):
        return [center+axis*radius+normal*depth for axis in directions]
    edge = ring(.145,.004)
    cheek = Mesh()
    for_t=(0,.13,.28,.47,.64,.79,.91,1)
    rings=[]
    normals=[]
    for t in for_t:
        row=[]
        for start,end,n in zip(boundary,edge,shell):
            delta=end-start
            rise=delta.dot(normal)
            radial=delta-normal*rise
            # Keep projected edge loops concentric. Limit the outer tangent so
            # the painted panel cannot form a ridge between the fender and bezel.
            slope=-n.dot(radial)/max(.25,n.dot(normal))
            slope=max(min(0,2.6*rise),min(max(0,2.6*rise),slope))
            depth=rise*smoothstep(t)+slope*t*(1-t)**2
            row.append(start+radial*t+normal*depth)
            normals.append(n.lerp(normal,smoothstep(t)).normalized())
        rings.append(row)
    cheek.rings([*rings,ring(.134,-.005),ring(.132,-.025)],"Body",cap=False,smooth=True)
    cheek_obj=emit(f"Headlamp_Quad_Surround_{tag}",cheek)
    loops=[]
    for polygon in cheek_obj.data.polygons:
        for index in polygon.loop_indices:
            vertex=cheek_obj.data.loops[index].vertex_index
            n=normals[vertex] if vertex<len(normals) else normal
            loops.append(n if n.dot(polygon.normal)>0 else -n)
    cheek_obj.data.normals_split_custom_set(loops)
    bezel=Mesh()
    # The painted opening, housing and lens share the same angular samples.
    bezel.rings([ring(.134,-.026),ring(.135,-.009),ring(.131,-.004),
                 ring(.123,-.010),ring(.122,-.027)],
                "Trim",loop=True,cap=False,smooth=True)
    emit(f"Headlamp_Bezel_{tag}",bezel)
    lens=Mesh()
    lens.rings([ring(.122,-.012),ring(.123,-.004),ring(.106,.005),
                ring(.055,.011)],"Lens",smooth=True)
    emit(f"Headlamp_Lens_{tag}",lens)


def inset_surface(emit,name,surface,domain,direction):
    outer_points = [surface(u,t) for u,t in domain]
    opening = [(u*.935,.047+t*.881) for u,t in domain]
    inner_points = [surface(u,t) for u,t in opening]
    frame=insert_frame(outer_points,inner_points,tuple(direction*.016),"Body")
    emit(name+"_Frame",frame)
    glass_domain = [(u*.973,.5+(t-.5)*.973) for u,t in opening]
    seal_open = [surface(u,t) for u,t in glass_domain]
    seal_backing = [surface(u*1.014,.5+(t-.5)*1.025)+direction*.003 for u,t in opening]
    seal=insert_frame(seal_backing,seal_open,tuple(direction*.017),"Trim")
    emit(name+"_Seal",seal)
    pane=Mesh()
    # The pane extends under the seal on every edge.
    rings = [[surface(u*s,.5+(t-.5)*s)+direction*.007 for u,t in glass_domain] for s in (.22,.60,1.026)]
    pane.rings(rings,"Glass",cap=False,smooth=True)
    center = surface(0,.5)+direction*.006
    pane.add([center,*rings[0]],[(0, i+1,(i+1)%len(rings[0])+1) for i in range(len(rings[0]))],"Glass",True)
    emit(name+"_Glass",pane)


def cabin(emit,pivot,doors,body_stations):
    # Front rail, crown and rear rail are shared with both wraparound glazing panels.
    roof=[
        (.167,.489,1.355,1.410),(.080,.509,1.405,1.451),
        (-.045,.520,1.439,1.475),(-.216,.519,1.450,1.480),
        (-.373,.515,1.438,1.474),(-.514,.509,1.416,1.452),
        (-.635,.502,1.382,1.420),(-.745,.491,1.337,1.377),(-.791,.483,1.311,1.354),
    ]
    roof_columns=(-1,-.955,-.88,-.77,-.62,-.36,0,.36,.62,.77,.88,.955,1)
    def cross(row,u):
        y,w,edge,top=row
        corner=abs(u)**4
        front_round=max(0,1-(roof[0][0]-y)/.23)
        rear_round=max(0,1-(y-roof[-1][0])/.21)
        y += corner*(rear_round*.030-front_round*.041)
        z = top-(top-edge-.010)*abs(u)**2.05-.014*corner-.009*abs(u)**6
        width = .850+.050*max(front_round,rear_round)
        return Vector((w*width*u,y,z))

    def roof_edge(row,u):
        return Vector(interpolate([(s,*cross(row,s)) for s in roof_columns],u))

    def crown_tangent(side,y):
        tangents=[]
        for row in reversed(roof):
            edge=cross(row,side)
            tangent=edge-cross(row,.998*side)
            tangent.y=0
            tangents.append((edge.y,*tangent.normalized()))
        return Vector(interpolate(tangents,y)).normalized()

    def crown_seam_normals(obj,side,line):
        mesh=obj.data
        normals=[Vector(normal.vector) for normal in mesh.corner_normals]
        for poly in mesh.polygons:
            if not poly.use_smooth:
                continue
            for loop in poly.loop_indices:
                point=mesh.vertices[mesh.loops[loop].vertex_index].co
                if not line[0][0]-.001 <= point.y <= line[-1][0]+.001:
                    continue
                x,z=interpolate(line,point.y)
                if abs(point.x-x) > .001 or abs(point.z-z) > .001:
                    continue
                before=interpolate(line,point.y-.003)
                after=interpolate(line,point.y+.003)
                along=Vector((after[0]-before[0],min(line[-1][0],point.y+.003)-
                              max(line[0][0],point.y-.003),after[1]-before[1]))
                normal=crown_tangent(side,point.y).cross(along).normalized()
                normals[loop]=normal if normal.dot(normals[loop])>=0 else -normal
        mesh.normals_split_custom_set(normals)

    body_roof=patch([[cross(row,u) for u in roof_columns] for row in roof],"Body",(0,0,-.018),smooth=True)
    roof_object=emit("Roof_Crown",body_roof)

    def front(u,t):
        low=Vector((.660*u,.616+.059*(1-u*u),.938+.029*u*u))
        return low.lerp(roof_edge(roof[0],u),t)
    def rear(u,t):
        low=Vector((.574*u,-1.479+.048*u*u,.928+.023*u*u))
        return low.lerp(roof_edge(roof[-1],u),t)

    glazing_columns=roof_columns[1:-1]
    for label,surface,direction in (("Windshield",front,Vector((0,-.74,-.57))),
                                    ("Backlight",rear,Vector((0,.55,-.83)))):
        domain = [*((u,0) for u in roof_columns),(1,.15),(1,.80),(1,.93),
                  *((u,1) for u in reversed(roof_columns)),(-1,.93),(-1,.80),(-1,.15)]
        inset_surface(emit,label,surface,domain,direction)
        # A recessed inner return closes the view behind the painted pillars and glass seal.
        for side,tag in SIDES:
            return_rows=[]
            for t in (0,.12,.28,.45,.63,.80,.93,1):
                seam=surface(side,t)
                outward=Vector((side,0,0))
                return_rows.append((
                    seam+outward*.022+direction*.014,
                    seam+outward*.003+direction*.022,
                    seam-outward*.024+direction*.034,
                ))
            emit(f"{label}_Pillar_Liner_{tag}",patch(return_rows,"Seal",(0,.009,-.012),closed=True,smooth=True))
    cowl=patch([[front(u,0),front(u,0).lerp(outer(.629,abs(u)*.515,1 if u>=0 else -1),.52),
                 outer(.629,abs(u)*.515,1 if u>=0 else -1)+Vector((0,-.006,-.006))]
                for u in (-1,*glazing_columns,1)],"Body",(0,0,-.018),smooth=True)
    emit("Windshield_Cowl",cowl)
    dash_top=[]
    for u in roof_columns:
        cowl_point=front(u,0)
        dash_edge=Vector((.608*u,.455+.031*u*u,.915-.018*u*u))
        middle=cowl_point.lerp(dash_edge,.49)-Vector((0,0,.010))
        dash_top.append((cowl_point+Vector((0,-.012,-.012)),middle,dash_edge))
    emit("Dashboard_Cowl_Infill",patch(dash_top,"Interior",(0,0,-.019),closed=True,smooth=True))
    deck_rail=patch([[rear(u,0),outer(-1.499,abs(u)*.62,1 if u>=0 else -1)+Vector((0,0,-.011))]
                     for u in roof_columns],"Body",(0,0,-.017),smooth=True)
    emit("Backlight_Deck_Rail",deck_rail)

    def cabin_x(y,z):
        return .674-(z-.930)*.382-.028*max(0,-y-.72)

    main_knots=[(.549,.930),(.366,1.091),(.173,1.306),(.092,1.363),(-.062,1.397),
                (-.293,1.407),(-.475,1.386),(-.512,1.350),(-.522,1.025),(-.521,.931),
                (-.255,.927),(.050,.926),(.353,.927)]
    rear_knots=[(-.570,.934),(-.568,1.359),(-.630,1.348),(-.768,1.285),
                (-.889,1.214),(-1.015,1.133),(-1.119,1.057),(-1.170,1.011),
                (-1.171,.974),(-1.125,.949),(-.945,.933),(-.762,.927)]
    for side,tag in SIDES:
        def xyz(y,z,offset=0):
            z += .040*max(0,min(1,(1.34-z)/.42))
            return Vector((side*(cabin_x(y,z)+offset),y,z))
        def side_window(label, points,parent=None):
            center=sum(points,Vector())/len(points)
            inside=[p.lerp(center,.067) for p in points]
            backing=[p.lerp(center,-.025)-Vector((side*.002,0,0)) for p in points]
            if parent:
                backing=[p-parent.location for p in backing]
                inside=[p-parent.location for p in inside]
            frame=insert_frame(backing,inside,(-side*.022,0,0),"Trim")
            emit(label+"_Seal",frame,parent)
            surface=Mesh()
            plane=[p.lerp(q,.38)-Vector((side*.007,0,0))
                   for p,q in zip(inside,backing)]
            surface.prism(plane,(-side*.010,0,0),"Glass")
            emit(label+"_Glass",surface,parent)
        hinge=doors[side]
        door=[xyz(y,z) for y,z in main_knots]
        quarter=[xyz(y,z) for y,z in rear_knots]
        side_window(f"Door_{tag}",door,hinge)
        side_window(f"Quarter_{tag}",quarter)
        pillar_outline=[(p.z,p.x,p.y) for p in door[:6]]
        pillar_cap=[]
        for t in (0,.14,.28,.42,.56,.70,.84,1):
            edge=front(side,t)
            x,y=interpolate(pillar_outline,edge.z)
            glass_side=Vector((x-side*.022,y-.013,edge.z))
            glass_front=edge+Vector((-side*.017,-.022,-.006))
            ridge=glass_front.lerp(glass_side,.52)+Vector((-side*.006,0,0))
            pillar_cap.append((glass_front,ridge,glass_side))
        emit(f"Cockpit_A_Pillar_Cap_{tag}",patch(pillar_cap,"Interior",(-side*.014,0,0),
                                                 closed=True,smooth=True))

        def strip(label, rows, slot="Body", parent=None):
            offset=parent.location if parent else Vector()
            return emit(f"{label}_{tag}",patch([[p-offset for p in row] for row in rows],
                        slot,(-side*.017,0,-.007),smooth=True),parent)

        def profile(points):
            return [(p.y,p.x,p.z) for p in sorted(points,key=lambda p:p.y)]

        def sample(line,y):
            x,z=interpolate(line,y)
            return Vector((x,y,z))

        crown_line=[cross(row,side) for row in roof]
        roof_line=[front(side,0),*crown_line,rear(side,0)]
        # Extend the rail over the corners so its inner edge stays above the B-pillar cap.
        bridge=door[7].lerp(quarter[1],.5)+Vector((0,0,.018))
        heel=rear_haunch(roof_line[-1].y,.81,side)
        window_line=[*door[:8],bridge,*quarter[1:9],heel]
        high,low=profile(roof_line),profile(window_line)
        stations=sorted(set([p.y for p in roof_line]+[p.y for p in window_line]))
        rows=[]
        for y in stations:
            outer_rail=sample(high,y)
            inner_rail=sample(low,y)
            span=inner_rail-outer_rail
            amount=max(0,min(1,(y-crown_line[-1].y+.21)/.21,(crown_line[0].y-y+.23)/.23))
            start=span.normalized().lerp(crown_tangent(side,y),amount).normalized()
            finish=span.normalized().lerp(Vector((side*.33,0,-.944)),amount).normalized()
            curve=(outer_rail,outer_rail+start*span.length*.40,
                   inner_rail-finish*span.length*.31,inner_rail)
            rows.append(tuple(roll_point(curve,t) for t in (1,.79,.55,.32,.14,0)))
        rail_object=strip("Roof_Side_Rail",rows)
        line=profile(crown_line)
        crown_seam_normals(roof_object,side,line)
        crown_seam_normals(rail_object,side,line)
        # Close the lower C-pillar where the sloped rail passes over the rear deck.
        heel_row=rows[0]
        deck_row=[]
        for point in heel_row:
            y=-1.482
            width,_,_,_=section(y)
            deck_row.append(rear_haunch(y,abs(point.x)/width,side)-Vector((0,0,.010)))
        strip("C_Pillar_Heel",(heel_row,deck_row))
        lift=Vector((-side*.006,0,.009))
        b_pillar=[(a,a.lerp(b,.5),b) for a,b in
                  ((door[9],quarter[0]),(door[8],quarter[0].lerp(quarter[1],.24)))]
        b_pillar.append((door[7]+lift,bridge+lift,quarter[1]+lift))
        strip("B_Pillar",b_pillar,"Trim")

        def belt(label, inner, end, start, parent=None, join_rear=False):
            rows=[]
            line=profile(inner)
            samples={end,start,*(p.y for p in inner if end<p.y<start),*(y for y in body_stations if end<y<start)}
            columns=(.62,.75,.83,.89,.945,1)
            for y in sorted(samples):
                edge=sample(line,y)
                flank=outer(flank_station(y,outer(y,1).z),1,side)
                blend=max(0,1-(y-end)/.160) if join_rear else 0
                row=[]
                for u in columns:
                    t=(u-.62)/.38
                    point=edge.lerp(flank,t)+Vector((0,0,.023*math.sin(math.pi*t)))
                    point=point.lerp(rear_haunch(y,u,side),blend)
                    row.append(point)
                rows.append(row)
            smooth_shoulder(strip(label,rows,parent=parent),side)

        belt("Door_Belt_Cap",[*door[9:],door[0]],-.628,.627,hinge)
        belt("Quarter_Belt_Cap",[heel,*quarter[8:],quarter[0]],-1.456,-.638,join_rear=True)
        sill_return=[door[9],quarter[0]]
        belt("Pillar_Belt_Return",sill_return,-.638,-.628)
        belt("Front_Cowl_Return",[door[0],front(side,0)],.616,.640)

        handle=side_point(-.425,.813,side)+Vector((side*.008,0,0))
        box(emit,f"Door_Handle_{tag}",handle-hinge.location,(.030,.095,.024),"Trim",.006,hinge)
        box(emit,f"Door_Interior_Trim_{tag}",Vector((side*.626,.010,.641))-hinge.location,(.072,.940,.285),"Interior",.031,hinge)
        box(emit,f"Armrest_{tag}",Vector((side*.580,-.036,.613))-hinge.location,(.094,.389,.047),"Trim",.011,hinge)
        mirrors(emit,pivot,side,tag,hinge)

    wipers(emit,pivot,front)
    box(emit,"Center_Mirror_Housing",(0,.090,1.297),(.215,.035,.060),"Trim")
    box(emit,"Center_Mirror_Reflector",(0,.070,1.297),(.188,.009,.045),"Metal",.004)
    tube(emit,"Center_Mirror_Stem",[(0,.145,1.34),(0,.094,1.304)],.010,"Trim")


def mirrors(emit,pivot,side,tag,door):
    anchor=Vector((side*.682,.323,.986))
    hinge=pivot(f"Mirror_{tag}_Pivot",anchor-door.location,parent=door)
    tube(emit,f"Mirror_{tag}_Stalk",[(0,0,-.014),(side*.065,-.028,.058)],.022,"Trim",hinge,8)
    center=Vector((side*.082,-.025,.068))
    turn=.24*side
    def angle_housing(mesh):
        for i,p in enumerate(mesh.points):
            delta=Vector(p)-center
            mesh.points[i]=center+Vector((delta.x*math.cos(turn)-delta.y*math.sin(turn),
                                         delta.x*math.sin(turn)+delta.y*math.cos(turn),delta.z))
    shell=Mesh()
    shell.y_box(center.x,center.y,center.z,.200,.156,.116,.046,"Body",.028)
    angle_housing(shell)
    emit(f"Mirror_Housing_{tag}",shell,hinge)
    reflector=Mesh()
    reflector.y_box(center.x,-.105,center.z,.158,.012,.084,.031,"Metal",.004)
    angle_housing(reflector)
    emit(f"Mirror_Insert_{tag}",reflector,hinge)


def wipers(emit,pivot,front):
    up=(front(0,1)-front(0,0)).normalized()
    normal=Vector((1,0,0)).cross(up)
    from mathutils import Matrix, Quaternion
    frame=Matrix((Vector((1,0,0)),up,normal)).transposed().to_quaternion()
    for x,side in ((-.460,"L"),(.055,"R")):
        origin=front(0,.018)+Vector((x,0,0))-normal*.035
        hinge=pivot(f"Wiper_{side}_Pivot",origin)
        hinge.rotation_mode="QUATERNION"
        hinge.rotation_quaternion=frame@Quaternion((0,0,1),.09)
        tube(emit,f"Wiper_Arm_{side}",[(0,0,.010),(.08,0,-.008),(.245,0,-.011)],.006,"Trim",hinge,5)
        box(emit,f"Wiper_Blade_{side}",(.248,0,-.008),(.224,.012,.009),"Trim",.002,hinge)


def bumpers_and_lights(emit,pivot):
    front_path=[(-.760,1.679),(-.749,1.761),(-.713,1.847),(-.643,1.900),(-.550,1.960),
                (-.476,1.988),(-.388,2),(.388,2),(.476,1.988),(.550,1.960),
                (.643,1.900),(.713,1.847),(.749,1.761),(.760,1.679)]
    def bumper_rail(shape,path,bottom,top):
        outline=[*path,*[(x,y-.092) for x,y in reversed(path)]]
        mid=(path[0][0]+path[-1][0])*.5
        shape.rings([[(mid+(x-mid)*scale,y+shift,z) for x,y in outline]
                     for z,scale,shift in ((bottom,.966,-.012),(bottom+.012,1,0),
                                           (top-.010,1,0),(top,.974,-.010))],"Trim")

    front=Mesh()
    bumper_rail(front,front_path,.241,.303)
    bumper_rail(front,front_path,.427,.469)
    bumper_rail(front,front_path[:6],.290,.440)
    bumper_rail(front,front_path[-6:],.290,.440)
    emit("Front_Bumper",front)
    for side,tag in SIDES:
        # Painted returns close the bumper-to-fender corners in plan.
        rows=[]
        for x,leading,trailing in ((.430,1.960,1.851),(.520,1.950,1.766),(.605,1.910,1.694),
                                   (.668,1.870,1.641),(.723,1.791,1.618),(.752,1.704,1.638)):
            rows.append(((side*x,leading,.453),(side*x,(leading+trailing)*.5,.468),
                         (side*(x-.007),trailing,.489)))
        emit(f"Front_Bumper_Return_{tag}",patch(rows,"Body",(0,0,-.018),smooth=True))

    outline=[(-.761,1.779),(-.758,1.861),(-.707,1.928),(-.559,1.986),(-.430,2),
             (-.242,2),(-.148,2),(.148,2),(.242,2),(.430,2),
             (.559,1.986),(.707,1.928),(.758,1.861),(.761,1.779)]
    def rear_height(x,z):
        notch = max(0,min(1,(.242-abs(x))/.094))
        return z + notch*max(0,.348-z)
    rear=Mesh()
    levels=((.92,.241,-.014),(1,.262,-.004),(1,.369,0),(.985,.397,-.014))
    rear.rings([[(x*s,-(y+o),rear_height(x,z)) for x,y in outline] for s,z,o in levels],"Trim")
    emit("Rear_Bumper",rear)
    for side,tag in SIDES:
        local=Mesh()
        local.y_box(side*.600,1.933,.358,.112,.027,.051,.011,"Lens",.005)
        emit(f"Front_Bumper_Marker_{tag}",local)
        local=Mesh()
        local.y_box(side*.601,-1.944,.321,.119,.024,.045,.009,"Lens",.004)
        emit(f"Rear_Bumper_Marker_{tag}",local)
    box(emit,"Front_Air_Intake",(0,1.882,.366),(.900,.041,.122),"Grille",.010)
    for z in (.341,.366,.391):
        box(emit,f"Front_Grille_Slat_{round(z*1000)}",(0,1.910,z),(.866,.028,.011),"Trim",.003)
    for x,tag in ((-.478,"L"),(.478,"R")):
        box(emit,f"Rally_Bar_Bracket_{tag}",(x,1.938,.401),(.082,.104,.217),"Trim",.018)
    bar=Mesh()
    bar.y_box(0,1.923,.593,.878,.104,.286,.124,"Trim",.024)
    emit("Triple_Rally_Lamp_Bar",bar)
    for i,x in enumerate((-.278,0,.278),1):
        y=1.960-.008*bool(x)
        mesh=Mesh()
        radial("Y",(x,y,.593),[(-.036,.128),(.012,.132),(.026,.128),(.029,.121),(.018,.113)],
               20,"Trim",mesh,close=True,smooth=True)
        emit(f"Rally_Lamp_Housing_{i}",mesh)
        lens=Mesh()
        radial("Y",(x,y,.593),[(.023,.116),(.032,.113),(.039,.104)],20,"Lens",lens,smooth=True)
        emit(f"Rally_Lamp_Lens_{i}",lens)
    box(emit,"Rear_Plate_Recess",(0,-1.956,.552),(.364,.026,.125),"Trim",.012)
    box(emit,"Rear_Plate_Panel",(0,-1.972,.552),(.292,.009,.089),"Body",.008)
    for side,tag in SIDES:
        housing=Mesh()
        points=[(side*.202,-1.971,.465),(side*.649,-1.961,.467),(side*.684,-1.931,.532),
                (side*.650,-1.943,.613),(side*.219,-1.971,.620)]
        housing.prism(points,(0,.024,0),"Trim")
        emit(f"Tail_Light_Housing_{tag}",housing)
        lens=Mesh()
        inside=[(x*.915+side*.037,y-.006,.549+(z-.549)*.812) for x,y,z in points]
        lens.prism(inside,(0,.010,0),"Lens")
        emit(f"Tail_Brake_Lens_{tag}",lens)
        box(emit,f"Reverse_Lens_{tag}",(side*.265,-1.978,.547),(.071,.011,.054),"Metal",.004)
    spoiler_root=pivot("Spoiler_Pivot",(0,-1.645,.983))
    stalk=Mesh()
    for side in (-1,1):
        stalk.prism([(side*.416,-.094,-.060),(side*.416,.052,-.031),
                     (side*.416,-.083,.093),(side*.416,-.215,.102)],(side*.045,0,0),"Body")
    emit("Spoiler_Stanchions",stalk,spoiler_root)
    foil=patch([[(x,y,z+abs(x)*.019) for x in (-.666,-.604,-.355,0,.355,.604,.666)]
                for y,z in ((.045,.085),(-.049,.102),(-.195,.128),(-.301,.141),(-.337,.133))],
               "Body",(0,0,-.038),closed=True)
    emit("Spoiler_Foil",foil,spoiler_root)


def interior(emit):
    # The separate tub includes a floor, raised tunnel, sidewalls and rear shelf.
    tub=Mesh()
    for side in (-1,1):
        tub.box((side*.372,-.054,.339),(.498,1.972,.028),"Interior",.009)
    tub.box((0,-.023,.423),(.189,1.460,.199),"Interior",.022)
    tub.box((0,-.871,.672),(1.186,.373,.129),"Interior",.028)
    for side in (-1,1):
        tub.box((side*.561,-.043,.420),(.119,1.822,.231),"Interior",.026)
    emit("Interior_Tub",tub)
    dash=Mesh()
    dash.y_box(0,.436,.828,1.231,.305,.221,.070,"Interior",.024)
    dash.y_box(-.289,.320,.900,.395,.139,.149,.052,"Trim",.014)
    dash.y_box(0,.311,.689,.241,.160,.281,.022,"Trim",.016)
    emit("Dashboard_and_Console",dash)
    for i,(x,r) in enumerate(((-.404,.040),(-.296,.047),(-.187,.041))):
        meter=Mesh()
        radial("Y",(x,.248,.897),[(.004,r),(-.008,r),(-.014,r*.81)],12,"Metal",meter,smooth=True)
        emit(f"Gauge_{i+1}",meter)
    for i,x in enumerate((-.430,-.340,-.254)):
        box(emit,f"Pedal_{i+1}",(x,.461,.409),(.060,.036,.104),"Metal",.007)
    seat=Mesh()
    seat.box((-.285,-.254,.450),(.377,.486,.145),"Seat",.041)
    seat.y_box(-.285,-.450,.731,.393,.165,.548,.053,"Seat",.038)
    seat.y_box(-.284,-.438,.999,.243,.156,.231,.052,"Seat",.027)
    for side in (-1,1):
        seat.pipe([(-.284+side*.144,-.150,.502),(-.284+side*.152,-.371,.539),
                   (-.284+side*.139,-.401,.763),(-.284+side*.085,-.386,1.011)],.028,"Seat",6)
    emit("Seat_Driver",seat)
    yoke=Mesh()
    center=Vector((-.291,.172,.825))
    yoke.pipe([center+Vector((.134*math.cos(a),.033*math.sin(a),.129*math.sin(a))) for a in angles(32)],.011,"Trim",7,True,True)
    for a in (math.pi*.15,math.pi*.85,math.pi*1.5):
        yoke.pipe([center,center+Vector((.123*math.cos(a),.030*math.sin(a),.116*math.sin(a)))],.011,"Metal",6)
    yoke.y_box(center.x,center.y,center.z,.084,.034,.084,.024,"Trim")
    emit("Steering_Wheel",yoke)
    tube(emit,"Shifter_Stem",[(0,-.052,.521),(0,-.092,.679)],.009,"Metal")
    box(emit,"Shifter_Knob",(0,-.098,.690),(.040,.035,.031),"Trim",.007)
    tube(emit,"Handbrake",[(.129,-.189,.533),(.13,-.031,.595)],.013,"Trim")


def underbody_structure(emit):
    for side,tag in SIDES:
        # The cabin floor stays closed. Pressed pans hang below it with open bays around them.
        pan_rows=[]
        for y,wide,drop in ((-.992,.83,.02),(-.841,1,.034),(-.370,1,.031),(.286,1,.028),(.702,1,.041),(.911,.82,.012)):
            pan_rows.append([(side*(.33+(x-.33)*wide),y,.338-drop*form)
                             for x,form in ((.154,0),(.196,.68),(.246,1),(.453,1),(.531,.65),(.579,0))])
        emit(f"Floor_Pan_{tag}",patch(pan_rows,"Underbody",(0,0,.012),closed=True))
        stamp=Mesh()
        for x in (.269,.342,.414):
            stamp.box((side*x,-.123,.303),(.033,1.392,.025),"Underbody",.009)
        for y in (-.666,.511):
            stamp.box((side*.337,y,.301),(.315,.062,.037),"Underbody",.011)
        emit(f"Floor_Pan_Ribs_{tag}",stamp)
        box(emit,f"Sill_Box_{tag}",(side*.607,-.055,.307),(.101,1.65,.104),"Underbody",.016)
        box(emit,f"Seat_Crossbrace_{tag}",(side*.306,-.42,.301),(.486,.093,.070),"Underbody",.013)
        tube(emit,f"Rear_Subframe_Rail_{tag}",[(side*.525,-.716,.347),(side*.479,-1.136,.381),
            (side*.444,-1.456,.355),(side*.433,-1.728,.337)],.030,"Underbody",segments=8)
        tube(emit,f"Front_Chassis_Rail_{tag}",[(side*.481,.698,.354),(side*.382,1.114,.385),
            (side*.337,1.448,.348),(side*.349,1.724,.393)],.035,"Underbody",segments=8)
        tube(emit,f"Brake_Hardline_{tag}",[(side*.515,.929,.351),(side*.541,.650,.323),
            (side*.533,-.571,.322),(side*.480,-.785,.355),(side*.450,-1.02,.414)],.010,"Brake")
        baffle_rows=[]
        for y in (1.345,1.492,1.668,1.752):
            limit=min(.618,abs(side_point(shoulder_station(y),.550,side).x)-.051)
            baffle_rows.append([(side*(.35+(limit-.35)*t),y,z)
                                for t,z in ((0,.523),(.38,.543),(.72,.557),(1,.570))])
        baffle=patch(baffle_rows,"Underbody",(0,0,.016),closed=True)
        emit(f"Front_Lamp_Backplate_{tag}",baffle)
        for axle,y in AXLES:
            rows=[]
            for angle in step(-.25,math.pi+.25,40):
                sin,cos=math.sin(angle),math.cos(angle)
                lip_y,lip_z=y+.388*cos,TIRES[0]+.388*sin
                taper=.30+.70*max(0,sin)**.70
                shell_x=abs(side_point(lip_y,lip_z,side).x)
                outer_x=min(.875,shell_x+.030*taper)-.012
                rows.append([(side*(.476+(outer_x-.476)*t),y+radius*cos,TIRES[0]+radius*sin)
                             for t,radius in ((0,.460),(.22,.453),(.48,.441),(.77,.425),(.95,.411),(1,.402))])
            emit(f"Inner_Wheel_Tub_{axle}_{tag}",patch(rows,"Trim",(-side*.008,0,.008),
                                                        closed=True,smooth=True))
            back=[]
            for angle in step(-.13,math.pi+.13,24):
                sin,cos=math.sin(angle),math.cos(angle)
                back.append([(side*.448,y+radius*cos,TIRES[0]+radius*sin) for radius in (.254,.440,.463)])
            emit(f"Wheelhouse_Splash_Shield_{axle}_{tag}",patch(back,"Trim",
                 (-side*.018,0,0),closed=True,smooth=True))

    tunnel=patch([[(x,y,z) for x,z in ((-.184,.322),(-.123,.370),(-.069,.403),(.069,.403),(.123,.370),(.184,.322))]
                  for y in (-.870,-.625,.238,.794)],"Underbody",(0,0,.010),closed=True)
    emit("Center_Tunnel",tunnel)
    for side,tag in SIDES:
        tube(emit,f"Tunnel_Line_{tag}",[(side*.069,.759,.359),(side*.065,.634,.343),
             (side*.065,-.623,.343),(side*.109,-.768,.351)],.010,"Metal")
    box(emit,"Front_Subframe_Crossmember",(0,1.112,.379),(.834,.141,.112),"Underbody",.025)
    box(emit,"Rear_Subframe_Crossmember",(0,-.836,.389),(.890,.103,.104),"Underbody",.021)
    box(emit,"Front_Luggage_Bulkhead",(0,.895,.534),(1.106,.056,.299),"Underbody",.020)
    box(emit,"Rear_Engine_Bulkhead",(0,-1.013,.595),(1.087,.045,.252),"Underbody",.018)
    box(emit,"Fuel_Cell_Forward",(0,1.418,.436),(.509,.363,.167),"Underbody",.031)

    nose_guard=patch([[(x,y,z) for x in (-.267,-.236,0,.236,.267)]
                      for y,z in ((1.385,.286),(1.455,.227),(1.638,.217),(1.767,.277))],
                     "Skid",(0,0,-.007),closed=True)
    emit("Front_Skid",nose_guard)
    for side,tag in SIDES:
        tube(emit,f"Rear_Sump_Guard_{tag}",[(side*.16,-1.334,.290),(side*.18,-1.466,.230),
                 (side*.18,-1.685,.229),(side*.16,-1.775,.292)],.015,"Skid",segments=8)

    case=Mesh()
    case.y_box(0,-.978,.397,.233,.264,.199,.056,"Axle",.021)
    case.y_box(0,-1.205,.376,.372,.272,.209,.054,"Axle",.024)
    for x in (-.116,-.061,.061,.116):
        case.box((x,-1.195,.275),(.018,.178,.035),"Axle",.006)
    radial("X",(0,-1.14,.355),[(-.198,.063),(-.166,.081),(.166,.081),(.198,.063)],12,"Axle",case,
           smooth=True)
    emit("Rear_Transaxle_and_Differential",case)
    engine=Mesh()
    engine.y_box(0,-1.545,.381,.326,.371,.238,.071,"Axle",.025)
    engine.box((0,-1.555,.266),(.271,.267,.077),"Underbody",.012)
    for x in (-.090,-.047,0,.047,.090):
        engine.box((x,-1.556,.227),(.015,.217,.014),"Underbody",.004)
    emit("Rear_Engine_Crankcase",engine)
    for side,tag in SIDES:
        bank=Mesh()
        bank.box((side*.280,-1.527,.403),(.307,.275,.153),"Axle",.021)
        for y in (-1.635,-1.595,-1.555,-1.515,-1.475,-1.435):
            bank.box((side*.314,y,.365),(.241,.016,.103),"Axle",.005)
        emit(f"Rear_Engine_Cylinder_Bank_{tag}",bank)
        header=Mesh()
        for index,y in enumerate((-1.435,-1.525,-1.615)):
            header.pipe([(side*.368,y,.346),(side*(.394+index*.026),y,.281),
                         (side*.411,-1.667,.267),(side*.336,-1.756,.285)],
                        .020,"Exhaust",8,smooth=True)
        emit(f"Exhaust_Header_{tag}",header)
        tube(emit,f"Exhaust_Tailpipe_{tag}",[(side*.156,-1.793,.299),
             (side*.088,-1.871,.300),(side*.075,-1.930,.280)],.027,"Exhaust",segments=10)
        tip=Mesh()
        radial("Y",(side*.075,-1.908,.28),[(-.080,.053),(-.056,.059),(.046,.056),(.077,.039),
                    (-.054,.043),(-.076,.046)],14,"Exhaust",tip,close=True,smooth=True)
        emit(f"Exhaust_Tip_{tag}",tip)
    box(emit,"Exhaust_Transverse_Muffler",(0,-1.780,.306),(.696,.139,.113),"Exhaust",.027)
    tube(emit,"Front_Steering_Rack",[(-.385,.935,.386),(-.305,.935,.386),(.305,.935,.386),(.385,.935,.386)],
         .035,"Linkage",segments=10)


def stretch_link(obj,a,b,target):
    vector=b-a
    obj.location=a
    obj.rotation_mode="QUATERNION"
    obj.rotation_quaternion=vector.to_track_quat("Y","Z")
    constraint=obj.constraints.new("STRETCH_TO")
    constraint.name="Follow suspension attachment"
    constraint.target=target
    constraint.rest_length=vector.length
    constraint.volume="NO_VOLUME"


def wheels_and_running_gear(emit,pivot):
    for axle,y in AXLES:
        axis=pivot(f"Axle_Housing_{axle}",(0,y,TIRES[0]))
        axis["Role"]="Axle reference for Musafir setup"
        front=axle=="Front"
        for side,tag in SIDES:
            suffix=f"{axle}_{tag}"
            center=Vector((side*TRACK,y,TIRES[0]))
            hub=pivot(f"Hub_Carrier_{suffix}",center)
            upright=Mesh()
            upright.y_box(-side*.081,0,-.004,.073,.093,.180,.024,"Linkage",.012)
            radial("X",(0,0,0),[(-side*.126,.047),(-side*.081,.058),(-side*.034,.066),
                       (side*.024,.054)],12,"Axle",upright,smooth=True)
            emit(f"Hub_Upright_{suffix}",upright,hub)
            box(emit,f"Brake_Caliper_{suffix}",(-side*.019,.106,.047),(.077,.098,.087),"Brake",.013,hub)
            tube(emit,f"Brake_Flex_Hose_{suffix}",[(-side*.093,-.074,.124),(-side*.074,.071,.142),
                 (-side*.032,.128,.074)],.009,"Brake",hub)

            def moving_link(role,a,b,shape):
                a,b=Vector(a),Vector(b)
                name=f"{role}_{suffix}"
                pivot(name+"_A",a)
                end=pivot(name+"_B",b-center,parent=hub)
                obj=emit(name,shape(a,b))
                stretch_link(obj,a,b,end)

            def coilover(a,b):
                length=(b-a).length
                shock=Mesh()
                radial("Y",(0,0,0),[(.014,.021),(.042,.027),(.148,.027),(.161,.023),
                           (length-.016,.012),(length,.018)],10,"Suspension",shock,smooth=True)
                for y0 in (.066,length-.048):
                    radial("Y",(0,y0,0),[(-.006,.042),(.007,.046)],12,"Suspension",shock,smooth=True)
                helix=[(.044*math.cos(theta),.070+i/48*(length-.124),.044*math.sin(theta))
                       for i,theta in enumerate(step(0,math.tau*5,48))]
                shock.pipe(helix,.0064,"Suspension",5,smooth=True)
                return shock

            def control_arm(a,b):
                vec=b-a
                local=vec.to_track_quat("Y","Z").inverted()
                span=vec.length
                arm=Mesh()
                for offset in (-.129,.129) if front else (-.080,.080):
                    inner=local@Vector((0,offset,0))
                    arm.pipe([inner,inner.lerp(Vector((0,span*.61,.014)),.68),
                              (0,span,0)],.024 if front else .030,"Linkage",8)
                    arm.box(inner,(.069,.066,.048),"Linkage",.012)
                arm.box((0,span*.64,.005),(.071,.100,.042),"Linkage",.010)
                return arm

            def shaft(a,b):
                span=(b-a).length
                joint=Mesh()
                profile=[(0,.024),(.032,.036),(.054,.032),(.075,.020),(span-.069,.020),
                         (span-.053,.033),(span-.027,.038),(span,.027)]
                radial("Y",(0,0,0),profile,10,"Axle",joint,smooth=True)
                return joint

            def tie_rod(a,b):
                span=(b-a).length
                rod=Mesh()
                radial("Y",(0,0,0),[(0,.026),(.046,.024),(.070,.012),(span-.038,.012),
                           (span-.020,.022),(span,.020)],9,"Linkage",rod,smooth=True)
                return rod

            shock_top=(side*(.516 if front else .506),y+(.029 if front else -.113),.662 if front else .607)
            shock_lower=(side*.630,y+(.012 if front else -.063),.352)
            arm_a=(side*(.323 if front else .402),y-(.077 if front else -.309),.345)
            arm_b=(side*.618,y+(.018 if front else -.029),.310)
            moving_link("Shock",shock_top,shock_lower,coilover)
            moving_link("Link",arm_a,arm_b,control_arm)
            if front:
                moving_link("Tie_Rod",(side*.365,.935,.386),(side*.636,y-.103,.371),tie_rod)
            else:
                moving_link("Halfshaft",(side*.188,y,.355),(side*.636,y,.355),shaft)

            wheel=pivot(f"Wheel_{suffix}",center)
            location=wheel.constraints.new("COPY_LOCATION")
            location.name="Follow wheel hub"
            location.target=hub
            steering=wheel.constraints.new("COPY_ROTATION")
            steering.name="Follow hub steering and keep wheel spin"
            steering.target=hub
            steering.mix_mode="BEFORE"
            make_wheel(emit,wheel,axle,side,tag)


def make_wheel(emit,wheel,axle,side,tag):
    radius,width=TIRES
    tread=[]
    # Chevron grooves are embedded in the crown rings. Keeping a common segment
    # count preserves a circular section without a separate pile of tread blocks.
    curve=[(-width*.34,.210),(-width*.47,.251),(-width*.50,.285),(-width*.47,.322),
           (-width*.40,radius-.006),(-width*.28,radius),(-width*.24,radius-.008),
           (-width*.20,radius),(-width*.060,radius),(-width*.023,radius-.007),
           (width*.023,radius-.007),(width*.060,radius),(width*.20,radius),
           (width*.24,radius-.008),(width*.28,radius),(width*.40,radius-.006),
           (width*.47,.322),(width*.50,.285),(width*.47,.251),(width*.34,.210)]
    # Tread grooves use the same circular quad strip as the sidewall.
    for x,r in curve:
        phase=(abs(x)/width)*.160 if r>=.322 else 0
        ring=[]
        for i,a in enumerate(angles(72)):
            relief=.0018*math.sin(9*a)**2 if .322<=r<radius-.008 else 0
            ring.append((x,(r-relief)*math.sin(a+phase),(r-relief)*math.cos(a+phase)))
        tread.append(ring)
    tire=Mesh()
    tire.rings(tread,"Rubber",True,False,True)
    emit(f"Tire_{axle}_{tag}",tire,wheel)
    rim=Mesh()
    radial("X",(0,0,0),[(side*-.106,.211),(side*-.101,.220),(side*.082,.220),
                         (side*.105,.214),(side*.104,.197),(side*-.101,.191),(side*-.106,.200)],
           40,"Metal",rim,close=True,smooth=True)
    radial("X",(0,0,0),[(side*.043,.050),(side*.081,.052),(side*.096,.042)],10,"Metal",rim,smooth=True)
    for a in angles(5):
        spoke=[(.040,-.020),(.107,-.020),(.201,-.032),(.204,.030),(.107,.019),(.040,.020)]
        rim.rings([[(side*(x+.09*r),r*math.sin(a)+w*math.cos(a),r*math.cos(a)-w*math.sin(a)) for r,w in spoke]
                   for x in (.055,.071)],"Metal")
    emit(f"Rim_5_Spoke_{axle}_{tag}",rim,wheel)
    disk=Mesh()
    radial("X",(0,0,0),[(side*.009,.129),(side*.021,.130)],16,"Brake",disk,smooth=True)
    emit(f"Brake_Disc_{axle}_{tag}",disk,wheel)


def make_studio(scene,group,material):
    plane=Mesh()
    plane.box((0,0,-.046),(30,30,.088),"Studio",.008)
    plane.build("Clay Review Floor",group,None,{"Studio":material})
    scene.world=bpy.data.worlds.new("Flash 26 Studio")
    scene.world.color=(.27,.27,.27)
    for name,pos,power,size,tint in [
        ("Key",(-3.2,4.6,5.8),980,5,(1,.93,.86)),
        ("Fill",(4.7,1.9,3.5),775,4.5,(.82,.90,1)),
        ("Rim",(1,-4.7,5.3),1250,3.7,(1,.91,.81)),
    ]:
        data=bpy.data.lights.new(name,"AREA")
        item=bpy.data.objects.new(name,data)
        group.objects.link(item)
        data.energy,data.shape,data.size,data.color=power,"DISK",size,tint
        item.location=pos
        item.rotation_euler=(Vector((0,0,.55))-item.location).to_track_quat("-Z","Y").to_euler()
    data=bpy.data.cameras.new("Flash 26 Review")
    camera=bpy.data.objects.new("Flash 26 Review",data)
    group.objects.link(camera)
    scene.camera=camera
    camera.location=(-4.0,5.4,2.47)
    camera.rotation_euler=(Vector((0,0,.74))-camera.location).to_track_quat("-Z","Y").to_euler()
    data.type="ORTHO"
    data.ortho_scale=5.0
    scene.render.engine="CYCLES"
    scene.cycles.device="CPU"
    scene.cycles.samples=20
    scene.cycles.use_denoising=True
    scene.render.resolution_x,scene.render.resolution_y=1300,845
    scene.render.resolution_percentage=100


def add_references(scene):
    guide = collection("MODEL_REFERENCE_Sheets",scene.collection)
    guide.hide_render = True
    guide.hide_viewport = True
    for index,name in enumerate(("Flash 26 Orthographic and Detail Reference.png",
                                 "Flash 26 Construction Reference.png")):
        path = ROOT / "References/Images/Models" / name
        image = bpy.data.images.load(str(path))
        image.filepath = "//" + Path(os.path.relpath(path,SOURCE.parent)).as_posix()
        reference = bpy.data.objects.new(path.stem,None)
        guide.objects.link(reference)
        reference.empty_display_type = "IMAGE"
        reference.data = image
        reference.empty_display_size = 5.1
        reference.location = (0,-3.15-index*1.8,2.7)
        reference.rotation_euler.x = math.pi/2
        reference.hide_select = True


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name="Flash 26 • Modeling Rebuild"
    scene.unit_settings.system="METRIC"
    scene.unit_settings.scale_length=1
    source=collection("SOURCE_ASSETS",scene.collection)
    group=collection(ASSET,source)
    collection("EXPORT_ASSETS",scene.collection)
    collection("LOD_VARIANTS",scene.collection)
    collection("COLLIDER_PROXIES",scene.collection)
    review=collection("MODEL_REVIEW_Studio",scene.collection)
    root=empty(ASSET,group)
    root["Nominal length / width / height (m)"]=[4,1.75,1.48]
    root["Wheelbase (m)"]=AXLES[0][1]-AXLES[1][1]
    root["Tire diameter / section width (m)"]=[2*TIRES[0],TIRES[1]]
    root["Drivetrain"]="Rear-engine RWD with rear transaxle and independent suspension"
    root["This file"]="Modeling pass, clay preview, no texture maps"
    visual=empty("Visual",group,root)
    materials={}
    for slot,tone in CLAY.items():
        material=bpy.data.materials.new("M_Flash26_Clay_"+slot)
        material.diffuse_color=(tone*.99,tone,tone*1.014,1)
        material.use_nodes=True
        shader=material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value=material.diffuse_color
        shader.inputs["Roughness"].default_value=.34 if slot=="Glass" else (.49 if slot in ("Body","Metal","Lens") else .7)
        materials[slot]=material

    def author(name):
        part=collection(name,group)
        def emit(label,mesh,parent=None):
            return mesh.build(label,part,parent or visual,materials)
        def pivot(label,location,parent=None,adopt=None):
            anchor=empty(label,part,parent or visual,location,.055)
            if adopt:
                bpy.context.view_layer.update()
                world=adopt.matrix_world.copy()
                adopt.parent=anchor
                bpy.context.view_layer.update()
                adopt.matrix_world=world
            return anchor
        return emit,pivot

    emit,pivot=author("01_Shell_and_Modular_Panels")
    doors,body_stations=body(emit,pivot)
    emit,pivot=author("02_Greenhouse_Glass_and_Mirrors")
    cabin(emit,pivot,doors,body_stations)
    emit,pivot=author("03_Bumpers_Spoiler_and_Lamps")
    bumpers_and_lights(emit,pivot)
    emit,pivot=author("04_Interior")
    interior(emit)
    emit,pivot=author("05_Wheels_and_Running_Gear")
    wheels_and_running_gear(emit,pivot)
    emit,pivot=author("06_Underbody_and_Powertrain")
    underbody_structure(emit)
    make_studio(scene,review,materials["Studio"])
    add_references(scene)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=="VIEW_3D":
                area.spaces.active.region_3d.view_distance=5.6
                area.spaces.active.region_3d.view_location=(0,0,.68)
                area.spaces.active.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
                area.spaces.active.shading.color_type="MATERIAL"
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active=root
    destination=Path(os.environ.get("FLASH26_MODEL_OUTPUT",str(SOURCE)))
    destination.parent.mkdir(parents=True,exist_ok=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(destination),relative_remap=False)


if __name__=="__main__":
    main()
