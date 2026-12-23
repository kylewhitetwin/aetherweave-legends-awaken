using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Nilo's personal place (owner-approved 23 Dec, "Nilo's bond scenes: draft for approval"): the Dawn Mural, three painted
    /// panels on the north face of the temple's lowest tier (the face is at z -52, the tier 4 m high, its fret at 2.5..3.25),
    /// east of the grand stair, past the temple door and the summon sign (x 19.5..27.3; the gatehouse stands on the west side). In front stands his wooden scaffold, its deck
    /// at 2 m (high enough to walk under), and in the bottom-left corner the tiny painted Weaver nobody has noticed yet.
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildDawnMural(Transform root)
        {
            var s = Holder(root, "DawnMural");
            var st = Holder(s, "DawnMuralStatic");
            const float face = -51.97f, x0 = 19.6f, x1 = 27.2f, deck = 2.0f, dz0 = -51.9f, dz1 = -50.5f;
            // the three panels, facing the plaza
            for (int k = 0; k < 3; k++)
            {
                var m = Piece("DawnMural", Meshes.Quad(2.6f, 2.2f, 0f), Unlit(PalaceTex.Mural(21 + k, false), Dim(Color.white), 2001), s);
                m.transform.position = new Vector3(20.8f + k * 2.6f, 1.4f, face);
                m.transform.rotation = Quaternion.Euler(0, 180f, 0);
            }
            // the tiny Weaver in the bottom-left corner, half behind a painted reed, holding a gold thread
            var fig = Piece("TinyWeaver", Meshes.Quad(0.16f, 0.3f, 0f), Unlit(null, Dim(C(40, 50, 90)), 2002), s);
            fig.transform.position = new Vector3(19.95f, 0.55f, face + 0.01f);
            fig.transform.rotation = Quaternion.Euler(0, 180f, 0);
            Block("TinyThread", Lit(null, C(236, 190, 70)), st, 20.0f, 20.35f, 0.62f, 0.64f, face - 0.01f, face + 0.02f, 1f, false);
            Block("TinyReed", Lit(null, C(80, 140, 60)), st, 19.78f, 19.82f, 0.35f, 0.95f, face - 0.01f, face + 0.025f, 1f, false);
            // the scaffold: four posts, the deck, a rail on the plaza side, and paint pots on the deck
            foreach (var x in new[] { x0, x1 })
                foreach (var z in new[] { dz0 + 0.1f, dz1 - 0.1f })
                    Block("ScaffoldPost", mWood, st, x - 0.08f, x + 0.08f, 0f, deck + 1.0f, z - 0.08f, z + 0.08f, 1f);
            Block("ScaffoldDeck", mWood, st, x0, x1, deck - 0.12f, deck, dz0, dz1, 1f);
            Block("ScaffoldRail", mWood, st, x0, x1, deck + 0.9f, deck + 1.0f, dz1 - 0.15f, dz1 - 0.05f, 1f);
            Color[] pots = { C(236, 196, 60), C(232, 120, 40), C(40, 160, 140) };
            for (int k = 0; k < 3; k++) Round("PaintPot", Lit(null, pots[k]), st, new Vector3(26.0f + k * 0.35f, deck, -51.6f), 0.12f, 0.18f, 10, 1f, false);
        }
    }
}
