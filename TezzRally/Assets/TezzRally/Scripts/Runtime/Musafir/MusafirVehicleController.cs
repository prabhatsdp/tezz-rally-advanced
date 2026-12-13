using System;
using UnityEngine;

namespace TezzRally
{
    [RequireComponent(typeof(Rigidbody)), DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Musafir Vehicle Controller")]
    public class MusafirVehicleController : MonoBehaviour
    {
        private const float QueryMargin = .018f;
        private const float Arc = .7071068f;

        public enum DriveMode
        {
            [InspectorName("Use Preset")] UsePreset,
            [InspectorName("4x4")] FourWheelDrive,
            [InspectorName("FWD")] FrontWheelDrive,
            [InspectorName("RWD")] RearWheelDrive
        }

        [Serializable]
        public sealed class Wheel
        {
            public Transform mount;
            public Transform visual;
            [Min(.05f)] public float radius = .455f;
            [Min(.02f)] public float width = .33f;
            [Min(0), Tooltip("Maximum upward wheel travel in metres. Zero uses the preset's travel.")]
            public float compressionLimit;
            public bool steering;
            public bool driven = true;
        }

        private sealed class WheelState
        {
            public float travel;
            public float angle;
            public float angularSpeed;
            public bool grounded;
            public MusafirSurfaceProfile surface;
            public Collider collider;
            public Transform contactHull;
            public MeshCollider hullCollider;
            public Quaternion visualOffset;
            public Vector3 mount;
            public bool front;
            public bool driven;
        }

        [SerializeField] private MusafirVehiclePreset preset;
        [SerializeField] private bool useCustomTuning;
        [SerializeField] private MusafirVehicleTuning customTuning;
        [SerializeField, Tooltip("Overrides the drive layout for this vehicle. Use Preset follows the selected preset.")]
        private DriveMode driveMode;
        [SerializeField] private MusafirSurfaceProfile defaultSurface;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Tooltip("Sample more of the leading and trailing tread to pick up sharp ledges and rock edges earlier.")]
        private bool detailedTreadSweep;
        [SerializeField, Range(0, 55), Tooltip("Maximum steering angle allowed by this rig. Zero uses the preset's steering angles.")]
        private float steeringLimit;
        [SerializeField] private Wheel[] wheels = Array.Empty<Wheel>();

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private Collider[] clearanceHits;
        private WheelState[] state;
        private Rigidbody body;
        private Mesh contactMesh;
        private PhysicsMaterial contactMaterial;
        private int frontWheels, rearWheels, drivenWheels;
        private MusafirVehicleTuning tuning;
        private MusafirVehiclePreset.DriveAxles appliedDriveAxles;
        private float steerInput, driveInput, brakeInput, steering;
        private bool handbrake;

        public int GroundedWheels { get; private set; }
        public int DrivenWheelCount => drivenWheels;
        public MusafirSurfaceProfile CurrentSurface { get; private set; }
        public float ForwardSpeed => body ? Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward) : 0;
        public float SteeringAngle => steering;
        public Rigidbody Body => body;
        public MusafirVehiclePreset Preset => preset;
        public bool UsesCustomTuning => useCustomTuning;
        public int WheelCount => wheels.Length;
        public float GetWheelRpm(int index) => state == null ? 0 : state[index].angularSpeed * (60 / (2 * Mathf.PI));
        public float GetWheelTravel(int index) => state == null ? 0 : state[index].travel;
        public bool IsWheelGrounded(int index) => state != null && state[index].grounded;
        public MusafirVehiclePreset.DriveAxles EffectiveDriveAxles => driveMode switch
        {
            DriveMode.FourWheelDrive => MusafirVehiclePreset.DriveAxles.All,
            DriveMode.FrontWheelDrive => MusafirVehiclePreset.DriveAxles.Front,
            DriveMode.RearWheelDrive => MusafirVehiclePreset.DriveAxles.Rear,
            _ => preset ? preset.driveAxles : MusafirVehiclePreset.DriveAxles.AsRigged
        };

