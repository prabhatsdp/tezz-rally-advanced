using System;
using Unity.Collections;
using UnityEngine;

namespace TezzRally
{
    [RequireComponent(typeof(Rigidbody)), DisallowMultipleComponent]
    public class MusafirBumpStopLabVehicleController : MonoBehaviour, IWheelGroundContactSource
    {
        public enum DriveMode { UsePreset, [InspectorName("4x4")] FourWheelDrive, [InspectorName("FWD")] FrontWheelDrive, [InspectorName("RWD")] RearWheelDrive }

        [Serializable]
        public sealed class Wheel
        {
            public Transform mount, visual;
            public Rigidbody axle;
            public bool front, driven = true;
        }

        private struct Contact
        {
            public float impulse, weight, peakImpulse;
            public Vector3 position, normal;
            public Collider ground;
        }

        private sealed class WheelState
        {
            public Vector3 hub, mount, bindMount;
            public Vector3 groundHeading, groundVelocity;
            public Quaternion visualOffset;
            public MeshCollider hull;
            public Contact pending, contact;
            public float load, angularSpeed, angle, lastAngle, spinStep, slip, torque, traction;
            public float unbrakedSpeed, brakeBudget, brakeCorrection, groundSpeed, sideSlip;
            public MusafirTerrainProfile surface;
            public MusafirSurfaceProfile hardSurface;
            public bool driven, braking, hasGripContact, bumpStopEngaged;
        }

        [Header("Vehicle and wheel rig")]
        [SerializeField] private MusafirVehiclePreset preset;
        [SerializeField] private bool useCustomTuning;
        [SerializeField] private MusafirVehicleTuning customTuning;
        [SerializeField] private DriveMode driveMode;
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private Wheel[] wheels = Array.Empty<Wheel>();
        [SerializeField, Tooltip("Physical width, radius, shoulder shape and terrain grip. Choose a tire before Play Mode.")]
        private MusafirOffRoadTire tire;
        [SerializeField, Tooltip("Width (X) and radius (Y) of the modeled tire in metres. Used as the baseline when a tire profile changes its size.")]
        private Vector2 authoredTireSize = new(.33f, .455f);
        [SerializeField, Range(0, 55), Tooltip("The front wheel angle allowed by the body and steering linkage.")]
        private float steeringLimit = 30;

        [Header("Tire Grip")]
        [SerializeField, Min(.05f), Tooltip("Scales straight-line traction at all four tires on every surface, in forward and reverse. 1 keeps the original grip. Higher helps the tires bite under acceleration and braking. Lower makes it easier to spin or skid. Sideways grip is tuned separately.")]
        private float forwardReverseGripMultiplier = 1f;

        [Header("Suspension Fit (cm)")]
        [SerializeField, Range(-20, 20), Tooltip("Moves the body relative to the wheels. Negative brings the arches closer to the tires. Positive raises the body. In Play Mode press R to apply all three suspension fit settings.")]
        private float rideHeightOffsetCm = -5;
        [SerializeField, Range(1, 24), Tooltip("Sets upward wheel travel independently of ride height. Increase it to give the suspension more room to absorb bumps. Check tire and axle clearance at full compression and steering. Press R in Play Mode to apply.")]
        private float compressionTravelCm = 12.5f;
        [SerializeField, Range(8, 28), Tooltip("How far a wheel can hang down from neutral. More helps the tire reach holes and ruts. Less keeps the wheel closer to the body when it lifts.")]
        private float droopTravelCm = 23.5f;

        [Header("Bump Stops")]
        [SerializeField, Min(0), Tooltip("How many centimetres of upward travel are left when the bump stop starts adding resistance. A larger number makes it begin earlier. Zero starts it at the travel limit.")]
        private float bumpStopStartCm = 4f;
        [SerializeField, Min(0), Tooltip("How fast bump stop resistance builds after it engages, in newtons per metre. Higher firms up the end of travel more quickly. Lower makes the end of travel softer. Zero disables the extra spring force.")]
        private float bumpStopStiffness = 155000f;

        [Header("Transfer case and differentials")]
        [SerializeField] private bool lowRange;
        [SerializeField, Min(1), Tooltip("Lower gearing trades speed for more pulling force. At 2.5 the speed ceiling is divided by 2.5 and wheel torque is multiplied by 2.5.")]
        private float lowRangeRatio = 2.5f;
        [SerializeField] private bool frontLocked;
        [SerializeField] private bool rearLocked;
        [SerializeField] private bool centerLocked;

