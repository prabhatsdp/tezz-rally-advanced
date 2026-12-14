# Modern Rally Coupe validation

The [refined low-poly model](MODERN_RALLY_COUPE_REFINEMENT.md) uses the original recorded here as its comparison baseline.

**Scope** — `Vehicle_ModernRallyCoupe_01` was the only planned and completed ID for step 14.5. Pending asset IDs for this request are none. This is a separate asset with a plain test finish. The reference led the wide-arch coupe silhouette, glasshouse, angular lamps, twin scoops, high rear wing, cockpit and visible underbody. I used the 1.77 m front-view callout as hub track. The detailed cabin and hidden suspension packaging are stylized interpretations of the sheets. [Model reference](../../References/Images/Models/ModernRallyCoupe/ModelReference.png) · [Construction reference](../../References/Images/Models/ModernRallyCoupe/ConstructionReference.png)

## Deliverables

| Item | Path |
|---|---|
| Editable family | [Vehicle_ModernRallyCoupe_01.blend](../../Blender/Assets/Vehicles/ModernRallyCoupe/Vehicle_ModernRallyCoupe_01.blend) |
| Plain satin base color | [Blender image](../../Blender/Textures/Vehicles/ModernRallyCoupe/T_ModernRallyCoupe_TestPaint.png) · [Unity image](../../TezzRally/Assets/TezzRally/Art/Textures/Vehicles/ModernRallyCoupe/T_ModernRallyCoupe_TestPaint.png) |
| Export and staging | [FBX](../../Blender/Exports/Vehicles/Vehicle_ModernRallyCoupe_01.fbx) · [Manifest](../../Blender/Exports/Vehicles/Vehicle_ModernRallyCoupe_01.asset.json) · [Staged model](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_ModernRallyCoupe_01.fbx) |
| Unity | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_ModernRallyCoupe_01.prefab) · [Neutral showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vehicles/ModernRallyCoupeShowcase.unity) |
| Reproduction | [Modeling script](../../Blender/Scripts/Modeling/create_modern_rally_coupe.py) · [Export recipe](../../Config/Vehicle_ModernRallyCoupe_01.json) · [Showcase and Play Mode checks](../../TezzRally/Assets/TezzRally/Scripts/Editor/ShowcaseBuilder/ModernRallyCoupeShowcase.cs) |

## Geometry and engineering

| Measurement | Reference or target | Authored |
|---|---:|---:|
| Overall length | 4.42 m | 4.410 m |
| Overall width | 2.06 m | 2.060 m |
| Overall height | 1.52 m | 1.519 m |
| Wheelbase | 2.60 m | 2.600 m |
| Hub track | 1.77 m | 1.770 m |
| Tire | 245/70 R16 | 0.245 m width, 0.7494 m nominal diameter |

| Geometry | Evaluated triangles |
|---|---:|
| LOD0 | 25,540 |
| LOD1 | 14,552 |
| Three collider proxies | 36 |

- LOD0 includes 4,188 body-panel triangles, 2,396 in glazing and cockpit, 2,608 in fascias and lights, 684 in aero and hardware, 14,728 in wheels and suspension, and 936 in the underbody. The inspection asset exceeds the standard 2,500–6,000 triangle rally-vehicle target. The modeled cockpit, detailed wheels and separate surfaces support close inspection. LOD1 simplifies tread, rims and tires and removes small hardware while keeping the main silhouette, closures and wheel hierarchy. Use the measured LOD counts when evaluating mobile suitability.
- Blender reopened the saved source and reloaded the relative-path 16 × 16 sRGB image. The 538 evaluated visual and collision meshes have UVs and finite vertices and normals. Within each mesh the checks found zero coincident vertices at 7 decimal places, zero near-zero-area faces, zero open or non-manifold edges and zero inconsistent manifold edge windings. LOD1 is hidden in the Blender review viewport. The shared exporter temporarily reveals those meshes for FBX selection and restores their prior visibility.
- Knuckles and wheel spin have independent pivots, the doors have hinge empties, and the interior and underside are separately editable. The Blender tire and tread surface checks covered droop to 55 mm and bump to 40 mm with front steering sampled from −22° to +22°. At 55 mm bump, ±18° remained clear and the outer steering extreme touched the corresponding front fender. Straight rear tires cleared to 55 mm bump. At 70 mm bump the sampled tires intersected the arches. These are sampled visual-fit ranges for the authored model. Suspension settings and steering limits for driving remain a separate task.

## Appearance and Unity checks

- Reviewed front and rear three-quarter views, aligned orthographics, an elevated chase angle, cockpit, underside, body-panel edges and the paint UV checker. Uniform gray made the wing mounts, panel returns and front lamp fit visible. The front brows and rear closures received a fit pass, and the distance LOD retains relief along the tire shoulders. The plain paint uses projected UVs at panel breaks. A future graphic that crosses separate panels would need a dedicated livery layout. [Front](../../Blender/Renders/Vehicles/ModernRallyCoupe/Front_ThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/ModernRallyCoupe/Rear_ThreeQuarter.png) · [Side](../../Blender/Renders/Vehicles/ModernRallyCoupe/Side_Profile.png) · [Cockpit](../../Blender/Renders/Vehicles/ModernRallyCoupe/Cockpit_Detail.png) · [Underbody](../../Blender/Renders/Vehicles/ModernRallyCoupe/Underbody.png) · [Panel topology](../../Blender/Renders/Vehicles/ModernRallyCoupe/Panel_Topology.png) · [UV checker](../../Blender/Renders/Vehicles/ModernRallyCoupe/UV_Check.png)
- Unity 6000.6.9f1 and URP 17.6.0 compiled and imported the FBX in an isolated project copy using the workspace model and texture GUIDs. The resulting prefab has metre scale, positive-Z forward, a normalized root and `Visual` and `Collision` subtrees. Unity preserved the measured wheel pivot positions, named LOD renderers and UV channel and applied the authored-normal import settings. The prefab uses the measured wheel radius on all four WheelColliders. The material checks confirmed the original plain gray PNG resolved into URP Lit and the glass used the transparent queue.
- In Play Mode, the single Rigidbody and three body colliders settled over the plane with all four wheel contacts and root height about −1 mm from the authored rest position. The capture forced each LOD at the same elevated view for comparison. Graphics captures ran on Apple Metal. Device performance, mobile frame rates, dynamic steering and handling, and opening-panel animation remain unmeasured. [Unity front](../../Blender/Renders/Vehicles/ModernRallyCoupe/Unity_Front.png) · [Unity rear](../../Blender/Renders/Vehicles/ModernRallyCoupe/Unity_Rear.png) · [Elevated LOD0](../../Blender/Renders/Vehicles/ModernRallyCoupe/Unity_Elevated_LOD0.png) · [Elevated LOD1](../../Blender/Renders/Vehicles/ModernRallyCoupe/Unity_Elevated_LOD1.png)
- The first sandboxed Unity run could not write its asset database. Running the installed editor against the isolated copy with host permissions succeeded. The first Play Mode check picked a nested model transform sharing the vehicle ID. Looking up the single Rigidbody root resolved it. Blender's desktop thumbnail cache emitted a write warning. The independent source reopen, texture read and render checks succeeded. Existing scene, vehicle and art edits elsewhere in the workspace were preserved, and no user edits were detected on the new asset.

Blender 5.3.0 ran from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Unity 6000.6.9f1 ran from `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
