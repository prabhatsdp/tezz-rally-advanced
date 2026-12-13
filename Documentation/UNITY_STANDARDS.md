# Unity standards

The project uses Universal Render Pipeline 17.6.0 in a linear color space. Keep art, prefabs, physics, rendering, scenes and scripts under `Assets/TezzRally/`. Preserve asset metadata. Use the shared Mobile/PC renderers and configure settings through the assigned URP assets.

| Profile | Scale | MSAA | Main shadows | Distance | Cascades | Additional lights per object |
|---|---:|---:|---:|---:|---:|---:|
| Mobile Low | 0.80 | Off | 1024 | 48 m | 1 | 1 |
| Mobile High | 0.95 | 2× | 2048 | 84 m | 2 | 2 |
| Desktop | 1.00 | 4× | 4096 | 150 m | 4 | 4 |

Android and iOS default to Mobile High. Standalone platforms default to Desktop. Mobile Low reduces texture mip detail and LOD bias. URP uses the SRP Batcher. Mobile High and Desktop use soft shadows. SSAO and depth of field start disabled. Assess bloom and transparency costs on actual devices. Target 60 FPS on capable hardware and evaluate a 30 FPS mode for lower tiers after profiling.

Imported FBX models keep authored pivots and metre scale. Use one normalized prefab root with `Visual` and any `Collision` subtree. Put a Rigidbody on the root when the physics classification requires it. Use an LODGroup for models with authored LOD renders and explicit transition heights. Configure separate prefab variants for paint and physics alternatives as needed. Keep the outline visually stable when switching LOD. Reuse shared materials and avoid adding per-instance scripts to scenery that can render and collide without them.

Use `Assets/TezzRally/Scenes/Showcases/Vegetation/VegetationShowcase.unity` as the single shared vegetation reference and test scene. Place one instance of each completed vegetation prefab and color variant on the level reference plane at metre scale. Use the neutral orthographic overview. Keep terrain and tracks out of the showcase. See [lighting](LIGHTING_GUIDE.md) and [validation](Validation/PHASE_0.md).
