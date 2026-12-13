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
    public static class PhaseZeroValidation
    {
        private const string GaugeManifest = AssetPipeline.ModelRoot + "PipelineTest/AxisGauge.asset.json";

        public static void Run()
        {
            var prefab = AssetPipeline.Build(GaugeManifest, Environment.GetCommandLineArgs().Contains("-tezzRebuildGauge"));
            CheckGauge(prefab);
            CheckStaticCapsule();
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            string guid = AssetDatabase.AssetPathToGUID(prefabPath);
            byte[] before = File.ReadAllBytes(prefabPath);
            Require(AssetPipeline.Build(GaugeManifest, false) == prefab &&
                AssetDatabase.AssetPathToGUID(prefabPath) == guid && before.SequenceEqual(File.ReadAllBytes(prefabPath)),
                "Repeat operation must retain the original prefab and GUID.");

            Require(PlayerSettings.colorSpace == ColorSpace.Linear, "Project must use linear color.");
            Require(QualitySettings.names.SequenceEqual(new[] {"Mobile Low", "Mobile High", "Desktop"}),
                "Unexpected quality levels.");
            var expectedScale = new[] {0.8f, 0.95f, 1.0f};
            var expectedMsaa = new[] {1, 2, 4};
            var expectedDistance = new[] {48f, 84f, 150f};
            for (int index = 0; index < QualitySettings.names.Length; index++)
            {
                var urp = QualitySettings.GetRenderPipelineAssetAt(index) as UniversalRenderPipelineAsset;
                Require(urp && Mathf.Approximately(urp.renderScale, expectedScale[index]) &&
                    urp.msaaSampleCount == expectedMsaa[index] &&
                    Mathf.Approximately(urp.shadowDistance, expectedDistance[index]) && urp.useSRPBatcher,
                    $"Invalid render pipeline at quality {index}.");
            }

            CheckTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            CheckTarget(BuildTargetGroup.Android, BuildTarget.Android);
            CheckTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            CheckTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            CheckTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);

            var scene = EditorSceneManager.OpenScene(PhaseZeroSetup.ScenePath);
            Require(scene.IsValid() && scene.isLoaded, "Showcase scene did not open.");
            var rig = UnityEngine.Object.FindAnyObjectByType<ShowcaseLighting>();
            var volume = UnityEngine.Object.FindAnyObjectByType<Volume>();
            var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            Require(rig && volume && volume.isGlobal && cameras.Length == 4 && cameras.Count(camera => camera.enabled) == 1 &&
                Camera.main && Camera.main.name == "Overview", "Missing showcase lighting, volume or cameras.");
            var golden = PhaseZeroSetup.LoadLighting("GoldenHour");
            Require(golden && RenderSettings.fog && RenderSettings.skybox == golden.skybox &&
                volume.sharedProfile == golden.volume && RenderSettings.sun &&
                Mathf.Approximately(RenderSettings.sun.intensity, golden.sunIntensity),
                "Golden Hour must be active when the saved showcase reopens.");
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
                Require(renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.isSupported,
                    $"Missing shader/material on {renderer.name}.");

            var args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-tezzPreviewDirectory");
            string output = outputIndex >= 0 && outputIndex + 1 < args.Length
                ? Path.GetFullPath(args[outputIndex + 1]) : null;
            foreach (string id in new[] {"GoldenHour", "ClearDay", "Overcast", "Sunset", "Neutral"})
            {
                var profile = PhaseZeroSetup.LoadLighting(id);
                Require(profile && profile.skybox && profile.skybox.shader.isSupported && profile.volume,
                    $"Incomplete profile {id}.");
                rig.Apply(profile);
                Require(RenderSettings.fog == (id != "Neutral") &&
                    RenderSettings.skybox == profile.skybox && volume.sharedProfile == profile.volume &&
                    RenderSettings.sun && Mathf.Approximately(RenderSettings.sun.intensity, profile.sunIntensity),
                    $"Profile {id} failed application.");
                if (output != null)
                    ShowcaseCapture.Capture(Camera.main, Path.Combine(output, "Phase0_Unity_" + id + ".png"));
                Debug.Log($"TEZZ applied lighting profile {id}.");
            }
            Debug.Log("TEZZ Phase 0 validation passed. Showcase scene was not saved by validation.");
        }

        private static void CheckGauge(GameObject prefab)
        {
            var body = prefab.GetComponent<Rigidbody>();
            var box = prefab.transform.Find("Collision").GetComponent<BoxCollider>();
            Require(body && !body.isKinematic && body.useGravity && Mathf.Approximately(body.mass, 8) &&
                body.interpolation == RigidbodyInterpolation.Interpolate, "Unexpected test Rigidbody.");
            Require(box && !box.isTrigger && (box.size - new Vector3(2, 3, 5)).magnitude < 0.001f &&
                (box.center - new Vector3(0, 1.5f, -0.5f)).magnitude < 0.001f &&
                box.sharedMaterial && box.sharedMaterial.name == "PM_Wood" &&
                prefab.layer == LayerMask.NameToLayer("RallyDynamic"), $"Unexpected test collider or layer. {box?.center}");

            var meshFilter = prefab.GetComponentInChildren<MeshFilter>();
            var mesh = meshFilter.sharedMesh;
            var renderer = meshFilter.GetComponent<MeshRenderer>();
            var transformedVertices = mesh.vertices.Select(meshFilter.transform.TransformPoint).ToArray();
            Require(transformedVertices.Any(point => (point - new Vector3(1, 3, 2)).magnitude < 0.001f) &&
                transformedVertices.Any(point => (point - new Vector3(-1, 1, -3)).magnitude < 0.001f),
                "Axis conversion or translation failed. Vertices: " + string.Join(", ", transformedVertices.Distinct()));
            Require(mesh.uv.Length == mesh.vertexCount &&
                mesh.uv.Any(point => (point - new Vector2(0.13f, 0.24f)).magnitude < 0.001f) &&
                mesh.uv.Any(point => (point - new Vector2(0.81f, 0.77f)).magnitude < 0.001f),
                "FBX UV coordinates failed to transfer.");
            Require(mesh.normals.Length == mesh.vertexCount &&
                mesh.normals.Select(meshFilter.transform.TransformDirection).Any(normal =>
                    Vector3.Dot(normal.normalized, Vector3.down) > 0.999f) &&
                mesh.normals.Select(meshFilter.transform.TransformDirection).Any(normal =>
                    Vector3.Dot(normal.normalized, Vector3.forward) > 0.999f),
                "FBX normal directions failed to transfer.");
            Require(renderer.sharedMaterials.Select(material => material.name).OrderBy(name => name)
                .SequenceEqual(new[] {"M_GaugeBody", "M_GaugeForward"}) &&
                renderer.sharedMaterials.All(material => material.shader.name == "Universal Render Pipeline/Lit"),
                "FBX material slot names did not resolve to URP materials.");
            Debug.Log("TEZZ gauge passed dimensions, signed orientation, UV values, normal directions, material slots, prefab, collider and Rigidbody.");
        }

        private static void CheckStaticCapsule()
        {
            var root = new GameObject("Temporary capsule check");
            try
            {
                const string json = "{\"classification\":\"Static\",\"collider\":\"Capsule\",\"surface\":\"Wood\"," +
                    "\"primitive\":{\"center\":{\"y\":2},\"height\":4,\"radius\":0.3}}";
                var physics = JsonUtility.FromJson<AssetPipeline.PhysicsSpec>(json);
                AssetPipeline.ConfigurePhysics(root, Array.Empty<MeshFilter>(), new Bounds(Vector3.zero, Vector3.one * 10), physics);
                var capsule = root.GetComponentInChildren<CapsuleCollider>();
                Require(capsule && Mathf.Approximately(capsule.radius, 0.3f) && Mathf.Approximately(capsule.height, 4) &&
                    capsule.center == new Vector3(0, 2, 0) && !root.GetComponent<Rigidbody>() &&
                    root.layer == LayerMask.NameToLayer("RallyEnvironment"), "Static trunk capsule ignored the recipe.");
                Debug.Log("TEZZ optional static trunk capsule passed dimensions, layer, and no Rigidbody.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CheckTarget(BuildTargetGroup group, BuildTarget target) =>
            Debug.Log($"TEZZ target module {target}: {BuildPipeline.IsBuildTargetSupported(group, target)}");

        private static void Require(bool condition, string failure)
        {
            if (!condition)
                throw new InvalidDataException(failure);
        }
    }
}
