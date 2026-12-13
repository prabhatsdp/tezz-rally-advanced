using System;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.IO;
using System.Linq;

namespace TezzRally.Editor
{
    public static class MusafirRallyMvpValidation
    {
        private const string Running = "TezzRally.Musafir.ValidateMVP";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the MVP check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(MusafirRallyMvpBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void RestoreCallback() => EditorApplication.playModeStateChanged += OnState;

        private static void OnState(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false))
                return;
            SessionState.EraseBool(Running);
            RunChecks();
        }

        private static void RunChecks()
        {
            var previous = Physics.simulationMode;
            int exit = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var runner = UnityEngine.Object.FindAnyObjectByType<MusafirMvpDriver>();
                if (!runner)
                    throw new InvalidOperationException("Missing MVP scene controls.");
                var vehicle = runner.Vehicle;

                Require(vehicle.GetComponentsInChildren<Rigidbody>().Length == 1, "Expected one chassis Rigidbody.");
                Require(vehicle.GetComponentsInChildren<WheelCollider>().Length == 0, "WheelCollider found on swept-wheel rig.");
                var hulls = vehicle.GetComponentsInChildren<MeshCollider>();
                Require(hulls.Length == 4 && hulls.All(hull => hull.convex && hull.attachedRigidbody == vehicle.Body),
                    "Expected four convex tire hulls attached to the chassis Rigidbody.");
                Require(UnityEngine.Object.FindObjectsByType<MusafirSurface>().Length == 6,
                    "Expected three mesh lanes and three small rocks.");
                foreach (var surface in UnityEngine.Object.FindObjectsByType<MusafirSurface>())
                    Require(surface.TryGetComponent<MeshCollider>(out var mesh) && !mesh.convex && !mesh.attachedRigidbody,
                        $"Surface {surface.name} needs a static mesh collider.");

                runner.enabled = false;
                var chase = Camera.main.GetComponent<MusafirChaseCamera>();
                Require(chase != null, "The test camera needs its own chase controller.");
                chase.enabled = false;
                SettleAt(0, "Tarmac");
                var rally = vehicle.Preset;
                var keyboard = InputSystem.AddDevice<Keyboard>();
                try
                {
                    float initialPitch = chase.Elevation;
                    SendKeys(Key.W);
                    chase.StepCamera(.16f);
                    Require(chase.Elevation > initialPitch + 5 && chase.Elevation < 60,
                        "W did not move gradually upward around the vehicle.");
                    chase.StepCamera(1.1f);
                    Require(chase.Elevation > 80, "Holding W did not reach a high angle.");
                    Advance(.70f);
                    Require(Mathf.Abs(vehicle.ForwardSpeed) < .15f, "W drove the vehicle instead of just the camera.");
                    CaptureCamera("Overhead");
                    SendKeys(Key.S);
                    chase.StepCamera(.16f);
                    Require(chase.Elevation > initialPitch + 20 && chase.Elevation < 80,
                        "S did not move gradually downward around the vehicle.");
                    chase.StepCamera(1.1f);
                    Require(Mathf.Abs(chase.Elevation - initialPitch) < .1f && Mathf.Abs(chase.OrbitAngle) < .1f,
                        "Holding S did not return to the chase elevation.");
                    Require(Vector3.Dot(chase.transform.position - vehicle.Body.position, Vector3.forward) < -5.5f,
                        "The chase camera is not behind the vehicle.");
                    Advance(.70f);
                    Require(Mathf.Abs(vehicle.ForwardSpeed) < .15f, "S moved the vehicle instead of just the camera.");
                    SendKeys(Key.A);
                    chase.StepCamera(.4f);
                    Require(chase.OrbitAngle > 20 && chase.transform.position.x < vehicle.Body.position.x,
                        "A did not orbit left.");
                    SendKeys(Key.S);
                    chase.StepCamera(.2f);
                    Require(chase.OrbitAngle > 20, "S changed the camera's horizontal orbit.");
                    SendKeys(Key.D);
                    chase.StepCamera(.8f);
                    Require(chase.OrbitAngle < -20 && chase.transform.position.x > vehicle.Body.position.x,
                        "D did not orbit right.");
                    CaptureCamera("RightOrbit");
                    SendKeys(Key.UpArrow);
                    Advance(.60f);
                    Require(vehicle.ForwardSpeed > 1, $"Up Arrow did not drive the car ({vehicle.ForwardSpeed:F2} m/s).");
                    Quaternion straight = vehicle.Body.rotation;
                    SendKeys(Key.UpArrow, Key.RightArrow);
                    Advance(.70f);
                    Require(Vector3.Angle(straight * Vector3.forward, vehicle.Body.rotation * Vector3.forward) > 4,
                        "Right Arrow did not steer the car.");
                    SendKeys(Key.P);
                    Require(vehicle.Preset == runner.Presets[1], "P did not select the next preset.");
                    SendKeys(Key.P);
                    Require(vehicle.Preset == runner.Presets[1], "Holding P selected more than one preset.");
                    SendKeys();
                    vehicle.ApplyPreset(rally);
                    Debug.Log("TEZZ Musafir arrows drive and steer, W/S orbit vertically, A/D orbit horizontally, and P selects a preset.");

                    void SendKeys(params Key[] keys)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                        InputSystem.Update();
                        runner.SendMessage("Update");
                        chase.SendMessage("Update");
                    }
                }
                finally
                {
                    InputSystem.RemoveDevice(keyboard);
                }

