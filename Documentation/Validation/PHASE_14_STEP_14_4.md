# 14.4 Off-road buggy validation

Delivered on 10 December 2026. Planned and completed ID is `Vehicle_OffroadBuggy_01`. No asset IDs are pending for this request. The reference is vehicle 11 in row 3, column 1 of the off-road collection. Its blue fenders, striped cream body, oversized tires, roof rack, seven forward lamps and gold perforated skid plate drove the design. The sheet shows a single front three-quarter view. The rear deck and lamps, interior, suspension and exhaust are original interpretations.

The [later Blender modeling refinement](OFFROAD_BUGGY_MODELING_REFINEMENT.md) has its own source and evidence. The Unity results below describe the original version.

## Deliverables

| Artifact | Workspace path |
|---|---|
| Editable Blender source | [Vehicle_OffroadBuggy_01.blend](../../Blender/Assets/Vehicles/OffroadBuggy/Vehicle_OffroadBuggy_01.blend) |
| 1024 × 1024 sRGB livery | [Authoring atlas](../../Blender/Textures/Vehicles/T_OffroadBuggy_Livery.png) · [Unity atlas](../../TezzRally/Assets/TezzRally/Art/Textures/Vehicles/T_OffroadBuggy_Livery.png) |
| Export | [FBX](../../Blender/Exports/Vehicles/Vehicle_OffroadBuggy_01.fbx) · [Manifest](../../Blender/Exports/Vehicles/Vehicle_OffroadBuggy_01.asset.json) |
| Staged import | [Unity FBX](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_OffroadBuggy_01.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_OffroadBuggy_01.asset.json) |
| Unity prefab and scene | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_OffroadBuggy_01.prefab) · [Vehicle showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vehicles/OffroadBuggyShowcase.unity) |
| Blender renders | [Front](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Front.png) · [Rear](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Rear.png) · [Doors open](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Cabin.png) · [Elevated](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Elevated.png) · [Underbody](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Underbody.png) · [LOD1](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_LOD1.png) |
| Unity renders | [Front](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Unity_Front.png) · [Rear](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Unity_Rear.png) · [Elevated](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Unity_Elevated.png) · [LOD1](../../Blender/Renders/Vehicles/Vehicle_OffroadBuggy_01_Unity_LOD1.png) |

## Geometry and interchange

| Level | Blender triangles | Unity triangles | Unity renderers | Screen-relative height |
|---|---:|---:|---:|---:|
| LOD0 | 12,478 | 12,478 | 66 | At least 20% |
| LOD1 | 5,598 | 5,598 | 65 | 2.2% to below 20% |

The visual bounds are 2.662 m wide, 2.551 m high and 4.225 m long. Reopened the source file and checked the editable collections, atlas link, finite UVs and normals, degenerate and duplicate faces, axle centers, door origins and four hidden box proxies. The export preflight measured evaluated LOD0 geometry. Export and Unity copies match byte for byte. The Unity import retained metre scale, signed axle positions, all LOD triangles, normals, UVs and all 17 URP Lit material slots. LOD1 drops individual tread blocks, coil detail, wipers and skid-plate perforations while retaining the wheels, transparent windows and lit silhouette. Inspected the Blender and Unity renders from the front, rear and elevated viewpoints, including a forced Unity LOD1 view. Refined pillar gaps, rear rack supports, the livery and skid-plate visibility after the first front render.

## Physics and Unity setup

- One 940 kg root Rigidbody uses the `RallyVehicle` layer and four body boxes. Each 0.495 m-radius WheelCollider under `Collision/WheelColliders` has a matching `Wheel_*` visual pivot under `Visual`. Front and rear axles are 2.31 m apart. The left and right door hinges each own their panel, frame and glass for both LODs. Unity aligns the pivots to Y-up without moving the meshes.
- Use the wheel colliders with a vehicle controller and apply their `GetWorldPose` to the matching visual pivots. In the isolated Unity Play Mode trial, all four tires grounded, rear-wheel torque moved the buggy 3.60 m forward, and the test applied the steered front-wheel pose. Controller and input code are outside this asset request.
- Each window uses alpha-blended URP Lit glass. The three roof lamps, two main headlights, two bumper lamps, rear lamps and markers use emissive lens materials. The seven forward beams under `LightSockets` are disabled by default and can be enabled independently. The rear and marker lenses can be controlled through their separate materials and renderers.
- The first Unity import exposed Blender's empty-axis rotation on the wheel pivots. The prefab corrects wheel and hinge axes while maintaining child mesh poses. The first physics trial exposed the missing built-in Vehicles module because Unity stripped WheelColliders in Play Mode despite presenting them in Edit Mode. Added `com.unity.modules.vehicles` 1.0.0 and retested successfully.
- The final physics run reported a Unity Quick Search startup indexing exception inside the batch editor. The vehicle check ran to completion and exited successfully. Metal-rendered previews came from the isolated editor. Player builds and device performance were outside the validation scope.
- The Phase 0 pipeline regression check rebuilt the existing axis-gauge fixture and verified its signed orientation, UVs, normals, materials, dynamic box, static capsule and five lighting profiles in the isolated project.

## Environment

Blender 5.3.0 at `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Unity 6000.6.9f1 at `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`, with URP 17.6.0 and the Desktop quality profile for the Metal renders. The sandbox initially blocked the Unity license service, so Unity checks ran in an isolated copy using the installed editor license. The verified prefab, scene, materials and their metadata were copied into the workspace after checking for local changes. The reference sheet was read-only and no earlier vehicle assets occupied these paths.
