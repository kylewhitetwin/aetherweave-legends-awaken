using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The residential ring, south side (owner's plan, 20 Dec; step 5, the last). The same band as the west
    /// (LodgeCityRing), along the inside of the south wall: z = -174 + u, v = x. The South Causeway (x -2..2) splits it;
    /// its walls are open where the band meets it. West of the causeway: the south market and its shrine, and Corin's
    /// clinic. East of it: the Great Bathhouse, the city's one grand bathhouse (owner: "one large majestic and beautiful
    /// bathhouse as one of the larger landmarks of the city"): two tall halls with sweat-bath domes either side of an
    /// open court with a raised pool, behind a pillared porch on the lane. Canoes from the two water gates go out to the
    /// South Landing.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly RingSide RingSouth = new RingSide { alongZ = false, face = WallZS, inward = 1 };

        const float RSg0 = -174f + WestCut, RSg1 = 174f - EastCut, RSc0 = -158f + WestCut, RSc1 = 158f - EastCut;
        const float RSCauseway0 = -2f, RSCauseway1 = 2f;
        static readonly float[] RSCrossLanes = { -84f, -32f, 60f, 100f };
        static readonly Vector2[] RSGateCanals = { new Vector2(-102.5f, -97.5f), new Vector2(87.5f, 92.5f) };
        static readonly Vector2 RSMarket = new Vector2(-62f, -46f), RSCorin = new Vector2(-22f, -12f), RSBath = new Vector2(12f, 48f), RSBart = new Vector2(-45f, -36f);
        static bool InBartWorkshop(Vector3 p) { return p.x > RSBart.x && p.x < RSBart.y && p.z > WallZS + 15f && p.z < WallZS + 22f && p.y < 3f; }
        static readonly Vector2 RSStairApron = new Vector2(RSCauseway1, 14f);   // the South gate's stair runs east along the wall from x 5
        // the Great Bathhouse's sunken pool (u across the band, v along it); bathers stand on its floor, waist-deep
        const float BathPu0 = 15.8f, BathPu1 = 20.4f, BathFloorY = -0.4f, BathWaterY = 0.4f;
        static float BathPv0 { get { return RSBath.x + 11.8f; } }
        static float BathPv1 { get { return RSBath.y - 11.8f; } }
        static readonly Vector2 RSArch = new Vector2(70f, 76f), RSLedge = new Vector2(64f, 82f);   // (step 5: 41 m west; were 111..117 and 104..122)   // Vesper's arch and the ledge beneath it
        static bool UnderVesperArch(Vector3 p) { return p.x > RSLedge.x && p.x < RSLedge.y && p.z > WallZS + 7.5f && p.z < WallZS + 9.2f && p.y < 0.3f; }
        static readonly Vector2[] RSQuarterBridges = { new Vector2(-108f, -104f), new Vector2(-80f, -76f), new Vector2(70f, 74f), new Vector2(98f, 102f) };   // (step 5: the masons' second bridge lands on their street at x 98)

        void BuildRingSouth(Transform root)
        {
            var sd = RingSouth;
            var s = Holder(root, "RingSouthShell");
            var st = Holder(s, "RingSouthGround");
            var laneCuts = new List<Vector2>();
            foreach (var cl in RSCrossLanes) laneCuts.Add(new Vector2(cl - 2f, cl + 2f));
            foreach (var part in new[] { new Vector2(RSg0, RSCauseway0), new Vector2(RSCauseway1, RSg1) })
            {
                float v0 = part.x, v1 = part.y;
                bool west = v1 < 0f;
                foreach (var r in CutRuns(v0, v1, RSGateCanals))
                {
                    float g0 = west ? r.x : Mathf.Max(r.x, RSStairApron.y);
                    if (g0 < r.y) RBlock(sd, "GardenStrip", mDirt ?? mPaving, st, 0f, 5f, -6f, 0f, g0, r.y, 3f);
                    RBlock(sd, "QuayWalk", mPaving, st, 5f, 8f, -6f, 0f, r.x, r.y, 3f);
                    RBlock(sd, "QuayKerb", mStoneDark, st, 7.7f, 8f, 0f, 0.3f, r.x, r.y, 1f);
                }
                if (!west) RBlock(sd, "StairApron", mPaving, st, 0f, 5f, -6f, 0f, RSStairApron.x, RSStairApron.y, 3f);
                float c0 = west ? RSc0 : RSCauseway1, c1 = west ? RSCauseway0 : RSc1;
                if (west) RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, c0, c1, 3f);
                else
                {
                    // round the bathhouse's sunken pool (owner, 20 Dec: you, heroes and townsfolk can get in the water)
                    RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, c0, BathPv0, 3f);
                    RBlock(sd, "CourtyardGround", mPaving, st, 12f, 24f, -6f, 0f, BathPv1, c1, 3f);
                    RBlock(sd, "CourtyardGround", mPaving, st, 12f, BathPu0, -6f, 0f, BathPv0, BathPv1, 3f);
                    RBlock(sd, "CourtyardGround", mPaving, st, BathPu1, 24f, -6f, 0f, BathPv0, BathPv1, 3f);
                }
                RBlock(sd, "CanalKerb", mStoneDark, st, 12f, 12.3f, 0f, 0.3f, c0, c1, 1f);
                RBlock(sd, "RingLane", mPaving, st, 24f, 28f, -6f, 0f, c0, c1, 3f);
                RBlock(sd, "LaneKerb", mStoneDark, st, 27.7f, 28f, 0f, 0.3f, c0, c1, 1f);
                var quayCuts = new List<Vector2>(laneCuts) { new Vector2(RSLedge.x, RSLedge.x + 2f) };   // the steps down to Vesper's ledge
                foreach (var r in CutRuns(v0, v1, RSGateCanals)) foreach (var q in CutRuns(r.x, r.y, quayCuts.ToArray())) RBarrier(sd, 7.7f, 8f, q.x, q.y);
                foreach (var q in CutRuns(c0, c1, laneCuts.ToArray())) RBarrier(sd, 12f, 12.3f, q.x, q.y);
                foreach (var q in CutRuns(west ? -154f + WestCut : c0, west ? c1 : 154f - EastCut, RSQuarterBridges)) RBarrier(sd, 27.7f, 28f, q.x, q.y);
                foreach (var cl in RSCrossLanes)
                {
                    if (cl <= v0 || cl >= v1) continue;
                    RBlock(sd, "Footbridge", mWood, st, 8f, 12f, -0.35f, 0f, cl - 2f, cl + 2f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl - 2f, cl - 1.8f, 1f);
                    RBlock(sd, "FootbridgeRail", mWood, st, 8f, 12f, 0f, 0.7f, cl + 1.8f, cl + 2f, 1f);
                    RBarrier(sd, 8f, 12f, cl - 2.3f, cl - 2f); RBarrier(sd, 8f, 12f, cl + 2f, cl + 2.3f);
                }
            }
            // the corners: the strip runs over the ends of the west and east family canals (to x -174 and 174); the west and
            // east lanes run on south over the ends of this side's ring canal to meet this lane
            for (int side = -1; side <= 1; side += 2)
            {
                float l0 = side < 0 ? -158f + WestCut : 154f - EastCut, l1 = l0 + 4f;
                Block("RingLane", mPaving, st, l0, l1, -6f, 0f, WallZS + 24f, WallZS + 32f, 3f);
                float outer = side < 0 ? -158.3f + WestCut : 158f - EastCut;
                Barrier(outer, outer + 0.3f, 0f, 1.6f, WallZS + 12f, WallZS + 32f);                        // the lane link's outer side and this side's courtyards' end
                float inner = side < 0 ? -154f + WestCut : 153.7f - EastCut;
                Barrier(inner, inner + 0.3f, 0f, 1.6f, WallZS + 28f, WallZS + 32f);                        // the ring canal's end
            }
            Barrier(-170f + WestCut, -158f + WestCut, 0f, 1.6f, WallZS + 31.7f, WallZS + 32f);                                 // the west courtyards' south end
            foreach (var g in RSGateCanals) { var a = sd.R(4f, 8f, g.x, g.y); HumpBridgeX(st, g.x, g.y, a.yMin); }
            foreach (var b in RSQuarterBridges)
            {
                RBlock(sd, "RingBridge", mStone, st, 28f, 32f, -6f, 0f, b.x, b.y, 2f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.x, b.x + 0.3f, 1f);
                RBlock(sd, "RingBridgeRail", mStone, st, 28f, 32f, 0f, 0.6f, b.y - 0.3f, b.y, 1f);
                RBarrier(sd, 28f, 32f, b.x - 0.3f, b.x); RBarrier(sd, 28f, 32f, b.y, b.y + 0.3f);
            }
            BuildGreatBathhouse(st, s, sd);
            BuildVesperArch(st, s, sd);
            BuildNoctTower(s);
            Merge(st);
            NameRoom("The South Ring", -WallXW, WallX, WallZS, WallZS + 32f, -1.5f, 6f);
            // pigeons waiting on the stair apron
            for (int k = 0; k < 5; k++)
            {
                var bird = new GameObject("Pigeon").transform; bird.SetParent(s, false);
                var home = sd.P(2.2f + (k % 3) * 0.9f, 6f + k * 1.1f, 0f); bird.position = home;
                var body = Piece("Body", Meshes.Rock(0.13f, 2300 + k, 0.1f), Lit(null, C(140, 140, 150)), bird); body.transform.localPosition = new Vector3(0f, 0.13f, 0f); body.transform.localScale = new Vector3(0.8f, 0.8f, 1.2f);
                var head = Piece("Head", Meshes.Rock(0.06f, 2310 + k, 0.1f), Lit(null, C(90, 110, 120)), bird); head.transform.localPosition = new Vector3(0f, 0.24f, 0.12f);
                critters.Add(new Critter { t = bird, home = home, phase = k * 1.3f, hen = true });
            }
            RingSouthLooks(sd);

            float lz = WallZS - WallThick - 3.5f;
            RingCanoeOut(s, sd, -94f, -100f, new[] { new Vector3(-100f, -1.45f, lz), new Vector3(-4.6f, -1.45f, lz) }, new Vector3(-1.6f, 0f, lz), 90f, "To the South Landing");
            RingCanoeOut(s, sd, 84f, 90f, new[] { new Vector3(90f, -1.45f, lz), new Vector3(4.6f, -1.45f, lz) }, new Vector3(1.6f, 0f, lz), 270f, "To the South Landing");

            var farMat = Lit(CityTex.Plaster(), C(222, 200, 170));
            var farW = Holder(s, "RingSouthFarW"); var farE = Holder(s, "RingSouthFarE");
            foreach (var h in RingSouthHouses()) Block("FarHouse", farMat, h.front.x < 0f ? farW : farE, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(farW); Merge(farE);
            var dw = AddDistrict("RingSouthWest", Rect.MinMaxRect(-WallXW - 20f, WallZS - 30f, 0f, WallZS + 60f), d => BuildRingSouthInside(d, true));
            var de = AddDistrict("RingSouthEast", Rect.MinMaxRect(0f, WallZS - 30f, WallX + 20f, WallZS + 60f), d => BuildRingSouthInside(d, false));
            dw.far = farW; de.far = farE;
        }

        static bool InCorinClinic(Vector3 p) { return p.x > RSCorin.x && p.x < RSCorin.y && p.z > WallZS + 15f && p.z < WallZS + 22f && p.y < 3f; }

        // steam from the Great Bathhouse's doorways and smoke from its sweat-bath domes
        readonly List<Vector3> bathSteam = new List<Vector3>();
        float bathSteamTimer;

        void UpdateBathSteam(float dt)
        {
            if (bathSteam.Count == 0 || Settings.BatterySaver || mSoftAdd == null || player == null) return;
            if ((player.position - bathSteam[0]).sqrMagnitude > 90f * 90f) return;
            if ((bathSteamTimer -= dt) > 0f) return;
            bathSteamTimer = Random.Range(0.8f, 1.4f);
            foreach (var at in bathSteam)
                Spawn(mSoftAdd, new Color(0.9f, 0.9f, 0.92f, 0.28f), at + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)),
                      new Vector3(Random.Range(-0.1f, 0.1f), 0.6f, Random.Range(-0.1f, 0.1f)), 1.1f, 4f, 1);
        }

        /// <summary>The south ring's Look spots. Approved by the owner 20 Dec ("The south ring: lines for approval").</summary>
        void RingSouthLooks(RingSide sd)
        {
            float vm = (RSBath.x + RSBath.y) * 0.5f;
            LookAt("Look at the porch", sd.P(24.6f, vm), "Two great white pillars hold up a lintel of gold fretwork. The banners above them ripple like water.");
            LookAt("Look at the halls", sd.P(24.6f, RSBath.x + 5f), "Tall white halls, cool inside even at noon. Steam drifts out of the dark doorways, smelling of copal and herbs.");
            LookAt("Look at the domes", sd.P(24.6f, RSBath.y - 5f), "Round sweat baths sit on the roofs like upturned bowls. A thread of smoke rises from each one.");
            LookAt("Look at the pool", sd.P(21.6f, vm - 4f, 0.6f), "A raised pool of clear turquoise water. Bathers sit along the rim with their feet in, talking about nothing.");
            LookAt("Look at the waterfall", sd.P(14.6f, vm + 2.2f, 0.6f), "Water pours from a golden spout into a stone channel, and from there into the pool. The sound fills the whole court.");
            LookAt("Look at the shrine", sd.P(15f, vm - 2.8f, 0.6f), "Temazcalteci, grandmother of the sweat baths, watches over the court. People thank her on their way out, pink and sleepy.");
            LookAt("Look at the market stalls", sd.P(22.6f, -50f), "Herbs, honey, clay cups and bathing cloths. Business is best just after the bathhouse opens.");
            LookAt("Look at the shrine", sd.P(16.2f, (RSMarket.x + RSMarket.y) * 0.5f), "Patecatl, lord of healing herbs, holds a sprig of greenery in a red niche. Huo leaves him a little yarrow every week.");
            foreach (var h in RingSouthHouses())
                if (h.special == "court" && h.front.x > 60f) { LookAt("Look at the courtyard", sd.P(19f, h.front.x - 3f), "A young family's yard: a cradle in the shade, a dog asleep in the sun, and a grandmother keeping an eye on both."); break; }
            LookAt("Look at the clinic doorway", sd.P(23.2f, (RSCorin.x + RSCorin.y) * 0.5f - 2.5f), "A clean cloth hangs over the doorway, with a big hand painted on it, pointing in. Underneath is a smaller hand, waving.");
            LookAt("Look at the pigeons", sd.P(4.2f, 11.5f), "A paved landing at the foot of the gate stair. Pigeons wait here for anyone carrying bread.");
        }

        /// <summary>Vesper's nook (approved 20 Dec, "Hildergrant and Vesper: personal areas"): a tall stone arch over the family
        /// canal, and a narrow ledge under it at the water's edge, reached by two steps down from the quay walk.</summary>
        void BuildVesperArch(Transform st, Transform s, RingSide sd)
        {
            float a0 = RSArch.x, a1 = RSArch.y, l0 = RSLedge.x, l1 = RSLedge.y;
            // the arch: a deck high over the canal on four legs at the kerbs, a curved underside, a parapet
            RBlock(sd, "ArchDeck", mStone, st, 7.7f, 12.3f, 2.4f, 2.9f, a0, a1, 2f);
            for (int i = 0; i < 3; i++) RBlock(sd, "ArchCurve", mStone, st, 7.7f + i * 0.5f, 12.3f - i * 0.5f, 2.0f - i * 0.35f, 2.4f, a0, a1, 1f, false);
            foreach (float u in new[] { 7.7f, 12.0f })
                foreach (var lv in new[] { new Vector2(a0, a0 + 1f), new Vector2(a1 - 1f, a1) })
                    RBlock(sd, "ArchLeg", mStone, st, u, u + 0.3f, -2f, 2.4f, lv.x, lv.y, 1f);
            RBlock(sd, "ArchParapet", mStoneDark, st, 7.7f, 12.3f, 2.9f, 3.4f, a0, a0 + 0.3f, 1f, false);
            RBlock(sd, "ArchParapet", mStoneDark, st, 7.7f, 12.3f, 2.9f, 3.4f, a1 - 0.3f, a1, 1f, false);
            // the ledge at the water's edge, two steps down from the quay walk at its west end, barriers on the water side
            RBlock(sd, "Ledge", mStoneDark, st, 8f, 8.9f, -2f, -0.5f, l0 + 2f, l1, 1f);
            RBlock(sd, "LedgeStep", mStoneDark, st, 8f, 8.9f, -2f, -0.25f, l0, l0 + 1f, 1f);
            RBlock(sd, "LedgeStep", mStoneDark, st, 8f, 8.9f, -2f, -0.5f, l0 + 1f, l0 + 2f, 1f);
            RBarrier(sd, 8.9f, 9.2f, l0, l1, -0.5f, 1.1f);
            RBarrier(sd, 8f, 8.9f, l1, l1 + 0.3f, -0.5f, 1.1f);
            RBarrier(sd, 8f, 8.9f, l0 - 0.3f, l0, -0.5f, 1.1f);
            RBarrier(sd, 7.7f, 8f, l0 + 2f, l1, -0.5f, 0f);   // the quay's face above the ledge (you climb up only by the steps)
            // his things: a rolled bedroll, a lantern turned low, cords on a string, his mending tools on a cloth, a tin cup
            float y = -0.5f, mv = (a0 + a1) * 0.5f;
            RBlock(sd, "Bedroll", Lit(CityTex.Cloth(), C(70, 70, 80)), st, 8.05f, 8.45f, y, y + 0.28f, mv - 2.2f, mv - 1.0f, 1f, false);
            Torch(s, sd.P(8.25f, mv + 1.6f, y + 0.35f), 3f, 0.25f, y);
            var keys = Piece("Cords", Meshes.Rock(0.09f, 2800, 0.3f), Lit(null, C(190, 170, 110)), st); keys.transform.position = sd.P(8.1f, mv + 0.4f, 1.1f);
            RBlock(sd, "ToolCloth", Lit(CityTex.Cloth(), C(200, 196, 186)), st, 8.3f, 8.8f, y, y + 0.02f, mv - 0.6f, mv + 0.2f, 1f, false);
            for (int k = 0; k < 5; k++) { var part = Piece("Tool", Meshes.Rock(0.04f, 2810 + k, 0.2f), Lit(null, C(150, 140, 120)), st); part.transform.position = sd.P(8.45f + (k % 2) * 0.15f, mv - 0.5f + k * 0.15f, y + 0.05f); }
            Round("TinCup", Lit(null, C(150, 150, 155)), st, sd.P(8.7f, mv + 0.9f, y), 0.05f, 0.1f, 8, 1f, false);
            var r = sd.R(8f, 8.9f, l0, l1);
            NameRoom("Vesper's Nook", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 2f);
            // approved 20 Dec ("Hildergrant and Vesper: personal areas")
            LookAt("Look at the bedroll", sd.P(8.45f, mv - 2.6f, y), "A thin bedroll, tightly rolled, ready to go at a moment's notice. It has never needed to.");
            LookAt("Look at the cords", sd.P(8.45f, mv + 0.6f, y), "Lengths of cord, each one tied in a different knot: one for roofs, one for screens, one for canoes.");
            LookAt("Look at the tools", sd.P(8.45f, mv - 1.2f, y), "A bent pin, an awl, a bone needle and a ball of thatching twine, laid out in order on a clean cloth.");
            LookAt("Look at the arch", sd.P(6.5f, a0 - 1.5f), "A tall stone arch over the canal. Underneath, the light goes soft and green, and the city sounds far away.");
        }

        // Noct's tower (approved 20 Dec, "Mateo and Noct: personal areas"): a stone room on top of the south wall at
        // x -71..-61, reaching in over the garden strip, with an open sound-tower on its roof and a hanging stone inside (owner, 26 Dec: no big bells in Tonatitlan) and its own stair just east
        const float NTx0 = -71f, NTx1 = -61f, NSx0 = -58f;
        static bool InNoctTower(Vector3 p) { return p.x > NTx0 && p.x < NTx1 && p.z > WallZS - WallThick && p.z < WallZS + 4f && p.y > CityWallH - 0.8f; }
        static readonly Vector3 NoctBell = new Vector3((NTx0 + NTx1) * 0.5f, 12f, WallZS);

        void BuildNoctTower(Transform s)
        {
            var st = Holder(s, "NoctTower");
            float y = CityWallH, top = y + 3.5f, zo = WallZS - WallThick, zi = WallZS + 4f, x0 = NTx0, x1 = NTx1, mx = (x0 + x1) * 0.5f;
            var stone = Lit(CityTex.Plaster(), C(150, 146, 140));
            Block("TowerFloor", mStone, st, x0, x1, y - 0.4f, y, WallZS, zi, 2f);
            foreach (float px in new[] { x0 + 0.5f, x1 - 0.5f }) Block("TowerPillar", mStone, st, px - 0.3f, px + 0.3f, 0f, y - 0.4f, zi - 0.8f, zi - 0.2f, 1f);
            // walls: outer, inner (with a window over the city), and the ends with doorways where the wall walk runs through
            Block("TowerWall", stone, st, x0, x1, y, top, zo - 0.3f, zo, 2f);
            Block("TowerWall", stone, st, x0, mx - 1f, y, top, zi - 0.3f, zi, 2f);
            Block("TowerWall", stone, st, mx + 1f, x1, y, top, zi - 0.3f, zi, 2f);
            Block("TowerWall", stone, st, mx - 1f, mx + 1f, y, y + 1f, zi - 0.3f, zi, 1f);
            Block("TowerWall", stone, st, mx - 1f, mx + 1f, y + 2.5f, top, zi - 0.3f, zi, 1f);
            foreach (float ex in new[] { x0, x1 - 0.3f })
            {
                Block("TowerWall", stone, st, ex, ex + 0.3f, y, top, zo - 0.3f, zo + 0.6f, 1f);
                Block("TowerWall", stone, st, ex, ex + 0.3f, y, top, WallZS - 0.6f, zi, 1f);
                Block("TowerLintel", stone, st, ex, ex + 0.3f, y + 2.4f, top, zo + 0.6f, WallZS - 0.6f, 1f);
            }
            Block("TowerRoof", mStoneDark, st, x0 - 0.2f, x1 + 0.2f, top, top + 0.3f, zo - 0.5f, zi + 0.2f, 2f);
            Block("TowerBand", mRed, st, x0 - 0.03f, x1 + 0.03f, top - 0.6f, top - 0.1f, zo - 0.33f, zi + 0.03f, 1f, false);
            // the sound-tower: four posts and a small roof, open to the city
            float bz = (zo + zi) * 0.5f;
            foreach (float dx in new[] { -1.3f, 1.3f }) foreach (float dz in new[] { -1.3f, 1.3f })
                Block("BelfryPost", mStone, st, mx + dx - 0.15f, mx + dx + 0.15f, top + 0.3f, top + 2.8f, bz + dz - 0.15f, bz + dz + 0.15f, 1f, false);
            Block("BelfryRoof", mStoneDark, st, mx - 1.7f, mx + 1.7f, top + 2.8f, top + 3.1f, bz - 1.7f, bz + 1.7f, 1f, false);
            Block("BelfryCap", mRed, st, mx - 0.8f, mx + 0.8f, top + 3.1f, top + 3.6f, bz - 0.8f, bz + 0.8f, 1f, false);
            // the evening stone: a long dark slab on two ropes beside the window, and its mallet on the sill
            Block("EveningStone", mStoneDark, st, mx + 1.15f, mx + 1.95f, y + 0.7f, y + 2.3f, zi - 0.72f, zi - 0.58f, 1f, false);
            foreach (float rx in new[] { 1.3f, 1.8f }) Block("StoneRope", Lit(CityTex.Cloth(), C(180, 160, 120)), st, mx + rx - 0.03f, mx + rx + 0.03f, y + 2.3f, top, zi - 0.68f, zi - 0.62f, 1f, false);
            Block("Mallet", mWood, st, mx + 0.3f, mx + 0.75f, y + 1.0f, y + 1.1f, zi - 0.25f, zi - 0.1f, 1f, false);
            // inside: a desk of manuscript, a candle, a cold stone bench
            Block("Desk", mWood, st, x0 + 1.2f, x0 + 2.8f, y, y + 0.78f, WallZS + 1.8f, WallZS + 2.8f, 1f);
            var page = Piece("Manuscript", Meshes.FlatQuad(0.5f, 0.35f), Lit(PersonalTex.LedgerPage(6), Color.white), st); page.transform.position = new Vector3(x0 + 2f, y + 0.79f, WallZS + 2.3f);
            Torch(st, new Vector3(x0 + 2.55f, y + 1.0f, WallZS + 2.6f), 3f, 0.2f, y);
            Block("StoneBench", mStoneDark, st, x1 - 2.8f, x1 - 1.0f, y, y + 0.45f, WallZS + 1.8f, WallZS + 2.6f, 1f);
            // its stair up the inside of the wall, just east of the tower
            WallStair(st, false, WallZS, NSx0, 1);
            NameRoom("Noct's Tower", x0, x1, zo, zi, y - 1f, top);
            // approved 20 Dec ("Mateo and Noct: personal areas")
            LookAt("Look at the desk", new Vector3(x0 + 2f, y, WallZS + 1.2f), "Sheets of bark paper weighed down with stones, covered in marks only he can read. Most are crossed out.");
            LookAt("Look at the window", new Vector3(mx, y, zi - 0.9f), "A narrow window over the whole city. At dusk the canals turn the colour of old copper.");
            LookAt("Look at the stone", new Vector3(mx + 1.55f, y, zi - 1.4f), "A long slab of dark stone, hung on ropes. Tap it and it hums. The city has started setting its supper by it.");
            LookAt("Look at the stone bench", new Vector3(x1 - 1.9f, y, WallZS + 1.2f), "A cold stone bench. He says it's the only seat in the city that's honest.");
        }

        // the evening stone: struck at 18:00 each day, and when you strike it in Noct's scene (a ringing stone: a clear note, quick to fade)
        [AutoStaticsCleanup] static AudioClip bellClip;
        [AutoStaticsCleanup] static int bellDay = -1;

        static AudioClip BellClip()
        {
            if (bellClip != null) return bellClip;
            const int rate = 22050; int n = rate * 4;
            var data = new float[n];
            float[] part = { 1f, 2.76f, 5.4f }, amp = { 1f, 0.35f, 0.12f }, decay = { 1.4f, 0.5f, 0.22f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, v = 0f;
                for (int k = 0; k < part.Length; k++) v += amp[k] * Mathf.Exp(-t / decay[k]) * Mathf.Sin(2f * Mathf.PI * 294f * part[k] * t);
                data[i] = v * 0.3f * Mathf.Min(1f, t * 400f);
            }
            bellClip = AudioClip.Create("EveningStone", n, 1, rate, false);
            if (bellClip != null) bellClip.SetData(data, 0);
            return bellClip;
        }

        void RingBell(float strength)
        {
            if (player == null) return;
            float d = (player.position - NoctBell).magnitude;
            float vol = Mathf.Clamp(1f - d / 420f, 0.2f, 1f) * strength;
            AudioManager.I.PlayClip(BellClip(), vol, 1f);
        }

        void UpdateNoctBell()
        {
            var now = DateTime.Now;
            if (now.Hour != 18 || now.Minute > 1 || bellDay == now.DayOfYear) return;
            bellDay = now.DayOfYear;
            RingBell(0.8f);
        }

        static bool InGreatBathhouse(Vector3 p) { return p.x > RSBath.x && p.x < RSBath.y && p.z > WallZS + 12f && p.z < WallZS + 24f; }

        /// <summary>The Great Bathhouse: a low platform with a stair from the lane; a pillared porch; two tall halls with
        /// sweat-bath domes on their roofs; between them an open court round a raised pool, with a shrine at its back.</summary>
        void BuildGreatBathhouse(Transform st, Transform s, RingSide sd)
        {
            float v0 = RSBath.x, v1 = RSBath.y, vm = (v0 + v1) * 0.5f;
            const float hallH = 6.5f;
            var stuccoW = Lit(CityTex.Plaster(), C(246, 238, 222));
            var turquoise = Lit(null, C(64, 170, 170));
            var gold = Lit(null, C(214, 170, 70));
            // the platform, and a stair up from the lane all along its front
            float pu0 = BathPu0, pu1 = BathPu1, pv0 = BathPv0, pv1 = BathPv1;
            RBlock(sd, "BathPlatform", mStone, st, 12.3f, pu0, 0f, 0.6f, v0, v1, 2f);
            RBlock(sd, "BathPlatform", mStone, st, pu1, 23.2f, 0f, 0.6f, v0, v1, 2f);
            RBlock(sd, "BathPlatform", mStone, st, pu0, pu1, 0f, 0.6f, v0, pv0, 2f);
            RBlock(sd, "BathPlatform", mStone, st, pu0, pu1, 0f, 0.6f, pv1, v1, 2f);
            RBlock(sd, "BathStep", mStone, st, 23.2f, 24f, 0f, 0.3f, v0 + 2f, v1 - 2f, 1f);
            // the two halls (west and east of the court): tall stucco walls, a turquoise band, a gold-fret frieze, a cornice
            foreach (var hv in new[] { new Vector2(v0 + 0.5f, v0 + 9.5f), new Vector2(v1 - 9.5f, v1 - 0.5f) })
            {
                RBlock(sd, "BathHall", stuccoW, st, 13f, 22.6f, 0.6f, hallH, hv.x, hv.y, 3f);
                RBlock(sd, "BathBand", turquoise, st, 12.95f, 22.65f, 2.2f, 2.6f, hv.x - 0.05f, hv.y + 0.05f, 1f, false);
                RBlock(sd, "BathFrieze", mFrieze, st, 12.9f, 22.7f, hallH - 1.1f, hallH - 0.2f, hv.x - 0.1f, hv.y + 0.1f, 0.7f, false);
                RBlock(sd, "BathCornice", mStone, st, 12.7f, 22.9f, hallH - 0.2f, hallH + 0.15f, hv.x - 0.3f, hv.y + 0.3f, 2f, false);
                // a great doorway on the lane, dark inside, under a stepped lintel
                RBlock(sd, "BathDoor", Lit(null, C(30, 24, 20)), st, 22.6f, 22.68f, 0.6f, 4.2f, (hv.x + hv.y) * 0.5f - 1.2f, (hv.x + hv.y) * 0.5f + 1.2f, 1f, false);
                bathSteam.Add(sd.P(23f, (hv.x + hv.y) * 0.5f, 3.6f));
                RBlock(sd, "BathLintel", gold, st, 22.6f, 23f, 4.4f, 4.8f, (hv.x + hv.y) * 0.5f - 1.6f, (hv.x + hv.y) * 0.5f + 1.6f, 1f, false);
                // two sweat-bath domes (temazcalli) on the roof, with a little smoke-hole each
                for (int k = 0; k < 2; k++)
                {
                    var c = sd.P(15.5f + k * 4.6f, (hv.x + hv.y) * 0.5f, hallH + 0.15f);
                    var dome = Piece("Temazcal", Meshes.Rock(1.9f, 2100 + k + (int)hv.x, 0.04f), stuccoW, st);
                    dome.transform.position = c; dome.transform.localScale = new Vector3(1f, 0.75f, 1f);
                    Round("SmokeHole", mStoneDark, st, c + new Vector3(0f, 1.35f, 0f), 0.25f, 0.3f, 10, 1f, false);
                    bathSteam.Add(c + new Vector3(0f, 1.7f, 0f));
                }
            }
            // the court: a back wall with a waterfall spout and the shrine, colonnades along front and back, the raised pool
            RBlock(sd, "BathBackWall", stuccoW, st, 12.3f, 13f, 0.6f, 4.6f, v0 + 9.5f, v1 - 9.5f, 3f);
            RBlock(sd, "BathBackFrieze", mFrieze, st, 12.98f, 13.05f, 3.7f, 4.5f, v0 + 9.5f, v1 - 9.5f, 0.7f, false);
            for (int k = 0; k < 6; k++)
            {
                float v = v0 + 11f + k * ((v1 - v0 - 22f) / 5f);
                foreach (float u in new[] { 14.2f, 22.2f })
                {
                    if (u > 20f && Mathf.Abs(v - vm) < 3f) continue;   // the porch's gap
                    var p = sd.P(u, v, 0.6f);
                    Round("BathColumn", stuccoW, st, p, 0.3f, 4.2f, 14, 1f);
                    Round("BathCapital", gold, st, p + new Vector3(0f, 4.2f, 0f), 0.42f, 0.25f, 14, 1f, false);
                }
            }
            // colonnade roofs (front and back), open over the pool
            RBlock(sd, "ColonnadeRoof", mStone, st, 13f, 15f, 5.05f, 5.35f, v0 + 9.5f, v1 - 9.5f, 2f, false);
            RBlock(sd, "ColonnadeRoof", mStone, st, 21.4f, 23f, 5.05f, 5.35f, v0 + 9.5f, v1 - 9.5f, 2f, false);
            // the porch: two great pillars and a gold-fret lintel over the middle of the front, with banners
            foreach (float pv in new[] { vm - 3f, vm + 3f })
            {
                var p = sd.P(23f, pv, 0.6f);
                Round("PorchPillar", stuccoW, st, p, 0.45f, 6.2f, 16, 1f);
                Round("PorchCapital", gold, st, p + new Vector3(0f, 6.2f, 0f), 0.6f, 0.3f, 16, 1f, false);
                var banner = Piece("BathBanner", Meshes.Box(0.9f, 2.6f, 0.05f, 1f), Lit(CityTex.Cloth(), C(40, 150, 160)), s);
                banner.transform.position = p + new Vector3(0f, 4.4f, 0.5f);
                swayFlags.Add(banner.transform);
            }
            RBlock(sd, "PorchLintel", mFrieze, st, 22.6f, 23.4f, 6.5f, 7.3f, vm - 3.6f, vm + 3.6f, 0.7f, false);
            RBlock(sd, "PorchCrest", gold, st, 22.7f, 23.3f, 7.3f, 7.6f, vm - 2.4f, vm + 2.4f, 1f, false);
            // the sunken pool (owner, 20 Dec: open to bathers): a tiled floor 1 m below the deck, waist-deep water, a low lip
            // along the long sides, and steps down at both ends (0.25 m each, under the walker's step height)
            RBlock(sd, "PoolFloor", Surface("pool_tile", null, C(64, 170, 170), 2f), st, pu0, pu1, -6f, BathFloorY, pv0, pv1, 3f);   // painted turquoise tiles (owner's pick T3, 20 Dec)
            RBlock(sd, "PoolLip", mStone, st, pu0 - 0.4f, pu0, 0.6f, 0.75f, pv0, pv1, 1f);
            RBlock(sd, "PoolLip", mStone, st, pu1, pu1 + 0.4f, 0.6f, 0.75f, pv0, pv1, 1f);
            for (int k = 0; k < 3; k++)
            {
                float top = 0.35f - k * 0.25f, d0 = k * 0.5f, d1 = (k + 1) * 0.5f;
                RBlock(sd, "PoolStep", mStone, st, pu0, pu1, BathFloorY, top, pv0 + d0, pv0 + d1, 1f);
                RBlock(sd, "PoolStep", mStone, st, pu0, pu1, BathFloorY, top, pv1 - d1, pv1 - d0, 1f);
            }
            var pr = sd.R(pu0, pu1, pv0, pv1);
            var water = Piece("PoolWater", Meshes.FlatQuad(pr.width, pr.height), mPool ?? mWater, st);
            water.transform.position = new Vector3(pr.center.x, BathWaterY, pr.center.y);
            // the waterfall from the back wall into the pool
            var spout = sd.P(13.1f, vm, 3.2f);
            Block("Spout", gold, st, spout.x - 0.3f, spout.x + 0.3f, 3.1f, 3.4f, spout.z, spout.z + 0.5f, 1f, false);
            RBlock(sd, "Waterfall", mWater, st, 13.05f, 13.2f, 0.9f, 3.1f, vm - 0.25f, vm + 0.25f, 1f, false);
            RBlock(sd, "Channel", mStone, st, 13f, pu0 - 0.4f, 0.6f, 0.9f, vm - 0.4f, vm + 0.4f, 1f, false);
            // the shrine in the court, by the back wall
            var sh = sd.P(13.6f, vm - 2.8f, 0.6f);
            Block("ShrineBase", mStone, st, sh.x - 0.7f, sh.x + 0.7f, 0.6f, 1.1f, sh.z - 0.5f, sh.z + 0.5f, 1f);
            Block("ShrineNiche", turquoise, st, sh.x - 0.5f, sh.x + 0.5f, 1.1f, 2.4f, sh.z - 0.4f, sh.z + 0.4f, 1f);
            var fig = Piece("ShrineFigure", Meshes.Rock(0.22f, 1760, 0.1f), Lit(CityTex.Plaster(), C(220, 190, 160)), st);
            fig.transform.position = sh + new Vector3(0f, 1.7f, 0.42f);
            // benches in the colonnades
            foreach (float u in new[] { 13.6f, 21.3f })
                RBlock(sd, "BathBench", mStone, st, u - 0.3f, u + 0.3f, 0.6f, 1.05f, v0 + 11f, vm - 3.5f, 1f);
            var r = sd.R(12.3f, 24f, v0, v1);
            NameRoom("The Great Bathhouse", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 8f);
        }

        // ---------- the south side's houses ----------

        List<HouseSlot> ringSouthHouses;

        List<HouseSlot> RingSouthHouses()
        {
            if (ringSouthHouses != null) return ringSouthHouses;
            var sd = RingSouth;
            var list = ringSouthHouses = new List<HouseSlot>();
            var rng = new System.Random(2046);
            foreach (var part in new[] { new Vector2(RSg0, RSCauseway0), new Vector2(RSStairApron.y, RSg1) })
            {
                foreach (var r in CutRuns(part.x, part.y, new List<Vector2>(RSGateCanals) { new Vector2(NTx0 - 2f, NSx0 + 9.4f) }.ToArray()))   // not under Noct's tower and its stair
                {
                    float v = r.x + 0.4f;
                    while (v < r.y - 4f)
                    {
                        float w = 6f + (float)rng.NextDouble() * 3f, vb = Mathf.Min(v + w, r.y - 0.4f);
                        if (vb - v < 4f) break;
                        list.Add(MakeSlot(sd.P(5f, (v + vb) * 0.5f), sd.YawFacing(true), vb - v, 4.6f, 3.6f + (float)rng.NextDouble() * 1.6f, 8000 + list.Count, "garden"));
                        v = vb + 0.6f;
                    }
                }
            }
            var ccuts = new List<Vector2>();
            foreach (var cl in RSCrossLanes) ccuts.Add(new Vector2(cl - 2f, cl + 2f));
            ccuts.Add(RSMarket); ccuts.Add(RSCorin); ccuts.Add(RSBath); ccuts.Add(new Vector2(RSCauseway0, RSCauseway1));
            foreach (var r in CutRuns(RSc0, RSc1, ccuts.ToArray()))
            {
                float v = r.x + 0.5f;
                while (r.y - v >= 15f)
                {
                    list.Add(MakeSlot(sd.P(18f, v + 4.5f), sd.YawAlong(true), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 8000 + list.Count, null));
                    list.Add(MakeSlot(sd.P(18f, v + 10.5f), sd.YawAlong(false), 10f, 4.5f, 3.4f + (float)rng.NextDouble() * 1.4f, 8000 + list.Count, "court"));
                    v += 15.5f;
                }
            }
            // Bartholomew's armourer's workshop, facing the lane (approved 20 Dec, "Bartholomew and Lucien: personal areas")
            list.Add(MakeSlot(sd.P(22f, (RSBart.x + RSBart.y) * 0.5f), sd.YawFacing(true), RSBart.y - RSBart.x, 7f, 4.4f, 0, "bartholomew"));
            // Corin's clinic, facing the lane
            list.Add(MakeSlot(sd.P(22f, (RSCorin.x + RSCorin.y) * 0.5f), sd.YawFacing(true), RSCorin.y - RSCorin.x, 7f, 4.2f, 0, "corin"));
            return list;
        }

        void BuildRingSouthInside(Transform d, bool west)
        {
            var sd = RingSouth;
            var st = Holder(d, west ? "RingSouthWestStatic" : "RingSouthEastStatic");
            var live = Holder(d, west ? "RingSouthWestLive" : "RingSouthEastLive");
            Color[] walls = { C(238, 222, 196), C(224, 200, 168), C(232, 214, 186), C(214, 190, 160), C(240, 230, 210) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            var town = TownRooms(RingSouthHouses(), RingSouth.P(18f, (RSMarket.x + RSMarket.y) * 0.5f), "town_herbs", "town_bathkeeper");   // two enterable townsfolk houses by the market
            foreach (var h in RingSouthHouses())
            {
                if ((h.front.x < 0f) != west) continue;
                var wm = mats[n++ % mats.Length];
                string townKind; if (town.TryGetValue(h.seed, out townKind)) { TownRoom(st, live, h, wm, townKind); continue; }
                if (h.special == "corin" || h.special == "bartholomew") { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
                if (h.special == "court") Courtyard(st, sd, h.front.x - 3f, h.seed);
                if (Quality >= 1 && h.special == "garden") RoofGarden(st, h);
                if (h.special == "garden") QuayGreens(st, h);
            }
            if (west) BuildRingSouthMarket(st, live, sd);
            else
            {
                PlaceCitizen(live, "noblewoman_macaw", sd.P(22f, RSBath.x + 6f, 0.6f), 2f); PlaceCitizen(live, "farmer_deer", sd.P(26f, 70f), 4f);
                // townsfolk in the pool, wading about
                PlaceCitizen(live, "fisherman_otter", sd.P(18f, BathPv0 + 3.4f, BathFloorY), 1.0f);
                PlaceCitizen(live, "merchant_armadillo", sd.P(18.4f, BathPv1 - 3.2f, BathFloorY), 1.0f);
            }
            if (west) PlaceCitizen(live, "farmer_deer", sd.P(26f, -100f), 4f);
            Merge(st);
        }

        void BuildRingSouthMarket(Transform st, Transform live, RingSide sd)
        {
            RBlock(sd, "MarketSquare", mPaving, st, 12.3f, 24f, 0f, 0.02f, RSMarket.x, RSMarket.y, 3f, false);
            for (int k = 0; k < 3; k++) Stall(st, sd.P(19.5f, RSMarket.x + 3f + k * 5f), 70 + k);
            var sh = sd.P(14f, (RSMarket.x + RSMarket.y) * 0.5f);
            Block("ShrineBase", mStone, st, sh.x - 0.9f, sh.x + 0.9f, 0f, 0.6f, sh.z - 0.9f, sh.z + 0.9f, 1f);
            Block("ShrineNiche", mRed, st, sh.x - 0.6f, sh.x + 0.6f, 0.6f, 2.0f, sh.z - 0.6f, sh.z + 0.6f, 1f);
            var fig = Piece("ShrineFigure", Meshes.Rock(0.22f, 1770, 0.1f), Lit(CityTex.Plaster(), C(120, 170, 90)), st);
            fig.transform.position = sh + new Vector3(0f, 1.1f, 0.62f);
            for (int k = 0; k < 4; k++) { var f = Piece("Marigold", Meshes.Rock(0.12f, 1780 + k, 0.3f), Lit(null, C(240, 150, 40)), st); f.transform.position = sh + new Vector3(-0.6f + k * 0.4f, 0.65f, 1.0f); }
            var r = sd.R(12.3f, 24f, RSMarket.x, RSMarket.y);
            NameRoom("The South Ring Market", r.xMin, r.xMax, r.yMin, r.yMax, -1.5f, 6f);
            PlaceCitizen(live, "merchant_armadillo", sd.P(21.5f, RSMarket.x + 8f), 1.5f);
        }
    }
}