                Require(runner.Presets.Count == 6 && runner.Presets.Distinct().Count() == 6 && runner.Presets[0] == rally,
                    "The test scene needs six distinct presets with Rally first.");
                CheckDriveMode(MusafirVehicleController.DriveMode.FrontWheelDrive, MusafirVehiclePreset.DriveAxles.Front, 2);
                CheckDriveMode(MusafirVehicleController.DriveMode.RearWheelDrive, MusafirVehiclePreset.DriveAxles.Rear, 2);
                CheckDriveMode(MusafirVehicleController.DriveMode.FourWheelDrive, MusafirVehiclePreset.DriveAxles.All, 4);
                CheckDriveMode(MusafirVehicleController.DriveMode.UsePreset, rally.driveAxles, 4);
                for (int i = 1; i < runner.Presets.Count; i++)
                {
                    runner.NextPreset();
                    var selected = runner.Presets[i];
                    Require(vehicle.Preset == selected && Mathf.Abs(vehicle.Body.mass - selected.mass) < .1f &&
                        Vector3.Distance(vehicle.Body.centerOfMass, selected.centerOfMass) < .001f,
                        $"Preset {selected.DisplayName} did not reach the Rigidbody.");
                    int driven = selected.driveAxles == MusafirVehiclePreset.DriveAxles.Rear ? 2 : 4;
                    Require(vehicle.DrivenWheelCount == driven, $"Wrong axle selection for {selected.DisplayName}.");
                    SettleAt(0, "Tarmac");
                    vehicle.SetDriverInput(0, 1, 0);
                    Advance(.65f);
                    Require(vehicle.ForwardSpeed > 1, $"{selected.DisplayName} did not drive the rig.");
                    Debug.Log($"TEZZ Musafir preset {selected.DisplayName}: {vehicle.Body.mass:F0} kg, {driven} driven wheels, {vehicle.ForwardSpeed:F2} m/s.");
                }
                runner.NextPreset();
                Require(vehicle.Preset == rally, "The preset selector did not wrap to Rally.");

                SettleAt(0, "Tarmac");
                vehicle.SetDriverInput(0, 1, 0);
                Advance(2.6f);
                float tarmacSpeed = vehicle.ForwardSpeed;
                Require(tarmacSpeed > 10 && vehicle.GroundedWheels >= 3, $"Tarmac straight reached {tarmacSpeed:F2} m/s.");
                vehicle.SetDriverInput(0, 0, 1);
                Advance(2.1f);
                float stopped = Mathf.Abs(vehicle.ForwardSpeed);
                Require(stopped < .65f, $"Tarmac braking ended at {stopped:F2} m/s.");

