# Physics standards

Unity layers `RallyEnvironment`, `RallyDynamic`, `RallyVehicle` and `RallyWater` occupy slots 8–11. Configure collision interactions when gameplay exists, using the existing layer layout. All collidable assets get the least expensive shape that represents their gameplay footprint.

| Classification | Default |
|---|---|
| Static | Static scene object without a Rigidbody. Use a primitive, compound primitives or simplified static proxy. |
| Dynamic | One root Rigidbody with measured mass, gravity and Interpolate. Use primitive or convex colliders. Add continuous collision detection based on measured speed or tunneling. |
| Kinematic | Controlled Rigidbody without gravity, collidable primitive or convex proxy. |
| Decorative | No physics components. |
| Vehicle | One root Rigidbody and a simple compound body. Keep wheel, steering and panel pivots independent. |
| Water | Visual mesh stays separate. Use optional triggers for gameplay-relevant water. |

Use trunk capsules above ground as the default for solid trees. Use compound boxes for buildings and static proxy meshes for cliff faces, roads and irregular crossings. Use boxes for crates, convex proxies for cones and capsule/box combinations for signs. Keep deep wheel ruts and bank collision smooth enough for the future vehicle system. Use stable catalog instances and a separately positioned dynamic demonstration where appropriate.

Reusable `PM_*` surfaces cover Asphalt, Gravel, Dirt, Mud, Grass, Rock, Wood, Metal, Rubber, Plastic and Concrete. Treat the surface ID as classification for future tyre behavior. Unity friction values are starting contact defaults. The Phase 0 importer supports box/capsule defaults from bounds and optional explicit `physics.primitive` geometry in Unity metres. Supply `center` and `size` for a box, or `center`, `height` and `radius` for a trunk capsule. It also supports a named static/convex mesh proxy, a water trigger or no collider. Author custom compounds by hand when proportions or gameplay require them.
