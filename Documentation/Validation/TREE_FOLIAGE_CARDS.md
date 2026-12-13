# Broadleaf and conifer foliage card conversion

Converted all 11 existing tree models and their six linked foliage color variants to cutout foliage cards on 10 December 2026. The six broadleaf crowns use crossed and lightly folded leaf cards. The five conifers use outward-facing and near-upright frond cards shaped around their authored tiers. The cards use an RGBA mask, so gaps in the leaf or needle clusters remain open wherever the textures are transparent. The trunks and branches retain their original 3D meshes.

The shared [Unity vegetation showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vegetation/VegetationShowcase.unity) contains the same 17 prefab instances on its reference plane. Updated model meshes and materials flow through existing prefab links. The scene, prefab files and existing Unity metadata remained byte-identical.

## Revised triangle counts

| Asset | LOD0 | LOD1 | LOD2 |
|---|---:|---:|---:|
| `Tree_Broadleaf_01` | 1,816 | 622 | 316 |
| `Tree_Broadleaf_02` | 1,816 | 622 | 336 |
| `Tree_Broadleaf_03` | 1,450 | 510 | 286 |
| `Tree_Broadleaf_04` | 1,450 | 510 | 246 |
| `Tree_Broadleaf_05` | 858 | 352 | 196 |
| `Tree_Broadleaf_06` | 858 | 332 | 196 |
| `Tree_Pine_01` | 896 | 318 | 186 |
| `Tree_Pine_02` | 896 | 318 | 186 |
| `Tree_Pine_03` | 944 | 284 | 166 |
| `Tree_Pine_04` | 1,104 | 318 | 186 |
| `Tree_Pine_05` | 680 | 250 | 146 |

## Checks and files

- Blender verified 45 open canopy meshes made from individual quads or pairs of joined quads. All 33 trunk and branch meshes and all source, export and color-variant material links matched the previous files. Export bounds, heights and roots were preserved.
- Unity confirmed alpha on both atlases, two-sided cutout materials, coverage-preserving mipmaps, all three LODs, the six prefab variants, and 17 static trunk colliders and the plane in Play Mode. The Unity editor tests ran in an isolated copy before the updated FBXs, textures and materials were published. Device overdraw and frame rates remain unprofiled.
- Broadleaf reuses the existing `T_Broadleaf_Spray.png` atlas throughout the canopy. Pine uses the new `T_Pine_NeedleCards.png` atlas. The editable source files are [BroadleafTrees.blend](../../Blender/Assets/Vegetation/Trees/BroadleafTrees.blend) and [PineConifers.blend](../../Blender/Assets/Vegetation/Trees/PineConifers.blend).
- See the [broadleaf close-up](../../Blender/Renders/Vegetation/Broadleaf_Cards_Detail.png), [pine close-up](../../Blender/Renders/Vegetation/Pine_Cards_Detail.png), [Unity overview](../../Blender/Renders/Vegetation/Vegetation_Unity_Showcase.png) and [validation log](TREE_FOLIAGE_CARDS_LOG.txt).

The next production step remains **1.3 · Autumn trees**.
