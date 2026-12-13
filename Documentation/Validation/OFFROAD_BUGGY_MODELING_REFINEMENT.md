# Off-road buggy modeling refinement

Revised `Vehicle_OffroadBuggy_01` in Blender for closer agreement with vehicle 11, row 3, column 1 of the [off-road collection](../../References/Images/Models/Low-Poly%20Off-Road%20Vehicle%20Collection.png). The editable [refinement source](../../Blender/Assets/Vehicles/OffroadBuggy/Vehicle_OffroadBuggy_01_Refined.blend) and its [sRGB livery atlas](../../Blender/Textures/Vehicles/T_OffroadBuggy_Livery_Refined.png) are separate revision files. The finished modeling pass is ready for review. Export, game LODs and Unity integration for this revision are pending separately.

The [subsequent low-poly copy](OFFROAD_BUGGY_LOW_POLY_COPY.md) records the finer grid and faceted topology requested after this pass.

## Reference measurements

Measurements use the front three-quarter view. The source is a single illustration with no orthographic scale, so image ratios guide the shape and the Blender measurements describe the constructed model. The visible reference silhouette spans approximately 840 px in the enlarged crop. The near front tire spans about 230 px vertically and the windshield glass about 115 px. The model columns use visible-part masks from their respective comparison cameras.

| Landmark | Reference | Previous model | Refined model |
|---|---:|---:|---:|
| Visible near front tire height ÷ silhouette width | ~27–28% | 22.8% | 30.1% |
| Visible windshield glass height ÷ silhouette width | ~14% | 19.6% | 15.6% |
| Nominal tire diameter | Inferred | 0.99 m | 1.184 m |
| Track width between wheel centers | Inferred | 2.12 m | 2.33 m |
| Outboard sidewall relative to outer fender lip | Exposed | ~5 cm recessed | ~5 cm exposed |
| Tire-to-fender clearance at the crown | Visible gap | ~5 cm | ~7 cm |

The reference favors a short curved hood, crown in the roof, rounded windshield corners, low roof rack and a dark wheel center within a sand-colored rim. The refinement reshapes the bonnet, roof, glass frames, door skins and rear deck. It draws the fenders up off the tires and blends their inner shoulders into the body. The near tire reads slightly larger than in the illustration and the windshield remains slightly taller in the comparison view. The rear, interior and underside are interpretations guided by the visible style.

## Blender verification

- Blender 5.3.0 at `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` reopened the revision and resolved the relative texture link. The native model has 56,500 evaluated triangles and measures 2.926 m wide, 4.194 m long and 2.511 m high in Blender.
- Checked finite mesh coordinates, normals and UVs, no degenerate or duplicate faces, correct centered wheel pivots, common tire contact at ground level, fender crown clearance and exposed outer sidewalls. A triangle intersection check found zero overlaps between the tires and their fenders or inner bridges in the rest pose. Both doors swung independently with their panels, glass, frames and hardware attached. The lamps retain emissive lenses.
- Inspected the closed body in front three-quarter, front, side, rear and elevated renders, then inspected the doors in an open pose and the tread-to-fender fit in a closeup. This is a visual fit check of the model and displayed door poses. Suspension travel and steering clearance under motion belong to the future vehicle setup.
- The original Blender source, FBX and staged FBX retain their previous hashes. The refinement did not replace an existing Unity asset.

## Images

[Reference, previous model and refinement](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Comparison.png) · [Front three-quarter](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/ReferenceAngle.png) · [Front](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Front.png) · [Side](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Side.png) · [Rear](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Rear.png) · [Elevated](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Elevated.png) · [Doors open](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/Cabin.png) · [Tread and fender detail](../../Blender/Renders/Vehicles/OffroadBuggy_Refined/WheelDetail.png)
