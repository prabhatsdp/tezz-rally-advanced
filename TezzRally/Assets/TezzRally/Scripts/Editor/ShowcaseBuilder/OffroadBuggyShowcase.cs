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
    public static class OffroadBuggyShowcase
    {
        internal const string AssetId = "Vehicle_OffroadBuggy_01";
        internal const string ScenePath = AssetPipeline.Root + "Scenes/Showcases/Vehicles/OffroadBuggyShowcase.unity";
        private const string ManifestPath = AssetPipeline.ModelRoot + "Vehicles/" + AssetId + ".asset.json";

        [MenuItem("TezzRally/Vehicles/Build Off-road Buggy Showcase")]
        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            var prefab = AssetPipeline.Build(ManifestPath, args.Contains("-tezzReplacePrefab"));
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (scene.path != ScenePath)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                plane.name = "Reference Plane";
                plane.layer = LayerMask.NameToLayer("RallyEnvironment");
                plane.transform.localScale = new Vector3(3, 1, 3);
                plane.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    AssetPipeline.Root + "Art/Materials/M_Showcase_Catalog.mat");

                var camera = new GameObject("Buggy Overview").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.orthographic = true;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 80;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.23f, .24f, .27f);
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                Aim(camera, new Vector3(-5.65f, 3.38f, 7.2f), new Vector3(0, 1.13f, .10f), 1.96f);

                var lighting = new GameObject("Neutral Lighting");
                var sun = lighting.AddComponent<Light>();
                sun.type = LightType.Directional;
                var volume = lighting.AddComponent<Volume>();
                volume.isGlobal = true;
                var profile = PhaseZeroSetup.LoadLighting("Neutral");
                var rig = lighting.AddComponent<ShowcaseLighting>();
                rig.Configure(sun, volume, profile, profile);
                rig.Apply(profile);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException($"Could not save {ScenePath}.");
            }
            OffroadBuggyValidation.Validate();
            int output = Array.IndexOf(args, "-tezzBuggyPreviewDirectory");
            if (output >= 0 && output + 1 < args.Length)
                Capture(args[output + 1]);
        }

        private static void Aim(Camera camera, Vector3 position, Vector3 target, float size)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.orthographicSize = size;
        }

        private static void Capture(string directory)
        {
            var camera = Camera.main;
            var transform = camera.transform;
            var oldPosition = transform.position;
            var oldRotation = transform.rotation;
            var oldSize = camera.orthographicSize;
            var lod = GameObject.Find(AssetId).GetComponent<LODGroup>();
            void Save(string view) => ShowcaseCapture.Capture(camera, Path.Combine(directory, AssetId + "_Unity_" + view + ".png"));
            try
            {
                lod.ForceLOD(0);
                Save("Front");
                Aim(camera, new Vector3(5.5f, 4f, -7f), new Vector3(0, 1.08f, -.08f), 1.99f);
                Save("Rear");
                Aim(camera, new Vector3(-5.2f, 7.8f, 7f), new Vector3(0, 1f, 0), 2.17f);
                Save("Elevated");
                lod.ForceLOD(1);
                Save("LOD1");
            }
            finally
            {
                lod.ForceLOD(-1);
                transform.SetPositionAndRotation(oldPosition, oldRotation);
                camera.orthographicSize = oldSize;
            }
        }
    }
}
