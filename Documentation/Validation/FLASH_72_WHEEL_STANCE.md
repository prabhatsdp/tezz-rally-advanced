# Flash 72 wheel stance revision

The [editable revision](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01_WheelStance.blend) is a copy of the [original Blender model](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01.blend). The original file and the [reference sheet](../../References/Images/Models/Flash%2072%20and%20Pulse%2027%20Reference%20Sheet.png) retained their SHA-256 checksums. The scope was the four road wheels and the nearby geometry needed to fit them.

## Seven-view comparison

The front and rear three-quarter reference views show more exposed tire shoulder than the original Blender model. The left elevation shows the diameter against the body and the top view makes the lateral position easier to compare. The front, rear and underbody views show the broader track and the adjusted axle ends.

Both Blender models were rendered with the same camera and framing for each view. The illustrated reference crops were scaled independently to comparable size. The front and rear three-quarter reference camera angles are estimates.

- [Front and rear three-quarter comparison](../../Blender/Renders/Vehicles/Flash72_WheelStance/ThreeQuarterComparison.png)
- [Front, left, rear, top and underbody comparison](../../Blender/Renders/Vehicles/Flash72_WheelStance/OrthographicComparison.png)

## Dimensions and fit

| Measurement | Original | Revised |
|---|---:|---:|
| Road tire diameter | 822 mm | 910 mm |
| Road tire width | 290 mm | 330 mm |
| Front and rear track | 1,510 mm | 1,580 mm |
| Outside tire width | 1,800 mm | 1,910 mm |
| Tire shoulder beyond each flare | 50 mm | 105 mm |
| Wheelbase | 2,690 mm | 2,690 mm |

The diameter grew above the existing rim bead, which thickened the sidewalls and preserved the rim diameter. Each wheel center moved 35 mm outward and 44 mm upward. The axles, hubs, lower suspension mounts and steering linkage were adjusted to follow. The wheel openings were widened toward the middle of the truck and raised locally. The rear bed liners were recessed at their lower edge for inboard tire clearance.

Blender 5.3.0 reopened the revision and verified the independent wheel pivots, opaque materials and original object hierarchy. Both files have 38,312 evaluated triangles. Mesh checks passed for finite coordinates, face areas, face winding and manifold edges. All four tires sit within 0.1 mm of the ground plane, with zero intersections against the arches and nearby body or running gear at rest. The nearest sampled tire vertices clear the front flares by about 35 mm and the rear flares by about 25 mm. The rear bed liners have about 16 mm of clearance at the nearest tire vertices.

The front flares clear the tires at ±15° and ±22° in the static test. The original and revised models both show inboard interference with the chassis or suspension at those steering angles. Full steering and suspension travel remain future rigging work. Blender emitted a sandboxed temporary-directory warning while the saved asset and all seven renders completed. The checks ran with `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`.

## Blender files and individual views

- [Revised model](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01_WheelStance.blend) · [Original model](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01.blend) · [Revision script](../../Blender/Scripts/Modeling/revise_flash_72_wheels.py)
- [Front three-quarter](../../Blender/Renders/Vehicles/Flash72_WheelStance/FrontThreeQuarter.png) · [Rear three-quarter](../../Blender/Renders/Vehicles/Flash72_WheelStance/RearThreeQuarter.png) · [Front](../../Blender/Renders/Vehicles/Flash72_WheelStance/Front.png) · [Left](../../Blender/Renders/Vehicles/Flash72_WheelStance/Side.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_WheelStance/Rear.png) · [Top](../../Blender/Renders/Vehicles/Flash72_WheelStance/Top.png) · [Underbody](../../Blender/Renders/Vehicles/Flash72_WheelStance/Underbody.png)

The wheel stance revision is complete for `Vehicle_Flash72_01`. UVs, textures, lower LODs, exports, and Unity setup remain outside this Blender modeling pass.
