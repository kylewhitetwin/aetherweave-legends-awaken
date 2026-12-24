using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What the 2D city prototype (Lodge2DScreen) borrows from the 3D city: where a hero stands right now, from the same
    /// routine the 3D city uses (his usual spot, his own hours, the baths, the ball court), so both cities agree.
    /// </summary>
    public partial class LodgeCityScreen
    {
        /// <summary>Where the hero stands now (3D metres: x east, y up, z north) and the way he faces (degrees, 0 = north).</summary>
        public static void HeroSpotNow(string id, bool night, out Vector3 at, out float face)
        {
            var sp = RoutineSpot(id, night);
            at = sp.at; face = sp.face;
        }
    }
}
