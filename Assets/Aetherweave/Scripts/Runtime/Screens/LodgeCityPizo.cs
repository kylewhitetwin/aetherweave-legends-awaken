using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Pizo's personal place (owner-approved 23 Dec, "Pizo's bond scenes: draft for approval"): the reed shallows along the
    /// east bank of the west canal (the canal is x -36..-30; the bank's railing stands at x -30.35..-30), just north of the
    /// canoe pier (z 2..6), where he already fishes by day. Clumps of reeds stand in the water against the bank at z 7..12,
    /// with a few flat fishing stones just under the surface. All of it is decoration, with no colliders.
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildReedShallows(Transform root)
        {
            var st = Holder(Holder(root, "ReedShallows"), "ReedShallowsStatic");
            var reed = Lit(null, C(112, 140, 72));
            var tip = Lit(null, C(150, 110, 60));
            var rng = new System.Random(23);
            for (int k = 0; k < 14; k++)
            {
                float x = -31.6f + (float)rng.NextDouble() * 1.2f, z = 7f + (float)rng.NextDouble() * 5f;
                float h = 1.6f + (float)rng.NextDouble() * 0.8f;
                Block("Reed", reed, st, x - 0.025f, x + 0.025f, -1.6f, -1.6f + h, z - 0.025f, z + 0.025f, 1f, false);
                if (k % 2 == 0) Block("ReedHead", tip, st, x - 0.04f, x + 0.04f, -1.6f + h - 0.25f, -1.6f + h, z - 0.04f, z + 0.04f, 1f, false);
            }
            // the fishing stones: the third from the bridge is lucky, the fifth is cursed
            for (int k = 0; k < 5; k++)
            {
                var s = Piece("FishingStone", Meshes.Rock(0.35f, 300 + k, 0.2f), mStoneDark, st);
                s.transform.position = new Vector3(-32.6f + (k % 2) * 0.5f, -1.15f, 7.4f + k * 1.0f);
            }
        }
    }
}
