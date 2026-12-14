# Flash 26 Rally Coupe modeling rebuild

[Editable Blender model](../../Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe_Rebuild.blend) · [Modeling script](../../Blender/Scripts/Modeling/create_flash_26_rebuild.py)

The textured revision with the refitted side glass is available as a separate Unity rally prefab. [Unity setup, controls and test results](FLASH26_RALLY_LIVERY_UNITY.md)

## Textured side window fit

The four side panes and their seals were refitted in the default livery copy. The corners are rounded, the glass seats beneath a thin gasket, and the painted seating flange follows the opening. The roof rail runs smoothly across the center pillar, and the lower rear pillar blends into the rear quarter. Each front side window and its seal still move with the door hinge.

[Before and after](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Side_Window_Fit/Flash26_Side_Window_Before_and_After.png) · [Left close-up](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Side_Window_Fit/Flash26_Windows_Left.png) · [Right close-up](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Side_Window_Fit/Flash26_Windows_Right.png) · [Front oblique view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Side_Window_Fit/Flash26_Window_Corners_Front.png) · [Rear oblique view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Side_Window_Fit/Flash26_Window_Corners_Rear.png)

Blender checks confirmed closed mesh topology for the four pane-and-seal pairs and coverage at 720 sampled points and viewing angles. Both door hinges were checked with the revised glazing attached. Comparing the saved files showed changes to fourteen side-glazing and surrounding meshes. The modeling source checksum and the paint, decals, and color driver settings in the textured file were preserved during the fit. The updated livery was rendered in Blender for review.

## Default livery review

The default livery uses the reference cream `#E9DCCB`, rally blue `#114A9B`, and orange `#FF7A00`. It includes the bonnet, roof and deck stripes, side bands, the **26** roundels, italic **FLASH 26** door marks and two inks on each tire. The body colors and decals use separate material slots and surface-fitted decal meshes, following the Pulse 27 workflow. The decal meshes and model parts have UVs for later texture painting or baking.

[Textured Blender copy](../../Blender/Assets/Vehicles/Flash26/Flash26_RallyCoupe_DefaultLivery.blend) · [Six-view sheet](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Flash26_Default_Six_Views.png) · [Front three-quarter view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Flash26_Default_Front_Three_Quarter.png) · [Rear three-quarter view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Default_Livery/Flash26_Default_Rear_Three_Quarter.png)

In Blender, select **Flash 26 Color Customizer** in **MODEL_CONTROLS** and open **Object Properties → Custom Properties**. Individual controls cover the livery, glass and its opacity, trim, wheels, mechanical parts and the two lettering inks. **Show Tire Lettering** controls the lettering on all four wheels.

The staged [Unity editor binder](../../TezzRally/Assets/TezzRally/Scripts/Editor/AssetPipeline/Flash26LiveryCustomizer.cs) uses the existing `VehicleColorCustomizer`. After export and import with the `M_Flash26_*` material names, select the model’s **Visual** object in a scene instance or prefab stage and run **Tools → TezzRally → Vehicles → Bind Flash 26 Livery Colors**. The command binds the renderer material slots and dedicated tire-print renderers. Rebinding preserves the existing color choices. This review stage has no Unity model export or prefab.

Blender verified that all 211 original model meshes in the copy retain their source vertices and topology, and the modeling file was byte-identical before and after. The test reopened the livery copy and exercised a body color change, independent stripe color, glass opacity and the reversible tire lettering toggle. All 43 Unity binder material names match material slots in the Blender copy. The binder compiled against Unity 6000.6.9f1 editor references. The isolated Unity runtime probe was blocked at local socket initialization.

## Mechanical underbody

The full-length cover was replaced with pressed floor pans, a central tunnel, boxed sills, chassis rails, bulkheads and localized skid protection. The front carries an independent suspension and steering rack with tie rods. The rear carries a compact rear-engine transaxle, two articulated CV half-shafts, independent trailing arms, cylinder banks, exhaust headers and twin tailpipes. The underbody, skid protection, axle and driveline, suspension, links, exhaust and brakes have separate material zones.

[Underside render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Mechanical_Underbody/Flash26_Underside.png) · [Underside three-quarter view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Mechanical_Underbody/Flash26_Underside_Three_Quarter.png) · [Front suspension](../../Blender/Renders/Vehicles/Flash26_Rebuild/Mechanical_Underbody/Flash26_Front_Suspension.png) · [Rear powertrain](../../Blender/Renders/Vehicles/Flash26_Rebuild/Mechanical_Underbody/Flash26_Rear_Powertrain.png)

The naming follows the wheel, hub and link bindings used by the existing [Flash 26 Musafir prefab builder](../../TezzRally/Assets/TezzRally/Scripts/Editor/ShowcaseBuilder/Flash26RallyBuilder.cs). The layout takes its separation of wheels, moving links and chassis geometry from [Pulse 27 Rally Trim](../../Blender/Assets/Vehicles/Pulse27/RallyTrim/Pulse27_RallyTrimVisual.blend). The Flash 26 layout uses a rear transaxle and independent rear suspension.

