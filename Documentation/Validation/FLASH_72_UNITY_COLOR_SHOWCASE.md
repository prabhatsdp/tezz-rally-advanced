# Flash 72 Unity paint controls and showcase

The [Flash 72 Color Showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vehicles/Flash72ColorShowcase.unity) places the five clear-glass variants at native scale on one plane. The scene uses a warm key, cool fill, warm rim, soft shadows, a fog gradient, and the project's Golden Hour post-processing profile.

| Variant | Unity prefab | Export and import | Inspector controls |
|---|---|---|---:|
| Default | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_Default.prefab) | [FBX](../../Blender/Exports/Vehicles/Vehicle_Flash72_01_Default.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_Flash72_01_Default.asset.json) | 31 |
| Yellow | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_Yellow.prefab) | [FBX](../../Blender/Exports/Vehicles/Vehicle_Flash72_01_Yellow.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_Flash72_01_Yellow.asset.json) | 27 |
| Olive | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_Olive.prefab) | [FBX](../../Blender/Exports/Vehicles/Vehicle_Flash72_01_Olive.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_Flash72_01_Olive.asset.json) | 26 |
| Blue | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_Blue.prefab) | [FBX](../../Blender/Exports/Vehicles/Vehicle_Flash72_01_Blue.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_Flash72_01_Blue.asset.json) | 26 |
| Red | [Prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_Red.prefab) | [FBX](../../Blender/Exports/Vehicles/Vehicle_Flash72_01_Red.fbx) · [Unity manifest](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Vehicle_Flash72_01_Red.asset.json) | 27 |

## Using the Inspector

Open the showcase, select a car's root in the Hierarchy, and edit **Vehicle Color Customizer**. You can also drag any of the five prefabs into another scene and change its colors independently. **Reset to Starting Colors** restores that particular livery's defaults.

The controls include body paint, bonnet stripe, pinstripe, roof paint, rear quarter, side sweep, accent stripes, and the separate nose accent on Yellow and Red. The trim controls cover front and rear bumpers, grille, tailgate insert, roof rack, bed roll cage, flares, rocker cladding and rock sliders. Wheels, tread, rim lips, chassis and axles, skid plate, exhaust, tow eyes, window seals, and glass have their own controls. The glass picker exposes alpha for opacity. Lower opacity makes the interior easier to see.

For another model, add the same component and use **Setup and Renderer Bindings** to set up the color groups, renderer slots and shader properties. Ordinary color controls work with a material color property. A painted atlas needs masks if its regions should change independently. The supplied shader accepts two RGBA masks for up to eight independently tinted regions. It preserves the source texture at the starting palette. The Flash 72 masks protect the door lettering and the race number.

## Default mirrors and trim

The Default clear-glass source has reshaped door mirrors, a cabin mirror mounted above the windshield, and a flat spare secured on a low bed cradle. Blender's geometry check found no intersections between the spare and the bed floor, liners, or cage. The revised Default export has 41,450 evaluated triangles at approximately 2.006 × 1.984 × 4.200 m in Unity coordinates. [Blender source](../../Blender/Assets/Vehicles/Flash72/Liveries/ClearGlass/Vehicle_Flash72_01_Livery_Default_ClearGlass.blend) · [Rear render](../../Blender/Renders/Vehicles/Flash72_Unity/DefaultTrim/Flash72DefaultBlenderBed.png)

In the [Off-road Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirOffRoadPlayground.unity), switch to **Cockpit** and hold **A / D** to glance toward either side mirror. The three mirror panes render the reflected view from the driver eye position. On level tarmac, the cabin mirror's center sightline points straight back and parallel to the road through the clear rear window. Unity verified all three views using objects placed behind the truck, then captured the normal scene after removing the test objects. [Cockpit](../../Blender/Renders/Vehicles/Flash72_Unity/DefaultTrim/Flash72DefaultCockpit.png) · [Right mirror](../../Blender/Renders/Vehicles/Flash72_Unity/DefaultTrim/Flash72DefaultRightMirror.png) · [Reflection check](../../Blender/Renders/Vehicles/Flash72_Unity/DefaultTrim/Flash72DefaultCockpitMirrors.png) · [Flat spare in Unity](../../Blender/Renders/Vehicles/Flash72_Unity/DefaultTrim/Flash72DefaultFlatSpare.png)

The Default customizer exposes **Suspension**, **Side Steps / Rock Sliders**, **Door Handles**, **Side Mirror Housings**, **Rim Spokes**, **Rim Bolts**, and **Rim Lips** independently. The Off-road suspension control binds the visible articulated shocks and arms. Unity checked that changing one of the seven controls leaves the others' material values intact. The Default FBX and prefab asset GUIDs were retained. The two existing scenes consume the updated Default through their prefab references, and all five showcase instances passed the Play Mode wheel-pivot and glass-tint checks. The Off-road driving regression passed as well.

## Initial color-showcase validation

- Blender 5.3.0 exported each saved clear-glass source using metre scale and the shared FBX settings. All five exports and staged FBXs match byte for byte. Unity imported 41,268 evaluated triangles per variant within 1.910 × 1.984 × 4.200 m visual bounds. The transparent panes, interior, and individual wheel and steering transforms imported.
- Unity 6000.6.9f1 with URP 17.6.0 built the five prefabs and saved the showcase. Editor checks verified that each binding targets an existing shader property, that the bonnet and side-sweep controls are independent, and that two instances using the same trim material keep separate color values.
- Play Mode loaded all five customizers, verified wheel pivot positions, applied a glass opacity change without modifying the shared material, and restored each starting tint on reset.
- Inspected the Desktop-quality Metal captures. The color comparison shows independent edits to the bonnet stripe, side sweep, front bumper, and roof rack. The scene and prefabs retain the starting colors. Transparent glazing was adjusted after the first render to improve cabin visibility.
- The sandbox blocked Unity's package-manager local socket on the first attempt. The installed Editor ran successfully against a temporary project copy with access to its native services. The verified assets and their Unity metadata were published to the workspace. Executables were `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` and `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.

The showcase uses the authored detail level with independent wheel pivots.

[Unity lineup](../../Blender/Renders/Vehicles/Flash72_Unity/Flash72_Unity_Lineup.png) · [Inspector recoloring comparison](../../Blender/Renders/Vehicles/Flash72_Unity/Flash72_Unity_ColorComparison.png) · [Runtime color customizer](../../TezzRally/Assets/TezzRally/Scripts/Runtime/VehicleColorCustomizer.cs) · [Blender export and mask script](../../Blender/Scripts/Export/export_flash72_showcase.py)
