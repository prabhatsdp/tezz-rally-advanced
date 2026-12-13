using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class VegetationShowcaseValidation
    {
        private const string PlayCheck = "TezzRally.FlatVegetationPlayCheck";

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(VegetationShowcase.ScenePath);
            var roots = scene.GetRootGameObjects();
            var catalog = roots.Single(root => root.name == VegetationShowcase.CollectionsName);
            var plane = roots.Single(root => root.name == VegetationShowcase.PlaneName);
            var expected = VegetationShowcase.PrefabPaths();
            var actual = VegetationShowcase.PlacedPrefabPaths(catalog.transform);
            Require(actual.SequenceEqual(expected), "Place each vegetation prefab exactly once.");
            var otherMeshes = roots.Where(root => root != catalog)
                .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            Require(otherMeshes.Length == 1 && otherMeshes[0].gameObject == plane &&
                plane.GetComponent<MeshCollider>() && !Object.FindAnyObjectByType<Terrain>(),
                "The showcase must have one flat reference plane as its only scenery.");
            Require(otherMeshes[0].bounds.size.y <= .001f &&
                Mathf.Abs(plane.transform.position.y) < .001f, "The reference plane is not level at y = 0.");
            Require(catalog.transform.Cast<Transform>().SelectMany(row => row.Cast<Transform>())
                .All(instance => Mathf.Abs(instance.position.y) < .001f &&
                    (instance.lossyScale - Vector3.one).sqrMagnitude < .00001f),
                "Vegetation roots must rest on the reference plane at native scale.");
            Require(Camera.main && Camera.main.orthographic &&
                RenderSettings.skybox == PhaseZeroSetup.LoadLighting("Neutral").skybox &&
                !RenderSettings.fog, "The neutral overview settings did not persist.");
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
                Require(renderer.sharedMaterials.All(material => material && material.shader && material.shader.isSupported),
                    $"Missing supported material on {renderer.name}.");

            var args = Environment.GetCommandLineArgs();
            int preview = Array.IndexOf(args, "-tezzVegetationPreview");
            if (preview >= 0 && preview + 1 < args.Length)
            {
                var groups = catalog.GetComponentsInChildren<LODGroup>();
                foreach (var group in groups)
                    group.ForceLOD(0);
                try
                {
                    ShowcaseCapture.Capture(Camera.main, args[preview + 1], 1680, 1090);
                }
                finally
                {
                    foreach (var group in groups)
                        group.ForceLOD(-1);
                }
            }
            Debug.Log($"TEZZ flat showcase: {actual.Length} linked vegetation prefabs, one plane, no terrain.");
        }

        public static void BeginPlayCheck()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this command in a batch editor.");
            EditorSceneManager.OpenScene(VegetationShowcase.ScenePath);
            SessionState.SetBool(PlayCheck, true);
            AttachPlayCheck();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void AttachPlayCheck()
        {
            if (!SessionState.GetBool(PlayCheck, false))
                return;
            EditorApplication.update -= CheckInPlay;
            EditorApplication.update += CheckInPlay;
        }

        private static void CheckInPlay()
        {
            if (!EditorApplication.isPlaying)
                return;
            EditorApplication.update -= CheckInPlay;
            SessionState.EraseBool(PlayCheck);
            try
            {
                Physics.SyncTransforms();
                var trunks = Object.FindObjectsByType<CapsuleCollider>();
                foreach (var trunk in trunks)
                {
                    Vector3 center = trunk.transform.TransformPoint(trunk.center);
                    float offset = trunk.radius + .12f;
                    bool hit = Physics.Raycast(center + Vector3.right * offset, Vector3.left, out var result,
                        offset + .05f, LayerMask.GetMask("RallyEnvironment"), QueryTriggerInteraction.Ignore);
                    Require(hit && result.collider == trunk, $"Trunk collision failed on {trunk.transform.root.name}.");
                }

                var plane = GameObject.Find(VegetationShowcase.PlaneName);
                var floor = plane.GetComponent<MeshCollider>();
                var edge = new Vector3(floor.bounds.max.x - .25f, 8f, floor.bounds.min.z + .25f);
                Require(Physics.Raycast(edge, Vector3.down, out var ground, 10f) && ground.collider == floor,
                    "Ground raycast missed the reference plane.");
                Require(trunks.Length > 0 && !Object.FindAnyObjectByType<Rigidbody>(), "Unexpected dynamic body or missing trees.");
                Debug.Log($"TEZZ Play Mode verified the flat plane and all {trunks.Length} static trunk colliders.");
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }
    }
}
