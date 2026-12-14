# Asset inventory

The six original model sheets account for **238 reference-derived source meshes**, **26 supporting meshes**, **177 material/graphic treatments** and **8 assembly groups**. **120** source entries explicitly reuse references from more than one sheet. Of the reference-derived entries, **59** are alternate geometry within a named family. These are planning estimates. The later off-road vehicle sheet adds one requested vehicle assembly. Mirrored car parts, rotated stone scatter, tree size placements and repeated modular sections share source geometry where possible.

Each source mesh has a stable asset ID, modeling step, source locations and LOD recommendation in the [asset registry](../Config/asset_registry.json). Locators use the sheet key, row from the top and approximate horizontal percentage from the left. A range covers a repeated set or group. Each planned source entry is a reusable shape or editable component. A car roof or wheel assembly component counts once, even when several views show it.

## Sheets

| Key | Sheet | Row bands from top to bottom |
|---|---|---|
| A | Low-Poly Rally Asset Library Sheet | 1 car and orthographic views; 2 vegetation; 3 geology; 4 buildings and crossings; 5 agriculture, rails and barriers; 6 signs and flags; 7 service area and vehicles |
| B | Low-Poly Rally Buildings and Props Asset Sheet | 1 assembled street; 2 front views; 3 sides; 4 modular facade/roof; 5 fences, bales and props; 6 service infrastructure |
| T | Low-Poly Rally Track Asset Kit | 1 terrain; 2 surfaces; 3 plan-view curves; 4 grade changes; 5 bridges, culvert and walls; 6 furniture and barriers; 7 vegetation; 8 buildings and service; 9 water/geology/wood |
| R | Low-Poly Rocks and Terrain Modules | 1 individual stones; 2 scatter and quarry; 3 cliffs; 4 ridges; 5 surface tiles, slopes and arch; 6 exposed banks |
| V | Stylised Autumn Vegetation Asset Sheet | 1 pine/broadleaf; 2 blossom, orchard and cypress; 3 hedges and bushes; 4 shrubs, flowers and fern; 5 grass, cattails and groundcover; 6 litter, wood and rocks |
| C | Stylised Low-Poly Rally Assets Catalog | 1 surfaces; 2 landforms; 3 vegetation; 4 geology and quarry; 5 water; 6 road curves and markings; 7 bridges and barriers; 8 buildings/service; 9 signs and signals |
| O | Low-Poly Off-Road Vehicle Collection | Row 3, column 1, vehicle 11 |

## Reuse and gaps

- Consolidate conifers, autumn/blossom trees, rock sizes and cliff faces before building composed scenes. Distinct silhouettes stay separate. Moss, paint, leaf sets and livery should share the relevant geometry.
- Stone arch and flat concrete deck recur across A, T and C. Keep distinct single/two arch, timber trestle/truss and concrete arch shapes. Reuse rail inserts across bridge decks.
- The cottage, farmhouse, towers, service canopy, bales, barriers, tires, fuel cans, toilets and flags recur across the sheets. Use orthographic views for proportions and reuse variant materials and modular pieces.
- Build invisible or utilitarian support where needed. Plan hedge corners, gate and guardrail terminals, drainage junctions, foliage/graphics carriers, cabin interior and service details. Collision proxies and LODs are deliverables within their parent entry.
- The rally sheet supports one visually consistent car family. A second body style needs a new reference or an approved original brief. Keep the 5 km level, spline generation, gameplay, and future driving systems outside this library plan.
- Tile platforms, viewpoint variations, grouped props and stacked arrangements do not add unique source geometry unless their boundary or recognizable silhouette changes.

### 1.1 Broadleaf trees

| Asset ID | Form | References |
|---|---|---|
| `Tree_Broadleaf_01` | Large spreading, open-fork canopy | V1 39; A2 16; C3 20 |
| `Tree_Broadleaf_02` | Medium dense rounded canopy | V1 52 |
| `Tree_Broadleaf_03` | Tall narrow olive canopy | V1 87 |
| `Tree_Broadleaf_04` | Asymmetric, uneven crown | T7 25; C3 20 |
| `Tree_Broadleaf_05` | Young compact crown | C3 49; A2 50 |
| `Tree_Broadleaf_06` | Small sparse crown, exposed branching | T7 19; C3 54 |

Material or graphic treatments: `Tree_Broadleaf_01_DarkGreen`, `Tree_Broadleaf_01_LightGreen`, `Tree_Broadleaf_02_LightGreen`, `Tree_Broadleaf_03_MossGreen`.

### 1.2 Pine and conifer trees

| Asset ID | Form | References |
|---|---|---|
| `Tree_Pine_01` | Tall layered pine | V1 7; A2 4; C3 3; T7 4 |
| `Tree_Pine_02` | Medium wider layered pine | V1 15; A2 10; T7 9 |
| `Tree_Pine_03` | Narrow sparse conifer | V1 22; C3 8 |
| `Tree_Pine_04` | Irregular wide conifer | V1 28; C3 14; T7 14 |
| `Tree_Pine_05` | Juvenile tapered conifer | V1 32 |

Material or graphic treatments: `Tree_Pine_01_DarkForest`, `Tree_Pine_02_Olive`.

### 1.3 Autumn trees

| Asset ID | Form | References |
|---|---|---|
| `Tree_Autumn_01` | Open branching autumn form | V1 65; T7 32; A2 23 |
| `Tree_Autumn_02` | Dense, fuller crown | V1 77; V2 36; C3 32; A2 30; T7 39 |
| `Tree_Autumn_03` | Round small autumn crown | V2 57; V2 46; C3 26 |

