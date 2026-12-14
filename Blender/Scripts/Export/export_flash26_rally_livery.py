"""Stage the textured Flash 26 for its separate Musafir prefab."""
import hashlib
import json
import math
import os
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import ROOT, config, digest, inspect_geometry, publish, staged_paths

ID = "Flash26_RallyLivery"
CATEGORY = "Vehicles"
SOURCE = ROOT / "Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe_DefaultLivery.blend"
MATERIALS = "Assets/TezzRally/Art/Materials/Vehicles/" + ID
MIRROR = "Assets/TezzRally/Art/Materials/Vehicles/M_Flash72_Mirror.mat"


def attach(parent, name, local):
    obj = bpy.data.objects.new(name, None)
    parent.users_collection[0].objects.link(obj)
    obj.parent = parent
    obj.location = local
    return obj


def prepare_mirrors():
    for side, tag in ((-1, "L"), (1, "R"), (0, "Center")):
        obj = bpy.data.objects["Center_Mirror_Reflector" if side == 0 else f"Mirror_Insert_{tag}"]
        angle = .24 * side
        across = Vector((math.cos(angle), math.sin(angle), 0))
        depth = Vector((-math.sin(angle), math.cos(angle), 0))
        up = Vector((0, 0, 1))
        coords = [[v.co.dot(axis) for v in obj.data.vertices] for axis in (across, depth, up)]
        x0, x1 = min(coords[0]), max(coords[0])
        z0, z1 = min(coords[2]), max(coords[2])
        near = min(coords[1]) - .0006
        width, height = x1 - x0, z1 - z0
        corner = .17
        uv_points = [(corner, 0), (1-corner, 0), (1, corner), (1, 1-corner),
                     (1-corner, 1), (corner, 1), (0, 1-corner), (0, corner)]
        center=across*((x0+x1)*.5)+depth*near+up*((z0+z1)*.5)
        tilt=Quaternion()
        if side==0:
            driver_eye=Vector((-.264,-.325,1.155))
            road=Vector((0,-1,-.052)).normalized()
            aim=((driver_eye-center).normalized()+road).normalized()
            tilt=(-depth).rotation_difference(aim)
            housing=bpy.data.objects["Center_Mirror_Housing"]
            for vertex in housing.data.vertices:
                vertex.co=center+tilt@(vertex.co-center)
        def position(u, v):
            return center+tilt@(across*width*(u-.5)+up*height*(v-.5))
        mat = obj.data.materials[0]
        mesh = bpy.data.meshes.new(f"Mirror_Insert_{tag}")
        mesh.from_pydata([position(*p) for p in uv_points], [], [tuple(range(len(uv_points)))])
        mesh.materials.append(mat)
        obj.data = mesh
        obj.name = f"Mirror_Insert_{tag}"
        uv = mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            uv.data[loop.index].uv = uv_points[loop.vertex_index]
        for label, u, v in (("BL", 0, 0), ("BR", 1, 0), ("TL", 0, 1)):
            attach(obj, f"Mirror_{tag}_{label}", position(u, v))


def prepare_side_windows():
    for side in ("L","R"):
        for part in ("Door","Quarter"):
            obj=bpy.data.objects[f"{part}_{side}_Glass"]
            src=obj.data
            count,remainder=divmod(len(src.polygons),7)
            if remainder:
                raise ValueError(f"Unexpected side glazing topology on {obj.name}")
            exterior=list(src.polygons)[:count*3]
            mesh=bpy.data.meshes.new(obj.name+"_RenderPane")
            mesh.from_pydata([vertex.co for vertex in src.vertices[:count*3+1]],[],
                             [tuple(face.vertices) for face in exterior])
            mesh.materials.append(src.materials[0])
            uv=mesh.uv_layers.new(name="UVMap")
            normals=[]
            for face,old in zip(mesh.polygons,exterior):
                face.use_smooth=True
                for new_loop,old_loop in zip(face.loop_indices,old.loop_indices):
                    uv.data[new_loop].uv=src.uv_layers.active.data[old_loop].uv
                    normals.append(src.corner_normals[old_loop].vector)
            mesh.normals_split_custom_set(normals)
            obj.data=mesh


def prepare_wipers():
    for tag, angle in (("L", 66), ("R", 72)):
        pivot = bpy.data.objects[f"Wiper_{tag}_Pivot"]
        end = attach(pivot.parent, f"Wiper_{tag}_Sweep", pivot.location)
        end.rotation_mode = "QUATERNION"
        end.rotation_quaternion = pivot.rotation_quaternion @ Quaternion((0, 0, 1), math.radians(angle))


