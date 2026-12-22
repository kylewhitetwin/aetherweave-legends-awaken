using System;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Calls back after Unity's animation pass each frame (3rd Person Mode poses Tezca's bones here, so
    /// the cape and tail springs land on top of any Mixamo clip that played this frame).</summary>
    public class LodgeLateHook : MonoBehaviour
    {
        public Action act;
        void LateUpdate() { if (act != null) act(); }
    }
}
