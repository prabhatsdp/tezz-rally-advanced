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
    public static class Flash26RallyValidation
    {
        private const string Running = "TezzRally.ValidateFlash26";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode without -quit.");
            EditorSceneManager.OpenScene(Flash26RallyBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.playModeStateChanged += Run;

        private static void Run(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            var previous = Physics.simulationMode;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int exit = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate(keyboard);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                exit = 1;
            }
            finally
            {
                Physics.simulationMode = previous;
                InputSystem.RemoveDevice(keyboard);
            }
            EditorApplication.Exit(exit);
        }

        private static void Validate(Keyboard keyboard)
        {
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            var car = driver.Vehicle as MusafirBumpStopLabController;
            Require(car && car.WheelCount == 4 && car.Preset.DisplayName == "Flash 26 Rally", "The coupe must use the shared controller.");
            Require(Mathf.Abs(car.Wheelbase - 2.225f) < .008f && Mathf.Abs(car.TrackWidth(true) - 1.448f) < .008f,
                "Imported wheel positions diverged from the gridded model.");
            driver.enabled = false;
            var rig = car.GetComponent<MusafirBumpStopLabVisuals>();
            var wipers = car.GetComponentInChildren<MusafirWindshieldWipers>();
            var camera = Camera.main.GetComponent<MusafirInspectionCamera>();
            var customizer = car.GetComponentInChildren<VehicleColorCustomizer>();
            var paint = customizer.Channels.Single(c => c.label == "Bonnet Stripe");
            var bodyPaint = customizer.Channels.Single(c => c.label == "Body Paint");
            var ink = customizer.Channels.Single(c => c.label == "FLASH 26 Text");
            Require(customizer.Channels.SelectMany(c => c.targets).All(b => b.renderer &&
                b.renderer.sharedMaterials[b.materialSlot].HasProperty(b.property)), "Missing or invalid color channel.");
            Vector4[] bodyBefore = ReadColors(bodyPaint);
            Vector4[] paintBefore = ReadColors(paint);
            customizer.SetColor(Array.IndexOf(customizer.Channels.ToArray(), paint), Color.magenta);
            Require(ReadColors(bodyPaint).SequenceEqual(bodyBefore) && !ReadColors(paint).SequenceEqual(paintBefore),
                "Changing a stripe must leave body paint independent.");
            var lettering = car.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_SidewallPrint")).ToArray();
            Require(lettering.Length == 8 && ink.targets.Length == 4, "Expected two print colors on each road tire.");
            CheckToggle(customizer, lettering);
            var pulse = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/TezzRally/Prefabs/Vehicles/Pulse27/Pulse27_IvoryApex.prefab");
            var pulseInstance = (GameObject)PrefabUtility.InstantiatePrefab(pulse);
            var pulseLettering = pulseInstance.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_SidewallPrint")).ToArray();
            Require(pulseLettering.Length == 5, "Pulse 27 should retain both print colors on its five tire meshes.");
            CheckToggle(pulseInstance.GetComponentInChildren<VehicleColorCustomizer>(), pulseLettering);
            Object.DestroyImmediate(pulseInstance);
            customizer.ResetColors();

            foreach (var part in car.GetComponentsInChildren<Rigidbody>()) part.interpolation = RigidbodyInterpolation.None;
            driver.ResetAt(0);
            Physics.SyncTransforms();
            for (int i = 0; i < 90; i++) Tick();
            Require(car.GroundedWheels == 4, $"Expected all tires on tarmac; got {car.GroundedWheels}.");
            float clearance = car.Body.position.y + .270f - .045f * .5f;
            Send(Key.UpArrow);
            for (int i = 0; i < 105; i++) Tick();
            float speed = car.ForwardSpeed;
            Require(speed > 6 && Mathf.Abs(car.GetWheelRpm(2)) > 100, $"The coupe failed to accelerate. Speed {speed:F2} m/s.");
            Send(Key.B, Key.UpArrow);
            for (int i = 0; i < 21; i++) Tick();
            Require(car.ForwardSpeed < speed - 1.5f, "B should slow the coupe while throttle is held.");
            Send(Key.UpArrow);
            for (int i = 0; i < 50; i++) Tick();
            Send(Key.Space);
            bool lockSeen = false;
            for (int i = 0; i < 24; i++)
            {
                Tick();
                lockSeen |= car.IsWheelBrakeLocked(2) && car.IsWheelBrakeLocked(3);
            }
            Require(lockSeen, "Space should lock the rear tires.");
            Send(Key.J);
            wipers.Advance(.34f);
            Require(wipers.Wiping && !wipers.IsParked, "J should start the wipers.");
            Send();
            Send(Key.J);
            wipers.Advance(1.25f);
            Require(!wipers.Wiping && wipers.IsParked, "Wipers did not return to park.");
            Send();
            camera.SetMode(MusafirInspectionCamera.View.Cockpit);
            int mirrorCount = car.GetComponentInChildren<VehicleMirrors>().RenderViews(Camera.main);
            Require(mirrorCount == 3, $"Expected three active cockpit mirrors, got {mirrorCount}.");
            camera.SetMode(MusafirInspectionCamera.View.Orbit);

            driver.ResetAt(1);
            Physics.SyncTransforms();
            for (int i = 0; i < 85; i++) Tick();
            var shock = car.GetComponentsInChildren<Transform>().Single(t => t.name == "Rig Shock_Front_R");
            var settled = shock.localPosition;
            float travel = 0, shockMovement = 0;
            for (int i = 0; i < 420 && car.Body.position.z < 19; i++)
            {
                car.SetDriverInput(0, Mathf.Clamp01((3.5f - car.ForwardSpeed)*.7f), 0);
                Tick();
                travel = Mathf.Max(travel, -car.GetWheelTravel(1));
                shockMovement = Mathf.Max(shockMovement, Vector3.Distance(settled,shock.localPosition));
            }
            Require(car.Body.position.z > 18 && travel > .012f && shockMovement > .006f,
                $"Curb run ended at {car.Body.position}, wheel travel {travel:F3}, shock {shockMovement:F3}.");
            Debug.Log($"TEZZ Flash 26 wheelbase {car.Wheelbase:F3} m, track {car.TrackWidth(true):F3} m, " +
                $"settled center skid clearance {clearance:F3} m, max curb compression {travel:F3} m, shock movement {shockMovement:F3} m. " +
                "Drive, B, Space, J, three mirrors and both tire toggles passed.");
            var args = Environment.GetCommandLineArgs();
            int capture = Array.IndexOf(args, "-tezzFlash26Views");
            if (capture >= 0 && capture + 1 < args.Length)
            {
                driver.ResetAt(0);
                for (int i = 0; i < 75; i++) Tick();
                var focus = car.Body.position + Vector3.up * .75f;
                Camera.main.transform.position = focus + new Vector3(-3.5f,1.37f,4.2f);
                Camera.main.transform.LookAt(focus);
                Camera.main.focalLength = 39;
                ShowcaseCapture.Capture(Camera.main, Path.Combine(args[capture+1], "Flash26_Unity_Exterior.png"), 1200, 760);
                camera.SetMode(MusafirInspectionCamera.View.Cockpit);
                car.GetComponentInChildren<VehicleMirrors>().RenderViews(Camera.main);
                ShowcaseCapture.Capture(Camera.main, Path.Combine(args[capture+1], "Flash26_Unity_Cockpit.png"), 1120, 720);
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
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

        private static void CheckToggle(VehicleColorCustomizer customizer, Renderer[] text)
        {
            customizer.SetTireLetteringVisible(false);
            Require(text.All(r => r.forceRenderingOff), "Visibility toggle left some tire lettering visible.");
            customizer.SetTireLetteringVisible(true);
            Require(text.All(r => !r.forceRenderingOff), "Tire lettering did not return.");
        }

        private static Vector4[] ReadColors(VehicleColorCustomizer.Channel channel)
        {
            var block = new MaterialPropertyBlock();
            return channel.targets.Select(binding =>
            {
                binding.renderer.GetPropertyBlock(block, binding.materialSlot);
                return block.GetVector("_BaseColor");
            }).ToArray();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
