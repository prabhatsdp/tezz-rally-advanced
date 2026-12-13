"""Retopologize the buggy in a separate Blender copy using the reference grid."""
import argparse
import math
import struct
import sys
import zlib
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0,str(Path(__file__).resolve().parent))
from create_offroad_buggy import Part, node, point_at, linear_color
from refine_offroad_buggy import (
    ID, ROOT, RENDERS, SOURCE as BASELINE, SculptedPart, atlas_uv,
    connect, lathe, round_loop, skid_plate, window,
)

SOURCE = BASELINE.with_name(f"{ID}_LowPoly.blend")
TEXTURE = ROOT/"Blender/Textures/Vehicles/T_OffroadBuggy_Livery_LowPoly.png"
PREVIEWS = RENDERS/"OffroadBuggy_LowPoly"
AXLES = {"Front":1.248,"Rear":-1.225}
SIDES = {"Left":-1,"Right":1}
SHUTLINE = [
    (-.676,1.392),(-.704,1.310),(-.690,1.027),(-.637,.805),(-.539,.751),
    (.361,.765),(.495,.828),(.568,1.289),(.604,1.382),
]
TRACK_HALF = 1.135
RADIUS = .568
TAU = math.tau
VIEWS = {
    "ReferenceAngle": ((-6.92,7.96,2.45),(0,0,1.14),76.2),
    "Side": ((-10.2,.01,2.50),(0,.0,1.13),76),
    "Front": ((0,9.63,2.53),(0,.0,1.10),73),
    "Rear": ((5.66,-9.17,3.78),(0,-.06,1.13),72),
    "Elevated": ((-5.88,8.2,7.66),(0,0,1.07),69),
    "WheelDetail": ((-5.6,4.3,1.72),(-.96,1.20,.72),75),
}


def paint():
    size=1024
    row,col=np.mgrid[:size,:size]
    u,v=(col+.5)/size,1-(row+.5)/size
    x=(u-.045)/.91
    cream=(235,204,154)
    blue=(61,112,141)
    gold=(232,154,40)
    pixels=np.tile(np.asarray(cream,dtype=np.float32),(size,size,1))
    rng=np.random.default_rng(211)
    for region in range(3):
        band=(v>=region/3)&(v<(region+1)/3)
        t=np.clip((v*3-region-.09)/.82,0,1)
        if region==0:
            d=abs(x-.5)
            stripe=band&(d>(.121+.009*t))&(d<(.336-.017*t))
            pixels[stripe]=blue
            width=.078-.053*t+.008*np.cos(11*t)
            center=.497+.009*np.sin(t*14)
            stencil=band&(abs(x-center)<width)&(t>.047)&(t<.950)
            pixels[stencil]=gold
            for cut in (.17,.43,.67,.86):
                pixels[stencil&(abs(t-cut)<.015)]=(247,181,72)
        elif region==1:
            d=abs(x-.5)
            pixels[band&(d<.171)]=blue
            pixels[band&(d<.112)]=gold
        else:
            diag=x-.229*t
            stripes=((diag>.126)&(diag<.267))|((diag>.375)&(diag<.656))
            pixels[band&stripes]=blue
            pixels[band&(diag>.674)&(diag<.931)&(t>.50)]=gold
            edge=band&(t<.082)
            pixels[edge]*=.88
            distance=np.full((size,size),np.inf)
            knots=[((.74-y)/1.762,(z-.727)/.699) for y,z in SHUTLINE]
            for (a,b),(c,d) in zip(knots,knots[1:]):
                dx,dy=c-a,d-b
                f=np.clip(((x-a)*dx+(t-b)*dy)/(dx*dx+dy*dy),0,1)
                distance=np.minimum(distance,(x-a-dx*f)**2+(t-b-dy*f)**2)
            crease=band&(distance<.0032**2)
            pixels[crease]*=.47
    pixels+=rng.normal(0,1.05,(size,size,1))
    for _ in range(230):
        y,x0=rng.integers(8,size-8,size=2)
        pixels[y,x0:x0+rng.integers(1,6)]+=rng.uniform(-15,13)
    data=np.clip(pixels,0,255).astype("uint8")

    def chunk(label,payload):
        return struct.pack(">I",len(payload))+label+payload+struct.pack(">I",zlib.crc32(label+payload))

    TEXTURE.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">2I5B",size,size,8,2,0,0,0))+
                        chunk(b"sRGB",b"\x00")+chunk(b"IDAT",zlib.compress(
                            b"".join(b"\x00"+line.tobytes() for line in data),6))+chunk(b"IEND",b""))


