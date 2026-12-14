# Pulse 27 Rally Trim setup

This pack contains five drivable Pulse 27 trucks with the same clear-glass Rally Trim model, printed tires and spare, working wipers, three cockpit mirrors, and articulated suspension.

| Livery | Unity prefab |
| --- | --- |
| Ivory / Default | [Pulse 27 Ivory Apex](Pulse27_IvoryApex.prefab) |
| Yellow | [Pulse 27 Solar Flare](Pulse27_SolarFlare.prefab) |
| Olive | [Pulse 27 Trail Ghost](Pulse27_TrailGhost.prefab) |
| Blue | [Pulse 27 Glacier Bolt](Pulse27_GlacierBolt.prefab) |
| Red | [Pulse 27 Crimson Rush](Pulse27_CrimsonRush.prefab) |

The four colored prefabs inherit Ivory Apex and apply their own livery materials, masks, and starting colors.

[Editable Blender models](../../../../../../Blender/Assets/Vehicles/Pulse27/RallyTrim) · [Shared Unity FBX](../../../Art/Models/Vehicles/Pulse27_RallyTrimVisual.fbx) · [Unity lineup](../../../../../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim_Variants.png)

## Put a player truck in a level

1. Open your level in the TezzRally Unity project. Set the road or terrain Collider GameObjects to the **RallyEnvironment** layer. They need enabled colliders with **Is Trigger** off. A flat plane with a **Mesh Collider**, or a flat cube with a **Box Collider**, is enough to start. Unity uses metres, and the truck root uses scale **1, 1, 1**.
2. Drag a **Pulse27** color prefab into the Hierarchy as a scene root. Keep its **RallyVehicle** layer and its child wheel and axle hierarchy.
3. Drag [Pulse27_LevelRig](Pulse27_LevelRig.prefab) into the scene separately. Place its root on the road where the truck should start, and rotate it so the local blue **+Z** arrow points down the road. Its **Spawn Point** child is already **0.045 m** above the rig origin. The driver spawns the truck there when Play Mode starts.
4. Select **Pulse27_LevelRig**. In **Musafir Bump Stop Lab Driver → Vehicle**, drag the truck root from the Hierarchy. **Chase Camera**, **Spawn Point**, and the preset list are already assigned in the rig.
5. Expand the rig and select **Driving Camera**. In **Musafir Inspection Camera → Target**, drag in the same truck root. **Terrain Layers** already includes **RallyEnvironment** for camera clearance. Use one enabled camera tagged **MainCamera**. If the level uses audio, keep one active **Audio Listener**. If the level already has a player camera, disable it while using the supplied one.
6. Press **Play**, click the Game view, and hold **↑** to drive. Use **R** to respawn at the current start. The HUD should show tire contacts, gear, surface name, and speed after the truck settles.

For a level that already uses the Musafir driver and camera, drop in the new truck and reassign **Vehicle** on the driver and **Target** on the camera. Keep the level’s existing starts. To add more starts, add scene Transforms and list them under the driver's **Stations**, with a label and spawn per row. Keys **1–9** select the first nine entries and **0** selects the tenth. Keep one driver assigned to your player truck. For display trucks, disable **Musafir Windshield Wipers** on their **Visual** child if you want only the player truck to respond to the wiper key.

## Drive, brake, and shift

| Keyboard | In the level |
| --- | --- |
| **↑** | Accelerate forward. |
| **↓** | Brake while moving forward. Near a stop, hold it to reverse. |
| **← / →** | Steer. |
| **B** | Apply the main brakes to all four wheels. This key overrides throttle or reverse while held. |
| **Space** | Apply the rear handbrake. With sufficient force it can lock the rear tires. Leave the center differential open for rear-only handbrake behavior. |
| **E / Q** | Shift up or down through the configured forward gears. The truck starts in first. |
| **L** | Toggle low range. It gives more pulling force at lower speed. |
| **K** | Toggle all differential locks. Use the HUD's **Front Lock**, **Rear Lock**, and **Center Lock** for individual control. |
| **P** | Cycle the driver’s assigned presets. Turn off **Customize This Vehicle** to drive with the selected preset values. |
| **R** | Respawn at the current start and apply changes to **Suspension Fit**. |