Material or graphic treatments: `Tree_Autumn_01_Golden`, `Tree_Autumn_01_Orange`, `Tree_Autumn_01_Mixed`, `Tree_Autumn_02_Red`, `Tree_Autumn_02_Burgundy`, `Tree_Autumn_03_Yellow`, `Tree_Autumn_03_Orange`.

### 1.4 Blossom trees

| Asset ID | Form | References |
|---|---|---|
| `Tree_Blossom_01` | Large spreading blossom | V2 9; A2 38; T7 45; C3 38 |
| `Tree_Blossom_02` | Small blossom | V2 19; A2 44 |
| `Tree_Blossom_03` | Sparse white blossom with fine forks | V2 27; C3 43; T7 51 |

Material or graphic treatments: `Tree_Blossom_01_Pink`, `Tree_Blossom_01_DeepPink`, `Tree_Blossom_03_White`, `Tree_Blossom_03_PalePink`.

### 1.5 Additional trees

| Asset ID | Form | References |
|---|---|---|
| `Tree_Birch_01` | White-barked narrow tree | V1 94 |
| `Tree_Cypress_01` | Tall needle-like cypress | V2 85 |
| `Tree_Cypress_02` | Mid and short tapered cypress | V2 90–97 |
| `Tree_Orchard_01` | Fruiting standard tree | V2 67 |
| `Tree_Orchard_02` | Young and dwarf fruit tree | V2 75–81 |
| `Tree_Dead_01` | Leafless tree to balance reused autumn silhouettes | Supporting |

Material or graphic treatments: `Tree_Orchard_01_RedFruit`, `Tree_Orchard_01_GoldFruit`.

### 2.1 Shrubs and bushes

| Asset ID | Form | References |
|---|---|---|
| `Bush_Round_01` | Rounded leafy shrub in varied sizes | V3 43–50; T7 58–63; C3 58–63 |
| `Bush_Flowering_01` | Mounded flowering bush | V3 59–80; A2 56–65; C3 63–73; T7 68 |
| `Bush_Open_01` | Open upright leafy shrub | V3 89–94; V4 4–30 |
| `Bush_Bare_01` | Sparse orange twig shrub | V4 14 |

Material or graphic treatments: `Bush_Round_01_DarkGreen`, `Bush_Round_01_LightGreen`, `Bush_Round_01_Yellow`, `Bush_Flowering_01_White`, `Bush_Flowering_01_Pink`, `Bush_Flowering_01_Yellow`, `Bush_Flowering_01_Red`, `Bush_Open_01_Yellow`, `Bush_Open_01_Olive`.

### 2.2 Hedges

| Asset ID | Form | References |
|---|---|---|
| `Hedge_Straight_01` | Long trimmed modular hedge | V3 10; A5 33 |
| `Hedge_Short_01` | Shorter, lower segment | V3 25 |
| `Hedge_End_01` | Tall cap and end pillar | V3 34 |
| `Hedge_Corner_01` | Corner connector between straight pieces | Supporting |
| `Hedge_Wild_01` | Uneven roadside hedge with flowering option | Supporting |

Material or graphic treatments: `Hedge_Wild_01_Leafy`, `Hedge_Wild_01_WhiteBloom`.

### 2.3 Grass

| Asset ID | Form | References |
|---|---|---|
| `Grass_Tall_01` | Tall upright blade tuft | V5 5; A2 69; C3 83 |
| `Grass_Short_01` | Small short spreading tuft | A2 74–78; C3 91 |
| `Grass_Sparse_01` | Two-sided, sparse roadside tuft | C3 86; A2 86 |
| `Grass_Fan_01` | Dense fan and mixed meadow tuft | V5 29; T7 73–86 |
| `Grass_Plume_01` | Tall pale feather seed heads | V5 39; T7 76 |
| `Grass_RockCrevice_01` | Small crevice tuft | R2 20; R3 45; C4 48 |

Material or graphic treatments: `Grass_Tall_01_Fresh`, `Grass_Tall_01_Dry`, `Grass_Tall_01_Gold`, `Grass_Sparse_01_Fresh`, `Grass_Sparse_01_Dry`, `Grass_Fan_01_Green`, `Grass_Fan_01_Mixed`, `Grass_Fan_01_Dry`.

### 2.4 Flowers and small plants

| Asset ID | Form | References |
|---|---|---|
| `Flower_Daisy_01` | Low white flowers and yellow variant | V4 36; V4 76; A2 79; C3 94 |
| `Flower_DaisyTall_01` | Tall white flower spray | A2 83 |
| `Flower_Spike_01` | Vertical pink and lavender spikes | V4 44–53; A2 88; C3 73 |
| `Flower_Poppy_01` | Red poppy grouping and gold flower head | V4 63–69; A2 92 |
| `Plant_Fern_01` | Fern rosette | V4 95 |
| `Plant_Broadleaf_01` | Upright broadleaf plant | V4 87 |
| `Plant_Groundcover_01` | Large-leaf low creeper | V5 64; V5 94 |
| `Plant_Groundcover_02` | Fine-leaf creeper with color variants | V5 74–87 |

Material or graphic treatments: `Flower_Daisy_01_White`, `Flower_Daisy_01_Yellow`, `Flower_Spike_01_Pink`, `Flower_Spike_01_Lavender`, `Flower_Poppy_01_PoppyRed`, `Flower_Poppy_01_Gold`, `Plant_Groundcover_02_Green`, `Plant_Groundcover_02_Gold`, `Plant_Groundcover_02_Red`.

