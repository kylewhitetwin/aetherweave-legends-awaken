using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Tavi's personal place (owner-approved 23 Dec, "Tavi's bond scenes: draft for approval"): the market rooftops he races
    /// across at dawn, ending at the runners' conch, a big conch shell on a carved wooden stand on the north-east corner of
    /// the tavern roof, with the runners' red cloth on a post beside it (owner, 26 Dec: a conch, not a bell; big alarm bells are
    /// Old World). The roof is x 33.9..43.7, z 13.9..23.7, its top at 5.65. The stand keeps clear of Pip's two places on the
    /// same roof (x 37..38.6, z 18..19.2).
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildRunnersConch(Transform root)
        {
            var st = Holder(Holder(root, "RunnersConch"), "RunnersConchStatic");
            const float y = 5.65f, x = 42.6f, z = 22.3f;
            var shell = RenderKit.Lit(null, C(236, 214, 196), 0.55f, 0.0f);
            var lip = RenderKit.Lit(null, C(226, 150, 140), 0.6f, 0.0f);
            Block("ConchStandPost", mWood, st, x - 0.1f, x + 0.1f, y, y + 1.05f, z - 0.1f, z + 0.1f, 1f);
            Block("ConchStandCradle", mWood, st, x - 0.3f, x + 0.3f, y + 1.05f, y + 1.15f, z - 0.18f, z + 0.18f, 1f, false);
            Round("RunnersConch", shell, st, new Vector3(x, y + 1.15f, z), 0.24f, 0.32f, 14, 1f, false);   // the body of the shell
            Round("ConchLip", lip, st, new Vector3(x + 0.12f, y + 1.17f, z), 0.13f, 0.26f, 12, 1f, false);   // the pink mouth
            Round("ConchSpire", shell, st, new Vector3(x, y + 1.47f, z), 0.13f, 0.14f, 10, 1f, false);
            Round("ConchTip", shell, st, new Vector3(x, y + 1.61f, z), 0.05f, 0.09f, 8, 1f, false);
            // the runners' cloth: a red strip on a tall post, so the runners can see the conch stand from the street
            Block("RunnersClothPost", mWood, st, x - 0.05f, x + 0.05f, y, y + 2.1f, 21.0f, 21.1f, 1f);
            Block("RunnersCloth", mCloth, st, x - 0.01f, x + 0.01f, y + 1.3f, y + 2.05f, 21.1f, 21.6f, 1f, false);
        }
    }
}
