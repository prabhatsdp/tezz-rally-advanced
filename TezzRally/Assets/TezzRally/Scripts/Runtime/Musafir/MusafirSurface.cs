using UnityEngine;

namespace TezzRally
{
    [DisallowMultipleComponent]
    public sealed class MusafirSurface : MonoBehaviour
    {
        [SerializeField] private MusafirSurfaceProfile profile;
        public MusafirSurfaceProfile Profile => profile;
        public void Configure(MusafirSurfaceProfile value) => profile = value;
    }
}
