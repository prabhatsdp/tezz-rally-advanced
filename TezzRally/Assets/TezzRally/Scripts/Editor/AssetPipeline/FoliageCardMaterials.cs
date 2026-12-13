using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally.Editor
{
    internal static class FoliageCardMaterials
    {
        internal const float Cutoff = .42f;

        internal static Texture2D LoadAtlas(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer || !importer.DoesSourceTextureHaveAlpha())
                throw new InvalidDataException($"Missing RGBA foliage atlas: {path}");

            if (importer.alphaSource != TextureImporterAlphaSource.FromInput ||
                !importer.alphaIsTransparency || !importer.mipmapEnabled ||
                !importer.mipMapsPreserveCoverage || !Mathf.Approximately(importer.alphaTestReferenceValue, Cutoff) ||
                importer.wrapMode != TextureWrapMode.Clamp || !importer.sRGBTexture || importer.maxTextureSize != 512)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = Cutoff;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.sRGBTexture = true;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static void Apply(Material material, Texture2D atlas)
        {
            material.SetTexture("_BaseMap", atlas);
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", Cutoff);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.doubleSidedGI = true;
        }
    }
}