                SettleAt(1, "Sand");
                vehicle.SetDriverInput(0, 1, 0);
                Advance(2.6f);
                float sandSpeed = vehicle.ForwardSpeed;
                Require(sandSpeed > 4 && sandSpeed < tarmacSpeed - 1.2f,
                    $"Sand grip did not differ enough ({sandSpeed:F2} vs {tarmacSpeed:F2} m/s).");
                Quaternion before = vehicle.Body.rotation;
                vehicle.SetDriverInput(.35f, .36f, 0);
                Advance(.90f);
                float turn = Quaternion.Angle(before, vehicle.Body.rotation);
                Require(turn > 5 && vehicle.GroundedWheels >= 3, $"Sand turn gave {turn:F1}° and {vehicle.GroundedWheels} contacts.");

                SettleAt(2, "Rock");
                float floor = vehicle.Body.position.y;
                float crest = floor;
                int totalContacts = 0;
                int steps = 0;
                float leastUp = 1;
                var stone = GameObject.Find("Stone_Left").GetComponent<MeshCollider>();
                bool hitStone = false;
                for (; steps < 750 && vehicle.Body.position.z < 31; steps++)
                {
                    float corrective = -(vehicle.Body.position.x - 14) * .53f -
                        (vehicle.Body.rotation * Vector3.forward).x * 2.4f;
                    float error = 3.0f - vehicle.ForwardSpeed;
                    vehicle.SetDriverInput(Mathf.Clamp(corrective, -.6f, .6f), Mathf.Clamp01(error * .56f),
                        Mathf.Clamp01(-error * .24f));
                    Tick();
                    if (!hitStone && vehicle.IsTouching(stone))
                    {
                        hitStone = true;
                        CaptureStone(vehicle);
                    }
                    crest = Mathf.Max(crest, vehicle.Body.position.y);
                    totalContacts += vehicle.GroundedWheels;
                    leastUp = Mathf.Min(leastUp, (vehicle.Body.rotation * Vector3.up).y);
                }
                float distance = vehicle.Body.position.z;
                Require(hitStone && distance >= 31 && crest - floor >= 1.35f && leastUp > .65f &&
                    totalContacts >= steps * 2.8f,
                    $"Rock run ended at z={distance:F2}, rise={crest-floor:F2}, stone={hitStone}, up={leastUp:F2}, avg contacts={(float)totalContacts/steps:F2}, pose={vehicle.Body.position}.");
                Debug.Log($"TEZZ Musafir MVP passed. Tarmac {tarmacSpeed:F2} m/s, braking {stopped:F2} m/s, " +
                    $"sand {sandSpeed:F2} m/s and {turn:F1}° turn, rock z={distance:F2} m with {crest-floor:F2} m climb.");
                CheckTirePenetration(runner.Stations, vehicle);
                CheckWheelSpinAndTuning(vehicle);
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tezzPlaygroundTires") >= 0)
                {
                    vehicle.gameObject.SetActive(false);
                    var copy = AssetDatabase.LoadAssetAtPath<GameObject>(MusafirPlaygroundBuilder.PrefabPath);
                    Require(copy, "The playground Flash 72 prefab is missing.");
                    var truck = UnityEngine.Object.Instantiate(copy).GetComponent<MusafirVehicleController>();
                    CheckTirePenetration(runner.Stations, truck);
                    Debug.Log("TEZZ Playground Flash 72 landing and rollover checks passed on all three MVP terrains.");
                }

                void CheckDriveMode(MusafirVehicleController.DriveMode mode, MusafirVehiclePreset.DriveAxles axles, int wheels)
                {
                    var inspector = new SerializedObject(vehicle);
                    inspector.FindProperty("driveMode").enumValueIndex = (int)mode;
                    inspector.ApplyModifiedPropertiesWithoutUndo();
                    Tick();
                    Require(vehicle.EffectiveDriveAxles == axles && vehicle.DrivenWheelCount == wheels,
                        $"Inspector drive layout {mode} did not select the expected wheels.");
                }

