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

        /// <summary>
        /// The market gate (owner, 26 Dec, Nilo's "The big wall"): a plastered arch where the plaza meets the market lane.
        /// Old Ixtli's picture is on the south pier's market face, faded under whitewash until Nilo's final scene,
        /// and Nilo's Weaver mural fills the north pier once you have seen it. Placeholder panels until Muse's art.
        /// </summary>
        void BuildMarketGate(Transform root)
        {
            var g = Holder(root, "MarketGate");
            const float x0 = 22.0f, x1 = 23.2f, face = 23.21f;
            Block("GatePierS", mPlaster, g, x0, x1, 0f, 4.4f, -8f, -4.2f, 2f);
            Block("GatePierN", mPlaster, g, x0, x1, 0f, 4.4f, 4.2f, 8f, 2f);
            Block("GateLintel", mPlaster, g, x0, x1, 3.6f, 4.4f, -4.2f, 4.2f, 2f);
            Block("GateCap", mStoneDark, g, x0 - 0.1f, x1 + 0.1f, 4.4f, 4.6f, -8.1f, 8.1f, 1f);
            bool done = SceneSeen("nilo", "nilo_final1") || SceneSeen("nilo", "nilo_final2");
            // Ixtli's market at dawn: washed pale under the white until it is uncovered
            var ix = Piece("IxtliPicture", Meshes.Quad(3.4f, 3.0f, 0f), Unlit(PalaceTex.Mural(31, false), done ? Dim(Color.white) : Dim(C(238, 234, 226)), 2001), g);
            ix.transform.position = new Vector3(face, 1.8f, -6.1f);
            ix.transform.rotation = Quaternion.Euler(0, 270f, 0);
            if (!done) return;
            // Nilo's wall: the Weaver as tall as the gate, the gold thread running toward Ixtli's market
            var w = Piece("NiloWeaverMural", Meshes.Quad(3.4f, 3.0f, 0f), Unlit(PalaceTex.Mural(24, false), Dim(Color.white), 2001), g);
            w.transform.position = new Vector3(face, 1.8f, 6.1f);
            w.transform.rotation = Quaternion.Euler(0, 270f, 0);
            var fig = Piece("BigWeaver", Meshes.Quad(1.0f, 2.4f, 0f), Unlit(null, Dim(C(40, 50, 90)), 2002), g);
            fig.transform.position = new Vector3(face + 0.01f, 1.6f, 6.1f);
            fig.transform.rotation = Quaternion.Euler(0, 270f, 0);
            Block("BigThread", Lit(null, C(236, 190, 70)), g, face - 0.02f, face + 0.03f, 1.55f, 1.62f, 4.2f, 5.6f, 1f, false);
        }
    }
}
