# Modern Rally Coupe refinement

**Scope** — `Vehicle_ModernRallyCoupe_01_Refined` was the sole planned and completed ID for this revision of step 14.5. The earlier model remains available as the comparison baseline. The gray test finish uses the same base color image. The revised shell integrates the windshield surround, fender returns, lamp recesses, bumper surfaces and the rear hatch shoulder into one bilaterally symmetric mesh per LOD. The cockpit, wing, mirrors and running gear remain independently editable.

## Reference grid review

Each sheet pairs the supplied reference, the earlier model and the refined model at the same displayed scale. The grid is 0.10 m. Cyan marks the wheel-center axes and ground in elevation, and the centerline and track in plan. I used the 2.60 m wheelbase for side, top and underside scale and the 1.77 m hub track for front and rear scale. Reference landmarks were picked in the supplied raster images, so slight perspective and inconsistent dimensions across views limit the precision of the comparison. The two three-quarter angles were also checked visually. [Overview](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Grid_Overview.png) · [Model reference](../../References/Images/Models/ModernRallyCoupe/ModelReference.png) · [Construction reference](../../References/Images/Models/ModernRallyCoupe/ConstructionReference.png)

| View | Revision checked |
|---|---|
| [Left](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Left_Grid.png) and [right](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Right_Grid.png) | Raised roof and taller tire silhouette, shortened overhangs, rounded bumper rake, and common angular openings around both wheel pairs. |
| [Front](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Front_Grid.png) | Fitted lamp pockets with angular light signatures, continuous center intake and raked outer corners. |
| [Rear](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Rear_Grid.png) | Fitted tail lamps and a continuous shoulder from the glass to the hatch and lamps, plus a narrower wing and integrated diffuser. |
| [Top](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Top_Grid.png) | Nose taper, pinched waist and upper glasshouse, and lower wing coverage over the rear deck. |
| [Underside](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Underside_Grid.png) | Separated central and end skid plates, open axle bays around the tires, and visible stylized control arms and halfshafts. |

| Measured feature | Earlier model | Refined model |
|---|---:|---:|
| Length | 4.410 m | 4.164 m |
| Width | 2.060 m | 2.062 m |
| Height to roof scoop | 1.519 m | 1.645 m |
| Rear wing span | Approx. 1.89 m | 1.410 m |
| Nominal tire diameter | 0.7494 m | 0.810 m |
| LOD0 triangles | 25,540 | 10,086 |
| LOD1 triangles | 14,552 | 4,938 |

The wheelbase and track remain 2.60 m and 1.77 m. The reference silhouettes at the same wheelbase read taller and shorter than the dimension graphic, and their tires read taller than the written 245/70 R16 callout. I prioritized the proportions visible in the views and recorded the dimensional departure. Shallow faces share shading normals across the hood and rear shoulders, while the larger creases keep their faceted edges. LOD0 retains the fitted lamp geometry and wheel detail and still exceeds the standard compact rally-car target. LOD1 dissolves near-coplanar body faces while preserving material boundaries, and simplifies the wheels and underside. [Front three-quarter](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Front_ThreeQuarter.png) · [Rear three-quarter](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Rear_ThreeQuarter.png)

## Verification and delivery

- Blender reopened the saved file with relative texture links. Each exterior LOD is one connected component, mirrored across the center plane. The reopened shells had zero open or non-manifold edges and zero coincident vertex positions. The FBX exporter checked finite evaluated geometry, UV presence, area and mapped materials. The staged FBX matches the exported FBX byte for byte.
- Tested 96 tire poses against the actual continuous shell. The sampled tire geometry cleared at up to 53 mm of bump and droop, including front steering from −22° to +22°. At 70 mm of bump the sampled tires contacted the shell. This is a geometry check. Unity verified wheel contact on the flat inspection plane, with the separate 106 mm WheelCollider travel setting.
- Unity 6000.6.9f1 with URP 17.6.0 compiled in an isolated copy, imported both LODs, and verified the four independent wheel pivots, wheel collider radii and vehicle body, lit material bindings, gray base color image, and tinted transparent glass. The four wheels contacted the plane in Play Mode. The same elevated view was captured at LOD0 and LOD1. [Unity front](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Unity_Front.png) · [Unity rear](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Unity_Rear.png) · [Unity elevated LOD0](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Unity_Elevated_LOD0.png) · [Unity elevated LOD1](../../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Unity_Elevated_LOD1.png)
- The first draft exposed breaks where two rear fascia constraints extended beyond the perimeter. Those were corrected before publishing and the final shell passed the reopen check. Blender could not write the desktop thumbnail cache, while source save, reopen, exports and rendering succeeded. Device profiling, driving dynamics and opening-panel animation are outside this revision. The earlier source, prefab and authored materials are preserved. No asset IDs remain pending for this request.

[Editable Blender source](../../Blender/Assets/Vehicles/ModernRallyCoupe/Vehicle_ModernRallyCoupe_01_Refined.blend) · [Shared test-paint texture](../../Blender/Textures/Vehicles/ModernRallyCoupe/T_ModernRallyCoupe_TestPaint.png) · [FBX](../../Blender/Exports/Vehicles/Vehicle_ModernRallyCoupe_01_Refined.fbx) · [Manifest](../../Blender/Exports/Vehicles/Vehicle_ModernRallyCoupe_01_Refined.asset.json) · [Unity prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_ModernRallyCoupe_01_Refined.prefab) · [Unity showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vehicles/ModernRallyCoupeShowcase_Refined.unity)

Blender 5.3.0 ran from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Unity 6000.6.9f1 ran from `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity` with Metal for the review captures. The grid sheets used the [orthographic renderer](../../Blender/Scripts/Validation/render_modern_coupe_grids.py) and [ImageMagick compositor](../../Blender/Scripts/Validation/compose_modern_coupe_grids.py).
