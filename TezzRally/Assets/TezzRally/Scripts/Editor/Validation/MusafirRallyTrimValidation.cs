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
    public static class MusafirRallyTrimValidation
    {
        private const string ScenePath = "Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimPlayground.unity";
        private const string EffectsScenePath = "Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimWheelEffectsPlayground.unity";
        private const string Running = "TezzRally.Musafir.ValidateRallyTrim";
        private const string TestAutomatic = "TezzRally.Musafir.ValidateAutomatic";
        private const float Dt = .02f;

        public static void RunPlayMode() => EnterPlayMode(ScenePath, false);
        public static void RunAutomaticPlayMode() => EnterPlayMode(EffectsScenePath, true);

        private static void EnterPlayMode(string scene, bool automatic)
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(scene);
            SessionState.SetBool(Running, true);
            SessionState.SetBool(TestAutomatic, automatic);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.playModeStateChanged += Run;

        private static void Run(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            bool automatic = SessionState.GetBool(TestAutomatic, false);
            SessionState.EraseBool(TestAutomatic);
            var simulation = Physics.simulationMode;
            int exit = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                if (automatic) ValidateAutomatic();
                else Validate();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exit = 1;
            }
            finally { Physics.simulationMode = simulation; }
            EditorApplication.Exit(exit);
        }

        private static void ValidateAutomatic()
        {
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            var car = driver ? driver.Vehicle as MusafirBumpStopLabController : null;
            const MusafirBumpStopLabController.TransmissionMode manual = MusafirBumpStopLabController.TransmissionMode.Manual;
            const MusafirBumpStopLabController.TransmissionMode automatic = MusafirBumpStopLabController.TransmissionMode.Automatic;
            Require(car && car.ShowTransmissionSwitch && car.Mode == manual, "The Pulse27 should start in Manual and offer the mode switch.");
            driver.enabled = false;
            var bodies = car.GetComponentsInChildren<Rigidbody>();
            foreach (var body in bodies) body.interpolation = RigidbodyInterpolation.None;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Send(Key.T);
                Require(car.Mode == automatic, "T should select Automatic.");
                Send(Key.T);
                Require(car.Mode == automatic, "Holding T should toggle once.");
                Send();
                Send(Key.E);
                Require(!car.IsShifting && car.SelectedForwardGear == 1, "Q/E should leave forward selection to Automatic.");
                Send();
                Send(Key.T);
                Require(car.Mode == manual, "T should return to Manual.");
                Send();
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            car.SetTransmissionMode(automatic);
            PlaceFlat();
            var changes = new System.Collections.Generic.List<int> { car.SelectedForwardGear };
            float firstUpshift = 0;
            car.SetDriverInput(0, 1, 0);
            for (int i = 0; i < 540 && car.SelectedForwardGear < 5; i++)
            {
                float speed = car.ForwardSpeed;
                Tick();
                if (car.IsShifting)
                {
                    if (car.SelectedForwardGear == 1 && firstUpshift == 0) firstUpshift = speed;
                    Require(Enumerable.Range(0, 4).All(wheel => Mathf.Abs(car.GetWheelTorque(wheel)) < .01f),
                        "Automatic must use the existing shift torque cut.");
                }
                else if (car.SelectedForwardGear != changes[^1]) changes.Add(car.SelectedForwardGear);
            }
            Require(changes.SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "Sustained throttle should shift progressively through the forward gears.");

            car.SetDriverInput(0, 0, 1);
            for (int i = 0; i < 150; i++) Tick();
            Require(car.SelectedForwardGear == 1 && Mathf.Abs(car.ForwardSpeed) < .35f, "Automatic should return to first after braking to a stop.");
            car.SetDriverInput(0, -1, 0);
            for (int i = 0; i < 100; i++) Tick();
            Require(car.IsReversing && car.ForwardSpeed < -.7f && car.SelectedForwardGear == 1,
                "Reverse should keep the current input and torque response while in Automatic.");

            car.ToggleRange();
            PlaceFlat();
            car.SetDriverInput(0, 1, 0);
            float lowRangeUpshift = 0;
            for (int i = 0; i < 250 && !car.IsShifting; i++)
            {
                lowRangeUpshift = car.ForwardSpeed;
                Tick();
            }
            Require(car.RequestedForwardGear == 2 && Mathf.Abs(lowRangeUpshift * car.RangeRatio - firstUpshift) < .35f,
                "Low range should scale its upshift point with the transfer ratio.");
            car.ToggleRange();

            car.SetTransmissionMode(manual);
            PlaceFlat();
            car.ShiftBy(1);
            for (int i = 0; i < 15; i++) Tick();
            car.ShiftBy(1);
            for (int i = 0; i < 35; i++) Tick();
            Require(car.SelectedForwardGear == 3, "Manual should still accept both upshifts.");
            car.SetTransmissionMode(automatic);
            SetSpeed(car.Body.rotation * Vector3.forward, 6.4f);
            car.SetDriverInput(0, .25f, 0);
            Tick();
            Require(!car.IsShifting && car.SelectedForwardGear == 3, "Light throttle should hold third at the kickdown test speed.");
            SetSpeed(car.Body.rotation * Vector3.forward, 6.4f);
            car.SetDriverInput(0, 1, 0);
            Tick();
            Require(car.IsShifting && car.RequestedForwardGear == 2, "Full throttle should kick down at the same road speed.");

            var tune = new SerializedObject(car);
            var firstGear = tune.FindProperty("forwardGears").GetArrayElementAtIndex(0);
            firstGear.FindPropertyRelative("automaticUpshiftOverride").floatValue = .6f;
            tune.FindProperty("automaticShiftSettings.maximumGear").intValue = 2;
            tune.ApplyModifiedPropertiesWithoutUndo();
            PlaceFlat();
            car.SetDriverInput(0, 1, 0);
            float customUpshift = 0;
            for (int i = 0; i < 350; i++)
            {
                float speed = car.ForwardSpeed;
                Tick();
                if (customUpshift == 0 && car.IsShifting) customUpshift = speed;
            }
            Require(customUpshift > 1.4f && customUpshift < firstUpshift - .35f && car.SelectedForwardGear == 2 && car.ForwardSpeed > 8,
                "A per-gear threshold should advance the first upshift and Maximum Gear should prevent third.");
            firstGear.FindPropertyRelative("automaticUpshiftOverride").floatValue = 0;
            tune.FindProperty("automaticShiftSettings.maximumGear").intValue = 0;
            tune.ApplyModifiedPropertiesWithoutUndo();

            Transform slopeStart = driver.Stations.Single(station => station.label == "28 Degree Hill").spawn;
            Require(Physics.Raycast(slopeStart.position + slopeStart.forward * 19.5f + Vector3.up * 10, Vector3.down,
                out var slope, 20, LayerMask.GetMask("RallyEnvironment")), "The hill test must find the authored slope.");
            Vector3 uphill = Vector3.ProjectOnPlane(slopeStart.forward, slope.normal).normalized;
            car.ResetPose(slope.point + Vector3.up * .045f, Quaternion.LookRotation(uphill, slope.normal));
            Physics.SyncTransforms();
            Vector3 hold = -Vector3.ProjectOnPlane(Physics.gravity, slope.normal);
            for (int i = 0; i < 75; i++)
            {
                foreach (var body in bodies) body.AddForce(hold, ForceMode.Acceleration);
                Tick();
            }
            Require(car.GroundedWheels == 4, "The car needs tire contact on the 28° slope to test uphill hold.");
            SetSpeed(uphill, firstUpshift + .12f);
            car.SetDriverInput(0, 1, 0);
            Tick();
            Require(!car.IsShifting && car.SelectedForwardGear == 1, "The automatic should hold first on the uphill grade above its flat upshift speed.");
            for (int i = 0; i < 300 && HillDistance() < 26.5f; i++) Tick();
            Require(HillDistance() >= 26.5f, "The automatic should still crest the 28° hill.");

            Transform flat = driver.Stations[0].spawn;
            car.ResetPose(flat.position + Vector3.up * 10, flat.rotation);
            SetSpeed(flat.forward, 9);
            car.SetDriverInput(0, 1, 0);
            for (int i = 0; i < 10; i++) Tick();
            Require(car.GroundedWheels == 0 && !car.IsShifting && car.SelectedForwardGear == 1,
                "Automatic should hold gear while airborne even above its normal upshift speed.");
            Debug.Log($"TEZZ Auto shifted {string.Join(" → ", changes)}. First upshift {firstUpshift * 3.6f:F1} km/h normal, " +
                $"{lowRangeUpshift * 3.6f:F1} km/h low range, {customUpshift * 3.6f:F1} km/h with the override. " +
                "Mode toggle, braking, reverse, kickdown, maximum gear, uphill hold and airborne checks passed.");

            float HillDistance() => Vector3.Dot(car.Body.position - slopeStart.position, slopeStart.forward);

            void PlaceFlat()
            {
                driver.ResetAt(0);
                Physics.SyncTransforms();
                for (int i = 0; i < 70; i++) Tick();
            }

            void SetSpeed(Vector3 direction, float speed)
            {
                foreach (var body in bodies) body.linearVelocity = direction * speed;
            }

            void Tick()
            {
                car.Step(Dt);
                Physics.Simulate(Dt);
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
            }
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            var car = driver ? driver.Vehicle as MusafirBumpStopLabController : null;
            Require(car && car.WheelCount == 4, "The trim scene must keep the drivable manual vehicle.");
            driver.enabled = false;
            var rig = car.GetComponent<MusafirBumpStopLabVisuals>();
            var wipers = car.GetComponentInChildren<MusafirWindshieldWipers>();
            var customizer = car.GetComponentInChildren<VehicleColorCustomizer>();
            Require(rig && wipers && customizer && customizer.Channels.SelectMany(channel => channel.targets)
                .All(binding => binding.renderer && binding.materialSlot < binding.renderer.sharedMaterials.Length),
                "The new art must retain the original suspension rig and color bindings.");

            var prints = car.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_SidewallPrint")).ToArray();
            Require(prints.Length == 5 && prints.All(r => r.sharedMaterials.Length == 2 &&
                r.sharedMaterials.All(m => m && m.name.StartsWith("M_Flash72_Sidewall_Ink_"))),
                "The four road tires and spare should all have both ink materials.");
            var wheelBindings = new SerializedObject(car).FindProperty("wheels");
            Require(Enumerable.Range(0, 4).All(i =>
            {
                var wheel = (Transform)wheelBindings.GetArrayElementAtIndex(i).FindPropertyRelative("visual").objectReferenceValue;
                return wheel && prints.Count(r => r.transform.IsChildOf(wheel)) == 1;
            }), "Each road tire print must follow its own animated wheel.");

            var blades = new SerializedObject(wipers).FindProperty("blades");
            Require(blades.arraySize == 2, "Two individually rigged wipers are required.");
            var pivots = Enumerable.Range(0, 2).Select(i =>
                (Transform)blades.GetArrayElementAtIndex(i).FindPropertyRelative("pivot").objectReferenceValue).ToArray();
            var swept = Enumerable.Range(0, 2).Select(i =>
                (Transform)blades.GetArrayElementAtIndex(i).FindPropertyRelative("sweepPose").objectReferenceValue).ToArray();
            Require(pivots.Zip(swept, (pivot, end) => pivot && end && pivot.parent == end.parent).All(valid => valid),
                "Both wipers need a sweep end pose in the same frame as their pivot.");

            var parked = pivots.Select(pivot => pivot.localRotation).ToArray();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Send(Key.J);
                Require(wipers.Wiping, "J should switch the wipers on.");
                Send(Key.J);
                Require(wipers.Wiping, "Holding J should toggle just once.");
                Send();
                var peakAngles = new float[2];
                for (int frame = 0; frame < 125; frame++)
                {
                    wipers.Advance(Dt);
                    for (int i = 0; i < 2; i++)
                        peakAngles[i] = Mathf.Max(peakAngles[i], Quaternion.Angle(parked[i], pivots[i].localRotation));
                }
                Require(peakAngles[0] > 70 && peakAngles[1] > 76, "Each blade should reach its distinct full sweep.");
                wipers.Advance(.25f);
                Send(Key.J);
                Require(!wipers.Wiping && !wipers.IsParked, "J should switch off without snapping an active blade to rest.");
                wipers.Advance(1.25f);
                Require(wipers.IsParked && Enumerable.Range(0, 2).All(i =>
                    Quaternion.Angle(parked[i], pivots[i].localRotation) < .05f), "Both wipers should finish at the authored park pose.");
                wipers.Advance(.25f);
                Require(wipers.IsParked, "The wipers should remain parked after they finish.");
                Debug.Log($"TEZZ J toggled both wipers; measured arcs {peakAngles[0]:F1}° and {peakAngles[1]:F1}°; both returned to park.");
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            foreach (var body in car.GetComponentsInChildren<Rigidbody>()) body.interpolation = RigidbodyInterpolation.None;
            ValidateDrive(car, driver, Tick);

            var args = Environment.GetCommandLineArgs();
            int capture = Array.IndexOf(args, "-tezzRallyTrimViews");
            if (capture >= 0 && capture + 1 < args.Length)
            {
                driver.ResetAt(0);
                for (int i = 0; i < 70; i++) Tick();
                wipers.SetWiping(true);
                wipers.Advance(.55f);
                var view = Camera.main;
                var target = car.Body.position + new Vector3(0, 1.0f, .1f);
                view.transform.position = target + new Vector3(-4.1f, 1.6f, 4.55f);
                view.transform.LookAt(target);
                view.focalLength = 44;
                ShowcaseCapture.Capture(view, Path.Combine(args[capture + 1], "Pulse27_RallyTrim_Unity.png"), 1280, 800);

                Vector3 hub = car.GetHub(0);
                view.transform.position = hub + new Vector3(-1.55f, .07f, .06f);
                view.transform.LookAt(hub);
                ShowcaseCapture.Capture(view, Path.Combine(args[capture + 1], "Pulse27_Sidewall_Unity.png"), 960, 720);
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                wipers.SendMessage("Update");
            }

            void Tick()
            {
                car.Step(Dt);
                Physics.Simulate(Dt);
                car.SendMessage("LateUpdate");
                rig.UpdatePose();
            }
        }

        private static void ValidateDrive(MusafirBumpStopLabController car, MusafirBumpStopLabDriver driver, Action tick)
        {
            var serialized = new SerializedObject(car);
            var gears = serialized.FindProperty("forwardGears");
            var first = gears.GetArrayElementAtIndex(0);
            var firstRamp = first.FindPropertyRelative("torqueRampUpTime");
            var firstLimit = first.FindPropertyRelative("maxForwardAcceleration");
            float ramp = firstRamp.floatValue;
            float limit = firstLimit.floatValue;
            Require(ramp > 0 && limit > 0, "The playground must inherit the first gear's launch settings.");
            for (int i = 1; i < gears.arraySize; i++)
            {
                var previous = gears.GetArrayElementAtIndex(i - 1);
                var next = gears.GetArrayElementAtIndex(i);
                Require(next.FindPropertyRelative("torqueRampUpTime").floatValue < previous.FindPropertyRelative("torqueRampUpTime").floatValue &&
                    next.FindPropertyRelative("maxForwardAcceleration").floatValue > previous.FindPropertyRelative("maxForwardAcceleration").floatValue,
                    "Higher gears should have a shorter ramp and allow stronger acceleration.");
            }

            var unrestricted = LaunchWithoutLimits(firstRamp, firstLimit, 1, 1);
            var tuned = Launch(1);
            var second = Launch(2);
            var third = Launch(3);
            Debug.Log($"TEZZ Launch with the limits off and on: first-step wheel torque {unrestricted.torque:F0} → {tuned.torque:F0} Nm; " +
                $"peak chassis vertical speed in the first 0.4 s {unrestricted.verticalSpeed:F3} → {tuned.verticalSpeed:F3} m/s; " +
                $"gears 1–3 average acceleration {tuned.acceleration:F2}, {second.acceleration:F2}, {third.acceleration:F2} m/s².");
            Require(tuned.torque < unrestricted.torque * .2f && tuned.acceleration <= limit + .5f &&
                tuned.acceleration < second.acceleration && second.acceleration < third.acceleration,
                "First must start gently and the next two gears must accelerate progressively faster on level pavement.");

            var reverseRamp = serialized.FindProperty("reverseTorqueRampUpTime");
            var reverseLimit = serialized.FindProperty("maxReverseAcceleration");
            Require(reverseRamp.floatValue > 0 && reverseLimit.floatValue > 0, "The playground must inherit the reverse launch settings.");
            var unrestrictedReverse = LaunchWithoutLimits(reverseRamp, reverseLimit, 3, -1);
            var reverse = Launch(3, -1);
            Debug.Log($"TEZZ Reverse launch with the limits off and on: first-step wheel torque {unrestrictedReverse.torque:F0} → " +
                $"{reverse.torque:F0} Nm; tuned average acceleration {reverse.acceleration:F2} m/s².");
            Require(reverse.torque < unrestrictedReverse.torque * .2f &&
                Mathf.Abs(reverse.acceleration - reverseLimit.floatValue) < .5f,
                "Reverse must use its own ramp and acceleration limit with a higher forward gear selected.");

            Transform hill = driver.Stations.Single(station => station.label == "28 Degree Hill").spawn;
            const float crest = 26.5f;
            car.ResetPose(hill.position + hill.forward * 8, hill.rotation);
            Physics.SyncTransforms();
            for (int i = 0; i < 70; i++) tick();
            car.SetDriverInput(0, 1, 0);
            for (int i = 0; i < 650 && HillDistance() < crest; i++) tick();
            Require(HillDistance() >= crest, "The tuned first gear must still drive onto and crest the grade from the approach.");
            Debug.Log($"TEZZ Climb from the approach in first: reached z={HillDistance():F2} m on the 28° course hill.");

            Vector3 aboveMidpoint = hill.position + hill.forward * 19.5f + Vector3.up * 10;
            Require(Physics.Raycast(aboveMidpoint, Vector3.down, out var slope, 20, LayerMask.GetMask("RallyEnvironment")) &&
                Mathf.Abs(Vector3.Angle(slope.normal, Vector3.up) - 28) < 1, "The restart must use the authored grade.");
            RestartOnHill(1);
            RestartOnHill(-1);

            float HillDistance() => Vector3.Dot(car.Body.position - hill.position, hill.forward);

            void RestartOnHill(int direction)
            {
                var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(hill.forward * direction, slope.normal), slope.normal);
                car.ResetPose(slope.point + Vector3.up * .045f, rotation);
                Physics.SyncTransforms();
                var bodies = car.GetComponentsInChildren<Rigidbody>();
                // Hold the rig in place while the suspension settles, then release it into full gravity for the launch.
                Vector3 hold = -Vector3.ProjectOnPlane(Physics.gravity, slope.normal);
                for (int i = 0; i < 75; i++)
                {
                    foreach (var part in bodies) part.AddForce(hold, ForceMode.Acceleration);
                    tick();
                }
                Require(car.GroundedWheels == 4 && Mathf.Abs(car.ForwardSpeed) < .15f,
                    $"The vehicle must settle on the grade. Found {car.GroundedWheels} contacts at {car.ForwardSpeed:F2} m/s.");
                float minimumSpeed = 0;
                float startHeight = car.Body.position.y;
                car.SetDriverInput(0, direction, 0);
                for (int i = 0; i < 325 && HillDistance() < crest; i++)
                {
                    tick();
                    minimumSpeed = Mathf.Min(minimumSpeed, direction * car.ForwardSpeed);
                }
                float distance = HillDistance();
                float rise = car.Body.position.y - startHeight;
                string gearName = direction > 0 ? "first" : "reverse";
                Debug.Log($"TEZZ 28° standing restart in {gearName}: reached z={distance:F2} m, gained {rise:F2} m of elevation, " +
                    $"lowest uphill speed {minimumSpeed:F2} m/s.");
                Require(distance >= crest && rise > 2 && minimumSpeed > -.35f,
                    $"The vehicle must still restart and crest the 28° hill in {gearName} without significant rollback.");
            }

            (float torque, float acceleration, float verticalSpeed) LaunchWithoutLimits(
                SerializedProperty rampProperty, SerializedProperty limitProperty, int gear, int direction)
            {
                float initialRamp = rampProperty.floatValue;
                float initialLimit = limitProperty.floatValue;
                rampProperty.floatValue = limitProperty.floatValue = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var result = Launch(gear, direction);
                rampProperty.floatValue = initialRamp;
                limitProperty.floatValue = initialLimit;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return result;
            }

            (float torque, float acceleration, float verticalSpeed) Launch(int gear, int direction = 1)
            {
                Transform lane = driver.Stations[0].spawn;
                float start = direction < 0 ? 16 : 0;
                car.ResetPose(lane.position + lane.forward * start, lane.rotation);
                Physics.SyncTransforms();
                for (int i = 0; i < 70; i++) tick();
                for (int i = 1; i < gear; i++)
                {
                    car.ShiftBy(1);
                    for (int step = 0; step < 50 && car.IsShifting; step++) tick();
                }
                Require(car.SelectedForwardGear == gear && car.GroundedWheels == 4, "Each launch must start in the requested gear on level ground.");
                Vector3 entry = car.Body.position;
                car.SetDriverInput(0, direction, 0);
                tick();
                Require(car.IsReversing == (direction < 0), "The launch must use the requested direction.");
                float torque = direction * Enumerable.Range(0, 4).Sum(car.GetWheelTorque);
                float verticalSpeed = 0;
                for (int i = 1; i < 20; i++)
                {
                    tick();
                    verticalSpeed = Mathf.Max(verticalSpeed, Mathf.Abs(car.Body.linearVelocity.y));
                }
                float earlySpeed = car.ForwardSpeed;
                for (int i = 0; i < 25; i++) tick();
                float acceleration = direction * (car.ForwardSpeed - earlySpeed) / (25 * Dt);
                for (int i = 0; i < 75; i++) tick();
                Require(direction * Vector3.Dot(car.Body.position - entry, lane.forward) > 2 && Mathf.Abs(car.GetWheelRpm(0)) > 30,
                    "The vehicle should drive and spin the wheels in each tested gear.");
                return (torque, acceleration, verticalSpeed);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