| Source objects | Intended setup |
| --- | --- |
| `Wheel_Front_L`, `Wheel_Front_R`, `Wheel_Rear_L`, `Wheel_Rear_R` | Wheel visual transforms and rest positions for the controller mounts |
| `Hub_Carrier_*` | Non-spinning hubs for steering and suspension, with brake calipers |
| `Axle_Housing_Front`, `Axle_Housing_Rear` | Rest reference frames for the existing suspension visuals |
| `Shock_*`, `Link_*`, with corresponding `_A` and `_B` empties | The named meshes and rest endpoints read by the existing builder |
| `Tie_Rod_Front_*`, `Halfshaft_Rear_*`, with corresponding `_A` and `_B` empties | Extra link meshes with chassis-side and per-hub endpoints for the visual binding |

In Blender, posing a hub moves the wheel, knuckle, coilover and attached links. The wheel pivot still spins independently. A front-left sample used 48 mm of compression with 18° of steering while a rear-right sample used 32 mm of droop. The mechanical links stayed seated. The left front tire cleared its tub and original flare at the sampled 0, 25, 30 and 35 mm compression poses at 0°, 18° and ±27°. At 48 mm it touched the existing flare. The exterior panel, tire and rim meshes match the previous source. Static clearance to the new front skid is 0.210 m. The model evaluates to 36,552 triangles.

The current deliverable is Blender geometry, pose controls and rest markers. In Unity the wheel controller can be reused. The extra links need visual bindings, including per-wheel rear hub bindings for independent half-shaft movement. The Unity prefab and controller were not exercised in this pass.

## Illustrated stance and front body refinement

The illustrated views are the proportion target for this revision. The side crops put the axle centers about 2.2 m apart when registered to the 4.00 m body length. The wider tire sections and larger sidewall silhouette also differ from the dimension callout. The model therefore uses a 2.22 m wheelbase and tires measuring 0.710 m in diameter by 0.298 m in section width. The prior rebuild measured 2.40 m at the wheelbase and used 0.627 × 0.205 m tires.

The three rally lamps now use 232 mm lenses on 278 mm centers, and the lamp bank sits higher above an open bumper intake. The hood has a convex cross-section and its nose sweeps back at the corners. The main headlamps were moved aft by 83 mm, enlarged and angled outward as separate lenses in the curved fenders. The mirror housings were enlarged and rotated in plan. The lower body tucks inward between the axles, concentrating the body volume above the wheel arches. Additional roof curvature softens the upper front silhouette into the side rails.

[Front, top and side comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Form_Refinement/Flash26_Front_Top_Side_Comparison.png) · [Front overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Form_Refinement/Flash26_Front_Registration.png) · [Top overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Form_Refinement/Flash26_Top_Registration.png) · [Six-view overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Form_Refinement/Flash26_Six_View_Overlay.png) · [Front three-quarter render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Form_Refinement/Flash26_Rebuild_Front.png)

Blender reopened the source at 4.000 × 1.750 × 1.480 m overall with 0.210 m of static undertray clearance. Each tire cleared its flare and outer fender in the modeled pose. All six panes overlap their seals. The source contains 12,755 mesh faces, including 12,409 quads, and evaluates to 26,780 triangles.

## Roof crown and fender profile revision

The roof crown now curves into the side rails through additional edge loops. The cross section carries the crown tangent into the rail, and the windshield and rear glass follow the revised roof edges. At coincident crown and rail corners, the median difference between surface normals went from about 43° to below 0.1° on both sides.

The main body was narrowed and the raised wheel-arch panels now define the widest part of the shell. Their profiles taper back into the front and rear panels at the arch ends. Measurements are the full width at the indicated longitudinal section.

| Cross section | Previous model | Revised model |
| --- | ---: | ---: |
| Door at body midpoint | 1.565 m | 1.519 m |
| Front body panel at axle | 1.731 m | 1.661 m |
| Rear body panel at axle | 1.750 m | 1.678 m |
| Flare to flare at either axle | 1.750 m | 1.750 m |

[Front and top reference, previous model and revised model](../../Blender/Renders/Vehicles/Flash26_Rebuild/Roof_and_Fender_Profile/Flash26_Front_and_Top_Comparison.png) · [Front grid overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Roof_and_Fender_Profile/Flash26_Front_Registration.png) · [Top grid overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Roof_and_Fender_Profile/Flash26_Top_Registration.png) · [Six-view overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Roof_and_Fender_Profile/Flash26_Six_View_Overlay.png) · [Elevated clay render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Roof_and_Fender_Profile/Flash26_Roof_Front_Three_Quarter.png)

Blender reopened the source. It measured 4.000 × 1.750 × 1.480 m overall, a 2.400 m wheelbase and 0.210 m of static undertray clearance. All four tires cleared the flares at the authored pose, and each of the six panes overlapped its seal. The revised build contains 10,849 faces, including 10,513 quads, and 22,800 evaluated triangles.

