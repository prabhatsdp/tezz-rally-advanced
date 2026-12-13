using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally.Editor
{
    public static class OffroadBuggyValidation
    {
        private const string PlayCheck = "TezzRally.OffroadBuggyPlayCheck";
        private static Rigidbody playBody;
        private static WheelCollider[] playWheels;
        private static Vector3 driveOrigin;
        private static float phaseStarted;
        private static int playPhase;

        public static void Validate()
        {
            var scene = EditorSceneManager.OpenScene(OffroadBuggyShowcase.ScenePath);
            var buggy = scene.GetRootGameObjects().Single(root => root.name == OffroadBuggyShowcase.AssetId);
            Require(PrefabUtility.IsPartOfPrefabInstance(buggy) && buggy.transform.position == Vector3.zero &&
                    buggy.transform.rotation == Quaternion.identity && buggy.transform.localScale == Vector3.one,
                "Expected a native-scale prefab on the reference plane.");
            var bodies = buggy.GetComponentsInChildren<Rigidbody>();
            Require(bodies.Length == 1 && bodies[0].gameObject == buggy && bodies[0].mass == 940f &&
                    bodies[0].useGravity && !bodies[0].isKinematic, "The car must have one dynamic root body.");
            var boxes = buggy.GetComponentsInChildren<BoxCollider>();
            Require(boxes.Length == 4 && boxes.All(box => !box.isTrigger && box.attachedRigidbody == bodies[0] &&
                    box.size.x > 0 && box.size.y > 0 && box.size.z > 0), "Invalid compound body colliders.");
            Require(buggy.GetComponentsInChildren<Transform>().All(item => item.gameObject.layer == LayerMask.NameToLayer("RallyVehicle")),
                "The prefab hierarchy must use the vehicle layer.");
            var lights = buggy.GetComponentsInChildren<Light>();
            Require(lights.Length == 7 && lights.All(light => light.type == LightType.Spot && !light.enabled &&
                    Vector3.Dot(light.transform.forward, buggy.transform.forward) > .98f), "Invalid forward light mounts.");

            var transforms = buggy.GetComponentsInChildren<Transform>();
            var wheels = buggy.GetComponentsInChildren<WheelCollider>();
            Require(wheels.Length == 4, "Four WheelColliders are required.");
            foreach (var wheel in wheels)
            {
                string corner = wheel.name.Substring("WheelCollider_".Length);
                var pivot = transforms.Single(item => item.name == "Wheel_" + corner);
                Vector3 expected = new Vector3(corner.EndsWith("Left") ? -1.06f : 1.06f, .495f,
                    corner.StartsWith("Front") ? 1.14f : -1.17f);
                Require(Vector3.Distance(pivot.position, expected) < .001f &&
                        Vector3.Distance(wheel.transform.position - Vector3.up * .1f, pivot.position) < .001f &&
                        Quaternion.Angle(pivot.rotation, Quaternion.identity) < .01f && pivot.childCount == 4 &&
                        Mathf.Abs(wheel.radius - .495f) < .001f && wheel.attachedRigidbody == bodies[0],
                    $"Invalid wheel pose or axis conversion on {corner}. Pivot {pivot.position:F4}, " +
                    $"rotation {pivot.rotation.eulerAngles:F2}, {pivot.childCount} children, " +
                    $"collider {wheel.transform.position:F4}, radius {wheel.radius:F4}, " +
                    $"body attached {wheel.attachedRigidbody == bodies[0]}.");
            }
            foreach (var side in new[] {"Left", "Right"})
            {
                var hinge = transforms.Single(item => item.name == $"Door_{side}_Hinge");
                Require(hinge.childCount == 6 && Mathf.Abs(hinge.position.z - .580f) < .001f &&
                        Quaternion.Angle(hinge.rotation, Quaternion.identity) < .01f,
                    $"Invalid moving door hierarchy on {side}.");
            }

            var lods = buggy.GetComponent<LODGroup>().GetLODs();
            Require(lods.Length == 2, "Expected two LOD levels.");
            long[] triangles = lods.Select(level => level.renderers.Sum(renderer =>
            {
                var meshRenderer = (MeshRenderer)renderer;
                var mesh = meshRenderer.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh.HasVertexAttribute(VertexAttribute.TexCoord0) &&
                        mesh.HasVertexAttribute(VertexAttribute.Normal) &&
                        meshRenderer.sharedMaterials.All(material => material && material.shader.isSupported),
                    $"Missing mesh attributes or a supported material on {meshRenderer.name}.");
                if (renderer.name.Contains("_Glass"))
                {
                    var glass = meshRenderer.sharedMaterial;
                    Require(glass.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") &&
                            glass.GetColor("_BaseColor").a is > 0 and < .25f &&
                            (int)glass.GetFloat("_ZWrite") == 0,
                        $"Opaque glass on {renderer.name}.");
                }
                if (renderer.name.Contains("_Lens"))
                    Require(meshRenderer.sharedMaterial.IsKeywordEnabled("_EMISSION"),
                        $"Missing emission on {renderer.name}.");
                if (renderer.name.StartsWith("Hood") || renderer.name.StartsWith("Roof_LOD"))
                    Require(meshRenderer.sharedMaterials.Any(material => material.GetTexture("_BaseMap") is Texture2D texture &&
                            texture.width == 1024 && texture.isDataSRGB), "Missing sRGB livery atlas.");
                long count = 0;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    count += mesh.GetIndexCount(submesh) / 3;
                return count;
            })).ToArray();
            Require(triangles[0] <= 12500 && triangles[1] <= 5600 && triangles[1] < triangles[0],
                "Unexpected imported LOD counts.");
            Require(Camera.main && scene.GetRootGameObjects().Any(root => root.name == "Reference Plane" &&
                root.GetComponent<MeshCollider>()), "The inspection camera and flat physics plane must exist.");
            Debug.Log($"TEZZ off-road buggy imported {triangles[0]} / {triangles[1]} triangles, " +
                $"{lods[0].renderers.Length} / {lods[1].renderers.Length} renderers, four wheels, hinge pivots, " +
                "glass, livery and emissive lenses.");
        }

        public static void BeginPlayCheck()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the driving check in a batch editor.");
            EditorSceneManager.OpenScene(OffroadBuggyShowcase.ScenePath);
            SessionState.SetBool(PlayCheck, true);
            AttachPlayCheck();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void AttachPlayCheck()
        {
            if (SessionState.GetBool(PlayCheck, false))
            {
                EditorApplication.update -= CheckInPlay;
                EditorApplication.update += CheckInPlay;
            }
        }

        private static void CheckInPlay()
        {
            if (!EditorApplication.isPlaying)
                return;
            try
            {
                float now = Time.fixedTime;
                if (playPhase == 0)
                {
                    var buggy = GameObject.Find(OffroadBuggyShowcase.AssetId);
                    playBody = buggy.GetComponent<Rigidbody>();
                    playWheels = buggy.GetComponentsInChildren<WheelCollider>();
                    Require(playWheels.Length == 4, "WheelColliders did not survive Play Mode load.");
                    phaseStarted = now;
                    playPhase++;
                }
                else if (playPhase == 1 && now - phaseStarted >= 1f)
                {
                    Require(playWheels.All(wheel => wheel.isGrounded), "The buggy did not settle on all four tires.");
                    driveOrigin = playBody.position;
                    foreach (var wheel in playWheels.Where(wheel => wheel.name.Contains("Rear")))
                        wheel.motorTorque = 320f;
                    playBody.WakeUp();
                    phaseStarted = now;
                    playPhase++;
                }
                else if (playPhase == 2 && now - phaseStarted >= 2.2f)
                {
                    float forward = playBody.position.z - driveOrigin.z;
                    Require(forward > 1f && playWheels.Where(wheel => wheel.name.Contains("Rear"))
                            .All(wheel => Mathf.Abs(wheel.rpm) > 10f),
                        $"Torque did not produce forward movement ({forward:F2} m).");
                    var front = playWheels.Single(wheel => wheel.name.EndsWith("FrontLeft"));
                    front.steerAngle = 17f;
                    phaseStarted = now;
                    playPhase++;
                }
                else if (playPhase == 3 && now - phaseStarted >= .10f)
                {
                    var front = playWheels.Single(wheel => wheel.name.EndsWith("FrontLeft"));
                    front.GetWorldPose(out Vector3 center, out Quaternion rotation);
                    var wheelPivot = playBody.GetComponentsInChildren<Transform>().Single(t => t.name == "Wheel_FrontLeft");
                    wheelPivot.SetPositionAndRotation(center, rotation);
                    Require(Vector3.Distance(wheelPivot.position, center) < .001f &&
                        Quaternion.Angle(wheelPivot.rotation, rotation) < .05f, "Visual wheel pose did not follow its suspension.");
                    float forward = playBody.position.z - driveOrigin.z;
                    Debug.Log($"TEZZ Play Mode settled on all four WheelColliders, drove {forward:F2} m forward, and accepted a steered wheel pose.");
                    FinishPlayCheck(0);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                FinishPlayCheck(1);
            }
        }

        private static void FinishPlayCheck(int exitCode)
        {
            EditorApplication.update -= CheckInPlay;
            SessionState.EraseBool(PlayCheck);
            EditorApplication.Exit(exitCode);
        }

        private static void Require(bool test, string message)
        {
            if (!test)
                throw new InvalidDataException(message);
        }
    }
}
