using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The residential ring (owner's plan, 20 Dec): a band of homes 32 m deep between the trade quarters and the outer
    /// walls. Across the band, measured inward from the wall's inner face (u): garden houses (u 0..5) facing a quay walk
    /// (5..8) on a narrow family canal (8..12) with moored canoes; courtyard homes in pairs round shared courtyards
    /// (12..24); the ring lane (24..28); and the ring canal (28..32) along the quarters' outer quays. Along the band (v)
    /// cross lanes cut through the courtyards and bridge the family canal. Each side is written in (u, v) and mapped
    /// onto the world by a RingSide. First side: the west (x -182..-150), with the school, Elden's and Thane's homes, a
    /// neighbourhood market and its shrine, and canoes out through the two water gates to landings on the fields.
    /// </summary>
    public partial class LodgeCityScreen
    {
        struct RingSide
        {
            public bool alongZ; public float face; public int inward;   // west: x = -182 + u, v = z
            public Vector3 P(float u, float v, float y = 0f) { float c = face + inward * u; return alongZ ? new Vector3(c, y, v) : new Vector3(v, y, c); }
            public Rect R(float u0, float u1, float v0, float v1)
            {
                float a = face + inward * u0, b = face + inward * u1;
                float c0 = Mathf.Min(a, b), c1 = Mathf.Max(a, b);
                return alongZ ? Rect.MinMaxRect(c0, v0, c1, v1) : Rect.MinMaxRect(v0, c0, v1, c1);
            }
            /// <summary>The yaw for a house whose front faces +u (inward) or -u.</summary>
            public float YawFacing(bool towardInside)
            {
                int d = towardInside ? inward : -inward;
                Vector3 dir = alongZ ? new Vector3(d, 0f, 0f) : new Vector3(0f, 0f, d);
                return Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            }
            /// <summary>The yaw for a house whose front faces +v or -v.</summary>
            public float YawAlong(bool towardPlusV)
            {
                int d = towardPlusV ? 1 : -1;
                Vector3 dir = alongZ ? new Vector3(0f, 0f, d) : new Vector3(d, 0f, 0f);
                return Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            }
        }

        static readonly RingSide RingWest = new RingSide { alongZ = true, face = -WallXW, inward = 1 };

        void RBlock(RingSide sd, string name, Material m, Transform p, float u0, float u1, float y0, float y1, float v0, float v1, float uv = 2f, bool solid = true)
        {
            var r = sd.R(u0, u1, v0, v1);
            Block(name, m, p, r.xMin, r.xMax, y0, y1, r.yMin, r.yMax, uv, solid);
        }

        void RBarrier(RingSide sd, float u0, float u1, float v0, float v1, float y0 = 0f, float y1 = 1.6f)
        {
            if (v1 <= v0) return;
            var r = sd.R(u0, u1, v0, v1);
            Barrier(r.xMin, r.xMax, y0, y1, r.yMin, r.yMax);
        }

        // ---------- the west side ----------

        // the stretches of the west band (v = z): south of the West Causeway and north of it (Bram's canoe lane runs
        // along z -12.8, so the north stretch starts at -8 and is reached by humped bridges)
        const float RWs0 = WallZS, RWs1 = -18.25f, RWn0 = -8f, RWn1 = WallZN;
        const float RWCourtS = -142f + SouthCut, RWCourtN = 150f - NorthCut;          // the courtyards and lane stop here; the corners are the north and south sides'
        static readonly float[] RWCrossLanes = { -82f, -40f, 30f, 66f };
        static readonly Vector2[] RWGateCanals = { new Vector2(-102.5f, -97.5f), new Vector2(87.5f, 92.5f) };
        static readonly Vector2 RWSchool = new Vector2(-6f, 18f), RWMarket = new Vector2(-64f, -44f), RWGrove = new Vector2(48f, 60f);
        static readonly Vector2[] RWQuarterBridges = { new Vector2(-114f, -110f), new Vector2(-58f, -54f), new Vector2(34f, 38f), new Vector2(118f, 122f) };

        static bool InRingWest(Vector3 p) { return p.x > -WallXW - 0.5f && p.x < -WallXW + 32f && p.z > RWs0 && p.z < RWn1; }

        void BuildRingWest(Transform root)
        {
            var sd = RingWest;
            var s = Holder(root, "RingWestShell");
            var st = Holder(s, "RingWestGround");
            foreach (var part in new[] { new Vector2(RWs0, RWs1), new Vector2(RWn0, RWn1) })
            {
                float v0 = part.x, v1 = part.y;
                // the garden-house strip and the quay walk, cut at the two water-gate canals
                var runs = CutRuns(v0, v1, RWGateCanals);
                foreach (var r in runs)
                {
                    RBlock(sd, "GardenStrip", mDirt ?? mPaving, st, 0f, 5f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "QuayWalk", mPaving, st, 5f, 8f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "QuayKerb", mStoneDark, st, 7.7f, 8f, 0f, 0.3f, r.x, r.y, 1f);
                }
                // the courtyards and the ring lane (not in the corners)
                float c0 = Mathf.Max(v0, RWCourtS), c1 = Mathf.Min(v1, RWCourtN);
                RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "RingLane", mPaving, st, 24f, 28f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "LaneKerb", mStoneDark, st, 27.7f, 28f, 0f, 0.3f, c0, c1, 1f);
                RBlock(sd, "CanalKerb", mStoneDark, st, 12f, 12.3f, 0f, 0.3f, c0, c1, 1f);
                // barriers: the quay walk's canal edge and the courtyards' canal edge, open at the cross lanes' footbridges
                var laneCuts = new List<Vector2>();
                foreach (var cl in RWCrossLanes) if (cl > v0 && cl < v1) laneCuts.Add(new Vector2(cl - 2f, cl + 2f));
                // (the north stretch's quay edge stops at z 174, where the north ring's strip runs over the end of this canal)
                foreach (var r in CutRuns(Mathf.Max(v0, WallZS + 8f), Mathf.Min(v1, WallZN - 8f), RWGateCanals)) foreach (var q in CutRuns(r.x, r.y, laneCuts.ToArray())) RBarrier(sd, 7.7f, 8f, q.x, q.y);
                foreach (var q in CutRuns(c0, c1, laneCuts.ToArray())) RBarrier(sd, 12f, 12.3f, q.x, q.y);
                foreach (var q in CutRuns(c0, c1, RWQuarterBridges)) RBarrier(sd, 27.7f, 28f, q.x, q.y);
                // the cross lanes' footbridges over the family canal
                foreach (var cl in RWCrossLanes)
                {
                    if (cl <= v0 || cl >= v1) continue;
                    RBlock(sd, "Footbridge", mWood, st, 8f, 12f, -0.35f, 0f, cl - 2f, cl + 2f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl - 2f, cl - 1.8f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl + 1.8f, cl + 2f, 1f);
                    RBarrier(sd, 8f, 12f, cl - 2.3f, cl - 2f); RBarrier(sd, 8f, 12f, cl + 2f, cl + 2.3f);
                }
                // the ends of each stretch (water beyond)
                RBarrier(sd, 5f, 8f, v0 - 0.3f, v0); RBarrier(sd, 5f, 8f, v1, v1 + 0.3f);
            }
            // the quay walk humps over each water-gate canal, just inside the wall
            foreach (var g in RWGateCanals) { var a = sd.R(4f, 8f, g.x, g.y); HumpBridge(st, a.xMin, g.x, g.y); }
            // the north stretch is reached from the causeway by humped bridges over Bram's canoe lane, for the quay walk and the lane
            HumpBridge(st, sd.R(4f, 8f, 0f, 1f).xMin, CwZ1, RWn0);
            HumpBridge(st, sd.R(24f, 28f, 0f, 1f).xMin, CwZ1, RWn0);
            // bridges over the ring canal into the two quarters
            foreach (var b in RWQuarterBridges)
            {
                RBlock(sd, "RingBridge", mStone, st, 28f, 32f, -6f, 0f, b.x, b.y, 2f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.x, b.x + 0.3f, 1f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.y - 0.3f, b.y, 1f);
                RBarrier(sd, 28f, 32f, b.x - 0.3f, b.x); RBarrier(sd, 28f, 32f, b.y, b.y + 0.3f);
            }
            // the walkable landings out on the fields for the two water-gate canoes
            FieldLanding(st, -215f + WestCut, -195f + WestCut, 79f, 101f, 92f, 95f);
            FieldLanding(st, -215f + WestCut, -195f + WestCut, -101f, -79f, -96f, -93f);
            Merge(st);
            NameRoom("The West Ring", -WallXW, -WallXW + 32f, RWs0, RWn1, -1.5f, 6f);
            RingWestLooks(sd);
            BuildMoonTerrace(s);

            // canoes: one at each water gate, out through the gate to a landing on the fields
            RingCanoe(s, sd, 84f, 90f, new Vector3(-193.6f + WestCut, 0f, 93.5f), "To the north-west fields");
            RingCanoe(s, sd, -94f, -100f, new Vector3(-193.6f + WestCut, 0f, -94.5f), "To the south-west fields");

            var farMat = Lit(CityTex.Plaster(), C(222, 200, 170));
            var farN = Holder(s, "RingWestFarN"); var farS = Holder(s, "RingWestFarS");
            foreach (var h in RingWestHouses()) Block("FarHouse", farMat, h.front.z > -12f ? farN : farS, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(farN); Merge(farS);
            var dn = AddDistrict("RingWestNorth", Rect.MinMaxRect(-WallXW - 40f, -20f, -110f + WestCut, RWn1 + 30f), d => BuildRingWestInside(d, true));
            var ds = AddDistrict("RingWestSouth", Rect.MinMaxRect(-WallXW - 40f, RWs0 - 30f, -110f + WestCut, -10f), d => BuildRingWestInside(d, false));
            dn.far = farN; ds.far = farS;
        }

        /// <summary>The parts of v0..v1 that aren't inside any of the cuts.</summary>
        static List<Vector2> CutRuns(float v0, float v1, Vector2[] cuts)
        {
            var runs = new List<Vector2> { new Vector2(v0, v1) };
            foreach (var c in cuts)
            {
                var next = new List<Vector2>();
                foreach (var r in runs)
                {
                    if (c.y <= r.x || c.x >= r.y) { next.Add(r); continue; }
                    if (c.x > r.x) next.Add(new Vector2(r.x, c.x));
                    if (c.y < r.y) next.Add(new Vector2(c.y, r.y));
                }
                runs = next;
            }
            return runs;
        }

        /// <summary>A field you can walk on (like the farm landing): a floor, barriers round it, a dock on its east side.</summary>
        void FieldLanding(Transform st, float x0, float x1, float z0, float z1, float dz0, float dz1)
        {
            Barrier(x0, x1, -1.8f, -1.2f, z0, z1);
            Barrier(x1, x1 + 0.3f, -1.2f, 0.4f, z0, dz0); Barrier(x1, x1 + 0.3f, -1.2f, 0.4f, dz1, z1);
            Barrier(x0 - 0.3f, x0, -1.2f, 0.4f, z0, z1);
            Barrier(x0, x1, -1.2f, 0.4f, z0 - 0.3f, z0); Barrier(x0, x1, -1.2f, 0.4f, z1, z1 + 0.3f);
            Block("FieldDock", mWood, st, x1 - 0.4f, x1 + 2f, -1.5f, -1.15f, dz0, dz1, 1f);
            Barrier(x1, x1 + 2f, -1.2f, 0.4f, dz0 - 0.3f, dz0); Barrier(x1, x1 + 2f, -1.2f, 0.4f, dz1, dz1 + 0.3f);
        }

        /// <summary>A canoe moored in the family canal at v, its jetty on the quay walk; the ride goes along the canal to the
        /// water gate at gateV, out through it, and over to a field's dock. It waits while the gate is shut.</summary>
        void RingCanoe(Transform s, RingSide sd, float v, float gateV, Vector3 fieldDock, string trip)
        {
            RBlock(sd, "Jetty", mWood, s, 6.5f, 9.2f, -0.35f, 0f, v - 0.8f, v + 0.8f, 1f);
            var start = sd.P(10f, v, -1.45f);
            var route = new[] { start, sd.P(10f, gateV, -1.45f), sd.P(-6f, gateV, -1.45f), new Vector3(fieldDock.x + 1.2f, -1.45f, gateV), new Vector3(fieldDock.x + 1.2f, -1.45f, fieldDock.z - 1.6f) };
            Canoe(s, start, 0f, false);
            var boat = canoes[canoes.Count - 1];
            boat.route = route; boat.dockA = sd.P(7f, v, 0f); boat.dockB = new Vector3(fieldDock.x - 3f, -1.2f, fieldDock.z);
            boat.yawA = sd.YawFacing(false); boat.yawB = 270f; boat.trip = trip; boat.gateAt = gateV;
        }

        // ---------- the west side's houses ----------

        List<HouseSlot> ringWestHouses;

        List<HouseSlot> RingWestHouses()
        {
            if (ringWestHouses != null) return ringWestHouses;
            var sd = RingWest;
            var list = ringWestHouses = new List<HouseSlot>();
            var rng = new System.Random(2043);
            foreach (var part in new[] { new Vector2(RWs0, RWs1), new Vector2(RWn0, RWn1) })
            {
                // garden houses along the wall, fronts on the quay walk (not over the gate canals, the grove or the stair landing)
                var gcuts = new List<Vector2>(RWGateCanals) { RWGrove, new Vector2(-31f, -18f), new Vector2(39.4f, 48f), new Vector2(LTz0 - 1f, LSz0 + 9.4f) };   // the West gate's stair; Thane's home; under Lucien's terrace and its stair
                foreach (var r in CutRuns(part.x, part.y, gcuts.ToArray()))
                {
                    float v = r.x + 0.4f;
                    while (v < r.y - 4f)
                    {
                        float w = 6f + (float)rng.NextDouble() * 3f, vb = Mathf.Min(v + w, r.y - 0.4f);
                        if (vb - v < 4f) break;
                        list.Add(MakeSlot(sd.P(5f, (v + vb) * 0.5f), sd.YawFacing(true), vb - v, 4.6f, 3.6f + (float)rng.NextDouble() * 1.6f, 5000 + list.Count, null));
                        v = vb + 0.6f;
                    }
                }
                // courtyard compounds: pairs of homes facing each other across a shared courtyard, between the cross lanes
                float c0 = Mathf.Max(part.x, RWCourtS), c1 = Mathf.Min(part.y, RWCourtN);
                var ccuts = new List<Vector2>();
                foreach (var cl in RWCrossLanes) ccuts.Add(new Vector2(cl - 2f, cl + 2f));
                ccuts.Add(RWSchool); ccuts.Add(RWMarket); ccuts.Add(new Vector2(19f, 28f));   // Elden's home sits by the school
                foreach (var r in CutRuns(c0, c1, ccuts.ToArray()))
                {
                    float v = r.x + 0.5f;
                    while (r.y - v >= 15f)
                    {
                        // one compound: a home on its low-v side facing +v and one on its high-v side facing -v, 6 m of courtyard between
                        list.Add(MakeSlot(sd.P(18f, v + 4.5f), sd.YawAlong(true), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 5000 + list.Count, null));
                        list.Add(MakeSlot(sd.P(18f, v + 10.5f), sd.YawAlong(false), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 5000 + list.Count, "court"));
                        v += 15.5f;
                    }
                }
            }
            // Thane's garden house, beside his grove, facing the quay walk
            list.Add(MakeSlot(sd.P(5f, 43.75f), sd.YawFacing(true), 7.6f, 5f, 4.0f, 0, "thane"));
            // Elden's home, beside the school, facing the lane
            list.Add(MakeSlot(sd.P(22f, 23.5f), sd.YawFacing(true), 8f, 7f, 4.2f, 0, "elden"));
            return list;
        }

        void BuildRingWestInside(Transform d, bool north)
        {
            var sd = RingWest;
            var st = Holder(d, north ? "RingWestNorthStatic" : "RingWestSouthStatic");
            var live = Holder(d, north ? "RingWestNorthLive" : "RingWestSouthLive");
            Color[] walls = { C(238, 222, 196), C(224, 200, 168), C(232, 214, 186), C(214, 190, 160), C(240, 230, 210) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            var town = TownRooms(RingWestHouses(), RingWest.P(18f, (RWMarket.x + RWMarket.y) * 0.5f), "town_tortilla", "town_farmhome");   // two enterable townsfolk houses by the market
            foreach (var h in RingWestHouses())
            {
                bool isNorth = h.front.z > -12f;
                if (isNorth != north) continue;
                var wm = mats[n++ % mats.Length];
                string townKind; if (town.TryGetValue(h.seed, out townKind)) { TownRoom(st, live, h, wm, townKind); continue; }
                if (h.special == "thane" || h.special == "elden") { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
                if (h.special == "court") Courtyard(st, sd, h.front.z - 3f, h.seed);
                if (Quality >= 1 && h.front.x < -WallXW + 6f) RoofGarden(st, h);
                if (h.front.x < -WallXW + 6f) QuayGreens(st, h);
            }
            if (north) { BuildRingSchool(st, live, sd); BuildThaneGrove(st, sd); }
            else BuildRingWestMarket(st, live, sd);
            PlaceCitizen(live, north ? "noblewoman_macaw" : "farmer_deer", sd.P(26f, north ? 80f : -100f), 4f);
            Merge(st);
        }

        // Lucien's moon terrace (approved 20 Dec, "Bartholomew and Lucien: personal areas"): built out from the top of the west
        // wall over the north-west ring's garden strip, facing east over the city; its own stair runs up the wall just north
        const float LTz0 = 104f, LTz1 = 112f,   // (step 4: 14 m south, clear of the new north corner)
                     LTx1 = -WallXW + 5.5f, LSz0 = 114f;
        static bool OnMoonTerrace(Vector3 p) { return p.x > -WallXW - 0.5f && p.x < LTx1 && p.z > LTz0 && p.z < LTz1 && p.y > CityWallH - 0.8f; }

        void BuildMoonTerrace(Transform s)
        {
            var st = Holder(s, "MoonTerrace");
            float y = CityWallH, x0 = -WallXW, x1 = LTx1;
            Block("TerraceFloor", mStone, st, x0, x1, y - 0.4f, y, LTz0, LTz1, 2f);
            Block("TerraceEdge", mFrieze, st, x0, x1 + 0.05f, y - 0.4f, y - 0.1f, LTz0 - 0.05f, LTz1 + 0.05f, 0.6f, false);
            foreach (float pz in new[] { LTz0 + 1f, LTz1 - 1f }) Block("TerracePillar", mStone, st, x1 - 0.9f, x1 - 0.3f, 0f, y - 0.4f, pz - 0.3f, pz + 0.3f, 1f);
            // a low parapet on the three open sides
            Block("Parapet", mStone, st, x1 - 0.3f, x1, y, y + 0.6f, LTz0, LTz1, 1f); Barrier(x1 - 0.3f, x1, y, y + 1.6f, LTz0, LTz1);
            Block("Parapet", mStone, st, x0, x1, y, y + 0.6f, LTz0 - 0.3f, LTz0, 1f); Barrier(x0, x1, y, y + 1.6f, LTz0 - 0.3f, LTz0);
            Block("Parapet", mStone, st, x0, x1, y, y + 0.6f, LTz1, LTz1 + 0.3f, 1f); Barrier(x0, x1, y, y + 1.6f, LTz1, LTz1 + 0.3f);
            // white roses in pots along the parapet
            var white = Lit(null, C(248, 246, 240)); var leaf = Lit(null, C(60, 110, 60)); var pot = Lit(CityTex.Plaster(), C(170, 110, 76));
            for (int k = 0; k < 5; k++)
            {
                var at = new Vector3(x1 - 0.7f, y, LTz0 + 0.9f + k * 1.55f);
                Round("RosePot", pot, st, at, 0.22f, 0.35f, 10, 1f, false);
                var bush = Piece("RoseLeaves", Meshes.Rock(0.3f, 2500 + k, 0.3f), leaf, st); bush.transform.position = at + new Vector3(0f, 0.55f, 0f);
                for (int j = 0; j < 3; j++) { var r = Piece("WhiteRose", Meshes.Rock(0.08f, 2510 + k * 3 + j, 0.2f), white, st); r.transform.position = at + new Vector3(Mathf.Sin(j * 2.1f) * 0.18f, 0.72f + j * 0.05f, Mathf.Cos(j * 2.1f) * 0.18f); }
            }
            // the kneeling stone, worn in two places, and two low lanterns
            Block("KneelingStone", mStoneDark, st, x0 + 2.2f, x0 + 3.0f, y, y + 0.12f, (LTz0 + LTz1) * 0.5f - 0.5f, (LTz0 + LTz1) * 0.5f + 0.5f, 1f, false);
            foreach (float lz in new[] { LTz0 + 0.6f, LTz1 - 0.6f })
            {
                Block("LanternPost", mWood, st, x0 + 0.6f, x0 + 0.75f, y, y + 1.1f, lz - 0.07f, lz + 0.07f, 1f, false);
                Torch(st, new Vector3(x0 + 0.68f, y + 1.25f, lz), 6f, 0.45f, y);
            }
            // the stair up the inside of the wall, just north of the terrace
            WallStair(st, true, -WallXW, LSz0, 1);
            NameRoom("Lucien's Moon Terrace", x0, x1, LTz0, LTz1, CityWallH - 1f, CityWallH + 4f);
            // approved 20 Dec ("Bartholomew and Lucien: personal areas")
            float mz = (LTz0 + LTz1) * 0.5f;
            LookAt("Look at the white roses", new Vector3(x1 - 1.4f, y, LTz0 + 2.4f), "White roses in clay pots, pale as moonlight. Nobody else in the city grows them. He waters them by hand.");
            LookAt("Look at the kneeling stone", new Vector3(x0 + 3.6f, y, mz), "A flat stone worn smooth in two places, just where knees would go. He kneels here by choice.");
            LookAt("Look at the view", new Vector3(x1 - 1.4f, y, LTz1 - 2.2f), "The whole city spread out below: canals silver, roofs dark, the temple fires small and orange.");
            LookAt("Look at the torches", new Vector3(x0 + 1.4f, y, LTz0 + 1.2f), "Two small torches, lit at dusk. He keeps them low, so they don't outshine the moon.");
        }

        static bool InRingSchool(Vector3 p) { return p.x > -169f + WestCut && p.x < -161f + WestCut && p.z > 4f && p.z < 18f && p.y < 3f; }
        static bool InThaneGrove(Vector3 p) { return p.x > -182f + WestCut && p.x < -173.5f + WestCut && p.z > 46f && p.z < 61f && p.y < 3f; }

        /// <summary>The west ring's Look spots. Approved by the owner 20 Dec ("The west ring: lines for approval").</summary>
        void RingWestLooks(RingSide sd)
        {
            LookAt("Look at the school", sd.P(19.4f, 9f), "A long low hall with its doors thrown open. Rows of reed mats, a stack of lime-white boards, and a smell of paint and pine smoke.");
            LookAt("Look at the boards", sd.P(15.2f, 13f), "Sums, sums, a very good owl, more sums. Someone has written ELDEN IS AN OWL in the corner, and someone else has corrected the spelling.");
            LookAt("Look at the school yard", sd.P(22f, -1.2f), "A beaten-earth yard with a ball court chalked on it. The lines have been redrawn so many times they glow.");
            Vector3 court = Vector3.zero, roof = Vector3.zero; bool hasCourt = false, hasRoof = false;
            foreach (var h in RingWestHouses())
            {
                if (!hasCourt && h.special == "court" && h.front.z > 60f) { court = sd.P(19f, h.front.z - 3f); hasCourt = true; }
                if (!hasRoof && h.special == null && h.front.x < -WallXW + 6f && h.front.z > 100f) { roof = h.front + new Vector3(1.6f, 0f, 0f); hasRoof = true; }
            }
            if (hasCourt) LookAt("Look at the courtyard", court, "Two homes share one yard: a garden plot, a grinding stone, and a line of washing that snaps in the wind.");
            if (hasRoof) LookAt("Look at the roof garden", roof, "Squash vines spill off the roof and down the wall. Somebody's lunch is growing up there.");
            LookAt("Look at the market stalls", sd.P(22.6f, -58f), "Maize cakes, salt, peppers, thread and pots: the little things a street needs, and none of the shouting of the big market.");
            LookAt("Look at the shrine", sd.P(16.2f, -54f), "Chicomecoatl, keeper of the maize and the household, sits in a niche of painted clay. Families leave her the first cob of each harvest.");
            LookAt("Look at the grove", sd.P(6.5f, 52f), "Rows of saplings in wicker collars, each tagged with a scrap of bark. Every tag has a name on it, and none of them are tree names.");
            LookAt("Look at the potted oak", sd.P(6.5f, 58.4f), "An oak in a great clay pot, far from any forest. Its leaves are the only ones in the city that turn red in autumn.");
            LookAt("Look at the quay walk", sd.P(6.5f, -120f), "A narrow stone walk along the family canal. Children fish from it with string and very little hope.");
            LookAt("Look at the landing", new Vector3(-199f + WestCut, -1.2f, 88f), "A wooden jetty at the edge of the west fields. Beyond it, rows of maize run all the way to the lake.");
            LookAt("Look at the landing", new Vector3(-199f + WestCut, -1.2f, -88f), "A wooden jetty at the edge of the west fields. Beyond it, rows of maize run all the way to the lake.");
        }

        /// <summary>The courtyard between a pair of homes: a garden plot, a laundry line, a grinding stone, a ball.</summary>
        void Courtyard(Transform st, RingSide sd, float vc, int seed)
        {
            var leaf = Lit(null, C(80, 140, 64));
            RBlock(sd, "GardenPlot", mDirt ?? mWood, st, 13f, 16f, 0f, 0.2f, vc - 2f, vc + 2f, 1f, false);
            for (int k = 0; k < 4; k++) { var pl = Piece("Maize", Meshes.Rock(0.22f, 1200 + seed + k, 0.3f), leaf, st); pl.transform.position = sd.P(14.5f, vc - 1.5f + k, 0.5f); pl.transform.localScale = new Vector3(0.6f, 2.2f, 0.6f); }
            var a = sd.P(17f, vc - 2.5f); var b = sd.P(17f, vc + 2.5f);
            Block("LinePost", mWood, st, a.x - 0.06f, a.x + 0.06f, 0f, 1.9f, a.z - 0.06f, a.z + 0.06f, 1f, false);
            Block("LinePost", mWood, st, b.x - 0.06f, b.x + 0.06f, 0f, 1.9f, b.z - 0.06f, b.z + 0.06f, 1f, false);
            Color[] cloth = { new Color(0.85f, 0.3f, 0.25f), new Color(0.95f, 0.85f, 0.6f), new Color(0.3f, 0.5f, 0.75f) };
            for (int k = 0; k < 3; k++)
            {
                var c = Piece("Laundry", Meshes.Quad(0.8f, 0.9f, -0.45f), Lit(CityTex.Cloth(), cloth[(seed + k) % 3]), st);
                c.transform.position = sd.P(17f, vc - 1.4f + k * 1.4f, 1.85f); c.transform.rotation = Quaternion.Euler(0f, sd.alongZ ? 90f : 0f, 0f);
                swayFlags.Add(c.transform);
            }
            var metate = sd.P(21f, vc);
            Block("GrindingStone", mStoneDark, st, metate.x - 0.4f, metate.x + 0.4f, 0f, 0.3f, metate.z - 0.25f, metate.z + 0.25f, 1f, false);
            var ball = Piece("Ball", Meshes.Rock(0.14f, 1300 + seed, 0.02f), Lit(null, C(60, 50, 44)), st);
            ball.transform.position = sd.P(20f, vc + 1.6f, 0.14f);
            // a nopal by the plot and an agave by the grinding stone (the nature models; nothing if they're missing)
            NatureSucculent(st, sd.P(13.6f, vc + 2.7f), seed, 0);
            NatureSucculent(st, sd.P(22.6f, vc - 1.8f), seed + 1, seed % 2 == 0 ? 2 : 1);
        }

        void RoofGarden(Transform st, HouseSlot h)
        {
            var leaf = Lit(null, C(90, 150, 70));
            var c = (h.a + h.b) * 0.5f;
            // potted nopal and agave on the roof when the models are in, else the old leafy lumps
            if (NatureSucculent(st, new Vector3(c.x, h.h + 0.14f, c.z), h.seed, 0))
            {
                var rot = Quaternion.Euler(0f, h.yaw, 0f);
                NatureSucculent(st, new Vector3(c.x, h.h + 0.14f, c.z) + rot * new Vector3(Mathf.Min(1.4f, h.w * 0.3f), 0f, 0f), h.seed + 2, 2);
                // squash: broad leaves leaning out over the front parapet, as if the vines spill off the roof
                for (int k = 0; k < 2; k++)
                {
                    var at = new Vector3(c.x, h.h + 0.14f, c.z) + rot * new Vector3((k == 0 ? -1f : 0.2f) * Mathf.Min(1.4f, h.w * 0.3f), 0f, -h.d * 0.5f + 0.4f);
                    var sq = PlaceNature("Plant_1_Big", st, at, 0f, 1f);
                    if (sq != null) sq.rotation = rot * Quaternion.Euler(-35f, 0f, 0f) * Quaternion.Euler(0f, (h.seed + k) * 47f, 0f);
                }
                return;
            }
            for (int k = 0; k < 3; k++)
            {
                var p = Piece("RoofPlant", Meshes.Rock(0.4f, 1400 + h.seed + k, 0.3f), leaf, st);
                p.transform.position = new Vector3(c.x + (k - 1) * 0.3f, h.h + 0.5f, c.z + (k - 1) * Mathf.Min(1.6f, h.w * 0.25f));
            }
        }

        void BuildRingSchool(Transform st, Transform live, RingSide sd)
        {
            // the telpochcalli: a long hall along the band, open on the lane side under a beamed porch, and a yard for games
            float v0 = 4f, v1 = 18f;
            RBlock(sd, "SchoolWall", mPlaster, st, 13f, 13.4f, 0f, 4.6f, v0, v1, 2f);                 // back wall (canal side)
            RBlock(sd, "SchoolWall", mPlaster, st, 13f, 21f, 0f, 4.6f, v0, v0 + 0.4f, 2f);
            RBlock(sd, "SchoolWall", mPlaster, st, 13f, 21f, 0f, 4.6f, v1 - 0.4f, v1, 2f);
            RBlock(sd, "SchoolRoof", mStone, st, 12.8f, 21.4f, 4.6f, 4.8f, v0 - 0.2f, v1 + 0.2f, 2f);
            RBlock(sd, "SchoolFret", mFrieze, st, 12.8f, 21.4f, 3.9f, 4.6f, v0 - 0.22f, v1 + 0.22f, 0.7f, false);
            for (int k = 0; k < 4; k++) RBlock(sd, "PorchPost", mWood, st, 20.6f, 21f, 0f, 4.6f, v0 + 0.6f + k * 4.1f, v0 + 0.9f + k * 4.1f, 1f);
            for (int k = 0; k < 3; k++) RBlock(sd, "Bench", mWood, st, 15.5f + k * 1.6f, 16f + k * 1.6f, 0f, 0.45f, v0 + 1.5f, v1 - 1.5f, 1f);
            RBlock(sd, "TeachingPlatform", mStone, st, 13.4f, 14.8f, 0f, 0.4f, v0 + 3f, v1 - 3f, 1f);
            var slate = sd.P(13.45f, (v0 + v1) * 0.5f, 2f);
            var board = Piece("Slate", Meshes.Quad(3f, 1.4f, 0f), Lit(null, C(40, 44, 42)), st);
            board.transform.position = slate; board.transform.rotation = Quaternion.Euler(0f, sd.YawFacing(false) + 180f, 0f);
            // the yard: packed earth, a ring of stones for games, a tall pole
            RBlock(sd, "SchoolYard", mDirt ?? mSand, st, 13f, 24f, 0f, 0.02f, -6f, 3.6f, 2f, false);
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI * 2f / 10f;
                var stn = Piece("YardStone", Meshes.Rock(0.22f, 1500 + k, 0.2f), mStone, st);
                stn.transform.position = sd.P(18.5f + Mathf.Cos(a) * 2.6f, -1.2f + Mathf.Sin(a) * 2.6f, 0.1f);
            }
            var pole = sd.P(22.5f, -4.5f);
            Round("YardPole", mWood, st, pole, 0.12f, 5f, 8, 1f);
            var r = sd.R(13f, 21f, v0, v1);
            NameRoom("The School", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 4.6f);
            var y = sd.R(13f, 24f, -6f, 3.6f);
            NameRoom("The School Yard", y.xMin, y.xMax, y.yMin, y.yMax, -1.5f, 6f);
        }

        void BuildThaneGrove(Transform st, RingSide sd)
        {
            // Thane's young grove beside his garden house: saplings in rows, one older oak he brought in a pot
            var leaf = Lit(null, C(70, 130, 60));
            RBlock(sd, "GroveSoil", mDirt ?? mWood, st, 0.4f, 5f, 0.01f, 0.08f, RWGrove.x, RWGrove.y, 2f, false);
            for (int k = 0; k < 8; k++)
            {
                var p = sd.P(1.4f + (k % 2) * 2.2f, RWGrove.x + 1.2f + (k / 2) * 2.8f);
                Block("SaplingTrunk", mBark ?? mWood, st, p.x - 0.04f, p.x + 0.04f, 0f, 1.1f, p.z - 0.04f, p.z + 0.04f, 1f, false);
                var c = Piece("Sapling", Meshes.Rock(0.35f, 1600 + k, 0.3f), leaf, st); c.transform.position = p + new Vector3(0f, 1.25f, 0f);
            }
            var oak = sd.P(2.6f, RWGrove.y - 1.6f);
            Round("OakPot", Lit(CityTex.Plaster(), C(170, 110, 76)), st, oak, 0.7f, 0.7f, 14, 1f);
            Block("OakTrunk", mBark ?? mWood, st, oak.x - 0.15f, oak.x + 0.15f, 0.7f, 2.6f, oak.z - 0.15f, oak.z + 0.15f, 1f, false);
            var crown = Piece("OakCrown", Meshes.Rock(1.2f, 1610, 0.3f), leaf, st); crown.transform.position = oak + new Vector3(0f, 3f, 0f);
            var g = sd.R(0f, 5f, RWGrove.x, RWGrove.y);
            NameRoom("Thane's Grove", g.xMin, g.xMax, g.yMin, g.yMax, -1.5f, 5f);
        }

        void BuildRingWestMarket(Transform st, Transform live, RingSide sd)
        {
            // a small square of everyday stalls, and the side's shrine at its back
            RBlock(sd, "MarketSquare", mPaving, st, 12.3f, 24f, 0f, 0.02f, RWMarket.x, RWMarket.y, 3f, false);
            for (int k = 0; k < 4; k++) Stall(st, sd.P(19f, RWMarket.x + 3f + k * 4.6f), 40 + k);
            var sh = sd.P(14f, (RWMarket.x + RWMarket.y) * 0.5f);
            Block("ShrineBase", mStone, st, sh.x - 0.9f, sh.x + 0.9f, 0f, 0.6f, sh.z - 0.9f, sh.z + 0.9f, 1f);
            Block("ShrineNiche", mRed, st, sh.x - 0.6f, sh.x + 0.6f, 0.6f, 2.0f, sh.z - 0.6f, sh.z + 0.6f, 1f);
            var fig = Piece("HouseholdFigure", Meshes.Rock(0.22f, 1700, 0.1f), Lit(CityTex.Plaster(), C(190, 140, 100)), st);
            fig.transform.position = sh + new Vector3(0.62f, 1.1f, 0f);
            for (int k = 0; k < 4; k++) { var f = Piece("Marigold", Meshes.Rock(0.12f, 1710 + k, 0.3f), Lit(null, C(240, 150, 40)), st); f.transform.position = sh + new Vector3(1.0f, 0.65f, -0.6f + k * 0.4f); }
            var r = sd.R(12.3f, 24f, RWMarket.x, RWMarket.y);
            NameRoom("The West Ring Market", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 6f);
            PlaceCitizen(live, "merchant_armadillo", sd.P(21.5f, RWMarket.x + 8f), 1.5f);
        }
    }
}
