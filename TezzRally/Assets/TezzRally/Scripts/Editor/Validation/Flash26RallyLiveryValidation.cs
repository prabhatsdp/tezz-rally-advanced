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
    public static class Flash26RallyLiveryValidation
    {
        private const string Running = "TezzRally.Flash26RallyLiveryValidation";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode without -quit.");
            EditorSceneManager.OpenScene(Flash26RallyLiveryBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.playModeStateChanged += Run;

        private static void Run(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false))
                return;
            SessionState.EraseBool(Running);
            var previous = Physics.simulationMode;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int result = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Check(keyboard);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                result = 1;
            }
            finally
            {
                Physics.simulationMode = previous;
                InputSystem.RemoveDevice(keyboard);
            }
            EditorApplication.Exit(result);
        }

        private static void Check(Keyboard keyboard)
        {
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            var car = driver.Vehicle as MusafirBumpStopLabController;
            var camera = Camera.main.GetComponent<MusafirInspectionCamera>();
            var rig = car.GetComponent<MusafirCoupeRunningGear>();
            var paint = car.GetComponentInChildren<VehicleColorCustomizer>();
            var mirrors = car.GetComponentInChildren<VehicleMirrors>();
            var wipers = car.GetComponentInChildren<MusafirWindshieldWipers>();
            var parts = car.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
            Transform Part(string name) => parts[name].Single();
            Require(car.WheelCount == 4 && car.ForwardGearCount == 6 && Mathf.Abs(car.Wheelbase - 2.22f) < .005f
                && Mathf.Abs(car.TrackWidth(true) - 1.448f) < .005f, "Unexpected imported wheel geometry.");
            Require(rig && mirrors && wipers && paint.Channels.Count == 43, "The prefab is missing required components or colors.");
            Require(paint.Channels.Single(channel => channel.label == "Coilovers").targets.All(binding =>
                binding.renderer.enabled && binding.renderer.transform.parent.name.StartsWith("Rig Shock_", StringComparison.Ordinal)),
                "The Coilovers swatch must drive the live suspension meshes.");
            Require(car.GetComponentsInChildren<MeshCollider>().Count(c => c.convex) == 4, "Expected four custom convex tire colliders.");

            var stripe = paint.Channels.Select((channel,i) => (channel,i)).Single(x => x.channel.label == "Bonnet Stripe");
            var body = paint.Channels.Single(x => x.label == "Body Paint");
            var baseline = Read(body.targets[0]);
            var initialStripe = Read(stripe.channel.targets[0]);
            paint.SetColor(stripe.i, Color.magenta);
            Require(Read(body.targets[0]) == baseline && Read(stripe.channel.targets[0]) != initialStripe,
                "Changing the stripe changed the body or failed to apply.");
            var prints = car.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_SidewallPrint_")).ToArray();
            paint.SetTireLetteringVisible(false);
            Require(prints.Length == 8 && prints.All(r => r.forceRenderingOff), "Tire lettering could not be hidden.");
            paint.SetTireLetteringVisible(true);
            Require(prints.All(r => !r.forceRenderingOff), "Tire lettering did not return.");
            paint.ResetColors();

            foreach (var bodyPart in car.GetComponentsInChildren<Rigidbody>())
                bodyPart.interpolation = RigidbodyInterpolation.None;
            driver.enabled = false;
            Reset(0);
            Require(car.GroundedWheels == 4, "Four settled tarmac contacts are required.");
            Send(Key.UpArrow);
            TickMany(115);
            float accelerationSpeed = car.ForwardSpeed;
            Require(accelerationSpeed > 7 && Mathf.Abs(car.GetWheelRpm(2)) > 140, "The rally coupe did not accelerate normally.");
            Send(Key.UpArrow, Key.E);
            TickMany(15);
            Require(car.SelectedForwardGear == 2, "E did not select second gear.");
            Send(Key.UpArrow, Key.Q);
            TickMany(15);
            Require(car.SelectedForwardGear == 1, "Q did not select first gear.");
            float beforeBrake = car.ForwardSpeed;
            Send(Key.UpArrow, Key.B);
            TickMany(25);
            Require(car.ForwardSpeed < beforeBrake - 2, "B did not brake while the throttle was held.");
            TickMany(150);
            Require(Mathf.Abs(car.ForwardSpeed) < .65f && Enumerable.Range(0,4).All(i => Mathf.Abs(car.GetWheelRpm(i)) < 5),
                "Service brake did not bring the wheels to rest.");

            Reset(0);
            Send(Key.UpArrow);
            TickMany(92);
            Send(Key.Space);
            bool locked = false;
            for (int i = 0; i < 45; i++)
            {
                Tick();
                locked |= car.IsWheelBrakeLocked(2) && car.IsWheelBrakeLocked(3)
                    && Mathf.Abs(car.GetWheelRpm(0)) > 10 && Mathf.Abs(car.GetWheelRpm(1)) > 10;
            }
            Require(locked, "Space did not lock the rear while the front wheels rolled.");

            Reset(0);
            Send(Key.DownArrow);
            TickMany(65);
            Require(car.ForwardSpeed < -1.5f && car.IsReversing, "Down Arrow did not drive in reverse from rest.");

            Reset(0);
            var tie = Part("Rig Tie_Rod_Front_R");
            var straight = tie.localRotation;
            Send(Key.RightArrow, Key.B);
            TickMany(55);
            Require(car.SteeringAngle > 15 && Quaternion.Angle(straight, tie.localRotation) > 1,
                "The front wheels and steering linkage did not follow steering input.");

            Reset(1);
            Require(car.CurrentSurfaceName == "Gravel" && car.GroundedWheels == 4, $"Gravel station found {car.CurrentSurfaceName}.");
            Reset(2);
            var shock = Part("Rig Shock_Front_R");
            Vector3 ShockPoint() => car.transform.InverseTransformPoint(shock.TransformPoint(Vector3.forward * .14f));
            var start = ShockPoint();
            float travel = 0, motion = 0;
            for (int i = 0; i < 420 && car.transform.position.z < 12f; i++)
            {
                car.SetDriverInput(0, Mathf.Clamp01((3.3f-car.ForwardSpeed)*.8f), 0);
                Tick();
                travel = Mathf.Max(travel,-car.GetWheelTravel(1));
                motion = Mathf.Max(motion,Vector3.Distance(start,ShockPoint()));
            }
            Require(car.transform.position.z > 11f && travel > .013f && motion > .004f,
                $"Offset curb test ended at {car.transform.position}, with {travel:F3} m travel and {motion:F3} m shock motion.");
            foreach (var suffix in new[] { "Front_L", "Front_R", "Rear_L", "Rear_R" })
            {
                var part = Part("Rig " + (suffix.StartsWith("Front", StringComparison.Ordinal) ? "Tie_Rod_" : "Halfshaft_") + suffix);
                Require(float.IsFinite(part.position.x) && part.localScale.z > .6f, "An articulated linkage fell out of place.");
            }
            Require(Vector3.Distance(Part("Hub_Carrier_Front_R").position,Part("Wheel_Front_R").position)<.001f,
                "The wheel and non-spinning hub separated.");

            Reset(0);
            Send(Key.J);
            wipers.Advance(.4f);
            Require(wipers.Wiping && !wipers.IsParked, "J did not start the wipers.");
            Send();
            Send(Key.J);
            wipers.Advance(1.25f);
            Require(!wipers.Wiping && wipers.IsParked, "The wipers did not park after J.");
            Send();
            camera.SetMode(MusafirInspectionCamera.View.Orbit);
            camera.SetFocalLength(50);
            CameraKey(Key.V);
            Require(camera.Mode == MusafirInspectionCamera.View.Chase,"V did not switch to Chase.");
            var chase = Camera.main.transform.position;
            CameraKey();
            CameraKey(Key.V);
            Require(camera.Mode == MusafirInspectionCamera.View.Cockpit,
                $"V did not switch from Chase to Cockpit. Current mode: {camera.Mode}.");
            Require(Vector3.Distance(Camera.main.transform.position, chase) > 1f
                && Mathf.Abs(camera.FocalLength - 50) > 1f, "Cockpit did not use its own seat position and lens.");
            int reflections = mirrors.RenderViews(Camera.main);
            Require(reflections == 3, $"Cockpit returned {reflections} working mirrors.");
            var bl = Part("Mirror_Center_BL").position;
            var br = Part("Mirror_Center_BR").position;
            var tl = Part("Mirror_Center_TL").position;
            var mirrorNormal = Vector3.Cross(bl-br,tl-bl).normalized;
            var mirrorAim = Vector3.Reflect(((br+tl)*.5f-Camera.main.transform.position).normalized,mirrorNormal);
            Require(Vector3.Dot(mirrorAim,-car.transform.forward) > .93f && mirrorAim.y < -.025f && mirrorAim.y > -.085f,
                $"The center mirror should aim toward the road behind the vehicle, got {mirrorAim}.");
            Capture();
            Debug.Log($"FLASH26 PASS: {accelerationSpeed:F2} m/s acceleration, road and gravel contact, " +
                $"manual shifts and reverse, service stop, rear handbrake lock, {travel*1000:F0} mm curb compression, " +
                $"{motion*1000:F0} mm shock motion, three camera modes, {reflections} mirrors, wipers, paint and tire text.");

            void Capture()
            {
                var args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-tezzFlash26RallyViews");
                if (index < 0 || index + 1 >= args.Length) return;
                var folder = args[index + 1];
                Directory.CreateDirectory(folder);
                foreach (var mode in new[] {
                    MusafirInspectionCamera.View.Cockpit, MusafirInspectionCamera.View.Chase, MusafirInspectionCamera.View.Orbit })
                {
                    camera.SetMode(mode);
                    camera.SnapBehind(car.transform.position, car.transform.forward);
                    if (mode == MusafirInspectionCamera.View.Cockpit) mirrors.RenderViews(Camera.main);
                    ShowcaseCapture.Capture(Camera.main,Path.Combine(folder,"Flash26_Unity_" + mode + ".png"),1200,760);
                }
                var focus = car.transform.position + Vector3.up * .67f;
                Camera.main.transform.position = focus + new Vector3(-3.3f,1.30f,4.6f);
                Camera.main.transform.LookAt(focus);
                Camera.main.focalLength = 43;
                ShowcaseCapture.Capture(Camera.main,Path.Combine(folder,"Flash26_Unity_Exterior.png"),1200,760);
                if (!args.Contains("-tezzFlash26FinishViews"))
                    return;
                Detail("SideGlass",new Vector3(-2.4f,1.38f,.05f),new Vector3(-.57f,1.12f,-.26f),43);
                Detail("PillarFront",new Vector3(-1.72f,1.70f,1.70f),new Vector3(-.55f,1.09f,.40f),49);
                Detail("PillarRear",new Vector3(1.80f,1.72f,-2.24f),new Vector3(.54f,1.08f,-1.10f),52);
                Detail("FrontTire",new Vector3(-2.12f,.56f,1.17f),new Vector3(-.72f,.42f,1.08f),40);
                Detail("SillAndDoor",new Vector3(-2.12f,.79f,-.18f),new Vector3(-.65f,.46f,-.10f),43);
                Detail("Headlight",new Vector3(-1.53f,.92f,2.68f),new Vector3(-.55f,.63f,1.57f),55);

                void Detail(string label, Vector3 eye, Vector3 point, float lens)
                {
                    Camera.main.transform.position = car.transform.TransformPoint(eye);
                    Camera.main.transform.LookAt(car.transform.TransformPoint(point));
                    Camera.main.focalLength = lens;
                    ShowcaseCapture.Capture(Camera.main,Path.Combine(folder,"Flash26_Unity_" + label + ".png"),1200,760);
                }
            }

            void Reset(int index)
            {
                Send();
                driver.ResetAt(index);
                Physics.SyncTransforms();
                TickMany(90);
            }

            void Input(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                InputSystem.Update();
            }

            void Send(params Key[] keys)
            {
                Input(keys);
                driver.SendMessage("Update");
                wipers.SendMessage("Update");
            }

            void CameraKey(params Key[] keys)
            {
                Input(keys);
                camera.SendMessage("Update");
            }

            void TickMany(int count)
            {
                for (int i = 0; i < count; i++) Tick();
            }

            void Tick()
            {
                car.Step(Dt);
                Physics.Simulate(Dt);
                car.SendMessage("LateUpdate");
                rig.UpdatePose();
            }
        }

        private static Vector4 Read(VehicleColorCustomizer.Binding binding)
        {
            var block = new MaterialPropertyBlock();
            binding.renderer.GetPropertyBlock(block,binding.materialSlot);
            return block.GetVector(binding.property);
        }

        private static void Require(bool passed,string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