def panel_skin(rows, slot, region=None):
    """Broad quads with one turning bevel on the curved shoulders."""
    part=SculptedPart()
    across=(-1,-.87,-.62,-.34,0,.34,.62,.87,1)
    min_y,max_y=rows[0][0],rows[-1][0]
    stations=[
        [(u*w,y+sweep*u*u,z-drop*abs(u)**2.35) for u in across]
        for y,w,z,drop,sweep in rows
    ]

    def uv(p):
        x,y,_=p
        width=np.interp(y,[row[0] for row in rows],[row[1] for row in rows])
        return atlas_uv(region,.5+.5*x/width,(y-min_y)/(max_y-min_y))

    mapped=uv if region is not None else None
    connect(part,stations,slot,mapped)
    for side,i in ((-1,0),(1,-1)):
        edge=[section[i] for section in stations]
        bevel=[(x-side*.014,y,z-.027) for x,y,z in edge]
        return_edge=[(x-side*.041,y,z-.077) for x,y,z in edge]
        connect(part,[edge,bevel,return_edge],slot,mapped)
    for edge,direction in ((stations[0],1),(stations[-1],-1)):
        trimmed=[(x*.981,y+direction*.021,z-.049) for x,y,z in edge]
        connect(part,[edge,trimmed],slot,mapped)
    return part


def center_shell(emit):
    hood=panel_skin([
        (.606,.790,1.436,.091,.016),(.772,.826,1.474,.115,.009),
        (.965,.811,1.471,.190,-.026),(1.190,.773,1.412,.230,-.058),
        (1.400,.706,1.319,.253,-.085),(1.594,.624,1.187,.215,-.106),
        (1.752,.532,1.055,.160,-.113),(1.868,.415,.948,.091,-.096),
        (1.915,.327,.893,.038,-.067),
    ],"Livery",0)
    emit("Bonnet",hood)
    for side,sign in SIDES.items():
        scuttle=SculptedPart()
        joints=[
            (.770,.634,1.356,.873,1.383),(.817,.779,1.364,.868,1.370),
            (.799,.938,1.283,.862,1.313),(.762,1.125,1.190,.854,1.231),
            (.729,1.208,1.175,.787,1.211),
        ]
        inner=[(sign*x,y,z) for x,y,z,_,_ in joints]
        edge=[(sign*x,y,z) for _,y,_,x,z in joints]
        shoulder=[tuple(Vector(a).lerp(Vector(b),.65)+Vector((0,0,.008))) for a,b in zip(inner,edge)]
        connect(scuttle,[inner,shoulder,edge],"Cream")
        emit("BonnetShoulder_"+side,scuttle,normal=(sign,.25,.8))
    roof=panel_skin([
        (-1.222,.456,1.839,.052,.061),(-1.054,.558,1.972,.076,.025),
        (-.852,.619,2.059,.102,.011),(-.589,.663,2.109,.112,-.012),
        (-.291,.675,2.124,.097,-.014),(-.029,.645,2.102,.071,-.023),
        (.130,.579,2.055,.051,-.066),
    ],"Livery",1)
    emit("Roof",roof)
    rear=panel_skin([
        (-1.942,.397,.933,.058,.050),(-1.837,.482,1.050,.064,.037),
        (-1.690,.568,1.200,.083,.047),(-1.535,.624,1.355,.085,.043),
        (-1.377,.675,1.471,.092,.035),(-1.220,.633,1.538,.082,.027),
    ],"Cream")
    emit("Rear_EngineLid",rear)
    rear_apron=SculptedPart()
    rings=[[(w*t,y+.069*t*t,z-.030*t*t) for t in (-1,-.78,-.4,0,.4,.78,1)]
           for w,y,z in ((.404,-1.936,.931),(.467,-1.966,.871),(.525,-1.962,.810))]
    connect(rear_apron,rings,"Cream")
    emit("Rear_Valance",rear_apron,normal=(0,-1,0))
    for side,sign in SIDES.items():
        closeout=SculptedPart()
        joints=[
            (.391,-1.893,.879,.609,.892),(.481,-1.800,.994,.662,1.018),
            (.559,-1.652,1.126,.722,1.213),(.616,-1.499,1.278,.755,1.326),
            (.662,-1.342,1.387,.795,1.417),(.627,-1.201,1.463,.797,1.436),
        ]
        inner=[(sign*x,y,z) for x,y,z,_,_ in joints]
        edge=[(sign*x,y+.020,z) for _,y,_,x,z in joints]
        shoulder=[tuple(Vector(a).lerp(Vector(b),.68)+Vector((0,0,.013))) for a,b in zip(inner,edge)]
        connect(closeout,[inner,shoulder,edge],"Cream")
        emit("RearQuarterCloseout_"+side,closeout,normal=(sign,-.25,.35))


