# Modeling standards

One Blender unit equals one metre. Author +Y forward with Z-up. Unity imports +Z forward with Y-up. Keep model pivots meaningful and use normalized transforms unless preserving a hinge, modular snap or mesh hierarchy. FBX settings and measured convention are recorded in [Phase 0 validation](Validation/PHASE_0.md).

| Asset | Size or origin guidance |
|---|---|
| Trees | Large 5–18 m, small 2–5 m. Pivot at trunk base. |
| Shrubs and hedges | Bushes 0.4–1.5 m, hedges 0.6–1.8 m. Ground center or shared module connector. |
| Grass, stones and rocks | Grass 0.1–0.6 m. Ground center for standalone assets. |
| Buildings | Houses 6–12 m. Ground center, with separate hinges for movable parts. |
| Roads, bridges and fences | Country road width 4.5–7 m, railing height 0.8–1.1 m. Use defined connector or bridge midpoint. |
| Signs, cones and tents | Signs 1.5–2.5 m, cones 0.45–0.75 m, tents 3–4 m. Use post base or ground center. |
| Vehicles | 3.8–4.3 m long, 1.7–1.9 m wide. Root between axles at ground level, wheels at axle centers. |

Use a branched editable mesh and irregular clusters or lightweight cards for broadleaf canopies. Break up pine branch tiers. Keep blossom clusters airy. Apply smooth shading on natural rounded surfaces and selective facets for rock. Use bevels and weighted normals where they improve continuity. Check normals, UV seams, manifold edges where required, accidental intersections, duplicate or degenerate geometry and finite coordinates. Use linked mesh data for repeats.

Use `Config/modeling.json` for LOD0 targets. Large broadleaf trees start at 800–2,500 triangles, small trees at 300–900, medium rocks at 60–200, cliffs at 300–1,500, and a full rally car at 2,500–6,000. Record actual evaluated counts. Start LOD1 at 50–60% and LOD2 at 15–30% when useful. Protect foliage outline, vehicle panels and modular seam vertices. Distant proxies or billboards are optional when visual checks justify them.

Keep meaningful child collections under `EXPORT_ASSETS`. Name lower meshes using the asset ID and `_LOD1` or `_LOD2`. Name colliders `COL_AssetId` and keep helpers in separate collections. Document cross-section, snap axes and common width for modular families. Place authored originals in one source file per step or closely related family.
