# Musafir Real-Scale Playground

Open the [playground scene](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirRealScalePlayground.unity) and press Play. The scene uses a separate [Flash 72 Musafir Playground prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_MusafirPlayground.prefab) and [Playground Rally tune](../../TezzRally/Assets/TezzRally/Physics/VehiclePresets/Musafir_Flash72_Playground.asset). The original drivable prefab, MVP course, and color showcase and their metadata retained their SHA-256 checksums.

Use the arrow keys to drive, Space for the rear handbrake, R to reset, and WASD to orbit the camera. The HUD shows contact, RPM, and suspension travel for each wheel. Positive travel indicates droop. Select **Customize This Vehicle** in the controller Inspector to test your own tune. Use **Detailed Tread Sweep** on the same truck to compare curb behavior with the standard contact probes. Reset between runs and use the same speed and drive mode.

| Key | Station | What to check |
|---|---|---|
| 1 | Braking | 170 m runway with marks every 10 m from Z 20 through 140. Accelerate toward the wide 60 m line and brake at the line for repeatable runs. |
| 2 | Sand and Split Grip | Six sand whoops followed by adjoining sand and tarmac halves. Drive on the seam to put the left and right tires on different surfaces. |
| 3 | Steps and Brick | 12, 22, and 35 cm steps, an offset brick, and a 70 cm hard stop. Approach slowly and watch the front wheels pick up each edge. |
| 4 | Rock Garden | Staggered rocks and a timber crossing. Watch how individual wheels lose and regain contact. |
| 5 | 28 Degree Hill | Matching approach and descent with a flat crest. Try a low-speed climb and braking on descent. |
| 6 | Cross Axle | Alternating narrow ramp and pad pairs, plus an underbody clearance block. Watch the suspension travel split across the wheels. |
| 7 | Side Slope | Two progressive banks peaking at 24° and 44°. Check sidewall contact and roll behavior. |

The flat stone, irregular stone, brick, and timber FBXs came from Backyard’s `Assets/Backyard/Models/Playground` folder. TezzRally sizes them for Flash 72 and assigns its own materials, physics layers, and surface profiles. The station layout and some obstacle dimensions follow Backyard cues. The new course is a separate Unity scene with TezzRally driving controls and geometry for tuning and wheel-contact checks. [Course overview](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/RealScalePlayground.png)

## Tire contact comparison

The current Backyard `PhysicsPlaygroundRealScale` scene points to `ExpeditionSUV_Loaded`. Play Mode confirmed four convex tire hulls on two axle Rigidbodies with two configurable joints. Its tire radius is 0.485 m, the measured hull width is 0.348 m, and the collider contact offset is 0.010 m. Backyard’s controller reads actual Unity tire contact points and impulses off those moving axle bodies. The reference reported all four contacts after settling at its steps and cross-axle stations. The short scripted drive on its native course was insufficient for a quantitative speed or braking comparison between projects. [Backyard scene](../../../Backyard/Pebbletrail/Assets/Backyard/Scenes/PhysicsPlaygroundRealScale.unity) · [Backyard wheel contact code](../../../Backyard/Pebbletrail/Assets/Backyard/Scripts/Vehicle/RCVehicleController.cs)

Flash 72 has 0.455 m radius and 0.33 m width wheel settings. It uses one Rigidbody with swept suspension and four convex hulls for sidewall and hard-stop collisions. The playground copy samples more of the leading and trailing tread at 30°, 60°, and 75°, both forwards and backwards. This improves contact timing on ledge edges while retaining the ground-normal filter for traction and the original wheel stance. The extra sweeps are enabled on the copy. [Musafir wheel contact code](../../TezzRally/Assets/TezzRally/Scripts/Runtime/Musafir/MusafirVehicleController.cs)

## Unity validation

| Check | Observed in Unity Play Mode |
|---|---|
| 35 cm ledge | Standard Flash 72 first detected the ledge at Z 36.290 m. The playground copy detected it at Z 36.210 m, 8.0 cm earlier. Both used the same obstacle and vehicle starting tune. |
| Braking | 79.6 km/h after 3 seconds on tarmac. Full braking used 22.94 m along the lane. |
| Sand | 50.5 km/h after 3 seconds on the sand course. |
| Obstacles | Drove through the measured stretch of the rock garden, completed the 28° climb and descent with a 5.90 m rise, and recorded a 26 cm wheel-travel split on the cross-axle course. |
| Landing and rollover | Original and playground vehicles passed the existing tarmac, sand, and rock regression. The copy had no measured upright landing overlap. Maximum sampled overlap was 0.6 cm on tilted lane landings, 0.7 cm over a rock obstacle, and 2.2 cm on a forced tarmac rollover. |

Unity 6000.6.9f1 ran both projects in temporary copies and rendered the TezzRally overview with Metal. The landing regression sampled tire vertices in scripted 0.02 s steps. The extra probe cost has not been profiled on target devices. [Playground validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirPlaygroundValidation.cs) · [Landing regression](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirRallyMvpValidation.cs)
