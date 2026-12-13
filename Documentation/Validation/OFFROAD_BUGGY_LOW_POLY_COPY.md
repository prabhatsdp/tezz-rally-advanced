# Off-road buggy low-poly copy

The separate [Blender modeling copy](../../Blender/Assets/Vehicles/OffroadBuggy/Vehicle_OffroadBuggy_01_LowPoly.blend) rematches vehicle 11, row 3, column 1 of the off-road collection. It lives in the same folder as the original model and the earlier modeling refinement. The copy uses its own [1024 × 1024 sRGB livery atlas](../../Blender/Textures/Vehicles/T_OffroadBuggy_Livery_LowPoly.png). This is a modeling delivery. Export and Unity work for the copy are pending separately.

## Reference grid

The 320 × 220 source crop is enlarged to 960 × 660. Each small grid square spans 24 pixels in the enlarged image, or eight pixels of the original sheet. The reference and modeled front three-quarter view share this grid. Roof lamp, headlamp, bumper lamp and visible hub centers guided camera alignment and part placement.

| Landmark | Reference crop, enlarged pixels | Low-poly copy, projected pixels |
|---|---:|---:|
| Near headlight lens center | (350, 405) | (335, 400) |
| Far headlight lens center | (140, 379) | (147, 373) |
| Near front hub center | (529, 516) | (546, 514) |
| Near rear hub center | (824, 452) | (845, 439) |

Across nine picked landmarks, the root-mean-square image distance fell from 46 px in the earlier cropped comparison to 16 px in the aligned copy. This reflects both the remodel and the fitted camera. The largest remaining offset is at the near rear hub, roughly one grid cell. The reference supplies one illustrated angle and no orthographic dimensions. The rear, interior and underside remain interpretations.

## Model and fit

- Rebuilt the bonnet with a higher crown through its middle stations, wider curved shoulders and a rolled-down nose. The roof, fenders, tires and lamp housings use larger planar faces to retain the faceted style.
- Retopologized the model from 56,500 to **23,622** evaluated triangles. The copy measures **2.796 m wide × 4.194 m long × 2.487 m high**. The 1.136 m nominal tires use centered independent axle pivots. The wheelbase is 2.473 m and the track is 2.27 m.
- The tire sidewalls extend **63 mm beyond the front fender lips** and **48 mm beyond the rear lips**. The resting arch clearances are 39 mm front and 38 mm rear, with all four treads within 1.4 mm of the reference plane. Blender triangle intersection checks found no tire overlaps with the guards or their inner bridges.
- The doors are fixed closed in the continuous painted body sides. Their shut lines and handles remain visible, and the windows remain separate transparent panes. The lamp lenses retain emission.
- Blender 5.3.0 reopened the copy and resolved its relative texture. Checked finite mesh coordinates, UVs, face normals, duplicate and degenerate faces, and wheel-pivot placement. The executable used was `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Both earlier Blender files and the original FBX retained their existing hashes.

## Renders

[Fine reference grid](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/ReferenceGrid.png) · [Matched grid comparison](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/GridComparison.png) · [Front three-quarter](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/ReferenceAngle.png) · [Front](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/Front.png) · [Side](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/Side.png) · [Rear](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/Rear.png) · [Elevated](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/Elevated.png) · [Wheel and fender detail](../../Blender/Renders/Vehicles/OffroadBuggy_LowPoly/WheelDetail.png)
