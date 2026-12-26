using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Herald's House (owner-approved 23 Dec, "Tzayul's personal area: the herald's bell loft"): a small two-storey
    /// plaster house on the east side of the temple plaza, between the temple's lowest tier (x 28) and the plaza's edge
    /// (x 36), clear of the townsfolk who walk the plaza (x 10..27). The door faces north under marigold garlands; a stair
    /// climbs the inside of the east wall to the drum loft, which is open to the temple on its west side, with a beam of
    /// festival drums: four great drums wrapped in cloth, and Tzayul's little slit drum, oiled (drums, not bells: owner, 26 Dec).
    /// </summary>
    public partial class LodgeCityScreen
    {
        const float HHx0 = 29.6f, HHx1 = 35.4f, HHz0 = -66f, HHz1 = -59.6f, HHLoft = 2.7f, HHTop = 5f;

        void BuildHeraldHouse(Transform root)
        {
            var s = Holder(root, "HeraldHouse");
            var st = Holder(s, "HeraldStatic");
            const float t = 0.22f;   // wall thickness

            // walls: south and east full height; the north wall with its door; the west wall solid downstairs only
            Block("HeraldS", mPlaster, st, HHx0, HHx1, 0f, HHTop, HHz0, HHz0 + t, 2f);
            Block("HeraldE", mPlaster, st, HHx1 - t, HHx1, 0f, HHTop, HHz0, HHz1, 2f);
            Block("HeraldN", mPlaster, st, HHx0, 31.6f, 0f, HHTop, HHz1 - t, HHz1, 2f);
            Block("HeraldN", mPlaster, st, 33.2f, HHx1, 0f, HHTop, HHz1 - t, HHz1, 2f);
            Block("HeraldLintel", mPlaster, st, 31.6f, 33.2f, 2.3f, HHTop, HHz1 - t, HHz1, 2f);
            Block("HeraldW", mPlaster, st, HHx0, HHx0 + t, 0f, HHLoft, HHz0, HHz1, 2f);
            Block("HeraldPostSW", mPlaster, st, HHx0, HHx0 + 0.4f, HHLoft, HHTop, HHz0, HHz0 + 0.4f, 1f);
            Block("HeraldPostNW", mPlaster, st, HHx0, HHx0 + 0.4f, HHLoft, HHTop, HHz1 - 0.4f, HHz1, 1f);
            // the flat roof with a red band, like the city's houses
            Block("HeraldRoof", mPlaster, st, HHx0 - 0.15f, HHx1 + 0.15f, HHTop, HHTop + 0.25f, HHz0 - 0.15f, HHz1 + 0.15f, 2f);
            Block("HeraldBand", mRed, st, HHx0 - 0.17f, HHx1 + 0.17f, HHTop - 0.35f, HHTop - 0.05f, HHz0 - 0.17f, HHz1 + 0.17f, 2f, false);

            // the loft floor (the stair's hole by the east wall, z -64..-59.8) and the railing along the open west side
            Block("LoftFloor", mWood, st, HHx0 + t, 34.2f, HHLoft - 0.15f, HHLoft, HHz0 + t, HHz1 - t, 1.5f);
            Block("LoftFloorE", mWood, st, 34.2f, HHx1 - t, HHLoft - 0.15f, HHLoft, HHz0 + t, -64f, 1.5f);
            Block("LoftRail", mWood, st, HHx0, HHx0 + 0.15f, HHLoft, HHLoft + 1.0f, HHz0 + 0.4f, HHz1 - 0.4f, 1f);
            Barrier(34.05f, 34.2f, HHLoft, HHLoft + 1.4f, -64f, HHz1 - t);   // the loft's edge beside the stair hole
            for (int i = 0; i < 10; i++)
            {
                float za = HHz1 - t - 0.2f - i * 0.4f;
                Block("HeraldStep", mWood, st, 34.2f, HHx1 - t, 0f, (i + 1) * HHLoft / 10f, za - 0.4f, za, 1f);
            }
            // the stair's open side, open beside its first three steps so you can step on from inside the door (it used to run
            // the whole length, and the stair's foot is only 0.2 m from the north wall: there was no way onto it; 23 Dec check)
            Barrier(34.05f, 34.2f, 0f, 3.4f, -64f, HHz1 - t - 0.2f - 3 * 0.4f);

            // the festival drums along the open side (owner, 26 Dec: drums, not bells; big bells are Old World): four great
            // upright drums under cloth, and Tzayul's little carved slit drum on its stand, bare and oiled
            var oiled = RenderKit.Lit(null, C(150, 92, 48), 0.6f, 0.1f);
            var cloth = Lit(CityTex.Cloth(), C(214, 196, 160));
            var skin = Lit(null, C(222, 200, 160));
            float[] dz = { -65.0f, -63.9f, -62.9f, -62.0f };
            float[] dr = { 0.4f, 0.34f, 0.3f, 0.26f };
            float[] dh = { 1.15f, 1.0f, 0.9f, 0.8f };
            for (int b = 0; b < dz.Length; b++)
            {
                Round("Drum", cloth, st, new Vector3(30.6f, HHLoft, dz[b]), dr[b], dh[b], 14, 1f, false);
                Round("DrumSkin", skin, st, new Vector3(30.6f, HHLoft + dh[b], dz[b]), dr[b] * 0.92f, 0.03f, 14, 1f, false);
            }
            Block("SlitDrumStand", mWood, st, 30.45f, 30.75f, HHLoft, HHLoft + 0.5f, -61.0f, -60.4f, 1f, false);
            Block("ApprenticeDrum", oiled, st, 30.4f, 30.8f, HHLoft + 0.5f, HHLoft + 0.78f, -61.15f, -60.25f, 1f, false);
            LookAt("Look at the drums", new Vector3(31.4f, HHLoft, -63.4f), "Four great festival drums, each wrapped in cloth like something asleep. The biggest has a patch on its skin from a festival nobody will tell you about.");
            LookAt("Look at the little drum", new Vector3(31.4f, HHLoft, -60.8f), "The apprentice drum: a little carved slit drum, oiled to a shine. It sounds first, so the big ones know when to start.");

            // the loft's things: a stool, oiling rags, a basket of marigolds; a lamp on the east wall
            Round("Stool", mWood, st, new Vector3(32.6f, HHLoft, -64.8f), 0.24f, 0.45f, 10, 1f, false);
            LBlock("Rags", Lit(CityTex.Cloth(), C(230, 220, 200)), st, 32.4f, 32.8f, HHLoft + 0.45f, HHLoft + 0.52f, -64.95f, -64.65f, 1f);
            Round("MarigoldBasket", Lit(CityTex.Wood(), C(190, 150, 90)), st, new Vector3(33.5f, HHLoft, -62.4f), 0.3f, 0.26f, 10, 1f, false);
            var marigold = Lit(null, C(240, 150, 30));
            for (int k = 0; k < 7; k++)
            {
                var f = Piece("Marigold", Meshes.Rock(0.07f, 470 + k, 0.2f), marigold, st);
                f.transform.position = new Vector3(33.5f + Mathf.Cos(k * 0.9f) * 0.17f, HHLoft + 0.3f, -62.4f + Mathf.Sin(k * 0.9f) * 0.17f);
            }
            LookAt("Look at the basket", new Vector3(33.0f, HHLoft, -61.6f), "Marigolds from the chinampa fields, for the steps. He counts them twice.");
            Torch(s, new Vector3(HHx1 - 0.35f, HHLoft + 1.5f, -62.0f), 6f, 0.22f);

            // downstairs: the herald's lectern with the city's proclamations
            LBlock("Lectern", mWood, st, 30.4f, 31.2f, 0f, 1.1f, -63.6f, -62.8f, 1f, true);
            LBlock("LecternTop", mWood, st, 30.3f, 31.3f, 1.1f, 1.18f, -63.7f, -62.7f, 1f);
            for (int k = 0; k < 4; k++) LBlock("Scroll", Lit(CityTex.Plaster(), C(236, 220, 180)), st, 30.45f + k * 0.18f, 30.6f + k * 0.18f, 1.18f, 1.28f, -63.4f, -63.0f, 1f);
            LookAt("Look at the lectern", new Vector3(31.8f, 0f, -63.2f), "The herald's lectern, stacked with the city's proclamations. Tucked under the pile, in big careful letters: a practice one with the herald's name crossed out and \"TZAYUL\" written in.");

            // marigold garlands over the door
            for (int k = 0; k < 9; k++)
            {
                float u = k / 8f;
                var f = Piece("Garland", Meshes.Rock(0.09f, 480 + k, 0.2f), marigold, st);
                f.transform.position = new Vector3(Mathf.Lerp(31.4f, 33.4f, u), 2.55f - Mathf.Sin(u * Mathf.PI) * 0.35f, HHz1 + 0.1f);
            }
            Merge(st);
            NameRoom("The Herald's House", HHx0, HHx1, HHz0, HHz1, -1f, HHLoft - 0.6f);
            NameRoom("The Drum Loft", HHx0, HHx1, HHz0, HHz1, HHLoft - 0.6f, HHTop);
        }
    }
}
