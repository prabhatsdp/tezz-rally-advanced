using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirSuspensionLabValidation
    {
        private const string ScenePath = "Assets/TezzRally/Scenes/TestLevels/MusafirSuspensionLabPlayground.unity";
        private const string Running = "TezzRally.Musafir.ValidateSuspensionLab";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.playModeStateChanged += Run;

        private static void Run(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            var simulation = Physics.simulationMode;
            int exit = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exit = 1;
            }
            finally { Physics.simulationMode = simulation; }
            EditorApplication.Exit(exit);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirSuspensionLabDriver>();
            Require(driver && driver.Vehicle is MusafirSuspensionLabController && driver.Stations.Length == 10,
                "The copy should contain the new controller and all ten test stations.");
            driver.enabled = false;
            var car = (MusafirSuspensionLabController)driver.Vehicle;
            var visuals = car.GetComponent<MusafirSuspensionLabVisuals>();
            var bodies = car.GetComponentsInChildren<Rigidbody>();
            var joints = car.GetComponentsInChildren<ConfigurableJoint>();
            Require(visuals && bodies.Length == 3 && joints.Length == 6, "Missing the solid axles or running gear in the copy.");
            Require(car.GetComponentsInChildren<VehicleColorCustomizer>().Length == 1 &&
                car.GetComponentsInChildren<VehicleMirrors>().Length == 1 &&
                car.GetComponentsInChildren<MeshRenderer>().Count(r => r.name.Contains("_Rim")) == 5,
                "The copied artwork should retain its wheels, colors, and mirrors.");
            foreach (var body in bodies) body.interpolation = RigidbodyInterpolation.None;

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Start(0);
                Require(car.GroundedWheels == 4 && Mathf.Abs(car.RideHeightOffset + .05f) < .001f, "The lab should start at its lowered stance.");
                float lowHeight = car.Body.position.y - car.GetHub(0).y;
                Require(Mathf.Abs(car.CompressionTravel - .075f) < .001f, "The low setting should cap upward travel for tire clearance.");
                CheckStops(.075f, .235f);
                Capture("Lowered");

                SetFit(10, 20, 25);
                Require(Mathf.Abs(car.Body.position.y - car.GetHub(0).y - lowHeight) < .001f,
                    "The fit should apply on reset, without moving a driving vehicle as a field is edited.");
                Send(Key.R);
                Physics.SyncTransforms();
                Advance(80);
                Send();
                float highHeight = car.Body.position.y - car.GetHub(0).y;
                Require(car.GroundedWheels == 4 && Mathf.Abs(highHeight - lowHeight - .15f) < .02f,
                    $"Expected a 15 cm change in chassis-to-hub distance. Measured {highHeight - lowHeight:F3} m.");
                CheckStops(.20f, .25f);
                Capture("Raised");

                SetFit(-8, 24, 28);
                Start(0);
                Require(car.GroundedWheels == 4 && Mathf.Abs(car.CompressionTravel - .045f) < .001f,
                    "Maximum lowering should leave room for the tires under the arches.");
                CheckStops(.045f, .28f);
                SetFit(12, 24, 8);
                Start(0);
                Require(car.GroundedWheels == 4, "The raised stance with shorter down travel should settle on all four wheels.");
                CheckStops(.24f, .08f);

                SetFit(-5, 12.5f, 23.5f);
                Accelerate();
                float speed = car.ForwardSpeed;
                Send(Key.B, Key.UpArrow);
                Advance(30);
                Require(car.ForwardSpeed < speed - 1 && !car.IsReversing, "B should brake even when throttle is held.");
                Send(Key.B, Key.DownArrow);
                Advance(130);
                Require(car.ForwardSpeed > -.15f && !car.IsReversing, "Held B must stay brake-only even with Down Arrow.");
                Send(Key.DownArrow);
                Advance(120);
                Require(car.IsReversing && car.ForwardSpeed < -1, "Down Arrow alone should still select reverse.");

                Accelerate();
                speed = car.ForwardSpeed;
                Send(Key.DownArrow);
                Advance(8);
                Require(car.ForwardSpeed < speed && car.ForwardSpeed > 0 && !car.IsReversing, "Down Arrow should brake before reverse.");

                Accelerate();
                float front = Mathf.Abs(car.GetWheelRpm(0)) + Mathf.Abs(car.GetWheelRpm(1));
                float rear = Mathf.Abs(car.GetWheelRpm(2)) + Mathf.Abs(car.GetWheelRpm(3));
                Send(Key.Space);
                Advance(3);
                float frontLost = front - Mathf.Abs(car.GetWheelRpm(0)) - Mathf.Abs(car.GetWheelRpm(1));
                float rearLost = rear - Mathf.Abs(car.GetWheelRpm(2)) - Mathf.Abs(car.GetWheelRpm(3));
                Require(rearLost > frontLost + 15, "Space should work as a rear handbrake.");
                Send();

                Start(5);
                if (!car.LowRange) car.ToggleRange();
                car.SetLocks(true, true, true);
                float largestSplit = 0, highestCompression = 0;
                float lane = driver.Stations[5].spawn.position.x;
                for (int i = 0; i < 850 && car.Body.position.z < 29; i++)
                {
                    float steer = (lane - car.Body.position.x) * .6f - (car.Body.rotation * Vector3.forward).x * 2;
                    float speedError = 2.7f - car.ForwardSpeed;
                    car.SetDriverInput(Mathf.Clamp(steer, -.65f, .65f), Mathf.Clamp01(speedError * .8f),
                        Mathf.Clamp01(-speedError * .35f));
                    Advance(1);
                    largestSplit = Mathf.Max(largestSplit,
                        Mathf.Abs(car.GetWheelTravel(0) - car.GetWheelTravel(1)),
                        Mathf.Abs(car.GetWheelTravel(2) - car.GetWheelTravel(3)));
                    for (int wheel = 0; wheel < 4; wheel++)
                        highestCompression = Mathf.Max(highestCompression, -car.GetWheelTravel(wheel));
                }
                Require(car.Body.position.z >= 29 && largestSplit > .12f && highestCompression + .05f < .20f,
                    $"Lowered rig cross-axle check ended at {car.Body.position.z:F2} m with {largestSplit:F2} m travel split and {highestCompression:F3} m compression.");
                Debug.Log($"TEZZ Suspension Lab passed: chassis-to-hub change {(highHeight - lowHeight) * 100:F1} cm, " +
                    $"maximum cross-axle travel difference {largestSplit * 100:F1} cm, " +
                    $"maximum compression {highestCompression * 100:F1} cm, B brake, Down brake/reverse and Space rear handbrake.");
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            void CheckStops(float compression, float droop)
            {
                foreach (var joint in joints)
                {
                    Vector3 anchor = car.transform.InverseTransformPoint(joint.transform.TransformPoint(joint.anchor));
                    float centerOfTravel = joint.connectedAnchor.y - anchor.y;
                    float limit = joint.linearLimit.limit + (joint.xMotion == ConfigurableJointMotion.Locked ? .02f : 0);
                    Require(Mathf.Abs(centerOfTravel + limit - compression) < .013f &&
                        Mathf.Abs(limit - centerOfTravel - droop) < .013f,
                        "Joint center and limits should follow the configured compression and droop.");
                }
            }

            void Capture(string label)
            {
                var args = Environment.GetCommandLineArgs();
                int flag = Array.IndexOf(args, "-tezzSuspensionLabViews");
                if (flag < 0 || flag + 1 >= args.Length) return;
                var camera = Camera.main;
                var origin = driver.Stations[0].spawn.position;
                camera.transform.position = origin + new Vector3(-4.2f, 1.6f, 4.8f);
                camera.transform.LookAt(origin + new Vector3(0, .95f, 0));
                camera.focalLength = 36;
                ShowcaseCapture.Capture(camera, Path.Combine(args[flag + 1], $"Flash72SuspensionLab{label}.png"));
            }

            void SetFit(float height, float compression, float droop)
            {
                var settings = new SerializedObject(car);
                settings.FindProperty("rideHeightOffsetCm").floatValue = height;
                settings.FindProperty("compressionTravelCm").floatValue = compression;
                settings.FindProperty("droopTravelCm").floatValue = droop;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
            }

            void Accelerate()
            {
                Start(0);
                Send(Key.UpArrow);
                Advance(95);
                Require(car.ForwardSpeed > 4, "The lab truck should accelerate before the brake check.");
            }

            void Start(int station)
            {
                driver.ResetAt(station);
                Physics.SyncTransforms();
                Advance(80);
            }

            void Advance(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                    car.SendMessage("LateUpdate");
                    visuals.UpdatePose();
                    Require(float.IsFinite(car.Body.position.y) && car.Body.position.y > -3, "The lab truck fell through the course.");
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
