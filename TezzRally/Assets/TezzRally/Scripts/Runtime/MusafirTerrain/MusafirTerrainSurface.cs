using UnityEngine;

namespace TezzRally
{
    [DisallowMultipleComponent]
    public sealed class MusafirTerrainSurface : MonoBehaviour
    {
        [SerializeField] private MusafirTerrainProfile profile;
        public MusafirTerrainProfile Profile => profile;
        public void Configure(MusafirTerrainProfile settings) => profile = settings;
    }
}
