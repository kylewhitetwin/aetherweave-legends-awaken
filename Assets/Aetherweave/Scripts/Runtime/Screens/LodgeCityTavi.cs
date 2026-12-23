using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Tavi's personal place (owner-approved 23 Dec, "Tavi's bond scenes: draft for approval"): the market rooftops he races
    /// across at dawn, ending at the runners' bell, a small bronze bell in a wooden frame on the north-east corner of the
    /// tavern roof (the roof is x 33.9..43.7, z 13.9..23.7, its top at 5.65). The frame stands clear of Pip's two places
    /// on the same roof (x 37..38.6, z 18..19.2).
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildRunnersBell(Transform root)
        {
            var st = Holder(Holder(root, "RunnersBell"), "RunnersBellStatic");
            const float y = 5.65f, x0 = 42.5f, x1 = 42.7f, za = 21.6f, zb = 23.0f, top = 7.7f;
            var bronze = RenderKit.Lit(null, C(196, 146, 66), 0.85f, 0.75f);
            Block("BellPost", mWood, st, x0, x1, y, top, za, za + 0.2f, 1f);
            Block("BellPost", mWood, st, x0, x1, y, top, zb - 0.2f, zb, 1f);
            Block("BellBeam", mWood, st, x0 - 0.05f, x1 + 0.05f, top, top + 0.2f, za, zb, 1f, false);
            float zm = (za + zb) * 0.5f;
            Block("BellRope", mWood, st, 42.58f, 42.62f, top - 0.25f, top, zm - 0.02f, zm + 0.02f, 1f, false);
            Round("RunnersBell", bronze, st, new Vector3(42.6f, top - 0.75f, zm), 0.28f, 0.5f, 14, 1f, false);
            Round("BellCrown", bronze, st, new Vector3(42.6f, top - 0.29f, zm), 0.15f, 0.08f, 10, 1f, false);
            Block("BellPull", mWood, st, 42.59f, 42.61f, y + 0.9f, top - 0.75f, zm - 0.01f, zm + 0.01f, 1f, false);   // the pull cord, within reach
        }
    }
}
