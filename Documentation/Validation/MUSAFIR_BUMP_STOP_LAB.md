# Flash 72 Bump Stop Lab

Open [Musafir Bump Stop Lab Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirBumpStopLabPlayground.unity) and select **Vehicle_Flash72_01_BumpStopLab**. The scene preserves the Brake Lab’s saved **−12 cm** ride-height offset and custom tune. It has a separate [prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_BumpStopLab.prefab), [preset](../../TezzRally/Assets/TezzRally/Physics/OffRoad/Musafir_Flash72_BumpStopLab.asset), and [controller](../../TezzRally/Assets/TezzRally/Scripts/Runtime/MusafirTerrain/MusafirBumpStopLabVehicleController.cs). It uses the existing truck artwork and course assets.

## Inspector and HUD

| Setting | Starting value in the copied scene | Effect |
| --- | --- | --- |
| **Suspension Fit → Compression Travel Cm** | **12.5 cm** | Sets the upward wheel limit independently of ride height. The solid axle’s middle joint still limits some combined movement. Press **R** during Play Mode to apply travel changes. |
| **Bump Stops → Bump Stop Start Cm** | **4 cm** | Sets how much upward travel remains when the extra spring engages. At 12.5 cm of compression travel, it starts at 8.5 cm. |
| **Bump Stops → Bump Stop Stiffness** | **155,000 N/m** | Controls how quickly resistance builds once the stop engages. Zero removes the extra spring force. |

Press **3** for **Steps and Brick**. The HUD shows **Bump Stop** next to each wheel while the stop is adding force. Negative wheel travel means compression.

## Unity Play Mode validation

The [validation script](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirBumpStopLabValidation.cs) used fixed 0.02 s steps in the copied scene. Changing the travel from 4 to 12.5 cm moved the outer joint limits up by 8.5 cm with the same chassis reset pose. The settled chassis heights in the two curb runs were within 0.44 cm.

| Obstacle | Peak upward wheel travel | Peak upward chassis speed |
| --- | ---: | ---: |
| 12 cm practice curb, 4 cm travel setting | 5.5 cm | 1.01 m/s |
| 12 cm practice curb, 12.5 cm travel setting | 10.7 cm | 0.42 m/s |
| 22 cm square step | 13.3 cm | 1.75 m/s |
| 35 cm ledge | 14.5 cm | 1.30 m/s |
| Offset brick, 4 m/s target | 18.0 cm | 1.43 m/s |
| Offset brick, 2 m/s target | 12.6 cm | 0.54 m/s |

The truck cleared each measured obstacle upright. The 70 cm hard-stop obstacle was outside these runs. An earlier bump stop engaged more often on the curb. With stiffness set to zero it never showed as engaged, and the wheels compressed farther than with the same start setting and the stock stiffness.

The copied controller increases physics solver iterations on the chassis and axle bodies to reduce joint-limit overshoot. Sharp hits can still temporarily push the axle beyond the configured travel, as the faster offset-brick run shows. The test was headless and measured the physics and HUD activation state. Visual fender clearance at full steering and compression was outside this check.

Unity 6000.6.9f1 ran in a temporary project copy using `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
