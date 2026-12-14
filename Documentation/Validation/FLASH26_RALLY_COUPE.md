# Flash 26 Rally Coupe

Flash 26 is the default ivory, navy, and orange coupe modeled from the bottom row of the [supplied reference sheet](../../References/Images/Models/PULSE%2027%20and%20FLASH%2042%20Rally%20Reference%20Sheet.png). The side roundels use **26**. The four road tires have **FLASH RALLY TEAM** and **FLASH 26** sidewall lettering.

## Reference registration

The left, right, front, rear, top, and bottom views were cropped from the original 1672 × 941 sheet and placed on a **0.25 m** grid. The side crops were registered to the overall length and height, the ends to the width and height, and the plan crops to the length and width. The model was rendered orthographically at 240 pixels per metre. The cyan line is the model’s projected outline.

- [Six reference crops on a grid](../../Blender/Renders/Vehicles/Flash26/Reference_Comparison/Flash26_Cropped_Reference_Grid.png)
- [Six matching model views on the grid](../../Blender/Renders/Vehicles/Flash26/Reference_Comparison/Flash26_Orthographic_Grid.png)
- [Six-view outline overlay](../../Blender/Renders/Vehicles/Flash26/Reference_Comparison/Flash26_Six_View_Overlay.png)
- [Left-side registration](../../Blender/Renders/Vehicles/Flash26/Reference_Comparison/Flash26_Left_Registration.png) and [right-side registration](../../Blender/Renders/Vehicles/Flash26/Reference_Comparison/Flash26_Right_Registration.png)

The left view set the axle stations. The overlay was used to raise the bonnet and beltline relative to the first pass, widen and shorten the greenhouse vertically, move the roof crown rearward, raise the visible sill, round both bumper corners in plan, and recess the round headlamps. The painted arch shoulders, tapered rear quarter glass, and swept side livery follow the corresponding landmarks in the supplied views. The illustrated views disagree slightly about the front axle, glass edges, and bumper projection, so the overlay documents the remaining differences instead of treating the sheet as measured orthographic geometry.

| Measurement | Final model |
| --- | ---: |
| Length × width × height | 3.999 × 1.750 × 1.483 m |
| Wheelbase | 2.225 m |
| Front and rear track | 1.448 m |
| Tire diameter × width | 0.710 × 0.232 m |
| Settled center skid clearance in Unity | 0.251 m |
| Authored upward suspension travel | 30 mm |
| Evaluated LOD0 export | 35,582 triangles |

The reference lists about 5,400 triangles. This editable build includes a modeled cabin, articulated suspension, individual light and trim parts, and mesh sidewall printing. The supplied model uses that detailed LOD0.

## Model, prefab, and controls

- [Editable Blender source](../../Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe.blend) · [Shared mesh export](../../Blender/Exports/Vehicles/Flash26_RallyCoupe.fbx) · [Unity import manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Flash26_RallyCoupe.asset.json)
- [Drivable prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Flash26_RallyCoupe.prefab) · [Unity playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/Flash26_RallyPlayground.unity)
- [Front three-quarter render](../../Blender/Renders/Vehicles/Flash26/Flash26_Front_ThreeQuarter.png) · [Rear three-quarter render](../../Blender/Renders/Vehicles/Flash26/Flash26_Rear_ThreeQuarter.png) · [Underbody render](../../Blender/Renders/Vehicles/Flash26/Flash26_Bottom.png) · [Unity exterior](../../Blender/Renders/Vehicles/Flash26/Flash26_Unity_Exterior.png) · [Unity cockpit](../../Blender/Renders/Vehicles/Flash26/Flash26_Unity_Cockpit.png)

Open the playground and click the Game view. **↑/↓** accelerate or brake/reverse. **←/→** steer. **B** brakes, **Space** operates the rear handbrake, and **Q/E** shift. **J** starts the windshield wipers and parks them after the current sweep. **V** cycles orbit, chase, and cockpit. In Cockpit, hold **A/D** to glance toward the mirrors. Press **1** for tarmac or **2** for the small offset curb.

The Flash 26 uses the same Musafir controller script as Pulse 27 with its own RWD rally tune and tire dimensions. The wheels, brake discs, visible axle housings, hubs, shocks, arms, underbody, skid plates, lights, mirrors, hinges, and wipers remain individually editable. Unity uses dedicated articulated axle bodies and compound chassis collision. The glass, reflections, and emissive lens materials use the existing vehicle pipeline.

Select **Visual → Vehicle Color Customizer** to change the body, separate stripes and accents, number and roundel, glass transparency, trim, bumpers, grille, spoiler, mirror housings, tires, rims, underbody, and suspension. Under **Tire Lettering**, use **Show Tire Lettering** or adjust the two ink colors independently. The same toggle is wired to the shared Pulse 27 visual prefab.

## Validation

- Blender reopened the saved source and the exported dimensions were verified in Unity. Geometry checks sampled the parked-to-full wiper sweep at 33 positions against the glass, seal, frame, and other blade. All four tires cleared the wheel-arch geometry through the configured 30 mm up-travel, with front steering sampled at center and ±27°.
- Unity Play Mode verified four settled contacts, forward driving and wheel rotation, **B** braking, rear lock under **Space**, the **J** wiper cycle, and all three cockpit reflection views. The curb pass measured 32 mm of peak tire rise and 31 mm of visual shock movement. Both vehicles passed the lettering toggle check, and Flash 26’s bonnet stripe was verified as independent of its body paint.
- Blender 5.3.0 and Unity 6000.6.9f1 ran from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` and `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`. Play Mode validation used a temporary Unity project copy before publishing the prefab and scene.
