# Pulse 27 Rally Trim

Open [Pulse 27 Rally Trim Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimPlayground.unity) and press **J** in Play Mode. Both wipers sweep continuously. Press **J** again and they finish the current cycle, return to the bottom of the windshield, and stay parked. The **Musafir Windshield Wipers** component on the visual prefab exposes the toggle key and cycle time. It animates the two modeled hinges independently of the vehicle controller. The current clear glass has no simulated dirt or rain layer.

The four outward-facing road-tire sidewalls and upward-facing spare carry curved ivory **PULSE RALLY TEAM** lettering, amber **PULSE 27** lettering, and matching accent stripes. The letters are thin meshes fitted to the existing rubber faces, with separate ink materials. They follow each wheel’s existing spin hierarchy. Their shape and materials are editable in Blender.

## Assets

- [Editable Blender copy](../../Blender/Assets/Vehicles/Pulse27/RallyTrim/Pulse27_RallyTrimVisual.blend)
- [FBX export](../../Blender/Exports/Vehicles/Pulse27_RallyTrimVisual.fbx) and [asset manifest](../../Blender/Exports/Vehicles/Pulse27_RallyTrimVisual.asset.json)
- [Drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27_RallyTrim.prefab) and [visual prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27_RallyTrimVisual.prefab)

The copied scene retains the Bump Stop Lab’s settings, including the −12 cm ride height. It uses the existing Bump Stop Lab controller and suspension rig. The source scene and its Blender and Unity assets were preserved.

## Manual and automatic transmission

The Pulse27 starts in **Manual**. In Play Mode, press **T**, click **Manual/Auto** in the driving HUD, or press the gamepad's right stick to switch modes. Manual uses **Q/E** and the shoulder buttons for forward shifts. In Automatic, throttle and ground speed select the forward gears. The existing brake and reverse controls work in either mode.

Select the Pulse27 in either playground and find **Transmission** in the vehicle controller. Set **Transmission Mode** in Edit Mode to choose the mode at startup. **Show Transmission Switch** controls the HUD button and its runtime shortcuts.

- Under **Automatic Shift Settings**, tune light- and full-throttle upshift points, the base downshift point, kickdown throttle and shift point, the gap between upshifts and downshifts, cooldown, uphill hold angle, highest allowed upshift gear, and first-gear launch speed.
- Under **Forward Gears**, use **Automatic Upshift Override** or **Automatic Downshift Override** for an individual gear. An upshift uses the current gear's powered speed ceiling. A downshift uses the lower gear's ceiling and keeps a gap from its upshift point. Zero in either override uses the shared setting.
- The powered speed ceilings follow the transfer case ratio in low range. Automatic holds the selected gear while airborne, suppresses upshifts on grades above the configured uphill angle, and prepares first gear near a stop.

## Validation

Blender 5.3.0 exported 50,413 LOD0 triangles at the original body dimensions. Both blades cleared the pane, seal, frame, and each other in 41 sampled sweep poses. [Model render](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim.png) · [Sidewall close-up](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_Sidewall.png) · [Wiper sweep](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_WiperSweep.png)

Unity 6000.6.9f1 retained all 176 imported transform paths and their local IDs after the rename. [Play Mode validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirRallyTrimValidation.cs) verified that **J** starts the wipers, holding it toggles once, and pressing it again parks both blades. The blades swept through 75° and 81°. The check also verified the five print meshes, their ink materials, wheel binding, the existing color controls, and that the copied truck drives and spins its wheels. [Unity scene capture](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim_Unity.png)

The automatic transmission test used the wheel-effects playground. Full throttle shifted from first through fifth, with the first upshift at **8.3 km/h** in normal range and **3.4 km/h** in low range. A per-gear override moved it to **5.7 km/h**. The run also verified the keyboard toggle, kickdown, the maximum gear setting, braking into first, reverse, holding gear in the air, and cresting the 28° hill. The original Pulse27 manual run and the shared Flash72 suspension regression passed in Unity Play Mode.

Blender and Unity were run from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` and `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
