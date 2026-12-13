# TezzRally project instructions

TezzRally is an original stylized 3D rally game asset library for mobile and desktop. Prioritize visual quality and consistency with the supplied reference images over completing large numbers of assets. Treat Phase 0 as setup. Keep gameplay, vehicle controllers, racing logic and the 5 km world for separately requested work.

## One step per continuation

Whenever the user requests to continue, read the current progress tracker and identify the next incomplete modeling step. Complete that step fully, including Blender modeling, texturing, export, Unity import, prefab configuration, showcase scene creation, validation and documentation. Then stop. Never proceed to additional modeling steps without the user's instruction.

“Go again,” “Next,” “Continue,” “Next phase,” “Next step,” and “Proceed” follow this rule. Read `Documentation/PROGRESS.md`, `Documentation/PROJECT_PLAN.md`, `Documentation/DEVELOPMENT_PHASES.md`, `Config/asset_registry.json`, and the relevant prior reports under `Documentation/Validation/`. Resolve any remaining blockers for the current step before selecting another. Use reference locations in the registry to identify the exact planned scope. Reconcile overlaps before authoring, and record justified changes in `Documentation/DECISIONS.md`.

At the end of the step, record planned, completed and pending IDs, source files, textures, export paths, prefab paths, showcase, previews, counts by LOD, evidence, limitations and known user edits in progress and validation. Describe meaningful deviations and failed or unavailable checks. A successful script run alone is insufficient. Inspect actual renders before claiming visual validation. Mark a step complete only after its required artifacts and checks exist.

## Workspace and preservation

- References live in `References/Images/Models/`. Also check `Maps/`, `ArtDirection/` and `Lighting/` when they contain images. Treat references as read-only. Use them for silhouette, palette, materials and complexity. Use original designs and branding.
- Keep editable asset families under `Blender/Assets/<Category>/<Family>/`. Templates, shared materials, textures, FBX exports, rendered evidence and scripts have dedicated folders under `Blender/`. Keep portable configuration in `Config/`.
- Unity lives in `TezzRally/`. Keep project assets under `Assets/TezzRally/`. Use the existing category folders. Preserve Unity asset GUIDs and `.meta` files during moves or updates.
- The user may inspect and manually change source models, prefabs, materials or scenes between steps. Inspect current files before regeneration. Never silently overwrite those modifications. Keep generated FBX and manifest files under `Blender/Exports/` and staged counterparts under `Art/Models/`. Treat existing prefabs, materials, authored scenes and Blender sources as user-editable. Replace only with explicit authorization. Keep fixtures in directories named `PipelineTest` or `Tests/Pipeline`.
- Paths in files and manifests are workspace-relative unless a Unity asset path starts with `Assets/`. Store machine-specific executable paths in the validation report. Keep required source assets and textures versionable. Leave caches and Blender backups ignored.

## Blender, export and Unity

- Executed with Blender 5.3.0, Unity 6000.6.9f1 and URP 17.6.0. Discover installed tools and modules again when a step changes machines. If a module or render backend is unavailable, complete unaffected work and record the exact blocker, scope and installation requirement.
- One unit equals one metre. Author +Y forward and Z-up in Blender. Unity uses +Z forward and Y-up. Use the tested FBX settings from `Config/export.json` with file-unit conversion and axis baking on import. Preserve object hierarchy and component origins.
- Keep named, editable geometry in `SOURCE_ASSETS`, with independently exportable child collections under `EXPORT_ASSETS`. Keep lighting, cameras, rulers and stage geometry outside exports. Use `LOD_VARIANTS` and `COLLIDER_PROXIES` for organization. An asset's export collection must contain its intended LOD and collision meshes.
- Use asset names such as `Tree_Broadleaf_01`, reusable `M_...` materials, `T_...` textures, `COL_...` proxies and `_LOD0`, `_LOD1`, `_LOD2` suffixes. Carry the same asset ID through source, FBX, manifests, prefabs and reports.
- Validate topology, finiteness, normals, duplicates, dimensions, UVs, origin, intended intersections and evaluated triangle budgets. Use meaningful pivots, hierarchical components and reusable meshes. Keep silhouettes organic and readable from the elevated camera. Use LODs for frequently repeated or expensive assets and protect foliage shape, vehicle panels and modular seams.
- Use shared sRGB base colors, simple URP Lit materials, atlases and alpha clipping where useful. Save actual texture images with relative paths. Bake Blender procedural detail for interchange when needed. Keep sunlight and atmospheric colors in lighting configurations.
- Use the Blender exporter and Unity manifest-driven tools in the [project plan](Documentation/PROJECT_PLAN.md). Preserve authored materials and prefab edits and verify actual FBX metadata transfer. Keep prefab roots normalized with `Visual`, `Collision` when needed, and an LODGroup when warranted.
- Static collidable environment has no Rigidbody. Decorative assets have no physics by default. Dynamic props use a single configurable root Rigidbody and primitive or convex collision. Fixed movable items may have a kinematic variant. Use vehicle root bodies with compound colliders and independent wheel pivots. Use trigger-only water physics for relevant surfaces. Follow [physics standards](Documentation/PHYSICS_STANDARDS.md).

## Presentation and validation

- Use project URP Mobile Low, Mobile High or Desktop quality assets. Check actual material colors and shader support. Compare performance on target devices before changing budgets or reporting frame rates.
- Keep all completed trees, foliage variants and future vegetation in the single Unity scene `Assets/TezzRally/Scenes/Showcases/Vegetation/VegetationShowcase.unity`. Arrange prefab instances at native scale on one flat reference plane. Add each new family to this scene for reference and testing. Keep the vegetation showcase limited to the plane, models, camera and inspection lighting. Leave terrain, tracks and other environment scenery out of the scene.
- Use Neutral in the shared Unity vegetation scene to inspect base color and geometry. The shared lighting profiles remain available for other work. Render Blender comparisons, closeups or wireframes as the asset warrants.
- Verify Blender opens and remains editable, export correctness, Unity import and compiler status, visuals, textures and materials, colliders and bodies, LOD behavior and the showcase in Play mode when possible. Inspect silhouette, proportion, shading, palette and scale both close up and from the elevated camera. Refine visible mismatches before reporting completion.
