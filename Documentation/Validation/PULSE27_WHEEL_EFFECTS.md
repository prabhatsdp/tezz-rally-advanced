# Pulse27 wheel effects playground

Open the [Wheel Effects Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimWheelEffectsPlayground.unity) in Unity. In Play Mode, use **1** for tarmac braking, **2** for sand and split grip, **8** for mud, **9** for wet clay, and **0** for gravel. Accelerate and use **B** or **Space** to see rubber marks and tire smoke under a tarmac skid. Sand, gravel, mud, and clay also leave tracks under ordinary rolling. At the split-grip section, stay over the center seam and brake to see sand tracks and rubber streaks in the same pass.

[Desktop preview](Pulse27_Wheel_Effects_Desktop.jpg) · [Mobile Low split-grip preview](Pulse27_Wheel_Effects_Mobile.jpg)

## Ground finishes and ruts

Set **Finish** in the profile's **Marks** foldout. **Tinted Overlay** uses the assigned color for rubber or colored deposits. **Darken Surface** retains the ground's own color and texture and uses **Surface Darkening** to deepen the tread. **Shaded Rut** adds a floor and light-catching shoulders. For a rut in the ground's own tone, set **Surface Darkening** to `0` and tune **Relief Depth**, **Rut Width**, and **Rim Highlight**.

For actual geometry movement, add **Wheel Ground Rut Receiver** to the ground collider's object or a parent. Assign a Unity Terrain or a readable render mesh with enough subdivisions across the tire tread. A Unity Terrain needs heightmap samples finer than the requested rut width and some starting height available for the depression. Raise **Ground Displacement** in the visual profile above zero. **Rolling Displacement** controls the fraction applied under normal rolling. The receiver's **Maximum Depth** caps the result and **Update Interval** batches geometry updates.

**Mud straight** in the copied scene already has a receiver and a subdivided render mesh. It depresses that mesh as the Pulse27 drives. The receiver works on a private runtime copy of the mesh or Terrain Data and uses the authored driving collider for contact. Use **Clear Ground Ruts** on the receiver to restore the original geometry during Play Mode. For a coarse plane or imported mesh, start with **Shaded Rut** and use actual displacement when the surface provides enough vertices. [Terrain heightmap updates](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/terraindata/setheightsdelaylod)

## Edit the look

1. Select the Pulse27 in the copied scene and locate **Wheel Surface Effects**. Its [Surface Library](../../TezzRally/Assets/TezzRally/Settings/WheelEffects/Pulse27_SurfaceEffects.asset) maps the physics profile on the ground collider to the visual profile used by each tire.
2. Open a [WheelFX profile](../../TezzRally/Assets/TezzRally/Settings/WheelEffects) to change the ground marks or add and tune particle layers. Duplicate a shared profile and change its library binding to make a variation.
3. To use a variation on one strip of track, add **Wheel Surface Effects Override** to its collider's GameObject or a parent. Assign a profile directly. **Sand approach**, **Gravel straight**, **Mud straight**, and **Wet Clay straight** already have overrides you can edit. Use **WheelFX_Dirt** for an earth track with dust and rut shading. The same override works on Terrain colliders, planes, and track meshes.
4. Type and base shape come from each layer's **Prefab**. The supplied [Particle System prefabs](../../TezzRally/Assets/TezzRally/Prefabs/WheelEffects) cover smoke, dust, sand grains, stones, mud clumps, and water spray. Each uses four silhouette tiles. **Shape Variants** limits the eligible tiles and also works with mesh particle prefabs containing multiple meshes. Duplicate a prefab to edit gravity, noise, rendering, or that emitter's live count. Start a new Play session after swapping prefabs, sheet settings, or lifetime fade curves on a running car. [Unity particle starting frames](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/particlesystem/texturesheetanimationmodule/startframe)

