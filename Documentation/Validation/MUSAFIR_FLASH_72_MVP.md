# Musafir Flash 72 rally MVP

[Open the Unity test scene](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirRallyMVP.unity) and enter Play Mode. The first station is tarmac. Select sand or rock with the lane buttons or keys 1–3. The scene uses the separate [Flash 72 Musafir Rally prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_MusafirRally.prefab), with the approved default livery nested for visuals. The Flash 72 color showcase, all five color prefabs, and their metadata retained their checksums.

| Action | Keyboard | Gamepad |
|---|---|---|
| Accelerate and steer | Up, Left and Right arrows | Left stick and right trigger |
| Brake or reverse | Down Arrow | Left trigger |
| Orbit the camera up toward overhead | Hold W | |
| Orbit the camera down toward chase height | Hold S | |
| Orbit the camera left or right | Hold A or D | |
| Next preset | P or **Next preset** on the HUD | |
| Handbrake | Space | West face button |
| Choose tarmac, sand or rock | 1, 2 or 3 | D-pad left, up or right |
| Reset at the selected station | R | Start |

## Presets

Flash 72 starts with the Rally preset. To compare tunes, use **Next preset** or P in the test scene. Each change resets the car at the selected station. To choose a starting tune for another vehicle, assign an asset to **Preset** on its **Musafir Vehicle Controller**. A model still needs its own wheel mounts, wheel dimensions, and chassis colliders.

Enable **Customize This Vehicle** on **Musafir Vehicle Controller** to edit a local tune. The first enable copies the selected preset. Expand **Tuning Settings** to edit body mass, center of mass, front weight, suspension, motor and tire settings, brakes, steering, and aero. The local values take effect on the next physics update. Use Edit Mode to save them to the scene or prefab. **Copy Settings from Preset** reloads the current preset into the local fields. Disabling customization resumes the selected preset and retains the local settings for later use.

The controller's **Drive Mode** Inspector dropdown offers **Use Preset**, **4x4**, **FWD**, and **RWD**. The override is stored on the vehicle and stays selected when you cycle presets. The Rally prefab starts on **Use Preset**, which drives all four of its wheels.

| Preset | Starting tune |
|---|---|
| [Rally](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Flash72_Rally.asset) | Original Flash 72 setup with the authored driven wheels |
| [Circuit](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Circuit.asset) | Rear drive, firmer suspension, and mild downforce |
| [Formula-style](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Formula.asset) | Rear drive, short travel, stronger downforce, and reduced high-speed steering |
| [Sand / Dune](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_SandDune.asset) | All-wheel drive and longer, softer travel |
| [Off-road / Rock Crawler](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_RockCrawler.asset) | All-wheel drive, more travel, and a low speed range |
| [Explorer](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Explorer.asset) | All-wheel drive with gentler steering and acceleration |

The [Musafir Chase Camera](../../TezzRally/Assets/TezzRally/Scripts/Runtime/Musafir/MusafirChaseCamera.cs) is an independent component. The preview shows the [overhead and right orbit views](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/CameraViews.png).

## Controller and course

