"""Apply the default Flash 26 livery to a copy of the current modeling source."""
import math
import os
import sys
from pathlib import Path

import bpy
from mathutils import Vector

SCRIPT = Path(__file__).resolve()
sys.path.insert(0, str(SCRIPT.parent))
from create_flash_26 import PALETTE, material, stamp_wheel
from create_flash_26_rebuild import ASSET, SOURCE, AXLES, SIDES
from create_flash_72 import Mesh, collection, empty, radial
from refine_flash_26_side_glazing import refine_side_glazing

OUTPUT = SOURCE.with_name("Flash26_RallyCoupe_DefaultLivery.blend")
FONT_DIR = Path("/System/Library/Fonts/Supplemental")
COLORS = {
    "Body": "#E9DCCB", "Bonnet_Stripe": "#114A9B", "Roof_Stripe": "#114A9B",
    "Side_Stripe": "#114A9B", "Pinstripe": "#FF7A00", "Rocker_Paint": "#FF7A00",
    "Rear_Panel": "#FF7A00", "Nose_Paint": "#FF7A00", "Roundel_Edge": "#F06A13",
    "Roundel": "#F2E5D6", "Numbers": "#18243D", "Team_Mark": "#D75D13",
    "Mirror_Housing": "#FF7A00", "Spoiler": "#E9DCCB",
    "Front_Bumper": "#3A3A3F", "Rear_Bumper": "#3A3A3F",
    "Flare": "#343742", "Glass": "#596B89",
    "Ink_Orange": "#FF8A29",
}
EXTRA = {
    "Brake_Caliper": ("#BD572F", .48, .16),
    "Wiper": ("#242731", .56, .04),
    "Rear_Deck_Stripe": ("#114A9B", .36, .09),
}


