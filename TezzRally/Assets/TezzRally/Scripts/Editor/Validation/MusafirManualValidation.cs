using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirManualValidation
    {
        private const string Running = "TezzRally.Musafir.ValidateManual";
        private const float Dt = .02f;

        private struct JoystickState : IInputStateTypeInfo
        {
            public int buttons;
            public Vector2 stick;
            public FourCC format => new('J', 'O', 'Y');
        }

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the manual controls check in Unity batch mode without -quit.");
            bool articulated = Array.IndexOf(Environment.GetCommandLineArgs(), "-tezzArticulatedManual") >= 0;
            EditorSceneManager.OpenScene(articulated ? MusafirArticulatedPlaygroundBuilder.ScenePath : MusafirManualPlaygroundBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Subscribe() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            var previous = Physics.simulationMode;
            int status = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                status = 1;
            }
            finally { Physics.simulationMode = previous; }
            EditorApplication.Exit(status);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirMvpDriver>();
            Require(driver && driver.Stations.Length == 7, "Expected the manual version of the playground.");
            var car = driver.Vehicle as MusafirManualVehicleController;
            Require(car && car.WheelCount == 4 && car.ForwardGearCount == 6 && car.Preset,
                "Manual prefab lost part of the wheel rig, the preset, or the six gears.");
            driver.enabled = false;
            car.Body.interpolation = RigidbodyInterpolation.None;
            var inputSettings = InputSystem.settings;
            var oldRouting = inputSettings.editorInputBehaviorInPlayMode;
            var oldBackground = inputSettings.backgroundBehavior;
            inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var wheel = InputSystem.AddDevice<Joystick>();
            try
            {
                var inspector = new SerializedObject(car);
                Require(inspector.FindProperty("detailedTreadSweep").boolValue, "The playground tread sweep was lost.");
                driver.ResetAt(0);
                Physics.SyncTransforms();
                Advance(35);
                Require(car.GroundedWheels == 4, "All four wheels should settle on the tarmac.");

                Send(Key.UpArrow, Key.E);
                Advance(4);
                Require(car.IsShifting && car.SelectedForwardGear == 1 && car.RequestedForwardGear == 2 &&
                    Mathf.Abs(car.ForwardSpeed) < .1f,
                    $"Upshift state {car.IsShifting}, gear {car.SelectedForwardGear}/{car.RequestedForwardGear}, speed {car.ForwardSpeed:F2} m/s.");
                Advance(35);
                Require(!car.IsShifting && car.SelectedForwardGear == 2 && car.ForwardSpeed > 1,
                    "Second gear did not engage or deliver power once the shift finished.");
                for (int gear = 3; gear <= 6; gear++)
                {
                    Send();
                    Send(Key.E);
                    Advance(12);
                    Require(car.SelectedForwardGear == gear, $"E did not select gear {gear}.");
                }
                Send();
                Send(Key.E);
                Advance(12);
                Require(car.SelectedForwardGear == 6 && !car.IsShifting, "Sixth gear should be the upper limit.");
                Send();
                Send(Key.Q);
                Advance(12);
                Require(car.SelectedForwardGear == 5, "Q did not downshift from sixth to fifth.");
                var gears = inspector.FindProperty("forwardGears");
                gears.arraySize = 5;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                Require(car.ForwardGearCount == 5, "Removing one gear did not make a five-speed gearbox.");

                driver.ResetAt(0);
                Physics.SyncTransforms();
                Send(Key.UpArrow);
                Advance(180);
                float firstGearSpeed = car.ForwardSpeed;
                Require(firstGearSpeed > 5 && firstGearSpeed < 10 && car.EngineRpm > 4000,
                    $"First gear did not approach its configured top speed: {firstGearSpeed:F2} m/s, {car.EngineRpm:F0} RPM.");
                Send(Key.DownArrow);
                Advance(6);
                Require(!car.IsReversing && car.ForwardSpeed < firstGearSpeed && car.ForwardSpeed > 0,
                    "Down Arrow must brake before going into reverse.");
                for (int i = 0; i < 105; i++)
                {
                    Send(Key.DownArrow);
                    Advance(1);
                }
                Require(car.IsReversing && car.ForwardSpeed < -1, "Holding Down Arrow did not back up after braking.");

                float coasting = CoastAfter(.0f);
                float engineBraking = CoastAfter(1800f);
                Require(coasting - engineBraking > .4f, "Increasing engine braking did not slow the truck on throttle release.");

                driver.ResetAt(0);
                Physics.SyncTransforms();
                Send();
                Advance(30);
                InputSystem.QueueStateEvent(wheel, new JoystickState { buttons = 0, stick = new Vector2(.5f, 0) });
                Send();
                Advance(16);
                float normalized = car.ReadSteeringWheel();
                Require(normalized > .30f && normalized < .60f && Mathf.Abs(car.SteeringAngle - 32 * normalized) < .5f,
                    $"Half steering axis gave {normalized:F2} input and {car.SteeringAngle:F1} degrees. " +
                    $"Raw X {wheel.stick.x.ReadUnprocessedValue():F2}.");
                float halfAngle = car.SteeringAngle;
                Send(Key.LeftArrow);
                Advance(35);
                Require(Mathf.Abs(car.SteeringAngle + 32) < .2f, "Arrow keys did not take priority over the steering wheel.");

                InputSystem.QueueStateEvent(wheel, new JoystickState());
                driver.ResetAt(0);
                Physics.SyncTransforms();
                Send(Key.RightArrow);
                car.Body.linearVelocity = Vector3.forward * 22;
                for (int i = 0; i < 30; i++) car.Step(Dt);
                float limited = car.SteeringAngle;
                Require(Mathf.Abs(limited - 13.12f) < .2f, $"The default high-speed steering limit was {limited:F2} degrees.");
                inspector.FindProperty("highSpeedSteeringFraction").floatValue = .50f;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                for (int i = 0; i < 12; i++) car.Step(Dt);
                Require(Mathf.Abs(car.SteeringAngle - 16) < .2f, "Changing the reduction factor did not change the angle.");
                inspector.FindProperty("reduceSteeringWithSpeed").boolValue = false;
                inspector.FindProperty("maximumSteeringAngle").floatValue = 26;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                for (int i = 0; i < 20; i++) car.Step(Dt);
                Require(Mathf.Abs(car.SteeringAngle - 26) < .2f, "Disabling reduction did not restore the configured angle at speed.");
                Debug.Log($"TEZZ Manual passed: six speeds plus a configurable five-speed, first gear {firstGearSpeed * 3.6f:F1} km/h, " +
                    $"brake/reverse, engine braking, half-axis steering {halfAngle:F1}°, and high-speed wheel angle " +
                    $"{limited:F1}° limited / {car.SteeringAngle:F1}° with reduction off.");

                float CoastAfter(float engineBrakeForce)
                {
                    inspector.FindProperty("engineBrakeForce").floatValue = engineBrakeForce;
                    inspector.ApplyModifiedPropertiesWithoutUndo();
                    driver.ResetAt(0);
                    Physics.SyncTransforms();
                    Send();
                    Advance(35);
                    car.Body.linearVelocity = Vector3.forward * 6;
                    Advance(30);
                    return car.ForwardSpeed;
                }
            }
            finally
            {
                InputSystem.RemoveDevice(wheel);
                InputSystem.RemoveDevice(keyboard);
                inputSettings.editorInputBehaviorInPlayMode = oldRouting;
                inputSettings.backgroundBehavior = oldBackground;
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
            }

            void Advance(int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
