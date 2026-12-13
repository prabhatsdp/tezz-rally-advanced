using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirBumpStopLabValidation
    {
        private const string ScenePath = "Assets/TezzRally/Scenes/TestLevels/MusafirBumpStopLabPlayground.unity";
        private const string Running = "TezzRally.Musafir.ValidateBumpStopLab";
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
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            Require(driver && driver.Vehicle is MusafirBumpStopLabController && driver.Stations[2].label == "Steps and Brick",
                "The copied scene must use the new controller and retain the Steps and Brick station.");
            driver.enabled = false;
            var car = driver.Vehicle;
            var visuals = car.GetComponent<MusafirBumpStopLabVisuals>();
            foreach (var body in car.GetComponentsInChildren<Rigidbody>()) body.interpolation = RigidbodyInterpolation.None;
            var settings = new SerializedObject(car);
            var travel = settings.FindProperty("compressionTravelCm");
            var stopStart = settings.FindProperty("bumpStopStartCm");
            var stiffness = settings.FindProperty("bumpStopStiffness");
            float rideHeight = car.RideHeightOffset;
            float savedTravel = travel.floatValue;
            float savedStart = stopStart.floatValue;
            float savedStiffness = stiffness.floatValue;
            Transform lane = driver.Stations[2].spawn;
            var outerJoints = car.GetComponentsInChildren<ConfigurableJoint>()
                .Where(joint => joint.connectedBody == car.Body && joint.xMotion == ConfigurableJointMotion.Free &&
                    joint.yMotion == ConfigurableJointMotion.Limited).ToArray();
            Require(outerJoints.Length == 4, "Expected one outer limit joint per wheel.");

            driver.ResetAt(2);
            var chassisAtReset = car.Body.position;
            float jointTop = outerJoints[0].connectedAnchor.y + outerJoints[0].linearLimit.limit;
            SetSuspension(4, savedStart, savedStiffness);
            driver.ResetAt(2);
            float shortJointTop = outerJoints[0].connectedAnchor.y + outerJoints[0].linearLimit.limit;
            Require(Vector3.Distance(chassisAtReset, car.Body.position) < .001f &&
                Mathf.Abs(jointTop - shortJointTop - (savedTravel - 4) * .01f) < .001f,
                "Compression travel should change the upward joint limit without moving the chassis at reset.");
            Debug.Log($"TEZZ Ride height {rideHeight * 100:F1} cm, outer axle limit moved up {(jointTop - shortJointTop) * 100:F1} cm.");

            var shortCurb = Drive("short travel curb", 5, 12, 17);
            SetSuspension(savedTravel, savedStart, savedStiffness);
            var curb = Drive("12 cm practice curb", 5, 12, 17);
            Require(curb.peakCompression > shortCurb.peakCompression + .02f, "Extra travel should let the wheels rise farther on the curb.");
            Require(curb.peakRiseSpeed < shortCurb.peakRiseSpeed && Mathf.Abs(curb.settledHeight - shortCurb.settledHeight) < .01f,
                "Extra travel should reduce the curb's upward kick and keep the settled chassis height within 1 cm.");
            Debug.Log($"TEZZ Settled chassis height difference: {Mathf.Abs(curb.settledHeight - shortCurb.settledHeight) * 100:F2} cm.");
            var step = Drive("22 cm square step", 17, 24, 29);
            var ledge = Drive("35 cm ledge", 31, 38, 43);
            var brick = Drive("Offset Backyard brick", 43, 48, 53);
            var slowBrick = Drive("Offset Backyard brick at crawl speed", 43, 48, 53, targetSpeed: 2f);
            Require(curb.crossed && step.crossed && ledge.crossed && brick.crossed && slowBrick.crossed,
                "The saved setup should get across the practice curb, square step, ledge and offset brick.");
            Require(curb.bumpSamples + step.bumpSamples + ledge.bumpSamples + brick.bumpSamples > 0,
                "The HUD must report the bump stop engaging during an obstacle run.");

            SetSuspension(savedTravel, savedTravel, savedStiffness);
            var early = Drive("curb, early bump stop", 5, 12, 17);
            Require(early.bumpSamples > curb.bumpSamples, "Starting the bump stop earlier should engage it more often.");
            SetSuspension(savedTravel, savedTravel, 0);
            var disabled = Drive("curb, zero bump stop stiffness", 5, 12, 17);
            Require(disabled.bumpSamples == 0, "With zero stiffness the HUD should report no added bump stop force.");
            Require(disabled.peakCompression > early.peakCompression + .005f,
                "Adding bump stop stiffness should resist compression over the same obstacle.");

            (bool crossed, float peakCompression, int bumpSamples, float peakRiseSpeed, float settledHeight)
                Drive(string label, float start, float edge, float finish, float targetSpeed = 4f)
            {
                car.ResetPose(lane.position + lane.forward * start, lane.rotation);
                Physics.SyncTransforms();
                for (int i = 0; i < 80; i++) Tick();
                Require(car.GroundedWheels == 4, "The truck should settle on level ground before a test run.");
                float settledHeight = car.Body.position.y;
                float peakCompression = 0;
                float peakRiseSpeed = 0;
                float closestToInverted = 1;
                int bumpSamples = 0;
                float distance = start;
                for (int i = 0; i < 500 && distance < finish; i++)
                {
                    float drive = Mathf.Clamp01((targetSpeed - car.ForwardSpeed) * .7f);
                    car.SetDriverInput(0, drive, 0, false);
                    Tick();
                    distance = Vector3.Dot(car.Body.position - lane.position, lane.forward);
                    if (distance < edge - 2.5f) continue;
                    peakRiseSpeed = Mathf.Max(peakRiseSpeed, car.Body.linearVelocity.y);
                    closestToInverted = Mathf.Min(closestToInverted, Vector3.Dot(car.Body.rotation * Vector3.up, Vector3.up));
                    for (int wheel = 0; wheel < car.WheelCount; wheel++)
                    {
                        peakCompression = Mathf.Max(peakCompression, -car.GetWheelTravel(wheel));
                        if (car.IsWheelOnBumpStop(wheel)) bumpSamples++;
                    }
                }
                Debug.Log($"TEZZ {label}: z={distance:F2} m, compression={peakCompression * 100:F1} cm, " +
                    $"bump stop samples={bumpSamples}, peak chassis rise speed={peakRiseSpeed:F2} m/s, min upright dot={closestToInverted:F2}.");
                Require(closestToInverted > .8f, "The truck should stay upright for the obstacle run.");
                return (distance >= finish, peakCompression, bumpSamples, peakRiseSpeed, settledHeight);
            }

            void SetSuspension(float compression, float start, float spring)
            {
                settings.Update();
                travel.floatValue = compression;
                stopStart.floatValue = start;
                stiffness.floatValue = spring;
                settings.ApplyModifiedPropertiesWithoutUndo();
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