### 2.5 Water vegetation and forest-floor objects

| Asset ID | Form | References |
|---|---|---|
| `Plant_Reeds_01` | Slender reeds by water edge | C5 64; T9 53 |
| `Plant_Cattail_01` | Broad reed patch with tall seed spikes | V5 48–56 |
| `Plant_Cattail_02` | Sparse cattails | V5 57 |
| `Prop_Log_01` | Fallen split log | V6 69; T9 88 |
| `Prop_Stump_01` | Cut stump with spreading roots | V6 78; T9 95 |
| `Prop_Branch_01` | Fallen forked branch | V6 85 |
| `Scatter_Petals_01` | Petal and leaf patch with a shared silhouette | V6 5–26 |

Material or graphic treatments: `Scatter_Petals_01_White`, `Scatter_Petals_01_Pink`, `Scatter_Petals_01_Gold`, `Scatter_Petals_01_Red`.

### 3.1 Pebbles and small stones

| Asset ID | Form | References |
|---|---|---|
| `Pebble_Round_01` | Small rounded pebble | R1 2; C4 3; A3 2 |
| `Pebble_Angular_01` | Small angular pebble | R1 4–7; V6 31–37 |
| `Stone_Small_01` | Small jagged stone | R1 10; C4 6; A3 8 |
| `Stone_Small_02` | Small squat river stone | R1 14; V6 41; C5 70 |
| `Stone_Small_03` | Small uplifted stone | R1 19; T9 75 |

### 3.2 Medium rocks

| Asset ID | Form | References |
|---|---|---|
| `Rock_Medium_01` | Low oval faceted rock | R1 25; A3 22; T9 75 |
| `Rock_Medium_02` | Rugged angular medium rock | R1 33; C4 14; A3 15 |
| `Rock_Medium_03` | Tapered upright medium rock | R1 43; A3 27; C3 97 |
| `Rock_Medium_04` | Flattened ledge block | C4 33; T9 72 |

### 3.3 Large boulders

| Asset ID | Form | References |
|---|---|---|
| `Rock_Boulder_01` | Tall boulder with sparse moss treatment | R1 55; A3 37; V6 56 |
| `Rock_Boulder_02` | Slanted wide boulder with broad moss top | R1 71; V6 93 |
| `Rock_Boulder_03` | Low extensive slab | R1 88; C4 21 |
| `Rock_Boulder_04` | Upright split boulder | C4 37; T9 59; A3 46 |

Material or graphic treatments: `Rock_Boulder_01_Bare`, `Rock_Boulder_01_Moss`, `Rock_Boulder_02_Bare`, `Rock_Boulder_02_Moss`, `Rock_Boulder_03_Bare`, `Rock_Boulder_03_WarmStone`.

### 3.4 Geological compositions

- Pebble, river stone and medium-rock arrangements (R2 7–50; V6 30–43; A3 51; T9 60–82; C5 72).

### 4.1 Modular cliffs

| Asset ID | Form | References |
|---|---|---|
| `Cliff_Straight_01` | Tall flat grassy cliff edge | R3 7; A3 61; T5 83; C2 35 |
| `Cliff_Corner_01` | Angular exposed cliff corner | R3 18; C2 25 |
| `Cliff_Cap_01` | Rounder top and isolated mesa | R3 29; T1 47 |
| `Cliff_Broken_01` | Broken forested face | R3 40; T5 95 |
| `Cliff_Transition_01` | Short stepped face | R3 52; C2 47 |
| `Cliff_Tiered_01` | Layered long ledge | R3 88; A3 75; C4 59 |
| `Cliff_Spire_01` | Tall narrow pillar | R3 75; A3 86; C4 43 |
| `Cliff_Arch_01` | Natural open rock arch | R5 92 |

### 4.2 Hills and rocky ridges

| Asset ID | Form | References |
|---|---|---|
| `Ridge_Low_01` | Low rocky saddle | R4 26; T1 35 |
| `Ridge_High_01` | Rugged high ridge profile | R4 74; C2 67 |
| `Mountain_Backdrop_01` | Distant peaked mountain mesh | T1 80–95 |

Material or graphic treatments: `Mountain_Backdrop_01_Bare`, `Mountain_Backdrop_01_Snowcap`.

- Rock garden, scree fan and layered outcrop placements (R2 44–71; R4 8–100; C4 26–47).

### 4.3 Quarry assets

| Asset ID | Form | References |
|---|---|---|
| `Cliff_QuarryConcave_01` | Concave quarry rim | R2 88; C4 85 |
| `Quarry_Bench_01` | Stepped extraction bench and visible cut blocks | C4 80; R2 82 |

- Combine rim, bench, scree, shed and later excavator (C4 85; R2 88).

### 5.1 Natural ground

| Asset ID | Form | References |
|---|---|---|
| `Ground_Patch_01` | Reusable ground swatch and terrain base | C1 6–40; R5 3–36; T1 8 |

Material or graphic treatments: `Ground_Patch_01_Meadow`, `Ground_Patch_01_FlowerMeadow`, `Ground_Patch_01_ExposedSoil`, `Ground_Patch_01_RockySoil`, `Ground_Patch_01_DustySoil`.

### 5.2 Terrain shapes