        public bool IsTouching(Collider surface)
        {
            if (!surface || state == null)
                return false;
            foreach (var wheel in state)
                if (wheel.collider == surface)
                    return true;
            return false;
        }

        public void Configure(MusafirVehiclePreset settings, MusafirSurfaceProfile fallback, LayerMask layers, Wheel[] rig,
                              float maximumSteering = 0)
        {
            preset = settings;
            defaultSurface = fallback;
            groundLayers = layers;
            steeringLimit = maximumSteering;
            wheels = rig;
        }

        protected void Awake()
        {
            body = GetComponent<Rigidbody>();
            if ((!preset && !useCustomTuning) || wheels.Length == 0)
            {
                Debug.LogError("Musafir needs a vehicle tune and a wheel rig.", this);
                enabled = false;
                return;
            }

            state = new WheelState[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                if (!wheel.mount || !wheel.visual)
                {
                    Debug.LogError($"Musafir wheel {i} needs a mount and an independent visual pivot.", this);
                    state = null;
                    enabled = false;
                    return;
                }

                Vector3 localMount = transform.InverseTransformPoint(wheel.mount.position);
                bool isFront = localMount.z >= 0;
                if (isFront)
                    frontWheels++;
                else
                    rearWheels++;
                state[i] = new WheelState
                {
                    visualOffset = Quaternion.Inverse(transform.rotation) * wheel.visual.rotation,
                    mount = localMount,
                    front = isFront
                };
            }

            RefreshTuning();
            ApplyDriveMode();
            if (StableRolloverContact)
                clearanceHits = new Collider[16];
            CreateContactHulls();
        }

        protected virtual bool StableRolloverContact => false;

        private void CreateContactHulls()
        {
            contactMesh = MusafirTireHull.Create();
            contactMaterial = new PhysicsMaterial("Musafir Tire Contact")
            {
                staticFriction = 0,
                dynamicFriction = 0,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            // Speculative CCD includes rotation and supports the convex members of this compound body.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                var hull = new GameObject($"{wheel.mount.name} Tire Contact") { layer = gameObject.layer };
                hull.transform.SetParent(transform, false);
                hull.transform.localScale = new Vector3(wheel.width, wheel.radius, wheel.radius);
                state[i].contactHull = hull.transform;
                PositionHull(wheel, state[i], Quaternion.identity, 1);
                var collider = hull.AddComponent<MeshCollider>();
                state[i].hullCollider = collider;
                collider.convex = true;
                collider.sharedMesh = contactMesh;
                collider.sharedMaterial = contactMaterial;
                collider.contactOffset = .006f;
            }
        }

        protected void OnDestroy()
        {
            if (state != null)
                foreach (var wheel in state)
                    if (wheel.contactHull)
                        Destroy(wheel.contactHull.gameObject);
            if (contactMesh)
                Destroy(contactMesh);
            if (contactMaterial)
                Destroy(contactMaterial);
        }

        private float BumpTravel(Wheel wheel) => wheel.compressionLimit > 0
            ? Mathf.Min(tuning.bumpTravel, wheel.compressionLimit) : tuning.bumpTravel;

        private void PositionHull(Wheel wheel, WheelState current, Quaternion yaw, float upright)
        {
            // Let swept suspension carry the car when upright. The solid tire acts as a bump stop.
            // As the car tips onto a sidewall, bring the hull down to the rendered tire position.
            float bump = -BumpTravel(wheel);
            float travel = StableRolloverContact ? bump : Mathf.Lerp(current.travel, bump, Mathf.InverseLerp(.40f, .86f, upright));
            Vector3 position = current.mount - Vector3.up * travel;
            var hull = current.contactHull;
            if (hull.localPosition != position || hull.localRotation != yaw)
                hull.SetLocalPositionAndRotation(position, yaw);
        }

        public void ApplyPreset(MusafirVehiclePreset settings)
        {
            if (!settings)
                return;
            preset = settings;
            if (state == null)
                return;

            RefreshTuning();
            ApplyDriveMode();
        }