Gamepad controls use the left stick for steering, right and left triggers for throttle and brake/reverse, left and right shoulders for shifts, the west face button for the handbrake, and Start for reset. D-pad Left, Up, and Right select the first three available starts. For a hardware steering wheel, bind its centered axis under **Steering Wheel** on the controller. The default Input System binding is **Joystick → stick/x**. Use **Wheel Dead Zone** and **Invert Wheel Steering** if needed. The included driver reads the hardware steering axis, plus keyboard or gamepad controls for the rest of the truck.

## Vehicle Inspector

Select the truck root and find **Musafir Bump Stop Lab Controller**.

| Section | What it controls |
| --- | --- |
| **Vehicle and wheel rig** | Preset, **Drive Mode** for 4x4, FWD or RWD, **Ground Layers**, four wheel bindings, and the rig's physical steering limit. **Tire** selects the wheel shape and tire profile. Choose a different tire before entering Play Mode. |
| **Tire Grip** | **Forward Reverse Grip Multiplier** scales straight-line traction for all four tires on all surfaces. **1** uses the base grip. Raise it for less wheelspin and shorter straight-line slides. |
| **Suspension Fit (cm)** | **Ride Height Offset Cm** changes chassis height. **Compression Travel Cm** sets upward room independently. **Droop Travel Cm** sets downward reach. The pack starts at **−12 cm** ride height with **12.5 cm** of compression travel. Press **R** to apply fit changes during Play Mode. Check tire and axle clearance through steering and full travel after increasing either travel value. |
| **Bump Stops** | **Bump Stop Start Cm** is the remaining upward travel when the stop begins adding force. **Bump Stop Stiffness** controls how rapidly resistance rises. The defaults are **4 cm** and **155,000 N/m**. |
| **Transfer case and differentials** | Low-range start state, low-range ratio, and separate front, rear, and center lock states. |
| **Forward Gears and steering** | Adjust each gear's **Top Speed Fraction** and **Pull Multiplier**, plus shift time and engine braking. **Maximum Steering Angle** sets driver steering, subject to the wheel rig limit. **Reduce Steering With Speed**, **High Speed Steering Fraction**, and **Full Reduction At Kph** set how it decreases as speed rises. |
| **Vehicle Tuning** | Enable **Customize This Vehicle** and expand **Tuning Settings** for body mass, center of mass, weight split, spring rate, compression and rebound damping, motor and tire settings, main brake, handbrake, steering response, and downforce. **Copy Settings from Preset** replaces the custom values with that preset. |

**Brake Force** sets the strength of **B**. **Front Brake Bias** sets how much goes to the front axle. **Handbrake Force** and **Handbrake Side Grip** control **Space**. The copied tune starts at **15,500 N** main brake force and **15,000 N** handbrake force. The HUD shows per-wheel RPM, **Lock**, forward and sideways slip, travel in centimetres, and **Bump Stop** while it is adding resistance. Negative HUD travel means the wheel is compressing upward.

## Paint, glass, and wipers

1. Expand the truck root and select **Visual**. In **Vehicle Color Customizer**, change a color on that scene instance. Edit the prefab only when you want new defaults for every copy of that color.
2. **Livery** controls body paint, bonnet stripe, bonnet and roof pinstripe, roof, rear quarter, side sweep, and accent stripes. **Yellow** and **Red** also have **Nose Accents**. The earlier 2048 px atlases and paint masks supply the graphics and keep the door lettering and race number readable.
3. **Glass** controls window tint, opacity, and seals. Use the **A** slider in **Window Tint and Opacity** for opacity. The trim, wheels, and underbody groups include both bumpers, grille, tailgate insert, roof rack, cage, flares, cladding and side steps, mirrors and handles, tire sidewalls and tread, rim centers, spokes, bolts and lips, chassis and axles, suspension, skid plate, exhaust, and tow eyes. **Reset to Starting Colors** restores that livery’s palette.
4. Press **J** in Play Mode to start the windshield wipers. Press it again to finish the current wipe and park both blades. On **Visual → Musafir Windshield Wipers**, set **Toggle Key** or **Cycle Seconds** to change the control or speed. The two hinge and sweep references are already bound. This truck uses clear glass with no rain or dirt simulation.

