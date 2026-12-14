"""Fit Flash 26's side glass and seals to the painted roof rail and center pillar."""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from create_flash_26_rebuild import ASSET, SOURCE, SIDES, interpolate, patch, smoothstep
from create_flash_72 import Mesh, walls

# Longitudinal and vertical coordinates in the side elevation, after the roof fit.
DOOR_OPENING = [
    (.544,.966),(.366,1.113),(.173,1.309),(.092,1.363),(-.062,1.397),
    (-.293,1.407),(-.475,1.386),(-.513,1.377),(-.523,.967),
    (-.255,.964),(.050,.963),(.353,.964),
]
QUARTER_OPENING = [
    (-.569,.971),(-.570,1.362),(-.632,1.348),(-.769,1.290),(-.893,1.226),
    (-1.017,1.153),(-1.124,1.081),(-1.170,1.039),(-1.169,1.009),
    (-1.126,.986),(-.945,.971),(-.762,.966),
]
HEADER_HEIGHT = [
    (-.670,1.333),(-.630,1.349),(-.595,1.358),(-.552,1.369),
    (-.510,1.378),(-.475,1.386),(-.418,1.393),
]


def glazing_point(p, side, relief=0):
    y,z=p
    x=.674-(z-.930)*.382-.028*max(0,-y-.72)+relief
    return Vector((side*x,y,z))


def rounded_loop(knots, rays=5):
    points=[Vector(knot) for knot in knots]
    loop=[]
    for i,p in enumerate(points):
        a,b=points[i-1],points[(i+1)%len(points)]
        incoming,outgoing=(a-p),(b-p)
        # Short segments constrain the radius at the pointed ends of the quarter light.
        radius=min(.030,incoming.length*.38,outgoing.length*.38)
        left,right=p+incoming.normalized()*radius,p+outgoing.normalized()*radius
        for j in range(rays):
            t=j/(rays-1)
            loop.append(left*(1-t)**2+2*p*(1-t)*t+right*t*t)
    return loop


def offset_loop(loop,distance):
    direction=1 if sum(a.cross(b) for a,b in zip(loop,loop[1:]+loop[:1]))>0 else -1
    points=[]
    for i,p in enumerate(loop):
        before=(p-loop[i-1]).normalized()
        after=(loop[(i+1)%len(loop)]-p).normalized()
        normals=[Vector((-v.y,v.x))*direction for v in (before,after)]
        shift=(normals[0]+normals[1])/(1+normals[0].dot(normals[1]))
        points.append(p+shift*distance)
    return points


def replace_mesh(obj, shape, materials):
    group=obj.users_collection[0]
    proxy=shape.build(obj.name+"_Refitted",group,obj.parent,materials)
    old=obj.data
    name=old.name
    obj.data=proxy.data
    bpy.data.objects.remove(proxy,do_unlink=True)
    if not old.users:
        bpy.data.meshes.remove(old)
    obj.data.name=name
    return obj


