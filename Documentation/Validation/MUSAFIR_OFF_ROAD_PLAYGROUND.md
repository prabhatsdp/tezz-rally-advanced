# Flash 72 Off-road Playground

Open [Musafir Off-road Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirOffRoadPlayground.unity) and enter Play Mode. The [Flash 72 Off-road prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_MusafirOffRoad.prefab) is a copy of Manual Articulated. It uses [separate off-road scripts](../../TezzRally/Assets/TezzRally/Scripts/Runtime/MusafirTerrain) and its own vehicle tune. Original Musafir scripts, Manual Articulated files, and the showcase retained their checksums.

Use **↑ / ↓** for throttle and brake/reverse, **← / →** to steer, **E / Q** to shift, and **R** to reset. **L** switches high and low range. **K** toggles all three differential locks, and the HUD offers separate front, rear, and center switches. Center locking couples the axle speeds in 4×4. Use **2** for sand, **8** for mud, **9** for wet clay, and **0** for gravel. The clay, mud, and gravel lanes each include a tarmac seam for split-grip tests. **4** is the rock garden, **5** the 28° hill, and **6** the cross-axle ramps. The skid test crest is near the end of the gravel lane.

## Camera views

Press **V** or use the HUD buttons to switch views. **Orbit** is the free inspection view. **Chase** stays behind the truck. Both ease into vehicle movement and heading changes. **Cockpit** sits at the left driver’s seat and shows the road, dashboard, and steering wheel through the existing clear-glass body.

The Cockpit eye point sits 4 cm farther forward. A small roll correction softens quick side-to-side tilt and fades as the truck settles into a lean. The eye point follows seat travel vertically, and the original pitch response carries through jumps and landings. In the Play Mode check, the first frame of a 10° bank in either direction received about 0.44° of additional roll correction. The camera settled into the bank, and a separate upward-motion and pitch check matched the previous response.

In Orbit, hold **S** from the starting view to descend behind the truck and continue underneath it. Hold **W** to orbit over the roof and down in front. **A / D** rotate around the truck. The camera can drop to 3 cm above the terrain and looks up at the underbody when directly below the truck.

**Scroll up** moves Orbit closer and **scroll down** moves it farther away. The zoom range is 3 cm to 150 m. The default scroll step is 6% of the current distance when zooming out, with the reciprocal step when zooming in. Hold **Shift** for finer steps, or edit **Zoom Step Percent** on **Musafir Inspection Camera**. **C** recenters the camera and restores the starting distance in Orbit. **Follow Smooth Time** and **Turn Smooth Time** adjust the lag in both exterior views.

The in-game HUD offers **18, 24, 50, 80, and 100 mm** lenses. The starting lenses are 24 mm for Orbit, 28 mm for Chase, and 18 mm for Cockpit. For a custom lens, select **Playground Camera** and edit **Focal Length** on its physical Camera component. Each view remembers its lens when you switch modes during play.

Unity Play Mode checked ground-level orbit, both zoom limits, the slower scroll step, mode cycling, and the physical lenses. Orbit and Chase eased through a test change in target position and heading. The Cockpit check framed the gauges and wheel and held the eye position at the seat as the truck drove. The vehicle regression also passed. [Orbit](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadCamera/Flash72CameraOrbit.png) · [Chase](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadCamera/Flash72CameraChase.png) · [Cockpit](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadCamera/Flash72CameraCockpit.png) · [Underside](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadCamera/Flash72CameraUnderside.png) · [150 m zoom](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadCamera/Flash72CameraWide.png)

## Contact and rig

Tire forces use wheel RPM, contact velocity, lateral slip, and load from the axle colliders. The four loose and wet surfaces set separate peak grip, slip response, drag, and grip after a slide begins. The test terrain uses rigid collision with surface-dependent grip and resistance. [Surface profiles](../../TezzRally/Assets/TezzRally/Physics/OffRoad/Surfaces)

