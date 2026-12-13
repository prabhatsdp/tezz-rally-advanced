# Flash 72 clear-glass paint copies

All five Pulse 27 liveries have separate clear-glass Blender copies. The copied windshield, door windows, rear quarter windows and rear window use a thin glazing material with direct visibility, a faint tint and restrained reflections. The Default mirror and spare update is documented with its [Unity integration and validation](FLASH_72_UNITY_COLOR_SHOWCASE.md#default-mirrors-and-trim).

The painted source had an empty cabin. Each copy adds a compact interior in the editable `Cab_Interior` collection. The seats, dashboard, steering wheel, controls, floor and door cards are independent of the approved body meshes. The door cards follow their existing door hinges.

| Livery | Clear-glass source | Blender renders |
|---|---|---|
| Default | [Blender copy](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Default_ClearGlass.blend) | [Full vehicle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Default_FrontThreeQuarter.png) · [Cabin close-up](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Default_CabinDetail.png) |
| Yellow | [Blender copy](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Yellow_ClearGlass.blend) | [Full vehicle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Yellow_FrontThreeQuarter.png) · [Cabin close-up](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Yellow_CabinDetail.png) |
| Olive | [Blender copy](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Olive_ClearGlass.blend) | [Full vehicle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Olive_FrontThreeQuarter.png) · [Cabin close-up](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Olive_CabinDetail.png) |
| Blue | [Blender copy](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Blue_ClearGlass.blend) | [Full vehicle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Blue_FrontThreeQuarter.png) · [Cabin close-up](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Blue_CabinDetail.png) |
| Red | [Blender copy](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Red_ClearGlass.blend) | [Full vehicle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Red_FrontThreeQuarter.png) · [Cabin close-up](../../Blender/Renders/Vehicles/Flash72_ClearGlass/Red_CabinDetail.png) |

[Before and after at the same camera angle](../../Blender/Renders/Vehicles/Flash72_ClearGlass/ClearGlassComparison.png) · [Authoring script](../../Blender/Scripts/Modeling/glaze_flash_72_liveries.py)

## Validation

- All five painted sources retained their SHA-256 checksums.
- Reopened the five copies in Blender 5.3.0. Compared all 146 existing objects with their respective sources. Mesh coordinates, edges, faces, UVs, transforms, parents, collection membership, and the packed livery PNGs matched. The six window meshes use the new material.
- The seven interior meshes add 2,956 evaluated triangles per copy. They passed finite-coordinate, face-area, manifold-edge and cabin-bounds checks.
- Inspected a full-vehicle render and a cabin detail for each livery. The first draft reflected the broad studio lights across the glass. The final glazing reduced those reflections and shows the seats and steering wheel through the windshield and the seats through the side glass.
- The rendered checks used Cycles CPU in Blender at `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Blender emitted temporary-directory and desktop-thumbnail-cache warnings while the files and renders saved successfully.

The clear-glass treatment is delivered for all five copies.
