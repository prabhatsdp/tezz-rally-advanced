# Phase 1 · Step 1.2 · Pine and conifer trees

The current tree assets use [alpha-cutout foliage cards](TREE_FOLIAGE_CARDS.md). This report records the earlier modeling pass.

Completed on 10 December 2026 with Blender 5.3.0 and Unity 6000.6.9f1 / URP 17.6.0. All five pine silhouettes and two planned foliage treatments are complete.

| Asset | Shape | Height | LOD0 | LOD1 | LOD2 |
|---|---|---:|---:|---:|---:|
| `Tree_Pine_01` | Tall layered pine | 12.40 m | 1,340 | 644 | 190 |
| `Tree_Pine_02` | Medium wide pine | 9.10 m | 1,480 | 716 | 198 |
| `Tree_Pine_03` | Narrow sparse conifer | 10.25 m | 1,156 | 476 | 154 |
| `Tree_Pine_04` | Irregular wide conifer | 7.75 m | 1,488 | 632 | 186 |
| `Tree_Pine_05` | Juvenile tapered conifer | 4.30 m | 880 | 416 | 138 |

The stepped silhouettes follow the [four relevant reference sheets](../ASSET_INVENTORY.md#12-pine-and-conifer-trees). Irregular bough spacing, bent tier offsets and tapered stems give each tree a distinct outline. The family uses a new 512 px needle atlas and the existing shared bark atlas. `Tree_Pine_01_DarkForest` and `Tree_Pine_02_Olive` use the same meshes and collider as their base models, with needle material overrides at every LOD.

## Foliage silhouette revision

A closer comparison with the Autumn Vegetation and Track Kit sheets showed several corners along the lower edge of each foliage tier. The previous tiers had a broad rim with larger individual tips. The revised mesh uses a continuous ring of folded boughs, with pointed tips, recessed gaps and smaller shoulder notches. The broad lower tiers use eight to eleven lobes. The lower LODs carry fewer corners while retaining the tiered profile.

The revision changes only the foliage meshes. The Blender tree heights, all 15 trunk meshes, existing material links, two color variants, Unity prefab GUIDs and the shared flat-plane scene were verified. The table above lists the revised triangle counts. [Before and after closeups](../../Blender/Renders/Vegetation/Pine_Tier_Comparison.png)

## Shared Unity reference scene

[VegetationShowcase.unity](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vegetation/VegetationShowcase.unity) contains **17 linked prefab instances**, including ten previously delivered broadleaf prefabs and seven new conifer prefabs. All sit at native scale on a single flat plane with neutral lighting and one overview camera. This is the Unity scene for later trees, shrubs, foliage treatments and other vegetation. The previous showcase was migrated with its existing scene GUID. The old scene files were backed up before publication and no broadleaf prefab bytes or GUIDs changed.

Use **TezzRally → Vegetation → Update Flat Showcase** to append vegetation prefabs in the project folder. The tool keeps existing placements and adds the missing assets by prefab path.

## Validation

- Reopened the editable Blender source and verified relative texture paths, mesh scale, origin transforms, UVs, normals, outward winding and triangle counts. All LOD0 meshes are within the 400–1,500 triangle budget. Repeat export reused all five FBX files and manifests.
- Unity verified imported bounds in metres, grounded origins, UV and normal attributes, mipmapped URP textures, all three LODs and one static Wood trunk capsule on each base tree. Both color variants retained their source meshes and changed the foliage material.
- Visually checked the Blender Neutral, Golden Hour and colorway renders, and the combined Unity overview. Unity validated exactly one placement per prefab, one flat ground plane, no terrain and the persisted Neutral view. Play Mode raycasts hit the plane and all 17 static trunk colliders.
- The original Unity project was open during the batch checks. Validation ran in an isolated copy, then the checked scene and related metadata were published after verifying the prior scene checksums. The broadleaf prefab checks passed again. No device profiling or player builds were performed.

## Files

- [Editable conifer source](../../Blender/Assets/Vegetation/Trees/PineConifers.blend) · [FBXs and manifests](../../Blender/Exports/Vegetation/) · [Unity prefabs](../../TezzRally/Assets/TezzRally/Prefabs/Vegetation/)
- [Shared showcase preview](../../Blender/Renders/Vegetation/Vegetation_Unity_Showcase.png) · [Neutral conifer lineup](../../Blender/Renders/Vegetation/Pine_Blender_Neutral.png) · [Golden Hour lineup](../../Blender/Renders/Vegetation/Pine_Blender_GoldenHour.png) · [Color variants](../../Blender/Renders/Vegetation/Pine_Blender_Color_Studies.png)
- [Validation evidence](PHASE_1_STEP_1_2_LOG.txt)

The next production step is **1.3 · Autumn trees**.
