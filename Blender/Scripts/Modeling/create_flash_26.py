"""Build the reference-sheet coupe as an editable, metre-scale Flash 26.

Run with Blender in background mode using --python-exit-code 1.
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

SCRIPT = Path(__file__).resolve()
sys.path.insert(0, str(SCRIPT.parent))
from create_flash_72 import Mesh, angles, collection, empty, insert_frame, radial, toward
sys.path.insert(0, str(SCRIPT.parents[1] / "Core"))
from project_config import ROOT, linear_color

ASSET = "Flash26_RallyCoupe"
SOURCE = ROOT / "Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe.blend"
REFERENCE = "References/Images/Models/PULSE 27 and FLASH 42 Rally Reference Sheet.png"
WHEELS = (("Front", 1.09), ("Rear", -1.135))
SIDES = ((-1, "L"), (1, "R"))
TRACK_HALF = .724
RADIUS = .355
TIRE_WIDTH = .232
PALETTE = {
    "Body": ("#eadcca", .39, .08), "Bonnet_Stripe": ("#245285", .42, .04),
    "Pinstripe": ("#f67c16", .42, .03), "Side_Stripe": ("#214b77", .42, .04),
    "Rocker_Paint": ("#f27922", .48, .03), "Roof_Stripe": ("#294d7b", .43, .04),
    "Rear_Panel": ("#e96423", .43, .02), "Nose_Paint": ("#e97124", .43, .02),
    "Roundel": ("#f4e7d6", .46, 0), "Roundel_Edge": ("#e86625", .45, 0),
    "Numbers": ("#212638", .48, 0), "Team_Mark": ("#dc6829", .48, 0),
    "Spoiler": ("#e6d5bd", .48, .07), "Mirror_Housing": ("#f47a1b", .48, .05),
    "Flare": ("#30333e", .55, .04), "Front_Bumper": ("#36333a", .55, .08),
    "Rear_Bumper": ("#35323b", .55, .08), "Grille": ("#20232b", .65, .04),
    "Trim": ("#333644", .61, .04), "Seal": ("#272b34", .66, .03),
    "Handle": ("#55535a", .42, .35), "Metal": ("#727079", .45, .42),
    "Glass": ("#434d61", .15, 0), "Mirror": ("#747c8b", .20, .75),
    "Interior": ("#2c303b", .66, .01), "Seat": ("#343745", .77, 0),
    "Seat_Insert": ("#5c5051", .73, 0), "Gauge": ("#b7b0a0", .50, .05),
    "Underbody": ("#32343c", .70, .15), "Skid": ("#827872", .48, .45),
    "Axle": ("#444651", .58, .23), "Suspension": ("#d05b32", .44, .20),
    "Linkage": ("#585964", .55, .21), "Exhaust": ("#9c9292", .37, .52),
    "Tow": ("#b54b35", .46, .18), "Tire": ("#23242a", .78, 0),
    "Tread": ("#292a30", .81, 0), "Rim_Lip": ("#c5b5a3", .37, .42),
    "Rim_Spokes": ("#ada196", .44, .37), "Rim_Bolts": ("#cbc3ba", .39, .50),
    "Rim_Center": ("#4e4b55", .44, .35), "Brake": ("#6e6268", .53, .24),
    "Ink_Ivory": ("#eadecb", .73, 0), "Ink_Orange": ("#ed843f", .73, 0),
    "Headlamp": ("#ffe5aa", .29, 0), "Rally_Lamp": ("#ffe19a", .27, 0),
    "Marker_Lamp": ("#e98d26", .36, 0), "Tail_Lamp": ("#ed3825", .30, 0),
    "Reverse_Lamp": ("#d7d0ba", .34, 0),
}
EMISSION = {"Headlamp": 1.15, "Rally_Lamp": 1.5, "Marker_Lamp": .22, "Tail_Lamp": .45}


def material(slot, spec):
    hex_value, roughness, metallic = spec
    rgba = (*linear_color(hex_value), .42 if slot == "Glass" else 1)
    result = bpy.data.materials.new("M_Flash26_" + slot)
    result.diffuse_color = rgba
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    if slot == "Glass":
        shader.inputs["Alpha"].default_value = rgba[3]
        shader.inputs["IOR"].default_value = 1.45
        shader.inputs["Transmission Weight"].default_value = .18
    if slot in EMISSION:
        shader.inputs["Emission Color"].default_value = rgba
        shader.inputs["Emission Strength"].default_value = EMISSION[slot]
    return result


# Longitudinal stations, half-width at the side skin, belt height, and hood/deck crown.
# The spacing follows the left and right side views. Sections run from tail to nose.
STATIONS = [
    (-1.955,.585,.697,.718), (-1.902,.690,.765,.778), (-1.78,.774,.833,.845),
    (-1.60,.816,.900,.911), (-1.48,.838,.937,.946), (-1.39,.850,.956,.967),
    (-1.28,.861,.964,.976), (-1.135,.867,.964,.982), (-.98,.864,.962,.980),
    (-.86,.851,.959,.975), (-.75,.832,.958,.971), (-.65,.810,.958,.971),
    (-.50,.789,.962,.973), (-.29,.777,.967,.976), (-.05,.774,.970,.982),
    (.19,.776,.973,.984), (.43,.777,.974,.987), (.61,.781,.975,.987),
    (.72,.789,.975,.986), (.81,.808,.969,.985), (.92,.834,.955,.979),
    (1.09,.850,.932,.966), (1.25,.840,.916,.947), (1.42,.818,.887,.920),
    (1.54,.793,.861,.897), (1.64,.777,.829,.863), (1.76,.737,.783,.822),
    (1.87,.671,.729,.770), (1.92,.578,.671,.722),
]


def section(y):
    for first, second in zip(STATIONS, STATIONS[1:]):
        if first[0] <= y <= second[0]:
            blend = (y - first[0]) / (second[0] - first[0])
            return [a + (b-a)*blend for a, b in zip(first[1:], second[1:])]
    return (STATIONS[0] if y < STATIONS[0][0] else STATIONS[-1])[1:]


def arch_bottom(y):
    height = .262 + max(0, abs(y)-1.44)*.10
    for _, axle in WHEELS:
        offset = abs(y-axle)
        if offset < .415:
            rise = math.sqrt(max(0, .408**2 - offset**2))
            height = max(height, RADIUS + rise)
    return height


def side_x(y, z):
    width, top, _ = section(y)
    down = max(0,min(1,(top-z)/.66))
    # Roll off the shoulder and tuck the lower sill while keeping the wheel arches wide.
    return width - .021*(1-down)**4 - .078*down**2


def door_disc(y, z, radius, slot, side, clearance):
    mesh = Mesh()
    def point(u,v):
        return (side*(side_x(u,v)+clearance),u,v)
    rings = [[point(y + radius*f*math.cos(a),z + radius*f*math.sin(a)) for a in angles(32)]
             for f in (.25,.50,.75,1)]
    mesh.rings(rings,slot,cap=False)
    mesh.add([point(y,z),*rings[0]], [(0,i+1,(i+1)%32+1) for i in range(32)],slot)
    return mesh


def local_strip(rows, slot, thickness=.009):
    mesh = Mesh()
    mesh.solid_grid(rows, (0,0,-thickness), slot)
    return mesh


def outline_box(center, size, slot, bevel=.011):
    mesh = Mesh()
    mesh.box(center, size, slot, bevel)
    return mesh


def flat_badge(name, text, size, project, slot, emit, font):
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = text
    curve.font = font
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    curve.resolution_u = 4
    curve.size = size
    temp = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(temp)
    bpy.context.view_layer.update()
    evaluated = temp.evaluated_get(bpy.context.evaluated_depsgraph_get())
    source = evaluated.to_mesh()
    source.calc_loop_triangles()
    mesh = Mesh()
    mesh.add([project(v.co.x+v.co.y*.12,v.co.y) for v in source.vertices],
             [tuple(t.vertices) for t in source.loop_triangles if t.area > 1e-11],slot)
    evaluated.to_mesh_clear()
    bpy.data.objects.remove(temp, do_unlink=True)
    bpy.data.curves.remove(curve)
    return emit(name, mesh)


def make_body(emit, font):
    ys = sorted(set([station[0] for station in STATIONS] +
                    [round(c+d, 5) for _, c in WHEELS for d in (-.409,-.398,-.371,-.313,-.241,-.125,0,.125,.241,.313,.371,.398,.409)]))
    for side, tag in SIDES:
        def skin(label, stations):
            rows = []
            for y in stations:
                bottom, top = arch_bottom(y), section(y)[1]
                bottom = min(top-.027,bottom)
                levels = [bottom+(top-bottom)*i for i in (0,.21,.42,.65,.84,1)]
                rows.append([(side*side_x(y,z),y,z) for z in levels])
            shell = Mesh()
            shell.solid_grid(rows, (-side*.018,0,-.008), "Body")
            emit(f"{label}_{tag}",shell)

        front, rear = .619, -.622
        skin("Door", [rear+.008]+[y for y in ys if rear+.014 < y < front-.014]+[front-.008])
        skin("Front_Fender", [front+.004]+[y for y in ys if y > front+.014])
        skin("Rear_Quarter", [y for y in ys if y < rear-.012]+[rear-.004])
        for door_y in (rear, front):
            seam = Mesh()
            seam.pipe([(side*(side_x(door_y,z)-.001),door_y,z) for z in (.302,.466,.718,.965)],.004,"Seal",4)
            emit(f"Door_Seam_{tag}_{door_y:+.2f}",seam)
        emit(f"Door_Handle_{tag}", outline_box((side*(side_x(-.49,.90)+.009),-.49,.90),(.032,.122,.027),"Handle",.007))
        sill = Mesh()
        sill.solid_grid([[(side*(side_x(y,z)+dx),y,z) for z,dx in ((.255,.002),(.285,.021),(.348,.014),(.378,.005))]
                         for y in (-.72,-.63,-.34,.05,.42,.67,.735)],(-side*.020,0,.006),"Rocker_Paint")
        emit(f"Rocker_{tag}",sill)
        # Tape follows the seam line; preserve a separate front/rear accent in the palette.
        for name, lo, hi, bottom, top, slot in (
            ("Sill_Stripe",-.750,.752,.345,.435,"Rocker_Paint"),
            ("Rear_Sweep",-.899,-.62,.383,.528,"Rear_Panel")):
            contour = [lo]+[y for y in ys if lo+.001<y<hi-.001]+[hi]
            layer = Mesh()
            layer.solid_grid([[(side*(side_x(y,z)+.0034),y,z) for z in (min(top-.014,max(bottom,arch_bottom(y)+.025)),top)]
                              for y in contour if arch_bottom(y) < top-.025],(-side*.001,0,0),slot)
            emit(f"{name}_{tag}",layer)
        # The reference's two blue bands join in a descending hook behind the number.
        accent = Mesh()
        accent.solid_grid([[(side*(side_x(y,z)+.0045),y,z) for z in (.442,.519)]
                           for y in (-.377,-.26,-.08,.15,.39,.575,.641)],(-side*.001,0,0),"Side_Stripe")
        emit(f"Accent_Line_{tag}",accent)
        sweep = Mesh()
        sweep_rows = [(-.718,.724,.745),(-.668,.643,.745),(-.590,.554,.745),
                      (-.516,.480,.745),(-.447,.452,.745),(-.377,.442,.745),
                      (-.301,.452,.745),(-.226,.625,.745),(-.10,.625,.745),(0,.625,.745),
                      (.19,.625,.745),(.43,.625,.745),(.61,.633,.745),(.749,.658,.745)]
        sweep.solid_grid([[(side*(side_x(y,z)+.0048),y,z) for z in (bottom,(top+bottom)*.5,top)]
                          for y,bottom,top in sweep_rows],(-side*.001,0,0),"Side_Stripe")
        emit(f"Belt_Stripe_{tag}",sweep)

        roundel_y, roundel_z = -.223,.676
        for name, radius, depth, slot in (("Roundel_Edge",.210,.0056,"Roundel_Edge"),("Roundel",.172,.0087,"Roundel")):
            emit(f"{name}_{tag}",door_disc(roundel_y,roundel_z,radius,slot,side,depth))
        flat_badge(f"Race_Number_{tag}","26",.277,
                   lambda u,v:(side*(side_x(roundel_y+u*side,roundel_z+v)+.013),roundel_y+u*side,roundel_z+v),
                   "Numbers",emit,font)
        flat_badge(f"Flash_Door_Mark_{tag}","FLASH",.143,
                   lambda u,v:(side*(side_x(.276+u*side,.563+v)+.008),.276+u*side,.563+v),
                   "Team_Mark",emit,font)

        for location, center in WHEELS:
            for label,slot,profile in (
                ("Fender_Envelope","Body",((.460,.454,-.027),(.432,.431,.017),(.404,.408,.026))),
                ("Wheel_Arch","Flare",((.405,.409,.023),(.393,.396,.031),(.380,.386,.015))),
            ):
                skin = Mesh()
                rings = []
                for angle in [math.radians(-12 + i*12) for i in range(18)]:
                    ca, sa = math.cos(angle),math.sin(angle)
                    row = []
                    for gy, gz, dx in profile:
                        y,z = center+gy*ca,RADIUS+gz*sa
                        x = min(.875,side_x(y,z)+.023+dx)
                        row.append((x*side,y,z))
                    rings.append(row)
                skin.solid_grid(rings,(-side*.015,0,0),slot)
                emit(f"{label}_{location}_{tag}",skin)

    def crown(y,x):
        width, edge, top = section(y)
        return top - (top-edge)*(abs(x)/(width-.022))**2

    for name, rows in (("Bonnet", [y for y in ys if y>=.61]),
                       ("Rear_Deck", [y for y in ys if y<=-1.10])):
        all_rows = []
        for y in rows:
            w = section(y)[0]-.022
            all_rows.append([(x,y,crown(y,x)) for x in (-w,-.83*w,-.37,-.205,0,.205,.37,.83*w,w)])
        emit(name,local_strip(all_rows,"Body",.014))
        for slot,width,start,depth in ((f"{name}_Stripe",.207,0,.0019),("Pinstripe",.026,0,.0031)):
            ink = "Bonnet_Stripe" if slot=="Bonnet_Stripe" else "Rear_Panel" if slot=="Rear_Deck_Stripe" else "Pinstripe"
            emit(f"{name}_{slot}",local_strip([[(x,y,crown(y,x)+depth) for x in (-width,-width*.66,0,width*.66,width)] for y in rows],
                                            ink,.0006))

    nose = Mesh()
    nose.y_box(0,1.856,.552,1.34,.123,.356,.118,"Body",.031)
    emit("Front_Valance",nose)
    back = Mesh()
    back.y_box(0,-1.879,.568,1.37,.143,.337,.092,"Body",.028)
    emit("Rear_Valance",back)
    for where,y,slot in (("Front",1.918,"Front_Bumper"),("Rear",-1.914,"Rear_Bumper")):
        bumper = Mesh()
        sign = 1 if y > 0 else -1
        plan = [(-.795,-.14),(-.784,-.062),(-.727,.010),(-.578,.070),
                (.578,.070),(.727,.010),(.784,-.062),(.795,-.14)]
        bumper.rings([[(x*s,y+sign*d,z) for x,d in plan] for z,s in ((.270,.936),(.292,1),(.405,1),(.430,.963))],slot)
        bumper.rings([[(x*.961,y+sign*(d+.003),z) for x,d in plan] for z in (.417,.441)],"Trim")
        emit(f"{where}_Bumper", bumper)
    emit("Front_Lower_Nose_Paint",outline_box((0,1.976,.310),(1.28,.038,.055),"Nose_Paint",.009))
    emit("Rear_Bumper_Paint",outline_box((0,-1.984,.407),(1.305,.03,.07),"Rear_Panel",.007))
    emit("Front_Grille",outline_box((0,1.952,.430),(.83,.055,.129),"Grille",.025))
    grille = Mesh()
    for i in range(5):
        grille.box((0,1.981,.395+i*.017),(.70,.004,.003),"Handle",.001)
    emit("Front_Grille_Bars",grille)
    for side,tag in SIDES:
        for n in range(2):
            emit(f"Bonnet_Vent_{tag}_{n}",outline_box((side*(.392+n*.063),.840,.966-n*.007),(.038,.147,.017),"Grille",.004))
    spoiler = Mesh()
    for side in (-1,1):
        spoiler.prism([(side*.427,-1.515,.946),(side*.427,-1.77,.850),
                       (side*.427,-1.87,1.046),(side*.427,-1.63,1.064)],(side*.044,0,0),"Spoiler")
    emit("Spoiler_Stanchions",spoiler)
    rows = [[(x,y,z + (abs(x)/.658)**2*.022) for x in (-.658,-.59,-.29,0,.29,.59,.658)] for y,z in
            ((-1.586,1.043),(-1.669,1.059),(-1.846,1.098),(-1.947,1.112),(-1.977,1.102))]
    emit("Rear_Spoiler",local_strip(rows,"Spoiler",.035))


def make_cabin(emit):
    roof_rows = [
        (.164,.472,1.363,1.416),(.101,.502,1.407,1.454),(-.012,.519,1.440,1.475),
        (-.155,.526,1.457,1.48),(-.315,.526,1.449,1.477),(-.462,.516,1.421,1.465),
        (-.601,.506,1.387,1.430),(-.729,.495,1.333,1.388),(-.788,.483,1.308,1.365),
    ]
    def skin(y,w,l,c,x):
        return (x,y,c-(c-l)*(abs(x)/w)**2)
    emit("Cab_Roof",local_strip([[skin(y,w,l,c,x) for x in (-w,-.37,-.21,0,.21,.37,w)]
                                for y,w,l,c in roof_rows],"Body",.02))
    for slot,width,d in (("Roof_Stripe",.204,.002),("Pinstripe",.024,.0032)):
        emit(slot,local_strip([[(x,y,skin(y,w,l,c,x)[2]+d) for x in (-width,-width*.61,0,width*.61,width)]
                               for y,w,l,c in roof_rows],slot,.0008))
    panes = {
        "Windshield": [(-.674,.641,.981),(.674,.641,.981),(.612,.555,1.056),(.471,.173,1.401),
                       (.433,.148,1.422),(-.433,.148,1.422),(-.471,.173,1.401),(-.612,.555,1.056)],
        "Rear": [(-.566,-1.434,.963),(.566,-1.434,.963),(.554,-1.302,1.041),(.468,-.797,1.348),
                 (.424,-.771,1.374),(-.424,-.771,1.374),(-.468,-.797,1.348),(-.554,-1.302,1.041)],
    }
    for name, outline in panes.items():
        sign = 1 if name=="Windshield" else -1
        opening = toward(outline,.903)
        emit(f"Cab_{name}_Frame",insert_frame(outline,opening,(0,-sign*.032,-.018),"Body"))
        inside = toward(opening,.956)
        emit(f"Cab_{name}_Seal",insert_frame(opening,inside,(0,-sign*.015,-.007),"Seal"))
        glass = Mesh()
        glass.prism([(x,y-sign*.007,z-.003) for x,y,z in inside],(0,-sign*.010,-.006),"Glass")
        emit(f"Glass_{name}",glass)
    for side,tag in SIDES:
        def outline(y,z):
            taper = .663 - (z-.969)*.305
            return (side*taper,y,z)
        main = [outline(y,z) for y,z in ((.647,.974),(.177,1.382),(.098,1.431),(-.489,1.445),
                                         (-.546,1.417),(-.568,1.003),(-.526,.966),(.533,.966))]
        quarter = [outline(y,z) for y,z in ((-.520,1.434),(-.629,1.407),(-.784,1.329),(-.981,1.191),
                                            (-1.127,1.073),(-1.139,1.008),(-1.065,.973),(-.609,.968))]
        for name, panel in (("Door",main),("Quarter",quarter)):
            gap = toward(panel,.872 if name=="Door" else .802)
            emit(f"Cab_{name}_Frame_{tag}",insert_frame(panel,gap,(-side*.026,0,-.011),"Body"))
            pane = toward(gap,.956)
            emit(f"Cab_{name}_Seal_{tag}",insert_frame(gap,pane,(-side*.013,0,0),"Seal"))
            glass = Mesh()
            glass.prism([(x-side*.005,y,z) for x,y,z in pane],(-side*.012,0,0),"Glass")
            emit(f"Glass_{name}_{tag}",glass)
        pillar = Mesh()
        pillar.solid_grid([[outline(y,z) for y in (-.606,-.552,-.512)] for z in (.968,1.13,1.28,1.436)],
                          (-side*.018,0,0),"Trim")
        emit(f"B_Pillar_{tag}",pillar)
        # The curved scuttle bridges the narrower greenhouse to the door and quarter tops.
        bridge = Mesh()
        rows = []
        for y, inner in ((-1.436,.564),(-1.27,.592),(-1.10,.617),(-.91,.632),
                         (-.64,.632),(-.40,.640),(-.10,.641),(.18,.641),(.43,.638),(.59,.652),(.641,.646)):
            width, top, _ = section(y)
            rows.append([(side*(width-.022),y,top-.006),
                         (side*(width*.49+inner*.51),y,top+.012),
                         (side*inner,y,top+.017)])
        bridge.solid_grid(rows,(0,0,-.023),"Body")
        emit(f"Cabin_Scuttle_{tag}",bridge)

    cabin = Mesh()
    cabin.box((0,-.037,.284),(1.27,2.194,.087),"Interior",.031)
    cabin.box((0,.464,.946),(1.25,.214,.119),"Interior",.038)
    cabin.box((0,-1.037,.851),(1.14,.401,.074),"Interior",.028)
    cabin.box((0,.079,.463),(.171,.87,.244),"Interior",.024)
    emit("Cockpit_Floor_and_Dash",cabin)
    for side,tag in SIDES:
        seat = Mesh()
        seat.box((side*.299,-.233,.425),(.386,.48,.135),"Seat",.04)
        seat.box((side*.299,-.485,.755),(.378,.167,.63),"Seat",.045)
        seat.box((side*.299,-.392,.782),(.222,.05,.346),"Seat_Insert",.013)
        for dx in (-.145,.145):
            seat.pipe([(side*.299+dx,-.338,.463),(side*.299+dx,-.435,.641),(side*.299+dx,-.43,.925)],.037,"Seat",6)
        emit(f"Bucket_Seat_{tag}",seat)
    wheel = Mesh()
    center = Vector((-.286,.248,.931))
    wheel.pipe([center+Vector((.135*math.cos(a),-.043*math.sin(a),.126*math.sin(a))) for a in angles(20)],.013,"Trim",6,True,True)
    for a in (0,math.pi,math.pi*1.5):
        wheel.pipe([center,center+Vector((.121*math.cos(a),-.038*math.sin(a),.115*math.sin(a)))],.011,"Metal",5)
    wheel.y_box(center.x,center.y,center.z,.103,.038,.085,.02,"Interior")
    emit("Cockpit_Steering_Wheel",wheel)
    gauge = Mesh()
    for x in (-.378,-.286,-.195):
        radial("Y",(x,.381,.981),[(-.009,.029),(-.016,.033),(-.024,.030),(-.027,.025)],12,"Gauge",gauge)
    emit("Cockpit_Gauges",gauge)
    shifter = Mesh()
    shifter.pipe([(0,.004,.569),(0,-.034,.741)],.012,"Metal",6)
    shifter.box((0,-.039,.749),(.053,.041,.043),"Trim",.008)
    emit("Cockpit_Shifter",shifter)
    cage = Mesh()
    cage.pipe([(-.542,-.737,.384),(-.513,-.592,1.241),(-.425,-.523,1.315),
               (.425,-.523,1.315),(.513,-.592,1.241),(.542,-.737,.384)],.026,"Interior",8)
    for side in (-1,1):
        cage.pipe([(side*.505,-.572,1.282),(side*.537,-1.008,.703)],.021,"Interior",6)
    emit("Cabin_Roll_Hoop",cage)


def make_lights(emit):
    for side,tag in SIDES:
        # Y-axis rings with a swept housing axis, like a classic faired-in rally headlamp.
        head = Vector((side*.631,1.723,.750))
        normal = Vector((side*.138,.907,.398)).normalized()
        u = Vector((1,0,0))
        u = (u-u.dot(normal)*normal).normalized()
        v = normal.cross(u)
        def rings(profile):
            return [[head+n*normal+r*(math.cos(a)*u+math.sin(a)*v) for a in angles(24)] for n,r in profile]
        housing = Mesh()
        housing.rings(rings([(-.079,.145),(-.043,.149),(-.011,.143),(.023,.128)]),"Body",smooth=True)
        housing.rings(rings([(.019,.130),(.027,.127),(.034,.113),(.027,.109)]),"Trim",loop=True,cap=False,smooth=True)
        emit(f"Headlamp_Bezel_{tag}",housing)
        lens = Mesh()
        lens.rings(rings([(.027,.112),(.037,.107),(.045,.077),(.046,.011)]),"Headlamp",smooth=True)
        emit(f"Lens_Headlamp_{tag}",lens)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=.125, depth=.270, location=head)
        cutter = bpy.context.object
        cutter.rotation_euler = normal.to_track_quat("Z","Y").to_euler()
        for object_name in ("Bonnet",f"Front_Fender_{tag}"):
            panel = bpy.data.objects[object_name]
            cutter.data.materials.clear()
            cutter.data.materials.append(panel.data.materials[0])
            modifier = panel.modifiers.new("Recessed headlamp seat","BOOLEAN")
            modifier.operation = "DIFFERENCE"
            modifier.solver = "EXACT"
            modifier.object = cutter
            bpy.context.view_layer.objects.active = panel
            panel.select_set(True)
            bpy.ops.object.modifier_apply(modifier=modifier.name)
            for i,material in enumerate(panel.data.materials):
                if material is None:
                    panel.data.materials[i] = panel.data.materials[0]
            panel.select_set(False)
        bpy.data.objects.remove(cutter,do_unlink=True)
        small = Mesh()
        small.y_box(side*.581,1.918,.554,.192,.057,.092,.032,"Trim",.008)
        small.y_box(side*.581,1.951,.556,.155,.025,.065,.024,"Marker_Lamp",.006)
        emit(f"Lens_Front_Indicator_{tag}",small)
        emit(f"Lens_Side_Indicator_{tag}",outline_box((side*.828,.836,.811),(.016,.075,.036),"Marker_Lamp",.006))
        tail = Mesh()
        tail.y_box(side*.523,-1.921,.646,.36,.047,.132,.029,"Trim",.008)
        tail.y_box(side*.523,-1.949,.648,.299,.037,.104,.023,"Tail_Lamp",.006)
        tail.y_box(side*.481,-1.969,.628,.128,.016,.027,.009,"Reverse_Lamp",.004)
        emit(f"Lens_Rear_{tag}",tail)
    mount = Mesh()
    mount.y_box(0,1.916,.542,.842,.095,.233,.079,"Grille",.017)
    emit("Rally_Lamp_Bar",mount)
    for i,x in enumerate((-.273,0,.273),1):
        pod = Mesh()
        radial("Y",(x,1.9,.546),[(-.035,.107),(.020,.124),(.064,.124),(.087,.121)],20,"Grille",pod,smooth=True)
        emit(f"Rally_Lamp_Housing_{i}",pod)
        lens = Mesh()
        radial("Y",(x,1.9,.546),[(.071,.101),(.090,.102),(.099,.088),(.100,.019)],20,"Rally_Lamp",lens,smooth=True)
        emit(f"Lens_Rally_Lamp_{i}",lens)
    emit("Plate_Recess",outline_box((0,-1.968,.644),(.357,.024,.099),"Grille",.011))


def make_mirrors(emit, pivot):
    for side,tag in SIDES:
        mirror = Mesh()
        mirror.box((side*.657,.421,1.010),(.087,.076,.05),"Trim",.009)
        mirror.pipe([(side*.663,.402,1.018),(side*.751,.384,1.055)],.019,"Trim",8)
        mirror.y_box(side*.773,.348,1.064,.192,.135,.086,.026,"Mirror_Housing",.014)
        emit(f"Mirror_Housing_{tag}",mirror)
        # The interior (driver-facing) side aims diagonally back at the eye point.
        center = Vector((side*.773,.276,1.064))
        across = Vector((1, side*.31, 0)).normalized()
        up = Vector((0,0,1))
        mirror_glass(emit,pivot,tag,center,across,up,.154,.059)
    housing = Mesh()
    housing.box((0,.142,1.375),(.066,.074,.034),"Trim",.007)
    housing.pipe([(0,.143,1.376),(0,.123,1.299)],.011,"Trim",6)
    housing.y_box(0,.121,1.298,.237,.042,.069,.012,"Trim",.009)
    emit("Mirror_Housing_Center",housing)
    mirror_glass(emit,pivot,"Center",Vector((0,.094,1.298)),Vector((1,0,0)),Vector((0,0,1)),.208,.053)


def mirror_glass(emit,pivot,tag,center,across,up,width,height):
    across,up = across.normalized(),up.normalized()
    left,right = center-across*width*.5,center+across*width*.5
    bottom,top = up*height*.5,-up*height*.5
    # VehicleMirrors swaps the marker order for its reflected projection.
    corners = (left-bottom,right-bottom,left-top,right-top)
    mesh = Mesh()
    mesh.prism([corners[i] for i in (0,1,3,2)],(0,.006,0),"Mirror")
    emit(f"Mirror_Insert_{tag}",mesh)
    for key,point in zip(("BL","BR","TL"),corners):
        pivot(f"Mirror_{tag}_{key}",point)


def make_wipers(emit,pivot):
    across = Vector((1,0,0))
    up = Vector((0,-.442,.407)).normalized()
    inward = across.cross(up)
    frame = Matrix((across,up,inward)).transposed().to_quaternion()
    edge = Vector((0,.603,1.001))
    for side,x,end in (("L",-.438,84),("R",.101,89)):
        at = edge+across*x-up*.015-inward*.014
        park = frame@Quaternion((0,0,1),math.radians(5))
        sweep = frame@Quaternion((0,0,1),math.radians(end))
        hinge = pivot(f"Windshield_Wiper_Pivot_{side}",at,park)
        pivot(f"Windshield_Wiper_Sweep_{side}",at,sweep)
        base = Mesh()
        base.pipe([at+inward*.020,at-inward*.012],.015,"Trim",8)
        emit(f"Wiper_Base_{side}",base)
        arm = Mesh()
        arm.pipe([(0,0,-.015),(.049,0,-.025),(.246,0,-.018)],.007,"Trim",6)
        arm.box((.242,0,-.013),(.263,.016,.010),"Trim",.003)
        arm.box((.242,0,-.006),(.257,.010,.006),"Seal",.002)
        emit(f"Windshield_Wiper_Arm_{side}",arm,hinge)


def make_underbody(emit):
    floor = Mesh()
    floor.box((0,-.042,.299),(1.22,2.97,.091),"Underbody",.04)
    floor.box((0,-.023,.300),(.37,2.61,.104),"Underbody",.025)
    for side in (-1,1):
        floor.box((side*.50,.02,.301),(.083,2.90,.071),"Underbody",.019)
    emit("Underfloor_and_Chassis",floor)
    emit("Belly_Skid",outline_box((0,.037,.270),(1.02,1.25,.047),"Skid",.013))
    for name,y in (("Front",1.53),("Rear",-1.51)):
        emit(f"{name}_Skid",outline_box((0,y,.278),(.86,.42,.067),"Skid",.015))
    exhaust = Mesh()
    exhaust.pipe([(.276,.83,.246),(.286,.03,.228),(.342,-.72,.237),(.181,-1.39,.26),(0,-1.69,.302)],.029,"Exhaust",8)
    exhaust.box((0,-1.523,.296),(.412,.368,.147),"Exhaust",.038)
    emit("Exhaust_Muffler_and_Pipe",exhaust)
    for side,tag in SIDES:
        tip = Mesh()
        radial("Y",(side*.081,-1.905,.284),[(-.081,.064),(-.055,.068),(.058,.062),(.083,.04),(-.078,.049)],16,
               "Exhaust",tip,close=True,smooth=True)
        emit(f"Exhaust_Tip_{tag}",tip)
    for name,y in (("Front",1.951),("Rear",-1.941)):
        tow = Mesh()
        tow.pipe([(.54+.035*math.cos(a),y,.280+.051*math.sin(a)) for a in angles(10)],.009,"Tow",6,True)
        emit(f"Tow_Eye_{name}",tow)


def wheel_meshes(side):
    tire,tread,rim = Mesh(),Mesh(),Mesh()
    half = TIRE_WIDTH*.5
    profile = [(-.084,.221),(-half,.286),(-.104,.328),(-.081,.345),(0,.350),
               (.081,.345),(.104,.328),(half,.286),(.084,.221)]
    radial("X",(0,0,0),profile,28,"Tire",tire,close=True,smooth=True)
    for row,x in enumerate((-.070,0,.070)):
        for i in range(25):
            t = (i+(row%2)*.45)*math.tau/25
            rings=[]
            for radius,w,length in ((.340,.054,.059),(RADIUS,.043,.049)):
                rings.append([(x+a,radius*math.sin(t+(b+a*.31)/RADIUS),radius*math.cos(t+(b+a*.31)/RADIUS))
                              for a,b in ((-w/2,-length*.49),(w/2,-length*.5),(w/2,length*.47),(-w/2,length*.5))])
            tread.rings(rings,"Tread")
    radial("X",(0,0,0),[(side*.049,.182),(side*.082,.201),(side*.098,.199),(side*.099,.184),(side*.078,.173),
                       (side*.053,.177)],24,"Rim_Lip",rim,close=True,smooth=True)
    radial("X",(0,0,0),[(side*.015,.058),(side*.080,.060),(side*.093,.043),(side*.095,.034)],15,"Rim_Center",rim,smooth=True)
    for a in angles(5):
        spoke = [(.047,-.022),(.106,-.018),(.170,-.025),(.185,-.015),(.178,.022),(.101,.019),(.043,.025)]
        rim.rings([[(side*(x+.10*r),r*math.sin(a)+w*math.cos(a),r*math.cos(a)-w*math.sin(a)) for r,w in spoke]
                   for x in (.058,.079)],"Rim_Spokes")
        radial("X",(0,.035*math.sin(a),.035*math.cos(a)),[(side*.086,.006),(side*.101,.008),(side*.105,.006)],6,"Rim_Bolts",rim)
    radial("X",(0,0,0),[(side*.03,.138),(side*.047,.138)],20,"Brake",rim)
    for index,(x,y,z) in enumerate(rim.points):
        rim.points[index]=(x*1.12,y*1.221,z*1.221)
    return tire,tread,rim


def stamp_wheel(tire, side, axle, tag, emit, pivot, font):
    tire.data.calc_loop_triangles()
    patches = []
    for triangle in tire.data.loop_triangles:
        if triangle.normal.x*side < .08:
            continue
        points = [tire.data.vertices[i].co for i in triangle.vertices]
        projected = [Vector((side*p.y,p.z)) for p in points]
        if (projected[1]-projected[0]).cross(projected[2]-projected[0]) < 0:
            projected.reverse()
        patches.append((projected,points[0],triangle.normal.copy()))

    def clip(subject, boundary):
        for start,end in zip(boundary, boundary[1:]+boundary[:1]):
            if not subject:
                break
            result = []
            border = end-start
            for a,b in zip(subject,subject[1:]+subject[:1]):
                da,db = border.cross(a-start),border.cross(b-start)
                if (da < 0) != (db < 0):
                    result.append(a.lerp(b,da/(da-db)))
                if db >= 0:
                    result.append(b)
            subject = result
        return subject

    def fit_stamp(name, stamp):
        fitted = Mesh()
        for face,slot in zip(stamp.faces,stamp.slots,strict=True):
            shape = [Vector(stamp.points[i][1:]) for i in face]
            for patch,origin,normal in patches:
                cut = clip(shape,patch)
                for i in range(1,len(cut)-1):
                    triangle=(cut[0],cut[i],cut[i+1])
                    area=(triangle[1]-triangle[0]).cross(triangle[2]-triangle[0])
                    if abs(area) < 2e-10:
                        continue
                    points=[]
                    for u,z in triangle:
                        y=side*u
                        x=origin.x-(normal.y*(y-origin.y)+normal.z*(z-origin.z))/normal.x
                        points.append((x+side*.00082,y,z))
                    fitted.add(points,[(0,1,2) if area>0 else (0,2,1)],slot)
        return emit(name,fitted,pivot)

    for upper,text,slot in [(True,"FLASH RALLY TEAM","Ink_Ivory"),(False,"FLASH 26","Ink_Orange")]:
        base, height = (.249,.033) if upper else (.306,.032)
        def project(u,v):
            theta=u/(base+(.02 if upper else -.02))
            radius=base+v if upper else base-v
            return (0,radius*math.sin(theta),radius*math.cos(theta)*(1 if upper else -1))
        flat_badge(f"{axle}_SidewallPrint_{tag}_{slot}",text,height*1.67,project,slot,
                   fit_stamp,font)


def suspension_model(emit,pivot):
    for axle,y in WHEELS:
        housing = pivot(f"Axle_Housing_{axle}",(0,y,RADIUS))
        half = Mesh()
        half.pipe([(-.658,0,0),(.658,0,0)],.024,"Axle",8)
        half.box((0,0,0),(.202,.165,.128),"Axle",.026)
        emit(f"Axle_Case_{axle}",half,housing)
        for side,tag in SIDES:
            hub = pivot(f"Hub_Carrier_{axle}_{tag}",(side*TRACK_HALF,y,RADIUS))
            upright = Mesh()
            upright.box((0,0,0),(.065,.103,.147),"Linkage",.011)
            emit(f"Hub_Upright_{axle}_{tag}",upright,hub)
            mount=Vector((side*.45,y+(.052 if axle=="Front" else -.051),.596))
            lower=Vector((side*.629,y,.348))
            length=(lower-mount).length
            shock = Mesh()
            shock.pipe([(0,0,-length*.5),(0,0,length*.5)],.014,"Metal",8)
            shock.pipe([(0,0,-length*.44),(0,0,length*.05)],.027,"Suspension",10)
            helix=[]
            for j in range(49):
                theta=j*math.tau/8
                helix.append((.040*math.cos(theta),.040*math.sin(theta),length*(-.40+j/48*.73)))
            shock.pipe(helix,.0054,"Suspension",5,smooth=True)
            shock_obj=emit(f"Shock_{axle}_{tag}",shock)
            aim(shock_obj,mount,lower)
            arm = Mesh()
            a=Vector((side*.365,y+(.245 if axle=="Front" else -.245),.274))
            b=Vector((side*.663,y,.317))
            span=(b-a).length
            arm.pipe([(0,0,-span*.5),(.024,0,0),(0,0,span*.5)],.018,"Linkage",7)
            arm_obj=emit(f"Link_{axle}_{tag}",arm)
            aim(arm_obj,a,b)
            # Mark the chasssis and axle attachment positions for the Unity rig builder.
            for role,start,end in (("Shock",mount,lower),("Link",a,b)):
                pivot(f"{role}_{axle}_{tag}_A",start)
                pivot(f"{role}_{axle}_{tag}_B",end)
    drive=Mesh()
    drive.pipe([(0,1.15,.330),(0,.55,.322),(0,-.46,.28),(0,-1.12,.33)],.028,"Axle",8)
    emit("Prop_Shaft_and_Transaxle",drive)


def aim(obj,a,b):
    obj.location=(a+b)*.5
    obj.rotation_mode="QUATERNION"
    obj.rotation_quaternion=(b-a).to_track_quat("Z","Y")


def setup_studio(scene, stage, view):
    plane=Mesh()
    plane.box((0,0,-.055),(32,32,.10),"Stage",.012)
    backdrop=material("Studio",("#49444a",.87,0))
    plane.build("Studio Floor",stage,None,{"Stage":backdrop})
    for name,location,energy,size,color in [
        ("Key",(-3.6,4.4,6),950,5,(1,.88,.75)),
        ("Fill",(4.8,2,3.2),580,4,(.72,.83,1)),
        ("Rim",(1,-4,5),1050,3.3,(1,.7,.47)),
    ]:
        light=bpy.data.lights.new(name,"AREA")
        light.energy,light.shape,light.size,light.color=energy,"DISK",size,color
        obj=bpy.data.objects.new(name,light)
        stage.objects.link(obj)
        obj.location=location
        obj.rotation_euler=(Vector((0,0,.55))-obj.location).to_track_quat("-Z","Y").to_euler()
    camera=bpy.data.cameras.new("Review")
    cam=bpy.data.objects.new("Review Camera",camera)
    stage.objects.link(cam)
    scene.camera=cam
    cam.location=(-4.8,5.8,2.68)
    cam.rotation_euler=(Vector((0,0,.64))-cam.location).to_track_quat("-Z","Y").to_euler()
    camera.type="ORTHO"
    camera.ortho_scale=5.4
    scene.world=bpy.data.worlds.new("Review World")

    scene.world.color=(.3,.3,.3)
    scene.render.engine="CYCLES"
    scene.cycles.samples=18
    scene.cycles.use_denoising=True
    scene.render.resolution_x=1180
    scene.render.resolution_y=760
    scene.render.resolution_percentage=100


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name="Flash 26 Rally Coupe"
    scene.unit_settings.system="METRIC"
    scene.unit_settings.scale_length=1
    source=collection("SOURCE_ASSETS",scene.collection)
    exports=collection("EXPORT_ASSETS",scene.collection)
    collection("LOD_VARIANTS",scene.collection)
    collection("COLLIDER_PROXIES",scene.collection)
    group=collection(ASSET,source)
    exports.children.link(group)
    stage=collection("MODEL_REVIEW_Studio",scene.collection)
    root=empty("Flash26",group)
    visual=empty("Visual",group,root)
    materials={key:material(key,spec) for key,spec in PALETTE.items()}
    font=bpy.data.fonts.load("/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf")
    def author(section):
        part=collection(section,group)
        def emit(name,mesh,parent=None):
            return mesh.build(name,part,parent or visual,materials)
        def pivot(name,point,rotation=None,parent=None):
            item=empty(name,part,parent or visual,point,.07)
            if rotation is not None:
                item.rotation_mode="QUATERNION"
                item.rotation_quaternion=rotation
            return item
        return emit,pivot

    emit,pivot=author("Panels_and_Livery")
    make_body(emit,font)
    emit,pivot=author("Cabin_and_Glass")
    make_cabin(emit)
    make_mirrors(emit,pivot)
    make_wipers(emit,pivot)
    emit,pivot=author("Lights_and_Bumpers")
    make_lights(emit)
    emit,pivot=author("Chassis_and_Suspension")
    make_underbody(emit)
    suspension_model(emit,pivot)
    for axle,y in WHEELS:
        emit,pivot=author(f"{axle}_Wheel_Assemblies")
        for side,tag in SIDES:
            wheel=pivot(f"Wheel_{axle}_{tag}",(side*TRACK_HALF,y,RADIUS))
            tire,tread,rim=wheel_meshes(side)
            tire_obj=emit(f"{axle}_Tire_{tag}",tire,wheel)
            emit(f"{axle}_Tread_{tag}",tread,wheel)
            emit(f"{axle}_Rim_{tag}",rim,wheel)
            stamp_wheel(tire_obj,side,axle,tag,emit,wheel,font)
    bpy.data.fonts.remove(font)
    setup_studio(scene,stage,visual)
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    bpy.context.view_layer.objects.active=root
    scene["reference"]=REFERENCE
    bpy.context.preferences.filepaths.save_version=0
    SOURCE.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE))
    # Shared mirror/glass shaders preserve the same runtime treatment as Pulse 27.
    specs={}
    for key,(hex_value,roughness,metallic) in PALETTE.items():
        specs[materials[key].name]={"baseColor":hex_value+("6B" if key=="Glass" else "FF"),
             "finish":{"surface":"Transparent" if key=="Glass" else "Opaque","smoothness":1-roughness,
                       "metallic":metallic,"emission":EMISSION.get(key,0)}}
    mat_root="Assets/TezzRally/Art/Materials/Vehicles/"
    specs[materials["Glass"].name]["unityMaterialPath"]=mat_root+"M_Flash72_Glass_Clear.mat"
    specs[materials["Mirror"].name]["unityMaterialPath"]=mat_root+"M_Flash72_Mirror.mat"
    sys.path.insert(0,str(SCRIPT.parents[1] / "Export"))
    from export_asset import export
    export({"assetId":ASSET,"assetName":"Flash 26 Rally Coupe","category":"Vehicles","collection":ASSET,
            "materials":specs,"requireUv":False,"references":[{"file":REFERENCE,"rowAndApproximateX":"Lower coupe views"}],
            "physics":{"classification":"Decorative","collider":"None"}},stage_unity=True,replace=True)


if __name__ == "__main__":
    main()
