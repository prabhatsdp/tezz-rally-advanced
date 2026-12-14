# Pulse 27 Rally Trim variant pack

The pack contains **Ivory Apex**, **Solar Flare**, **Trail Ghost**, **Glacier Bolt**, and **Crimson Rush** in the earlier ivory, yellow, olive, blue, and red palettes. The drivable prefabs and standalone input and camera rig are together in [Pulse27](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27). The [setup guide](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Pulse27/SETUP.md) covers level placement, all controls, colors, suspension, wipers, cameras, and mirrors.

The [five Blender files](../../Blender/Assets/Vehicles/Pulse27/RallyTrim) reopened with matching geometry, UVs, pivots, and local transforms across **175 vehicle objects and 50,413 triangles**. Each file's packed 2048 px texture matched its earlier livery atlas byte for byte. The Unity prefabs share the existing [Rally Trim FBX](../../TezzRally/Assets/TezzRally/Art/Models/Vehicles/Pulse27_RallyTrimVisual.fbx). Four Prefab Variants apply their own materials and color defaults to one Default base. No additional Unity mesh copies are needed.

The Default base carries the custom tuning from the saved Rally Trim Playground, including the **−12 cm** ride height and **12.5 cm** independent compression travel. The vehicle prefabs keep the tire lettering, flat spare, clear windows, wiper rig, three mirrors, and physical and visual axles. The pack uses the existing controller and shaders. The earlier showcase and test scenes were preserved.

The Pulse 27 rename preserved Unity GUIDs for the five prefabs, shared model, level rig, and playground. The amber lettering now reads **PULSE 27** on the four road tires and spare. The playground and level rig display **Pulse 27** in the HUD, and both use the same starting tune under its new preset label.

## Verification

In Unity Play Mode, the five instances were tested in a temporary level with an asphalt box collider, a spawn, and the supplied camera and input rig. The test linked the rig to each truck using the same Inspector references described in the guide.

- Each color used the corresponding livery, body, and flare materials, with valid color bindings. Changing the bonnet stripe left the side sweep intact. Reset restored the starting stripe. Yellow and Red retained individual nose controls.
- The two Tire Lettering controls changed their own ink on all four road tires and the spare for each variant. The other ink, rubber, and other trucks kept their colors. Reset restored the original ivory and amber.
- All five retained shared mesh references, printed tires and spare, articulation, and the saved suspension and brake values. Each truck accelerated, spun its wheels, braked with **B**, and locked both rears with **Space** in separate test runs.
- **J** started and parked the wipers on every truck. Chase and Cockpit could be selected, and the Cockpit camera rendered all three mirrors for every variant.
- The five finishes were inspected in the [Unity lineup](../../Blender/Renders/Vehicles/Pulse27_RallyTrim/Pulse27_RallyTrim_Variants.png). The temporary level and test harness were kept outside the published pack.

Blender 5.3.0 ran from `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender`. Unity 6000.6.9f1 ran from `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