def prepare_decals(objects):
    for obj in objects:
        ink = "_SidewallPrint_" in obj.name
        rail = obj.name.startswith(("Roof_Side_Rail_","C_Pillar_Heel_"))
        if not ink and not rail and not obj.name.startswith("Livery_"):
            continue
        mesh = obj.data
        world = obj.matrix_world
        center_x = sum((world @ vertex.co).x for vertex in mesh.vertices) / len(mesh.vertices)
        outward = Vector((math.copysign(1, center_x), 0, 0)) if abs(center_x) > .30 else Vector((0, 0, 1))
        if rail:
            outward.z=.70
        axis = world.to_3x3().inverted() @ outward
        normals = [{mesh.loops[index].vertex_index: Vector(mesh.corner_normals[index].vector)
                    for index in face.loop_indices} for face in mesh.polygons]
        for face in mesh.polygons:
            if face.normal.dot(axis) < 0 and (not rail or face.use_smooth):
                face.flip()
        fitted = [Vector()] * len(mesh.loops)
        for face in mesh.polygons:
            for index in face.loop_indices:
                normal = normals[face.index][mesh.loops[index].vertex_index]
                fitted[index] = normal if normal.dot(face.normal) >= 0 else -normal
        mesh.normals_split_custom_set(fitted)
        if not rail:
            for vertex in mesh.vertices:
                vertex.co += axis * (.0005 if ink else .0008)
        mesh.update()


def to_srgb(component):
    return 12.92*component if component <= .0031308 else 1.055*component**(1/2.4)-.055


def material_slot(name):
    mat = bpy.data.materials[name]
    shader = mat.node_tree.nodes.get("Principled BSDF")
    rgba = mat.diffuse_color
    color = [to_srgb(channel) for channel in rgba[:3]] + [rgba[3]]
    material_path = MIRROR if name == "M_Flash26_Mirror" else f"{MATERIALS}/{name}.mat"
    return {
        "slot": name,
        "baseColor": "#" + "".join(f"{round(max(0,min(1,c))*255):02X}" for c in color),
        "unityMaterialPath": material_path,
        "finish": {"surface":"Transparent" if rgba[3] < .999 else "Opaque",
                   "smoothness":1-shader.inputs["Roughness"].default_value,
                   "metallic":shader.inputs["Metallic"].default_value,
                   "emission":shader.inputs["Emission Strength"].default_value},
    }


def main():
    input_path=Path(os.environ.get("FLASH26_EXPORT_INPUT",str(SOURCE))).resolve()
    scratch=os.environ.get("FLASH26_EXPORT_STAGE")
    if Path(bpy.data.filepath).resolve() != input_path or bpy.data.is_dirty:
        raise RuntimeError("Open the saved default Flash 26 livery before exporting.")
    if bpy.data.objects["Flash26_RallyCoupe_Rebuild"].get("Side glazing fit") != 3:
        raise RuntimeError("Expected the reviewed side-glazing revision.")
    prepare_mirrors()
    prepare_side_windows()
    prepare_wipers()
    bpy.context.view_layer.update()
    group = bpy.data.collections["Flash26_RallyCoupe_Rebuild"]
    objects = sorted(group.all_objects,key=lambda obj:obj.name)
    prepare_decals(objects)
    size, triangles, slots = inspect_geometry(objects,True)
    settings = config("export")
    manifest = {
        "schemaVersion":settings["manifestSchema"],
        "assetId":ID,"assetName":"Flash 26 Rally Coupe — Updated Livery","category":CATEGORY,
        "sourceBlenderFile":SOURCE.relative_to(ROOT).as_posix(),
        "references":[{"file":"References/Images/Models/Flash 26 Orthographic and Detail Reference.png",
                       "rowAndApproximateX":"Flash 26 default livery"}],
        "exportedFile":f"{settings['exportRoot']}/{CATEGORY}/{ID}.fbx",
        "unityModelPath":f"{settings['unityModelRoot']}/{CATEGORY}/{ID}.fbx",
        "unityPrefabPath":f"{settings['unityPrefabRoot']}/{CATEGORY}/{ID}.prefab",
        "blenderDimensions":dict(zip("xyz",size)),
        "unityDimensions":dict(zip("xyz",(size.x,size.z,size.y))),
        "triangleCount":triangles,"requireUv":True,
        "materials":[material_slot(name) for name in slots],"textureDependencies":[],"lodScreenHeights":[],
        "physics":{"classification":"Decorative","collider":"None"},
        "generationStatus":"Exported","validationStatus":"Blender geometry checked",
        "inputSha256":hashlib.sha256((digest(input_path)+digest(Path(__file__))).encode()).hexdigest(),
    }
    with tempfile.TemporaryDirectory(prefix="flash26-export-") as temp:
        fbx=Path(temp)/f"{ID}.fbx"
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        result=bpy.ops.export_scene.fbx(
            filepath=str(fbx),use_selection=True,object_types={"MESH","EMPTY"},
            global_scale=settings["globalScale"],apply_unit_scale=True,apply_scale_options=settings["unitScale"],
            axis_forward=settings["axisForward"],axis_up=settings["axisUp"],bake_space_transform=settings["bakeSpaceTransform"],
            use_mesh_modifiers=True,mesh_smooth_type="FACE",use_triangles=True,bake_anim=False,path_mode="STRIP")
        if result!={"FINISHED"}:
            raise RuntimeError(result)
        manifest["fbxSha256"]=digest(fbx)
        metadata=fbx.with_suffix(".asset.json")
        metadata.write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")
        destinations=[Path(scratch)/fbx.name] if scratch else staged_paths(manifest,True)
        replace="--replace" in sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else False
        for destination in destinations:
            publish(fbx,destination,replace)
            publish(metadata,destination.with_suffix(".asset.json"),replace)
    print(f"TEZZ exported {ID}: {triangles} triangles, {len(slots)} material slots, dimensions {tuple(size)}")


if __name__=="__main__":
    main()
