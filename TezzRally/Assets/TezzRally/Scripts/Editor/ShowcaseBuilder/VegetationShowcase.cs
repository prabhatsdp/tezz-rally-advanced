using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TezzRally.Editor
{
    public static class VegetationShowcase
    {
        internal const string ScenePath = AssetPipeline.Root + "Scenes/Showcases/Vegetation/VegetationShowcase.unity";
        internal const string PlaneName = "Reference Plane";
        internal const string CollectionsName = "Vegetation";
        private const string LegacyScene = AssetPipeline.Root + "Scenes/Showcases/Vegetation/Showcase_01_BroadleafTrees.unity";
        private const int RowCapacity = 6;
        private const float ColumnSpacing = 13.5f;
        private const float RowSpacing = 16f;

        [MenuItem("TezzRally/Vegetation/Update Flat Showcase")]
        public static void Build()
        {
            var paths = PrefabPaths();
            if (paths.Length == 0)
                throw new InvalidOperationException("The vegetation prefab folder is empty.");

            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            bool isNew = scene.path != ScenePath;
            var collections = isNew ? new GameObject(CollectionsName) : scene.GetRootGameObjects().Single(obj => obj.name == CollectionsName);
            bool appended = AppendMissing(paths, collections.transform);
            if (!isNew && !appended)
            {
                VegetationShowcaseValidation.Run();
                return;
            }

            var plane = isNew ? CreatePlane() : scene.GetRootGameObjects().Single(obj => obj.name == PlaneName);
            var camera = isNew ? CreateCamera() : Camera.main;
            FrameCatalog(collections, plane, camera);
            if (isNew)
                AddLighting();

            if (isNew && File.Exists(LegacyScene))
            {
                if (!Environment.GetCommandLineArgs().Contains("-tezzMigrateLegacyVegetation"))
                    throw new InvalidOperationException("Build the pine step with the authorized legacy scene migration.");
                string error = AssetDatabase.MoveAsset(LegacyScene, ScenePath);
                if (!string.IsNullOrEmpty(error))
                    throw new IOException(error);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            VegetationShowcaseValidation.Run();
        }

        internal static string[] PrefabPaths() => AssetDatabase.FindAssets("t:Prefab", new[] { BroadleafShowcase.Prefabs.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".prefab", StringComparison.Ordinal))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        internal static string[] PlacedPrefabPaths(Transform collections) =>
            collections.Cast<Transform>().SelectMany(row => row.Cast<Transform>())
                .Select(item => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject))
                .Where(path => !string.IsNullOrEmpty(path))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();

        private static bool AppendMissing(string[] paths, Transform collections)
        {
            var alreadyPlaced = PlacedPrefabPaths(collections);
            var remaining = paths.Except(alreadyPlaced, StringComparer.Ordinal).ToArray();
            foreach (var family in remaining.GroupBy(GroupName))
            {
                int rowNumber = collections.childCount + 1;
                var familyItems = family.ToArray();
                for (int start = 0; start < familyItems.Length; start += RowCapacity)
                {
                    var items = familyItems.Skip(start).Take(RowCapacity).ToArray();
                    var row = new GameObject($"{family.Key} • Row {rowNumber}").transform;
                    row.SetParent(collections, false);
                    row.localPosition = Vector3.forward * (rowNumber - 1) * RowSpacing;
                    for (int index = 0; index < items.Length; index++)
                    {
                        var source = AssetDatabase.LoadAssetAtPath<GameObject>(items[index]);
                        var prefab = (GameObject)PrefabUtility.InstantiatePrefab(source, row);
                        prefab.transform.localPosition = Vector3.right * (index - (items.Length - 1) * .5f) * ColumnSpacing;
                    }
                    rowNumber++;
                }
            }
            return remaining.Length > 0;
        }

        private static string GroupName(string path)
        {
            var parts = Path.GetFileNameWithoutExtension(path).Split('_');
            string family = parts.Length > 1 && parts[0] == "Tree" ? parts[1] : parts[0];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant ? family + " colors" : family;
        }

        private static GameObject CreatePlane()
        {
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = PlaneName;
            plane.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(AssetPipeline.Root + "Art/Materials/M_Showcase_Catalog.mat");
            return plane;
        }

        private static Camera CreateCamera()
        {
            var camera = new GameObject("Vegetation Overview").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.farClipPlane = 250;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        private static void FrameCatalog(GameObject collections, GameObject plane, Camera camera)
        {
            var renderers = collections.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            plane.transform.position = new Vector3(bounds.center.x, 0, bounds.center.z);
            plane.transform.localScale = new Vector3((bounds.size.x + 14) / 10, 1, (bounds.size.z + 15) / 10);

            camera.transform.rotation = Quaternion.Euler(49, 0, 0);
            camera.transform.position = bounds.center - camera.transform.forward * 115;
            float projectedHeight = bounds.size.y * Mathf.Cos(49 * Mathf.Deg2Rad) +
                bounds.size.z * Mathf.Sin(49 * Mathf.Deg2Rad);
            camera.orthographicSize = Mathf.Max(bounds.size.x / 1.60f, projectedHeight) * .53f + 4f;
        }

        private static void AddLighting()
        {
            var lighting = new GameObject("Neutral Lighting");
            var sun = lighting.AddComponent<Light>();
            sun.type = LightType.Directional;
            var volume = lighting.AddComponent<Volume>();
            volume.isGlobal = true;
            var neutral = PhaseZeroSetup.LoadLighting("Neutral");
            var rig = lighting.AddComponent<ShowcaseLighting>();
            rig.Configure(sun, volume, neutral, neutral);
            rig.Apply(neutral);
        }
    }
}
