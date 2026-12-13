using UnityEngine;

namespace TezzRally
{
    [AddComponentMenu("TezzRally/Musafir Articulated Manual Controller")]
    public sealed class MusafirArticulatedManualController : MusafirManualVehicleController
    {
        protected override bool StableRolloverContact => true;
    }
}