        private WheelState[] state;
        private Rigidbody body;
        private Mesh tireMesh;
        private PhysicsMaterial tireContact;
        private MusafirVehicleTuning tuning;
        private float steering, lastSteering, steerInput, driveInput, brakeInput;
        private bool handbrake;
        private int drivenWheels;
        private float radius, width;
        private readonly Vector3[] axleRest = new Vector3[2];
        private readonly ConfigurableJoint[][] axleJoints = new ConfigurableJoint[2][];
        private readonly Vector3[][] jointCenters = new Vector3[2][];
        private float appliedCompression, appliedDroop;
        private bool poseInitialized;

        public float RideHeightOffset => Mathf.Clamp(rideHeightOffsetCm, -20, 20) * .01f;
        public float CompressionTravel => Mathf.Clamp(compressionTravelCm, 1, 24) * .01f;
        public float DroopTravel => Mathf.Clamp(droopTravelCm, 8, 28) * .01f;

        public Rigidbody Body => body;
        public MusafirVehiclePreset Preset => preset;
        public bool UsesCustomTuning => useCustomTuning;
        public float ForwardSpeed => body ? Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward) : 0;
        public float SteeringAngle => steering;
        internal float RenderSteeringAngle { get; private set; }
        public int WheelCount => wheels.Length;
        public int GroundedWheels { get; private set; }
        public string CurrentSurfaceName { get; private set; }
        public bool LowRange => lowRange;
        public bool FrontLocked => frontLocked;
        public bool RearLocked => rearLocked;
        public bool CenterLocked => centerLocked;
        public float RangeRatio => lowRange ? Mathf.Max(1, lowRangeRatio) : 1;
        public void ToggleRange() => lowRange = !lowRange;
        public void SetLocks(bool front, bool rear, bool center) => (frontLocked, rearLocked, centerLocked) = (front, rear, center);
        public float GetWheelRpm(int i) => state[i].angularSpeed * (30 / Mathf.PI);
        public float GetWheelSlip(int i) => state[i].slip;
        public float GetWheelSideSlip(int i) => state[i].sideSlip;
        public bool IsWheelBrakeLocked(int i) => state[i].braking && Mathf.Abs(state[i].angularSpeed) < .005f;
        public bool IsWheelOnBumpStop(int i) => state != null && state[i].bumpStopEngaged;
        public float GetWheelTorque(int i) => state[i].torque;
        public bool IsWheelGrounded(int i) => state[i].contact.ground;
        public Vector3 GetHub(int i) => wheels[i].axle.position + wheels[i].axle.rotation * state[i].hub;
        internal Transform GetAxleTransform(int i) => wheels[i].axle.transform;

        internal Pose GetRenderHubPose(int i)
        {
            var axle = GetAxleTransform(i);
            Quaternion steer = Quaternion.Euler(0, wheels[i].front ? RenderSteeringAngle : 0, 0);
            return new Pose(axle.TransformPoint(state[i].hub), axle.rotation * steer);
        }

        public float GetWheelTravel(int i) => Vector3.Dot(wheels[i].mount.position - GetHub(i), transform.up);
        public float Wheelbase => Mathf.Abs(Vector3.Dot(wheels[0].mount.position - wheels[2].mount.position, transform.forward));
        public float TrackWidth(bool front) => Vector3.Distance(wheels[front ? 0 : 2].mount.position, wheels[front ? 1 : 3].mount.position);

        public event Action<float> Stepped;
        public event Action PoseReset;

        public bool TryGetWheelGroundContact(int index, out WheelGroundContact contact)
        {
            contact = default;
            if (state == null || (uint)index >= state.Length) return false;
            var wheel = state[index];
            if (!wheel.hasGripContact || !wheel.contact.ground) return false;

            float peakSlip = wheel.surface ? wheel.surface.peakSlip : .14f;
            float peakSideSlip = wheel.surface ? wheel.surface.peakSideSlip : .19f;
            float slip = Mathf.Max(Mathf.Abs(wheel.slip) / Mathf.Max(.04f, peakSlip),
                Mathf.Abs(wheel.sideSlip) / Mathf.Max(.04f, peakSideSlip));
            contact = new WheelGroundContact(wheel.contact.ground, wheel.surface ? wheel.surface : (ScriptableObject)wheel.hardSurface,
                wheel.contact.position, wheel.contact.normal, wheel.groundHeading, wheel.groundVelocity,
                wheel.angularSpeed * radius, width, wheel.load, slip);
            return true;
        }

