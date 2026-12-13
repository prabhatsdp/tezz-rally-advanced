# Flash 72 Suspension Lab

Open [Musafir Suspension Lab Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirSuspensionLabPlayground.unity) in Unity and select **Vehicle_Flash72_01_SuspensionLab**. The copied truck has its own [drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_SuspensionLab.prefab), [editable Blender source](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Default_ClearGlass_SuspensionLab.blend), [Unity artwork](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_SuspensionLabVisual.prefab), and [starting tune](../../TezzRally/Assets/TezzRally/Physics/OffRoad/Musafir_Flash72_SuspensionLab.asset). The controller, input handler, suspension visuals, and Inspector are separate copies. The original Off-road Playground and controller assets retain their existing configuration.

## Suspension Fit

| Inspector field | What it changes |
|---|---|
| **Ride Height Offset Cm** | Moves the chassis relative to the wheel centers. Negative brings the body closer to the tires. Positive raises it. The range is −20 to +20 cm relative to the prior Off-road stance, and the lab starts at −5 cm. |
| **Compression Travel Cm** | Sets the requested upward movement at a wheel as it goes over a bump. The effective limit decreases when the body is lowered and reaches zero at about −12.5 cm. Extreme lowering can bring the tires into the arches at rest. |
| **Droop Travel Cm** | Sets how far each wheel can reach down from neutral into a dip. More down travel lets the tires hang farther when a wheel lifts. |

At the bottom of the controller Inspector, **Travel after reset** shows the effective upward, downward, and total travel. With solid axles, the center joint limits some combined left-right motion. The fit changes the spring position and physical joint limits. The visible wheel, axle, and link rig follows the resulting movement.

Set the fit before Play Mode or change it during Play Mode and press **R** to reset at the current station. A Play Mode change can be tested at the new stance after that reset. Edit the prefab outside Play Mode to save a fit. Press **6** for the Cross Axle ramps.

## Brakes

- **B** applies the main brakes and overrides throttle or reverse while held.
- **↓** slows forward movement and engages reverse when the truck is nearly stopped.
- **Space** applies the rear handbrake.

On the controller, enable **Customize This Vehicle** and open **Tuning Settings → Brakes**. **Brake Force** starts at 15,500 N and **Handbrake Force** starts at 7,000 N. The front bias controls how the main brakes share their force between the axles.

## Validation

The expanded ride-height range was applied to the existing Lab setup without a Play Mode or driving run.

Unity 6000.6.9f1 Play Mode ran at 0.02 s in a temporary project using `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`. On level tarmac, the −5 cm and +10 cm settings produced a measured 15.0 cm change in chassis-to-hub distance. The lowered truck cleared the cross-axle test with 16.8 cm of peak left-to-right travel difference and 7.6 cm of upward travel. Brake checks covered B with throttle and reverse input, Down braking and reverse, and Space acting on the rear wheels. [Lowered stance](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/SuspensionLab/Flash72SuspensionLabLowered.png) · [Raised stance](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/SuspensionLab/Flash72SuspensionLabRaised.png) · [Play Mode validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirSuspensionLabValidation.cs)