                void SettleAt(int index, string label)
                {
                    runner.ResetAt(index);
                    Physics.SyncTransforms();
                    Advance(.70f);
                    Require(vehicle.GroundedWheels == 4 && vehicle.CurrentSurface &&
                        vehicle.CurrentSurface.surfaceName == label,
                        $"Expected four contacts on {label}, got {vehicle.GroundedWheels} on {vehicle.CurrentSurface?.surfaceName}.");
                }

                void Advance(float seconds)
                {
                    int count = Mathf.RoundToInt(seconds / Dt);
                    for (int i = 0; i < count; i++)
                        Tick();
                }

                void Tick()
                {
                    vehicle.Step(Dt);
                    Physics.Simulate(Dt);
                    Require(float.IsFinite(vehicle.Body.position.y) && vehicle.Body.position.y > -2,
                        $"Vehicle left the test surface at {vehicle.Body.position}.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exit = 1;
            }
            finally
            {
                Physics.simulationMode = previous;
            }
            EditorApplication.Exit(exit);
        }

        private static void CheckWheelSpinAndTuning(MusafirVehicleController car)
        {
            var preset = car.Preset;
            var baseline = preset.ReadTuning();
            var tuning = baseline;
            var inspector = new SerializedObject(car);
            var settings = inspector.FindProperty("customTuning");
            var useCustom = inspector.FindProperty("useCustomTuning");
            var driveMode = inspector.FindProperty("driveMode");
            var firstWheel = inspector.FindProperty("wheels").GetArrayElementAtIndex(0);
            var visual = (Transform)firstWheel.FindPropertyRelative("visual").objectReferenceValue;
            var mount = (Transform)firstWheel.FindPropertyRelative("mount").objectReferenceValue;
            car.Body.useGravity = false;

            foreach (var mode in new[] { MusafirVehicleController.DriveMode.FourWheelDrive,
                         MusafirVehicleController.DriveMode.FrontWheelDrive, MusafirVehicleController.DriveMode.RearWheelDrive })
            {
                driveMode.enumValueIndex = (int)mode;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                ResetAirborne();
                car.SetDriverInput(0, 1, 0);
                Advance(8);
                Require(car.GroundedWheels == 0 && car.Body.linearVelocity.sqrMagnitude < .0001f,
                    $"{mode} applied thrust to an airborne chassis.");
                for (int i = 0; i < 4; i++)
                {
                    bool driven = mode == MusafirVehicleController.DriveMode.FourWheelDrive ||
                        (mode == MusafirVehicleController.DriveMode.FrontWheelDrive ? i < 2 : i >= 2);
                    Require(driven ? car.GetWheelRpm(i) > 100 : Mathf.Abs(car.GetWheelRpm(i)) < .1f,
                        $"Unexpected airborne RPM in {mode} at wheel {i}: {car.GetWheelRpm(i):F1}.");
                }
            }

            driveMode.enumValueIndex = (int)MusafirVehicleController.DriveMode.FourWheelDrive;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            ResetAirborne();
            Quaternion parked = visual.localRotation;
            car.SetDriverInput(0, 1, 0);
            Advance(5);
            float drivenRpm = car.GetWheelRpm(0);
            Require(Quaternion.Angle(visual.localRotation, parked) > 5, "The airborne wheel mesh did not spin.");
            car.SetDriverInput(0, 0, 0, true);
            Advance(5);
            Require(car.GetWheelRpm(0) > 0 && car.GetWheelRpm(0) < drivenRpm && Mathf.Abs(car.GetWheelRpm(2)) < .1f,
                "Coasting and the rear handbrake did not affect the wheels independently.");
            car.SetDriverInput(0, 0, 1);
            Advance(12);
            Require(Mathf.Abs(car.GetWheelRpm(0)) < .1f, "The service brake did not stop the front wheel in the air.");
            car.SetDriverInput(0, -1, 0);
            Advance(6);
            Require(car.GetWheelRpm(0) < -50, "Reverse did not spin the driven wheel backward.");

            car.ResetPose(new Vector3(-19, .04f, 5.5f), Quaternion.identity);
            Physics.SyncTransforms();
            car.SetDriverInput(0, 1, 0);
            Advance(8);
            Require(car.GroundedWheels == 2 && car.GetWheelRpm(0) > 100 && car.GetWheelRpm(2) > 100 &&
                Mathf.Abs(car.GetWheelRpm(0)) > Mathf.Abs(car.GetWheelRpm(1)),
                $"Lane edge at {car.Body.position} had {car.GroundedWheels} contacts, " +
                $"front RPM {car.GetWheelRpm(0):F1}/{car.GetWheelRpm(1):F1}, rear {car.GetWheelRpm(2):F1}/{car.GetWheelRpm(3):F1}.");
            Debug.Log($"TEZZ Musafir lane edge with two contacts: hanging tires at " +
                $"{car.GetWheelRpm(0):F0} and {car.GetWheelRpm(2):F0} RPM.");

            tuning.mass = 1365;
            tuning.centerOfMass = new Vector3(0, .49f, .07f);
            tuning.droopTravel = .28f;
            tuning.airborneExtensionSpeed = 3;
            tuning.driveForce = 0;
            settings.boxedValue = tuning;
            useCustom.boolValue = true;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            ResetAirborne();
            car.SetDriverInput(0, 1, 0);
            Advance(12);
            Require(car.UsesCustomTuning && Mathf.Approximately(car.Body.mass, tuning.mass) &&
                car.Body.centerOfMass == tuning.centerOfMass &&
                Mathf.Abs((mount.position.y - visual.position.y) - tuning.droopTravel) < .005f &&
                Mathf.Abs(car.GetWheelRpm(0)) < .1f, "Local mass, suspension, or motor tuning did not take effect.");

            settings.FindPropertyRelative("driveForce").floatValue = preset.driveForce * .5f;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            Advance(5);
            Require(car.GetWheelRpm(0) > 0 && car.GetWheelRpm(0) < drivenRpm * .65f,
                "Changing the local motor force did not change the driven wheel's acceleration.");
            settings.FindPropertyRelative("brakeForce").floatValue = 0;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            car.SetDriverInput(0, 0, 1);
            Advance(5);
            Require(car.GetWheelRpm(0) > 50, "Disabling the local brakes did not let the wheel coast.");
            settings.FindPropertyRelative("brakeForce").floatValue = baseline.brakeForce;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            Advance(5);
            Require(Mathf.Abs(car.GetWheelRpm(0)) < .1f, "Changing local brake force did not stop the wheel.");
            useCustom.boolValue = false;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            Advance(1);
            Require(car.Body.mass == preset.mass && car.Body.centerOfMass == preset.centerOfMass &&
                preset.mass == baseline.mass && preset.driveForce == baseline.driveForce && preset.brakeForce == baseline.brakeForce,
                "Disabling the local tune did not restore the preset.");
            Debug.Log("TEZZ Musafir airborne spin, drive layouts, coast, reverse, brakes and live local tuning passed.");

            void ResetAirborne()
            {
                car.ResetPose(new Vector3(-14, 3, 5.5f), Quaternion.identity);
                Physics.SyncTransforms();
                car.SendMessage("LateUpdate");
            }

            void Advance(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                }
                car.SendMessage("LateUpdate");
            }
        }

        private static void CheckTirePenetration(MusafirMvpDriver.Station[] stations, MusafirVehicleController car)
        {
            const float limit = .04f;
            car.Body.interpolation = RigidbodyInterpolation.None;
            int ground = LayerMask.GetMask("RallyEnvironment");
            var meshes = car.GetComponentsInChildren<MeshFilter>()
                .Where(filter => filter.name.Contains("_Tire_") || filter.name.Contains("_Tread_"))
                .Where(filter => filter.transform.parent.name.StartsWith("Wheel_Front_") ||
                    filter.transform.parent.name.StartsWith("Wheel_Rear_"))
                .Select(filter => (filter.transform, points: SampleVertices(filter))).ToArray();
            Require(meshes.Length == 8, "Expected a tire and tread mesh at every wheel.");

            foreach (var station in stations)
            {
                var start = new Vector3(station.spawn.position.x, 0, 5.5f);
                Measure(station.label, "upright landing", start + Vector3.up * .80f, Vector3.zero, Vector3.zero, 0);
                Measure(station.label, "tilted landing", start + Vector3.up * .82f,
                    new Vector3(-7, 0, 28), new Vector3(0, -1, 3), .55f);
                Measure(station.label, "left roll", start + Vector3.up * .96f, new Vector3(0, 0, 65), Vector3.zero, 2.3f);
                Measure(station.label, "right roll", start + Vector3.up * .96f, new Vector3(0, 0, -65), Vector3.zero, -2.3f);
            }
            Measure("Rock climb", "obstacle landing", new Vector3(14, 1.12f, 12.6f),
                new Vector3(-9, 0, 18), new Vector3(0, -1, 2), .38f);

            void Measure(string surface, string scenario, Vector3 start, Vector3 rotation, Vector3 velocity, float roll)
            {
                car.ResetPose(start, Quaternion.Euler(rotation));
                Physics.SyncTransforms();
                car.Body.linearVelocity = velocity;
                car.Body.angularVelocity = new Vector3(0, 0, roll);
                float worst = 0;
                for (int i = 0; i < 100; i++)
                {
                    if (scenario == "tilted landing" && car.Body.position.z > 7.5f)
                        car.Body.linearVelocity = Vector3.ProjectOnPlane(car.Body.linearVelocity, Vector3.forward);
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                    car.SendMessage("LateUpdate");
                    foreach (var (transform, points) in meshes)
                    {
                        Matrix4x4 matrix = transform.localToWorldMatrix;
                        foreach (Vector3 vertex in points)
                        {
                            Vector3 pt = matrix.MultiplyPoint3x4(vertex);
                            if (Physics.Raycast(pt + Vector3.up * 4, Vector3.down, out var hit, 8, ground,
                                QueryTriggerInteraction.Ignore))
                                worst = Mathf.Max(worst, hit.point.y - pt.y);
                        }
                    }
                }
                Require(worst <= limit, $"{surface} {scenario} clipped by {worst * 100:F1} cm.");
                Debug.Log($"TEZZ Musafir {surface} {scenario}: peak tire overlap {worst * 100:F1} cm.");
            }

            static Vector3[] SampleVertices(MeshFilter filter)
            {
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(vertices);
                return vertices.ToArray().Where((_, i) => i % 4 == 0).ToArray();
            }
        }

        private static void CaptureStone(MusafirVehicleController vehicle)
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tezzMusafirRockPreview");
            if (option < 0 || option + 1 >= args.Length)
                return;

            // The batch simulation advances physics within one editor update.
            vehicle.SendMessage("LateUpdate");
            var camera = Camera.main;
            if (!camera)
                throw new InvalidDataException("The rock capture needs the MVP camera.");
            var target = vehicle.Body.position;
            camera.orthographic = false;
            camera.fieldOfView = 46;
            camera.transform.position = target + new Vector3(-4.6f, 1.9f, 4.8f);
            camera.transform.LookAt(target + new Vector3(0, .72f, .35f));
            ShowcaseCapture.Capture(camera, args[option + 1]);
        }

        private static void CaptureCamera(string view)
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tezzMusafirCameraPreviewDirectory");
            if (option >= 0 && option + 1 < args.Length)
                ShowcaseCapture.Capture(Camera.main, Path.Combine(args[option + 1], view + ".png"));
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
