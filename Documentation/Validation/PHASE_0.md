# Phase 0 validation

Completed on 10 December 2026. Scope was project setup, reference analysis, planning and an isolated pipeline test. Production asset modeling starts in Step 1.1.

## Environment

| Tool | Version and location |
|---|---|
| Blender | 5.3.0 (`02f0899d78e3`), `/Volumes/PrabhatT9/MacApps/Blender.app/Contents/MacOS/Blender` |
| Unity Editor | 6000.6.9f1 (`8c45277fb9c5`), `/Volumes/PrabhatT9/MacApps/Unity/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity` |
| Unity Hub | 4.0.2, `/Volumes/PrabhatT9/MacApps/Unity Hub.app` |
| Render pipeline | URP 17.6.0, linear color, Apple Silicon Metal validation |
| Xcode | 26.2 (`17C52`), active developer directory `/Applications/Xcode.app/Contents/Developer` |

Installed editor versions found were 6000.4.9f1, 6000.6.4f1 and 6000.6.9f1. The project uses the last installed release because it includes the matching URP tooling and the required editor-side Mac, Android and iOS modules. The 6.6 stream is outside the Unity LTS branches. [Unity 6.6 manual](https://docs.unity.com/en-us/engine/6000.6/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements)

## Platform checks

Unity reported the following results from `BuildPipeline.IsBuildTargetSupported`. The tests exercised the editor and Metal rendering. Player builds, deployment and device frame rates remain unverified.

| Target | Installed editor support | Build requirements and limits |
|---|---|---|
| macOS | Yes, Mono, including Apple Silicon and Intel variants | Install **Mac Build Support (IL2CPP)** for that optional backend. |
| Android | Yes, Android Build Support | Bundled Android SDK/NDK and OpenJDK folders are absent. Android Studio's external SDK includes API 36, while its listed side-by-side NDKs omit r27c and its bundled JBR is Java 25. Add **Android SDK & NDK Tools** and **OpenJDK** using Unity Hub, or configure API 36, NDK r27c (27.2.12479018) and OpenJDK 17 under External Tools. |
| iOS | Yes, iOS Build Support | Xcode and iOS 26.2 SDK present. Device signing and export remain unverified. |
| Windows | No | Add **Windows Build Support (Mono)** for Unity 6000.6.9f1 on this Apple Silicon host. Use a Windows host with the corresponding module for Windows IL2CPP. |
| Linux | No | Add **Linux Build Support (Mono)** for Unity 6000.6.9f1. Add **Linux Build Support (IL2CPP)** when that backend is required. |

Use the installed editor’s **Add modules** menu in Hub or the macOS ARM64 component installers for this exact revision. [Unity 6000.6.9f1 modules](https://unity.com/releases/editor/whats-new/6000.6.9f1#component-installers) · [Android toolchain versions](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/android/getting-started/sdksetup/supported-dependency-versions)

## Reference analysis

All six supplied model sheets were visually inspected, and SHA-256 checks showed their bytes were unchanged. No additional map, level, lighting or art-direction image was present. The inventory defines 238 reference-derived source meshes, including 59 alternate geometries within a family. It identifies 26 supporting meshes, 177 material or graphic treatment assignments, eight assembly groups and 120 source IDs with explicit cross-sheet matches. Counts are estimates from visible silhouettes and modular components. See the [source locators and reuse decisions](../ASSET_INVENTORY.md).

## Workspace validation

| Check | Result |
|---|---|
| Blender authoring | Reopened both native `.blend` files. Metric scale, named collections, reference rule, cameras, assigned materials, five selectable lighting scenes and empty source/export collections verified. |
| Unity initialization | The new project opened and compiled. URP resolved, three URP profiles loaded, and the showcase reopened with four cameras, one main camera, Golden Hour fog, sun, sky and shared Volume Profile persisted. |
| FBX geometry | Phase 0 gauge exported a 12-triangle model and schema-1 manifest. Blender dimensions were 2 × 5 × 3 m. Unity measured 2 × 3 × 5 m. Raised front and rear corner coordinates confirmed `(x, y, z) → (x, z, y)`, with Blender +Y mapping to Unity +Z. |
| Mesh attributes | Two exact UV coordinates and signed directional normals transferred. Both named material slots resolved to URP Lit. |
| Prefab and physics | One prefab with a 2 × 3 × 5 m non-trigger box at the measured center, Wood physics material and a dynamic 8 kg root Rigidbody with gravity and interpolation. The optional static trunk capsule used its specified dimensions and had no Rigidbody. Unity repeated the prefab operation with the same bytes and GUID. Blender reused the unchanged FBX and manifest on re-export. |
| Lighting and previews | Applied and captured all five Unity profiles with Metal and visually inspected the previews. Golden Hour and Sunset show progressively warmer sky and shadows. Neutral preserves the stage colors and disables fog. Inspected the Blender Cycles showcase render and the shared palette. |
| Workspace consistency | JSON configs and inventory IDs were parsed and cross-checked. The fixture remains isolated in `PipelineTest` directories and is absent from the showcase. |

## Findings and remaining limits

- Initial FBX trials placed the raised edge behind Unity forward when authored toward Blender −Y. Corrected the authoring convention to +Y and retested signed corners. Blender and Unity dimensions remained at 1:1 scale.
- The first Unity scene save omitted the default RenderSettings and shared Volume. Reapplied Golden Hour after setup, saved the scene and verified those serialized values on reopening.
- The tested Metal editor’s offscreen render request initially reused a material constant buffer while SRP Batching was active. The preview method disables batching during capture and restores both flags afterward. The three project quality assets keep SRP Batching enabled. Normal Game view and device performance remain separate checks.
- Sandboxed Unity launch returned a read-only project error. Validation succeeded through the normal licensing and package-cache services with approved execution. The editor logged licensing refresh, unsupported hardware chart-rasterizer and USB shutdown messages. These did not prevent compilation or validation. Blender emitted thumbnail-cache and API deprecation messages while the portable templates and Cycles render saved and reopened.
- The fixture exercises two FBX material slots and one primitive dynamic prefab. Production LOD behavior, collision compounds, real textures and alpha clipping are covered in their modeling steps. No build profiles, signing or platform performance are marked validated without executable builds.

## Visual evidence

- [Unity Golden Hour](Phase0_Unity_GoldenHour.png) · [Clear Day](Phase0_Unity_ClearDay.png) · [Overcast](Phase0_Unity_Overcast.png) · [Sunset](Phase0_Unity_Sunset.png) · [Neutral](Phase0_Unity_Neutral.png)
- [Blender Golden Hour](../../Blender/Renders/Showcases/Phase0_GoldenHour.png) and [shared palette](../Palette.png)
- [Compact editor and Blender evidence](PHASE_0_LOG.txt)

Phase 0 is complete. The following production step was [1.1 Broadleaf trees](PHASE_1_STEP_1_1.md).
