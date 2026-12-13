using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class MusafirOffRoadValidation
    {
        private const string Running = "TezzRally.Musafir.ValidateOffRoad";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(MusafirOffRoadPlaygroundBuilder.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Subscribe() => EditorApplication.playModeStateChanged += OnMode;

        private static void OnMode(PlayModeStateChange mode)
        {
            if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            int exit = 0;
            var simulation = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                exit = 1;
            }
            finally { Physics.simulationMode = simulation; }
            EditorApplication.Exit(exit);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirOffRoadDriver>();
            Require(driver && driver.Stations.Length == 10, "Expected all ten off-road stations.");
            driver.enabled = false;
            var car = (MusafirOffRoadManualController)driver.Vehicle;
            var bodies = car.GetComponentsInChildren<Rigidbody>();
            Require(bodies.Length == 3 && Mathf.Approximately(bodies.Sum(body => body.mass), car.Preset.mass),
                "The total configured mass must include both physical axles.");
            foreach (var body in bodies) body.interpolation = RigidbodyInterpolation.None;
            var joints = car.GetComponentsInChildren<ConfigurableJoint>();
            Require(joints.Length == 6 && joints.All(joint => joint.connectedBody == car.Body && !joint.enableCollision),
                "The axle bodies need their articulation joints and wheel-travel stops.");
            var tireColliders = car.GetComponentsInChildren<MeshCollider>().Where(collider => collider.convex).ToArray();
            Require(tireColliders.Length == 4 && tireColliders.All(collider => collider.attachedRigidbody != car.Body),
                "Tire contact must act on the axle Rigidbodies.");
            var skids = car.GetComponentsInChildren<BoxCollider>().Where(collider => collider.name.Contains("Skid")).ToArray();
            Require(skids.Length == 3 && skids.All(collider => collider.attachedRigidbody == car.Body &&
                collider.sharedMaterial && collider.sharedMaterial.dynamicFriction < .15f), "Missing low-friction skid protection.");
            Require(Mathf.Abs(car.Wheelbase - 2.69f) < .02f && Mathf.Abs(car.TrackWidth(true) - 1.58f) < .02f &&
                Mathf.Abs(car.TrackWidth(false) - 1.58f) < .02f, "The wheelbase and track should match the Flash 72.");
            var suspension = car.GetComponent<MusafirTerrainSuspensionVisuals>();
            Require(suspension, "Missing articulation on the jointed off-road rig.");
            var rig = new SerializedObject(suspension);
            var housing = ReadTransforms(rig.FindProperty("axleHousings"), 2);
            var hub = ReadTransforms(rig.FindProperty("hubPivots"), 4);
            var wheelSettings = new SerializedObject(car).FindProperty("wheels");
            var wheelVisual = Enumerable.Range(0, 4).Select(i => (Transform)wheelSettings.GetArrayElementAtIndex(i)
                .FindPropertyRelative("visual").objectReferenceValue).ToArray();
            var carrier = hub.Select(pivot => pivot.Find("Hub Carrier")).ToArray();
            var gear = car.transform.Find("Articulated Running Gear");
            var halfshaft = new[] { gear.Find("Front Left Halfshaft/Shaft"), gear.Find("Front Right Halfshaft/Shaft") };
            float alignmentError = 0;
            float clearance = skids.Single(collider => collider.name == "Center Belly Skid").bounds.min.y - car.Body.position.y;
            float approach = EndClearance(1, 0);
            float departure = EndClearance(-1, 2);
            Require(approach > 28 && departure > 28, "The body contact geometry should clear the climb approaches.");
            Debug.Log($"TEZZ Off-road rig: {bodies.Sum(body => body.mass):F0} kg, {car.Wheelbase:F2} m wheelbase, " +
                $"{car.TrackWidth(true):F2} m track, {clearance:F2} m belly clearance, " +
                $"{approach:F1}° approach and {departure:F1}° departure in the nominal collider pose.");

            Start(0);
            CheckInspectionCamera();
            Start(0);
            CheckAlignment();
            CaptureRigView("Front", new Vector3(.35f, .31f, 4.55f), new Vector3(0, .48f, .42f));
            CaptureRigView("Rear", new Vector3(-.30f, .36f, -4.45f), new Vector3(0, .48f, -.42f));
            foreach (int turn in new[] { -1, 1 })
            {
                car.SetDriverInput(turn, 0, 0, true);
                Advance(40);
                Require(turn * car.SteeringAngle > 29, "The axle alignment check did not reach full steering lock.");
                CheckAlignment();
                CaptureRigView(turn < 0 ? "LeftLock" : "RightLock", new Vector3(turn * 2.75f, .30f, 3.85f),
                    new Vector3(turn * .15f, .5f, 1.05f));
            }
            float roadSpeed = Accelerate(0, "Tarmac");
            float sandSpeed = Accelerate(1, "Sand");
            float mudSpeed = Accelerate(7, "Mud");
            float claySpeed = Accelerate(8, "Wet Clay");
            float gravelSpeed = Accelerate(9, "Gravel");
            Require(roadSpeed > sandSpeed && gravelSpeed > mudSpeed && mudSpeed > claySpeed + 1,
                "The loose and wet profiles should give distinct acceleration.");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Start(0);
                Send(Key.UpArrow, Key.E);
                Advance(26);
                Require(car.SelectedForwardGear == 2 && car.ForwardSpeed > .75f, "The copied manual shift did not engage second.");
                Start(0);
                Send(Key.UpArrow);
                Advance(100);
                float before = car.ForwardSpeed;
                Send(Key.DownArrow);
                Advance(6);
                Require(!car.IsReversing && car.ForwardSpeed > 0 && car.ForwardSpeed < before, "Down Arrow must brake before reverse.");
                for (int i = 0; i < 130; i++) { Send(Key.DownArrow); Tick(); }
                Require(car.IsReversing && car.ForwardSpeed < -1, "The off-road copy should reverse on Down Arrow.");
                Send();

                Start(0);
                car.SetDriverInput(0, .20f, 0);
                Tick();
                float highTorque = SumTorque();
                Send(Key.L);
                Require(car.LowRange, "L did not select low range.");
                car.SetDriverInput(0, .20f, 0);
                Tick();
                float lowTorque = SumTorque();
                Start(0);
                car.SetDriverInput(0, 1, 0);
                Advance(185);
                float lowSpeed = car.ForwardSpeed;
                Require(lowTorque > highTorque * 2 && lowSpeed > 2.5f && lowSpeed < roadSpeed * .49f && car.EngineRpm > 4800,
                    $"Low range had torque {lowTorque:F0}/{highTorque:F0} Nm and speed {lowSpeed:F2}/{roadSpeed:F2} m/s.");
                Debug.Log($"TEZZ Off-road low range: {highTorque:F0} to {lowTorque:F0} Nm at 20% throttle, " +
                    $"first-gear speed {roadSpeed * 3.6f:F1} to {lowSpeed * 3.6f:F1} km/h.");

                car.SetLocks(false, false, false);
                var open = SplitGrip();
                car.SetLocks(true, false, false);
                var frontOnly = SplitGrip();
                car.SetLocks(false, true, false);
                var rearOnly = SplitGrip();
                car.SetLocks(false, false, true);
                var centerOnly = SplitGrip();
                Require(frontOnly.front < .2f && rearOnly.rear < .2f && centerOnly.center < .2f &&
                    frontOnly.rear > 2 && rearOnly.front > 2, "Each switch must couple its own differential without locking the other axle.");
                Send(Key.K);
                Require(car.FrontLocked && car.RearLocked && car.CenterLocked, "K should toggle all differential locks.");
                var locked = SplitGrip(true);
                Require(open.front > locked.front + 4 && locked.speed > 1,
                    $"Locks did not reduce differential wheel spin: open {open.front:F1}, locked {locked.front:F1} RPM.");
                Debug.Log($"TEZZ Off-road split-grip clay/tarmac peak wheel RPM split: open {open.front:F1}, locked {locked.front:F1}. " +
                    $"Separate lock checks front {frontOnly.front:F1}, rear {rearOnly.rear:F1}, center {centerOnly.center:F1} RPM.");
                Send();
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            car.SetLocks(true, true, true);
            if (!car.LowRange) car.ToggleRange();
            Course(4, 52, 3.4f, out float climb, out _, out float hillBump);
            Require(climb > 5.65f, "The geared truck did not crest the 28-degree climb.");
            Course(5, 34, 3, out _, out float articulation, out float crossBump);
            Require(articulation > .21f, "The jointed axles did not articulate through the cross-axle ramps.");
            Course(3, 28, 2.9f, out float rockRise, out _, out float rockBump);
            Require(rockRise > .12f, "The truck did not climb the rocks.");
            Course(1, 35, 3, out _, out _, out float sandBump);
            float peakCompression = Mathf.Max(hillBump, crossBump, rockBump, sandBump);
            Require(peakCompression <= .20f, $"Measured compression of {peakCompression:F3} m exceeded the verified tire envelope.");
            Debug.Log($"TEZZ Off-road obstacles: hill rise {climb:F2} m, axle travel split {articulation:F2} m, " +
                $"peak upward wheel travel {peakCompression:F3} m.");
            Debug.Log($"TEZZ Off-road visual rig: {alignmentError * 1000:F3} mm peak hub or housing center error at rest, full lock and on obstacles.");

            bool skidTouched = false;
            foreach (var plate in skids) plate.providesContacts = true;
            Reset(new Vector3(144, .04f, 55));
            car.SetDriverInput(0, .63f, 0);
            Physics.ContactEvent += SkidContact;
            try
            {
                for (int i = 0; i < 500 && car.Body.position.z < 66; i++) Tick();
            }
            finally { Physics.ContactEvent -= SkidContact; }
            Require(skidTouched && car.Body.position.z >= 66, $"The skid test ended at Z {car.Body.position.z:F2}, skid touched {skidTouched}.");
            Debug.Log("TEZZ Off-road skid touched its crest and the truck drove clear.");

            Vector3 linear = new Vector3(0, -1, 1);
            Vector3 roll = new Vector3(0, 0, -3.5f);
            Reset(new Vector3(48, 1.36f, 13), Quaternion.Euler(0, 0, -68));
            foreach (var body in bodies)
            {
                body.linearVelocity = linear + Vector3.Cross(roll, body.worldCenterOfMass - car.Body.worldCenterOfMass);
                body.angularVelocity = roll;
            }
            float peakUp = 0;
            for (int i = 0; i < 90; i++)
            {
                Tick();
                peakUp = Mathf.Max(peakUp, car.Body.linearVelocity.y);
            }
            Require(peakUp < 2.5f, $"The off-road rock-edge roll had a launch of {peakUp:F2} m/s.");
            Debug.Log($"TEZZ Off-road rock-edge roll peak upward speed {peakUp:F2} m/s.");

            CheckTires();
            Debug.Log("TEZZ Musafir Off-road Playground passed.");

            void SkidContact(PhysicsScene scene, NativeArray<ContactPairHeader>.ReadOnly headers)
            {
                foreach (var header in headers)
                for (int i = 0; i < header.pairCount; i++)
                {
                    var pair = header.GetContactPair(i);
                    string a = pair.collider ? pair.collider.name : "";
                    string b = pair.otherCollider ? pair.otherCollider.name : "";
                    if ((a.Contains("Skid Test") && skids.Contains(pair.otherCollider)) ||
                        (b.Contains("Skid Test") && skids.Contains(pair.collider))) skidTouched = true;
                }
            }

            void Send(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                driver.SendMessage("Update");
            }

            float SumTorque() => Enumerable.Range(0, 4).Sum(i => car.GetWheelTorque(i));

            float Accelerate(int station, string surface)
            {
                Start(station);
                Require(car.GroundedWheels == 4 && car.CurrentSurfaceName == surface, $"No tire contact on {surface}.");
                car.SetDriverInput(0, 1, 0);
                float slip = 0;
                for (int i = 0; i < 170; i++)
                {
                    Tick();
                    slip += Mathf.Abs(car.GetWheelSlip(0));
                }
                Require(car.ForwardSpeed > 3 && slip > 14 && car.CurrentSurfaceName == surface,
                    $"No useful slip response on {surface}.");
                Debug.Log($"TEZZ Off-road {surface}: {car.ForwardSpeed * 3.6f:F1} km/h after 3.4 s, mean front-left slip ratio {slip / 170:F2}.");
                return car.ForwardSpeed;
            }

            (float front, float rear, float center, float speed) SplitGrip(bool preview = false)
            {
                Reset(new Vector3(128, .045f, 34));
                car.SetDriverInput(0, .65f, 0);
                float front = 0, rear = 0, center = 0;
                for (int i = 0; i < 90; i++)
                {
                    Tick();
                    float fl = car.GetWheelRpm(0), fr = car.GetWheelRpm(1), rl = car.GetWheelRpm(2), rr = car.GetWheelRpm(3);
                    front = Mathf.Max(front, Mathf.Abs(fl - fr));
                    rear = Mathf.Max(rear, Mathf.Abs(rl - rr));
                    center = Mathf.Max(center, Mathf.Abs((fl + fr - rl - rr) * .5f));
                }
                if (preview) Capture(car, "-tezzOffRoadSurface", new Vector3(-5.8f, 2.1f, 5.2f));
                return (front, rear, center, car.ForwardSpeed);
            }

            float EndClearance(int direction, int wheel)
            {
                Vector3 hub = car.transform.InverseTransformPoint(car.GetHub(wheel));
                float ground = hub.y - tireColliders[wheel].transform.localScale.y;
                float angle = 90;
                foreach (var box in car.GetComponentsInChildren<BoxCollider>().Where(box => box.attachedRigidbody == car.Body))
                foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    Vector3 corner = box.center + Vector3.Scale(box.size * .5f, new Vector3(x, y, z));
                    Vector3 point = car.transform.InverseTransformPoint(box.transform.TransformPoint(corner));
                    float distance = (point.z - hub.z) * direction;
                    if (distance > .01f)
                        angle = Mathf.Min(angle, Mathf.Atan2(point.y - ground, distance) * Mathf.Rad2Deg);
                }
                return angle;
            }

            void CheckAlignment()
            {
                for (int i = 0; i < hub.Length; i++)
                {
                    alignmentError = Mathf.Max(alignmentError, Vector3.Distance(hub[i].position, wheelVisual[i].position));
                    alignmentError = Mathf.Max(alignmentError, Vector3.Distance(hub[i].position, car.GetHub(i)));
                    Require(Vector3.Dot(hub[i].right, wheelVisual[i].right) > .99999f,
                        $"Wheel {i + 1} spindle axis diverged from its rim axis.");
                }
                for (int i = 0; i < housing.Length; i++)
                {
                    Vector3 center = (hub[i * 2].position + hub[i * 2 + 1].position) * .5f;
                    alignmentError = Mathf.Max(alignmentError, Vector3.Distance(center, housing[i].position));
                }
                for (int i = 0; i < halfshaft.Length; i++)
                {
                    Vector3 end = carrier[i].InverseTransformPoint(halfshaft[i].TransformPoint(Vector3.up));
                    Require(Mathf.Abs(end.y) < 1.005f && new Vector2(end.x, end.z).magnitude < .505f,
                        $"Front halfshaft {i + 1} pulled out of its hub carrier.");
                }
                Require(alignmentError < .001f, "The Off-road hub or housing center is more than 1 mm from its physical position.");
            }

            void CheckInspectionCamera()
            {
                var camera = Camera.main;
                var inspection = camera.GetComponent<MusafirInspectionCamera>();
                Require(inspection && camera.usePhysicalProperties &&
                    Mathf.Abs(Camera.FocalLengthToFieldOfView(camera.focalLength, camera.sensorSize.y) - camera.fieldOfView) < .1f,
                    "The Off-road camera needs a physical lens.");
                var keys = InputSystem.AddDevice<Keyboard>();
                var mouse = InputSystem.AddDevice<Mouse>();
                try
                {
                    Vector3 center = car.transform.position;
                    inspection.SnapBehind(center, Vector3.forward);
                    var opening = camera.transform.position;
                    CameraInput(.25f, 0, Key.A);
                    Require(Mathf.Abs(camera.transform.position.x - opening.x) > 1f, "A should orbit horizontally.");
                    CameraInput(.25f, 0, Key.D);
                    Require(Mathf.Abs(camera.transform.position.x - opening.x) < .05f, "D should orbit in the opposite direction.");

                    CameraInput(.65f, 0, Key.S);
                    CheckGroundView(false);
                    SaveCameraView("GroundRear");
                    inspection.SnapBehind(center, Vector3.forward);
                    CameraInput(1.16f, 0, Key.W);
                    Require(camera.transform.position.y > center.y + 3, "W should pass over the roof.");
                    CameraInput(1.69f, 0, Key.W);
                    CheckGroundView(true);
                    SaveCameraView("GroundFront");

                    inspection.SnapBehind(center, Vector3.forward);
                    CameraInput(108f / 62, 0, Key.S);
                    Require(camera.transform.position.y < .04f &&
                        Mathf.Abs(camera.transform.position.z - center.z) < .1f && camera.transform.forward.y > .95f,
                        "The camera should be able to look up from the ground under the truck.");
                    SaveCameraView("Underside");

                    inspection.SnapBehind(center, Vector3.forward);
                    float startDistance = inspection.ZoomDistance;
                    CameraInput(.6f, 1, Key.LeftShift);
                    float fineStep = startDistance - inspection.ZoomDistance;
                    CameraInput(.6f, -1, Key.LeftShift);
                    CameraInput(.6f, 1);
                    Require(fineStep > 0 && fineStep < startDistance - inspection.ZoomDistance,
                        "Shift should give a smaller scroll step.");
                    Require(Mathf.Abs(inspection.ZoomDistance - startDistance / 1.06f) < .01f,
                        "One regular scroll tick should use the slower 6 percent step.");
                    for (int i = 0; i < 100; i++) CameraInput(.02f, 1);
                    CameraInput(.8f);
                    Require(Mathf.Abs(inspection.ZoomDistance - .03f) < .001f &&
                        camera.nearClipPlane < inspection.ZoomDistance, "The camera should zoom down to 3 cm.");
                    var shellRay = new Ray(camera.transform.position, camera.transform.forward);
                    var shell = car.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled);
                    Require(shell.Any(renderer => renderer.bounds.IntersectRay(shellRay, out float hit) && hit >= .02f && hit <= .05f),
                        "The close camera should stop just outside the visible vehicle.");
                    SaveCameraView("Close");
                    for (int i = 0; i < 160; i++) CameraInput(.02f, -1);
                    CameraInput(.8f);
                    Require(Mathf.Abs(inspection.ZoomDistance - 150) < .01f &&
                        Vector3.Distance(camera.transform.position, center) >= 149, "The camera should zoom out to 150 metres.");
                    SaveCameraView("Wide");
                    CameraInput(.65f, 0, Key.S);
                    Require(Mathf.Abs(camera.transform.position.y - .03f) < .01f,
                        "The camera should stay above ground when the orbit extends past the course.");
                    CameraInput(.1f, 0, Key.C);
                    Require(Mathf.Abs(inspection.ZoomDistance - startDistance) < .001f,
                        $"C should reset the camera framing to {startDistance:F2} m. It was {inspection.ZoomDistance:F2} m.");

                    float priorFov = 180;
                    Vector3 lensPosition = camera.transform.position;
                    foreach (int length in new[] { 18, 50, 80, 100 })
                    {
                        inspection.SetFocalLength(length);
                        Require(Mathf.Abs(camera.focalLength - length) < .01f && camera.fieldOfView < priorFov &&
                            camera.transform.position == lensPosition,
                            $"The {length} mm lens should narrow the view without moving the camera.");
                        priorFov = camera.fieldOfView;
                    }
                    inspection.SetFocalLength(24);
                    CheckDrivingViews(center);
                    Debug.Log("TEZZ camera passed slow and fine zoom, ground orbits, damped orbit and chase tracking, cockpit framing, cycling and physical lenses.");
                }
                finally
                {
                    InputSystem.RemoveDevice(mouse);
                    InputSystem.RemoveDevice(keys);
                }

                void CameraInput(float dt, float scroll = 0, params Key[] pressed)
                {
                    InputSystem.QueueStateEvent(keys, new KeyboardState(pressed));
                    InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0, scroll) });
                    InputSystem.Update();
                    inspection.SendMessage("Update");
                    inspection.StepCamera(dt);
                }

                void CheckGroundView(bool front)
                {
                    var local = camera.transform.position - car.transform.position;
                    Require((front ? local.z : -local.z) > 3f && Mathf.Abs(camera.transform.position.y - .03f) < .01f,
                        $"Expected a ground-level view {(front ? "in front of" : "behind")} the truck.");
                }

                void SaveCameraView(string name)
                {
                    string[] args = Environment.GetCommandLineArgs();
                    int flag = Array.IndexOf(args, "-tezzInspectionCameraViews");
                    if (flag >= 0 && flag + 1 < args.Length)
                        ShowcaseCapture.Capture(camera, Path.Combine(args[flag + 1], $"Flash72Camera{name}.png"));
                }

                void CheckDrivingViews(Vector3 center)
                {
                    CheckSmoothFollow(MusafirInspectionCamera.View.Orbit);
                    CameraInput(.38f, 0, Key.A);
                    CameraInput(.25f);
                    SaveCameraView("Orbit");

                    inspection.SetFocalLength(50);
                    CameraInput(.02f, 0, Key.V);
                    Require(inspection.Mode == MusafirInspectionCamera.View.Chase && Mathf.Abs(camera.focalLength - 28) < .01f,
                        "V should switch from Orbit to the rear chase view.");
                    CameraInput(.02f, 0, Key.V);
                    Require(inspection.Mode == MusafirInspectionCamera.View.Chase, "Holding V should switch only once.");
                    CameraInput(.02f);
                    CheckSmoothFollow(MusafirInspectionCamera.View.Chase);
                    Vector3 rearPosition = camera.transform.position;
                    CameraInput(.6f, 0, Key.W, Key.A);
                    Require(Vector3.Distance(camera.transform.position, rearPosition) < .01f, "The chase view should stay behind the truck.");
                    SaveCameraView("Chase");

                    CameraInput(.02f, 0, Key.V);
                    Require(inspection.Mode == MusafirInspectionCamera.View.Cockpit && Mathf.Abs(camera.focalLength - 18) < .01f,
                        "V should switch from Chase to Cockpit.");
                    var body = car.transform.Find("Visual");
                    var wheelCenter = body.TransformPoint(new Vector3(-.283f, 1.216f, .192f));
                    var dashboard = body.TransformPoint(new Vector3(-.279f, 1.244f, .298f));
                    Require(InFrame(wheelCenter) && InFrame(dashboard), "Cockpit view should show the steering wheel center and dashboard gauges.");
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tezzFlashTrimViews") >= 0)
                        CheckCurrentVariantTrim();
                    SaveCameraView("Cockpit");
                    Vector3 seatedEye = body.InverseTransformPoint(camera.transform.position);
                    Require(Mathf.Abs(seatedEye.z + .16f) < .001f, "The cockpit eye should sit four centimetres farther forward.");
                    CheckCockpitMovement();
                    car.SetDriverInput(.20f, .65f, 0);
                    for (int i = 0; i < 70; i++)
                    {
                        Tick();
                        inspection.StepCamera(Dt);
                    }
                    Require(car.ForwardSpeed > 1.5f &&
                        Vector3.Distance(body.InverseTransformPoint(camera.transform.position), seatedEye) < .001f,
                        "Cockpit view should stay in the driver's seat while driving.");

                    CameraInput(.02f);
                    CameraInput(.02f, 0, Key.V);
                    Require(inspection.Mode == MusafirInspectionCamera.View.Orbit && Mathf.Abs(camera.focalLength - 50) < .01f,
                        "Cycling back to Orbit should restore its focal length.");
                    inspection.SetFocalLength(24);

                    bool InFrame(Vector3 point)
                    {
                        Vector3 screen = camera.WorldToViewportPoint(point);
                        return screen.z > .1f && screen.x > .05f && screen.x < .95f && screen.y > .04f && screen.y < .96f;
                    }

                    void CheckCurrentVariantTrim()
                    {
                        var mirrors = car.GetComponentInChildren<VehicleMirrors>();
                        Require(mirrors && inspection.IsCockpitFor(mirrors.transform), "The active Default artwork needs its three live mirrors.");
                        var parts = car.GetComponentsInChildren<Transform>(true).ToLookup(part => part.name);
                        Transform Part(string name) => parts[name].Single();
                        var spare = Part("Bed_SpareMount");
                        Require(Mathf.Abs(Vector3.Dot(spare.right, car.transform.up)) > .995f &&
                            car.transform.InverseTransformPoint(spare.position).y < car.transform.InverseTransformPoint(Part("Glass_Rear").GetComponent<Renderer>().bounds.center).y,
                            "The spare should lie flat below the rear window.");

                        var customizer = car.GetComponentInChildren<VehicleColorCustomizer>();
                        string[] labels = { "Suspension", "Side Steps / Rock Sliders", "Door Handles",
                            "Side Mirror Housings", "Rim Spokes", "Rim Bolts", "Rim Lips" };
                        var colorIndexes = labels.Select(label => customizer.Channels.ToList().FindIndex(channel => channel.label == label)).ToArray();
                        Require(colorIndexes.All(index => index >= 0), "Missing a Default trim color.");
                        var bindings = colorIndexes.Select(index => customizer.Channels[index].targets.First()).ToArray();
                        var block = new MaterialPropertyBlock();
                        for (int i = 0; i < colorIndexes.Length; i++)
                        {
                            Color[] before = bindings.Select(Tint).ToArray();
                            var channel = customizer.Channels[colorIndexes[i]];
                            Color saved = channel.color;
                            customizer.SetColor(colorIndexes[i], Color.cyan);
                            for (int other = 0; other < bindings.Length; other++)
                                Require((Tint(bindings[other]) != before[other]) == (i == other),
                                    $"{labels[i]} did not recolor independently of {labels[other]}.");
                            customizer.SetColor(colorIndexes[i], saved);
                        }

                        var markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                        markerMaterial.SetColor("_BaseColor", new Color(1, 0, 1));
                        var markers = new System.Collections.Generic.List<GameObject>();
                        Vector3 originalPosition = car.Body.position;
                        Quaternion originalRotation = car.Body.rotation;
                        car.ResetPose(originalPosition + Vector3.forward * 82, originalRotation);
                        Physics.SyncTransforms();
                        inspection.SnapBehind(car.transform.position, car.transform.forward);
                        try
                        {
                            foreach (string tag in new[] { "L", "R", "Center" })
                            {
                                Vector3 bl = Part($"Mirror_{tag}_BL").position;
                                Vector3 br = Part($"Mirror_{tag}_BR").position;
                                Vector3 tl = Part($"Mirror_{tag}_TL").position;
                                Vector3 origin = (br + tl) * .5f;
                                Vector3 normal = Vector3.Cross(bl - br, tl - bl).normalized;
                                Vector3 rearRay = Vector3.Reflect((origin - camera.transform.position).normalized, normal);
                                Require(Vector3.Dot(rearRay, -car.transform.forward) > .75f, $"Mirror {tag} must reflect toward the rear.");
                                if (tag == "Center")
                                {
                                    float rearError = Vector3.Angle(rearRay, -car.transform.forward);
                                    Require(rearError < 1 && Mathf.Abs(rearRay.y) < .01745f,
                                        $"Center mirror should look straight back and level on tarmac. Heading error was {rearError:F2}°.");
                                    Debug.Log($"TEZZ center mirror heading error {rearError:F2}°, elevation {Mathf.Asin(rearRay.y) * Mathf.Rad2Deg:F2}°.");
                                }
                                var proof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                                proof.transform.position = origin + rearRay * 7;
                                proof.transform.localScale = new Vector3(.7f, .7f, .7f);
                                proof.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                                markers.Add(proof);
                            }
                            Require(mirrors.RenderViews(camera) == 3, "All three mirrors should produce live views.");
                            foreach (string tag in new[] { "L", "R", "Center" })
                            {
                                Part("Mirror_Insert_" + tag).GetComponent<Renderer>().GetPropertyBlock(block);
                                var reflection = block.GetTexture("_MirrorTex") as RenderTexture;
                                Require(reflection && ContainsProof(reflection), $"Mirror {tag} did not show the object placed behind the truck.");
                            }
                            SaveTrimView("CockpitMirrors");
                            CameraInput(.65f, 0, Key.D);
                            CameraInput(.25f, 0, Key.D);
                            Require(InFrame(Part("Mirror_R_BL").position), "The right mirror should be visible when the driver looks right.");
                            mirrors.RenderViews(camera);
                            SaveTrimView("PassengerMirror");
                        }
                        finally
                        {
                            foreach (var marker in markers) Object.DestroyImmediate(marker);
                            Object.DestroyImmediate(markerMaterial);
                            inspection.SnapBehind(car.transform.position, car.transform.forward);
                        }

                        mirrors.RenderViews(camera);
                        SaveTrimView("Cockpit");
                        CameraInput(.8f, 0, Key.D);
                        mirrors.RenderViews(camera);
                        SaveTrimView("RightMirror");
                        inspection.SetMode(MusafirInspectionCamera.View.Orbit);
                        camera.transform.position = car.transform.TransformPoint(new Vector3(3.8f, 3.95f, -4.2f));
                        camera.transform.LookAt(car.transform.TransformPoint(new Vector3(0, 1, -.65f)));
                        SaveTrimView("FlatSpare");
                        car.ResetPose(originalPosition, originalRotation);
                        Physics.SyncTransforms();
                        inspection.SetMode(MusafirInspectionCamera.View.Cockpit);
                        mirrors.RenderViews(camera);
                        Debug.Log("TEZZ Default trim verified three rear mirrors, a flat spare and seven independent color controls.");

                        Color Tint(VehicleColorCustomizer.Binding binding)
                        {
                            binding.renderer.GetPropertyBlock(block, binding.materialSlot);
                            return block.GetColor(binding.property);
                        }
                    }

                    static bool ContainsProof(RenderTexture texture)
                    {
                        var previous = RenderTexture.active;
                        var pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
                        try
                        {
                            RenderTexture.active = texture;
                            pixels.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                            int hits = pixels.GetPixels32().Count(color => color.r > 170 && color.b > 170 && color.g < 85);
                            return hits > 12;
                        }
                        finally
                        {
                            RenderTexture.active = previous;
                            Object.DestroyImmediate(pixels);
                        }
                    }

                    void SaveTrimView(string name)
                    {
                        string[] args = Environment.GetCommandLineArgs();
                        int flag = Array.IndexOf(args, "-tezzFlashTrimViews");
                        if (flag >= 0 && flag + 1 < args.Length)
                            ShowcaseCapture.Capture(camera, Path.Combine(args[flag + 1], $"Flash72Default{name}.png"));
                    }

                    void CheckCockpitMovement()
                    {
                        var normalPosition = car.Body.position;
                        car.ResetPose(normalPosition, Quaternion.identity);
                        inspection.SnapBehind(normalPosition, Vector3.forward);
                        Quaternion straightAim = camera.transform.rotation;
                        float minCorrection = float.PositiveInfinity;
                        float maxCorrection = 0;
                        foreach (float bank in new[] { -10f, 10f })
                        {
                            Quaternion lean = Quaternion.AngleAxis(bank, Vector3.forward);
                            car.ResetPose(normalPosition, lean);
                            inspection.StepCamera(Dt);
                            Quaternion targetAim = lean * straightAim;
                            Quaternion originalAim = OriginalCockpitAim(targetAim);
                            float correction = Quaternion.Angle(originalAim, camera.transform.rotation);
                            minCorrection = Mathf.Min(minCorrection, correction);
                            maxCorrection = Mathf.Max(maxCorrection, correction);
                            Require(correction > .25f && correction < 1.5f &&
                                Quaternion.Angle(straightAim, camera.transform.rotation) < Quaternion.Angle(straightAim, originalAim) &&
                                Vector3.Angle(originalAim * Vector3.forward, camera.transform.forward) < .05f,
                                "The cockpit should soften quick roll in both directions while preserving the look direction.");
                            for (int i = 0; i < 60; i++) inspection.StepCamera(Dt);
                            Require(Quaternion.Angle(camera.transform.rotation, targetAim) < .1f,
                                "The cockpit should settle into a sustained side slope.");
                            car.ResetPose(normalPosition, Quaternion.identity);
                            inspection.SnapBehind(normalPosition, Vector3.forward);
                        }

                        Vector3 liftedPosition = normalPosition + Vector3.up * .6f;
                        Quaternion liftedAngle = Quaternion.Euler(-12, 0, 0);
                        car.ResetPose(liftedPosition, liftedAngle);
                        inspection.StepCamera(Dt);
                        Require(Quaternion.Angle(camera.transform.rotation, OriginalCockpitAim(liftedAngle * straightAim)) < .05f &&
                            Vector3.Distance(body.InverseTransformPoint(camera.transform.position), seatedEye) < .001f,
                            "Cockpit pitch and seat travel should keep their response during a jump.");
                        car.ResetPose(normalPosition, Quaternion.identity);
                        Physics.SyncTransforms();
                        inspection.SnapBehind(normalPosition, Vector3.forward);
                        Debug.Log($"TEZZ cockpit roll correction {minCorrection:F2} to {maxCorrection:F2} degrees on the first tick of a 10-degree bank.");

                        Quaternion OriginalCockpitAim(Quaternion aim) =>
                            Quaternion.RotateTowards(aim, Quaternion.Slerp(straightAim, aim, 1 - Mathf.Exp(-12 * Dt)), 8);
                    }

                    void CheckSmoothFollow(MusafirInspectionCamera.View mode)
                    {
                        inspection.SnapBehind(center, Vector3.forward);
                        Vector3 opening = camera.transform.position;
                        Quaternion openingRotation = camera.transform.rotation;
                        Vector3 destination = center + Vector3.right * 2.4f;
                        Quaternion corner = Quaternion.Euler(0, 55, 0);
                        car.ResetPose(destination, corner);
                        Physics.SyncTransforms();
                        CameraInput(1f / 60);
                        float moved = Vector3.Distance(camera.transform.position, opening);
                        float turned = Quaternion.Angle(openingRotation, camera.transform.rotation);
                        Require(inspection.Mode == mode && moved < .5f && turned < 8,
                            $"{mode} moved {moved:F2} m and turned {turned:F1}° on the first frame of a target change.");
                        for (int i = 0; i < 120; i++) CameraInput(1f / 60);
                        Vector3 rear = camera.transform.position - destination;
                        rear.y = 0;
                        Require(Vector3.Dot(rear.normalized, corner * Vector3.back) > .995f,
                            $"{mode} should catch up behind the truck after the turn.");
                        car.ResetPose(center, Quaternion.identity);
                        Physics.SyncTransforms();
                        inspection.SnapBehind(center, Vector3.forward);
                    }
                }
            }

            void CaptureRigView(string name, Vector3 offset, Vector3 aim)
            {
                string[] args = Environment.GetCommandLineArgs();
                int flag = Array.IndexOf(args, "-tezzOffRoadRigViews");
                if (flag < 0 || flag + 1 >= args.Length) return;
                var camera = Camera.main;
                var center = car.transform.position;
                camera.fieldOfView = 46;
                camera.transform.position = center + offset;
                camera.transform.LookAt(center + aim);
                ShowcaseCapture.Capture(camera, Path.Combine(args[flag + 1], $"Flash72OffRoad{name}.png"));
            }

            void Course(int station, float goal, float targetSpeed, out float rise, out float spread, out float compression)
            {
                Start(station);
                float floor = car.Body.position.y;
                float lane = driver.Stations[station].spawn.position.x;
                rise = spread = compression = 0;
                bool captured = false;
                var previousTravel = new float[4];
                var previousChange = new float[4];
                int fastReversals = 0;
                for (int i = 0; i < 1000 && car.Body.position.z < goal; i++)
                {
                    float steer = (lane - car.Body.position.x) * .6f - (car.Body.rotation * Vector3.forward).x * 2;
                    float error = targetSpeed - car.ForwardSpeed;
                    car.SetDriverInput(Mathf.Clamp(steer, -.65f, .65f), Mathf.Clamp01(error * .8f), Mathf.Clamp01(-error * .35f));
                    Tick();
                    CheckAlignment();
                    rise = Mathf.Max(rise, car.Body.position.y - floor);
                    float min = float.PositiveInfinity, max = float.NegativeInfinity;
                    for (int wheel = 0; wheel < 4; wheel++)
                    {
                        float travel = car.GetWheelTravel(wheel);
                        float change = travel - previousTravel[wheel];
                        if (i > 1 && Mathf.Abs(change) > .01f && Mathf.Abs(previousChange[wheel]) > .01f &&
                            change * previousChange[wheel] < 0)
                            fastReversals++;
                        previousTravel[wheel] = travel;
                        previousChange[wheel] = change;
                        min = Mathf.Min(min, travel);
                        max = Mathf.Max(max, travel);
                    }
                    spread = Mathf.Max(spread, max - min);
                    compression = Mathf.Max(compression, -min);
                    if (station == 5 && !captured && max - min >= .22f)
                    {
                        Capture(car, "-tezzOffRoadAxle", new Vector3(-3.8f, .76f, 4.7f));
                        CaptureRigView("CrossAxle", new Vector3(-3.5f, .52f, 4.15f), new Vector3(0, .65f, .05f));
                        CaptureRigView("Underside", new Vector3(2.85f, .07f, -2.9f), new Vector3(0, .35f, 0));
                        captured = true;
                    }
                }
                Require(car.Body.position.z >= goal, $"Station {station} stopped at {car.Body.position} before {goal} m.");
                Require(fastReversals < 35, $"Station {station} had {fastReversals} rapid suspension travel reversals.");
                Debug.Log($"TEZZ Off-road station {station + 1}: {fastReversals} rapid suspension travel reversals.");
            }

            void CheckTires()
            {
                var tires = AssetDatabase.FindAssets("t:MusafirOffRoadTire", new[] { MusafirOffRoadPlaygroundBuilder.TireDir.TrimEnd('/') });
                Require(tires.Length == 4, "Expected four editable tire choices.");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MusafirOffRoadPlaygroundBuilder.PrefabPath);
                foreach (string guid in tires)
                {
                    var settings = AssetDatabase.LoadAssetAtPath<MusafirOffRoadTire>(AssetDatabase.GUIDToAssetPath(guid));
                    var staging = new GameObject("Inactive Tire Probe");
                    staging.SetActive(false);
                    var test = Object.Instantiate(prefab, staging.transform);
                    var component = test.GetComponent<MusafirTerrainVehicleController>();
                    var data = new SerializedObject(component);
                    data.FindProperty("tire").objectReferenceValue = settings;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    staging.SetActive(true);
                    var hull = test.GetComponentsInChildren<MeshCollider>().First(collider => collider.convex);
                    Require(Mathf.Approximately(hull.transform.localScale.x, settings.width) &&
                        Mathf.Approximately(hull.transform.localScale.y, settings.radius), $"Tire {settings.name} did not update its physical dimensions.");
                    staging.SetActive(false);
                    Object.Destroy(staging);
                }
                Debug.Log("TEZZ Off-road all four tire choices applied their physical radius and width.");
            }

            void Start(int station) { driver.ResetAt(station); Physics.SyncTransforms(); Advance(65); }
            void Reset(Vector3 p, Quaternion? q = null)
            {
                car.ResetPose(p, q ?? Quaternion.identity);
                Physics.SyncTransforms();
            }
            void Advance(int frames) { for (int i = 0; i < frames; i++) Tick(); }
            void Tick()
            {
                car.Step(Dt);
                Physics.Simulate(Dt);
                car.SendMessage("LateUpdate");
                suspension.UpdatePose();
                Require(float.IsFinite(car.Body.position.y) && car.Body.position.y > -3, "Truck fell through the test course.");
            }
        }

        private static Transform[] ReadTransforms(SerializedProperty property, int count)
        {
            Require(property.arraySize == count, $"Expected {count} bindings in {property.displayName}.");
            var transforms = Enumerable.Range(0, count).Select(i =>
                (Transform)property.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            Require(transforms.All(part => part), $"Missing binding in {property.displayName}.");
            return transforms;
        }

        private static void Capture(MusafirTerrainVehicleController car, string flag, Vector3 offset)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, flag);
            if (at < 0 || at + 1 >= args.Length) return;
            var camera = Camera.main;
            camera.fieldOfView = 47;
            camera.transform.position = car.Body.position + offset;
            camera.transform.LookAt(car.Body.position + new Vector3(0,.75f,.15f));
            ShowcaseCapture.Capture(camera, args[at + 1]);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
