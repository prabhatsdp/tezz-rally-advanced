using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class PineConiferPipeline
    {
        private const string TexturePath = AssetPipeline.Root + "Art/Textures/Vegetation/Pine/T_Pine_NeedleCards.png";
        private const string MaterialFolder = AssetPipeline.Root + "Art/Materials/Vegetation/Pine/";

        [Serializable] private sealed class Tree
        {
            public string id;
            public float capsuleRadius, capsuleHeight;
        }

        [Serializable] private sealed class Variant
        {
            public string id, baseId, needleColor;
        }

        [Serializable] private sealed class Config
        {
            public Tree[] trees;
            public Variant[] variants;
            public string needleColor;
            public float[] lodScreenHeights;
        }

        public static void Build()
        {
            var config = ReadConfig();
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            SaveNeedles("M_Pine_Needles", config.needleColor);
            foreach (var tree in config.trees)
                AssetPipeline.Build(AssetPipeline.ModelRoot + $"Vegetation/{tree.id}.asset.json", false);
            foreach (var variant in config.variants)
                SaveVariant(variant);

            AssetDatabase.SaveAssets();
            Validate();
            VegetationShowcase.Build();
        }

        public static void Validate()
        {
            var config = ReadConfig();
            foreach (var tree in config.trees)
                TreePrefabValidation.Check(tree.id, tree.capsuleRadius, tree.capsuleHeight, config.lodScreenHeights);
            foreach (var variant in config.variants)
                TreePrefabValidation.CheckVariant(variant.id, variant.baseId, "_Needles_");
            Debug.Log("TEZZ Pine and conifer prefab validation passed.");
        }

        private static Config ReadConfig() => JsonUtility.FromJson<Config>(File.ReadAllText("../Config/pine.json"));

        private static Material SaveNeedles(string name, string hex)
        {
            string path = MaterialFolder + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;
            var texture = FoliageCardMaterials.LoadAtlas(TexturePath);
            if (!texture || !ColorUtility.TryParseHtmlString(hex, out Color color))
                throw new InvalidDataException($"Pine needle atlas or color missing for {name}.");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {name = name, enableInstancing = true};
            FoliageCardMaterials.Apply(material, texture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .08f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SaveVariant(Variant variant)
        {
            string path = BroadleafShowcase.Prefabs + variant.id + ".prefab";
            if (File.Exists(path))
                return;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(BroadleafShowcase.Prefabs + variant.baseId + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                instance.name = variant.id;
                var needles = SaveNeedles("M_Pine_Needles_" + variant.id.Substring(variant.baseId.Length + 1), variant.needleColor);
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.name.Contains("_Needles_", StringComparison.Ordinal))
                        renderer.sharedMaterial = needles;
                }
                PrefabUtility.SaveAsPrefabAsset(instance, path, out bool success);
                if (!success)
                    throw new IOException($"Could not save {variant.id}.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