| Asset ID | Form | References |
|---|---|---|
| `Terrain_Hill_01` | Smooth grass hill | T1 22; C2 68 |
| `Terrain_Slope_01` | Smooth incline and alternate plateau incline | R5 46–68; C2 17 |
| `Terrain_Slope_02` | Rockiest tall incline | R5 56; R5 77; T1 63 |
| `Terrain_Embankment_01` | Low straight exposed soil edge | R6 11–35 |
| `Terrain_Embankment_02` | Outer corner and returning tip | R6 38; R6 46 |
| `Terrain_Embankment_03` | Sweeping cut edge | R6 59; R6 73 |
| `Terrain_Embankment_04` | Stone-faced bank | R6 93 |

### 5.3 Agricultural terrain

| Asset ID | Form | References |
|---|---|---|
| `Terrain_Terrace_01` | Layered agricultural terrace | C2 82 |
| `Terrain_Terrace_02` | Curved stepped slope | C2 94 |
| `Terrain_FieldTrack_01` | Twin-rut grass track module | T2 86 |

### 6.1 Asphalt roads

| Asset ID | Form | References |
|---|---|---|
| `Road_SurfaceSample_01` | Shared surface tile for dry, wet and worn asphalt | T2 6–18; C1 72–84 |

Material or graphic treatments: `Road_SurfaceSample_01_DryAsphalt`, `Road_SurfaceSample_01_WetAsphalt`, `Road_SurfaceSample_01_WornAsphalt`.

### 6.2 Dirt and gravel roads

| Asset ID | Form | References |
|---|---|---|
| `Road_Cobbles_01` | Bound cobble slab where silhouette is visible | C1 95; T2 76 |

Material or graphic treatments: `Road_Cobbles_01_DryCobble`, `Road_Cobbles_01_DampCobble`, `Road_SurfaceSample_01_DustyDirt`, `Road_SurfaceSample_01_RuttedDirt`, `Road_SurfaceSample_01_FineGravel`, `Road_SurfaceSample_01_CoarseGravel`.

### 6.3 Mud and wet terrain

| Asset ID | Form | References |
|---|---|---|
| `Puddle_Mud_01` | Irregular inset pool edge | T2 94; C1 50 |

Material or graphic treatments: `Road_SurfaceSample_01_ShallowMud`, `Road_SurfaceSample_01_DeepMud`, `Road_SurfaceSample_01_WetGrass`.

### 6.4 Road geometry reference modules

| Asset ID | Form | References |
|---|---|---|
| `Road_Straight_01` | Continuous straight road strip | T3 8; C6 96 |
| `Road_Bend_01` | Wide radius bend | T3 23; T3 38; C6 6 |
| `Road_Bend_02` | Tight radius bend | T3 50; C6 40–60 |
| `Road_Hairpin_01` | Compact U bend | T3 63; C6 29 |
| `Road_Hairpin_02` | Wider U bend with lead-in | T3 77 |
| `Road_S_01` | S bend | T3 92; C6 20 |
| `Road_Transition_01` | Flat grade connector | T4 6 |
| `Road_Transition_02` | Progressive ramp | T4 19; T4 76 |
| `Road_Crest_01` | Convex crest | T4 34; C6 70 |
| `Road_Deck_01` | Raised deck module, ribbed or solid ends | T4 47–61 |
| `Road_RoughPatch_01` | Broken rocky road edge and embedded stone area | T4 95; C6 62 |

### 6.5 Road markings and surface details

| Asset ID | Form | References |
|---|---|---|
| `Road_Curb_01` | Striped curbing sections and transitions | T3 19–95; T4 47–62 |
| `Road_SpeedBump_01` | Black and yellow raised strip | T4 86 |
| `Road_DecalCarrier_01` | Common lane, paint and surface detail plane | T3 7; C6 80 |

Material or graphic treatments: `Road_DecalCarrier_01_EdgeLine`, `Road_DecalCarrier_01_Dash`, `Road_DecalCarrier_01_StartGrid`, `Road_DecalCarrier_01_FinishChecks`, `Road_DecalCarrier_01_SkidMarks`.

### 7.1 Water materials

| Asset ID | Form | References |
|---|---|---|
| `Water_SurfaceTile_01` | Shared water plane for calm, current and pond | C5 6; T9 9; T9 51 |
| `Water_FoamStrip_01` | Directional foam overlay around rocks | C5 18–29; T9 20–34 |

Material or graphic treatments: `Water_SurfaceTile_01_Calm`, `Water_SurfaceTile_01_Flow`, `Water_SurfaceTile_01_Pond`, `Water_FoamStrip_01_WhiteWater`, `Water_FoamStrip_01_EdgeFoam`.

### 7.2 River environment

| Asset ID | Form | References |
|---|---|---|
| `River_Bank_01` | Curved exposed sandy edge | C5 55 |
| `River_Bank_02` | Straight grassy edge module | T9 7–11 |
| `Pond_Bank_01` | Shallow pond rim | T9 49; C5 62 |

- Rapids, rock ford and reed-lined pond assemblies (C5 17–31; T9 20–50).

### 7.3 Waterfalls

| Asset ID | Form | References |
|---|---|---|
| `Waterfall_Sheet_01` | High curtain and base foam placement | C5 40; T9 39 |
| `Waterfall_Sheet_02` | Low cascade strip | C5 94 |

- Reuse cliff, river tile and foam elements (C5 39; T9 41).

### 8.1 Stone bridges

| Asset ID | Form | References |
|---|---|---|
| `Bridge_StoneArch_01` | Single masonry arch with rail sockets | A4 81; T5 22 |
| `Bridge_StoneArch_02` | Two-arch low crossing | C5 80 |

### 8.2 Wooden and concrete bridges

