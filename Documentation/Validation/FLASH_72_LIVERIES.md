# Flash 72 paint variants

Five independent Blender files use the approved [Flash 72 wheel-stance model](../../Blender/Assets/Vehicles/Flash72/Vehicle_Flash72_01_WheelStance.blend). The art follows the attached Pulse 27 screenshot. Its large ivory, navy, and orange truck defines the default. The four smaller trucks define the yellow, olive, blue, and red options. The decals say **PULSE**, **RALLY TEAM**, and **27**. On the rear, the visible body graphics continue around the tailgate.

| Variant | Blender source | 2048 × 2048 sRGB atlas | Inspection renders |
|---|---|---|---|
| Default | [Ivory, navy and orange](../../Blender/Assets/Vehicles/Flash72/Liveries/Vehicle_Flash72_01_Livery_Default.blend) | [Default PNG](../../Blender/Textures/Vehicles/Flash72/T_Flash72_Livery_Default.png) | [Front](../../Blender/Renders/Vehicles/Flash72_Liveries/Default_FrontThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_Liveries/Default_RearThreeQuarter.png) |
| Yellow | [Golden yellow and charcoal](../../Blender/Assets/Vehicles/Flash72/Liveries/Vehicle_Flash72_01_Livery_Yellow.blend) | [Yellow PNG](../../Blender/Textures/Vehicles/Flash72/T_Flash72_Livery_Yellow.png) | [Front](../../Blender/Renders/Vehicles/Flash72_Liveries/Yellow_FrontThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_Liveries/Yellow_RearThreeQuarter.png) |
| Olive | [Olive and khaki](../../Blender/Assets/Vehicles/Flash72/Liveries/Vehicle_Flash72_01_Livery_Olive.blend) | [Olive PNG](../../Blender/Textures/Vehicles/Flash72/T_Flash72_Livery_Olive.png) | [Front](../../Blender/Renders/Vehicles/Flash72_Liveries/Olive_FrontThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_Liveries/Olive_RearThreeQuarter.png) |
| Blue | [Blue, navy and orange](../../Blender/Assets/Vehicles/Flash72/Liveries/Vehicle_Flash72_01_Livery_Blue.blend) | [Blue PNG](../../Blender/Textures/Vehicles/Flash72/T_Flash72_Livery_Blue.png) | [Front](../../Blender/Renders/Vehicles/Flash72_Liveries/Blue_FrontThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_Liveries/Blue_RearThreeQuarter.png) |
| Red | [Red and charcoal](../../Blender/Assets/Vehicles/Flash72/Liveries/Vehicle_Flash72_01_Livery_Red.blend) | [Red PNG](../../Blender/Textures/Vehicles/Flash72/T_Flash72_Livery_Red.png) | [Front](../../Blender/Renders/Vehicles/Flash72_Liveries/Red_FrontThreeQuarter.png) · [Rear](../../Blender/Renders/Vehicles/Flash72_Liveries/Red_RearThreeQuarter.png) |

[Five-livery lineup](../../Blender/Renders/Vehicles/Flash72_Liveries/LiveryLineup.png) · [Blender and atlas authoring script](../../Blender/Scripts/Modeling/paint_flash_72_variants.py)

## Blender validation

- Both existing Flash 72 Blender files retained their SHA-256 checksums.
- Reopened all five new files in Blender 5.3.0. Compared every vehicle object's parent, collection membership, transforms and mesh vertex, edge and polygon data with the approved source. All 146 vehicle objects and 38,312 evaluated triangles match in each copy. The vehicle retains its wheel and steering pivots and all 24 separate lens objects.
- Each file has its own packed 2048 × 2048 sRGB atlas and workspace-relative PNG path. The packed data matches the external file. The same livery UV layout covers 13 exterior panels in each file. The glazing has full opacity and zero transmission. Emission is a material treatment on existing lenses.
- Inspected all ten front and rear three-quarter renders. They show readable lettering on both sides, graphics continuing onto the bed and front fascia, and consistent vehicle proportions.
- Blender ran from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. The first compositor draft could not use Metal in the sandbox, so the final renders used the CPU compositor. Blender emitted desktop thumbnail-cache and temporary-path warnings. The models, PNGs and review renders saved and reopened.

All five requested paint treatments are complete. This pass changed Blender UVs and materials. FBX export and Unity integration remain separate work.
