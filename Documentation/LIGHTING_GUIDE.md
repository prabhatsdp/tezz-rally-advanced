# Lighting guide

[Shared lighting data](../Config/lighting.json) seeds the reusable profiles. Unity assets are in `Assets/TezzRally/Rendering/Lighting/` and their Volume Profiles in `Rendering/Volumes/`. The procedural sky shader interpolates between the profile horizon and zenith. Unity uses exponential-squared fog, a single directional sun, hemispherical ambient colors and an ACES post-processing Volume. The Blender templates use separate selectable scenes with linked geometry, Cycles/AgX, a per-profile directional light and a matching world setup. Blender and Unity are visually aligned by eye because their lighting and tone mapping differ.

| Profile | Sun elevation | Intended use |
|---|---:|---|
| Golden Hour | 23° | Default showcase, peach sun and cool fill |
| Clear Day | 52° | Clean visibility and brighter, shorter contrast |
| Overcast | 48° | Lower direct contrast and cool, softer ambient light |
| Sunset | 10° | Long shadows, warmer sun and a pink horizon |
| Neutral | 44° | White key, neutral fill and fog disabled for review |

In Unity, select **Lighting** and use the Showcase Lighting component's context menu for **Apply Primary Lighting** or **Apply Neutral Lighting**. To preview a different profile, assign it to the component’s Primary field on a working scene copy, then apply it. Save intentional scene changes. In Blender use the scene picker for the five profiles. Start asset work in Neutral and review presentation in Golden Hour.

The shared Unity vegetation showcase uses the Neutral profile and one orthographic overview camera on the flat reference plane. The Phase 0 lighting template retains additional camera and profile examples for separate rendering work.
