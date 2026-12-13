using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Musafir Off-road/Terrain Profile")]
    public sealed class MusafirTerrainProfile : ScriptableObject
    {
        public enum SurfaceKind { Hard, Gravel, Sand, Mud, WetClay }
        public string displayName;
        public SurfaceKind kind;
        [Min(.05f), Tooltip("Peak forward grip. Lower makes acceleration and braking easier to break loose.")]
        public float forwardGrip = 1;
        [Min(.05f), Tooltip("Peak sideways grip. Lower makes the tires slide sideways more readily.")]
        public float sidewaysGrip = 1;
        [Range(.04f, 1), Tooltip("Wheel slip at peak grip. Higher lets the tire spin more before it gives its best pull.")]
        public float peakSlip = .15f;
        [Range(.04f, 1), Tooltip("Sideways slip at peak grip. Higher gives a longer, more gradual slide.")]
        public float peakSideSlip = .17f;
        [Range(.1f, 1), Tooltip("Portion of grip remaining once the tire is spinning or sliding heavily.")]
        public float slidingGrip = .65f;
        [Min(0), Tooltip("How strongly this surface slows a freely rolling tire.")]
        public float rollingResistance = .02f;
        [Min(0), Tooltip("Additional loose-ground resistance as a driven tire spins. Higher makes digging in slow the truck sooner.")]
        public float spinDrag;
    }
}
