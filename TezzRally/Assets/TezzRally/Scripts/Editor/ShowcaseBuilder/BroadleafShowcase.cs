using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class BroadleafShowcase
    {
        internal const string Prefabs = AssetPipeline.Root + "Prefabs/Vegetation/";
        internal const string Materials = AssetPipeline.Root + "Art/Materials/Vegetation/Broadleaf/";
        internal const string Textures = AssetPipeline.Root + "Art/Textures/Vegetation/Broadleaf/";
        private const string ConfigPath = "../Config/broadleaf.json";

        [Serializable] internal sealed class Tree
        {
            public string id, label;
            public float capsuleRadius, capsuleHeight;
        }

        [Serializable] internal sealed class Variant
        {
            public string id, baseId, label, crown, spray;
        }

        [Serializable] internal sealed class Colors
        {
            public string bark, crown, spray;
        }

        [Serializable] internal sealed class Config
        {
            public Tree[] trees;
            public Variant[] variants;
            public Colors baseColors;
            public float[] lodScreenHeights;
        }

        internal static Config ReadConfig() => JsonUtility.FromJson<Config>(File.ReadAllText(ConfigPath));

        public static void Build()
        {
            var config = ReadConfig();
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            if (!File.Exists(Materials + "M_Broadleaf_Spray.mat"))
                ImportTextures();
            MaterialFor("Bark", config.baseColors.bark, false);
            MaterialFor("Crown", config.baseColors.crown, true);
            MaterialFor("Spray", config.baseColors.spray, true);

            var prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (var tree in config.trees)
            {
                var prefab = AssetPipeline.Build(AssetPipeline.ModelRoot + $"Vegetation/{tree.id}.asset.json", false);
                prefabs.Add(tree.id, prefab);
            }

            foreach (var variant in config.variants)
                prefabs.Add(variant.id, SaveVariant(variant, prefabs[variant.baseId]));

            AssetDatabase.SaveAssets();
            BroadleafValidation.Run();
            VegetationShowcase.Build();
        }

        private static void ImportTextures()
        {
            foreach (string name in new[] {"Bark", "Spray"})
            {
                string path = Textures + $"T_Broadleaf_{name}.png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer)
                    throw new FileNotFoundException("Expected staged texture", path);
                bool mask = name == "Spray";
                bool differs = importer.alphaSource != (mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None) ||
                    !importer.mipmapEnabled || importer.alphaIsTransparency != mask ||
                    importer.mipMapsPreserveCoverage != mask || (mask && importer.alphaTestReferenceValue != .42f) ||
                    importer.wrapMode != (mask ? TextureWrapMode.Clamp : TextureWrapMode.Repeat) ||
                    importer.sRGBTexture != true || importer.maxTextureSize != 512;
                if (!differs)
                    continue;
                importer.sRGBTexture = true;
                importer.maxTextureSize = 512;
                importer.mipmapEnabled = true;
                importer.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = mask;
                importer.mipMapsPreserveCoverage = mask;
                if (mask)
                    importer.alphaTestReferenceValue = .42f;
                importer.wrapMode = mask ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        private static Material MaterialFor(string part, string hex, bool mask, string suffix = "")
        {
            string name = $"M_Broadleaf_{part}{suffix}";
            string path = Materials + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = name,
                enableInstancing = true,
                renderQueue = mask ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry
            };
            material.SetColor("_BaseColor", Parse(hex));
            material.SetFloat("_Smoothness", part == "Bark" ? .12f : .06f);
            if (mask)
                FoliageCardMaterials.Apply(material, FoliageCardMaterials.LoadAtlas(Textures + "T_Broadleaf_Spray.png"));
            else
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "T_Broadleaf_Bark.png"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject SaveVariant(Variant variant, GameObject source)
        {
            string path = Prefabs + variant.id + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
                return existing;
            var root = (GameObject)PrefabUtility.InstantiatePrefab(source);
            root.name = variant.id;
            try
            {
                string suffix = "_" + variant.id.Substring(variant.baseId.Length + 1);
                var crown = MaterialFor("Crown", variant.crown, true, suffix);
                var spray = MaterialFor("Spray", variant.spray, true, suffix);
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.name.Contains("_Crown_", StringComparison.Ordinal))
                        renderer.sharedMaterial = crown;
                    if (renderer.name.Contains("_Spray_", StringComparison.Ordinal))
                        renderer.sharedMaterial = spray;
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success)
                    throw new IOException($"Unable to save {variant.id}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Color Parse(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color)
            ? color : throw new InvalidDataException($"Invalid material color {hex}");
    }
}