| Asset ID | Form | References |
|---|---|---|
| `Bridge_WoodTrestle_01` | Cross-braced timber deck bridge | T5 36 |
| `Bridge_WoodTruss_01` | Side truss bridge on stone piers | C7 21 |
| `Bridge_ConcreteDeck_01` | Straight concrete bridge with exchangeable railings | A4 94; T5 7; T5 49; C7 35 |
| `Bridge_ConcreteArch_01` | Smooth wide span and support cheeks | C7 7 |

### 8.3 Retaining walls and drainage

| Asset ID | Form | References |
|---|---|---|
| `Wall_Stone_01` | Rectangular coursed wall | T5 74 |
| `Wall_Fieldstone_01` | Irregular rounded stone wall | B5 31 |
| `Drain_Culvert_01` | Circular stone-headwall culvert | T5 63 |
| `Drain_Ditch_01` | Shallow roadside ditch connector | Supporting |
| `Drain_Grate_01` | Grate and frame | Supporting |

### 9.1 Modular building components

| Asset ID | Form | References |
|---|---|---|
| `Building_Wall_01` | Flat panel with trim at base | B4 3–8 |
| `Building_Wall_02` | Timber frame insert | B4 13 |
| `Building_Wall_03` | Clad wall insert | B4 18 |
| `Building_Wall_04` | Stone-footing or corner insert | B4 22–25 |
| `Building_Window_01` | Shuttered window unit | B4 29–33 |
| `Building_Window_02` | Plain small sash window | B4 36–39 |
| `Building_Door_01` | Green arched entry | B4 42 |
| `Building_Door_02` | Cross-brace barn double door | B4 47 |
| `Building_Door_03` | Single narrow red entry | B4 51 |
| `Building_Door_04` | Rolling garage panel | B4 54 |
| `Building_Door_05` | Glazed sectional garage panel | B4 60 |
| `Building_RoofPanel_01` | Reusable panel for tile and slate | B4 66–74 |
| `Building_Chimney_01` | Plaster with flat cap | B4 78–81 |
| `Building_Chimney_02` | Brick chimney | B4 84 |
| `Building_Pergola_01` | Wooden bay with optional foliage | B4 88–95 |
| `Building_Balcony_01` | Cross-brace balcony rail insert | B4 95; C8 14 |

Material or graphic treatments: `Building_Wall_01_Plaster`, `Building_Wall_01_Plinth`, `Building_Window_01_GreenShutters`, `Building_Window_01_RedShutters`, `Building_RoofPanel_01_Terracotta`, `Building_RoofPanel_01_SheetMetal`, `Building_RoofPanel_01_Slate`, `Building_Chimney_01_White`, `Building_Chimney_01_Cream`.

### 9.2 Small countryside houses

| Asset ID | Form | References |
|---|---|---|
| `House_Cottage_01` | Single-storey white cottage with red roof | B1 13; B2 8; B3 7; T8 5; A4 5; C8 5 |
| `House_Cottage_02` | Compact side-entry countryside house | A4 39; C8 5 |

### 9.3 Larger houses

| Asset ID | Form | References |
|---|---|---|
| `House_Farmhouse_01` | Two-storey plaster farmhouse with pergola | B1 30; B2 19; B3 17; A4 15 |
| `House_Farmhouse_02` | Balcony gabled house with side shutters | C8 14; T8 15 |

### 9.4 Agricultural buildings

| Asset ID | Form | References |
|---|---|---|
| `Barn_TimberFrame_01` | Enclosed timber-frame barn | B1 48; B2 31; B3 28 |
| `Barn_Clad_01` | Plank-sided closed gable barn | T8 24; C8 23 |
| `Barn_Open_01` | Open hay shelter | T8 32; C8 31; A4 26 |
| `Farm_Garage_01` | Red service garage with roller doors | B1 64; B2 42; B3 38 |
| `Farm_Garage_02` | Light single bay or side lean-to | B2 51; B3 49; A4 38 |
| `Farm_Shed_01` | Small wooden equipment shed | C4 95; A4 47; T8 41 |

Material or graphic treatments: `Farm_Garage_01_Red`, `Farm_Garage_01_WeatheredWood`.

### 9.5 Additional structures

| Asset ID | Form | References |
|---|---|---|
| `Tower_Watch_01` | Enclosed square tower and stair module | B1 94; B2 69–97; B3 70 |
| `Tower_Watch_02` | Open wooden marshal tower | A4 55; T8 46; C8 40 |
| `Tower_Overlook_01` | Broad stilted overlooking booth | C7 44 |
| `Tower_Pagoda_01` | Tiered red-roof pavilion | A4 64 |
| `Pavilion_Roofed_01` | Simple compact red-roof shelter | A4 70; B6 84 |

### 10.1 Vineyards

| Asset ID | Form | References |
|---|---|---|
| `Vineyard_Post_01` | Trellis post and anchoring wire module | A5 24; T7 94 |
| `Vineyard_Vine_01` | Modular crop canopy shared with pergola | A5 24; T7 94; B4 96 |

Material or graphic treatments: `Vineyard_Vine_01_Green`, `Vineyard_Vine_01_Yellow`.

### 10.2 Farm and agricultural assets

| Asset ID | Form | References |
|---|---|---|
| `HayBale_Round_01` | Rolled straw bale | A5 49; T6 72; B5 61 |
| `HayBale_Rect_01` | Rectangular bale, shared by stacks | A5 53; T6 68; B5 56; C7 92 |
| `Prop_LogStack_01` | Cut round timber section for stack | A5 42 |
| `Crop_Row_01` | Small repeatable farm rows for terrace showcase | Supporting |

