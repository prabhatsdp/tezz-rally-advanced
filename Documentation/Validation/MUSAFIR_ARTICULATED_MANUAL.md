# Flash 72 Articulated Manual

Open the [Articulated Manual Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirManualArticulatedPlayground.unity) in Unity and enter Play Mode. This copy of the Manual Playground uses the separate [Flash 72 Articulated Manual prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_MusafirManualArticulated.prefab). Press **6** for the cross-axle ramps and **7** for the side slopes. Arrow keys drive, Q/E shift, WASD orbits the camera, and R resets the selected station.

The existing Manual prefab, its scene, and the color showcase retained their SHA-256 checksums. The new vehicle shares the Flash 72 exterior, stance, tuning assets, and manual controls. The running-gear changes are scoped to the new prefab.

## Rollover contact

The original truck launched when its moving front tire hull hit the apron beside the rock station. The articulated rig keeps the solid tire hulls at the chassis bump-stop position. As the vehicle tips, swept support and traction fade out. The visible tires still travel independently and retract where their proposed pose would overlap near-side terrain. The physical collision shapes use the same chassis pose during the impact as they do in upright suspension travel. [Controller](../../TezzRally/Assets/TezzRally/Scripts/Runtime/Musafir/MusafirVehicleController.cs)

| Controlled comparison | Original Manual | Articulated Manual |
|---|---:|---:|
| Peak upward speed during the reproduced rock-edge roll | 6.02 m/s | 0.05 m/s |
| Largest change in angular velocity during that run, measured over one 0.02 s step | 28.32 rad/s | 0.89 rad/s |

The articulated truck also ran forced rolls in both directions on tarmac and sand, a side drop, a roof drop, a hard sideways impact, and rolls on the 24° and 44° banks. Peak upward speed across those roll tests was 0.76 m/s. Worst sampled tire overlap on a hard side impact was 1.1 cm.

## Running gear

The two axle housings tilt and rise with the left and right wheel hubs. Separate shock and spring meshes change length between the axle and chassis anchors. Radius arms, tie rod, drag link, halfshafts, and driveshafts follow their anchor positions. The articulation drives the visual rig and the chassis retains its single Rigidbody. Existing suspension travel continues to drive vehicle handling. [Suspension visual rig](../../TezzRally/Assets/TezzRally/Scripts/Runtime/Musafir/MusafirSuspensionVisuals.cs)

In the cross-axle run the front and rear axles reached about 6.5° and 9.8° of tilt relative to the chassis, and the sampled front shock assembly changed length by up to 31%. The steering link moved at full 32° steering lock. The same Unity Play Mode run checked that the truck could drive through the ramps. [Cross-axle preview](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/Flash72ArticulatedCrossAxle.png) · [Underside preview](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/Flash72ArticulatedUnderside.png)

Unity 6000.6.9f1 ran the comparison in a temporary project. The manual gear, brake, reverse, steering reduction, and simulated analog steering checks passed on the original and the articulated copy. The reported rollover numbers describe the recorded test inputs. [Articulation validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirArticulationValidation.cs)
