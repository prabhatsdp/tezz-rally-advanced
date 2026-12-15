using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    [AddComponentMenu("TezzRally/Musafir Terrain Manual Controller")]
    public class MusafirBumpStopLabController : MusafirBumpStopLabVehicleController
    {
        public enum TransmissionMode { Manual, Automatic }

        [Serializable]
        public struct ForwardGear
        {
            [Range(.05f, 1)]
            [Tooltip("How much of the vehicle's overall forward speed this gear can reach under power. At 100 km/h overall, 0.35 gives this gear about 35 km/h. Lower means you need to shift up sooner.")]
            public float topSpeedFraction;
            [Min(0)]
            [Tooltip("How strongly the vehicle pulls in this gear. Higher helps it get moving or climb. Lower makes the same throttle input gentler. Tire grip still limits the pull.")]
            public float pullMultiplier;
            [Min(0)]
            [Tooltip("Seconds for forward drive torque to build from zero to full on level ground. Hills can get the torque needed to counter gravity sooner. Zero applies torque immediately.")]
            public float torqueRampUpTime;
            [Min(0)]
            [Tooltip("Target limit for powered acceleration along the ground in m/s². The motor can use extra torque on hills. Zero disables the limit.")]
            public float maxForwardAcceleration;
            [Range(0, .98f), Tooltip("Automatic upshift point as a fraction of this gear's powered speed ceiling. Zero uses the shared throttle-based settings.")]
            public float automaticUpshiftOverride;
            [Range(0, .98f), Tooltip("Automatic downshift point as a fraction of the next lower gear's powered speed ceiling. Zero uses the shared setting. Kickdown and the minimum shift gap still apply.")]
            public float automaticDownshiftOverride;

            public ForwardGear(float topSpeedFraction, float pullMultiplier)
            {
                this.topSpeedFraction = topSpeedFraction;
                this.pullMultiplier = pullMultiplier;
                torqueRampUpTime = 0;
                maxForwardAcceleration = 0;
                automaticUpshiftOverride = automaticDownshiftOverride = 0;
            }
        }

        [Serializable]
        private sealed class AutomaticShiftSettings
        {
            [Range(.2f, .98f), Tooltip("Fraction of the current gear's powered speed ceiling at light throttle.")]
            public float lightThrottleUpshift = .76f;
            [Range(.2f, .98f), Tooltip("Fraction of the current gear's powered speed ceiling at full throttle.")]
            public float fullThrottleUpshift = .89f;
            [Range(0, .5f), Tooltip("Minimum throttle required for an upshift.")]
            public float minimumUpshiftThrottle = .08f;
            [Range(.05f, .98f), Tooltip("Downshift below this fraction of the next lower gear's powered speed ceiling.")]
            public float downshiftPoint = .57f;
            [Range(.05f, 1), Tooltip("Request a lower gear earlier at or above this throttle input. Set to 1 to require a fully pressed pedal.")]
            public float kickdownThrottle = .86f;
            [Range(.05f, .98f), Tooltip("Downshift below this fraction of the lower gear's ceiling when kickdown is requested.")]
            public float kickdownPoint = .76f;
            [Range(.02f, .30f), Tooltip("Minimum gap between upshift and downshift points, as a fraction of the lower gear's speed ceiling.")]
            public float shiftHysteresis = .10f;
            [Min(0), Tooltip("Seconds to wait after an automatic shift completes before requesting another shift.")]
            public float shiftCooldown = .36f;
            [Range(0, 60), Tooltip("Hold the current gear on uphill slopes at or above this angle. Zero disables uphill hold.")]
            public float uphillHoldAngle = 18;
            [Min(0), Tooltip("Highest gear automatic can shift up into. Zero allows all configured forward gears.")]
            public int maximumGear;
            [Min(0), Tooltip("Below this speed in km/h, prepare first gear for launch.")]
            public float firstGearAtKph = 1f;
        }

        [Header("Transmission")]
        [SerializeField, Tooltip("Select the starting mode. Automatic shifts the forward gears. Reverse still uses the existing driver input.")]
        private TransmissionMode transmissionMode;
        [SerializeField, Tooltip("Show a Manual/Auto switch in the playground HUD and enable its keyboard and gamepad shortcuts.")]
        private bool showTransmissionSwitch;
        [SerializeField] private AutomaticShiftSettings automaticShiftSettings = new();
        [SerializeField, Tooltip("One row per forward gear, in order. Add or remove rows to change the number of gears. Give later gears a higher speed fraction. Reverse is handled by the Down Arrow or reverse pedal input.")]
        private ForwardGear[] forwardGears =
        {
            new(.36f, 1.15f), new(.50f, 1.05f), new(.64f, .95f),
            new(.78f, .85f), new(.90f, .77f), new(1f, .70f)
        };
        [SerializeField, Min(0), Tooltip("Seconds for reverse drive torque to build from zero to full on level ground. Hills can get the torque needed to counter gravity sooner. Zero applies reverse torque immediately.")]
        private float reverseTorqueRampUpTime;
        [SerializeField, Min(0), Tooltip("Target limit for powered reverse acceleration along the ground in m/s². The motor can use extra torque when backing uphill. Zero disables the limit.")]
        private float maxReverseAcceleration;
        [SerializeField, Range(0, 1), Tooltip("Seconds of interrupted power during a forward gear change. Lower makes shifts quicker. Higher gives a longer pause before the truck pulls again.")]
        private float shiftDuration = .18f;
        [SerializeField, Min(0), Tooltip("How much the motor slows the truck when you lift off the throttle. Higher slows it more, especially in lower gears. Set to zero if you want it to coast freely.")]
        private float engineBrakeForce = 420f;
        [SerializeField, Min(100), Tooltip("RPM shown when the motor is idling. Higher raises the starting point on the RPM display.")]
        private float idleRpm = 850;
        [SerializeField, Min(500), Tooltip("RPM shown near the selected gear's powered speed ceiling. Higher expands the RPM scale. Adjust the gear's speed fraction to change when it runs out of pull.")]
        private float redlineRpm = 6500;

        [SerializeField, Range(0, 55), Tooltip("How far the front tires can turn at full input. Higher tightens low-speed turns. Lower makes the truck less eager to turn. The model's wheel clearance limit still applies.")]
        private float maximumSteeringAngle = 32;
        [SerializeField, Tooltip("On makes the tires turn less as the truck speeds up. Off lets you use the full configured, rig-safe steering angle at any speed.")]
        private bool reduceSteeringWithSpeed = true;
        [SerializeField, Range(0, 1), Tooltip("The portion of the full angle still available at speed. For example, 0.40 keeps 40 percent. Lower makes high-speed steering calmer. Set to 1 for no reduction.")]
        private float highSpeedSteeringFraction = .41f;
        [SerializeField, Min(1), Tooltip("Speed in km/h where the reduction reaches its full effect. Lower reduces steering earlier. Higher lets you keep more steering until you are driving faster.")]
        private float fullReductionAtKph = 65;

        [SerializeField, Tooltip("Bind a centered steering axis that reads -1 at full left and +1 at full right. The default reads the X axis on devices Unity recognizes as joysticks. Use the action's binding picker for a different wheel.")]
        private InputAction wheelSteering = new("Steering Wheel", InputActionType.Value, "<Joystick>/stick/x", expectedControlType: "Axis");
        [SerializeField, Range(0, .45f), Tooltip("How far you must move the hardware wheel from center before the truck responds. Increase if the truck drifts because the controller jitters. Lower for finer movement around center.")]
        private float wheelDeadZone = .02f;
        [SerializeField, Tooltip("Switch on if turning the hardware wheel left makes the truck steer right.")]
        private bool invertWheelSteering;

        private int forwardGear = 1;
        private int requestedGear = 1;
        private float shiftRemaining, automaticShiftRemaining;
        private float appliedMotorForce, resistanceAcceleration, previousGradeAcceleration;
        private Vector3 previousGroundVelocity;
        private bool hasAccelerationSample;
        private bool responseReversing;

        private ForwardGear GearAt(int gear) => forwardGears is { Length: > 0 }
            ? forwardGears[gear - 1] : new ForwardGear(1, 1);

        public int ForwardGearCount => Mathf.Max(1, forwardGears?.Length ?? 0);
        public int SelectedForwardGear => forwardGear;
        public int RequestedForwardGear => requestedGear;
        public bool IsShifting => shiftRemaining > 0;
        public TransmissionMode Mode => transmissionMode;
        public bool ShowTransmissionSwitch => showTransmissionSwitch;
        public bool IsReversing { get; private set; }
        public float EngineRpm { get; private set; }

        private void OnEnable()
        {
            automaticShiftSettings ??= new AutomaticShiftSettings();
            wheelSteering?.Enable();
        }
        private void OnDisable()
        {
            wheelSteering?.Disable();
            ResetMotorResponse();
        }

        public float ReadSteeringWheel()
        {
            if (wheelSteering == null || !wheelSteering.enabled)
                return 0;
            float value = wheelSteering.ReadValue<float>();
            float amount = Mathf.InverseLerp(wheelDeadZone, 1, Mathf.Abs(value));
            return amount * Mathf.Sign(value) * (invertWheelSteering ? -1 : 1);
        }

        public void ShiftBy(int direction)
        {
            if (Mode == TransmissionMode.Manual && !IsShifting && direction != 0)
                BeginShift(Mathf.Clamp(forwardGear + Math.Sign(direction), 1, ForwardGearCount));
        }

        public void SetTransmissionMode(TransmissionMode mode) => transmissionMode = mode;

        public void ToggleTransmissionMode() => SetTransmissionMode(Mode == TransmissionMode.Manual
            ? TransmissionMode.Automatic : TransmissionMode.Manual);

        private void BeginShift(int gear)
        {
            requestedGear = gear;
            if (requestedGear == forwardGear)
                return;
            shiftRemaining = shiftDuration;
            automaticShiftRemaining = shiftRemaining + automaticShiftSettings.shiftCooldown;
            if (!IsShifting)
                forwardGear = requestedGear;
        }

        protected override void ResetPowertrain()
        {
            forwardGear = requestedGear = 1;
            shiftRemaining = automaticShiftRemaining = 0;
            IsReversing = false;
            EngineRpm = idleRpm;
            ResetMotorResponse();
        }

        protected override float SteeringLimitAtSpeed(MusafirVehicleTuning settings, float speed)
        {
            float fullAngle = ClampToSteeringRig(maximumSteeringAngle);
            if (!reduceSteeringWithSpeed)
                return fullAngle;
            float reduction = Mathf.InverseLerp(0, fullReductionAtKph, Mathf.Abs(speed) * 3.6f);
            return fullAngle * Mathf.Lerp(1, highSpeedSteeringFraction, reduction);
        }

        protected override (float speedLimit, float pull, float coastBrake) ResolvePowertrain(
            MusafirVehicleTuning settings, float throttle, float brake, bool parkBrake, float speed, float deltaTime)
        {
            shiftRemaining = Mathf.Max(0, shiftRemaining - deltaTime);
            automaticShiftRemaining = Mathf.Max(0, automaticShiftRemaining - deltaTime);
            requestedGear = Mathf.Clamp(requestedGear, 1, ForwardGearCount);
            forwardGear = Mathf.Clamp(IsShifting ? forwardGear : requestedGear, 1, ForwardGearCount);
            IsReversing = throttle < 0 || (throttle == 0 && speed < -.35f);
            if (Mode == TransmissionMode.Automatic)
                UpdateAutomaticShift(settings, throttle, brake, parkBrake, speed);
            var gear = GearAt(forwardGear);
            float limit = IsReversing ? settings.reverseSpeed : ForwardSpeedLimit(settings, gear);
            float rimSpeed = Mathf.Max(Mathf.Abs(speed), FastestDrivenTireSpeed());
            float targetRpm = IsShifting && !IsReversing ? idleRpm :
                Mathf.Lerp(idleRpm, Mathf.Max(idleRpm, redlineRpm), rimSpeed / Mathf.Max(.05f, limit / RangeRatio));
            EngineRpm = Mathf.MoveTowards(Mathf.Max(idleRpm, EngineRpm), targetRpm, 12000 * deltaTime);

            float coast = 0;
            if (throttle == 0 && brake == 0 && !parkBrake && !IsShifting)
                coast = engineBrakeForce * (IsReversing ? 1 : gear.pullMultiplier) * Mathf.InverseLerp(.3f, 3, Mathf.Abs(speed));
            float pull = IsReversing ? 1 : IsShifting ? 0 : gear.pullMultiplier;
            return (limit, pull, coast);
        }

        private void UpdateAutomaticShift(MusafirVehicleTuning settings, float throttle, float brake, bool parkBrake, float speed)
        {
            var automatic = automaticShiftSettings;
            if (GroundedWheels == 0) return;

            var first = GearAt(1);
            float firstUpshift = PoweredSpeedLimit(settings, first) * UpshiftPoint(automatic, first, 0);
            float launchSpeed = Mathf.Min(automatic.firstGearAtKph / 3.6f, firstUpshift * .5f);
            if (Mathf.Abs(speed) <= launchSpeed)
            {
                forwardGear = requestedGear = 1;
                shiftRemaining = automaticShiftRemaining = 0;
                return;
            }

            if (IsReversing || speed <= 0 || parkBrake || IsShifting || automaticShiftRemaining > 0) return;

            var current = GearAt(forwardGear);
            if (forwardGear > 1)
            {
                var lower = GearAt(forwardGear - 1);
                float downshift = current.automaticDownshiftOverride > 0 ? current.automaticDownshiftOverride : automatic.downshiftPoint;
                if (throttle >= automatic.kickdownThrottle) downshift = Mathf.Max(downshift, automatic.kickdownPoint);

                // The lower gear must be able to accept this speed without immediately shifting up again.
                float earliestLowerUpshift = UpshiftPoint(automatic, lower, 0);
                downshift = Mathf.Max(0, Mathf.Min(downshift, earliestLowerUpshift - automatic.shiftHysteresis));
                if (speed <= PoweredSpeedLimit(settings, lower) * downshift)
                {
                    BeginShift(forwardGear - 1);
                    return;
                }
            }

            int maximum = automatic.maximumGear > 0 ? Mathf.Min(automatic.maximumGear, ForwardGearCount) : ForwardGearCount;
            if (forwardGear >= maximum || brake > 0 || throttle < automatic.minimumUpshiftThrottle ||
                speed < PoweredSpeedLimit(settings, current) * UpshiftPoint(automatic, current, throttle)) return;

            if (automatic.uphillHoldAngle > 0 && TryGetGroundDriveMotion(out Vector3 heading, out _) &&
                Vector3.Dot(heading, -Physics.gravity.normalized) >= Mathf.Sin(automatic.uphillHoldAngle * Mathf.Deg2Rad)) return;

            BeginShift(forwardGear + 1);
        }

        private static float ForwardSpeedLimit(MusafirVehicleTuning settings, ForwardGear gear) =>
            settings.forwardSpeed * Mathf.Clamp(gear.topSpeedFraction, .05f, 1);

        private float PoweredSpeedLimit(MusafirVehicleTuning settings, ForwardGear gear) =>
            Mathf.Max(.2f, ForwardSpeedLimit(settings, gear) / RangeRatio);

        private static float UpshiftPoint(AutomaticShiftSettings settings, ForwardGear gear, float throttle) =>
            gear.automaticUpshiftOverride > 0 ? gear.automaticUpshiftOverride :
                Mathf.Lerp(settings.lightThrottleUpshift, Mathf.Max(settings.lightThrottleUpshift, settings.fullThrottleUpshift), throttle);

        protected override float ShapeMotorForce(float requestedForce, float fullForce, float mass, bool braking, float dt)
        {
            bool reversing = requestedForce < 0;
            var gear = GearAt(forwardGear);
            float rampTime = reversing ? reverseTorqueRampUpTime : gear.torqueRampUpTime;
            float accelerationLimit = reversing ? maxReverseAcceleration : gear.maxForwardAcceleration;
            if (requestedForce == 0 || (rampTime <= 0 && accelerationLimit <= 0))
            {
                ResetMotorResponse();
                return requestedForce;
            }

            if (responseReversing != reversing) ResetMotorResponse();
            responseReversing = reversing;
            float direction = reversing ? -1 : 1;
            bool grounded = TryGetGroundDriveMotion(out Vector3 heading, out Vector3 velocity);
            heading *= direction;
            float gradeAcceleration = grounded ? Vector3.Dot(Physics.gravity, heading) : 0;
            float targetForce = Mathf.Abs(requestedForce);
            bool limitAcceleration = grounded && accelerationLimit > 0;
            bool measureAcceleration = limitAcceleration && !braking;
            if (measureAcceleration && hasAccelerationSample)
            {
                float measuredAcceleration = Vector3.Dot(velocity - previousGroundVelocity, heading) / dt;
                // Estimate the load the drivetrain is pulling against beyond gravity, such as tire and rolling losses.
                float observedResistance = appliedMotorForce / mass + previousGradeAcceleration - measuredAcceleration;
                float availableAcceleration = fullForce / mass;
                resistanceAcceleration = Mathf.Lerp(resistanceAcceleration,
                    Mathf.Clamp(observedResistance, -availableAcceleration, availableAcceleration), 1 - Mathf.Exp(-dt / .18f));
            }
            else
                resistanceAcceleration = 0;

            if (limitAcceleration)
            {
                float allowedForce = mass * Mathf.Max(0, accelerationLimit - gradeAcceleration + resistanceAcceleration);
                targetForce = Mathf.Min(targetForce, allowedForce);
            }

            if (rampTime > 0)
            {
                // Let uphill launches use the force needed against gravity before ramping the extra drive force.
                float gradeSupport = Mathf.Max(0, -gradeAcceleration * mass);
                float rise = fullForce * dt / rampTime;
                targetForce = Mathf.Min(targetForce, Mathf.Max(appliedMotorForce, gradeSupport) + rise);
            }

            hasAccelerationSample = measureAcceleration;
            previousGroundVelocity = velocity;
            previousGradeAcceleration = gradeAcceleration;
            appliedMotorForce = targetForce;
            return targetForce * direction;
        }

        private void ResetMotorResponse()
        {
            appliedMotorForce = resistanceAcceleration = 0;
            hasAccelerationSample = false;
        }
    }
}
