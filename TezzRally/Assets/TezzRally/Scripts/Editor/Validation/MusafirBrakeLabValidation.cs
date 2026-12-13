using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirBrakeLabValidation
    {
        private const string ScenePath = "Assets/TezzRally/Scenes/TestLevels/MusafirBrakeLabPlayground.unity";
        private const string Running = "TezzRally.Musafir.ValidateBrakeLab";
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
            var driver = Object.FindAnyObjectByType<MusafirBrakeLabDriver>();
            Require(driver && driver.Vehicle is MusafirBrakeLabController && driver.Stations.Length == 10,
                "The copied scene should contain the new controller and all ten stations.");
            driver.enabled = false;
            var car = (MusafirBrakeLabController)driver.Vehicle;
            var visuals = car.GetComponent<MusafirBrakeLabVisuals>();
            foreach (var body in car.GetComponentsInChildren<Rigidbody>()) body.interpolation = RigidbodyInterpolation.None;

            var settings = new SerializedObject(car);
            var tuning = settings.FindProperty("customTuning");
            var service = tuning.FindPropertyRelative("brakeForce");
            var handbrake = tuning.FindPropertyRelative("handbrakeForce");
            var forwardGrip = settings.FindProperty("forwardReverseGripMultiplier");
            float savedService = service.floatValue;
            float savedHandbrake = handbrake.floatValue;
            var bindings = settings.FindProperty("wheels");
            var wheels = Enumerable.Range(0, car.WheelCount).Select(i => (
                visual: (Transform)bindings.GetArrayElementAtIndex(i).FindPropertyRelative("visual").objectReferenceValue,
                axle: (Rigidbody)bindings.GetArrayElementAtIndex(i).FindPropertyRelative("axle").objectReferenceValue)).ToArray();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                CheckLock(0, Key.Space, 2, 2);
                CheckLock(1, Key.Space, 2, 2);
                CheckStockBrake();
                SetBrakes(50000, savedHandbrake);
                CheckLock(0, Key.B, 0, 4);
                CheckLock(1, Key.B, 0, 4);
                CheckLock(0, Key.B, 0, 4, lockedDiffs: true);

                SetBrakes(300, 400);
                Launch(0);
                Send(Key.B);
                for (int i = 0; i < 12; i++) Tick();
                Require(Enumerable.Range(0, 4).All(i => car.GetWheelRpm(i) > 25 && !car.IsWheelBrakeLocked(i)),
                    "Weak service braking should still allow the tires to roll.");
                Launch(0);
                Send(Key.Space);
                for (int i = 0; i < 12; i++) Tick();
                Require(car.GetWheelRpm(2) > 25 && car.GetWheelRpm(3) > 25,
                    "Weak handbrake force should allow the road to keep the rear tires turning.");

                SetBrakes(savedService, savedHandbrake);
                float powerSlip = Launch(1);
                Require(powerSlip > .25f, $"Expected powered wheelspin on sand. Observed {powerSlip:P0}.");
                Send(Key.UpArrow, Key.RightArrow);
                for (int i = 0; i < 13; i++) Tick();
                Send(Key.Space, Key.RightArrow);
                float lockedSideSlip = 0;
                for (int i = 0; i < 20; i++)
                {
                    Tick();
                    for (int rear = 2; rear < 4; rear++)
                    {
                        if (car.IsWheelGrounded(rear) && car.IsWheelBrakeLocked(rear))
                            lockedSideSlip = Mathf.Max(lockedSideSlip, Mathf.Abs(car.GetWheelSideSlip(rear)));
                    }
                }
                Require(lockedSideSlip > .12f, $"Expected the locked rear wheels to slide sideways. Peak sideways slip {lockedSideSlip:P0}.");
                Send(Key.UpArrow, Key.RightArrow);
                float maxSideSlip = 0;
                int poweredSlideTicks = 0;
                for (int i = 0; i < 36; i++)
                {
                    Tick();
                    for (int rear = 2; rear < 4; rear++)
                    {
                        if (!car.IsWheelGrounded(rear)) continue;
                        float sideSlip = Mathf.Abs(car.GetWheelSideSlip(rear));
                        maxSideSlip = Mathf.Max(maxSideSlip, sideSlip);
                        if (sideSlip > .12f && Mathf.Abs(car.GetWheelRpm(rear)) > 20)
                            poweredSlideTicks++;
                    }
                }
                Require(poweredSlideTicks >= 5, $"Expected the rear wheels to spin and slide during the sand turn. Peak sideways slip {maxSideSlip:P0}.");
                Debug.Log($"TEZZ Brake Lab passed. Sand power slip {powerSlip:P0}, sideways slip {lockedSideSlip:P0} while locked " +
                    $"and {maxSideSlip:P0} after release, " +
                    $"spinning rear tires sliding in {poweredSlideTicks} wheel-ticks.");

                SetForwardGrip(1.25f);
                float highGripPowerSlip = Launch(1);
                Require(highGripPowerSlip < powerSlip, "Higher longitudinal grip should reduce wheelspin on sand.");
                Debug.Log($"TEZZ Sand power slip at 1× / 1.25×: {powerSlip:P0} / {highGripPowerSlip:P0}.");
                SetBrakes(50000, savedHandbrake);
                CheckStraightLineGrip(reverse: false);
                CheckStraightLineGrip(reverse: true);
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            void CheckStockBrake()
            {
                Launch(0);
                float entry = car.ForwardSpeed;
                Send(Key.B, Key.UpArrow);
                int mostLocked = 0;
                for (int i = 0; i < 24; i++)
                {
                    Tick();
                    mostLocked = Mathf.Max(mostLocked, Enumerable.Range(0, 4).Count(car.IsWheelBrakeLocked));
                }
                Require(car.ForwardSpeed < entry - 1.5f && !car.IsReversing && mostLocked > 0,
                    "The saved service brake should override throttle and slow the truck with enough force to lock at least one wheel.");
                Debug.Log($"TEZZ B with saved force {savedService:F0} N: {entry * 3.6f:F1} to {car.ForwardSpeed * 3.6f:F1} km/h, up to {mostLocked} wheels locked.");
            }

            void CheckLock(int station, Key key, int firstWheel, int count, bool lockedDiffs = false)
            {
                Launch(station, lockedDiffs);
                var samples = new float[4];
                var visualSpins = new float[4];
                int checkedFrames = 0;
                Send(key);
                for (int i = 0; i < 30 && car.ForwardSpeed > 2; i++)
                {
                    var before = wheels.Select(w => Quaternion.Inverse(w.axle.rotation) * w.visual.rotation).ToArray();
                    Tick();
                    if (i < 4 || car.ForwardSpeed <= 2 ||
                        Enumerable.Range(firstWheel, count).Any(w => !car.IsWheelGrounded(w)))
                        continue;
                    checkedFrames++;
                    for (int wheel = firstWheel; wheel < firstWheel + count; wheel++)
                    {
                        samples[wheel] = Mathf.Max(samples[wheel], Mathf.Abs(car.GetWheelRpm(wheel)));
                        var relative = Quaternion.Inverse(wheels[wheel].axle.rotation) * wheels[wheel].visual.rotation;
                        visualSpins[wheel] = Mathf.Max(visualSpins[wheel], Quaternion.Angle(before[wheel], relative));
                        Require(car.IsWheelBrakeLocked(wheel) && car.GetWheelSlip(wheel) < -.94f,
                            $"{key} should lock wheel {wheel} while its contact patch slides. RPM {car.GetWheelRpm(wheel):F2}, slip {car.GetWheelSlip(wheel):P0}.");
                    }
                    if (key == Key.Space)
                        Require(car.GetWheelRpm(0) > 15 && car.GetWheelRpm(1) > 15,
                            "With open differentials, Space should leave the front wheels rolling.");
                }
                Require(checkedFrames >= 4 && samples.Max() < .05f && visualSpins.Max() < .05f,
                    $"{key} on {driver.Stations[station].label} had {checkedFrames} moving lock samples, " +
                    $"peak RPM {samples.Max():F3} and peak visual spin {visualSpins.Max():F3}° per tick.");
                Debug.Log($"TEZZ {key} on {driver.Stations[station].label}: {checkedFrames} moving lock samples, " +
                    $"{samples.Max():F3} RPM and {visualSpins.Max():F3}° visual spin per tick, diffs {(lockedDiffs ? "locked" : "open")}.");
                Send();
                for (int i = 0; i < 12; i++) Tick();
                Require(Enumerable.Range(firstWheel, count).All(w => !car.IsWheelBrakeLocked(w)), "Release should clear the brake-lock state.");
            }

            void CheckStraightLineGrip(bool reverse)
            {
                float low = BrakeOnSand(.75f);
                float stock = BrakeOnSand(1f);
                float high = BrakeOnSand(1.25f);
                string direction = reverse ? "reverse" : "forward";
                Require(low < stock && stock < high,
                    $"Higher longitudinal grip should increase straight-line braking in {direction}.");
                Debug.Log($"TEZZ Straight-line grip in {direction} on sand. Speed lost at 0.75× / 1× / 1.25×: " +
                    $"{low * 3.6f:F1} / {stock * 3.6f:F1} / {high * 3.6f:F1} km/h.");

                float BrakeOnSand(float multiplier)
                {
                    SetForwardGrip(1);
                    Launch(1, reverse: reverse);
                    float entry = Mathf.Abs(car.ForwardSpeed);
                    SetForwardGrip(multiplier);
                    Send(Key.B);
                    for (int i = 0; i < 12; i++) Tick();
                    Require(Enumerable.Range(0, 4).All(car.IsWheelBrakeLocked),
                        "The grip comparison should measure sliding with four locked wheels.");
                    return entry - Mathf.Abs(car.ForwardSpeed);
                }
            }

            float Launch(int station, bool lockedDiffs = false, bool reverse = false)
            {
                car.SetLocks(lockedDiffs, lockedDiffs, lockedDiffs);
                driver.ResetAt(station);
                Physics.SyncTransforms();
                Send();
                for (int i = 0; i < 80; i++) Tick();
                Send(reverse ? Key.DownArrow : Key.UpArrow);
                float slip = 0;
                for (int i = 0; i < 108; i++)
                {
                    Tick();
                    if (car.ForwardSpeed > 2 && car.IsWheelGrounded(2))
                        slip = Mathf.Max(slip, car.GetWheelSlip(2));
                }
                Require(reverse ? car.ForwardSpeed < -2.5f : car.ForwardSpeed > 5,
                    "Expected enough speed to check brake lock while moving.");
                return slip;
            }

            void SetBrakes(float foot, float rear)
            {
                settings.Update();
                service.floatValue = foot;
                handbrake.floatValue = rear;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            void SetForwardGrip(float multiplier)
            {
                settings.Update();
                forwardGrip.floatValue = multiplier;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
            }

            void Tick()
            {
                car.Step(Dt);
                Physics.Simulate(Dt);
                car.SendMessage("LateUpdate");
                visuals.UpdatePose();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