        private void RefreshTuning()
        {
            tuning = useCustomTuning ? customTuning : preset.ReadTuning();
            if (body.mass != tuning.mass)
                body.mass = tuning.mass;
            if (body.centerOfMass != tuning.centerOfMass)
                body.centerOfMass = tuning.centerOfMass;
        }

        private void ApplyDriveMode()
        {
            appliedDriveAxles = EffectiveDriveAxles;
            drivenWheels = 0;
            for (int i = 0; i < state.Length; i++)
            {
                var current = state[i];
                current.driven = appliedDriveAxles switch
                {
                    MusafirVehiclePreset.DriveAxles.Front => current.front,
                    MusafirVehiclePreset.DriveAxles.Rear => !current.front,
                    MusafirVehiclePreset.DriveAxles.All => true,
                    _ => wheels[i].driven
                };
                if (current.driven)
                    drivenWheels++;
            }
        }

        public void SetDriverInput(float steer, float drive, float brake, bool parkBrake = false)
        {
            steerInput = Mathf.Clamp(steer, -1, 1);
            driveInput = Mathf.Clamp(drive, -1, 1);
            brakeInput = Mathf.Clamp01(brake);
            handbrake = parkBrake;
        }

        public void ResetPose(Vector3 position, Quaternion rotation)
        {
            SetDriverInput(0, 0, 0);
            steering = 0;
            GroundedWheels = 0;
            CurrentSurface = null;
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            for (int i = 0; i < state.Length; i++)
            {
                var wheel = state[i];
                wheel.travel = 0;
                wheel.angle = 0;
                wheel.angularSpeed = 0;
                wheel.grounded = false;
                wheel.surface = null;
                wheel.collider = null;
                PositionHull(wheels[i], wheel, Quaternion.identity, (rotation * Vector3.up).y);
            }
            ResetPowertrain();
        }

        protected void FixedUpdate() => Step(Time.fixedDeltaTime);

        protected virtual void ResetPowertrain() { }

        protected virtual float SteeringLimitAtSpeed(MusafirVehicleTuning settings, float speed) =>
            Mathf.Lerp(settings.lowSpeedSteer, settings.highSpeedSteer,
                Mathf.InverseLerp(0, settings.fullSteeringReductionSpeed, Mathf.Abs(speed)));

        protected float ClampToSteeringRig(float angle) => steeringLimit > 0 ? Mathf.Min(angle, steeringLimit) : angle;

        protected virtual (float speedLimit, float pull, float coastBrake) ResolvePowertrain(
            MusafirVehicleTuning settings, float throttle, float brake, bool parkBrake, float speed, float deltaTime) =>
            (throttle < 0 ? settings.reverseSpeed : settings.forwardSpeed, 1, 0);

        protected float FastestDrivenTireSpeed()
        {
            float speed = 0;
            for (int i = 0; i < state.Length; i++)
                if (state[i].driven)
                    speed = Mathf.Max(speed, Mathf.Abs(state[i].angularSpeed) * wheels[i].radius);
            return speed;
        }

