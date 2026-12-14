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
        private const string Running = "TezzRally.Musafir.ValidateRallyTrim";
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
            Require(driver && driver.Vehicle && driver.Vehicle.WheelCount == 4, "The trim scene must keep the drivable lab truck.");
            driver.enabled = false;
            var car = driver.Vehicle;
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
            driver.ResetAt(0);
            Physics.SyncTransforms();
            for (int i = 0; i < 70; i++) Tick();
            float entry = car.Body.position.z;
            car.SetDriverInput(0, 1, 0, false);
            for (int i = 0; i < 90; i++) Tick();
            Require(car.Body.position.z > entry + 2 && Mathf.Abs(car.GetWheelRpm(0)) > 30,
                "The copied vehicle should still drive and spin the wheels.");
            Debug.Log("TEZZ New trim kept all color bindings, five printed tires, and normal driving and wheel spin.");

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

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
