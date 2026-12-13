using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirManualPlaygroundBuilder
    {
        public const string PrefabPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_MusafirManual.prefab";
        public const string ScenePath = AssetPipeline.Root + "Scenes/TestLevels/MusafirManualPlayground.unity";

        [MenuItem("TezzRally/Vehicles/Build Musafir Manual Playground")]
        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab)
                prefab = CopyVehicle(MusafirPlaygroundBuilder.PrefabPath, PrefabPath, typeof(MusafirManualVehicleController));
            CopyScene(MusafirPlaygroundBuilder.ScenePath, ScenePath, prefab);
        }

        internal static void CopyScene(string source, string destination, GameObject prefab)
        {
            if (!AssetDatabase.CopyAsset(source, destination))
                throw new IOException($"Could not create {destination}.");

            var scene = EditorSceneManager.OpenScene(destination);
            var driver = Object.FindAnyObjectByType<MusafirMvpDriver>();
            var oldTruck = driver.Vehicle.gameObject;
            var truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            truck.transform.SetParent(oldTruck.transform.parent, false);
            truck.transform.SetLocalPositionAndRotation(oldTruck.transform.localPosition, oldTruck.transform.localRotation);
            truck.transform.localScale = oldTruck.transform.localScale;
            var chase = Object.FindAnyObjectByType<MusafirChaseCamera>();
            chase.Configure(truck.transform);
            driver.Configure(truck.GetComponent<MusafirManualVehicleController>(), chase, driver.Stations,
                driver.Presets.ToArray(), true);
            Object.DestroyImmediate(oldTruck);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {destination}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Saved {destination}.");
        }

        internal static GameObject CopyVehicle(string source, string destination, Type controller, Action<GameObject> configure = null)
        {
            if (!AssetDatabase.CopyAsset(source, destination))
                throw new IOException($"Could not create {destination}.");
            var root = PrefabUtility.LoadPrefabContents(destination);
            var buffer = new GameObject("Temporary controller serialization buffer");
            try
            {
                root.name = Path.GetFileNameWithoutExtension(destination);
                var baseline = root.GetComponent<MusafirVehicleController>();
                var prototype = buffer.AddComponent(controller);
                EditorUtility.CopySerializedManagedFieldsOnly(baseline, prototype);
                Object.DestroyImmediate(baseline);
                EditorUtility.CopySerializedManagedFieldsOnly(prototype, root.AddComponent(controller));
                configure?.Invoke(root);
                return PrefabUtility.SaveAsPrefabAsset(root, destination) ?? throw new IOException($"Could not save {destination}.");
            }
            finally
            {
                Object.DestroyImmediate(buffer);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
