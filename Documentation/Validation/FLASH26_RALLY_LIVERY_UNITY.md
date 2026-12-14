# Flash 26 Rally Livery in Unity

[Test scene](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/Flash26_RallyLiveryTest.unity) · [Drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Flash26_RallyLivery.prefab) · [Editable Blender source](../../Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe_DefaultLivery.blend) · [FBX](../../Blender/Exports/Vehicles/Flash26_RallyLivery.fbx) · [Import manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Flash26_RallyLivery.asset.json)

Open the test scene, enter Play Mode and click the Game view. The test scene has three short lanes for tarmac, gravel and an offset curb. The prefab uses the same `MusafirBumpStopLabController`, driver inputs, inspection camera, windshield wipers, mirror renderer and `VehicleColorCustomizer` system as Pulse 27. The Flash 26 preset is rear-wheel drive with six forward gears, fitted 0.355 m radius by 0.298 m width tires and 27° low-speed steering.

| Controls | Action |
| --- | --- |
| ↑ / ↓ | Throttle / brake and reverse |
| ← / → | Steer |
| B / Space | Service brake / rear handbrake |
| Q / E | Downshift / upshift |
| V / C | Cycle Orbit, Chase and Cockpit / recenter |
| W, A, S, D and scroll | Orbit and zoom in Orbit mode. Hold A or D in Cockpit to glance toward a mirror. |
| J | Start or stop the windshield wipers |
| 1 / 2 / 3 | Tarmac / gravel / offset curb |
| R | Reset at the current station |

Select the prefab’s **Visual** child and open **Vehicle Color Customizer** to change its 43 channels. **Show Tire Lettering** toggles the eight dedicated sidewall print meshes. The coilover color targets the live suspension meshes. The coupe-specific visual rig follows the same controller’s wheel-hub poses. It drives the four shocks, four control arms, two steering tie rods and two rear CV half-shafts.

## Validation

- Imported on Unity 6000.6.9f1 using the project FBX axes and units. The imported body measures **4.000 × 1.750 × 1.482 m** with a **2.220 m wheelbase**. The initial import had **51,273 triangles**.
- Play Mode verified four settled contacts on tarmac and gravel, acceleration to **12.34 m/s**, forward shifts, reverse, front-wheel steering with tie-rod movement, service braking to wheel rest and rear wheel lock while the fronts still rolled under handbrake.
- The offset curb produced **37 mm** of measured wheel compression and **15 mm** of measured shock motion. The hub and wheel centers stayed aligned. This was a test of the supplied scene and preset.
- The Play Mode check also exercised all three camera modes, three mirror render passes, wiper sweep and park, independent body and bonnet-stripe colors, and the tire-lettering toggle. The published prefab, scene, tuning and materials match the tested isolated project. The checksums of 112 existing prefab, scene and related metadata files were verified after publication. [Play Mode validation code](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/Flash26RallyLiveryValidation.cs)

[Unity exterior](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Flash26_Unity_Exterior.png) · [Orbit](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Flash26_Unity_Orbit.png) · [Chase](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Flash26_Unity_Chase.png) · [Cockpit](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Flash26_Unity_Cockpit.png)

## Screenshot finish review

| Screenshot | Change |
| --- | --- |
| 1 | Seated the side glazing in a continuous gasket. Unity uses one transparent surface per side pane to avoid blending the front, back and thickness of the same pane. |
| 2 | Added recessed door-jamb returns behind the panel cuts. |
| 3 | Rebuilt the tire crown as a constant-radius 72-segment circle. Added wheelhouse backing. |
| 4 | Increased flare resolution and cut the side stripes into the painted body mesh. |
| 5 | Applied the circular profile to all four tires and refined the rim lip. |
| 6 | Rebuilt the rocker with a continuous rounded top and integrated the orange accent into the adjoining panels. |
| 7 | Tilted the steering-wheel face upward about 14° so it faces the driver. |
| 8 | Added an inner cowl and pillar caps around the windshield. Re-aimed the center mirror toward the road behind the spoiler. |
| 9 | Refit the rear quarter gasket and recessed the rear window pillar joint. |
| 10 | Recessed the headlight into the fender, added more transition loops around the round bezel and seated the marker closer to the nose. |
| 11 | Corrected the stripe at the door-to-fender transition and added a return behind the front door cut. |
| 12 | Refit the front pillar and side-window gasket joint and closed the interior edge behind it. |

[Unity detail sheet](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Finish_Review/Flash26_Unity_Finish_Review.png) · [Center mirror and cockpit](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Finish_Review/Flash26_Unity_Cockpit.png) · [Front tire](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Finish_Review/Flash26_Unity_FrontTire.png) · [Front pillar](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Finish_Review/Flash26_Unity_PillarFront.png) · [Rear pillar](../../Blender/Renders/Vehicles/Flash26_Rebuild/Unity_Rally_Test/Finish_Review/Flash26_Unity_PillarRear.png)

Pulse 27 Ivory Apex was opened in Blender and checked against the coupe. Its side windows use a separate painted frame, rubber seal and recessed pane on shared contours. Its front lamps separate the nose panel, housing and lens. Its circular tire carcass is separate from the tread and trim. Flash 26 uses the same assembly principles with coupe-specific profiles, a smoother rounded crest around the headlamps and the existing suspension pivots. [Pulse 27 Ivory Apex source](../../Blender/Assets/Vehicles/Pulse27/RallyTrim/Pulse27_IvoryApex.blend)

The finish revision exports 71,023 triangles at the previous dimensions. Blender checks verified the circular tire crowns and tested front tire clearance against the new liners at 0, 25 and 35 mm of compression with steering at 0° and ±27°. An isolated Unity run repeated the driving and control checks and verified the center mirror’s reflected direction. Only the updated Flash 26 FBX and prefab were republished in Unity. The authored test scene retained its user-adjusted daylight. The side glass retains a narrow rubber seal, and the pillars and nose can still show shallow shading transitions in close-up.