def body_x(y,z):
    wheel_end=max(0,abs(y)-.56)
    return .885-.046*((z-1.10)/.44)**2-.115*wheel_end**1.47+.008*y


def cab_x(y,z):
    from_belt=max(0,z-1.395)/.627
    return .853-.226*from_belt**.83-.161*max(0,-y-.66)**1.36-.081*max(0,y-.44)


def wind(u,v):
    return (u*(.727-.158*v),.708-.541*v+.048*(1-u*u),
            1.436+.587*v-.034*u*u-.013*v**3)


def rear_window(u,v):
    return (u*(.673-.138*v),-1.426+.369*v-.031*(1-u*u),1.452+.518*v-.033*u*u)


def cabin_and_sides(root,emit):
    outline=round_loop([(-1,0,0),(1,0,0),(1,1,0),(-1,1,0)],.23,3)

    def glazing(name,part,parent,normal=None,smooth=False):
        return emit(name,part,parent,normal=normal,smooth=name.endswith("Glass"))

    window("Windshield",root,glazing,outline,(0,1,.50),surface=wind)
    window("RearWindow",root,glazing,outline,(0,-1,.54),surface=rear_window)
    surround=SculptedPart()
    cross=[j/12 for j in range(-12,13)]
    window_foot=[wind(u,-.028) for u in cross]
    cowl_floor=[(x*1.045,y+.049,z-.072) for x,y,z in window_foot]
    connect(surround,[window_foot,cowl_floor],"Cream")
    roof_tip=[(.579*u,.130-.066*u*u,2.055-.051*abs(u)**2.35) for u in cross]
    windshield_top=[wind(u,1.008) for u in cross]
    brow=[tuple(Vector(a).lerp(Vector(b),.57)+Vector((0,0,.009)))
          for a,b in zip(roof_tip,windshield_top)]
    connect(surround,[roof_tip,brow,windshield_top],"Cream")
    squared=round_loop([(-1,0,0),(1,0,0),(1,1,0),(-1,1,0)],.05,3)
    outline_ring=[wind(u,v) for u,v,_ in outline]
    outside_ring=[wind(u*1.015,v*1.022-.012) for u,v,_ in squared]
    surround.frame(outline_ring,outside_ring,"Cream")
    emit("Windshield_Surround",surround,normal=(0,1,.40))
    wipers=Part()
    for x in (-.301,.300):
        a=(x,.727,1.454)
        b=(x+.062,.674,1.510)
        wipers.tube(a,b,.011,"Trim",6)
        wipers.tube((b[0]-.132,b[1]+.014,b[2]-.011),(b[0]+.123,b[1]-.007,b[2]+.010),.010,"Trim",6)
    emit("Wipers",wipers)

    for side,sign in SIDES.items():
        side_panel=SculptedPart()
        # One continuous body side. The door shutline sits over the same painted skin.
        sections=[]
        for y,belt,bottom in [
            (-1.661,1.211,.844),(-1.454,1.361,.789),(-1.202,1.422,.733),
            (-.937,1.432,.706),(-.697,1.424,.710),(-.435,1.415,.718),
            (-.091,1.414,.725),(.249,1.407,.739),(.560,1.398,.780),
            (.759,1.368,.802),(.943,1.301,.843),(1.130,1.222,.861),
        ]:
            sections.append([(sign*(body_x(y,z)+.013*math.sin(math.pi*t)),y,z)
                             for t in (0,.10,.36,.68,.91,1) for z in ((1-t)*bottom+t*belt,)])

        def uv(vec):
            _,y,z=vec
            return atlas_uv(2,min(.994,max(.006,(.74-y)/1.762)),min(.998,max(.002,(z-.727)/.699)))

        connect(side_panel,sections,"Livery",uv)
        emit("ContinuousBodySide_"+side,side_panel,normal=(sign,0,0))
        trim=Part()
        for z in (.671,.708):
            trim.path([(sign*.681,-.914,z+.057),(sign*.848,-.634,z),
                       (sign*.855,.297,z+.012),(sign*.809,.688,z+.060)],.023,"Steel",7)
        trim.box((sign*(body_x(-.497,1.337)+.028),-.497,1.337),(.040,.139,.038),"Trim",.010)
        trim.path([(sign*.848,.492,1.433),(sign*.938,.467,1.455),(sign*.981,.445,1.477)],
                  .019,"Steel",7)
        trim.box((sign*.995,.447,1.481),(.121,.103,.096),"Steel",.022)
        trim.box((sign*.996,.389,1.479),(.094,.016,.069),"Alloy",.017)
        emit("SideTrim_"+side,trim)

        def glass_control(coords):
            return round_loop([(sign*cab_x(y,z),y,z) for y,z in coords],.22,3)

        window("DoorWindow_"+side,root,glazing,glass_control([
            (.634,1.382),(.469,1.705),(.203,1.992),(-.044,2.026),
            (-.517,1.993),(-.664,1.937),(-.736,1.403),
        ]),(sign,0,0),door=True)
        window("QuarterWindow_"+side,root,glazing,glass_control([
            (-.760,1.408),(-.702,1.932),(-.775,1.982),(-.965,1.908),
            (-1.156,1.774),(-1.312,1.526),(-1.321,1.438),
        ]),(sign,0,0),door=True)

        pillars=SculptedPart()
        # Bridge front and rear edges to the roof, with capped pillars and sill.
        side_edge=[]
        wind_edge=[]
        for v in (0,.20,.36,.53,.70,.87,1):
            y=np.interp(v,(0,.5,1),(.655,.441,.149))
            z=np.interp(v,(0,.5,1),(1.388,1.710,2.033))
            side_edge.append((sign*(cab_x(y,z)-.014),y,z))
            wind_edge.append(wind(sign*1.025,v))
        curved=[tuple(Vector(a).lerp(Vector(b),.54)+Vector((sign*.013,.005,0)))
                for a,b in zip(wind_edge,side_edge)]
        connect(pillars,[wind_edge,curved,side_edge],"Cream")
        lower=[(sign*.819,.645,1.370),(sign*.722,.693,1.373),
               (sign*.759,.577,1.547),(sign*.791,.501,1.460),(sign*.822,.573,1.370)]
        pillars.sheet(lower,"Cream")
        pillars.path([
            (sign*.566,.166,2.016),(sign*.618,.030,2.030),(sign*.636,-.291,2.031),
            (sign*.628,-.599,2.009),(sign*.596,-.855,1.961),
            (sign*.575,-1.092,1.873),(sign*.627,-1.291,1.631),(sign*.694,-1.403,1.436),
        ],.029,"Cream",8)
        pillars.path([
            (sign*.827,-.752,1.397),(sign*.733,-.728,1.682),(sign*.678,-.704,1.946),
        ],.022,"Steel",7)
        join=[(sign*(cab_x(y,z)-.014),y,z) for y,z in [
            (-1.385,1.417),(-1.283,1.574),(-1.133,1.823),(-.960,1.935),(-.893,1.960),
        ]]
        flank=[(sign*(abs(x)-.044),y-.043,z-.002) for x,y,z in join]
        connect(pillars,[join,flank],"Cream")
        emit("CabinPillars_"+side,pillars)


