using System;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirArticulationValidation
    {
        private const string Running = "TezzRally.Musafir.ValidateArticulation";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(MusafirArticulatedPlaygroundBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Subscribe() => EditorApplication.playModeStateChanged += OnMode;

        private static void OnMode(PlayModeStateChange mode)
        {
            if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            int exit = 0;
            var previous = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                exit = 1;
            }
            finally { Physics.simulationMode = previous; }
            EditorApplication.Exit(exit);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirMvpDriver>();
            var car = driver.Vehicle;
            Require(car is MusafirArticulatedManualController && driver.Stations.Length == 7, "Wrong truck or course.");
            driver.enabled = false;
            car.Body.interpolation = RigidbodyInterpolation.None;
            Require(car.GetComponentsInChildren<Rigidbody>().Length == 1, "The rig needs one physics body.");
            var visuals = car.GetComponent<MusafirSuspensionVisuals>();
            Require(visuals, "Missing suspension visuals.");
            var parts = car.GetComponentsInChildren<Transform>().ToLookup(part => part.name);
            foreach (var side in new[] { "Front_L", "Front_R", "Rear_L", "Rear_R" })
            {
                Require(!parts[$"Suspension_{side}"].Single().GetComponent<MeshRenderer>().enabled &&
                    parts[$"Shock and Spring {side}"].Single().GetComponent<MeshRenderer>().enabled &&
                    parts[$"Radius Arm {side}"].Single().GetComponent<MeshRenderer>().enabled,
                    $"The articulated suspension for {side} is incomplete or doubled.");
            }
            var baselineAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MusafirManualPlaygroundBuilder.PrefabPath);
            car.gameObject.SetActive(false);
            var baseline = Object.Instantiate(baselineAsset).GetComponent<MusafirVehicleController>();
            baseline.Body.interpolation = RigidbodyInterpolation.None;
            var rockPosition = new Vector3(48, 1.25f, 13);
            var rollAngle = new Vector3(0, 0, -68);
            var initialVelocity = new Vector3(0, -1, 1);
            var initialRoll = new Vector3(0, 0, -3.5f);
            var old = Measure(baseline, "original rock-edge roll", rockPosition, rollAngle, initialVelocity, initialRoll);
            baseline.gameObject.SetActive(false);
            car.gameObject.SetActive(true);
            var updated = Measure(car, "articulated rock-edge roll", rockPosition, rollAngle, initialVelocity, initialRoll);
            Require(updated.up < .65f && updated.angularStep < 4 && updated.overlap <= .035f && old.up - updated.up > 1.5f,
                "The articulated truck should remove the rock-edge launch and retain tire clearance.");
            CheckRoll("left roll on tarmac", new Vector3(0, .96f, 5.5f), 65, 2.3f);
            CheckRoll("right roll on tarmac", new Vector3(0, .96f, 5.5f), -65, -2.3f);
            Vector3 underbody = Vector3.ProjectOnPlane(-car.transform.up, Vector3.up).normalized;
            Capture(car, "-tezzUndersidePreview", underbody * 4.5f + Vector3.up * 1.05f + car.transform.forward * 1.45f, .15f);
            CheckRoll("left roll on sand", new Vector3(16, .96f, 5.5f), 65, 2.3f);
            CheckRoll("right roll on sand", new Vector3(16, .96f, 5.5f), -65, -2.3f);
            CheckRoll("side drop", new Vector3(0, 1.55f, 5.5f), 83, 2.5f, Vector3.down);
            CheckRoll("roof drop", new Vector3(0, 2.35f, 5.5f), 155, 1, Vector3.down);
            CheckRoll("hard side impact", new Vector3(0, 1.02f, 5.5f), 59, 4.5f, new Vector3(-2, -2, 4));
            CheckRoll("24 degree bank roll", new Vector3(96, 1.37f, 24), 65, 2.5f, new Vector3(-1, -1, 1.5f));
            CheckRoll("44 degree bank roll", new Vector3(96, 2.80f, 55), 77, 2.8f, new Vector3(-1, -1, 2));

            driver.ResetAt(5);
            Physics.SyncTransforms();
            for (int i = 0; i < 35; i++) Tick(car);
            var front = parts["Axle_Front_Housing"].Single();
            var rear = parts["Axle_Rear_Housing"].Single();
            var frontShock = parts["Shock and Spring Front_L"].Single();
            var rearArm = parts["Radius Arm Rear_L"].Single();
            var shaft = parts["Front Driveshaft"].Single();
            var tie = parts["Front Tie Rod"].Single();
            Quaternion rearArmRest = rearArm.localRotation;
            Quaternion shaftRest = shaft.localRotation;
            float axleAngle = 0, rearAngle = 0, shockChange = 0, armChange = 0, shaftChange = 0;
            bool captured = false;
            for (int i = 0; i < 750 && car.Body.position.z < 34; i++)
            {
                float steer = (80 - car.Body.position.x) * .5f - (car.Body.rotation * Vector3.forward).x * 2;
                float error = 3.5f - car.ForwardSpeed;
                car.SetDriverInput(Mathf.Clamp(steer, -.65f, .65f), Mathf.Clamp01(error * .60f), Mathf.Clamp01(-error * .26f));
                Tick(car);
                float frontLean = Vector3.Angle(car.transform.right, front.right);
                axleAngle = Mathf.Max(axleAngle, frontLean);
                rearAngle = Mathf.Max(rearAngle, Vector3.Angle(car.transform.right, rear.right));
                shockChange = Mathf.Max(shockChange, Mathf.Abs(1 - frontShock.localScale.z));
                armChange = Mathf.Max(armChange, Quaternion.Angle(rearArmRest, rearArm.localRotation));
                shaftChange = Mathf.Max(shaftChange, Quaternion.Angle(shaftRest, shaft.localRotation));
                if (!captured && frontLean > 5 && Mathf.Abs(1 - frontShock.localScale.z) > .06f)
                {
                    captured = true;
                    Capture(car, "-tezzArticulationPreview", new Vector3(-3.5f, .65f, 4.7f), .58f);
                }
            }
            Require(car.Body.position.z >= 33 && axleAngle > 6 && rearAngle > 6 && shockChange > .10f && armChange > 3 && shaftChange > 2,
                $"Cross-axle travel incomplete: z={car.Body.position.z:F1}, front/rear={axleAngle:F1}/{rearAngle:F1}, shock={shockChange:P0}, arm={armChange:F1}, shaft={shaftChange:F1}.");
            Debug.Log($"TEZZ articulation cross-axle: front {axleAngle:F1}°, rear {rearAngle:F1}°, shock length change {shockChange:P0}, arm {armChange:F1}°, shaft {shaftChange:F1}°.");

            driver.ResetAt(0);
            Physics.SyncTransforms();
            for (int i = 0; i < 35; i++) Tick(car);
            Vector3 centerTie = tie.localPosition;
            Quaternion centerTieRotation = tie.localRotation;
            car.SetDriverInput(1, 0, 0);
            for (int i = 0; i < 24; i++) Tick(car);
            Require(car.SteeringAngle >= 31 && (Vector3.Distance(tie.localPosition, centerTie) > .018f ||
                Quaternion.Angle(tie.localRotation, centerTieRotation) > 3), "The tie rod should follow full steering lock.");
            Capture(car, "-tezzSteeringPreview", new Vector3(-3.1f, .36f, 3.2f), .48f);
            Debug.Log("TEZZ Flash 72 articulated rollover, suspension and steering validation passed.");

            void CheckRoll(string label, Vector3 start, float angle, float spin, Vector3 speed = default)
            {
                var result = Measure(car, label, start, new Vector3(0, 0, angle), speed, new Vector3(0, 0, spin));
                Require(result.up <= 1.1f && result.angularStep < 5 && result.overlap <= .04f,
                    $"{label} had an excessive rebound, angular kick, or visual tire penetration.");
            }
        }

        private static (float up, float angularStep, float overlap) Measure(MusafirVehicleController car, string label,
            Vector3 position, Vector3 angles, Vector3 velocity, Vector3 roll)
        {
            int ground = LayerMask.GetMask("RallyEnvironment");
            var tires = car.GetComponentsInChildren<MeshFilter>()
                .Where(mesh => (mesh.name.Contains("_Tire_") || mesh.name.Contains("_Tread_")) && mesh.transform.parent.name.StartsWith("Wheel_"))
                .Select(mesh => (pose: mesh.transform, points: Positions(mesh.sharedMesh))).ToArray();
            Require(tires.Length == 8, "Expected a tire and tread mesh on each road wheel.");
            car.ResetPose(position, Quaternion.Euler(angles));
            Physics.SyncTransforms();
            car.Body.linearVelocity = velocity;
            car.Body.angularVelocity = roll;
            float peakUp = 0, angularStep = 0, overlap = 0;
            for (int i = 0; i < 90; i++)
            {
                var before = car.Body.angularVelocity;
                Tick(car);
                peakUp = Mathf.Max(peakUp, car.Body.linearVelocity.y);
                angularStep = Mathf.Max(angularStep, (car.Body.angularVelocity - before).magnitude);
                foreach (var (pose, points) in tires)
                {
                    var matrix = pose.localToWorldMatrix;
                    foreach (var point in points)
                    {
                        Vector3 world = matrix.MultiplyPoint3x4(point);
                        if (Physics.Raycast(world + Vector3.up * 5, Vector3.down, out var hit, 8, ground, QueryTriggerInteraction.Ignore))
                            overlap = Mathf.Max(overlap, hit.point.y - world.y);
                    }
                }
            }
            Debug.Log($"TEZZ articulation {label}: peak upward speed {peakUp:F2} m/s, largest angular change {angularStep:F2} rad/s, tire overlap {overlap * 100:F1} cm.");
            return (peakUp, angularStep, overlap);

            static Vector3[] Positions(Mesh mesh)
            {
                using var source = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var vertices = new NativeArray<Vector3>(source[0].vertexCount, Allocator.Temp);
                source[0].GetVertices(vertices);
                return vertices.ToArray().Where((_, index) => index % 8 == 0).ToArray();
            }
        }

        private static void Tick(MusafirVehicleController car)
        {
            car.Step(Dt);
            Physics.Simulate(Dt);
            car.SendMessage("LateUpdate");
            if (car.TryGetComponent(out MusafirSuspensionVisuals visuals))
                visuals.UpdatePose();
        }

        private static void Capture(MusafirVehicleController car, string argument, Vector3 offset, float height)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, argument);
            if (at < 0 || at + 1 >= args.Length) return;
            var camera = Camera.main;
            camera.orthographic = false;
            camera.fieldOfView = 41;
            camera.transform.position = car.Body.position + offset;
            camera.transform.LookAt(car.Body.position + new Vector3(0, height, .2f));
            ShowcaseCapture.Capture(camera, args[at + 1]);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
