using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirPlaygroundValidation
    {
        private const string Running = "TezzRally.Musafir.ValidatePlayground";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(MusafirPlaygroundBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Subscribe() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            int exit = 0;
            var simulation = Physics.simulationMode;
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
            finally { Physics.simulationMode = simulation; }
            EditorApplication.Exit(exit);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirMvpDriver>();
            Require(driver && driver.Stations.Length == 7, "The playground needs all seven test stations.");
            driver.enabled = false;
            var car = driver.Vehicle;
            car.Body.interpolation = RigidbodyInterpolation.None;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(MusafirRallyMvpBuilder.PrefabPath);
            var baseline = Object.Instantiate(source, new Vector3(32, 0, -5), Quaternion.identity).GetComponent<MusafirVehicleController>();
            baseline.Body.interpolation = RigidbodyInterpolation.None;
            Require(baseline.Preset != car.Preset, "The playground should use its own preset asset.");
            Require(car.GetComponentsInChildren<MeshCollider>().Count(collider => collider.convex) == 4,
                "Expected four physical tire hulls on the playground truck.");
            var curb = GameObject.Find("35 cm ledge").GetComponent<Collider>();
            float oldContact = FirstContact(baseline, curb, 38);
            baseline.gameObject.SetActive(false);
            float newContact = FirstContact(car, curb, 38);
            Require(float.IsFinite(oldContact) && float.IsFinite(newContact) && oldContact - newContact >= .035f,
                $"Curb detection did not improve: standard Z {oldContact:F3}, playground Z {newContact:F3}.");
            Debug.Log($"TEZZ Playground 35 cm ledge: standard contact at Z {oldContact:F3}, detailed at Z {newContact:F3}, " +
                $"lead gain {(oldContact - newContact) * 100:F1} cm.");

            for (int station = 0; station < driver.Stations.Length; station++)
            {
                SettleAt(station);
                Require(car.GroundedWheels == 4 && car.CurrentSurface,
                    $"The vehicle did not settle at {driver.Stations[station].label}.");
            }

            SettleAt(0);
            car.SetDriverInput(0, 1, 0);
            Advance(150);
            float speed = car.ForwardSpeed;
            float brakeStart = car.Body.position.z;
            car.SetDriverInput(0, 0, 1);
            Advance(110);
            float stopDistance = car.Body.position.z - brakeStart;
            Require(speed > 16 && Mathf.Abs(car.ForwardSpeed) < .5f && stopDistance > 3 && stopDistance < 36,
                $"Runway acceleration or brake test failed: {speed:F2} m/s, stop {stopDistance:F2} m.");
            Debug.Log($"TEZZ Playground braking: {speed * 3.6f:F1} km/h, stop distance {stopDistance:F2} m.");

            SettleAt(1);
            car.SetDriverInput(0, 1, 0);
            Advance(150);
            float sandSpeed = car.ForwardSpeed;
            Require(sandSpeed > 6 && sandSpeed < speed, $"Unexpected sand acceleration: {sandSpeed:F2} m/s.");
            Debug.Log($"TEZZ Playground sand: {sandSpeed * 3.6f:F1} km/h after 3 s.");

            SettleAt(3);
            float rockTravel = DriveCourse(48, 25, 3.5f, out float rockRise, out _);
            Require(rockTravel > 24 && rockRise > .1f, $"Rock garden ended at Z {rockTravel:F2}, rise {rockRise:F2} m.");
            SettleAt(4);
            float hillTravel = DriveCourse(64, 52, 6, out float hillRise, out _);
            Require(hillTravel > 51 && hillRise > 5.6f, $"Hill ended at Z {hillTravel:F2}, rise {hillRise:F2} m.");
            SettleAt(5);
            float axleTravel = DriveCourse(80, 30, 3.5f, out _, out float spread);
            Require(axleTravel > 29 && spread > .14f, $"Cross axle ended at Z {axleTravel:F2}, travel spread {spread:F2} m.");
            Debug.Log($"TEZZ Playground obstacles: rock Z {rockTravel:F2}, hill rise {hillRise:F2} m, " +
                $"cross-axle travel split {spread * 100:F0} cm.");
            Debug.Log("TEZZ Musafir real-scale playground passed.");

            void SettleAt(int station)
            {
                driver.ResetAt(station);
                Physics.SyncTransforms();
                Advance(35);
            }

            void Advance(int steps)
            {
                for (int i = 0; i < steps; i++) Tick(car);
            }

            float DriveCourse(float laneX, float targetZ, float targetSpeed, out float rise, out float spread)
            {
                float origin = car.Body.position.y;
                rise = 0;
                spread = 0;
                for (int i = 0; i < 800 && car.Body.position.z < targetZ; i++)
                {
                    float steer = (laneX - car.Body.position.x) * .5f - (car.Body.rotation * Vector3.forward).x * 2;
                    float error = targetSpeed - car.ForwardSpeed;
                    car.SetDriverInput(Mathf.Clamp(steer, -.65f, .65f), Mathf.Clamp01(error * .60f), Mathf.Clamp01(-error * .26f));
                    Tick(car);
                    rise = Mathf.Max(rise, car.Body.position.y - origin);
                    float least = car.GetWheelTravel(0);
                    float greatest = least;
                    for (int wheel = 1; wheel < car.WheelCount; wheel++)
                    {
                        least = Mathf.Min(least, car.GetWheelTravel(wheel));
                        greatest = Mathf.Max(greatest, car.GetWheelTravel(wheel));
                    }
                    spread = Mathf.Max(spread, greatest - least);
                }
                return car.Body.position.z;
            }
        }

        private static float FirstContact(MusafirVehicleController car, Collider curb, float edge)
        {
            for (int i = 0; i < 121; i++)
            {
                float z = edge - 2.35f + i * .01f;
                car.ResetPose(new Vector3(32, .045f, z), Quaternion.identity);
                Physics.SyncTransforms();
                Tick(car);
                if (car.IsTouching(curb)) return z;
            }
            return float.NaN;
        }

        private static void Tick(MusafirVehicleController car)
        {
            car.Step(Dt);
            Physics.Simulate(Dt);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
