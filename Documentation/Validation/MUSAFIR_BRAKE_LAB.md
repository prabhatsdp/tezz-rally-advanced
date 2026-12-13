# Flash 72 Brake Lab

Open [Musafir Brake Lab Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirBrakeLabPlayground.unity). It is a copy of the Suspension Lab with the saved custom tuning, including the −12 cm ride height, 15,500 N main brake force, and 15,000 N handbrake force. The [drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_BrakeLab.prefab), [preset](../../TezzRally/Assets/TezzRally/Physics/OffRoad/Musafir_Flash72_BrakeLab.asset), and [controller](../../TezzRally/Assets/TezzRally/Scripts/Runtime/MusafirTerrain/MusafirBrakeLabVehicleController.cs) are separate assets. The copy shares the original artwork and course assets.

## Driving checks

- Press **1** for tarmac. Accelerate with **↑**, then hold **Space**. With the center differential open, the rear tires can lock while the front tires keep turning. A locked center differential shares braking through the driveline.
- Repeat with **B** for the main brakes. **B** overrides throttle or reverse while held and applies braking to all four wheels according to **Front Brake Bias**. Use **Brake Force** and **Handbrake Force** in the controller’s **Tuning Settings → Brakes** to change how readily the tires lock.
- Press **2** for sand. Accelerate in first gear for about two seconds, then start turning while still accelerating. Briefly hold **Space** while steering, then release **Space** and get back on the throttle. The HUD shows RPM, **Lock**, **Long** for forward slip, and **Side** for sideways slip.

## Straight-line grip

Select the Brake Lab truck and open **Tire Grip → Forward Reverse Grip Multiplier** in its controller Inspector. The default of **1.00** preserves the original grip. A value of **1.25** raises the tires’ available forward and reverse traction by 25% on each surface. A value of **0.75** lowers it by 25%. The setting applies to all four tires during acceleration and braking, and each surface still supplies its original grip values.

## Unity Play Mode results

| Check | Measured result |
| --- | --- |
| Space on tarmac and sand, differential locks off | Both rear wheels held 0.000 RPM and 0.000° visual spin per tick for 26 moving samples on each surface. Both fronts kept rolling. |
| B on tarmac with the saved 15,500 N, throttle held | Slowed from 30.9 to 17.6 km/h in 0.48 s. All four wheels registered lock during the stop. |
| B with 50,000 N for a sustained-lock check | All four wheels held 0.000 RPM and 0.000° visual spin per tick for 26 moving samples per run on tarmac and sand with differentials open, and again on tarmac with all differentials locked. |
| Low brake force | At 300 N main brake force and 400 N handbrake force in separate runs, the respective tires kept rolling. Release cleared the lock indicator. |
| Hard throttle and handbrake turn on sand | Peak driven rear wheel slip under acceleration was 43%. Peak rear sideways slip was 15% with a rear wheel locked and 17% after release. Grounded rear wheels logged 33 combined samples with more than 12% sideways slip while spinning above 20 RPM after release. |
| Straight-line multiplier on sand | In the multiplier comparison, peak powered slip fell from 31% at 1.00 to 7% at 1.25. With all four wheels locked, the truck lost 3.3, 4.4, and 5.5 km/h over 0.24 s going forward at 0.75, 1.00, and 1.25. The corresponding reverse losses were 3.4, 4.5, and 5.7 km/h. |

The [validation script](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirBrakeLabValidation.cs) loaded the copied scene in Play Mode, sent Unity keyboard input, and stepped physics at 0.02 s. Validation ran headlessly in a temporary copy with Unity 6000.6.9f1 at `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`. The temporary force values were used only during the test.
