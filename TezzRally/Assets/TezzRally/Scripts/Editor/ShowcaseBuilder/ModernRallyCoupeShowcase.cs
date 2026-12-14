using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class ModernRallyCoupeShowcase
    {
        private const string Id = "Vehicle_ModernRallyCoupe_01";
        private const string RefinedId = Id + "_Refined";
        private const string ValidationSession = "TezzRally.ValidateModernRallyCoupe";
        private static readonly (string name, float x, float z)[] Corners =
        {
            ("FrontLeft", -.885f, 1.30f), ("FrontRight", .885f, 1.30f),
            ("RearLeft", -.885f, -1.30f), ("RearRight", .885f, -1.30f)
        };

        [MenuItem("TezzRally/Vehicles/Build Modern Rally Coupe Showcase")]
        public static void Build() => BuildShowcase(Id);

        [MenuItem("TezzRally/Vehicles/Build Refined Modern Rally Coupe Showcase")]
        public static void BuildRefined() => BuildShowcase(RefinedId);

        private static string ManifestPath(string id) => AssetPipeline.ModelRoot + "Vehicles/" + id + ".asset.json";

        private static void BuildShowcase(string id)
        {
            bool refined = id == RefinedId;
            string scenePath = AssetPipeline.Root + "Scenes/Showcases/Vehicles/ModernRallyCoupeShowcase" +
                (refined ? "_Refined.unity" : ".unity");
            var prefab = AssetPipeline.Build(ManifestPath(id), false);
            if (File.Exists(scenePath))
            {
                EditorSceneManager.OpenScene(scenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            car.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Reference Plane";
            plane.layer = LayerMask.NameToLayer("RallyEnvironment");
            plane.transform.localScale = new Vector3(3f, 1f, 3f);
            plane.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                AssetPipeline.Root + "Art/Materials/M_Showcase_Scale.mat");

            var camera = new GameObject("Coupe Inspection Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.nearClipPlane = .08f;
            camera.farClipPlane = 65f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.22f, .24f, .27f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Aim(camera, new Vector3(5.2f, 3.05f, 7.6f), new Vector3(0, refined ? .82f : .72f, .08f), 1.77f);

            var lighting = new GameObject("Neutral Lighting");
            var sun = lighting.AddComponent<Light>();
            sun.type = LightType.Directional;
            var volume = lighting.AddComponent<Volume>();
            volume.isGlobal = true;
            var neutral = PhaseZeroSetup.LoadLighting("Neutral");
            var rig = lighting.AddComponent<ShowcaseLighting>();
            rig.Configure(sun, volume, neutral, neutral);
            rig.Apply(neutral);
            var fill = new GameObject("Neutral Front Fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = .45f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(new Vector3(-.45f, -.50f, -.75f));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new IOException($"Could not save {scenePath}.");
        }

        public static void ValidateInPlayMode() => EnterValidation(Id);

        public static void ValidateRefinedInPlayMode() => EnterValidation(RefinedId);

        private static void EnterValidation(string id)
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this validation in Unity batch mode without -quit.");
            BuildShowcase(id);
            SessionState.SetString(ValidationSession, id);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void RegisterValidation()
        {
            EditorApplication.playModeStateChanged += CheckPlayMode;
        }

        private static void CheckPlayMode(PlayModeStateChange state)
        {
            string id = SessionState.GetString(ValidationSession, string.Empty);
            if (state != PlayModeStateChange.EnteredPlayMode || id.Length == 0)
                return;

            SessionState.EraseString(ValidationSession);
            var savedMode = Physics.simulationMode;
            int result = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var car = Object.FindObjectsByType<Rigidbody>().Single(body => body.name == id).gameObject;
                Verify(car, JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(ManifestPath(id))));
                CaptureIfRequested(car.GetComponent<LODGroup>(), Camera.main);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                result = 1;
            }
            finally
            {
                Physics.simulationMode = savedMode;
            }
            EditorApplication.Exit(result);
        }

        private static void Verify(GameObject car, AssetPipeline.Manifest recipe)
        {
            Require(car && car.transform.localScale == Vector3.one, "Expected one normalized coupe.");
            var visual = car.transform.Find("Visual");
            Require(visual && car.transform.Find("Collision"), "Missing visual or collision root.");
            var body = car.GetComponent<Rigidbody>();
            Require(body && car.GetComponentsInChildren<Rigidbody>().Length == 1, "Expected one root Rigidbody.");
            Require(car.GetComponentsInChildren<BoxCollider>().Length == 3, "Expected the three compound body boxes.");
            var lod = car.GetComponent<LODGroup>();
            Require(lod && lod.lodCount == 2, "Expected two rendered LODs.");
            var levels = lod.GetLODs();
            var counts = levels.Select(level => level.renderers.Sum(renderer =>
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                return Enumerable.Range(0, mesh.subMeshCount).Sum(index => (int)mesh.GetIndexCount(index) / 3);
            })).ToArray();
            Require(counts[0] == recipe.triangleCount && counts[1] > 0 && counts[1] < counts[0],
                "Imported mesh counts do not match the manifest and LOD structure.");

            var renderers = levels.SelectMany(level => level.renderers).ToArray();
            var materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Distinct().ToArray();
            Require(materials.All(material => material && material.shader.isSupported &&
                material.shader.name == "Universal Render Pipeline/Lit"), "All model slots must use supported URP Lit materials.");
            var paint = materials.Single(material => material.name.EndsWith("_TestPaint", StringComparison.Ordinal));
            Require(paint.GetTexture("_BaseMap") is Texture2D texture && texture.width == 16 && texture.height == 16,
                "The plain paint texture must reach Unity.");
            var glass = materials.Single(material => material.GetFloat("_Surface") == 1f);
            Require(glass.GetFloat("_Surface") == 1f && glass.renderQueue >= (int)RenderQueue.Transparent,
                "The glass material must stay transparent.");

            var transforms = visual.GetComponentsInChildren<Transform>();
            var wheels = car.GetComponentsInChildren<WheelCollider>();
            Require(wheels.Length == Corners.Length, "Expected four wheel colliders.");
            float radius = recipe.physics.vehicle.wheelRadius;
            foreach (var corner in Corners)
            {
                var spin = transforms.Single(part => part.name == "Wheel_" + corner.name);
                Require(spin.parent.name == "Knuckle_" + corner.name, "Wheel spin and knuckle must remain separate.");
                Require(Vector3.Distance(spin.position, new Vector3(corner.x, radius, corner.z)) < .002f,
                    "A measured hub was lost or moved during import.");
                var wheel = wheels.Single(collider => collider.name == "WheelCollider_" + corner.name);
                Require(Mathf.Abs(wheel.radius - radius) < .001f, "Wheel radius does not match the asset.");
                var tires = spin.GetComponentsInChildren<MeshRenderer>().Where(renderer =>
                    renderer.name.StartsWith("Tire_", StringComparison.Ordinal)).ToArray();
                Require(tires.Length == 2, "One spin pivot must carry both tire LODs.");
            }
            Physics.SyncTransforms();
            for (int tick = 0; tick < 100; tick++)
                Physics.Simulate(.02f);
            Require(wheels.All(wheel => wheel.GetGroundHit(out _)), "All four wheel colliders should make ground contact.");
            Require(body.position.y > -.13f && body.position.y < .10f, "The coupe did not settle at the expected height on the plane.");
            Debug.Log($"TEZZ coupe Play Mode passed. LOD triangles {counts[0]} / {counts[1]}; four wheel contacts, body Y {body.position.y:F3} m.");
            body.position = Vector3.zero;
            body.rotation = Quaternion.identity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        private static void CaptureIfRequested(LODGroup lod, Camera camera)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tezzCoupePreviewDirectory");
            if (index < 0 || index + 1 >= args.Length)
                return;

            string output = args[index + 1];
            lod.ForceLOD(0);
            ShowcaseCapture.Capture(camera, Path.Combine(output, "Unity_Front.png"), 1280, 840);
            Aim(camera, new Vector3(-5.1f, 3.28f, -7.1f), new Vector3(0, .72f, -.15f), 1.78f);
            ShowcaseCapture.Capture(camera, Path.Combine(output, "Unity_Rear.png"), 1280, 840);
            Aim(camera, new Vector3(1.25f, 4.8f, -7.9f), new Vector3(0, .57f, -.08f), 1.97f);
            ShowcaseCapture.Capture(camera, Path.Combine(output, "Unity_Elevated_LOD0.png"), 1280, 840);
            lod.ForceLOD(1);
            ShowcaseCapture.Capture(camera, Path.Combine(output, "Unity_Elevated_LOD1.png"), 1280, 840);
            lod.ForceLOD(-1);
        }

        private static void Aim(Camera camera, Vector3 position, Vector3 target, float size)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.orthographicSize = size;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