### 10.3 General countryside objects

| Asset ID | Form | References |
|---|---|---|
| `Prop_Crate_01` | Braced crate and stackable packing box | B5 79; A7 97 |
| `Prop_Pallet_01` | Slatted pallet and stack base | A7 95 |
| `Prop_Bench_01` | Simple wooden bench | B5 86 |
| `Prop_PicnicTable_01` | A-frame picnic bench and table | B5 94 |
| `Prop_FoldingChair_01` | Folding chairs for service area | B6 78; A7 25–31 |
| `Prop_FoldingTable_01` | Compact folding service table | B6 77; A7 28 |
| `Prop_Umbrella_01` | Canvas umbrella | B6 75; A7 28 |
| `Prop_Barrel_01` | Industrial drum, alternate wood finish from slat model below | B5 72; T6 83; C7 97; A7 91 |
| `Prop_Barrel_02` | Wooden slatted barrel | B5 75 |
| `Prop_WasteBin_01` | Green lidded container | A7 87 |

Material or graphic treatments: `Prop_FoldingChair_01_White`, `Prop_FoldingChair_01_Red`, `Prop_FoldingChair_01_Blue`, `Prop_Umbrella_01_Red`, `Prop_Umbrella_01_RedWhite`, `Prop_Barrel_01_RedWhite`, `Prop_Barrel_01_Orange`, `Prop_Barrel_01_Blue`.

### 10.4 Utilities

| Asset ID | Form | References |
|---|---|---|
| `Utility_Pole_01` | Utility pole and wire attachment | Supporting |
| `Utility_Wire_01` | Modular overhead cable | Supporting |
| `Utility_JunctionBox_01` | Small roadside utility cabinet | Supporting |

### 11.1 Wooden railings

| Asset ID | Form | References |
|---|---|---|
| `Railing_Wood_01` | Straight modular wooden rail: connected and end variants | A5 7; T6 6–17; B5 6; C7 53–60 |
| `Railing_Wood_02` | Short angled rail section | T6 25 |
| `Railing_Wood_03` | Curved modular rail | C7 68 |

Material or graphic treatments: `Railing_Wood_01_WarmWood`, `Railing_Wood_01_DarkWood`, `Railing_Wood_01_WhitePaint`.

### 11.2 Fences and gates

| Asset ID | Form | References |
|---|---|---|
| `Fence_Wood_01` | White rail profile and posts | T6 33; A5 14; B5 14 |
| `Fence_Wire_01` | Wire field-fence segment | B5 22 |
| `Fence_Gate_01` | Hinged rail gate and end socket | Supporting |

### 11.3 Metal guardrails

| Asset ID | Form | References |
|---|---|---|
| `Guardrail_Metal_01` | Standard folded-beam guardrail | T6 42; A5 95; C7 75 |
| `Guardrail_End_01` | Rounded terminal and mesh transition | Supporting |
| `Guardrail_Curve_01` | Guardrail for common bend radius | Supporting |

### 11.4 Rally barriers

| Asset ID | Form | References |
|---|---|---|
| `Barrier_Concrete_01` | Concrete Jersey section | A5 71; T6 49; B5 39 |
| `Barrier_Plastic_01` | Water-filled modular section | A5 61; T6 55–61; B5 44–50; C7 84 |
| `Barrier_Tire_01` | Single tire and stack prefab | A5 78; T6 78; B5 68; C7 96 |
| `Barrier_Spectator_01` | Metal crowd-control panel | A7 66; B6 67 |
| `Cone_Traffic_01` | Road cone tall and short placements | A5 87; T6 87; B6 37–40 |
| `Bollard_Road_01` | Tall round delineator pole | A5 85; T6 90–98; C9 16–21 |
| `Bollard_Road_02` | Tapered solid delineator | B6 44 |

Material or graphic treatments: `Barrier_Concrete_01_Natural`, `Barrier_Concrete_01_White`, `Barrier_Plastic_01_Red`, `Barrier_Plastic_01_White`, `Barrier_Plastic_01_RedWhite`, `Barrier_Tire_01_Black`, `Barrier_Tire_01_Red`, `Barrier_Tire_01_White`, `Cone_Traffic_01_OrangeWhite`, `Cone_Traffic_01_RedWhite`, `Bollard_Road_01_RedTip`, `Bollard_Road_01_RedBands`, `Bollard_Road_01_BlackBand`.

### 12.1 Speed and regulatory signs

| Asset ID | Form | References |
|---|---|---|
| `Sign_Round_01` | Round sign blank and pole | A6 3–7; C9 28 |
| `Sign_Rectangle_01` | Blue or yellow direction pointer | A6 55; C9 24 |

Material or graphic treatments: `Sign_Round_01_Speed030`, `Sign_Round_01_Speed050`, `Sign_Round_01_Speed070`, `Sign_Round_01_BlankRedRim`, `Sign_Rectangle_01_BlueArrow`, `Sign_Rectangle_01_YellowArrow`.

### 12.2 Warning signs

| Asset ID | Form | References |
|---|---|---|
| `Sign_Triangle_01` | Shared red-edged triangular warning plate | A6 11–34; C9 33–60 |

Material or graphic treatments: `Sign_Triangle_01_Bend`, `Sign_Triangle_01_Hairpin`, `Sign_Triangle_01_Slippery`, `Sign_Triangle_01_Gravel`, `Sign_Triangle_01_Slope`, `Sign_Triangle_01_Narrows`, `Sign_Triangle_01_DoubleBend`, `Sign_Triangle_01_Bumps`, `Sign_Triangle_01_Jump`, `Sign_Triangle_01_Merge`.