def fenders(emit):
    for axle,center in AXLES.items():
        for side,sign in SIDES.items():
            part=SculptedPart()
            front=axle=="Front"
            stations=(36,50,66,85,106,128,146,157) if front else (11,28,52,74,94,118,143,159)
            sections=[]
            for index,a in enumerate(stations):
                angle=math.radians(a)
                swell=math.sin(math.pi*index/(len(stations)-1))
                w=(1.291 if front else 1.306)+.045*swell
                inner=(.638 if front else .701)+.035*swell
                profile=[
                    (inner,.666), (inner+.094,.698),
                    (w-.142,.709), (w-.048,.698), (w-.015,.681),
                    (w,.655), (w-.013,.626), (w-.070,.613), (inner-.016,.607),
                ]
                sections.append([
                    (sign*x,center+math.cos(angle)*r*(1.014 if front else 1.035),
                     RADIUS+r*max(0,math.sin(angle))**.93+.013*math.cos(angle))
                    for x,r in profile
                ])
            for a,b in zip(sections,sections[1:]):
                for i in range(len(a)):
                    j=(i+1)%len(a)
                    part.sheet([a[i],a[j],b[j],b[i]],"Blue" if i<6 or i==8 else "Trim")
            part.sheet(sections[0],"Blue")
            part.sheet(sections[-1],"Blue")
            emit(f"Fender_{axle}{side}",part)
            mounts=SculptedPart()
            if front:
                spans=[
                    (.974,.749,1.280,.785,1.308),
                    (1.202,.673,1.179,.712,1.271),
                    (1.384,.624,1.117,.732,1.257),
                    (1.605,.514,.989,.709,1.163),
                    (1.805,.437,.914,.680,1.080),
                ]
            else:
                spans=[
                    (-1.799,.540,1.073,.744,.999),(-1.634,.608,1.157,.778,1.147),
                    (-1.389,.665,1.302,.775,1.296),(-1.067,.709,1.392,.778,1.311),
                    (-.848,.786,1.310,.815,1.295),
                ]
            rows=[[(sign*x,y,z) for x,z in ((x0,z0),(.48*x0+.52*x1,.36*z0+.64*z1),
                   (x1,z1),(x1-.022,z1-.081),(x0,z0-.073))] for y,x0,z0,x1,z1 in spans]
            for a,b in zip(rows,rows[1:]):
                for i in range(len(a)):
                    j=(i+1)%len(a)
                    mounts.sheet([a[i],a[j],b[j],b[i]],"Blue" if front and i<3 else "Cream")
            mounts.sheet(rows[0],"Trim")
            mounts.sheet(rows[-1],"Trim")
            emit(f"InnerFender_{axle}{side}",mounts)