        public void Configure(MusafirVehiclePreset settings, LayerMask layers, Wheel[] rig, MusafirOffRoadTire tireSettings, DriveMode drive, float limit)
        {
            preset = settings;
            groundLayers = layers;
            wheels = rig;
            tire = tireSettings;
            driveMode = drive;
            steeringLimit = limit;
        }

        protected void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (!preset || wheels.Length != 4 || Array.Exists(wheels, w => w == null || !w.mount || !w.visual || !w.axle))
            {
                Debug.LogError("The off-road rig needs a tune and four wheels on front and rear axle bodies.", this);
                enabled = false;
                return;
            }

            radius = tire ? tire.radius : .455f;
            width = tire ? tire.width : .33f;
            tireMesh = MusafirTireHull.Create();
            tireMesh.name = "Off-road convex tire";
            if (tire)
            {
                var vertices = tireMesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                    if (Mathf.Abs(vertices[i].x) > .49f)
                    {
                        var point = vertices[i];
                        vertices[i] = new Vector3(point.x, point.y * tire.shoulderRadius / .91f, point.z * tire.shoulderRadius / .91f);
                    }
                tireMesh.vertices = vertices;
                tireMesh.RecalculateBounds();
            }
            tireContact = new PhysicsMaterial("Off-road tire contact")
            {
                staticFriction = 0, dynamicFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0, bounceCombine = PhysicsMaterialCombine.Minimum
            };
            state = new WheelState[4];
            ConfigureSuspensionBody(body);
            for (int i = 0; i < 2; i++)
            {
                var axle = wheels[i * 2].axle;
                axleRest[i] = transform.InverseTransformPoint(axle.position);
                ConfigureSuspensionBody(axle);
                axleJoints[i] = Array.FindAll(axle.GetComponents<ConfigurableJoint>(),
                    joint => joint.connectedBody == body && joint.yMotion == ConfigurableJointMotion.Limited);
                jointCenters[i] = Array.ConvertAll(axleJoints[i],
                    joint => transform.InverseTransformPoint(axle.transform.TransformPoint(joint.anchor)));
            }
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                var hull = new GameObject(w.mount.name + " Off-road Tire") { layer = gameObject.layer };
                hull.transform.SetParent(w.axle.transform, false);
                hull.transform.localPosition = w.axle.transform.InverseTransformPoint(w.mount.position);
                hull.transform.localScale = new Vector3(width, radius, radius);
                var collider = hull.AddComponent<MeshCollider>();
                collider.convex = true;
                collider.sharedMesh = tireMesh;
                collider.sharedMaterial = tireContact;
                collider.contactOffset = .006f;
                collider.providesContacts = true;
                Transform rim = Array.Find(w.visual.GetComponentsInChildren<Transform>(), part => part.name.Contains("_Rim_"));
                float visualWidth = width / Mathf.Max(.01f, authoredTireSize.x);
                float visualRadius = radius / Mathf.Max(.01f, authoredTireSize.y);
                var tireScale = new Vector3(visualWidth, visualRadius, visualRadius);
                w.visual.localScale = Vector3.Scale(w.visual.localScale, tireScale);
                if (rim)
                    rim.localScale = Vector3.Scale(rim.localScale, new Vector3(1 / tireScale.x, 1 / tireScale.y, 1 / tireScale.z));
                state[i] = new WheelState
                {
                    hub = hull.transform.localPosition, bindMount = transform.InverseTransformPoint(w.mount.position), hull = collider,
                    visualOffset = Quaternion.Inverse(transform.rotation) * w.visual.rotation
                };
                state[i].mount = state[i].bindMount;
            }
            Physics.ContactEvent += ReadContacts;
            RefreshTune();
        }

        private static void ConfigureSuspensionBody(Rigidbody part)
        {
            part.maxDepenetrationVelocity = 2.5f;
            // The light axles share contacts and travel constraints with the much heavier chassis.
            // Give those constraints more iterations to reduce overshoot at sharp steps.
            part.solverIterations = Mathf.Max(part.solverIterations, 24);
            part.solverVelocityIterations = Mathf.Max(part.solverVelocityIterations, 6);
        }

        protected void Start()
        {
            if (!poseInitialized)
                ResetPose(transform.position, transform.rotation);
        }

        protected void OnDestroy()
        {
            Physics.ContactEvent -= ReadContacts;
            if (state != null)
                foreach (var wheel in state)
                    if (wheel.hull) Destroy(wheel.hull.gameObject);
            if (tireMesh) Destroy(tireMesh);
            if (tireContact) Destroy(tireContact);
        }

        public void ApplyPreset(MusafirVehiclePreset value)
        {
            if (value) preset = value;
        }

        private void RefreshTune()
        {
            tuning = useCustomTuning ? customTuning : preset.ReadTuning();
            float sprungMass = Mathf.Max(50, tuning.mass - wheels[0].axle.mass - wheels[2].axle.mass);
            if (!Mathf.Approximately(body.mass, sprungMass)) body.mass = sprungMass;
            if (body.centerOfMass != tuning.centerOfMass) body.centerOfMass = tuning.centerOfMass;
            var selection = driveMode switch
            {
                DriveMode.FrontWheelDrive => MusafirVehiclePreset.DriveAxles.Front,
                DriveMode.RearWheelDrive => MusafirVehiclePreset.DriveAxles.Rear,
                DriveMode.FourWheelDrive => MusafirVehiclePreset.DriveAxles.All,
                _ => preset.driveAxles
            };
            drivenWheels = 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                state[i].driven = selection switch
                {
                    MusafirVehiclePreset.DriveAxles.Front => wheels[i].front,
                    MusafirVehiclePreset.DriveAxles.Rear => !wheels[i].front,
                    MusafirVehiclePreset.DriveAxles.All => true,
                    _ => wheels[i].driven
                };
                if (state[i].driven) drivenWheels++;
            }
        }

        public void SetDriverInput(float steer, float drive, float brake, bool parked = false)
        {
            steerInput = Mathf.Clamp(steer, -1, 1);
            driveInput = Mathf.Clamp(drive, -1, 1);
            brakeInput = Mathf.Clamp01(brake);
            handbrake = parked;
        }

        public void ResetPose(Vector3 position, Quaternion rotation)
        {
            if (state == null) return;
            poseInitialized = true;
            ApplySuspensionFit();
            SetDriverInput(0, 0, 0);
            steering = lastSteering = RenderSteeringAngle = 0;
            GroundedWheels = 0;
            CurrentSurfaceName = null;
            Teleport(body, position + rotation * Vector3.up * RideHeightOffset, rotation);
            for (int axle = 0; axle < 4; axle += 2)
            {
                Teleport(wheels[axle].axle, position + rotation * axleRest[axle / 2], rotation);
            }
            foreach (var wheel in state)
            {
                wheel.pending = wheel.contact = default;
                wheel.load = wheel.angularSpeed = wheel.angle = wheel.slip = wheel.traction = wheel.torque = 0;
                wheel.lastAngle = wheel.spinStep = 0;
                wheel.sideSlip = 0;
                wheel.braking = wheel.hasGripContact = wheel.bumpStopEngaged = false;
                wheel.surface = null;
                wheel.hull.transform.localRotation = Quaternion.identity;
            }
            ResetPowertrain();
            PoseReset?.Invoke();
        }

        private void ApplySuspensionFit()
        {
            appliedCompression = CompressionTravel;
            appliedDroop = DroopTravel;
            Vector3 axleOffset = Vector3.down * RideHeightOffset;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = state[i];
                wheel.mount = wheel.bindMount + axleOffset;
                wheels[i].mount.position = transform.TransformPoint(wheel.mount);
            }

            // Center a symmetric joint limit between the separate upward and downward endpoints.
            float midpoint = (appliedCompression - appliedDroop) * .5f;
            float halfSpan = (appliedCompression + appliedDroop) * .5f;
            float centerReserve = Mathf.Min(.02f, appliedCompression);
            for (int axle = 0; axle < axleJoints.Length; axle++)
                for (int j = 0; j < axleJoints[axle].Length; j++)
                {
                    var joint = axleJoints[axle][j];
                    joint.autoConfigureConnectedAnchor = false;
                    joint.connectedAnchor = jointCenters[axle][j] + axleOffset + Vector3.up * midpoint;
                    var limit = joint.linearLimit;
                    // Preserve the center joint's slightly shorter range from the original solid-axle rig.
                    bool center = joint.xMotion == ConfigurableJointMotion.Locked;
                    limit.limit = halfSpan - (center ? centerReserve : 0);
                    joint.linearLimit = limit;
                }
        }

        private static void Teleport(Rigidbody body, Vector3 position, Quaternion rotation)
        {
            body.transform.SetPositionAndRotation(position, rotation);
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
        }

        protected void FixedUpdate() => Step(Time.fixedDeltaTime);
        protected virtual void ResetPowertrain() { }
        protected virtual float SteeringLimitAtSpeed(MusafirVehicleTuning settings, float speed) => settings.lowSpeedSteer;
        protected float ClampToSteeringRig(float angle) => Mathf.Min(angle, steeringLimit);
        protected virtual (float speedLimit, float pull, float coastBrake) ResolvePowertrain(
            MusafirVehicleTuning settings, float throttle, float brake, bool parkBrake, float speed, float dt) =>
            (throttle < 0 ? settings.reverseSpeed : settings.forwardSpeed, 1, 0);

        protected virtual float ShapeMotorForce(float requestedForce, float fullForce, float mass, bool braking, float dt) =>
            requestedForce;

        protected bool TryGetGroundDriveMotion(out Vector3 heading, out Vector3 velocity)
        {
            Vector3 normal = Vector3.zero;
            foreach (var wheel in state)
                if (wheel.contact.ground && wheel.load >= 5)
                    normal += wheel.contact.normal * wheel.load;

            heading = normal.sqrMagnitude > 0
                ? Vector3.ProjectOnPlane(body.rotation * Vector3.forward, normal).normalized
                : Vector3.zero;
            velocity = Vector3.zero;
            if (heading == Vector3.zero) return false;

            // The suspension moves the chassis and axle bodies relative to one another.
            // Use their combined velocity to avoid treating suspension movement as acceleration.
            var front = wheels[0].axle;
            var rear = wheels[2].axle;
            velocity = (body.linearVelocity * body.mass + front.linearVelocity * front.mass + rear.linearVelocity * rear.mass) /
                (body.mass + front.mass + rear.mass);
            return true;
        }

        protected float FastestDrivenTireSpeed()
        {
            float speed = 0;
            foreach (var w in state)
                if (w.driven) speed = Mathf.Max(speed, Mathf.Abs(w.angularSpeed) * radius);
            return speed;
        }

        public void Step(float dt)
        {
            if (state == null || dt <= 0) return;
            RefreshTune();
            float speed = ForwardSpeed;
            lastSteering = steering;
            steering = Mathf.MoveTowards(steering, ClampToSteeringRig(SteeringLimitAtSpeed(tuning, speed)) * steerInput,
                tuning.steeringResponse * 100 * dt);
            var (limit, gain, coastBrake) = ResolvePowertrain(tuning, driveInput, brakeInput, handbrake, speed, dt);
            limit = Mathf.Max(.2f, limit / RangeRatio);
            if (tuning.downforceAt100Kph > 0 && (body.rotation * Vector3.up).y > .35f)
                body.AddForce(-Vector3.up * (tuning.downforceAt100Kph * Mathf.Pow(speed * .036f, 2)));

            GroundedWheels = 0;
            CurrentSurfaceName = null;
            float strongest = 0;
            for (int i = 0; i < state.Length; i++)
            {
                WheelState w = state[i];
                w.hull.transform.localRotation = Quaternion.Euler(0, wheels[i].front ? steering : 0, 0);
                w.contact = w.pending;
                w.pending = default;
                if (w.contact.ground)
                {
                    GroundedWheels++;
                    w.contact.position /= w.contact.weight;
                    w.contact.normal.Normalize();
                    w.surface = w.contact.ground.GetComponent<MusafirTerrainSurface>()?.Profile;
                    w.hardSurface = w.contact.ground.GetComponent<MusafirSurface>()?.Profile;
                    var fallback = w.hardSurface;
                    float measured = Mathf.Min(w.contact.impulse / dt, tuning.mass * Physics.gravity.magnitude * .75f);
                    w.load = Mathf.Lerp(w.load, measured, .5f);
                    if (w.load > strongest)
                    {
                        strongest = w.load;
                        CurrentSurfaceName = w.surface ? w.surface.displayName : fallback ? fallback.surfaceName : "Ground";
                    }
                    w.traction = w.load * ForwardGrip(w) * TireGrip(w.surface) * radius;
                }
                else
                {
                    w.surface = null;
                    w.hardSurface = null;
                    w.load = w.traction = 0;
                }
                ApplySuspension(i, dt);
            }

            float driveGain = gain * RangeRatio;
            float fullForce = tuning.driveForce * driveGain;
            float speedFade = 1 - Mathf.InverseLerp(limit * .70f, limit, speed * Mathf.Sign(driveInput));
            float requestedForce = tuning.driveForce * driveInput * driveGain * speedFade;
            float motorForce = ShapeMotorForce(requestedForce, fullForce, tuning.mass, brakeInput > 0 || handbrake, dt);
            DistributeTorque(motorForce * radius);
            float inertia = Mathf.Max(.05f, tuning.wheelInertia);
            for (int i = 0; i < state.Length; i++)
            {
                var w = state[i];
                float wheelCap = 1 - Mathf.InverseLerp(limit * .70f, limit, w.angularSpeed * radius * Mathf.Sign(driveInput));
                w.unbrakedSpeed = w.angularSpeed * Mathf.Exp(-tuning.wheelSpinDrag * dt) + w.torque * wheelCap / inertia * dt;
                float serviceBias = wheels[i].front ? tuning.frontBrakeBias : 1 - tuning.frontBrakeBias;
                float brake = brakeInput * tuning.brakeForce * serviceBias * .5f;
                if (handbrake && !wheels[i].front) brake += tuning.handbrakeForce * .5f;
                w.braking = brake > 0;
                if (w.driven) brake += coastBrake / Mathf.Max(1, drivenWheels);
                if (w.contact.ground)
                {
                    var old = w.hardSurface;
                    float drag = w.surface ? w.surface.rollingResistance + w.surface.spinDrag * Mathf.Clamp01(Mathf.Abs(w.slip)) :
                        old ? old.rollingResistance : .02f;
                    brake += w.load * drag * (tire ? tire.softGroundDrag : 1);
                }
                w.brakeBudget = brake * radius / inertia * dt;
            }
            // Predict wheel speed for the contact forces, then spend the same brake budget on the
            // combined motor and road torque. The prediction does not consume a second brake impulse.
            ResolveWheelSpeeds();
            for (int i = 0; i < state.Length; i++) ApplyGrip(i, inertia, dt);
            ResolveWheelSpeeds();
            foreach (var w in state)
            {
                w.slip = w.hasGripContact ? LongitudinalSlip(w, w.angularSpeed, radius) : 0;
                w.lastAngle = w.angle;
                w.spinStep = w.angularSpeed * Mathf.Rad2Deg * dt;
                w.angle = Mathf.Repeat(w.lastAngle + w.spinStep, 360);
            }
            Stepped?.Invoke(dt);
        }

        private void ResolveWheelSpeeds()
        {
            bool coupled = frontLocked || rearLocked || (centerLocked && drivenWheels == 4);
            foreach (var wheel in state)
            {
                wheel.angularSpeed = wheel.unbrakedSpeed;
                wheel.brakeCorrection = 0;
            }

            // The lock constraints share angular momentum. Revising the accumulated brake impulse
            // after each projection lets coupled wheels share braking without exceeding their budgets.
            int passes = coupled ? 24 : 1;
            for (int pass = 0; pass < passes; pass++)
            {
                if (coupled) CoupleLockedWheels();
                foreach (var wheel in state)
                {
                    float correction = Mathf.Clamp(wheel.brakeCorrection - wheel.angularSpeed,
                        -wheel.brakeBudget, wheel.brakeBudget);
                    wheel.angularSpeed += correction - wheel.brakeCorrection;
                    wheel.brakeCorrection = correction;
                }
            }
            if (coupled) CoupleLockedWheels();
        }

        private float TireGrip(MusafirTerrainProfile surface) => tire ? tire.Grip(surface ? surface.kind : MusafirTerrainProfile.SurfaceKind.Hard) : 1;

        private float ForwardGrip(WheelState w)
        {
            float surfaceGrip = w.surface ? w.surface.forwardGrip : w.hardSurface ? w.hardSurface.forwardGrip : 1;
            return surfaceGrip * Mathf.Max(.05f, forwardReverseGripMultiplier);
        }

        private void ApplySuspension(int i, float dt)
        {
            var w = wheels[i];
            Vector3 axis = body.rotation * Vector3.up;
            Vector3 hub = GetHub(i);
            Vector3 chassisPoint = body.position + body.rotation * state[i].mount;
            float compression = Vector3.Dot(hub - chassisPoint, axis);
            float rate = Vector3.Dot(w.axle.GetPointVelocity(hub) - body.GetPointVelocity(chassisPoint), axis);
            float staticWeight = body.mass * Physics.gravity.magnitude * (w.front ? tuning.frontWeight : 1 - tuning.frontWeight) * .5f;
            float damping = rate > 0 ? tuning.compressionDamping : tuning.reboundDamping;
            // Both corners act on each light axle, and all four act on the chassis.
            // Step the damping implicitly to avoid reversing suspension velocity at high damping.
            float inverseCornerMass = 2 / w.axle.mass + state.Length / body.mass;
            damping /= 1 + damping * inverseCornerMass * dt;
            float push = staticWeight + compression * tuning.springRate + rate * damping;
            float bumpStopStart = Mathf.Clamp(appliedCompression - bumpStopStartCm * .01f, 0, appliedCompression);
            float bumpStopForce = Mathf.Max(0, compression - bumpStopStart) * Mathf.Max(0, bumpStopStiffness);
            state[i].bumpStopEngaged = bumpStopForce > 0;
            push += bumpStopForce;
            push -= Mathf.Max(0, -compression - Mathf.Max(.01f, appliedDroop - .065f)) * 95000;
            Vector3 force = axis * Mathf.Clamp(push, -14000, 25000);
            w.axle.AddForceAtPosition(-force, hub);
            body.AddForceAtPosition(force, chassisPoint);
        }

        private void DistributeTorque(float motor)
        {
            float request = Mathf.Abs(motor);
            float direction = Mathf.Sign(motor);
            for (int i = 0; i < state.Length; i++) state[i].torque = 0;
            bool front = state[0].driven || state[1].driven;
            bool rear = state[2].driven || state[3].driven;
            float frontRequest = front ? request : 0;
            float rearRequest = rear ? request : 0;
            if (front && rear)
            {
                if (centerLocked)
                {
                    float frontBudget = AxleBudget(0, frontLocked);
                    float rearBudget = AxleBudget(2, rearLocked);
                    float ratio = (frontBudget + 1) / (frontBudget + rearBudget + 2);
                    frontRequest *= ratio;
                    rearRequest *= 1 - ratio;
                }
                else
                {
                    frontRequest = rearRequest = request * .5f;
                }
            }
            SetAxleTorque(0, frontRequest);
            SetAxleTorque(2, rearRequest);

            float AxleBudget(int i, bool locked) => locked ? state[i].traction + state[i + 1].traction :
                2 * Mathf.Min(state[i].traction, state[i + 1].traction);

            void SetAxleTorque(int i, float requested)
            {
                var left = state[i];
                var right = state[i + 1];
                if (!left.driven && !right.driven) return;
                if (!left.driven || !right.driven)
                {
                    (left.driven ? left : right).torque = requested * direction;
                    return;
                }
                // Contact grip limits the force reaching the road. Torque beyond grip spins a wheel.
                left.torque = right.torque = requested * direction * .5f;
            }
        }

        private void CoupleLockedWheels()
        {
            // The wheels on a locked axle share one speed. Averaging conserves angular momentum for the matched tires.
            if (frontLocked) LockPair(0);
            if (rearLocked) LockPair(2);
            if (centerLocked && drivenWheels == 4)
            {
                float correction = (state[0].angularSpeed + state[1].angularSpeed - state[2].angularSpeed - state[3].angularSpeed) * .25f;
                state[0].angularSpeed -= correction;
                state[1].angularSpeed -= correction;
                state[2].angularSpeed += correction;
                state[3].angularSpeed += correction;
            }
            void LockPair(int i)
            {
                if (!state[i].driven || !state[i + 1].driven) return;
                float sharedSpeed = (state[i].angularSpeed + state[i + 1].angularSpeed) * .5f;
                state[i].angularSpeed = state[i + 1].angularSpeed = sharedSpeed;
            }
        }

        private void ApplyGrip(int i, float inertia, float dt)
        {
            var w = state[i];
            w.hasGripContact = false;
            w.sideSlip = 0;
            if (!w.contact.ground || w.load < 5) return;
            var axle = wheels[i].axle;
            var old = w.hardSurface;
            var surface = w.surface;
            Vector3 normal = w.contact.normal;
            Vector3 forward = axle.rotation * Quaternion.Euler(0, wheels[i].front ? steering : 0, 0) * Vector3.forward;
            Vector3 heading = Vector3.ProjectOnPlane(forward, normal);
            if (heading.sqrMagnitude < .001f) return;
            heading.Normalize();
            Vector3 sideways = Vector3.Cross(normal, heading);
            Vector3 velocity = axle.GetPointVelocity(w.contact.position);
            if (w.contact.ground.attachedRigidbody) velocity -= w.contact.ground.attachedRigidbody.GetPointVelocity(w.contact.position);
            float along = Vector3.Dot(velocity, heading);
            float side = Vector3.Dot(velocity, sideways);
            float slipSpeed = w.angularSpeed * radius - along;
            w.hasGripContact = true;
            w.groundHeading = heading;
            w.groundVelocity = heading * along + sideways * side;
            w.groundSpeed = along;
            w.sideSlip = side / Mathf.Max(1.2f, Mathf.Abs(along));
            float grip = TireGrip(surface);
            float fx = w.load * grip * ForwardGrip(w);
            float fy = w.load * grip * (surface ? surface.sidewaysGrip : old ? old.sidewaysGrip : 1);
            if (handbrake && !wheels[i].front) fy *= tuning.handbrakeSideGrip;
            float sliding = surface ? surface.slidingGrip : .75f;
            var combined = Vector2.ClampMagnitude(new Vector2(
                GripCurve(LongitudinalSlip(w, w.angularSpeed, radius), surface ? surface.peakSlip : .14f, sliding),
                -GripCurve(w.sideSlip, surface ? surface.peakSideSlip : .19f, sliding)), 1);
            // Limit each step's correction so it cannot reverse the tire slip at low speed.
            float longLimit = Mathf.Abs(slipSpeed) / (dt * (radius * radius / inertia + 4 / tuning.mass));
            float sideLimit = Mathf.Abs(side) * tuning.mass * .23f / dt;
            float longitudinalForce = Mathf.Clamp(combined.x * fx, -longLimit, longLimit);
            float lateralForce = Mathf.Clamp(combined.y * fy, -sideLimit, sideLimit);
            axle.AddForceAtPosition(heading * longitudinalForce + sideways * lateralForce, w.contact.position);
            w.unbrakedSpeed -= longitudinalForce * radius / inertia * dt;
        }

        private static float LongitudinalSlip(WheelState wheel, float angularSpeed, float radius) =>
            (angularSpeed * radius - wheel.groundSpeed) / Mathf.Max(1.2f, Mathf.Abs(wheel.groundSpeed));

        private static float GripCurve(float slip, float peak, float residual)
        {
            float normalized = Mathf.Abs(slip) / Mathf.Max(.04f, peak);
            float strength = normalized < 1 ? Mathf.Sin(normalized * Mathf.PI * .5f) : Mathf.Lerp(1, residual, Mathf.InverseLerp(1, 4, normalized));
            return strength * Mathf.Sign(slip);
        }

        private void ReadContacts(PhysicsScene scene, NativeArray<ContactPairHeader>.ReadOnly headers)
        {
            if (!isActiveAndEnabled || !scene.Equals(gameObject.scene.GetPhysicsScene())) return;
            Vector3 up = body.rotation * Vector3.up;
            if (up.y < .30f) return;
            foreach (var header in headers)
            {
                bool own = header.body == wheels[0].axle || header.body == wheels[2].axle;
                if (!own && header.otherBody != wheels[0].axle && header.otherBody != wheels[2].axle) continue;
                for (int i = 0; i < header.pairCount; i++)
                {
                    var pair = header.GetContactPair(i);
                    var source = own ? pair.collider : pair.otherCollider;
                    var ground = own ? pair.otherCollider : pair.collider;
                    if (!ground || (groundLayers.value & (1 << ground.gameObject.layer)) == 0) continue;
                    int wheel = Array.FindIndex(state, w => w.hull == source);
                    if (wheel < 0) continue;
                    Accumulate(wheel, own, pair, ground, up);
                }
            }
        }

        private void Accumulate(int wheel, bool own, ContactPair pair, Collider ground, Vector3 up)
        {
            ref Contact sum = ref state[wheel].pending;
            Vector3 hub = GetHub(wheel);
            for (int j = 0; j < pair.contactCount; j++)
            {
                var point = pair.GetContactPoint(j);
                Vector3 normal = own ? point.normal : -point.normal;
                if (Vector3.Dot(normal, up) < tuning.minimumGroundDot || Vector3.Dot(hub - point.position, up) < radius * .20f) continue;
                float impulse = Mathf.Abs(Vector3.Dot(point.impulse, normal));
                float weight = Mathf.Max(.001f, impulse);
                if (impulse > sum.peakImpulse || !sum.ground)
                {
                    sum.ground = ground;
                    sum.peakImpulse = impulse;
                }
                sum.impulse += impulse;
                sum.weight += weight;
                sum.position += point.position * weight;
                sum.normal += normal * weight;
            }
        }

        protected void LateUpdate()
        {
            if (state == null) return;
            // Match the phase of the interpolated axle pose when drawing steering and tire spin.
            float blend = body.interpolation == RigidbodyInterpolation.Interpolate
                ? Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime))
                : 1;
            RenderSteeringAngle = Mathf.Lerp(lastSteering, steering, blend);
            for (int i = 0; i < state.Length; i++)
            {
                var w = wheels[i];
                var s = state[i];
                Pose hub = GetRenderHubPose(i);
                Quaternion spin = Quaternion.Euler(s.lastAngle + s.spinStep * blend, 0, 0);
                w.visual.SetPositionAndRotation(hub.position, hub.rotation * spin * s.visualOffset);
            }
        }
    }
}
