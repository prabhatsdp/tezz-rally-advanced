# Project decisions

| Decision | Reason |
|---|---|
| Use installed Unity 6000.6.9f1 and URP 17.6.0 | This installed release has the matching URP template and Android, iOS and macOS editor support. The discovered editors were 6000.4 and 6000.6, outside the installed LTS preference. Pin the tested version, and treat migration to an LTS as a separate project change. |
| Unity project created under `TezzRally/` | The workspace initially held six reference images and filesystem metadata. There was no Unity project or existing Blender asset to migrate. |
| Blender +Y forward, Z-up. Unity +Z forward, Y-up | The asymmetric fixture measured a direct Blender-to-Unity mapping of `(x, y, z) → (x, z, y)`. Keep the normal file-unit and axis conversion pipeline. |
| Reuse variants and split future showcases | The sheets repeat the same modular supports, buildings, vegetation and signage at different angles, sizes and colors. Unique geometry items and reusable treatments now have explicit IDs. |
| Unity default templates and libraries | Seeded from the installed Unity Universal 3D template. Direct package dependencies are URP, Physics and Image Conversion. Scripts and artwork use project-local settings and assets. |
| Isolate the asymmetric FBX gauge | Keeps the metre/axis/UV/material/physics check repeatable without including test geometry in the showcase or build scene. |
| Art direction has six sheet sources | No separate level or lighting image is present. The shared palette and lighting are initial visual choices, subject to the next environment reference. |
| Avoid automatic replacements | Existing authored or generated artifacts can include user edits. The FBX exporter is content-aware, and Unity keeps existing prefab/material assets unless an explicit prefab replacement is requested. |
| Remove the implicit FBX LOD group when a manifest defines explicit LODs | Unity creates a nested group for names ending in `_LOD0` and related suffixes. Use one explicit group on the prefab root to avoid conflicting selections. |
| Layer opaque broadleaf crowns with alpha-clipped leaf sprays | The crown preserves volume and shape as geometry is reduced. The spray adds irregular silhouette detail at close range and drops out at LOD2. Shared texture tints produce the four foliage treatments. |
| Use one flat Unity vegetation showcase | The reference plane keeps all tree and foliage prefabs together at native scale for visual comparison and collision testing. New vegetation steps append to the existing scene. |
| Convert the authored broadleaf and conifer foliage to open alpha-cutout cards | Preserve crown placement and conifer tiers while using transparent leaf and needle atlases at every LOD. Existing trunks, prefabs and the flat scene stay linked to the revised meshes. |
| Use the separately supplied off-road sheet for `Vehicle_OffroadBuggy_01` | The row-three buggy has a distinct body and livery, so it gets a dedicated 14.4 asset with two LODs. The sheet shows one front three-quarter angle. The rear, cabin and underbody use original detail consistent with that view. |
| Keep vehicle visual pivots at the Blender hinge and axle centers | The Unity prefab importer normalizes the pivot rotations to Unity axes while preserving child mesh positions. WheelColliders and lamp beams have independent mounts. |
| Keep the reference-matching buggy revision in a separate Blender source | The modeling pass can be reviewed at full detail alongside the original vehicle. Game LODs and Unity integration will be revisited when export work resumes. |
| Save the faceted buggy as a second modeling copy with fixed closed doors | The user requested broad low-poly facets and allowed continuous door sides for a cleaner fit. The painted door outlines, glazing, wheel pivots and emissive lamps remain visible on the separate copy. |
| Keep Musafir driving tests in a separate Flash 72 prefab and scene | The test rig reuses the approved color prefab for visuals, with a compound chassis and capsule sweeps on compact mesh lanes. The color showcase remains a visual inspection scene. |