def wheels(root,emit,assembly):
    tire,rim=SculptedPart(),SculptedPart()
    shape=[
        (-.239,.258),(-.248,.351),(-.236,.435),(-.197,.498),(-.134,.548),
        (-.083,.555),(.084,.555),(.135,.548),(.194,.503),(.245,.438),
        (.263,.361),(.248,.271),
    ]
    lathe(tire,[(x,r,"Rubber") for x,r in [*shape,(.213,.254),(-.210,.251)]],24)

    profile_x,profile_r=zip(*shape)
    def tread_point(x,angle,raise_by):
        radius=np.interp(x,profile_x,profile_r)+raise_by
        return (x,radius*math.cos(angle),radius*math.sin(angle))

    pitch=TAU/24
    for i in range(24):
        for x,phase,width in ((-.169,-.23,.126),(0,.08,.171),(.175,.23,.122)):
            a=pitch*(i+phase)
            h=width*.5
            b=pitch*.41
            footprint=[
                (x-h*.88,a-b),(x+h*.69,a-b),(x+h,a-b*.61),
                (x+h,a+b*.69),(x+h*.74,a+b),(x-h*.74,a+b),
                (x-h,a+b*.58),(x-h,a-b*.67),
            ]
            base=[tread_point(u,t,-.010) for u,t in footprint]
            radius=float(np.interp(x,profile_x,profile_r))
            slope=float(np.clip((np.interp(x+.010,profile_x,profile_r)-
                                 np.interp(x-.010,profile_x,profile_r))/.020,-.36,.36))
            relief=.010 if abs(x)>.10 else .012
            peak=min(radius+relief,RADIUS-.0024-.87*h*abs(slope))
            lip=[]
            for u,t in footprint:
                dx=.87*(u-x)
                along=radius*.88*(t-a)
                height=peak+slope*dx
                lip.append((x+dx,height*math.cos(a)-along*math.sin(a),
                            height*math.sin(a)+along*math.cos(a)))
            tire.frame(base,lip,"Tread")
            tire.sheet(lip,"Tread")

    lathe(rim,[
        (-.219,.255,"Steel"),(.113,.255,"Steel"),(.229,.274,"Alloy"),
        (.266,.280,"Alloy"),(.279,.270,"Alloy"),(.275,.245,"Alloy"),
        (.239,.229,"Alloy"),(.193,.200,"Steel"),(.159,.175,"Steel"),
        (.157,.093,"Steel"),(.166,.066,"Steel"),(-.219,.078,"Steel"),
    ],24)
    rim.tube((.154,0,0),(.223,0,0),.081,"Steel",12,.071)
    rim.tube((.220,0,0),(.239,0,0),.061,"Alloy",12)
    for i in range(5):
        a=TAU*i/5
        y,z=.112*math.cos(a),.112*math.sin(a)
        rim.tube((.156,y,z),(.177,y,z),.019,"Alloy",6)

    rim.vertices=[(x*.92,y,z) for x,y,z in rim.vertices]
    for axle,y in AXLES.items():
        for side,sign in SIDES.items():
            corner=axle+side
            pivot=node("Wheel_"+corner,assembly,root,(sign*TRACK_HALF,y,RADIUS))
            for label,piece in (("Tire",tire),("Rim",rim)):
                data=bpy.data.meshes.get(label+"_Shared_LowPoly")
                if data is None:
                    obj=emit(label+"_"+corner,piece,pivot)
                    obj.data.name=label+"_Shared_LowPoly"
                else:
                    obj=bpy.data.objects.new(label+"_"+corner+"_LOD0",data)
                    obj.parent=pivot
                    assembly.objects.link(obj)
                if side=="Left":
                    obj.rotation_euler.z=math.pi