### 12.3 Rally signs

| Asset ID | Form | References |
|---|---|---|
| `Sign_Chevron_01` | Single and short chevron face | A6 40; C9 80 |
| `Sign_Chevron_02` | Long chevron board | A6 46; C9 4–11 |
| `Sign_Checkered_01` | Finish/checker sign plate | A6 61; C9 75 |
| `Sign_StageBoard_01` | Original course board, spectator waypoint or service locator | Supporting |

Material or graphic treatments: `Sign_Chevron_01_RedWhite`, `Sign_Chevron_01_BlackYellow`, `Sign_Chevron_02_RedWhite`, `Sign_Chevron_02_BlackYellow`, `Sign_Checkered_01_BlackWhite`, `Sign_Checkered_01_RedWhite`, `Sign_StageBoard_01_StageName`, `Sign_StageBoard_01_Service`, `Sign_StageBoard_01_Spectator`.

### 12.4 Traffic signals

| Asset ID | Form | References |
|---|---|---|
| `Signal_Street_01` | Upright three-light signal | C9 92 |
| `Signal_Warning_01` | Single warning light tower | C9 96 |
| `Signal_Countdown_01` | Horizontal row of rally lights | C9 86 |
| `Signal_Countdown_02` | Dual-row configuration with gantry mounting | A6 80 |

Material or graphic treatments: `Signal_Countdown_01_RedRow`, `Signal_Countdown_01_Countdown`.

### 13.1 Tents and service structures

| Asset ID | Form | References |
|---|---|---|
| `Rally_Tent_01` | Pyramid service canopy | A7 7–18; T8 54–68; B2 58; B3 57; B6 24–31; C8 53–62 |
| `Rally_Tent_02` | Large service marquee | T8 90 |
| `Rally_Tent_03` | Flat top vehicle shelter | C8 73 |
| `Rally_Booth_01` | Compact service and marshal cabin | C8 45 |
| `Rally_Booth_02` | Open counter kiosk | B6 84 |

Material or graphic treatments: `Rally_Tent_01_White`, `Rally_Tent_01_Red`, `Rally_Tent_01_Blue`, `Rally_Tent_01_RedWhite`.

### 13.2 Rally equipment

| Asset ID | Form | References |
|---|---|---|
| `Rally_ToolCabinet_01` | Wheeled drawer cabinet | B6 62; A7 8 |
| `Rally_ToolCase_01` | Reinforced portable equipment case | B6 54; T8 56–69; A7 9 |
| `Rally_Floodlight_01` | Tripod twin-head work light | B6 50; A7 72 |
| `Rally_Floodlight_02` | Quad mast light | T8 75; C8 83 |
| `Rally_Generator_01` | Portable generator | A7 75; T8 78; T8 84 |
| `Rally_ServiceTrailerDish_01` | Wheeled light or satellite equipment variant | T8 80 |
| `Rally_FuelCan_01` | Portable jerrycan | B6 57–59 |
| `Rally_Toilet_01` | Portable toilet with shared adjacent copies | A7 80; C8 80 |
| `Rally_Ladder_01` | Small work ladder | B6 46 |
| `Rally_Workbench_01` | Foldable service workbench | B2 58; T8 87 |
| `Rally_TireRack_01` | Rack sized to reused tires | Supporting |
| `Rally_Jack_01` | Low floor jack for service context | Supporting |
| `Rally_Compressor_01` | Small compressor unit | Supporting |

Material or graphic treatments: `Rally_ToolCabinet_01_Red`, `Rally_ToolCabinet_01_DarkBlue`, `Rally_FuelCan_01_Green`, `Rally_FuelCan_01_Red`.

### 13.3 Event infrastructure

| Asset ID | Form | References |
|---|---|---|
| `Rally_GantryTruss_01` | Lattice start or finish gantry | A6 80; B6 7 |
| `Rally_GantryPadded_01` | Solid graphic arch | C8 94 |
| `Rally_FlagFeather_01` | Curved feather banner | A6 91–97; B6 15–18; C9 64–71 |
| `Rally_FlagBanner_01` | Straight checkered banner | A6 67; B6 35 |
| `Rally_PaddockMarking_01` | Parking and service-position decal support | Supporting |

Material or graphic treatments: `Rally_GantryTruss_01_StartPanel`, `Rally_GantryTruss_01_FinishChecks`, `Rally_FlagFeather_01_Red`, `Rally_FlagFeather_01_Blue`, `Rally_FlagFeather_01_White`, `Rally_FlagFeather_01_Checks`, `Rally_FlagFeather_01_YellowBlue`, `Rally_FlagBanner_01_RedWhite`, `Rally_FlagBanner_01_BlackWhite`, `Rally_PaddockMarking_01_Parking`, `Rally_PaddockMarking_01_ServiceGrid`.

### 13.4 Service and decorative vehicles

| Asset ID | Form | References |
|---|---|---|
| `Vehicle_Camper_01` | Cab-over blue and white camper | A7 42 |
| `Vehicle_ServiceWagon_01` | Roof-rack station wagon | A7 53 |
| `Vehicle_Hatchback_01` | Compact civilian hatchback | A7 59 |
| `Vehicle_Trailer_01` | Small rounded white service trailer | B1 87; B2 64; B3 62; B6 94 |
| `Vehicle_ServiceVan_01` | Short white panel service van | C8 71 |
| `Vehicle_Excavator_01` | Tracked quarry excavator | C4 89 |
| `Vehicle_Tractor_01` | Low-detail farm tractor for vineyard and barn context | Supporting |
| `Vehicle_SupportTruck_01` | Utility truck to fill the service staging gap | Supporting |