def rectangle(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def disc(x, y, radius):
    return [(x+radius*math.cos(i*math.tau/64), y+radius*math.sin(i*math.tau/64))
            for i in range(64)]


def clip(subject, boundary):
    for a,b in zip(boundary,boundary[1:]+boundary[:1]):
        if not subject:
            break
        next_points=[]
        edge=b-a
        for p,q in zip(subject,subject[1:]+subject[:1]):
            dp,dq=edge.cross(p-a),edge.cross(q-a)
            if (dp<0)!=(dq<0):
                next_points.append(p.lerp(q,dp/(dp-dq)))
            if dq>=0:
                next_points.append(q)
        subject=next_points
    return subject


def bounds(points):
    return tuple(min(p[i] for p in points) for i in range(2)),tuple(max(p[i] for p in points) for i in range(2))


def overlap(a,b):
    return all(a[0][i]<=b[1][i] and b[0][i]<=a[1][i] for i in range(2))


def split_polygon(points,a,b):
    axis=b-a
    inside,outside=[],[]
    for p,q in zip(points,points[1:]+points[:1]):
        d,e=axis.cross(p-a),axis.cross(q-a)
        if (d>=0)!=(e>=0):
            joint=p.lerp(q,d/(d-e))
            inside.append(joint)
            outside.append(joint)
        (inside if e>=0 else outside).append(q)
    return inside,outside


def inlay_paint(obj, regions, materials):
    """Cut the body triangles at paint boundaries so paint and shell share one surface."""
    source=obj.data
    source.calc_loop_triangles()
    world=obj.matrix_world
    local=world.inverted()
    masks=[([Vector(p) for p in poly],bounds(poly),material) for poly,material in regions]
    shape=Mesh()
    smooth_normals=[]
    for tri in source.loop_triangles:
        face=source.polygons[tri.polygon_index]
        original=source.materials[face.material_index].name.removeprefix("M_Flash26_")
        points=[world@source.vertices[i].co for i in tri.vertices]
        yz=[Vector((p.y,p.z)) for p in points]
        a,b=yz[1]-yz[0],yz[2]-yz[0]
        determinant=a.cross(b)
        normals=[Vector(source.corner_normals[index].vector) for index in tri.loops]
        if not face.use_smooth or abs(determinant)<1e-9:
            shape.add([local@p for p in points],[(0,1,2)],original,face.use_smooth)
            smooth_normals.extend(normals)
            continue
        fragments=[(yz,original)]
        for boundary,limits,paint in masks:
            result=[]
            for polygon,old in fragments:
                if not overlap(bounds(polygon),limits):
                    result.append((polygon,old))
                    continue
                for start,end in zip(boundary,boundary[1:]+boundary[:1]):
                    polygon,remainder=split_polygon(polygon,start,end)
                    if len(remainder)>=3:
                        result.append((remainder,old))
                    if len(polygon)<3:
                        break
                if len(polygon)>=3:
                    result.append((polygon,paint))
            fragments=result
        for polygon,slot in fragments:
            indices=[(0,i,i+1) for i in range(1,len(polygon)-1)
                     if abs((polygon[i]-polygon[0]).cross(polygon[i+1]-polygon[0]))>1e-11]
            if not indices:
                continue
            positioned=[]
            fitted=[]
            for p in polygon:
                delta=p-yz[0]
                v,w=delta.cross(b)/determinant,a.cross(delta)/determinant
                u=1-v-w
                positioned.append(local@(points[0]*u+points[1]*v+points[2]*w))
                fitted.append((normals[0]*u+normals[1]*v+normals[2]*w).normalized())
            shape.add(positioned,indices,slot,smooth=True)
            smooth_normals.extend(fitted)

    mesh=bpy.data.meshes.new(obj.name+"_Inlaid")
    mesh.from_pydata(shape.points,[],shape.faces)
    slot_names=list(dict.fromkeys(shape.slots))
    for slot in slot_names:
        mesh.materials.append(materials[slot])
    for face,slot,smooth in zip(mesh.polygons,shape.slots,shape.smooth,strict=True):
        face.material_index=slot_names.index(slot)
        face.use_smooth=smooth
    obj.data=mesh
    loops=[Vector()]*len(obj.data.loops)
    for face in obj.data.polygons:
        for index in face.loop_indices:
            normal=smooth_normals[obj.data.loops[index].vertex_index]
            loops[index]=normal if normal.dot(face.normal)>0 else -normal
    obj.data.normals_split_custom_set(loops)
    name=source.name
    if not source.users:
        bpy.data.meshes.remove(source)
    obj.data.name=name


def glyphs(body, font, width, height, origin, angle=0):
    curve=bpy.data.curves.new("Livery lettering source","FONT")
    curve.body,curve.font,curve.resolution_u=body,font,4
    obj=bpy.data.objects.new("Livery text conversion",curve)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.update()
    obj_eval=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh=obj_eval.to_mesh()
    mesh.calc_loop_triangles()
    xy=[Vector((v.co.x,v.co.y)) for v in mesh.vertices]
    low,high=bounds(xy)
    c,s=math.cos(angle),math.sin(angle)
    points=[]
    for point in xy:
        x=((point.x-low[0])/(high[0]-low[0])-.5)*width
        y=((point.y-low[1])/(high[1]-low[1])-.5)*height
        points.append((origin[0]+x*c-y*s,origin[1]+x*s+y*c))
    result=[[points[i] for i in triangle.vertices] for triangle in mesh.loop_triangles if triangle.area>1e-10]
    obj_eval.to_mesh_clear()
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.curves.remove(curve)
    return result


def decal(name, target, polygons, slot, layer, group, materials, side=None):
    """Intersect paint masks with each source triangle and lift the result along its projection axis."""
    mesh=target.data
    mesh.calc_loop_triangles()
    coord=(1,2) if side else (0,1)
    axis=0 if side else 2
    masks=[([Vector(p) for p in poly],bounds(poly)) for poly in polygons]
    shape=Mesh()
    smooth_normals=[]
    to_world=target.matrix_world
    parent=target.parent
    to_local=parent.matrix_world.inverted()
    normal_space=(to_local@to_world).to_3x3()
    framed=target.name.endswith("_Frame")
    for tri in mesh.loop_triangles:
        face=mesh.polygons[tri.polygon_index]
        # Painted exterior faces are the smooth side of solid panels. The deck lid has only a rim backing.
        if target.name!="Rear_Deck_Lid" and not framed and not face.use_smooth:
            continue
        points=[to_world@mesh.vertices[i].co for i in tri.vertices]
        normal=(points[1]-points[0]).cross(points[2]-points[0])
        direction=normal.normalized()[axis]
        if abs(direction)<.15 or (framed and direction<0):
            continue
        projected=[Vector((p[coord[0]],p[coord[1]])) for p in points]
        first,second=projected[1]-projected[0],projected[2]-projected[0]
        determinant=first.cross(second)
        boundary=projected if determinant>0 else projected[::-1]
        surface_bounds=bounds(boundary)
        normals=[normal_space@mesh.corner_normals[i].vector for i in tri.loops]
        for poly,limits in masks:
            if not overlap(limits,surface_bounds):
                continue
            cut=clip(poly,boundary)
            points_3d=[]
            projected_normals=[]
            for p in cut:
                world=Vector()
                world[coord[0]],world[coord[1]]=p
                world[axis]=points[0][axis]-sum(normal[i]*(world[i]-points[0][i]) for i in coord)/normal[axis]
                world[axis]+=layer*(side or 1)
                points_3d.append(to_local@world)
                delta=p-projected[0]
                a,b=delta.cross(second)/determinant,first.cross(delta)/determinant
                projected_normals.append((normals[0]*(1-a-b)+normals[1]*a+normals[2]*b).normalized())
            triangles=[(0,i,i+1) for i in range(1,len(cut)-1)
                       if abs((cut[i]-cut[0]).cross(cut[i+1]-cut[0]))>1e-11]
            if triangles:
                shape.add(points_3d,triangles,slot,smooth=True)
                smooth_normals.extend(projected_normals)
    if not shape.faces:
        return None
    obj=shape.build(name,group,parent,materials)
    loops=[Vector() for _ in obj.data.loops]
    for face in obj.data.polygons:
        for index in face.loop_indices:
            n=smooth_normals[obj.data.loops[index].vertex_index]
            loops[index]=n if n.dot(face.normal)>=0 else -n
    obj.data.normals_split_custom_set(loops)
    uv=obj.data.uv_layers.new(name="UVMap")
    for loop in obj.data.loops:
        p=parent.matrix_world@obj.data.vertices[loop.vertex_index].co
        uv.data[loop.index].uv=((p[coord[0]]+2)/4,(p[coord[1]]+2)/4)
    return obj


def classify(obj, face):
    name=obj.name
    current=obj.data.materials[face.material_index].name.removeprefix("M_Flash26_Clay_")
    if name.startswith("Tire_"):
        center=face.center
        return "Tread" if math.hypot(center.y,center.z)>.336 else "Tire"
    if name.startswith("Rim_5_Spoke_"):
        cutoff=max(0,len(obj.data.polygons)-62)
        return "Rim_Lip" if face.index<cutoff else "Rim_Center" if face.index<cutoff+22 else "Rim_Spokes"
    if name.startswith("Fender_Flare_"):
        return "Flare"
    if name.startswith("Front_Bumper") and current=="Trim":
        return "Front_Bumper"
    if name.startswith("Rear_Bumper") and current=="Trim":
        return "Rear_Bumper"
    if name.startswith("Rocker_"):
        return "Rocker_Paint"
    if name.startswith("Mirror_Housing"):
        return "Mirror_Housing"
    if name.startswith(("Mirror_Insert_","Center_Mirror_Reflector")):
        return "Mirror"
    if name.startswith("Spoiler_"):
        return "Spoiler"
    if name.startswith("Door_Handle_"):
        return "Handle"
    if name.endswith("_Seal"):
        return "Seal"
    if name.startswith("Wiper_"):
        return "Wiper"
    if name.startswith("Brake_Caliper_"):
        return "Brake_Caliper"
    for prefix,slot in (("Headlamp_Lens","Headlamp"),("Rally_Lamp_Lens","Rally_Lamp"),
                        ("Tail_Brake_Lens","Tail_Lamp"),("Reverse_Lens","Reverse_Lamp")):
        if name.startswith(prefix):
            return slot
    if current=="Lens":
        return "Marker_Lamp"
    if current=="Trim" and name.startswith(("Rally_","Headlamp_Bezel","Front_Grille","Tail_Light_Housing")):
        return "Grille"
    return current


def assign_materials(objs, materials):
    for obj in objs:
        slots=[classify(obj,p) for p in obj.data.polygons]
        used=list(dict.fromkeys(slots))
        obj.data.materials.clear()
        for slot in used:
            obj.data.materials.append(materials[slot])
        for face,slot in zip(obj.data.polygons,slots):
            face.material_index=used.index(slot)


def add_livery(group, materials):
    fonts={label:bpy.data.fonts.load(str(FONT_DIR/path)) for label,path in
           (("number","Arial Black.ttf"),("mark","Arial Narrow Bold Italic.ttf"),
            ("tire","DIN Condensed Bold.ttf"))}
    for target,stripe,low,high in (
        ("Hood","Bonnet_Stripe",.59,2),("Front_Apron","Bonnet_Stripe",1.70,2),
        ("Roof_Crown","Roof_Stripe",-1,.23),("Windshield_Frame","Bonnet_Stripe",.59,.72),
        ("Windshield_Frame","Roof_Stripe",.12,.26),("Windshield_Cowl","Bonnet_Stripe",.59,.72),
        ("Backlight_Frame","Roof_Stripe",-.94,-.74),("Backlight_Frame","Rear_Deck_Stripe",-1.51,-1.32),
        ("Backlight_Deck_Rail","Rear_Deck_Stripe",-1.54,-1.30),("Rear_Deck_Lid","Rear_Deck_Stripe",-2,-1.4),
    ):
        for name,slot,width,level in (("Wide_Stripe",stripe,.276,.00056),("Center_Stripe","Pinstripe",.038,.00112)):
            decal(f"Livery_{target}_{stripe}_{name}",bpy.data.objects[target],
                  [rectangle(-width,low,width,high)],slot,level,group,materials)

    for side,tag in SIDES:
        door=bpy.data.objects[f"Door_{tag}"]
        fender=bpy.data.objects[f"Front_Fender_Side_{tag}"]
        quarter=bpy.data.objects[f"Rear_Quarter_Side_{tag}"]
        side_band=[(-.914,.586),(.732,.615),(.751,.701),(-.893,.749)]
        lower=[(-.880,.315),(.782,.315),(.800,.398),(-.830,.426)]
        base_regions=[(side_band,"Side_Stripe"),(lower,"Rocker_Paint")]
        rear_kickup=[(-1.689,.336),(-.729,.331),(-.645,.429),(-1.665,.441)]
        front_kickup=[(1.443,.340),(1.901,.354),(1.909,.421),(1.526,.428)]
        center=(-.247,.653)
        for label,radius,slot,level in (("Border",.211,"Roundel_Edge",.00132),
                                       ("Ivory",.183,"Roundel",.00189)):
            decal(f"Livery_Roundel_{tag}_{label}",door,[disc(*center,radius)],slot,level,group,materials,side)
        # The side opposite the driver uses mirrored geometry with upright, readable text.
        for label,body,width,height,pos,font,slot,level in (
            ("Number","26",.258,.235,center,"number","Numbers",.00253),
            ("Team","FLASH 26",.395,.078,(.345,.527),"mark","Team_Mark",.00132),
        ):
            local=glyphs(body,fonts[font],width,height,(pos[0]*side,pos[1]))
            words=[[(x*side,z) for x,z in poly] for poly in local]
            decal(f"Livery_{label}_{tag}",door,words,slot,level,group,materials,side)
        inlay_paint(door,base_regions,materials)
        inlay_paint(fender,[*base_regions,(front_kickup,"Nose_Paint")],materials)
        inlay_paint(quarter,[*base_regions,(rear_kickup,"Rear_Panel")],materials)
        for axle,_ in AXLES:
            name=f"{axle}_{tag}"
            wheel=bpy.data.objects[f"Wheel_{name}"]
            tire=bpy.data.objects[f"Tire_{name}"]
            stamp_wheel(tire,side,axle,tag,
                        lambda label,mesh,parent:mesh.build(label,group,parent,materials),
                        wheel,fonts["tire"])
            bolts=Mesh()
            for i in range(5):
                a=i*math.tau/5
                radial("X",(0,.034*math.sin(a),.034*math.cos(a)),
                       [(side*.083,.006),(side*.096,.008),(side*.101,.007)],6,"Rim_Bolts",bolts)
            bolts.build(f"Rim_Lug_Bolts_{name}",group,wheel,materials)


def add_uvs(objects):
    missing=[obj for obj in objects if not obj.data.uv_layers]
    if not missing:
        return
    bpy.ops.object.select_all(action="DESELECT")
    for obj in missing:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=missing[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(67),island_margin=.012)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.select_all(action="DESELECT")


def create_color_controls(scene, materials, livery):
    group=collection("MODEL_CONTROLS",scene.collection)
    controls=empty("Flash 26 Color Customizer",group,size=.06)
    controls.hide_render=True

    def animate(target,path,index,key,component=None,invert=False):
        fcurve=target.driver_add(path,index) if index is not None else target.driver_add(path)
        driver=fcurve.driver
        driver.type="SCRIPTED"
        variable=driver.variables.new()
        variable.name="setting"
        variable.type="SINGLE_PROP"
        variable.targets[0].id=controls
        attribute=f'["{key}"]'
        variable.targets[0].data_path=attribute if component is None else f"{attribute}[{component}]"
        driver.expression="1-setting" if invert else "setting"

    swatches={"Body":"Body Paint","Bonnet_Stripe":"Bonnet Stripe","Pinstripe":"Center Pinstripe",
              "Roof_Stripe":"Roof Stripe","Rear_Deck_Stripe":"Rear Deck Stripe",
              "Rim_Lip":"Rim Lips","Numbers":"Race Number","Team_Mark":"FLASH Door Mark",
              "Ink_Ivory":"Ivory Tire Lettering","Ink_Orange":"Orange Tire Lettering"}
    for slot,mat in materials.items():
        if not mat.users:
            continue
        key=swatches.get(slot,slot.replace("_"," ").title())
        rgb=list(mat.diffuse_color[:3])
        controls[key]=rgb
        controls.id_properties_ui(key).update(subtype="COLOR",min=0,max=1,default=rgb)
        shader=mat.node_tree.nodes["Principled BSDF"]
        for dim in range(3):
            animate(mat,"diffuse_color",dim,key,dim)
            animate(shader.inputs["Base Color"],"default_value",dim,key,dim)
            if shader.inputs["Emission Strength"].default_value>0:
                animate(shader.inputs["Emission Color"],"default_value",dim,key,dim)

    controls["Window Opacity"]=.66
    controls.id_properties_ui("Window Opacity").update(min=0,max=1,default=.66)
    animate(materials["Glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"],"default_value",None,"Window Opacity")
    animate(materials["Glass"],"diffuse_color",3,"Window Opacity")
    controls["Show Tire Lettering"]=True
    for obj in livery.objects:
        if "_SidewallPrint_" in obj.name:
            animate(obj,"hide_render",None,"Show Tire Lettering",invert=True)
            animate(obj,"hide_viewport",None,"Show Tire Lettering",invert=True)
    return controls


def main():
    bpy.ops.wm.open_mainfile(filepath=os.environ.get("FLASH26_MODEL_INPUT",str(SOURCE)))
    scene=bpy.context.scene
    scene.name="Flash 26 • Default Rally Livery"
    group=bpy.data.collections[ASSET]
    materials={}
    for slot,spec in (PALETTE|EXTRA).items():
        materials[slot]=material(slot,(COLORS.get(slot,spec[0]),*spec[1:]))
    glass=materials["Glass"]
    glass.diffuse_color=(*glass.diffuse_color[:3],.66)
    glass.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value=.66
    bpy.context.view_layer.update()
    original=[obj for obj in group.all_objects if obj.type=="MESH"]
    assign_materials(original,materials)
    refine_side_glazing(materials)
    livery=collection("07_Default_Rally_Livery",group)
    add_livery(livery,materials)
    add_uvs([obj for obj in group.all_objects if obj.type=="MESH"])
    for mat in list(bpy.data.materials):
        if mat.name.startswith("M_Flash26_Clay_") and mat.users==0:
            bpy.data.materials.remove(mat)
    root=bpy.data.objects[ASSET]
    root["This file"]="Default ivory, rally blue and orange livery. Modular material zones."
    root["Source model"]=SOURCE.name
    root["Side glazing fit"]=3
    controls=create_color_controls(scene,materials,livery)
    controls.select_set(True)
    bpy.context.view_layer.objects.active=controls
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=="PROPERTIES":
                area.spaces.active.context="OBJECT"
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=os.environ.get("FLASH26_LIVERY_OUTPUT",str(OUTPUT)),relative_remap=False)


if __name__=="__main__":
    main()