def optics(emit,name,x,y,z,r,roof=False):
    shell,lens=SculptedPart(),SculptedPart()
    sides=12

    def ring(d,k):
        return [(x+r*k*math.cos(TAU*i/sides),y+d,z+r*k*math.sin(TAU*i/sides))
                for i in range(sides)]

    housing=[ring(-.107,.62),ring(-.081,.89),ring(-.025,1.063),ring(.015,1.012),
             ring(.032,.937),ring(.032,.855)]
    shell.sheet(housing[0],"Steel")
    for index,(first,next_ring) in enumerate(zip(housing,housing[1:])):
        shell.frame(first,next_ring,"Steel" if index<3 else "Gold")
    dome=[ring(.031,.860),ring(.042,.811),ring(.047,.637)]
    for a,b in zip(dome,dome[1:]):
        lens.frame(a,b,"Headlight")
    lens.sheet(dome[-1],"Headlight")
    if roof:
        shell.box((x,y-.045,z-r-.020),(.102,.088,.051),"Steel",.020)
    emit(name+"_Housing",shell)
    emit(name+"_Lens",lens,normal=(0,1,0))


def front_and_rack(root,emit):
    apron=SculptedPart()
    for sign in (-1,1):
        shape=[
            (sign*.385,1.878,.898),(sign*.490,1.832,.983),
            (sign*.617,1.746,1.075),(sign*.725,1.675,1.072),
            (sign*.753,1.719,.908),(sign*.713,1.805,.787),
            (sign*.415,1.926,.816),
        ]
        # Painted lamp surround and dark louvered center stay on the body side of the fender.
        apron.strip([[(x,y-.061,z-.014) for x,y,z in shape],shape],"Blue",True)
    apron.box((0,1.892,.864),(.728,.110,.132),"Trim",.049)
    for x in (-.235,-.119,0,.119,.235):
        apron.box((x,1.957,.883),(.038,.035,.088),"Steel",.012)
    emit("Nose_HeadlampPods",apron)

    bumper=Part()
    bumper.path([(-.803,1.763,.771),(-.737,1.880,.765),(-.621,1.962,.764),
                 (.621,1.962,.764),(.737,1.880,.765),(.803,1.763,.771)],.042,"Steel",7)
    bumper.path([(-.484,1.897,.884),(-.365,1.995,.903),(.365,1.995,.903),
                 (.484,1.897,.884)],.020,"Steel",7)
    marker=Part()
    for side,sign in SIDES.items():
        bumper.box((sign*.637,1.844,.802),(.241,.156,.124),"Trim",.032)
        marker.box((sign*.657,1.928,.797),(.074,.024,.038),"Marker",.012)
        marker.tube((sign*.708,1.737,.941),(sign*.708,1.765,.941),.019,"Marker",9)
    emit("Front_Bumper",bumper)
    emit("Front_Markers",marker)
    skid_plate(root,emit)

    rack=Part()
    for sign in (-1,1):
        rack.path([
            (sign*.505,.111,2.018),(sign*.487,.135,2.184),(sign*.527,-.185,2.206),
            (sign*.543,-.551,2.166),(sign*.568,-.910,2.028),
            (sign*.619,-1.190,1.786),(sign*.657,-1.392,1.440),
        ],.028,"Steel",8)
        rack.box((sign*.646,-1.373,1.438),(.124,.107,.035),"Steel",.023)
    rack.path([(-.506,.104,2.179),(-.316,.162,2.195),(.316,.162,2.195),(.506,.104,2.179)],
              .032,"Steel",8)
    rack.path([(-.544,-.547,2.149),(-.364,-.531,2.192),(.364,-.531,2.192),(.544,-.547,2.149)],
              .025,"Steel",7)
    emit("Roof_LightRack",rack)
    for side,sign in SIDES.items():
        optics(emit,"Headlight_"+side,sign*.636,1.778,1.064,.136)
        optics(emit,"BumperLamp_"+side,sign*.312,1.986,.874,.105)
        optics(emit,"RoofLamp_"+side,sign*.418,.187,2.350,.121,True)
    optics(emit,"RoofLamp_Center",0,.195,2.354,.126,True)


