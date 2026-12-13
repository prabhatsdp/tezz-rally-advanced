# Project plan

TezzRally will build a reusable rally asset library in reference order. Start with reusable vegetation, geology and terrain. Use the same assets in modular roads, bridges, rural scenes, paddock and car showcases. Each continuation closes one work item from the [phase plan](DEVELOPMENT_PHASES.md) and [progress tracker](PROGRESS.md).

## Per-step delivery

1. Inspect the specific sheet positions and comparable completed work. Confirm geometry variants, material reuse, dimensions, origins, LODs and physics classification before authoring.
2. Start with a copy of `Blender/Templates/AssetTemplate.blend`. Model individual assets into named export collections. Assign UVs, materials and textures. Keep originals editable and texture paths relative.
3. Inspect outlines and shading in Neutral and Golden Hour. Check evaluated geometry, origins, seams and budgets. Save the family file, export each asset and generate its manifest.
4. Import the assets in Unity and build or update prefabs. Validate scale, coordinates, shader/material assignments, LODs and behavior. Preserve manually maintained prefabs and material overrides.
5. For vegetation, add each new prefab and foliage variant to the shared `VegetationShowcase.unity` scene using **TezzRally → Vegetation → Update Flat Showcase**. Keep one flat reference plane and group the full collection at native scale. Check the camera and physics stability, capture evidence, and update progress, validation and inventory before stopping.

## Export and prefab commands

From the workspace root, set `TEZZ_BLENDER` and `TEZZ_UNITY` to the installed binaries listed in the [Phase 0 report](Validation/PHASE_0.md). Copy the structure of `Blender/Tests/Pipeline/AxisGauge.json` to make a recipe for a source asset. Add `references` entries with `file` and `rowAndApproximateX`. Texture dependencies use workspace-relative paths. The recipe material map matches Blender slot names and supplies `baseColor` or a preexisting `unityMaterialPath`. To use a staged sRGB texture with an auto-created material, add `unityBaseTexturePath`. Create custom URP materials for alpha clipping, normals, emissive textures or other special cases.

```sh
"$TEZZ_BLENDER" --background Blender/Assets/Vegetation/Trees/BroadleafTrees.blend \
  --python-exit-code 1 --python Blender/Scripts/Export/export_asset.py -- \
  path/to/asset-recipe.json --stage-unity
```

The exporter scans the named child collection under `EXPORT_ASSETS` and writes an individual FBX and a schema-1 manifest in `Blender/Exports/<Category>/`. It can copy both files to the corresponding `Art/Models/<Category>/` folder. It reuses an unchanged fingerprint and refuses to replace changed outputs by default. Capture source/preview/Unity validation evidence separately in the step report.

Select the staged `.asset.json` file in the Unity Project view and choose **TezzRally → Pipeline → Build Prefab From Selected Manifest**. For batch mode:

```sh
"$TEZZ_UNITY" -batchmode -nographics -quit -projectPath "$PWD/TezzRally" \
  -executeMethod TezzRally.Editor.AssetPipeline.BuildFromCommandLine \
  -tezzManifest Assets/TezzRally/Art/Models/Vegetation/Tree_Broadleaf_01.asset.json \
  -logFile /tmp/tezzrally-import.log
```

Review edits and obtain permission before using `--replace` or `-tezzReplacePrefab`. Reimported FBX data flows through model prefab references. Existing generated material assets remain editable. Keep the original asset IDs and their Unity GUIDs.

## Automation now and later

Phase 0 implements template and fixture generation, collection export and basic mesh checks, manifest-based import, material reuse, prefab building, simple physics/LOD setup, quality configurations, shared lighting and an executable setup check. Author silhouettes, appropriate LODs and collision proxies in Blender. Later tools can add batch collection exports, deeper mesh checks, custom compound-collider authoring, texture-atlas baking and showcase arrangement once production steps provide concrete examples.