def fit_window(label, knots, side, materials):
    loop=rounded_loop(knots)
    seal=bpy.data.objects[label+"_Seal"]
    glass=bpy.data.objects[label+"_Glass"]
    seal_local=seal.matrix_world.inverted()
    glass_local=glass.matrix_world.inverted()
    tag=label.rsplit("_",1)[1]

    skin_points,skin_faces=[],[]
    for key in ("Roof_Side_Rail","Door_Belt_Cap","Quarter_Belt_Cap","Pillar_Belt_Return","Front_Cowl_Return"):
        skin=bpy.data.objects[f"{key}_{tag}"]
        base=len(skin_points)
        skin_points.extend(skin.matrix_world@vertex.co for vertex in skin.data.vertices)
        skin_faces.extend(tuple(base+i for i in face.vertices) for face in skin.data.polygons)
    body=BVHTree.FromPolygons(skin_points,skin_faces)

    def ring(points, inset, relief, local):
        return [local@glazing_point(p,side,relief) for p in offset_loop(points,inset)]

    def seat(distance, blend):
        result=[]
        for p in offset_loop(loop,distance):
            point=glazing_point(p,side,-.007)
            hit,*_=body.ray_cast(point+Vector((side*.09,0,0)),Vector((-side,0,0)),.145)
            if hit:
                x=max(point.x*side-.016,min(point.x*side+.026,hit.x*side))
                point.x=side*x
            point.x-=side*blend
            result.append(seal_local@point)
        return result

    # The seal bridges the body opening as one continuous band.
    gasket=Mesh()
    profile=[(.001,-.006),(.006,-.0045),(.011,-.005),(.013,-.008),
             (.010,-.016),(.010,-.033),(-.020,-.034)]
    skins=[seat(-.020,.005),seat(-.013,.0035),seat(-.005,.002)]
    gasket.rings([*skins,*(ring(loop,d,x,seal_local) for d,x in profile)],"Seal",
                 loop=True,cap=False,smooth=True)
    gasket.slots[:4*len(loop)]=["Body"]*(4*len(loop))
    gasket.slots[-2*len(loop):]=["Body"]*(2*len(loop))
    replace_mesh(seal,gasket,materials)
    seat_normals=[]
    for face in seal.data.polygons:
        material=seal.data.materials[face.material_index].name
        for i in face.loop_indices:
            current=Vector(seal.data.corner_normals[i].vector)
            if material.endswith("_Body"):
                normal=(seal_local.to_3x3()@Vector((side,0,.382))).normalized()
                current=normal if normal.dot(face.normal)>0 else -normal
            seat_normals.append(current)
    seal.data.normals_split_custom_set(seat_normals)

    # A shared contour seats the glass behind the inner lip around the entire opening.
    edge=offset_loop(loop,.005)
    center=sum(edge,Vector((0,0)))/len(edge)
    points,faces=[],[]
    count=len(edge)
    for back in (False,True):
        depth=-.0145 if back else -.0085
        base=len(points)
        for factor in (.30,.68,1):
            relief=depth+(.0014*(1-factor*factor) if not back else 0)
            points.extend(glass_local@glazing_point(center.lerp(p,factor),side,relief) for p in edge)
        faces.extend(tuple(base+i for i in face) for face in walls(count,3))
        tip=len(points)
        points.append(glass_local@glazing_point(center,side,depth+(.0014 if not back else 0)))
        faces.extend((tip,base+i,base+(i+1)%count) for i in range(count))
    a,b=2*count,5*count+1
    faces.extend((a+i,a+(i+1)%count,b+(i+1)%count,b+i) for i in range(count))
    pane=Mesh()
    pane.add(points,faces,"Glass",smooth=True)
    replace_mesh(glass,pane,materials)
    to_world=glass.matrix_world
    loops=[]
    for loop in glass.data.loops:
        p=to_world@glass.data.vertices[loop.vertex_index].co
        slope=.028*smoothstep((-.685-p.y)/.070)
        normal=(glass_local.to_3x3()@Vector((side,-slope,.382))).normalized()
        current=Vector(glass.data.corner_normals[loop.index].vector)
        dot=normal.dot(current)
        loops.append(normal if dot>.25 else -normal if dot<-.25 else current)
    glass.data.normals_split_custom_set(loops)
    return seal,glass


def fit_top_rail(tag,side):
    rail=bpy.data.objects[f"Roof_Side_Rail_{tag}"]
    mesh=rail.data
    # The authoring rail is a six-column surface with an inboard flange around its perimeter.
    rows,remainder=divmod(len(mesh.vertices)-8,8)
    if remainder or rows<10:
        raise ValueError(f"Unexpected roof rail topology on {rail.name}")
    changes={}
    for r in range(rows):
        inner=mesh.vertices[r*6].co.copy()
        if HEADER_HEIGHT[0][0] < inner.y < HEADER_HEIGHT[-1][0]:
            z,=interpolate(HEADER_HEIGHT,inner.y)
            delta=z-inner.z
            for i in range(6):
                v=mesh.vertices[r*6+i].co
                weight=(1-i/5)**2
                displacement=Vector((-side*.382*delta*weight,0,delta*weight))
                changes[tuple(round(n,6) for n in v)]=displacement
                v+=displacement
    backing=Vector((-side*.017,0,-.007))
    for vertex in list(mesh.vertices)[rows*6:]:
        key=tuple(round(n,6) for n in vertex.co-backing)
        if key in changes:
            vertex.co+=changes[key]
    mesh.update()
    return rail


