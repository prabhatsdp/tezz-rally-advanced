using System;
using UnityEngine;

namespace TezzRally
{
    public interface IWheelGroundContactSource
    {
        int WheelCount { get; }
        event Action<float> Stepped;
        event Action PoseReset;
        bool TryGetWheelGroundContact(int index, out WheelGroundContact contact);
    }

    public readonly struct WheelGroundContact
    {
        public readonly Collider Ground;
        public readonly ScriptableObject Surface;
        public readonly Vector3 Point, Normal, Heading, Velocity;
        public readonly float TreadSpeed, Width, Load, Slip;

        public WheelGroundContact(Collider ground, ScriptableObject surface, Vector3 point, Vector3 normal,
            Vector3 heading, Vector3 velocity, float treadSpeed, float width, float load, float slip)
        {
            Ground = ground;
            Surface = surface;
            Point = point;
            Normal = normal;
            Heading = heading;
            Velocity = velocity;
            TreadSpeed = treadSpeed;
            Width = width;
            Load = load;
            Slip = slip;
        }

        public float SlipSpeed => Mathf.Abs(TreadSpeed - Vector3.Dot(Velocity, Heading));
    }
}