def remodel(scene):
    assembly=bpy.data.collections[ID]
    root=bpy.data.objects["Buggy_Rig"]
    mats={item.name.removeprefix("M_OffroadBuggy_"):item for item in bpy.data.materials
          if item.name.startswith("M_OffroadBuggy_")}
    keep_prefixes=("Floorpan_", "Rear_FuelCan", "Rear_VentsAndLatch", "Rear_Bumper",
                   "TailLight_", "ReverseLight_", "Exhaust", "Steering_Wheel",
                   "Cabin_Seats_Dashboard","Underbody_Suspension")
    for obj in list(assembly.objects):
        if obj!=root and (obj.type!="MESH" or not obj.name.startswith(keep_prefixes)):
            bpy.data.objects.remove(obj,do_unlink=True)
    for obj in assembly.objects:
        if obj.type=="MESH":
            for poly in obj.data.polygons:
                poly.use_smooth=False
    fuel_can=bpy.data.objects["Rear_FuelCan_LOD0"]
    fuel_can.location.x=-.829
    fuel_can.location.y=-.024
    fuel_can.location.z=-.064
    under=bpy.data.objects["Underbody_Suspension_LOD0"]
    for point in under.data.vertices:
        x,y,z=point.co
        axle="Front" if y>0 else "Rear"
        previous=1.12 if y>0 else -1.195
        weight=max(0,1-abs(y-previous)/.52)*max(0,min(1,(abs(x)-.37)/.61))
        point.co=(x-math.copysign(.03*weight,x),y+(AXLES[axle]-previous)*weight,z-.024*weight)

    def emit(name,part,parent=root,normal=None,smooth=False):
        item=part.build(name+"_LOD0",parent,assembly,mats,normal)
        if smooth:
            for face in item.data.polygons:
                face.use_smooth=True
        return item

    paint()
    image=bpy.data.images.load(str(TEXTURE),check_existing=False)
    image.filepath=f"//../../../Textures/Vehicles/{TEXTURE.name}"
    for shader_node in mats["Livery"].node_tree.nodes:
        if shader_node.type=="TEX_IMAGE":
            shader_node.image=image
    for slot,color,roughness,metal in [
        ("Cream","#E4C496",.56,.04),("Blue","#497F99",.59,.04),
        ("Rubber","#373334",.85,0),("Tread","#403939",.81,0),
        ("Steel","#494242",.67,.17),("Alloy","#BEA17C",.51,.24),
        ("Gold","#D39030",.53,.21),("Glass","#747985",.29,.02),
        ("Seat","#52413A",.80,0),("Insert","#705B4C",.85,0),
    ]:
        mat=mats[slot]
        rgba=(*linear_color(color),.22 if slot=="Glass" else 1)
        mat.diffuse_color=rgba
        shader=mat.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value=rgba
        shader.inputs["Roughness"].default_value=roughness
        shader.inputs["Metallic"].default_value=metal
        if slot=="Glass":
            shader.inputs["Alpha"].default_value=.22
    center_shell(emit)
    cabin_and_sides(root,emit)
    fenders(emit)
    wheels(root,emit,assembly)
    front_and_rack(root,emit)
    # A textured side skin replaces the former pivoted door pieces.
    root["revision"]="Faceted reference-grid modeling copy"
    root["door_setup"]="Fixed closed body sides with painted shut lines and separate glazing"
    root["track_m"]=TRACK_HALF*2
    root["wheel_radius_m"]=RADIUS
    scene.name=ID+" Low-Poly Reference Copy"
    scene["offroad_buggy_lowpoly"]=True
    scene.render.resolution_x=1440
    scene.render.resolution_y=990
    scene.cycles.samples=30
    aim(scene,"ReferenceAngle")
    stage=bpy.data.objects["Studio_Ground"]
    ground=stage.data.materials[0]
    ground.diffuse_color=(.087,.074,.078,1)
    stage_shader=ground.node_tree.nodes.get("Principled BSDF")
    stage_shader.inputs["Base Color"].default_value=ground.diffuse_color
    stage_shader.inputs["Emission Color"].default_value=(.029,.024,.027,1)
    stage_shader.inputs["Emission Strength"].default_value=.74
    key=bpy.data.objects["Key"]
    key.location=(-3.8,3.8,6.1)
    key.data.energy=1350
    key.data.size=3.6
    point_at(key,(0,0,1.0))
    fill=bpy.data.objects["Fill"]
    fill.data.energy=380
    fill.data.size=4.5
    fill.location=(4.6,5.3,3.7)
    point_at(fill,(0,0,1.05))
    rim=bpy.data.objects["Rim"]
    rim.data.energy=1320
    rim.data.size=3.2
    scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value=.32
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=="VIEW_3D":
                view=area.spaces.active
                view.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
                view.region_3d.view_location=(0,0,1.10)
                view.region_3d.view_distance=6.25
                view.overlay.show_extras=False