| To change | Use |
| --- | --- |
| Tread design | The mark material's **Tread Texture**. Duplicate the material to give one profile a different texture. |
| Mark color and strength | **Color**, **Rolling Opacity**, and **Skid Opacity**. Set Rolling Opacity to zero for skid-only marks. |
| Mark detail and width | **Width Multiplier**, **Segment Spacing**, and **Texture Repeat Metres**. Smaller spacing follows tighter curves and uses more segments. |
| Mark fit | **Ground Offset** and **Project Edges**. Projection fits the strip edges to the active ground collider. |
| Mark duration | **Lifetime**, **Fade Time**, and **Vanish Distance**. Camera distance fade begins at 75% of Vanish Distance. |
| Rolling emission | **Rolling Particles Per Metre** and **Rolling Rate By Speed**. Use a positive rate on sand, dirt, and similar surfaces so they emit during ordinary rolling. |
| Skid emission | **Skid Particles Per Second**, **Skid Rate By Intensity**, **Skid Rate By Speed**, **Minimum Slip Speed**, and **Skid Slip**. The two curves multiply together. The speed curves use **Speed At Full Emission** as their right endpoint. A slip value of 1 is the selected surface's peak-grip slip. |
| Particle shape, color, size, and alpha | **Prefab**, **Shape Variants**, **Color**, **Color Variation**, **Size**, **Size By Intensity**, **Aspect**, **Rotation**, and **Opacity** in each layer. Enable **Override Opacity Over Lifetime** to use a curve specific to that surface. |
| Throw shape and reach | **Throw Speed**, **Lift Speed**, **Spread Angle**, **Speed At Full Throw**, **Vehicle Velocity Inherit**, **Ground Offset**, **Lifetime**, and **Travel Length**. Travel Length caps lifetime using launch speed. Gravity and drag still affect the actual arc. |
| Particle distance | **Vanish Distance** tapers the spawn rate by camera distance. Particles already emitted fade with their lifetime curve. |
| Total workload | On **Wheel Surface Effects**, use **Particle Density**, **Max Live Particles**, **Max Particles Per Layer Per Step**, **Mark Chunks**, and **Segments Per Chunk**. The copied scene reserves up to 1,536 mark segments and 440 active particles per equipped vehicle. |

**Clear Wheel Effects** in the component's context menu clears the current scene's effects for that vehicle. Enable **Clear Effects On Reset** to clear them when returning to a station. Existing tracks otherwise fade by age, and a reset always starts a new strip.

## Reuse on another car

1. Add **Wheel Surface Effects** to a vehicle using the Musafir Bump Stop Lab controller and assign a Surface Library. The component locates the contact provider on the same GameObject by default. You can assign a camera or use the scene's Main Camera.
2. For another vehicle controller, implement [IWheelGroundContactSource](../../TezzRally/Assets/TezzRally/Scripts/Runtime/WheelEffects/WheelGroundContact.cs). Supply each loaded wheel's active collider and surface profile, point, normal, ground-relative velocity, heading, signed tread speed, tire width in metres, load in newtons, and slip relative to peak grip. Raise **Stepped** once after the physics sample is ready and **PoseReset** when teleporting.
3. Use **Create → TezzRally → Wheel Effects → Surface Effects** or **Surface Library** to make your own assets. The supplied **WheelFX_WetTarmac** is available for a new wet pavement surface. The copied playground's wet lane uses **WheelFX_WetClay**, with a clay tread, pale spray, and heavier brown drops.

## Validation

Unity 6000.6.9f1 and URP 17.6.0 ran the [Play Mode checks](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/Pulse27WheelEffectsValidation.cs) on the Mac editor's Metal backend. Desktop used the Standalone target and Mobile Low used the Android target. The scripted drives checked rolling and braking on tarmac, sand, gravel, mud, wet clay, independent left and right effects on split grip, and sand effects in reverse. The checks also exercised airborne suppression, reset separation, pool clearing, and age expiry. The original playground passed its existing powertrain and trim regression, including the forward and reverse hill restarts.

The extended checks measured a **3.6 cm** rolling depression on Mud Straight's runtime mesh and a **4.5 cm** depression on the test Terrain. Both returned to their original geometry on clearing. The test switched Gravel Straight to the Dirt override and confirmed tinted rut shading and rolling dust. Emitted dust used all four silhouette tiles and varied in alpha and aspect. The tarmac rate curve evaluated at **2.6 particles/s per tire** for a mild skid at 2 m/s and **55 particles/s per tire** for a stronger skid at 12 m/s, before camera fading and emission caps.

The preview captures were inspected from an elevated chase view and close to the contact patch. The marks and deformation receivers are for static ground. Wheel contacts on moving colliders can emit particles. The Android-target render check ran in the editor. Device profiling remains pending. Unity executable `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity`.
