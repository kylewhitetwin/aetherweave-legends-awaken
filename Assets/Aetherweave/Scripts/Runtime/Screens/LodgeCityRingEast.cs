using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The residential ring, east side (owner's plan, 20 Dec; step 4). The same band as the west (LodgeCityRing), here
    /// along the inside of the east wall: x = 182 - u, v = z. The farm canoe's water lane (z -24..-16, through the East
    /// gate) and the East Causeway (z -10..-6) cross it; the quay walk and the lane hump over the canoe lane, and the
    /// causeway's walls are open where the band meets it. The east market sits north of the causeway with Kesh's home
    /// beside it; Aurelian's garden house by the wall has water steps down into the family canal. Canoes from jetties by
    /// the two water gates go out through them to landings on the east fields.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly RingSide RingEast = new RingSide { alongZ = true, face = WallX, inward = -1 };

        // the stretches of the east band (v = z): south of the canoe lane, the short stretch between it and the causeway,
        // and north of the causeway
        const float REs0 = WallZS, REs1 = -24f, REm0 = -16f, REm1 = -10f, REn0 = -6f, REn1 = WallZN;
        const float RECourtS = -142f + SouthCut, RECourtN = 150f - NorthCut;
        static readonly float[] RECrossLanes = { -82f, -40f, 52f, 110f };
        static readonly Vector2[] REGateCanals = { new Vector2(-102.5f, -97.5f), new Vector2(87.5f, 92.5f) };
        static readonly Vector2 REMarket = new Vector2(26f, 42f), REKesh = new Vector2(16f, 24f), REAurelian = new Vector2(59.5f, 70.5f);
        static readonly Vector2 REApron = new Vector2(-6f, 6f);
        static readonly Vector2 REKael = new Vector2(-72f, -60f);   // Mateo's fencing salle, by the bridge into the stonemasons' quarter
        static bool InKaelSalle(Vector3 p) { return p.x > WallX - 22f && p.x < WallX - 14f && p.z > REKael.x && p.z < REKael.y && p.y < 3f; }
        static readonly Vector2 REHild = new Vector2(-0.75f, 9.25f);   // Hildergrant's card parlour, just off the East Causeway
        static bool InHildParlour(Vector3 p) { return p.x > WallX - 22f && p.x < WallX - 14f && p.z > REHild.x && p.z < REHild.y && p.y < 3f; }   // the East gate's stair runs north along the wall from z -3
        static readonly Vector2[] REQuarterBridges = { new Vector2(-114f, -110f), new Vector2(-60f, -56f), new Vector2(70f, 74f), new Vector2(98f, 102f) };   // (step 4: the fishers' bridge moved south with their quarter)

        void BuildRingEast(Transform root)
        {
            var sd = RingEast;
            var s = Holder(root, "RingEastShell");
            var st = Holder(s, "RingEastGround");
            var laneCuts = new List<Vector2>();
            foreach (var cl in RECrossLanes) laneCuts.Add(new Vector2(cl - 2f, cl + 2f));
            foreach (var part in new[] { new Vector2(REs0, REs1), new Vector2(REm0, REm1), new Vector2(REn0, REn1) })
            {
                float v0 = part.x, v1 = part.y;
                foreach (var r in CutRuns(v0, v1, REGateCanals))
                {
                    foreach (var g in CutRuns(r.x, r.y, new[] { REApron })) RBlock(sd, "GardenStrip", mDirt ?? mPaving, st, 0f, 5f, -6f, 0f, g.x, g.y, 3f);
                    RBlock(sd, "QuayWalk", mPaving, st, 5f, 8f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "QuayKerb", mStoneDark, st, 7.7f, 8f, 0f, 0.3f, r.x, r.y, 1f);
                }
                float c0 = Mathf.Max(v0, RECourtS), c1 = Mathf.Min(v1, RECourtN);
                RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "RingLane", mPaving, st, 24f, 28f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "LaneKerb", mStoneDark, st, 27.7f, 28f, 0f, 0.3f, c0, c1, 1f);
                RBlock(sd, "CanalKerb", mStoneDark, st, 12f, 12.3f, 0f, 0.3f, c0, c1, 1f);
                // barriers: the quay walk's canal edge (it stops at z 174, where the north ring's strip runs over the end of
                // this canal), the courtyards' canal edge, the lane's edge
                foreach (var r in CutRuns(Mathf.Max(v0, WallZS + 8f), Mathf.Min(v1, WallZN - 8f), REGateCanals)) foreach (var q in CutRuns(r.x, r.y, laneCuts.ToArray())) RBarrier(sd, 7.7f, 8f, q.x, q.y);
                foreach (var q in CutRuns(c0, c1, laneCuts.ToArray())) RBarrier(sd, 12f, 12.3f, q.x, q.y);
                foreach (var q in CutRuns(c0, c1, REQuarterBridges)) RBarrier(sd, 27.7f, 28f, q.x, q.y);
                // ends: the garden strip and the courtyards stop at the canoe lane (the quay walk and the lane hump over it);
                // the courtyards stop at their own ends too
                if (v1 == REs1 || v1 == REm1) { RBarrier(sd, 0f, 5f, v1 - 0.3f, v1); RBarrier(sd, 12f, 24f, v1 - 0.3f, v1); }
                if (v0 == REm0) { RBarrier(sd, 0f, 5f, v0, v0 + 0.3f); RBarrier(sd, 12f, 24f, v0, v0 + 0.3f); }
                if (v0 == REs0) RBarrier(sd, 12f, 24f, RECourtS - 0.3f, RECourtS);   // (the lane runs on into the south side's)
                if (v1 == REn1) RBarrier(sd, 12f, 24f, RECourtN, RECourtN + 0.3f);
                foreach (var cl in RECrossLanes)
                {
                    if (cl <= v0 || cl >= v1) continue;
                    RBlock(sd, "Footbridge", mWood, st, 8f, 12f, -0.35f, 0f, cl - 2f, cl + 2f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl - 2f, cl - 1.8f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl + 1.8f, cl + 2f, 1f);
                    RBarrier(sd, 8f, 12f, cl - 2.3f, cl - 2f); RBarrier(sd, 8f, 12f, cl + 2f, cl + 2.3f);
                }
            }
            // the stair's apron: paved, from the causeway up to where the stair ends
            RBlock(sd, "StairApron", mPaving, st, 1.5f, 5f, -6f, 0f, REApron.x, REApron.y, 3f);
            RBlock(sd, "StairApron", mPaving, st, 0f, 1.5f, -6f, 0f, REApron.y - 0.6f, REApron.y, 3f);
            // over the farm canoe's lane: the quay walk and the lane hump across it
            HumpBridge(st, sd.R(4f, 8f, 0f, 1f).xMin, REs1, REm0);
            HumpBridge(st, sd.R(24f, 28f, 0f, 1f).xMin, REs1, REm0);
            // the north corner: the strip runs on over the end of the north family canal to meet the north ring's, and
            // the lane runs on north over the end of the north ring canal to meet the north lane
            Block("CornerStrip", mDirt ?? mPaving, st, WallX - 12f, WallX - 8f, -6f, 0f, WallZN - 8f, WallZN, 3f);
            Barrier(WallX - 12f, WallX - 8f, 0f, 1.6f, WallZN - 8.3f, WallZN - 8f);
            Block("RingLane", mPaving, st, WallX - 28f, WallX - 24f, -6f, 0f, WallZN - 32f, WallZN - 24f, 3f);
            Barrier(WallX - 24f, WallX - 23.7f, 0f, 1.6f, WallZN - 32f, WallZN - 24f);
            Barrier(WallX - 28.3f, WallX - 28f, 0f, 1.6f, WallZN - 32f, WallZN - 28f);
            // the quay walk humps over each water-gate canal
            foreach (var g in REGateCanals) { var a = sd.R(4f, 8f, g.x, g.y); HumpBridge(st, a.xMin, g.x, g.y); }
            // bridges over the ring canal into the two quarters
            foreach (var b in REQuarterBridges)
            {
                RBlock(sd, "RingBridge", mStone, st, 28f, 32f, -6f, 0f, b.x, b.y, 2f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.x, b.x + 0.3f, 1f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.y - 0.3f, b.y, 1f);
                RBarrier(sd, 28f, 32f, b.x - 0.3f, b.x); RBarrier(sd, 28f, 32f, b.y, b.y + 0.3f);
            }
            // Aurelian's water steps, down from the quay walk into the family canal in front of his home
            float av = (REAurelian.x + REAurelian.y) * 0.5f;
            for (int i = 0; i < 4; i++) RBlock(sd, "WaterStep", mStone, st, 8f + i * 0.6f, 8.6f + i * 0.6f, -6f, -0.3f - i * 0.3f, av - 2f, av + 2f, 1f);
            FieldLandingEast(st, 195f - EastCut, 215f - EastCut, 79f, 101f, 92f, 95f);
            FieldLandingEast(st, 195f - EastCut, 215f - EastCut, -101f, -79f, -96f, -93f);
            Merge(st);
            NameRoom("The East Ring", WallX - 32f, WallX, REs0, REn1, -1.5f, 6f);
            // a hopscotch grid chalked on the stair apron
            var chalk = Lit(null, new Color(0.92f, 0.92f, 0.88f));
            for (int k = 0; k < 7; k++)
            {
                bool pair = k == 2 || k == 4;
                for (int j = 0; j < (pair ? 2 : 1); j++)
                {
                    var sq = Piece("Hopscotch", Meshes.FlatQuad(0.55f, 0.55f), chalk, s);
                    sq.transform.position = sd.P(3.2f + (pair ? (j == 0 ? -0.3f : 0.3f) : 0f), -4.4f + k * 0.62f, 0.012f);
                }
            }
            RingEastLooks(sd);

            RingCanoeOut(s, sd, 84f, 90f, new[] { new Vector3(193.2f - EastCut, -1.45f, 90f), new Vector3(193.2f - EastCut, -1.45f, 92f) }, new Vector3(196.6f - EastCut, -1.2f, 93.5f), 90f, "To the north-east fields");
            RingCanoeOut(s, sd, -94f, -100f, new[] { new Vector3(193.2f - EastCut, -1.45f, -100f), new Vector3(193.2f - EastCut, -1.45f, -96f) }, new Vector3(196.6f - EastCut, -1.2f, -94.5f), 90f, "To the south-east fields");

            var farMat = Lit(CityTex.Plaster(), C(222, 200, 170));
            var farN = Holder(s, "RingEastFarN"); var farS = Holder(s, "RingEastFarS");
            foreach (var h in RingEastHouses()) Block("FarHouse", farMat, h.front.z > -20f ? farN : farS, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(farN); Merge(farS);
            var dn = AddDistrict("RingEastNorth", Rect.MinMaxRect(110f - EastCut, -20f, WallX + 40f, REn1 + 30f), d => BuildRingEastInside(d, true));
            var ds = AddDistrict("RingEastSouth", Rect.MinMaxRect(110f - EastCut, REs0 - 30f, WallX + 40f, -14f), d => BuildRingEastInside(d, false));
            dn.far = farN; ds.far = farS;
        }

        static bool InEastMarket(Vector3 p) { return p.x > 158f - EastCut && p.x < 169.7f - EastCut && p.z > REMarket.x && p.z < REMarket.y && p.y < 3f; }
        static bool OnAurelianSteps(Vector3 p) { return p.x > 173.5f - EastCut && p.x < 177f - EastCut && p.z > 61f && p.z < 69f && p.y < 3f; }

        /// <summary>The east ring's Look spots. Approved by the owner 20 Dec ("The east ring: lines for approval").</summary>
        void RingEastLooks(RingSide sd)
        {
            LookAt("Look at the market stalls", sd.P(22.6f, 30f), "Dried fruit, spices, cloth and copper pots. Every price is a starting offer, and everyone knows it.");
            LookAt("Look at the shrine", sd.P(16.2f, 34f), "Ehecatl, the wind, wears a beak-like mask in a blue niche. Ribbons tied to the shrine flutter even when the air is still.");
            foreach (var h in RingEastHouses())
                if (h.special == "court" && h.front.z > 60f) { LookAt("Look at the courtyard", sd.P(19f, h.front.z - 3f), "A low table in the middle of this yard holds a game board. Two old men have been playing the same game for a week."); break; }
            LookAt("Look at the water steps", sd.P(7.2f, 62.4f), "Stone steps run down into the canal, worn smooth and green at the bottom. The water is cold and very clear here.");
            LookAt("Look at the canoe lane", sd.P(26f, -26.2f), "The farm canoes glide under the humped bridges here, loaded with maize and flowers on their way in.");
            LookAt("Look at the hopscotch", sd.P(2.4f, -1f), "A paved landing at the foot of the gate stair. Someone has chalked a hopscotch grid on it.");
            LookAt("Look at the landing", new Vector3(199f - EastCut, -1.2f, 88f), "A wooden jetty on the east fields. Beyond it the chinampas run in green stripes down to the lake.");
            LookAt("Look at the landing", new Vector3(199f - EastCut, -1.2f, -88f), "A wooden jetty on the east fields. Beyond it the chinampas run in green stripes down to the lake.");
        }

        /// <summary>A field you can walk on, its dock on the west side (the mirror of FieldLanding).</summary>
        void FieldLandingEast(Transform st, float x0, float x1, float z0, float z1, float dz0, float dz1)
        {
            Barrier(x0, x1, -1.8f, -1.2f, z0, z1);
            Barrier(x0 - 0.3f, x0, -1.2f, 0.4f, z0, dz0); Barrier(x0 - 0.3f, x0, -1.2f, 0.4f, dz1, z1);
            Barrier(x1, x1 + 0.3f, -1.2f, 0.4f, z0, z1);
            Barrier(x0, x1, -1.2f, 0.4f, z0 - 0.3f, z0); Barrier(x0, x1, -1.2f, 0.4f, z1, z1 + 0.3f);
            Block("FieldDock", mWood, st, x0 - 2f, x0 + 0.4f, -1.5f, -1.15f, dz0, dz1, 1f);
            Barrier(x0 - 2f, x0, -1.2f, 0.4f, dz0 - 0.3f, dz0); Barrier(x0 - 2f, x0, -1.2f, 0.4f, dz1, dz1 + 0.3f);
        }

        // ---------- the east side's houses ----------

        List<HouseSlot> ringEastHouses;

        List<HouseSlot> RingEastHouses()
        {
            if (ringEastHouses != null) return ringEastHouses;
            var sd = RingEast;
            var list = ringEastHouses = new List<HouseSlot>();
            var rng = new System.Random(2045);
            foreach (var part in new[] { new Vector2(REs0, REs1), new Vector2(REn0, REn1) })
            {
                var gcuts = new List<Vector2>(REGateCanals) { REApron, REAurelian };
                foreach (var r in CutRuns(part.x, part.y, gcuts.ToArray()))
                {
                    float v = r.x + 0.4f;
                    while (v < r.y - 4f)
                    {
                        float w = 6f + (float)rng.NextDouble() * 3f, vb = Mathf.Min(v + w, r.y - 0.4f);
                        if (vb - v < 4f) break;
                        list.Add(MakeSlot(sd.P(5f, (v + vb) * 0.5f), sd.YawFacing(true), vb - v, 4.6f, 3.6f + (float)rng.NextDouble() * 1.6f, 7000 + list.Count, "garden"));
                        v = vb + 0.6f;
                    }
                }
                float c0 = Mathf.Max(part.x, RECourtS), c1 = Mathf.Min(part.y, RECourtN);
                var ccuts = new List<Vector2>();
                foreach (var cl in RECrossLanes) ccuts.Add(new Vector2(cl - 2f, cl + 2f));
                ccuts.Add(new Vector2(REKesh.x, REMarket.y)); ccuts.Add(new Vector2(-6f, 14.5f)); ccuts.Add(new Vector2(REKael.x - 0.5f, REKael.y + 0.5f));
                foreach (var r in CutRuns(c0, c1, ccuts.ToArray()))
                {
                    float v = r.x + 0.5f;
                    while (r.y - v >= 15f)
                    {
                        list.Add(MakeSlot(sd.P(18f, v + 4.5f), sd.YawAlong(true), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 7000 + list.Count, null));
                        list.Add(MakeSlot(sd.P(18f, v + 10.5f), sd.YawAlong(false), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 7000 + list.Count, "court"));
                        v += 15.5f;
                    }
                }
            }
            // Kesh's home beside the market, facing the lane; Aurelian's garden house by the wall, facing his water steps
            list.Add(MakeSlot(sd.P(22f, (REKesh.x + REKesh.y) * 0.5f), sd.YawFacing(true), REKesh.y - REKesh.x, 7f, 4.2f, 0, "kesh"));
            list.Add(MakeSlot(sd.P(22f, (REKael.x + REKael.y) * 0.5f), sd.YawFacing(true), REKael.y - REKael.x, 8f, 4.6f, 0, "kael"));
            list.Add(MakeSlot(sd.P(22f, (REHild.x + REHild.y) * 0.5f), sd.YawFacing(true), REHild.y - REHild.x, 8f, 4.4f, 0, "hildergrant"));
            list.Add(MakeSlot(sd.P(5f, (REAurelian.x + REAurelian.y) * 0.5f), sd.YawFacing(true), REAurelian.y - REAurelian.x - 0.8f, 4.6f, 4.6f, 0, "aurelian"));
            return list;
        }

        void BuildRingEastInside(Transform d, bool north)
        {
            var sd = RingEast;
            var st = Holder(d, north ? "RingEastNorthStatic" : "RingEastSouthStatic");
            var live = Holder(d, north ? "RingEastNorthLive" : "RingEastSouthLive");
            Color[] walls = { C(238, 222, 196), C(224, 200, 168), C(232, 214, 186), C(214, 190, 160), C(240, 230, 210) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            var town = TownRooms(RingEastHouses(), RingEast.P(18f, (REMarket.x + REMarket.y) * 0.5f), "town_kites", "town_gardener");   // two enterable townsfolk houses by the market
            foreach (var h in RingEastHouses())
            {
                if ((h.front.z > -20f) != north) continue;
                var wm = mats[n++ % mats.Length];
                string townKind; if (town.TryGetValue(h.seed, out townKind)) { TownRoom(st, live, h, wm, townKind); continue; }
                if (h.special == "kesh" || h.special == "aurelian" || h.special == "hildergrant" || h.special == "kael") { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
                if (h.special == "court") Courtyard(st, sd, h.front.z - 3f, h.seed);
                if (Quality >= 1 && h.special == "garden") RoofGarden(st, h);
                if (h.special == "garden") QuayGreens(st, h);
            }
            if (north) BuildRingEastMarket(st, live, sd);
            PlaceCitizen(live, north ? "noblewoman_macaw" : "farmer_deer", sd.P(26f, north ? 100f : -70f), 4f);
            Merge(st);
        }

        void BuildRingEastMarket(Transform st, Transform live, RingSide sd)
        {
            // a small square of everyday stalls beside Kesh's home, and the side's shrine at its back
            RBlock(sd, "MarketSquare", mPaving, st, 12.3f, 24f, 0f, 0.02f, REMarket.x, REMarket.y, 3f, false);
            for (int k = 0; k < 3; k++) Stall(st, sd.P(19.5f, REMarket.x + 3f + k * 5f), 60 + k);
            var sh = sd.P(14f, (REMarket.x + REMarket.y) * 0.5f);
            Block("ShrineBase", mStone, st, sh.x - 0.9f, sh.x + 0.9f, 0f, 0.6f, sh.z - 0.9f, sh.z + 0.9f, 1f);
            Block("ShrineNiche", mRed, st, sh.x - 0.6f, sh.x + 0.6f, 0.6f, 2.0f, sh.z - 0.6f, sh.z + 0.6f, 1f);
            var fig = Piece("ShrineFigure", Meshes.Rock(0.22f, 1740, 0.1f), Lit(CityTex.Plaster(), C(150, 190, 200)), st);
            fig.transform.position = sh + new Vector3(-0.62f, 1.1f, 0f);
            for (int k = 0; k < 4; k++) { var f = Piece("Marigold", Meshes.Rock(0.12f, 1750 + k, 0.3f), Lit(null, C(240, 150, 40)), st); f.transform.position = sh + new Vector3(-1.0f, 0.65f, -0.6f + k * 0.4f); }
            var r = sd.R(12.3f, 24f, REMarket.x, REMarket.y);
            NameRoom("The East Ring Market", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 6f);
            PlaceCitizen(live, "merchant_armadillo", sd.P(21.5f, REMarket.x + 8f), 1.5f);
        }
    }
}
