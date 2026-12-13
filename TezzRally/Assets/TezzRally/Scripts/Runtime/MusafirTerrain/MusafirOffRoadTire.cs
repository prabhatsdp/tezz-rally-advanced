using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Musafir Off-road/Tire")]
    public sealed class MusafirOffRoadTire : ScriptableObject
    {
        [Min(.2f), Tooltip("Wheel radius in metres. A larger wheel rolls over bigger obstacles and raises the axle.")]
        public float radius = .455f;
        [Min(.15f), Tooltip("Tire width in metres. A wider tire gives the sand setup a larger footprint.")]
        public float width = .33f;
        [Range(.70f, .99f), Tooltip("Radius of the outer shoulder relative to the tread. Lower rounds the shoulder more.")]
        public float shoulderRadius = .91f;
        [Min(.1f)] public float hardGrip = 1;
        [Min(.1f)] public float gravelGrip = 1;
        [Min(.1f)] public float sandGrip = 1;
        [Min(.1f)] public float mudGrip = 1;
        [Min(.1f)] public float clayGrip = 1;
        [Min(.1f)] public float softGroundDrag = 1;

        public float Grip(MusafirTerrainProfile.SurfaceKind kind) => kind switch
        {
            MusafirTerrainProfile.SurfaceKind.Gravel => gravelGrip,
            MusafirTerrainProfile.SurfaceKind.Sand => sandGrip,
            MusafirTerrainProfile.SurfaceKind.Mud => mudGrip,
            MusafirTerrainProfile.SurfaceKind.WetClay => clayGrip,
            _ => hardGrip
        };
    }
}
