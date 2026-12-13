# Phase 1 · Step 1.1 · Broadleaf trees

The current tree assets use [alpha-cutout foliage cards](TREE_FOLIAGE_CARDS.md). This report records the earlier modeling pass.

Completed 10 December 2026 with Blender 5.3.0 and Unity 6000.6.9f1 / URP 17.6.0. All six reference-led geometries and four foliage treatments are complete.

## Delivered assets

| Asset ID | Silhouette | Height | LOD0 | LOD1 | LOD2 |
|---|---|---:|---:|---:|---:|
| `Tree_Broadleaf_01` | Large spreading, open fork | 10.60 m | 2,336 | 934 | 446 |
| `Tree_Broadleaf_02` | Medium rounded, denser crown | 8.40 m | 2,336 | 934 | 466 |
| `Tree_Broadleaf_03` | Tall, narrow olive crown | 9.50 m | 1,850 | 750 | 386 |
| `Tree_Broadleaf_04` | Uneven, leaning crown | 6.90 m | 1,850 | 750 | 346 |
| `Tree_Broadleaf_05` | Young compact tree | 4.80 m | 886 | 520 | 266 |
| `Tree_Broadleaf_06` | Sparse crown with exposed branches | 4.05 m | 886 | 500 | 266 |

Autumn Vegetation, the Track Kit, the Assets Catalog and the Asset Library were inspected at the [recorded locations](../ASSET_INVENTORY.md#11-broadleaf-trees). Reference checksums match Phase 0. The editable family uses tapered branches and irregular crown shells with cutout leaf sprays. Large and small LOD0s are within their planning budgets. The largest four shed foliage density early while retaining their main branches and crown masses. LOD2 omits cutout sprays. Compare the reduction in the [LOD study](../../Blender/Renders/Vegetation/Broadleaf_Blender_LODs.png).

Treatments `Tree_Broadleaf_01_DarkGreen`, `Tree_Broadleaf_01_LightGreen`, `Tree_Broadleaf_02_LightGreen`, and `Tree_Broadleaf_03_MossGreen` share their parent meshes and change foliage material only. The three reused 512 px bark, crown, and spray textures are under `Blender/Textures/Vegetation/Broadleaf/` and staged under `Assets/TezzRally/Art/Textures/Vegetation/Broadleaf/`.

- [Editable Blender family](../../Blender/Assets/Vegetation/Trees/BroadleafTrees.blend) · [Individual FBXs and manifests](../../Blender/Exports/Vegetation/)
- [Six base prefabs and four linked variants](../../TezzRally/Assets/TezzRally/Prefabs/Vegetation/) · [Current shared Unity showcase](../../TezzRally/Assets/TezzRally/Scenes/Showcases/Vegetation/VegetationShowcase.unity)

## Validation

- Reopened the family file. Verified relative texture links, identity export transforms, finite vertices and UVs, no duplicate or degenerate faces, outward consistent winding on closed components, and triangle counts. Leaves use open cards, and the separate branch and crown components overlap at their intended joins. Repeat export reused all six FBXs and their manifests.
- Unity imported the six FBXs at metre scale. Checked bounds, ground datum, UVs and normals, mipmapped URP textures, two-sided foliage alpha clipping, and three decreasing mesh counts. The LOD thresholds are 22%, 9.3%, and 1.8% of screen-relative height. A first import produced an automatic FBX LOD group under each explicit prefab group. The importer now removes that duplicate from the prefab instance. The six existing prefabs were repaired in place and retained their GUIDs.
- Verified one static Wood capsule per prefab and a trunk origin at ground level. Play Mode raycasts hit all 32 placed trunks and the meadow collision, with no Rigidbody in the scene. The catalog shows all ten prefabs, and the grove places 22 instances among temporary showcase terrain and path geometry.
- Reopened the scene with Golden Hour lighting, rendered its gameplay and overview cameras, and inspected the Neutral catalog, closeup, Blender lighting renders and LOD example. The editor ran the late validation in an isolated project copy while the original was open. The refined scene and support meshes kept their original GUIDs and their prior versions were backed up after checksum comparison.
- The normal Phase 0 smoke check also passed. The Play Mode test used the headless editor; visual checks used Metal captures. Device performance and player builds remain unverified. No manually changed asset files were identified during this step.

## Visual evidence

- Unity [Golden Hour](../../Blender/Renders/Vegetation/Broadleaf_Unity_GoldenHour.png), [Gameplay](../../Blender/Renders/Vegetation/Broadleaf_Unity_Gameplay.png), [Catalog](../../Blender/Renders/Vegetation/Broadleaf_Unity_Catalog.png), and [Closeup](../../Blender/Renders/Vegetation/Broadleaf_Unity_Closeup.png)
- Blender [Neutral](../../Blender/Renders/Vegetation/Broadleaf_Blender_Neutral.png), [Golden Hour](../../Blender/Renders/Vegetation/Broadleaf_Blender_GoldenHour.png), [Color Studies](../../Blender/Renders/Vegetation/Broadleaf_Blender_Color_Studies.png), and [LOD study](../../Blender/Renders/Vegetation/Broadleaf_Blender_LODs.png)
- [Blender and Unity command evidence](PHASE_1_STEP_1_1_LOG.txt)

Next step is **1.2 Pine and conifer trees**.