## Shoulder and glazing revision

The bonnet sides, door tops and rear quarters now share a curved section through the shoulder. The upper and lower meshes use the same tangent along their meeting edge. The windshield, door glass, quarter glass and rear window seat under their seals. The roof rails, cowl, window sills and rear pillar returns were remodeled to fill the openings around those seals.

[Left glazing close-up](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Glazing_Left_Closeup.png) · [Right glazing close-up](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Glazing_Right_Closeup.png) · [Front three-quarter render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Rebuild_Front.png) · [Rear three-quarter render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Rebuild_Rear.png)

| View | Blender render | Reference comparison |
| --- | --- | --- |
| Front | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Front_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Front_Registration.png) |
| Rear | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Rear_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Rear_Registration.png) |
| Left | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Left_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Left_Registration.png) |
| Right | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Right_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Right_Registration.png) |
| Top | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Top_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Top_Registration.png) |
| Bottom | [Render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Bottom_Orthographic.png) | [Grid comparison](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Bottom_Registration.png) |

[Six-view model sheet](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Orthographic_Grid.png) · [Six-view reference overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Shoulder_and_Glazing/Flash26_Six_View_Overlay.png)

The left and right overlays put the roof crown, bonnet line and wing close to the reference outlines. The illustrated wheels still sit farther inboard along the length of the car and appear larger than the tires built to the printed dimensions. Front and rear, the overall width and roof height register closely. The clay model’s headlight faces read smaller, and its bumper and sill openings differ from the illustrations. From above and below, the fender shoulders are slightly fuller than the reference crops, and the model uses a flatter undertray than the drawing.

Blender reopened the revised model and measured the dimensions below. All six pane meshes overlap their seal meshes, and the static tire-to-flare clearance check passed. The revised source has 10,165 mesh faces, including 9,845 quads, and 21,448 triangles.

## Initial rebuild

Flash 26 was rebuilt from an empty Blender scene using the updated [orthographic and dimension sheet](../../References/Images/Models/Flash%2026%20Orthographic%20and%20Detail%20Reference.png) and [construction sheet](../../References/Images/Models/Flash%2026%20Construction%20Reference.png). The new file contains neutral clay materials with separate material slots. UVs, livery, tire lettering, export, and Unity setup are deferred.

## Dimensions and comparison

| Measurement | Blender model |
| --- | ---: |
| Overall length × width × height | 4.000 × 1.750 × 1.480 m |
| Wheelbase | 2.400 m |
| Front and rear track | 1.466 m |
| Nominal tire diameter × section width | 0.627 × 0.205 m |
| Undertray clearance in the static modeling pose | 0.210 m |

The six orthographic views were cropped from the updated sheet and registered to a 0.25 m grid. Side views use overall length and height, end views use width and height, and plan views use length and width. The model views were rendered at 240 pixels per metre. Cyan marks the projected geometry over each crop.

[Cropped references on the grid](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Comparison/Flash26_Cropped_Reference_Grid.png) · [Model views on the grid](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Comparison/Flash26_Orthographic_Grid.png) · [Six-view overlay](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Comparison/Flash26_Six_View_Overlay.png) · [Left registration](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Comparison/Flash26_Left_Registration.png) · [Right registration](../../Blender/Renders/Vehicles/Flash26_Rebuild/Reference_Comparison/Flash26_Right_Registration.png)

The crop comparison guided the roof crown, bonnet slope, beltline, taper of the rear quarter glass, and wing height. The car follows the printed 2.40 m axle spacing and 205/60 R15 sizing. The painted side views depict a shorter axle spacing and larger tires after registration, leaving visible differences around the tires and arches in the overlay.

## Geometry and checks

- Separate hood, doors and glazing, flares, bumpers, spoiler, mirrors, wipers and light lenses. The cockpit includes an interior tub, driver seat, steering wheel, gauges, pedals and shifter. Separate wheel pivots carry the treaded tires and five-spoke rims. The underbody includes an undertray, axles, links, springs, dampers and dual exhaust.
- Blender reopened the saved source. Checks verified dimensions, axle spacing, undertray clearance, finite coordinates, positive face areas and material slot assignment. All four tire meshes cleared their flares in the static authoring pose. Steering and suspension travel were outside this static clearance check.
- The editable build contains 9,033 mesh faces, including 8,725 quads, and 19,180 triangles. The construction sheet lists an approximate target of 4,960 triangles. The current editable model is above that target.

[Front clay render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Flash26_Rebuild_Front.png) · [Rear clay render](../../Blender/Renders/Vehicles/Flash26_Rebuild/Flash26_Rebuild_Rear.png) · [Interior assembly](../../Blender/Renders/Vehicles/Flash26_Rebuild/Flash26_Rebuild_Interior.png) · [Topology view](../../Blender/Renders/Vehicles/Flash26_Rebuild/Flash26_Rebuild_Topology.png)

Validation used Blender 5.3.0 at `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`.
