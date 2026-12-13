using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TezzRally.Editor
{
    public static class MusafirArticulatedPlaygroundBuilder
    {
        public const string PrefabPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_MusafirManualArticulated.prefab";
        public const string ScenePath = AssetPipeline.Root + "Scenes/TestLevels/MusafirManualArticulatedPlayground.unity";
        internal const string MeshPath = AssetPipeline.Root + "Art/Models/Vehicles/Flash72Articulated/RunningGear.asset";

        [MenuItem("TezzRally/Vehicles/Build Articulated Manual Playground")]
        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab)
                prefab = MusafirManualPlaygroundBuilder.CopyVehicle(MusafirManualPlaygroundBuilder.PrefabPath,
                    PrefabPath, typeof(MusafirArticulatedManualController), Configure);
            MusafirManualPlaygroundBuilder.CopyScene(MusafirManualPlaygroundBuilder.ScenePath, ScenePath, prefab);
        }

        private static void Configure(GameObject root) => MusafirRunningGearBuilder.Build(root, MeshPath);
    }
}
