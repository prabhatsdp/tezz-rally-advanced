using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Musafir/Surface Profile")]
    public sealed class MusafirSurfaceProfile : ScriptableObject
    {
        public string surfaceName = "Tarmac";
        [Min(.05f)] public float forwardGrip = 1.08f;
        [Min(.05f)] public float sidewaysGrip = 1.04f;
        [Min(0)] public float rollingResistance = .016f;
    }
}
