using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The residential ring, north side (owner's plan, 20 Dec; step 3). The same band as the west side (see
    /// LodgeCityRing), here along the inside of the north wall: z = 182 - u, v = x. The North Causeway (x -2..2) splits it in
    /// two; its walls are open where the lane, the courtyards and the quay walk meet it. The north market sits west of
    /// the causeway between Suamo's guest house and Nsaku's home; Ishan's star platform stands in the north-east corner with
    /// his garden house by the wall; the Fishers' Dock runs up through the band from the north-east quarter. Canoes from
    /// jetties by the two water gates go out through them and round to the North Landing.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly RingSide RingNorth = new RingSide { alongZ = false, face = WallZN, inward = -1 };

        // the north band, v = x. Garden strip, quay walk and family canal run corner to corner (they join the west side's at
        // x -174; the east side will join them at 174); the courtyards and the ring lane run -158..158.
        const float RNg0 = -174f + WestCut, RNg1 = 170f - EastCut, RNc0 = -158f + WestCut, RNc1 = 158f - EastCut;
        const float RNCauseway0 = -2f, RNCauseway1 = 2f;
        static readonly float[] RNCrossLanes = { -84f, -60f, 30f, 66f };
        static readonly Vector2[] RNGateCanals = { new Vector2(-102.5f, -97.5f), new Vector2(87.5f, 92.5f) };
        static readonly Vector2 RNMarket = new Vector2(-38f, -22f), RNBrannoc = new Vector2(-48f, -40f), RNGriff = new Vector2(-20f, -12f);
        static readonly Vector2 RNStage = new Vector2(-82f, -62f);   // Lumen's stage (v -81..-73) and Caelum's pavilion (v -71..-63)
        static readonly Vector2 RNStar = new Vector2(70f, 86f), RNIshan = new Vector2(54f, 62f);   // (step 5: moved west of the dock; were v 140..156 and 160.5..168.5)
        static readonly Vector2 RNDock = new Vector2(88f, 108f);    // the Fishers' Dock comes up through the courtyards here
        static readonly Vector2[] RNQuarterBridges = { new Vector2(-108f, -104f), new Vector2(-72f, -68f), new Vector2(60f, 64f) };   // (step 5: the fishers' bridge lands on their west street)
        static readonly Vector2 RNStairApron = new Vector2(RNCauseway1, 14f);   // the North gate's stair runs east along the wall from x 5

        static bool InRingNorth(Vector3 p) { return p.z > WallZN - 32f && p.z < WallZN + 0.5f && p.x > -WallXW && p.x < WallX; }

        void BuildRingNorth(Transform root)
        {
            var sd = RingNorth;
            var s = Holder(root, "RingNorthShell");
            var st = Holder(s, "RingNorthGround");
            var laneCuts = new List<Vector2>();
            foreach (var cl in RNCrossLanes) laneCuts.Add(new Vector2(cl - 2f, cl + 2f));
            foreach (var part in new[] { new Vector2(RNg0, RNCauseway0), new Vector2(RNCauseway1, RNg1) })
            {
                float v0 = part.x, v1 = part.y;
                bool west = v1 < 0f;
                // the garden strip and the quay walk, cut at the two water-gate canals (east of the causeway the stair's apron
                // takes the strip's first stretch)
                foreach (var r in CutRuns(v0, v1, RNGateCanals))
                {
                    float g0 = west ? r.x : Mathf.Max(r.x, RNStairApron.y);
                    if (g0 < r.y) RBlock(sd, "GardenStrip", mDirt ?? mPaving, st, 0f, 5f, -6f, 0f, g0, r.y, 3f);
                    RBlock(sd, "QuayWalk", mPaving, st, 5f, 8f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "QuayKerb", mStoneDark, st, 7.7f, 8f, 0f, 0.3f, r.x, r.y, 1f);
                }
                if (!west) RBlock(sd, "StairApron", mPaving, st, 0f, 5f, -6f, 0f, RNStairApron.x, RNStairApron.y, 3f);
                // the courtyards and the lane (the Fishers' Dock comes through them on the east)
                float c0 = west ? RNc0 : RNCauseway1, c1 = west ? RNCauseway0 : RNc1;
                var courtRuns = west ? new List<Vector2> { new Vector2(c0, c1) } : CutRuns(c0, c1, new[] { RNDock });
                foreach (var r in courtRuns)
                {
                    RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "CanalKerb", mStoneDark, st, 12f, 12.3f, 0f, 0.3f, r.x, r.y, 1f);
                }
                RBlock(sd, "RingLane", mPaving, st, 24f, 28f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "LaneKerb", mStoneDark, st, 27.7f, 28f, 0f, 0.3f, c0, c1, 1f);
                // barriers: the quay walk's canal edge (open at the footbridges), the courtyards' canal edge, the lane's edge
                foreach (var r in CutRuns(v0, v1, RNGateCanals)) foreach (var q in CutRuns(r.x, r.y, laneCuts.ToArray())) RBarrier(sd, 7.7f, 8f, q.x, q.y);
                foreach (var r in courtRuns) foreach (var q in CutRuns(r.x, r.y, laneCuts.ToArray())) RBarrier(sd, 12f, 12.3f, q.x, q.y);
                var laneEdgeCuts = new List<Vector2>(RNQuarterBridges) { new Vector2(NEDockX0, NEDockX1) };
                foreach (var q in CutRuns(west ? -154f + WestCut : c0, c1, laneEdgeCuts.ToArray())) RBarrier(sd, 27.7f, 28f, q.x, q.y);
                if (!west)
                {
                    // round the dock's courtyard gap: the courtyards' ends and the lane's edge either side of the dock
                    RBarrier(sd, 12f, 24f, RNDock.x - 0.3f, RNDock.x); RBarrier(sd, 12f, 24f, RNDock.y, RNDock.y + 0.3f);
                    RBarrier(sd, 23.7f, 24f, RNDock.x, NEDockX0 - 2f); RBarrier(sd, 23.7f, 24f, NEDockX1 + 2f, RNDock.y);
                    // the courtyards' east end (the strip and the lane run on into the east side's)
                    RBarrier(sd, 12f, 24f, c1, c1 + 0.3f);
                }
                // the cross lanes' footbridges over the family canal
                foreach (var cl in RNCrossLanes)
                {
                    if (cl <= v0 || cl >= v1) continue;
                    RBlock(sd, "Footbridge", mWood, st, 8f, 12f, -0.35f, 0f, cl - 2f, cl + 2f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl - 2f, cl - 1.8f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl + 1.8f, cl + 2f, 1f);
                    RBarrier(sd, 8f, 12f, cl - 2.3f, cl - 2f); RBarrier(sd, 8f, 12f, cl + 2f, cl + 2.3f);
                }
            }
            // the west corner: the north strip runs on to x -174 over the end of the west family canal, the west lane runs on
            // to the north lane over the end of the north ring canal
            Block("RingLane", mPaving, st, -158f + WestCut, -154f + WestCut, -6f, 0f, WallZN - 32f, WallZN - 24f, 3f);
            Barrier(-158.3f + WestCut, -158f + WestCut, 0f, 1.6f, WallZN - 32f, WallZN - 12f);          // west of the lane's link and the north courtyards' west end
            Barrier(-154f + WestCut, -153.7f + WestCut, 0f, 1.6f, WallZN - 32f, WallZN - 28f);          // the north ring canal's west end
            Barrier(-170f + WestCut, -158f + WestCut, 0f, 1.6f, WallZN - 32f, WallZN - 31.7f);          // the end of the west courtyards
            // the quay walk humps over each water-gate canal, just inside the wall
            foreach (var g in RNGateCanals) { var a = sd.R(4f, 8f, g.x, g.y); HumpBridgeX(st, g.x, g.y, a.yMin); }
            // bridges over the ring canal into the two quarters (the Fishers' Dock is a third, into the north-east)
            foreach (var b in RNQuarterBridges)
            {
                RBlock(sd, "RingBridge", mStone, st, 28f, 32f, -6f, 0f, b.x, b.y, 2f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.x, b.x + 0.3f, 1f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.y - 0.3f, b.y, 1f);
                RBarrier(sd, 28f, 32f, b.x - 0.3f, b.x); RBarrier(sd, 28f, 32f, b.y, b.y + 0.3f);
            }
            BuildStarPlatform(st, sd);
            Merge(st);
            NameRoom("The North Ring", -WallXW, WallX, WallZN - 32f, WallZN, -1.5f, 6f);
            RingNorthLooks(sd);

            // canoes: one at each water gate, out through it and round to the North Landing
            RingCanoeOut(s, sd, -94f, -100f, new[] { new Vector3(-100f, -1.45f, WallZN + WallThick + 3.5f), new Vector3(-4.6f, -1.45f, WallZN + WallThick + 3.5f) },
                new Vector3(-1.6f, 0f, WallZN + WallThick + 3.5f), 90f, "To the North Landing");
            RingCanoeOut(s, sd, 84f, 90f, new[] { new Vector3(90f, -1.45f, WallZN + WallThick + 3.5f), new Vector3(4.6f, -1.45f, WallZN + WallThick + 3.5f) },
                new Vector3(1.6f, 0f, WallZN + WallThick + 3.5f), 270f, "To the North Landing");

            var farMat = Lit(CityTex.Plaster(), C(222, 200, 170));
            var farW = Holder(s, "RingNorthFarW"); var farE = Holder(s, "RingNorthFarE");
            foreach (var h in RingNorthHouses()) Block("FarHouse", farMat, h.front.x < 0f ? farW : farE, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(farW); Merge(farE);
            var dw = AddDistrict("RingNorthWest", Rect.MinMaxRect(-WallXW - 20f, WallZN - 60f, 0f, WallZN + 30f), d => BuildRingNorthInside(d, true));
            var de = AddDistrict("RingNorthEast", Rect.MinMaxRect(0f, WallZN - 60f, WallX + 20f, WallZN + 30f), d => BuildRingNorthInside(d, false));
            dw.far = farW; de.far = farE;
        }

        static bool InSuamoHome(Vector3 p) { return p.x > RNBrannoc.x && p.x < RNBrannoc.y && p.z > WallZN - 22f && p.z < WallZN - 15f && p.y < 3f; }
        static bool InGriffHome(Vector3 p) { return p.x > RNGriff.x && p.x < RNGriff.y && p.z > WallZN - 22f && p.z < WallZN - 15f && p.y < 3f; }
        static bool OnStarPlatform(Vector3 p) { return p.x > RNStar.x && p.x < RNStar.y && p.z > WallZN - 23f && p.z < WallZN - 13f; }

        /// <summary>The north ring's Look spots. Approved by the owner 20 Dec ("The north ring: lines for approval").</summary>
        void RingNorthLooks(RingSide sd)
        {
            LookAt("Look at the market stalls", sd.P(22.6f, -28f), "Beans, chillies, salt fish and string: the north side's shopping, done by people who all know each other's names.");
            LookAt("Look at the shrine", sd.P(16.2f, -30f), "Tonatiuh, the sun, burns gold in a red niche. People pass it on their way to work and touch the step for a good day.");
            LookAt("Look at the guest house", sd.P(23.2f, -46.5f), "The smell of roasting maize reaches halfway down the lane. There is always a cob waiting on the step.");
            foreach (var h in RingNorthHouses())
                if (h.special == "court" && h.front.x > -108f && h.front.x < -90f) { LookAt("Look at the courtyard", sd.P(19f, h.front.x - 3f), "Two grandmothers share this yard and its gossip. The grinding stone is worn into a deep smooth dip."); break; }
            LookAt("Look at the steps", sd.P(26f, -3.2f), "The causeway wall stops here, and a few worn steps lead down into the neighbourhood.");
            LookAt("Look at the star platform", sd.P(24.6f, RNStar.x + 3f), "Three tiers of dark stone, built to lift you a little nearer the sky. The top is swept clean every evening.");
            float sc = (RNStar.x + RNStar.y) * 0.5f;
            LookAt("Look at the sighting stones", sd.P(19.2f, sc + 1.2f, 2.4f), "Eight standing stones ring the top. Line two of them up with a star, and you know which way you're facing.");
            LookAt("Look at the star disc", sd.P(17.6f, sc - 1.2f, 2.4f), "A disc of blue stone set with gold flecks: the sky over the city on the night it was founded.");
            LookAt("Look at the dock", sd.P(26f, NEDockX0 - 2.5f), "The ring lane runs right over the Fishers' Dock. Everyone stops to look at the catch, whether they mean to or not.");
            LookAt("Look at the canoe", sd.P(6.5f, -91.5f), "A canoe waits by the water gate. Its paddle is worn smooth where a hundred hands have held it.");
            LookAt("Look at the canoe", sd.P(6.5f, 86.5f), "A canoe waits by the water gate. Its paddle is worn smooth where a hundred hands have held it.");
        }

        /// <summary>A canoe moored in the family canal at v; it rides along the canal to the water gate at gateV, out through
        /// it, then along the given waypoints outside the wall to a dock. It waits while the gate is shut.</summary>
        void RingCanoeOut(Transform s, RingSide sd, float v, float gateV, Vector3[] outside, Vector3 dockB, float yawB, string trip)
        {
            RBlock(sd, "Jetty", mWood, s, 6.5f, 9.2f, -0.35f, 0f, v - 0.8f, v + 0.8f, 1f);
            var start = sd.P(10f, v, -1.45f);
            var route = new List<Vector3> { start, sd.P(10f, gateV, -1.45f), sd.P(-6f, gateV, -1.45f) };
            route.AddRange(outside);
            Canoe(s, start, sd.YawAlong(true), false);
            var boat = canoes[canoes.Count - 1];
            boat.route = route.ToArray(); boat.dockA = sd.P(7f, v, 0f); boat.dockB = dockB;
            boat.yawA = sd.YawFacing(false); boat.yawB = yawB; boat.trip = trip; boat.gateAt = gateV;
        }

        /// <summary>Ishan's star platform: three stepped tiers, a stair from the lane, a ring of sighting stones and a star
        /// disc on top.</summary>
        void BuildStarPlatform(Transform st, RingSide sd)
        {
            float v0 = RNStar.x, v1 = RNStar.y, sv0 = (v0 + v1) * 0.5f - 1f, sv1 = sv0 + 2f;
            float[,] tiers = { { 13f, 23f, 0.8f, 0f }, { 14.5f, 21.5f, 1.6f, 1.5f }, { 16f, 20f, 2.4f, 3f } };
            for (int k = 0; k < 3; k++)
            {
                float u0 = tiers[k, 0], u1 = tiers[k, 1], top = tiers[k, 2], inset = tiers[k, 3];
                foreach (var r in CutRuns(v0 + inset, v1 - inset, new[] { new Vector2(sv0, sv1) }))
                    RBlock(sd, "StarTier", k == 2 ? mStone : mStoneDark, st, u0, u1, 0f, top, r.x, r.y, 2f);
            }
            // the stair from the lane, up through the notch to the top
            for (int i = 0; i < 9; i++) RBlock(sd, "StarStep", mStone, st, 24f - (i + 1) * 0.75f, 24f - i * 0.75f, 0f, (i + 1) * 0.267f, sv0, sv1, 1f);
            RBlock(sd, "StarTop", mStone, st, 16f, 17.25f, 0f, 2.4f, sv0, sv1, 1f);
            // eight sighting stones round the top, and the disc
            var c = sd.P(18f, (v0 + v1) * 0.5f, 2.4f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                var p = c + new Vector3(Mathf.Cos(a) * 1.7f, 0f, Mathf.Sin(a) * 1.7f);
                if (Mathf.Abs(p.x - (v0 + v1) * 0.5f) < 1.3f && p.z < c.z) continue;   // keep the top of the stair clear
                Block("SightStone", mStoneDark, st, p.x - 0.14f, p.x + 0.14f, 2.4f, 3.4f + (k % 2) * 0.5f, p.z - 0.14f, p.z + 0.14f, 1f, false);
            }
            Round("StarDisc", Lit(null, C(40, 52, 80)), st, c, 0.95f, 0.06f, 24, 1f, false);
            for (int k = 0; k < 7; k++)
            {
                var star = Piece("StarInlay", Meshes.Rock(0.06f, 1900 + k, 0.1f), Lit(null, C(240, 220, 150)), st);
                star.transform.position = c + new Vector3(Mathf.Cos(k * 2.3f) * 0.6f, 0.07f, Mathf.Sin(k * 1.7f) * 0.6f);
            }
            var r2 = sd.R(13f, 23f, v0, v1);
            NameRoom("The Star Platform", r2.xMin, r2.xMax, r2.yMin, r2.yMax, -1.5f, 6f);
        }

        // ---------- the north side's houses ----------

        List<HouseSlot> ringNorthHouses;

        List<HouseSlot> RingNorthHouses()
        {
            if (ringNorthHouses != null) return ringNorthHouses;
            var sd = RingNorth;
            var list = ringNorthHouses = new List<HouseSlot>();
            var rng = new System.Random(2044);
            foreach (var part in new[] { new Vector2(RNg0, RNCauseway0), new Vector2(RNStairApron.y, RNg1) })
            {
                // garden houses along the wall (not over the gate canals or Ishan's plot)
                foreach (var r in CutRuns(part.x, part.y, new List<Vector2>(RNGateCanals) { RNIshan }.ToArray()))
                {
                    float v = r.x + 0.4f;
                    while (v < r.y - 4f)
                    {
                        float w = 6f + (float)rng.NextDouble() * 3f, vb = Mathf.Min(v + w, r.y - 0.4f);
                        if (vb - v < 4f) break;
                        list.Add(MakeSlot(sd.P(5f, (v + vb) * 0.5f), sd.YawFacing(true), vb - v, 4.6f, 3.6f + (float)rng.NextDouble() * 1.6f, 6000 + list.Count, "garden"));
                        v = vb + 0.6f;
                    }
                }
            }
            // courtyard compounds between the cross lanes
            var ccuts = new List<Vector2>();
            foreach (var cl in RNCrossLanes) ccuts.Add(new Vector2(cl - 2f, cl + 2f));
            ccuts.Add(new Vector2(RNBrannoc.x, RNGriff.y)); ccuts.Add(RNStage); ccuts.Add(new Vector2(RNCauseway0, RNCauseway1)); ccuts.Add(RNDock); ccuts.Add(RNStar);
            foreach (var r in CutRuns(RNc0, RNc1, ccuts.ToArray()))
            {
                float v = r.x + 0.5f;
                while (r.y - v >= 15f)
                {
                    list.Add(MakeSlot(sd.P(18f, v + 4.5f), sd.YawAlong(true), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 6000 + list.Count, null));
                    list.Add(MakeSlot(sd.P(18f, v + 10.5f), sd.YawAlong(false), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 6000 + list.Count, "court"));
                    v += 15.5f;
                }
            }
            // the heroes' homes: Suamo's guest house and Nsaku's home either side of the market, facing the lane; Ishan's garden
            // house by the wall, behind his star platform
            list.Add(MakeSlot(sd.P(22f, (RNBrannoc.x + RNBrannoc.y) * 0.5f), sd.YawFacing(true), RNBrannoc.y - RNBrannoc.x, 7f, 4.4f, 0, "brannoc"));
            list.Add(MakeSlot(sd.P(22f, (RNGriff.x + RNGriff.y) * 0.5f), sd.YawFacing(true), RNGriff.y - RNGriff.x, 7f, 4.0f, 0, "griff"));
            list.Add(MakeSlot(sd.P(5f, (RNIshan.x + RNIshan.y) * 0.5f), sd.YawFacing(true), RNIshan.y - RNIshan.x, 4.6f, 4.0f, 0, "ishan"));
            return list;
        }

        void BuildRingNorthInside(Transform d, bool west)
        {
            var sd = RingNorth;
            var st = Holder(d, west ? "RingNorthWestStatic" : "RingNorthEastStatic");
            var live = Holder(d, west ? "RingNorthWestLive" : "RingNorthEastLive");
            Color[] walls = { C(238, 222, 196), C(224, 200, 168), C(232, 214, 186), C(214, 190, 160), C(240, 230, 210) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            var town = TownRooms(RingNorthHouses(), RingNorth.P(18f, (RNMarket.x + RNMarket.y) * 0.5f), "town_cacao", "town_drummer");   // two enterable townsfolk houses by the market
            foreach (var h in RingNorthHouses())
            {
                if ((h.front.x < 0f) != west) continue;
                var wm = mats[n++ % mats.Length];
                string townKind; if (town.TryGetValue(h.seed, out townKind)) { TownRoom(st, live, h, wm, townKind); continue; }
                if (h.special == "brannoc" || h.special == "griff" || h.special == "ishan") { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
                if (h.special == "court") Courtyard(st, sd, h.front.x - 3f, h.seed);
                if (Quality >= 1 && h.special == "garden") RoofGarden(st, h);
                if (h.special == "garden") QuayGreens(st, h);
            }
            if (west) { BuildRingNorthMarket(st, live, sd); BuildStageAndPavilion(st, live, sd); }
            PlaceCitizen(live, west ? "farmer_deer" : "noblewoman_macaw", sd.P(26f, west ? -100f : 50f), 4f);
            Merge(st);
        }

        static bool OnLumenStage(Vector3 p) { return p.x > -81f && p.x < -73f && p.z > WallZN - 19f && p.z < WallZN - 13f; }
        static bool InCaelumPavilion(Vector3 p) { return p.x > -71f && p.x < -63f && p.z > WallZN - 21f && p.z < WallZN - 13f && p.y < 3f; }

        /// <summary>Lumen's little stage and Caelum's dance pavilion, side by side (approved 20 Dec, "Caelum and Lumen:
        /// personal areas").</summary>
        void BuildStageAndPavilion(Transform st, Transform live, RingSide sd)
        {
            // the stage: a raised platform with a painted road backdrop, two lanterns, a stool, his lyre, a hat for coins
            RBlock(sd, "Stage", mWood, st, 13.5f, 18f, 0f, 0.6f, -80.5f, -73.5f, 2f);
            RBlock(sd, "StageStep", mWood, st, 18f, 18.7f, 0f, 0.3f, -78.5f, -75.5f, 1f);
            RBlock(sd, "BackdropPost", mWood, st, 13.5f, 13.7f, 0.6f, 3.9f, -80.5f, -80.3f, 1f);
            RBlock(sd, "BackdropPost", mWood, st, 13.5f, 13.7f, 0.6f, 3.9f, -73.7f, -73.5f, 1f);
            RBlock(sd, "Backdrop", Lit(CityTex.Cloth(), C(120, 160, 110)), st, 13.62f, 13.68f, 0.8f, 3.7f, -80.3f, -73.7f, 1f, false);
            RBlock(sd, "BackdropRoad", Lit(null, C(220, 190, 140)), st, 13.69f, 13.72f, 1.2f, 1.6f, -79.6f, -74.4f, 1f, false);
            for (int k = 0; k < 4; k++) RBlock(sd, "BackdropTavern", Lit(null, C(190, 110, 80)), st, 13.69f, 13.73f, 1.6f, 2.0f, -79.2f + k * 1.5f, -78.9f + k * 1.5f, 1f, false);
            foreach (float lv in new[] { -80.1f, -73.9f })
            {
                RBlock(sd, "LanternPost", mWood, st, 17.6f, 17.75f, 0.6f, 1.9f, lv - 0.07f, lv + 0.07f, 1f, false);
                Torch(st, sd.P(17.68f, lv, 2.05f), 6f, 0.45f, 0.6f);
            }
            var stool = sd.P(15.2f, -77f, 0.6f); Round("Stool", mWood, st, stool, 0.25f, 0.45f, 10, 1f, false);
            var lyre = Piece("Lyre", Meshes.Rock(0.18f, 2700, 0.2f), Lit(CityTex.Wood(), C(200, 150, 80)), st); lyre.transform.position = stool + new Vector3(0.1f, 0.6f, 0f); lyre.transform.localScale = new Vector3(0.6f, 1.4f, 0.3f);
            var hat = sd.P(17.6f, -76f, 0.6f); Round("Hat", Lit(null, C(70, 50, 40)), st, hat, 0.22f, 0.12f, 12, 1f, false);
            // the pavilion: a round polished floor under a canopy on six posts hung with ribbons, a long mirror, a bench
            var c = sd.P(17f, -67f);
            Round("PavilionFloor", Lit(null, C(214, 206, 196)), st, c, 3.6f, 0.15f, 28, 1f);
            Color[] rib = { C(220, 70, 80), C(240, 200, 80), C(80, 150, 210), C(140, 200, 110), C(200, 120, 200), C(250, 250, 245) };
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f;
                var p = c + new Vector3(Mathf.Cos(a) * 3.3f, 0.15f, Mathf.Sin(a) * 3.3f);
                Block("PavilionPost", mWood, st, p.x - 0.1f, p.x + 0.1f, 0.15f, 3.3f, p.z - 0.1f, p.z + 0.1f, 1f);
                var ribbon = Piece("Ribbon", Meshes.Box(0.08f, 1.4f, 0.02f, 1f), Lit(CityTex.Cloth(), rib[k]), live);
                ribbon.transform.position = p + new Vector3(0f, 2.45f, 0f);
                swayFlags.Add(ribbon.transform);
            }
            var canopy = Piece("Canopy", Meshes.Rock(4.0f, 2710, 0.02f), Lit(CityTex.Cloth(), C(245, 236, 220)), st);
            canopy.transform.position = c + new Vector3(0f, 3.4f, 0f); canopy.transform.localScale = new Vector3(1f, 0.18f, 1f);
            RBlock(sd, "Mirror", Lit(null, C(190, 205, 215)), st, 13.1f, 13.2f, 0.4f, 2.6f, -68.4f, -65.6f, 1f, false);
            RBlock(sd, "MirrorFrame", Lit(null, C(214, 170, 70)), st, 13.0f, 13.1f, 0.3f, 2.7f, -68.6f, -65.4f, 1f);
            RBlock(sd, "WatchersBench", mStone, st, 21.6f, 22.2f, 0f, 0.45f, -70.5f, -63.5f, 1f);
            NameRoom("Lumen's Stage", -81f, -73f, WallZN - 19f, WallZN - 13f, -1.5f, 5f);
            NameRoom("Caelum's Pavilion", -71f, -63f, WallZN - 21f, WallZN - 13f, -1.5f, 5f);
            // approved 20 Dec ("Caelum and Lumen: personal areas")
            LookAt("Look at the stage", sd.P(19.6f, -79.5f), "A small wooden stage, scuffed where one pair of feet has danced on it a great deal.");
            LookAt("Look at the backdrop", sd.P(14.6f, -74.4f, 0.6f), "A painted cloth of a road winding over hills, with a tiny tavern at every bend.");
            LookAt("Look at the hat", sd.P(19.4f, -76f), "An upturned hat holding three beans, a button and a note that says ENCORE.");
            LookAt("Look at the dance floor", sd.P(18.4f, -68.4f, 0.15f), "Polished stone, worn into a faint circle by the same steps, again and again.");
            LookAt("Look at the ribbons", sd.P(20.8f, -64.5f, 0.15f), "Ribbons of every colour on the canopy posts. They lift and turn whenever someone dances past.");
            LookAt("Look at the mirror", sd.P(14.4f, -66f, 0.15f), "A tall mirror of polished obsidian. It is spotless. He says it makes everybody look mysterious.");
        }

        float stageNoteTimer;

        /// <summary>In the hour they share (17:00 to 17:59), Lumen's playing fills the air with notes that drift over to the
        /// pavilion where Caelum dances.</summary>
        void UpdateStageMusic(float dt)
        {
            if (DateTime.Now.Hour != 17 || Settings.BatterySaver || mNote == null || player == null) return;
            var l = Member("lumen"); var c = Member("caelum");
            if (l == null || c == null || !OnLumenStage(l.root.position) || !InCaelumPavilion(c.root.position)) return;
            if ((player.position - l.root.position).sqrMagnitude > 60f * 60f) return;
            if ((stageNoteTimer -= dt) > 0f) return;
            stageNoteTimer = 0.35f;
            var from = l.root.position + new Vector3(0f, 1.8f, 0f);
            var toward = (c.root.position - l.root.position); toward.y = 0f; toward = toward.normalized;
            Spawn(mNote, new Color(1f, 0.85f, 0.4f, 1f), from, toward * 1.6f + new Vector3(0f, 0.35f, 0f), 0.3f, 5f, 1);
        }

        void BuildRingNorthMarket(Transform st, Transform live, RingSide sd)
        {
            // a small square of everyday stalls between Brannoc's and Nsaku's, and the side's shrine at its back
            RBlock(sd, "MarketSquare", mPaving, st, 12.3f, 24f, 0f, 0.02f, RNMarket.x, RNMarket.y, 3f, false);
            for (int k = 0; k < 3; k++) Stall(st, sd.P(19.5f, RNMarket.x + 3f + k * 5f), 50 + k);
            var sh = sd.P(14f, (RNMarket.x + RNMarket.y) * 0.5f);
            Block("ShrineBase", mStone, st, sh.x - 0.9f, sh.x + 0.9f, 0f, 0.6f, sh.z - 0.9f, sh.z + 0.9f, 1f);
            Block("ShrineNiche", mRed, st, sh.x - 0.6f, sh.x + 0.6f, 0.6f, 2.0f, sh.z - 0.6f, sh.z + 0.6f, 1f);
            var fig = Piece("ShrineFigure", Meshes.Rock(0.22f, 1720, 0.1f), Lit(CityTex.Plaster(), C(200, 170, 90)), st);
            fig.transform.position = sh + new Vector3(0f, 1.1f, -0.62f);
            for (int k = 0; k < 4; k++) { var f = Piece("Marigold", Meshes.Rock(0.12f, 1730 + k, 0.3f), Lit(null, C(240, 150, 40)), st); f.transform.position = sh + new Vector3(-0.6f + k * 0.4f, 0.65f, -1.0f); }
            var r = sd.R(12.3f, 24f, RNMarket.x, RNMarket.y);
            NameRoom("The North Ring Market", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 6f);
            PlaceCitizen(live, "merchant_armadillo", sd.P(21.5f, RNMarket.x + 8f), 1.5f);
        }
    }
}
