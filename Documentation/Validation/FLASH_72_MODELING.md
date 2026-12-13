# Flash 72 Blender modeling

Completed the modeling pass for `Vehicle_Flash72_01` on 11 December 2026. The reference is the upper vehicle on the [Flash 72 and Pulse 27 sheet](../../References/Images/Models/Flash%2072%20and%20Pulse%2027%20Reference%20Sheet.png). The [editable Blender file](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01.blend) contains separate body panels, opaque glazing, four road wheels, the bed and spare, axles, suspension, and lamp assemblies. The model uses solid-color materials with zero texture images.

## Dimensions

| Measurement | Blender |
|---|---:|
| Bumper-to-bumper length | 4.20 m |
| Width at the tire sidewalls | 1.80 m |
| Cab roof height | 1.72 m |
| Height to the roof lamps | 1.984 m |
| Wheelbase | 2.69 m |
| Front and rear track, center to center | 1.51 m |
| Road tire diameter × width | 0.822 × 0.290 m |
| Tire shoulder beyond each flare | 0.050 m |

The printed length and width set the scale. The side-view hub centers fall at approximately +1.36 m and −1.33 m along the vehicle, with the nose in Blender's +Y direction. The illustrated front view supplied the track and tire width. The printed 1.72 m callout was applied to the cab roof. The roll hoop and lamp rack rise above it, as shown in the colored views. The reference gives no original mesh, track dimension, or wheelbase dimension. The modeled wheel placement follows the visible landmarks and the edge flow follows the visible panel breaks.

## Geometry and Blender checks

- Reopened the saved file in Blender 5.3.0 using `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. The renderer saved every review view. Blender logged a sandboxed temp-path warning and could not write its desktop thumbnail cache during the first save. The source and review PNGs reopened independently.
- The editable model has 38,312 evaluated triangles, including 17,328 for the four road wheels and 4,332 for the spare. The 126 unique mesh datablocks checked across the asset contain 11,987 quads and 1,124 n-gons. Checks found finite coordinates, consistent face winding, no duplicate faces, no degenerate faces, and no non-manifold edges.
- All four wheel visual assemblies have centered spin pivots on local X. The front knuckle pivots turn around local Z and carry their wheel assemblies. The axles, suspension arms, dampers, driveshafts and front steering linkage are separately modeled. Blender transform checks exercised wheel spin and front knuckle steering. At rest, all four treads sit within 0.1 mm of the ground plane. Triangle intersection checks found zero overlaps against the flares, adjacent body panels, or bumpers. The nearest tested tire vertices clear the panel geometry by about 54 mm at the front and 58 mm at the rear.
- The 24 lens meshes are independent of the housings and have centered origins. The roof pods, headlamps, front auxiliary lamps, markers and individual tail segments use solid lens materials with emission off. The windshield, door glass, quarter glass and rear glass have full opacity and zero transmission.
- Visually compared the wheel centers, arch profiles, hood and cab silhouette in the registered side view. Inspected both three-quarter views, the front and rear elevations, the top and underbody, and the wireframe. The wider front bumper returns and reduced glass reflections are refinements from that review. Existing buggy sources and the reference sheet retained their original checksums.

## Delivery and review files

- [Blender model](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01.blend) · [Authoring script](../../Blender/Scripts/Modeling/create_flash_72.py)
- [Front three-quarter](../../Blender/Renders/Vehicles/Flash72/FrontThreeQuarter.png) · [Rear three-quarter](../../Blender/Renders/Vehicles/Flash72/RearThreeQuarter.png) · [Aligned side comparison](../../Blender/Renders/Vehicles/Flash72/SideComparison.png)
- [Front elevation](../../Blender/Renders/Vehicles/Flash72/Front.png) · [Rear elevation](../../Blender/Renders/Vehicles/Flash72/Rear.png) · [Top](../../Blender/Renders/Vehicles/Flash72/Top.png) · [Underbody](../../Blender/Renders/Vehicles/Flash72/Underbody.png) · [Wireframe](../../Blender/Renders/Vehicles/Flash72/Wireframe.png)

The requested modeling pass is complete for the single planned ID. UV unwrapping, texturing and livery, lower LODs, collision setup, export, and Unity integration remain future work. Steering transform checks cover the Blender hierarchy. Clearance under combined steering and suspension travel awaits a rig with defined travel limits.