def aim(scene,view):
    location,target,lens=VIEWS[view]
    scene.camera.location=location
    scene.camera.data.lens=lens
    scene.camera.data.shift_x=-.0188 if view=="ReferenceAngle" else 0
    scene.camera.data.shift_y=.0023 if view=="ReferenceAngle" else 0
    point_at(scene.camera,target)


def render(scene,views,draft):
    scene.render.resolution_percentage=70 if draft else 100
    scene.cycles.samples=16 if draft else 30
    PREVIEWS.mkdir(parents=True,exist_ok=True)
    for view in views:
        aim(scene,view)
        scene.render.filepath=str(PREVIEWS/(view+".png"))
        bpy.ops.render.render(write_still=True)


def validate():
    bpy.context.view_layer.update()
    assembly=bpy.data.collections[ID]
    dimensions=[[],[],[]]
    counts={}
    for obj in assembly.all_objects:
        if obj.type!="MESH":
            continue
        mesh=obj.data
        mesh.calc_loop_triangles()
        if not mesh.uv_layers or any(not all(map(math.isfinite,loop.uv)) for loop in mesh.uv_layers.active.data):
            raise ValueError(f"Invalid UV on {obj.name}")
        if any(face.area<=1e-8 or face.normal.length<.99 for face in mesh.polygons):
            raise ValueError(f"Invalid face on {obj.name}")
        if len({frozenset(face.vertices) for face in mesh.polygons})!=len(mesh.polygons):
            raise ValueError(f"Duplicate polygon on {obj.name}")
        for v in mesh.vertices:
            p=obj.matrix_world@v.co
            if not all(map(math.isfinite,p)):
                raise ValueError(f"Non-finite vertex on {obj.name}")
            for axis in range(3):
                dimensions[axis].append(p[axis])
        counts[obj.name]=len(mesh.loop_triangles)

    def surface(obj):
        return BVHTree.FromPolygons([obj.matrix_world@v.co for v in obj.data.vertices],
                                   [tuple(face.vertices) for face in obj.data.polygons])

    for axle,y in AXLES.items():
        for side,sign in SIDES.items():
            name=axle+side
            axle_pivot=bpy.data.objects["Wheel_"+name]
            if (axle_pivot.location-Vector((sign*TRACK_HALF,y,RADIUS))).length>1e-5 or len(axle_pivot.children)!=2:
                raise ValueError(f"Incorrect wheel pivot {name}")
            tire=bpy.data.objects["Tire_"+name+"_LOD0"]
            arch=bpy.data.objects["Fender_"+name+"_LOD0"]
            rubber=[tire.matrix_world@v.co for v in tire.data.vertices]
            arch_points=[arch.matrix_world@v.co for v in arch.data.vertices]
            protrusion=max(abs(p.x) for p in rubber)-max(abs(p.x) for p in arch_points)
            floor=min(p.z for p in rubber)
            clearance=min(p.z for p in arch_points if abs(p.y-y)<.087)-max(p.z for p in rubber)
            if not (.045<protrusion<.125 and -.0001<=floor<.006 and .023<clearance<.095):
                raise ValueError(f"Unexpected wheel fit {name}: {protrusion=:.3f} {floor=:.4f} {clearance=:.3f}")
            if surface(tire).overlap(surface(arch)):
                raise ValueError(f"Tire intersects the fender on {name}")
            if surface(tire).overlap(surface(bpy.data.objects["InnerFender_"+name+"_LOD0"])):
                raise ValueError(f"Tire intersects the inner fender on {name}")
            print(f"LOWPOLY {name}: sidewall beyond fender {protrusion:.3f} m, clearance {clearance:.3f} m, floor {floor:.4f} m")
    total=sum(counts.values())
    if total>=26000:
        raise ValueError(f"Triangle target exceeded: {total}")
    ds=[max(values)-min(values) for values in dimensions]
    print(f"LOWPOLY triangles={total}, dimensions={ds}, largest={sorted(counts.items(),key=lambda p:-p[1])[:4]}")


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
        if tuple(bpy.data.images[TEXTURE.name].size)!=(1024,1024):
            raise ValueError("The relative livery image failed to load")
    else:
        if SOURCE.exists() or TEXTURE.exists():
            if not args.replace_draft:
                raise FileExistsError("Preserving the existing low-poly source and texture.")
            if SOURCE.exists():
                bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
                if not bpy.context.scene.get("offroad_buggy_lowpoly"):
                    raise ValueError("The target is not a draft created by this script.")
        bpy.ops.wm.open_mainfile(filepath=str(BASELINE))
        scene=bpy.context.scene
        remodel(scene)
        validate()
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE),relative_remap=False)
    validate()
    if args.views:
        render(scene,args.views,args.draft)


if __name__=="__main__":
    main()