The [Tire field's four profiles](../../TezzRally/Assets/TezzRally/Physics/OffRoad/Tires) set actual wheel radius, width, outer shoulder shape, and surface grip. Select All-Terrain, Road, Sand Flotation, or Mud Terrain on the controller before Play Mode. The stock rim size is retained when switching. The diameter ranges from 0.892 to 0.910 m and width from 0.299 to 0.360 m.

The front and rear axle Rigidbodies weigh 55 kg each and connect to the chassis through two primary joints and four corner travel stops. Tire forces act on the axle bodies. The Flash 72 retains a 2.69 m wheelbase and 1.58 m track on both axles. The off-road tune uses 1,260 kg total mass and a 52% front suspension load setting.

The revised Off-road body sits 0.16 m above the original hub-relative body position, down from 0.25 m in the first Off-road rig. The center of mass and body colliders moved with it. The rear inner liners retain their extra 0.065 m of clearance. The compression stops engage earlier, and timestep-aware damping prevents the spring forces from repeatedly overshooting on the light axles. Wheel and steering-link visuals share the interpolated steering angle, and wheel spin advances between physics ticks.

Three low-friction skid colliders protect the belly and both ends. Nominal belly skid clearance is 0.52 m, with nominal approach and departure angles of 50.7° and 51.0°. The gravel crest now stands 0.55 m tall and still contacts the belly skid.

## Wheel and axle alignment

The front and rear axle housings originally sat 0.18 m below the wheel centers. Each housing now follows its physical axle pose. Four independent hub pivots share the same positions and axes as the wheel visuals. The front hub pivots also share the interpolated steering pose. The front halfshafts, steering arms, tie rod, and drag link connect to the new hub pivots while the shocks, radius arms, and driveshafts follow their chassis and axle mounts. The final prefab preserves all 17 serialized physics component records from the previous Off-road prefab.

The Unity regression measured a peak center error of 0.008 mm at rest, at both 30° steering locks, and during the sand, rock, hill, and cross-axle runs. It also checked that the front halfshaft ends stayed inside their carriers and that the wheel and spindle axes matched. The grip, gearing, differential locks, skid crest, and rollover checks passed on the final prefab.

Play Mode captures from the existing Off-road Playground show the alignment at rest and with the suspension articulated. [Front](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadFront.png) · [Rear](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadRear.png) · [Left lock](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadLeftLock.png) · [Right lock](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadRightLock.png) · [Cross-axle](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadCrossAxle.png) · [Underside](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/OffRoadAlignment/Flash72OffRoadUnderside.png)

## Validation

These measurements document the ride-height and damping change before the visual axle realignment.

| Test | Observed |
|---|---|
| Surface runs | After 3.4 s in first, tarmac 31.7 km/h, sand 28.6 km/h, mud 27.3 km/h, wet clay 19.2 km/h, gravel 31.2 km/h. Each surface produced measurable wheel slip. |
| Low range | 1,214 to 3,035 Nm of commanded wheel torque at 20% throttle. First-gear test speed went from 31.7 to 13.1 km/h. |
| Differential locks | On the clay/tarmac seam, peak front wheel speed split went from 45.2 RPM open to 0.0 RPM locked. The front, rear, and center locks also passed individually. |
| Hill and axle travel | Completed the 28° climb and descent with a 5.90 m rise. Measured 0.23 m of maximum left-to-right wheel travel split on the cross-axle run. |
| Rough-terrain chatter | Rapid suspension reversals fell from 855 to 3 on the cross-axle course, from 581 to 17 on rocks, and from 1,736 to 2 on the hill. A reversal counts when a wheel moves more than 1 cm in opposite directions on consecutive 0.02 s ticks. The revised truck also passed the sand whoops. |
| Live frame interpolation | With the Editor targeting 120 fps, a cross-axle run sampled 522 rendered frames between physics ticks. The wheels continued moving in every intervening frame, and the visible and collider hub positions matched within the reported precision of 0.00001 m. An Editor Quick Search startup exception did not interrupt the test. |
| Tire fit | Checked 5,760 Blender poses across four tire sizes, up to ±30° steering, ±10° axle roll, 0.24 m droop, and 0.20 m compression. No overlap was found against the exterior wheel openings and rear inner liners. Peak compression on the Unity obstacle runs was 0.164 m. |
| Skid and rollover | The belly skid contacted the revised crest and the truck drove clear. The forced rock-edge roll peaked at 0.24 m/s upward. |
| Controls and tire changes | Up/downshift behavior, braking before reverse, low range, and the lock switches passed. All four tires applied their physical radius and width. |

Unity 6000.6.9f1 Play Mode checks ran at a 0.02 s timestep in a temporary project using `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`. Blender 5.3.0 sampled the tire envelope against the approved default clear-glass source with the Off-road body and rear-liner offsets. [Unity validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirOffRoadValidation.cs) · [Blender clearance check](../../Blender/Scripts/Validation/check_flash72_offroad_clearance.py) · [Ride-height preview before axle realignment](../../Blender/Renders/Vehicles/Musafir_Flash72_MVP/Flash72OffRoadStance.png)