Under **Tire Lettering**, **Show Tire Lettering** turns the print on or off. **PULSE RALLY TEAM Text** changes the upper lettering, and **PULSE 27 Text and Stripes** changes the lower lettering and matching dashes. Each control applies to all four tires and the spare on the selected truck. **Tire Sidewalls** changes the rubber beneath the print. **Reset to Starting Colors** restores the original ivory and amber lettering. **Setup and Renderer Bindings** in the customizer is for changing target slots or extending the controls.

## Camera and mirrors

- **V** switches **Orbit → Chase → Cockpit**. **C** recenters the view.
- In **Orbit**, hold **W / S** to orbit vertically and **A / D** to orbit sideways. Scroll to zoom and hold **Shift** for finer zoom. The camera checks the configured terrain layer for clearance.
- **Chase** follows behind the truck with smoothing. **Cockpit** uses the driver’s eye position with roll smoothing. Hold **A / D** in the cockpit to look toward the side mirrors. The interior and side mirrors render in Cockpit mode for the truck assigned to the active **MainCamera**. Keep its **Musafir Inspection Camera** and **Vehicle Mirrors** bindings.
- The driver's HUD has **18 / 24 / 50 / 80 / 100 mm** lens buttons for the active mode. The camera Inspector has orbit speed, follow and turn smoothing, starting distance, zoom step, chase distance, cockpit eye, and cockpit tilt.

## Ground and component checklist

| Component | What to keep or configure |
| --- | --- |
| **Rigidbody, physical axles, wheel meshes, collider proxies and skid plates** | These are already set up inside each drive prefab. The controller creates the tire contact colliders in Play Mode. Keep the vehicle scale and hinges when adding a new level. |
| **Musafir Bump Stop Lab Visuals** | Moves the visible shocks, links, hubs, and axle housings with the physics. The references are already assigned. |
| **Musafir Surface** | For a basic road or rock, add it to the same GameObject as the ground collider and assign a profile such as **Musafir_Tarmac** or **Musafir_Rock** from `Physics/SurfaceProfiles`. Without a profile, the controller uses its default hard-surface grip. |
| **Musafir Terrain Surface** | Add this to the collider GameObject for **sand, mud, wet clay, or gravel**. Select the matching asset under `Physics/OffRoad/Surfaces`. Divide the ground into separate collider objects where you want separate surface profiles. |
| **Vehicle Color Customizer**, **Vehicle Mirrors**, **Musafir Windshield Wipers** | These live on **Visual** and share the current model across the five colors. |
| **Musafir Bump Stop Lab Driver** and **Musafir Inspection Camera** | These live on **Pulse27_LevelRig**. Assign both to the same player truck in each level. |

If the truck sits still, check **Vehicle** on the driver, click Game view, and verify that the HUD shows tire contacts. If it falls through or reports **Air** on a flat road, check the ground collider, **Ground Layers** on the truck, and the Physics layer collision matrix for **RallyVehicle × RallyEnvironment**. If the camera fails to follow or the mirrors stay dark, check **Target**, the **MainCamera** tag, and **Cockpit** mode.

For use in another Unity project, export the prefab folder with **Include Dependencies**. Include the shared art, shader, tire and surface assets, and both `Scripts/Runtime/Musafir` and `Scripts/Runtime/MusafirTerrain` for the controller's script dependencies. Use a compatible **Unity 6 URP** project with the **Input System** package active. The pack was verified in **Unity 6000.6.9f1**. Unity layer masks store layer numbers. Recreate **RallyEnvironment** at layer **8** and **RallyVehicle** at **10**, or assign the equivalent layers and update both vehicle and camera masks. Keep the vehicle/environment collision pair enabled. This pack contains scene-ready prefabs for one local player. It can also supply the vehicle to your own driving input through the existing controller.