def fit_center_pillar(tag,side,materials):
    pillar=bpy.data.objects[f"B_Pillar_{tag}"]
    local=pillar.matrix_world.inverted()
    rows=[]
    for t in (0,.20,.54,.83,1):
        y_front=-.514+.008*t
        y_rear=-.576-.001*t
        points=[]
        for across in (0,.20,.5,.80,1):
            y=y_front+(y_rear-y_front)*across
            top,=interpolate(HEADER_HEIGHT,y)
            z=.948+(top+.010-.948)*t
            relief=-.0075+.0055*math.sin(math.pi*across)-.004*t**5
            points.append(local@glazing_point((y,z),side,relief))
        rows.append(points)
    return replace_mesh(pillar,patch(rows,"Seal",(-side*.014,0,0),closed=True,smooth=True),materials)


def tuck_rear_joint(tag):
    heel=bpy.data.objects[f"C_Pillar_Heel_{tag}"]
    # The tail of the return lands below the deck shoulder instead of leaving a raised sliver.
    for vertex in heel.data.vertices:
        t=max(0,min(1,(-vertex.co.y-1.437)/.042))
        vertex.co.z-=.014*t*t
    heel.data.update()
    return heel


def blend_c_pillar(tag):
    rail=bpy.data.objects[f"Roof_Side_Rail_{tag}"]
    quarter=bpy.data.objects[f"Quarter_Belt_Cap_{tag}"]
    surface=BVHTree.FromPolygons([quarter.matrix_world@v.co for v in quarter.data.vertices],
                                 [tuple(p.vertices) for p in quarter.data.polygons])
    for vertex in rail.data.vertices:
        p=rail.matrix_world@vertex.co
        weight=smoothstep((-p.y-1.174)/.175)
        if weight:
            hit,_,_,_=surface.ray_cast(p+Vector((0,0,.160)),Vector((0,0,-1)),.28)
            if hit and p.z>hit.z:
                vertex.co.z-=weight*min(.046,p.z-hit.z+.001)
    rail.data.update()


def refine_side_glazing(materials):
    changed=[]
    for side,tag in SIDES:
        changed.append(fit_top_rail(tag,side))
        changed.append(tuck_rear_joint(tag))
        blend_c_pillar(tag)
        changed.extend(fit_window(f"Door_{tag}",DOOR_OPENING,side,materials))
        changed.extend(fit_window(f"Quarter_{tag}",QUARTER_OPENING,side,materials))
        changed.append(fit_center_pillar(tag,side,materials))
    return changed


def main():
    destination=SOURCE.with_name("Flash26_RallyCoupe_DefaultLivery.blend")
    if Path(bpy.data.filepath).resolve()!=destination:
        raise RuntimeError("Open Flash26_RallyCoupe_DefaultLivery.blend before running the glazing revision")
    root=bpy.data.objects[ASSET]
    if root.get("Side glazing fit",0)==3:
        raise RuntimeError("The side glazing revision is already applied")
    bpy.context.view_layer.update()
    mats={slot:bpy.data.materials[f"M_Flash26_{slot}"] for slot in ("Body","Seal","Glass")}
    altered=refine_side_glazing(mats)
    from texture_flash_26_rebuild import add_uvs
    add_uvs(altered)
    root["Side glazing fit"]=3
    controls=bpy.data.objects["Flash 26 Color Customizer"]
    controls.select_set(True)
    bpy.context.view_layer.objects.active=controls
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(destination))


if __name__=="__main__":
    main()