- The controller uses three capsule sweeps and two tread-edge sphere sweeps per tire. Suspension, damping, drive, braking, and lateral forces act on one root Rigidbody. Four frictionless convex tire hulls act as bump stops upright and follow the tire pose when the truck rolls onto its side. The hulls use speculative continuous collision detection and the chassis retains its four box colliders. [Musafir Vehicle Controller](../../TezzRally/Assets/TezzRally/Scripts/Runtime/Musafir/MusafirVehicleController.cs)
- Each wheel carries its own angular speed. The selected axle receives motor torque in the air and on the ground. Service brakes, the rear handbrake, and bearing drag slow the rotation. At ground contact, the available tire grip pulls the wheel toward rolling speed. Chassis propulsion still requires swept ground contact.
- The [Flash 72 rally preset](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Flash72_Rally.asset) configures body mass, suspension travel and damping, speed-sensitive steering, braking and drive. The [three surface profiles](../../TezzRally/Assets/TezzRally/Physics/SurfaceProfiles) supply independent grip and rolling resistance. The sand is a rigid mesh with reduced grip and higher resistance.
- The three lanes are 104 m of tarmac, 84 m of sand and a 52 m rock strip with a 1.55 m rise. Each has a static mesh collider. The rock lane adds three individually collidable stones. A chase camera and a small HUD belong to the test scene. The keyboard and gamepad adapter uses Unity Input System 1.20.1 and is separate from the physics controller. [Unity 6.6 Input System package](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem)
- The prefab reuses the validated 41,268-triangle clear-glass import, textures, and wheel pivots. Inboard chassis, front axle, steering linkage, and front suspension transforms have clearance overrides on the drivable prefab. The front tires have 55 mm of available upward travel and a 32° steering limit. Upper travel varies with the selected preset up to that cap.

## Play Mode validation

| Check | Result |
|---|---|
| Keyboard | Injected arrow keys accelerated and steered the car. W and S moved continuously through the vertical orbit while A and D moved through the horizontal orbit. Each press of P changed the preset once. |
| Drive Mode | Inspector changes selected all four, front pair, and rear pair. **Use Preset** restored the Rally setup. |
| Tuning | Live local edits changed Rigidbody mass and center of mass, suspension droop, airborne motor response, and brake response. Turning customization off restored the preset values. |
| Wheel spin | The two hanging tires reached about 494 RPM during a controlled tarmac-edge test. With all four wheels suspended, 4x4, FWD, and RWD spun the expected tires. Coast, reverse, service brakes, the rear handbrake, and the wheel meshes' actual rotation passed. |
| Presets | Cycled all six assets on the Flash 72. The five additional tunes changed the measured mass and driven axle count as configured, settled on tarmac, and accelerated. Cycling returned to Rally. |
| Tarmac | Reached 20.02 m/s in 2.6 seconds. Braked to 0.08 m/s after 2.1 seconds. |
| Sand | Reached 15.19 m/s with the same acceleration interval. Changed heading 15.3° in the steering trial. |
| Rock | Registered a swept-wheel hit on the first stone, climbed 1.55 m and reached course Z 31.03 m. |

The tire regression sampled rendered tread vertices against each terrain mesh during upright and tilted landings and rolls to both sides. Upright landings registered 0.0 cm of overlap. Maximum overlap during tilted landings was 0.6 cm. The deepest roll sample was 2.0 cm on tarmac. The separate landing on an uneven rock obstacle peaked at 0.7 cm. These are controlled maneuvers at a 0.02 s timestep.

The Rally tune now reaches 32° at a standstill in 0.36 s, compared with the previous 27° in 0.08 s. The front tire clearance check covered 2,992 sampled combinations of steering, wheel spin, and Rally suspension travel with the fitted inboard parts. The Expedition SUV's separate convex tire hulls served as the wheel reference. The Flash 72 uses its existing single-body Musafir controller and test terrain.

The [reproducible Play Mode check](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirRallyMvpValidation.cs) steps the same solver at the project’s 0.02 s fixed interval. It also checks the single Rigidbody, absence of WheelCollider components, and static mesh terrain. Inspected the Metal renders at the overview, at first stone contact, and from the overhead and orbit cameras. The non-Rally presets were validated as starter tunes on Flash 72. Class-specific behavior on other vehicle rigs remains unmeasured. Physical gamepad hardware and target-device performance remain unmeasured.

Unity 6000.6.9f1 with URP 17.6.0 ran in a temporary project copy at `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`. An older Input System package failed on obsolete Unity APIs before switching to the compatible release. The first test run stalled after an editor Quick Search startup exception. The final Play Mode run passed after changing the test callback. The verified assets and their metadata were published to the workspace.

[Lane overview](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/MVP_Lanes.png) · [Rock contact render](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/Flash72_RockContact.png)
