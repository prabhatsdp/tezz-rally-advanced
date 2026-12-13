using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Showcase Lighting Profile")]
    public sealed class ShowcaseLightingProfile : ScriptableObject
    {
        public Vector2 sunAngles;
        public Color sunColor;
        public float sunIntensity;
        [Range(0, 1)] public float shadowStrength;
        public Color ambientSky;
        public Color ambientGround;
        [Range(0, 1)] public float ambientStrength;
        public Color fogColor;
        [Min(0)] public float fogDensity;
        public Material skybox;
        public VolumeProfile volume;
    }
}
