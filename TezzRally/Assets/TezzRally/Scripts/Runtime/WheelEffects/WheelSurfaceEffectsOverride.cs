using UnityEngine;

namespace TezzRally
{
    [DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Wheel Surface Effects Override")]
    public sealed class WheelSurfaceEffectsOverride : MonoBehaviour
    {
        [SerializeField, Tooltip("Local effects for this collider or the colliders below this object. Leave empty to use the vehicle's library.")]
        private WheelSurfaceEffectProfile profile;

        public WheelSurfaceEffectProfile Profile => isActiveAndEnabled ? profile : null;
    }
}
