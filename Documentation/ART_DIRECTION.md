# Art direction

Use the six sheets in `References/Images/Models/` as the visual baseline. The Autumn Vegetation sheet pairs broad, readable crowns with visible branch forks and olive, amber and red seasonal accents. Rocks and Terrain Modules uses grouped facets and a continuous silhouette, with grass as a mass on upper surfaces. The Buildings sheet puts warm plaster beside terracotta roof planes and dark timber. The Track Kit and Assets Catalog establish subdued road colors, bright safety paint and shallow water foam.

Use original silhouettes and branding. Keep believable scale and avoid excessive surface detail. Broadleaf silhouettes should read at gameplay distance and retain a quiet inner canopy with irregular light gaps. Pine layers vary in width, taper and branch angle. Snow, moss, flowers and warm seasonal accents work best in coherent patches. Ground tiles and roads stay visually calm beneath the car. Reserve high contrast for road guidance, warning graphics and selected markings.

## Shared palette

![TezzRally shared material palette](Palette.png)

[Palette values](../Config/palette.json) are sRGB base colors. The six sheets are finished illustrations with lighting, so the swatches reflect their color relationships without sampling the rendered warm highlights directly. The selected ochres, reds and pinks are slightly quieter than the strongest reference accents. Neutral lighting is the baseline for color decisions. Light produces the warm highlights, cool shadows, peach horizon and atmospheric depth in showcases.

Use one geometry family with meaningful leaf, stone, paint or livery variations. Preserve foliage silhouette at LOD1 and reduce inner detail first. Prefer atlas detail and a few well-placed bevels over sculpted material noise. Use the gameplay camera to decide where extra triangles improve the result.

Phase 0 has six modeling sheets and no separate level, map, lighting or art-direction images. The lighting profiles therefore use the sheet backgrounds, cast shadows and supplied brief as the starting target. Reconcile the palette and profile choices when a level reference is added.
