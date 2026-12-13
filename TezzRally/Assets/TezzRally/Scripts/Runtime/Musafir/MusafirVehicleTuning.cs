using System;
using UnityEngine;

namespace TezzRally
{
    [Serializable]
    public struct MusafirVehicleTuning
    {
        [Header("Body")]
        [Min(50), Tooltip("Total weight of the vehicle in kilograms. Higher usually makes it slower to accelerate and harder to stop with the same motor and brakes. Lower feels lighter and more responsive.")]
        public float mass;
        [Tooltip("Where the weight is concentrated. Lower Y makes the vehicle less likely to tip. Positive Z moves the balance forward and negative Z moves it back. X shifts weight left or right.")]
        public Vector3 centerOfMass;
        [Range(.1f, .9f), Tooltip("The share of standing weight assigned to the front suspension. Higher loads the front more. Lower loads the rear more. 0.50 is an even split.")]
        public float frontWeight;

        [Header("Suspension")]
        [Min(.02f), Tooltip("How far the wheel can move upward over a bump. More gives a hard impact extra room to compress. Less reaches the hard stop sooner. A wheel's rig limit can shorten this travel.")]
        public float bumpTravel;
        [Min(.02f), Tooltip("How far a wheel can hang down into a dip. More helps tires reach uneven ground. Less lifts a wheel sooner when the body leans or crosses a hole.")]
        public float droopTravel;
        [Min(100), Tooltip("How hard the springs resist being pushed up. Higher feels firmer and reduces squat and dive. Lower feels softer but uses more travel and can hit the hard stops more often.")]
        public float springRate;
        [Min(0), Tooltip("How strongly the shock slows the wheel as it moves upward. Higher resists sharp impacts and brake dive. Lower lets the wheel move up more freely over bumps.")]
        public float compressionDamping;
        [Min(0), Tooltip("How strongly the shock slows a wheel as it moves back down. Higher reduces bounce but can keep the suspension compressed over repeated bumps. Lower lets the wheel return sooner.")]
        public float reboundDamping;
        [Min(0), Tooltip("How quickly an unloaded wheel reaches down, in metres per second. Higher lets it extend sooner over crests. Lower slows extension when the tire leaves the ground.")]
        public float airborneExtensionSpeed;
        [Range(.1f, .95f), Tooltip("Controls how steep a contact can be and still count as ground. Lower lets the suspension accept steeper surfaces. Higher makes it ignore more wall-like rock faces.")]
        public float minimumGroundDot;

        [Header("Motor and tires")]
        [Min(0), Tooltip("Total motor push shared by the driven wheels. Higher helps acceleration and climbing if the tires can grip. Lower gives gentler throttle response.")]
        public float driveForce;
        [Min(1), Tooltip("Forward speed ceiling under power in metres per second. Multiply by 3.6 for km/h. Higher permits more speed. The selected gear may have a lower ceiling.")]
        public float forwardSpeed;
        [Min(1), Tooltip("Reverse speed ceiling under power in metres per second. Higher lets the vehicle back up faster. Lower makes reversing easier to control.")]
        public float reverseSpeed;
        [Min(0), Tooltip("How strongly tires resist sideways sliding. Higher gives a more planted feel until the grip limit. Lower makes it easier for the car to slide or drift.")]
        public float lateralStiffness;
        [Min(.01f), Tooltip("How much effort it takes to change a wheel's spin. Higher makes a hanging tire build and lose RPM more slowly. Lower lets it spin up and slow down sooner.")]
        public float wheelInertia;
        [Min(0), Tooltip("How quickly a freely spinning wheel slows after you lift off. Higher slows it sooner. Lower lets the wheel keep spinning longer.")]
        public float wheelSpinDrag;

        [Header("Brakes")]
        [Range(.05f, .95f), Tooltip("The share of the foot brake sent to the front. Higher favors the front tires. Lower puts more braking on the rear, which can make the back more willing to slide.")]
        public float frontBrakeBias;
        [Min(0), Tooltip("Maximum foot-brake strength. Higher can shorten stops if there is enough grip. Lower gives longer, gentler stops.")]
        public float brakeForce;
        [Min(0), Tooltip("How strongly the handbrake slows the rear wheels. Higher makes it easier to rotate the back of the truck on a loose surface. Lower gives a milder handbrake.")]
        public float handbrakeForce;
        [Range(.1f, 1), Tooltip("How much sideways grip the rear tires keep while using the handbrake. Lower makes the back slide more easily. Higher helps it stay in line.")]
        public float handbrakeSideGrip;

        [Header("Steering")]
        [Range(0, 55), Tooltip("Maximum steering at low speed. Higher gives tighter turns. Lower makes the truck less sensitive. The wheel rig can cap this angle.")]
        public float lowSpeedSteer;
        [Range(0, 45), Tooltip("Maximum steering at high speed. Lower keeps small inputs calmer at speed. Higher gives more turning authority during fast driving.")]
        public float highSpeedSteer;
        [Min(1), Tooltip("Speed in metres per second where high-speed steering takes full effect. Lower reduces the angle sooner. Higher keeps more steering at moderate speeds.")]
        public float fullSteeringReductionSpeed;
        [Min(.1f), Tooltip("How quickly the front wheels follow your input or return to center. Higher feels sharper. Lower gives slower, smoother steering. A value of 1 means up to 100 degrees per second.")]
        public float steeringResponse;

        [Header("Aero")]
        [Min(0), Tooltip("How hard airflow pushes the car down at 100 km/h. Higher can add grip at speed. Lower has less effect, and zero turns it off. It has little effect at walking speed.")]
        public float downforceAt100Kph;
    }
}
