using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Musafir/Vehicle Preset")]
    public sealed class MusafirVehiclePreset : ScriptableObject
    {
        public enum DriveAxles { AsRigged, Front, Rear, All }

        [SerializeField] private string displayName;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public void SetDisplayName(string value) => displayName = value;

        [Header("Body")]
        [Min(50)] public float mass = 1120;
        public Vector3 centerOfMass = new Vector3(0, .56f, .035f);
        [Range(.1f, .9f)] public float frontWeight = .51f;

        [Header("Suspension")]
        [Min(.02f)] public float bumpTravel = .16f;
        [Min(.02f)] public float droopTravel = .17f;
        [Min(100)] public float springRate = 27000;
        [Min(0)] public float compressionDamping = 2600;
        [Min(0)] public float reboundDamping = 3000;
        [Min(0)] public float airborneExtensionSpeed = 1.4f;
        [Range(.1f, .95f)] public float minimumGroundDot = .32f;

        [Header("Steering and brakes")]
        [Range(0, 55)] public float lowSpeedSteer = 27;
        [Range(0, 45)] public float highSpeedSteer = 9;
        [Min(1)] public float fullSteeringReductionSpeed = 22;
        [Min(.1f)] public float steeringResponse = 4;
        [Range(.05f, .95f)] public float frontBrakeBias = .64f;
        [Min(0)] public float brakeForce = 15500;
        [Min(0)] public float handbrakeForce = 7000;
        [Range(.1f, 1)] public float handbrakeSideGrip = .56f;

        [Header("Drive and tires")]
        public DriveAxles driveAxles;
        [Min(0)] public float driveForce = 9600;
        [Min(1)] public float forwardSpeed = 26;
        [Min(1)] public float reverseSpeed = 7;
        [Min(0)] public float lateralStiffness = 3300;
        [Min(.01f)] public float wheelInertia = 3f;
        [Min(0)] public float wheelSpinDrag = .45f;

        [Header("Aero")]
        [Tooltip("Downward force in newtons at 100 km/h. Force scales with speed squared.")]
        [Min(0)] public float downforceAt100Kph;

        // Keep the existing preset asset fields as the source for a vehicle-local copy.
        public MusafirVehicleTuning ReadTuning() => new MusafirVehicleTuning
        {
            mass = mass,
            centerOfMass = centerOfMass,
            frontWeight = frontWeight,
            bumpTravel = bumpTravel,
            droopTravel = droopTravel,
            springRate = springRate,
            compressionDamping = compressionDamping,
            reboundDamping = reboundDamping,
            airborneExtensionSpeed = airborneExtensionSpeed,
            minimumGroundDot = minimumGroundDot,
            driveForce = driveForce,
            forwardSpeed = forwardSpeed,
            reverseSpeed = reverseSpeed,
            lateralStiffness = lateralStiffness,
            wheelInertia = wheelInertia,
            wheelSpinDrag = wheelSpinDrag,
            frontBrakeBias = frontBrakeBias,
            brakeForce = brakeForce,
            handbrakeForce = handbrakeForce,
            handbrakeSideGrip = handbrakeSideGrip,
            lowSpeedSteer = lowSpeedSteer,
            highSpeedSteer = highSpeedSteer,
            fullSteeringReductionSpeed = fullSteeringReductionSpeed,
            steeringResponse = steeringResponse,
            downforceAt100Kph = downforceAt100Kph
        };
    }
}
