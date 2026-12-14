# Pulse 27 Rally Trim

Open [Pulse 27 Rally Trim Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimPlayground.unity) and press **J** in Play Mode. Both wipers sweep continuously. Press **J** again and they finish the current cycle, return to the bottom of the windshield, and stay parked. The **Musafir Windshield Wipers** component on the visual prefab exposes the toggle key and cycle time. It animates the two modeled hinges independently of the vehicle controller. The current clear glass has no simulated dirt or rain layer.

The four outward-facing road-tire sidewalls and upward-facing spare carry curved ivory **PULSE RALLY TEAM** lettering, amber **PULSE 27** lettering, and matching accent stripes. The letters are thin meshes fitted to the existing rubber faces, with separate ink materials. They follow each wheel’s existing spin hierarchy. Their shape and materials are editable in Blender.

## Assets

- [Editable Blender copy](../../Blender/Assets/Vehicles/Pulse27/RallyTrim/Pulse27_RallyTrimVisual.blend)
- [FBX export](../../Blender/Exports/Vehicles/Pulse27_RallyTrimVisual.fbx) and [asset manifest](../../Blender/Exports/Vehicles/Pulse27_RallyTrimVisual.asset.json)
- [Drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27_RallyTrim.prefab) and [visual prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27_RallyTrimVisual.prefab)

The copied scene retains the Bump Stop Lab’s settings, including the −12 cm ride height. It uses the existing Bump Stop Lab controller and suspension rig. The source scene and its Blender and Unity assets were preserved.

## Validation

Blender 5.3.0 exported 50,413 LOD0 triangles at the original body dimensions. Both blades cleared the pane, seal, frame, and each other in 41 sampled sweep poses. [Model render](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim.png) · [Sidewall close-up](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_Sidewall.png) · [Wiper sweep](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_WiperSweep.png)

Unity 6000.6.9f1 retained all 176 imported transform paths and their local IDs after the rename. [Play Mode validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirRallyTrimValidation.cs) verified that **J** starts the wipers, holding it toggles once, and pressing it again parks both blades. The blades swept through 75° and 81°. The check also verified the five print meshes, their ink materials, wheel binding, the existing color controls, and that the copied truck drives and spins its wheels. [Unity scene capture](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim_Unity.png)

Blender and Unity were run from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` and `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