### 14.1 Main modular rally car

| Asset ID | Form | References |
|---|---|---|
| `Vehicle_Rally_01` | Shared editable body shell with welded silhouette | A1 10–61; A1 74–94 |
| `Vehicle_Rally_Chassis_01` | Main underbody from underside view | A1 91 |
| `Vehicle_Rally_BumperFront_01` | Front bumper and lower intake surround | A1 71 |
| `Vehicle_Rally_BumperRear_01` | Rear bumper surround | A1 80 |
| `Vehicle_Rally_FenderFront_01` | Front flare pair with mirrored reuse | A1 13; A1 91 |
| `Vehicle_Rally_QuarterRear_01` | Rear quarter flare pair with mirrored reuse | A1 15; A1 92 |
| `Vehicle_Rally_Hood_01` | Hinged bonnet | A1 75 |
| `Vehicle_Rally_Hatch_01` | Rear hinged hatch | A1 83 |
| `Vehicle_Rally_Door_01` | Door component with opposite-hand instance | A1 91 |
| `Vehicle_Rally_Roof_01` | Separate roof panel | A1 76 |
| `Vehicle_Rally_Mirror_01` | Mirrored side mirror | A1 72–94 |
| `Vehicle_Rally_Grille_01` | Inset front grille | A1 73 |
| `Vehicle_Rally_Headlamp_01` | Headlight unit | A1 73 |
| `Vehicle_Rally_AuxLight_01` | Auxiliary spot pod shared across front | A1 73 |
| `Vehicle_Rally_Taillight_01` | Rear lens pair | A1 81 |
| `Vehicle_Rally_Indicator_01` | Amber indicator units | A1 73; A1 80 |
| `Vehicle_Rally_Spoiler_01` | Wing and mounts | A1 16; A1 96 |
| `Vehicle_Rally_MudFlap_01` | Lightweight flap component | A1 90–96 |
| `Vehicle_Rally_Exhaust_01` | Exhaust tip and visible routing | A1 82; A1 93 |
| `Vehicle_Rally_Glass_01` | One editable assembly for windshield, side and rear panes | A1 75; A1 91 |
| `Vehicle_Rally_Cabin_01` | Simple interior tub and dash | Supporting |
| `Vehicle_Rally_Cage_01` | Roll-cage assembly | Supporting |
| `Vehicle_Rally_Seat_01` | Reusable molded seat | Supporting |
| `Vehicle_Rally_SteeringWheel_01` | Separate steering wheel geometry | Supporting |
| `Vehicle_Rally_Antenna_01` | Roof antenna | A1 10; A1 28; A1 44 |

### 14.2 Wheel assemblies

| Asset ID | Form | References |
|---|---|---|
| `Wheel_Tire_Gravel_01` | Taller gravel sidewall and tire profile | A1 12; A1 90 |
| `Wheel_Tire_Asphalt_01` | Smooth lower-profile asphalt tire | Supporting |
| `Wheel_Rim_01` | Single classic rim with shared material variants | A1 13; A1 91 |
| `Wheel_Hub_01` | Hub and centre nuts | A1 92 |
| `Wheel_BrakeDisc_01` | Simplified disc | Supporting |
| `Wheel_BrakeCaliper_01` | Simplified caliper | Supporting |

Material or graphic treatments: `Wheel_Tire_Gravel_01_Gravel`, `Wheel_Rim_01_Dark`, `Wheel_Rim_01_Light`.

### 14.3 Car liveries

Material or graphic treatments: `Vehicle_Rally_01_WhiteRed`, `Vehicle_Rally_01_BlueYellow`, `Vehicle_Rally_01_YellowWhite`, `Vehicle_Rally_01_Red`, `Vehicle_Rally_01_TezzRallyOriginal`.

### 14.4 Additional rally car variants

| Asset ID | Form | Reference |
|---|---|---|
| `Vehicle_OffroadBuggy_01` | Rounded blue-and-cream off-road buggy with a gold skid plate and roof lights | O3 1–19, first column |

### 14.5 Modern Rally Coupe test vehicle

| Asset ID | Model | References |
|---|---|---|
| `Vehicle_ModernRallyCoupe_01` | Wide-arch coupe with editable body panels, interior and running gear, using satin gray inspection paint | Full [model sheet](../References/Images/Models/ModernRallyCoupe/ModelReference.png) and [construction sheet](../References/Images/Models/ModernRallyCoupe/ConstructionReference.png) |
| `Vehicle_ModernRallyCoupe_01_Refined` | Same coupe with a continuous low-poly shell, raised roof, fitted lights and fenders, and a smaller rear wing | [Six wheel-aligned comparison grids](../Blender/Renders/Vehicles/ModernRallyCoupe_Refined/Comparisons/Grid_Overview.png) |

### 15.1 Countryside showcase environments

- Asphalt corner, grassland, vineyard hairpin, and village (B1 0–75; C1–3; C6–8).

### 15.2 Mountain and water showcase environments

- Forest gravel, wet asphalt, muddy trail, quarry, riverside, stone bridge, cliffside (T1–5; T9; R2–6; C4–7).

### 15.3 Paddock showcase environment

- Rally paddock and service-area arrangement (A7; B1 75–100; B6; C8).

### 16.1 Asset library audit

Validation only.

### 16.2 Lighting and performance review

Validation only.