        // This is also the entry point used by the fixed-step course validation.
        public void Step(float deltaTime)
        {
            if (state == null || (!preset && !useCustomTuning) || deltaTime <= 0)
                return;
            RefreshTuning();
            if (appliedDriveAxles != EffectiveDriveAxles)
                ApplyDriveMode();

            GroundedWheels = 0;
            CurrentSurface = null;
            float highestLoad = 0;
            float speed = ForwardSpeed;
            float steeringAngle = ClampToSteeringRig(SteeringLimitAtSpeed(tuning, speed));
            steering = Mathf.MoveTowards(steering, steeringAngle * steerInput, 100 * tuning.steeringResponse * deltaTime);
            Quaternion rotation = body.rotation;
            Vector3 up = rotation * Vector3.up;
            float support = StableRolloverContact ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .69f, up.y)) : 1;
            if (tuning.downforceAt100Kph > 0)
            {
                float relativeSpeed = speed * .036f;
                body.AddForce(-up * (tuning.downforceAt100Kph * relativeSpeed * relativeSpeed));
            }

            var (speedLimit, pull, coastBrake) = ResolvePowertrain(tuning, driveInput, brakeInput, handbrake, speed, deltaTime);
            float sharedDrive = DriveForceAtSpeed(speed, speedLimit) * pull;
            float spinRetention = Mathf.Exp(-tuning.wheelSpinDrag * deltaTime);
            float spinScale = deltaTime / Mathf.Max(.01f, tuning.wheelInertia);

            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                var current = state[i];
                float wheelBrake = WheelBrakeForce(current.front);
                if (current.driven)
                    wheelBrake += coastBrake / Mathf.Max(1, drivenWheels);
                float motor = current.driven ? DriveForceAtSpeed(current.angularSpeed * wheel.radius, speedLimit) * pull : 0;
                float torqueResponse = wheel.radius * spinScale;
                current.angularSpeed = current.angularSpeed * spinRetention + motor * torqueResponse;
                Vector3 mount = body.position + rotation * current.mount;
                Quaternion yaw = Quaternion.AngleAxis(wheel.steering ? steering : 0, Vector3.up);
                Vector3 heading = rotation * yaw * Vector3.forward;
                RaycastHit hit = default;
                current.grounded = support > 0 && Sweep(wheel, mount, up, heading, out hit);
                if (!current.grounded)
                {
                    // Preserve the last suspension position when the sweep misses during an impact.
                    current.travel = Mathf.MoveTowards(current.travel, tuning.droopTravel, tuning.airborneExtensionSpeed * deltaTime);
                    PositionHull(wheel, current, yaw, up.y);
                    current.surface = null;
                    current.collider = null;
                }
                else
                {
                    GroundedWheels++;
                    current.collider = hit.collider;
                    current.travel = TravelFromHit(wheel, hit);
                    PositionHull(wheel, current, yaw, up.y);
                    current.surface = hit.collider.TryGetComponent<MusafirSurface>(out var surface) && surface.Profile
                        ? surface.Profile : defaultSurface;
                    float load = ApplyContact(wheel.radius, current, hit, heading, sharedDrive, wheelBrake,
                        torqueResponse, support, deltaTime);
                    if (load > highestLoad)
                    {
                        highestLoad = load;
                        CurrentSurface = current.surface;
                    }
                }

                current.angularSpeed = Mathf.MoveTowards(current.angularSpeed, 0,
                    wheelBrake * torqueResponse);
                current.angle = Mathf.Repeat(current.angle + current.angularSpeed * Mathf.Rad2Deg * deltaTime, 360);
            }
        }

        private float DriveForceAtSpeed(float speed, float limit)
        {
            float power = 1 - Mathf.InverseLerp(limit * .70f, limit, speed * Mathf.Sign(driveInput));
            return tuning.driveForce * driveInput * power / Mathf.Max(1, drivenWheels);
        }

        private float WheelBrakeForce(bool front)
        {
            float bias = front ? tuning.frontBrakeBias : 1 - tuning.frontBrakeBias;
            int count = front ? frontWheels : rearWheels;
            float force = brakeInput * tuning.brakeForce * bias;
            if (handbrake && !front)
                force += tuning.handbrakeForce;
            return force / Mathf.Max(1, count);
        }

        private float TravelFromHit(Wheel wheel, RaycastHit hit) => Mathf.Clamp(
            hit.distance - BumpTravel(wheel) - QueryMargin - wheel.radius, -BumpTravel(wheel), tuning.droopTravel);

        private bool Sweep(Wheel wheel, Vector3 mount, Vector3 up, Vector3 heading, out RaycastHit contact)
        {
            // Sweeps follow the tread and its shoulders as the wheel steers and the chassis rolls.
            Vector3 axle = Vector3.Cross(up, heading);
            float probe = Mathf.Min(wheel.width * .43f, wheel.radius * .4f);
            float halfSpan = wheel.width * .5f - probe;
            float arcRadius = wheel.radius - probe;
            // Start above full compression so a probe can still register ground during a deep landing.
            float startAboveMount = BumpTravel(wheel) + QueryMargin + wheel.radius;
            Vector3 start = mount + up * startAboveMount;
            float distance = startAboveMount + tuning.droopTravel;
            RaycastHit contactFound = default;
            float nearest = float.PositiveInfinity;
            Test(start - up * arcRadius, probe, halfSpan);
            Vector3 shoulder = start - up * (arcRadius * Arc);
            Test(shoulder + heading * (arcRadius * Arc), probe, halfSpan);
            Test(shoulder - heading * (arcRadius * Arc), probe, halfSpan);
            if (detailedTreadSweep)
            {
                TestTreadPair(.5f, .8660254f); // 30 degrees from bottom center.
                TestTreadPair(.8660254f, .5f); // 60 degrees.
                TestTreadPair(.9659258f, .2588190f); // 75 degrees.
            }
            // Sample the side of the tread separately. A wide, round capsule misses this edge when tilted.
            float edgeRadius = Mathf.Min(wheel.width * .07f, wheel.radius * .09f);
            Vector3 edge = start - up * (wheel.radius * .96f - edgeRadius);
            Vector3 edgeOffset = axle * (wheel.width * .5f - edgeRadius);
            Test(edge - edgeOffset, edgeRadius, 0);
            Test(edge + edgeOffset, edgeRadius, 0);
            contact = contactFound;
            return nearest < float.PositiveInfinity;

            void TestTreadPair(float along, float down)
            {
                Vector3 middle = start - up * (arcRadius * down);
                Vector3 offset = heading * (arcRadius * along);
                Test(middle + offset, probe, halfSpan);
                Test(middle - offset, probe, halfSpan);
            }

            void Test(Vector3 center, float radius, float halfWidth)
            {
                int count = halfWidth > 0
                    ? Physics.CapsuleCastNonAlloc(center - axle * halfWidth, center + axle * halfWidth,
                        radius, -up, hits, distance, groundLayers, QueryTriggerInteraction.Ignore)
                    : Physics.SphereCastNonAlloc(center, radius, -up, hits, distance, groundLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var hit = hits[i];
                    if (hit.rigidbody == body || hit.distance >= nearest ||
                        Vector3.Dot(hit.normal, up) < tuning.minimumGroundDot)
                        continue;
                    nearest = hit.distance;
                    contactFound = hit;
                }
            }
        }

        private float ApplyContact(float radius, WheelState current, RaycastHit hit, Vector3 heading,
                                   float sharedDrive, float wheelBrake, float torqueResponse, float support, float dt)
        {
            Vector3 normal = hit.normal;
            Vector3 velocity = body.GetPointVelocity(hit.point);
            if (hit.rigidbody)
                velocity -= hit.rigidbody.GetPointVelocity(hit.point);
            Vector3 rolling = Vector3.ProjectOnPlane(heading, normal).normalized;
            Vector3 sideways = Vector3.Cross(normal, rolling);
            float longitudinal = Vector3.Dot(velocity, rolling);
            float lateral = Vector3.Dot(velocity, sideways);
            float normalVelocity = Vector3.Dot(velocity, normal);
            bool front = current.front;
            float share = front ? tuning.frontWeight / Mathf.Max(1, frontWheels) :
                (1 - tuning.frontWeight) / Mathf.Max(1, rearWheels);
            if (frontWheels == 0 || rearWheels == 0)
                share = 1f / wheels.Length;
            float weight = body.mass * Physics.gravity.magnitude * share;
            float damper = normalVelocity < 0 ? tuning.compressionDamping : tuning.reboundDamping;
            float load = Mathf.Clamp(weight - current.travel * tuning.springRate - normalVelocity * damper, 0, weight * 4) * support;
            var profile = current.surface;
            float longitudinalGrip = profile ? profile.forwardGrip : 1;
            float lateralGrip = profile ? profile.sidewaysGrip : 1;
            float rollingResistance = profile ? profile.rollingResistance : .02f;

            if (handbrake && !front)
                lateralGrip *= tuning.handbrakeSideGrip;

            float stopForce = -longitudinal * body.mass * share / dt;
            float drag = wheelBrake + rollingResistance * load;
            float request = (current.driven ? sharedDrive : 0) + Mathf.Clamp(stopForce, -drag, drag);
            float sideRequest = Mathf.Clamp(-lateral * tuning.lateralStiffness,
                -Mathf.Abs(lateral) * body.mass * share / dt, Mathf.Abs(lateral) * body.mass * share / dt);
            float longitudinalLimit = Mathf.Max(1, load * longitudinalGrip);
            float lateralLimit = Mathf.Max(1, load * lateralGrip);
            var combined = Vector2.ClampMagnitude(new Vector2(request / longitudinalLimit, sideRequest / lateralLimit), 1);
            Vector3 forces = normal * load + rolling * (combined.x * longitudinalLimit) +
                sideways * (combined.y * lateralLimit);
            body.AddForceAtPosition(forces, hit.point);
            // Contact torque pulls the tire toward rolling speed when it lands or grips.
            current.angularSpeed = Mathf.MoveTowards(current.angularSpeed, longitudinal / radius,
                load * longitudinalGrip * torqueResponse);
            return load;
        }

        protected void LateUpdate()
        {
            if (state == null)
                return;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                var current = state[i];
                var yaw = Quaternion.Euler(0, wheel.steering ? steering : 0, 0);
                var spin = Quaternion.Euler(current.angle, 0, 0);
                // Physics may have moved the chassis since the force step. Fit the render pose again.
                float travel = current.travel;
                Vector3 up = transform.up;
                Quaternion steered = transform.rotation * yaw;
                if (up.y > .4f && Sweep(wheel, wheel.mount.position, up, steered * Vector3.forward, out var hit))
                    travel = TravelFromHit(wheel, hit);
                if (StableRolloverContact && up.y < .82f)
                    travel = FitRollingWheel(wheel, current.hullCollider, travel, up, steered);
                wheel.visual.SetPositionAndRotation(wheel.mount.position - up * travel,
                    steered * spin * current.visualOffset);
            }
        }

        // Retract only the rendered wheel when its drooped pose would enter nearby terrain.
        // The physical bump-stop hull keeps the same position on the chassis during the impact.
        private float FitRollingWheel(Wheel wheel, MeshCollider hull, float travel, Vector3 up, Quaternion orientation)
        {
            float bump = -BumpTravel(wheel);
            float span = travel - bump;
            if (span <= .002f)
                return travel;

            Vector3 origin = wheel.mount.position;
            float envelopeRadius = wheel.radius * 1.025f + .008f;
            var box = new Vector3(wheel.width * .52f + .008f, envelopeRadius + span * .5f, envelopeRadius);
            int count = Physics.OverlapBoxNonAlloc(origin - up * ((travel + bump) * .5f), box,
                clearanceHits, orientation, groundLayers, QueryTriggerInteraction.Ignore);
            if (!Intersects(travel))
                return travel;
            if (Intersects(bump))
                return bump;

            for (int i = 0; i < 6; i++)
            {
                float middle = (bump + travel) * .5f;
                if (Intersects(middle))
                    travel = middle;
                else
                    bump = middle;
            }
            return bump;

            bool Intersects(float offset)
            {
                Vector3 center = origin - up * offset;
                for (int i = 0; i < count; i++)
                {
                    var surface = clearanceHits[i];
                    if (surface.attachedRigidbody == body)
                        continue;
                    if (Physics.ComputePenetration(hull, center, orientation, surface,
                        surface.transform.position, surface.transform.rotation, out _, out float depth) && depth > .003f)
                        return true;
                }
                return false;
            }
        }
    }
}
