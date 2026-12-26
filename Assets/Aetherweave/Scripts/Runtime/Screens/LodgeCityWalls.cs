using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The city's outer walls, gates and causeways (owner's plan, 20 Dec: "Residential ring, walls and gates: plan").
    /// A square of stone walls 7 m high and 4 m thick, about 185 m out, with a walk along the top all the way round,
    /// reached by a stair beside each gate. Four gates where the causeways pass through: the West gate (Tlachi's post,
    /// over the West Causeway and the canoe to Bram's yard), the East gate with its water gate for the farm canoe, and
    /// the new North and South gates. Three new causeways: East (market to the East gate and down onto the fields),
    /// North (through the palace precinct's north gate, now open) and South (from the temple plaza).
    /// The residential ring that fills the band inside the walls comes next.
    /// </summary>
    public partial class LodgeCityScreen
    {
        // "A tighter city" (20 Dec): the west wall came in 42 m (x -182 to -140); the strip x -150..-108 of the old plan was cut
        // out (filler houses), everything west of it moved 42 m east. WallX is the east wall; WallXW the west.
        const float WestCut = 42f, WallXW = 182f - WestCut;
        // Step 4 (north): the north wall came in 28 m (z 182 to 154): one row of the quarters' house blocks (z 122..150) was cut
        // out; everything north of it moved 28 m south. 28, not 42: the palace precinct reaches z 118.
        const float NorthCut = 28f;
        // Step 5 (east): the east wall came in 42 m (x 182 to 140): the strip x 108..150 of the old plan was cut out of the
        // fishers' and stonemasons' quarters and the north and south rings; everything east of it moved 42 m west.
        const float EastCut = 42f;
        // Step 6 (south): the south wall came in 28 m (z -174 to -146): the quarters' bottom row of blocks (z -142..-114) was
        // cut out; everything south of it moved 28 m north. 28: the temple plaza reaches z -114.
        const float SouthCut = 28f;
        const float WallX = 182f - EastCut, WallZN = 182f - NorthCut, WallZS = -174f + SouthCut, WallThick = 4f, CityWallH = 7f;
        const float EcZ0 = -10f, EcZ1 = -6f;              // the East Causeway's width (z)
        const float FarmLaneZ = -20f;                     // the farm canoe's lane, through the water gate south of it
        const float FieldX0 = 195f - EastCut;                       // the chinampa fields start here now, just outside the walls

        // gate openings along each wall: (from, to) on the wall's own axis
        static readonly Vector2[] WestGates = { new Vector2(-19f, -11f) };       // the West Causeway and the canoe beside it
        static readonly Vector2[] EastGates = { new Vector2(-23f, -5f) };        // the water gate (z -22..-18) and the East Causeway (z -10..-6)
        static readonly Vector2[] NorthGates = { new Vector2(-3f, 3f) };
        static readonly Vector2[] SouthGates = { new Vector2(-3f, 3f) };
        // water gates, two in each wall (owner, 20 Dec): canals from the ring out to the lake, each with a gate that
        // rises by day and drops at night, and a winch on the wall walk to work it by hand. The walk goes over the top.
        static readonly float[] WaterGateAt = { -100f, 90f };
        const float WaterGateHalf = 2.5f;
        class WaterGate { public Transform grille; public bool open, forced; public Vector3 winch; }
        readonly List<WaterGate> waterGates = new List<WaterGate>();

        static bool OnCityWall(Vector3 p)
        {
            if (p.y < CityWallH - 0.5f) return false;
            float ax = Mathf.Abs(p.x), wx = p.x < 0f ? WallXW : WallX;
            return (ax > wx - 0.2f && ax < wx + WallThick + 0.2f) || (p.z > WallZN - 0.2f && p.z < WallZN + WallThick + 0.2f) || (p.z < WallZS + 0.2f && p.z > WallZS - WallThick - 0.2f);
        }

        void BuildWallsAndGates(Transform root)
        {
            var s = Holder(root, "CityWalls");
            var st = Holder(s, "CityWallsStatic");
            // the four walls (west and east run the full height of the square; north and south fit between them)
            waterGates.Clear();
            var wg = new Vector2[WaterGateAt.Length];
            for (int k = 0; k < wg.Length; k++) wg[k] = new Vector2(WaterGateAt[k] - WaterGateHalf, WaterGateAt[k] + WaterGateHalf);
            WallSide(st, s, true, -WallXW - WallThick, -WallXW, WallZS - WallThick, WallZN + WallThick, -1, WestGates, wg, new Vector2(-29.4f, -27.8f),
                new[] { new Vector2(LTz0, LTz1), new Vector2(LSz0 + 6.8f, LSz0 + 8.4f) });   // Lucien's moon terrace and its stair
            WallSide(st, s, true, WallX, WallX + WallThick, WallZS - WallThick, WallZN + WallThick, 1, EastGates, wg, new Vector2(3.8f, 5.4f));
            WallSide(st, s, false, WallZN, WallZN + WallThick, -WallXW, WallX, 1, NorthGates, wg, new Vector2(11.8f, 13.4f));
            WallSide(st, s, false, WallZS - WallThick, WallZS, -WallXW, WallX, -1, SouthGates, wg, new Vector2(11.8f, 13.4f),
                new[] { new Vector2(NTx0, NTx1), new Vector2(NSx0 + 6.8f, NSx0 + 8.4f) });   // Noct's bell tower and its stair
            // the stairs up, beside each gate, on the inside, each with a little landing joining it to its causeway
            WallStair(st, true, -WallXW, -21f, -1);            // west: south of the gate (the canoe to Bram's yard runs north of the causeway)
            // (the west ring's garden strip is the stair's landing now, LodgeCityRing)
            WallStair(st, true, WallX, -3f, 1);              // east: north of the gate
            Block("StairLink", mStoneDark, st, WallX - 1.5f, WallX, -6f, 0f, EcZ1, -3f, 2f);   // (the east ring's stair apron runs up beside it)
            WallStair(st, false, WallZN, 5f, 1);             // north: east of the gate
            // (the north ring's stair apron is the north stair's landing now, LodgeCityRingNorth)
            WallStair(st, false, WallZS, 5f, 1);             // south: east of the gate
            // (the south ring's stair apron is the south stair's landing now, LodgeCityRingSouth)
            // the warden's post on the wall top over the West gate: a table, the ledger, a stool
            LBlock("WardenTable", mWood, st, -WallXW - 3.2f, -WallXW - 1.6f, CityWallH, CityWallH + 0.8f, -16.6f, -15.4f, 1f, true);
            var book = Piece("WestLedger", Meshes.FlatQuad(0.5f, 0.36f), Lit(PersonalTex.LedgerPage(1), Color.white), st);
            book.transform.position = new Vector3(-WallXW - 2.4f, CityWallH + 0.82f, -16f);
            Round("WardenStool", mWood, st, new Vector3(-WallXW - 2.4f, CityWallH, -17.4f), 0.22f, 0.45f, 10, 1f);
            foreach (var g in new[] { new Vector3(-WallXW + 0.6f, 3.4f, -19.6f), new Vector3(WallX - 0.6f, 3.4f, -23.6f), new Vector3(3.6f, 3.4f, WallZN - 0.6f), new Vector3(3.6f, 3.4f, WallZS + 0.6f) })
                Torch(s, g, 9f, 0.4f, 0f);
            Merge(st);
            NameRoom("The West Gate", -WallXW - WallThick - 1f, -WallXW + 2f, -19.5f, -10.5f, -1.5f, 6.5f);
            NameRoom("The East Gate", WallX - 2f, WallX + WallThick + 1f, -23.5f, -4.5f, -1.5f, 6.5f);
            NameRoom("The North Gate", -3.5f, 3.5f, WallZN - 2f, WallZN + WallThick + 1f, -1.5f, 6.5f);
            NameRoom("The South Gate", -3.5f, 3.5f, WallZS - WallThick - 1f, WallZS + 2f, -1.5f, 6.5f);
            NameRoom("The City Walls", -WallXW - WallThick - 1f, WallX + WallThick + 1f, WallZS - WallThick - 1f, WallZN + WallThick + 1f, CityWallH - 0.5f, CityWallH + 4f);

            BuildNewCauseways(s);
        }

        /// <summary>One wall: a run along z (alongZ) or x, solid between the gate openings, with a lintel over each
        /// opening so the walk goes on over it, merlons on the outside (outward -1 or +1), barriers on both top edges.</summary>
        void WallSide(Transform st, Transform live, bool alongZ, float a0, float a1, float from, float to, int outward, Vector2[] gates, Vector2[] waters, Vector2 stairGap, Vector2[] moreGaps = null)
        {
            // a0..a1: the wall's thickness on the cross axis; from..to: its run
            var openings = new List<Vector2>(gates); openings.AddRange(waters);
            openings.Sort((p, q) => p.x.CompareTo(q.x));
            var cuts = new List<float> { from };
            foreach (var g in openings) { cuts.Add(g.x); cuts.Add(g.y); }
            cuts.Add(to);
            for (int k = 0; k + 1 < cuts.Count; k += 2) WallBlock(st, alongZ, a0, a1, cuts[k], cuts[k + 1], -6f, CityWallH, "CityWall");
            foreach (var g in gates)
            {
                WallBlock(st, alongZ, a0, a1, g.x, g.y, 5f, CityWallH, "GateLintel");
                // the road gates have no gate leaves to close; only the water gates do
                WallBlock(st, alongZ, a0 - 0.05f, a1 + 0.05f, g.x - 0.05f, g.y + 0.05f, 5.6f, 6.3f, "GateFret", mFrieze);
                // towers either side, standing out from the wall's outer face, taller than the walk
                float t0 = outward < 0 ? a0 - 3f : a1, t1 = outward < 0 ? a0 : a1 + 3f;
                WallBlock(st, alongZ, t0, t1, g.x - 6f, g.x, -6f, CityWallH + 3f, "GateTower");
                WallBlock(st, alongZ, t0, t1, g.y, g.y + 6f, -6f, CityWallH + 3f, "GateTower");
                WallBlock(st, alongZ, t0 - 0.05f, t1 + 0.05f, g.x - 6.05f, g.x + 0.05f, CityWallH + 1.2f, CityWallH + 1.9f, "TowerFret", mFrieze);
                WallBlock(st, alongZ, t0 - 0.05f, t1 + 0.05f, g.y - 0.05f, g.y + 6.05f, CityWallH + 1.2f, CityWallH + 1.9f, "TowerFret", mFrieze);
            }
            // the water gates: a lintel carrying the walk, a timber grille that rises and falls, a winch on the walk above
            foreach (var g in waters)
            {
                WallBlock(st, alongZ, a0, a1, g.x, g.y, 4.6f, CityWallH, "WaterGateLintel");
                WallBlock(st, alongZ, a0 - 0.05f, a1 + 0.05f, g.x - 0.05f, g.y + 0.05f, 4.6f, 4.9f, "WaterGateFret", mFrieze);
                float mid = (a0 + a1) * 0.5f, c = (g.x + g.y) * 0.5f;
                var grille = new GameObject("WaterGateGrille").transform; grille.SetParent(live, false);
                grille.position = alongZ ? new Vector3(mid, 0f, c) : new Vector3(c, 0f, mid);
                grille.rotation = Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f);
                var timber = Lit(CityTex.Wood(), C(110, 76, 50));
                for (int b = 0; b < 7; b++) LBlock("GrilleBar", timber, grille, -2.4f + b * 0.8f - 0.1f, -2.4f + b * 0.8f + 0.1f, -2.2f, 2.6f, -0.12f, 0.12f, 1f);
                for (int b = 0; b < 3; b++) LBlock("GrilleRail", timber, grille, -2.5f, 2.5f, -1.4f + b * 1.9f, -1.2f + b * 1.9f, -0.16f, 0.16f, 1f);
                float inner = outward < 0 ? a1 - 1.0f : a0 + 1.0f;   // on the walk, by its inner edge, right over the gate
                var winch = alongZ ? new Vector3(inner, CityWallH, c) : new Vector3(c, CityWallH, inner);
                var drum = Piece("WinchDrum", Meshes.Cylinder(0.3f, 1.2f, 12, 1f), timber, st);
                drum.transform.position = winch + new Vector3(0f, 0.6f, 0f); drum.transform.rotation = Quaternion.Euler(alongZ ? 90f : 0f, 0f, alongZ ? 0f : 90f);
                LBlock("WinchPost", timber, st, winch.x - 0.1f, winch.x + 0.1f, CityWallH, CityWallH + 0.9f, winch.z - 0.1f, winch.z + 0.1f, 1f);
                var gate = new WaterGate { grille = grille, winch = winch };
                waterGates.Add(gate);
                AddAct("Work the water-gate winch", winch, 1.6f, () => { gate.forced = true; gate.open = !gate.open; });
            }
            // a band of red along the top, merlons on the outer edge
            WallBlock(st, alongZ, a0 - 0.04f, a1 + 0.04f, from, to, CityWallH - 0.6f, CityWallH - 0.1f, "WallBand", mRed);
            float outer0 = outward < 0 ? a0 : a1 - 0.5f, outer1 = outward < 0 ? a0 + 0.5f : a1;
            for (float p = from + 1.2f; p < to - 0.6f; p += 2.4f) WallBlock(st, alongZ, outer0, outer1, p - 0.45f, p + 0.45f, CityWallH, CityWallH + 1.2f, "Merlon");
            // barriers along both top edges (the inner one is open where a stair arrives; WallStair adds its own sides)
            float inner0 = outward < 0 ? a1 - 0.3f : a0, inner1 = outward < 0 ? a1 : a0 + 0.3f;
            WallBarrier(alongZ, outer0, outer1, from, to);
            var gaps = new List<Vector2> { stairGap }; if (moreGaps != null) gaps.AddRange(moreGaps);
            foreach (var r in CutRuns(from, to, gaps.ToArray())) WallBarrier(alongZ, inner0, inner1, r.x, r.y);
        }

        void WallBlock(Transform st, bool alongZ, float a0, float a1, float b0, float b1, float y0, float y1, string name, Material m = null)
        {
            if (alongZ) Block(name, m ?? mStone, st, a0, a1, y0, y1, b0, b1, 3f);
            else Block(name, m ?? mStone, st, b0, b1, y0, y1, a0, a1, 3f);
        }

        void WallBarrier(bool alongZ, float a0, float a1, float b0, float b1)
        {
            if (b1 <= b0) return;
            if (alongZ) Barrier(a0, a1, CityWallH, CityWallH + 1.6f, b0, b1);
            else Barrier(b0, b1, CityWallH, CityWallH + 1.6f, a0, a1);
        }

        /// <summary>A stair up the inside face of a wall: 28 steps of 0.25 m, 1.5 m wide, starting at start along the wall
        /// and climbing in direction dir. face: the wall's inner face (x for the west and east walls, z for north and south).</summary>
        void WallStair(Transform st, bool alongZ, float face, float start, int dir)
        {
            const int steps = 28; const float rise = 0.25f, run = 0.3f, w = 1.5f;
            float side = face < 0 ? 1f : -1f;   // the inside of the city
            float c0 = face < 0 ? face : face - w, c1 = face < 0 ? face + w : face;
            for (int i = 0; i < steps; i++)
            {
                float p0 = start + dir * i * run, p1 = start + dir * (i + 1) * run;
                WallBlock(st, alongZ, c0, c1, Mathf.Min(p0, p1), Mathf.Max(p0, p1), -6f, (i + 1) * rise, "WallStep", mStoneDark);
            }
            // a low wall along the stair's open side, and its barrier
            float o0 = face < 0 ? face + w : face - w - 0.2f, o1 = o0 + 0.2f;
            float e0 = start, e1 = start + dir * steps * run;
            WallBlock(st, alongZ, o0, o1, Mathf.Min(e0, e1), Mathf.Max(e0, e1), 0f, steps * rise + 0.6f, "StairWall", mStone);
            if (alongZ) Barrier(o0, o1, 0f, steps * rise + 1.6f, Mathf.Min(e0, e1), Mathf.Max(e0, e1));
            else Barrier(Mathf.Min(e0, e1), Mathf.Max(e0, e1), 0f, steps * rise + 1.6f, o0, o1);
        }

        // ---------- the three new causeways ----------

        void BuildNewCauseways(Transform root)
        {
            var st = Holder(root, "NewCauseways");
            // North: from the precinct's north gate (now open), steps down off the terrace, over the canoe route, to the North gate
            Block("NorthThreshold", mStone, st, -4.2f, 4.2f, 0f, TerraceY, PZ1 - WallT * 0.5f, PZ1 + WallT * 0.5f, 1f);
            for (int i = 0; i < 4; i++) Block("NorthGateStep", mStone, st, -4.2f, 4.2f, -0.4f, TerraceY - (i + 1) * 0.3f, PZ1 + 0.6f + i * 0.6f, PZ1 + 1.2f + i * 0.6f, 1f);
            CausewayZ(st, -2f, 2f, PZ1 + 3f, 109f);
            HumpBridge(st, -2f, 109f, 115f);
            // open where the north ring's courtyards and lane (z 154..170) and quay walk (174..177) meet it, and on the east
            // where the stair apron runs up to the wall
            CausewayZ(st, -2f, 2f, 115f, WallZN + WallThick, new[] { new Vector2(WallZN - 28f, WallZN - 12f), new Vector2(WallZN - 8f, WallZN - 5f) },
                new[] { new Vector2(WallZN - 28f, WallZN - 12f), new Vector2(WallZN - 8f, WallZN) });
            Landing(st, -2.8f, 2.8f, WallZN + WallThick, WallZN + WallThick + 6f, true);
            // South: from the temple plaza's south edge to the South gate
            // open where the south ring's quay walk (z -169..-166) and courtyards and lane (-162..-146) meet it, and on the east
            // where the stair apron runs up to the wall
            CausewayZ(st, -2f, 2f, WallZS - WallThick, -114f, new[] { new Vector2(WallZS + 5f, WallZS + 8f), new Vector2(WallZS + 12f, WallZS + 28f) },
                new[] { new Vector2(WallZS, WallZS + 8f), new Vector2(WallZS + 12f, WallZS + 28f) });
            Landing(st, -2.8f, 2.8f, WallZS - WallThick - 6f, WallZS - WallThick, false);
            // East: from the market's east edge to the East gate, then steps down onto the first field
            Block("EastCauseway", mStoneDark, st, MX1, WallX + WallThick + 4f, -6f, -0.01f, EcZ0, EcZ1, 3f);
            Block("EastCausewayTop", mPaving, st, MX1, WallX + WallThick + 4f, -0.01f, 0f, EcZ0, EcZ1, 3f, false);
            // its walls are open where the east ring's lane and courtyards (x 154..170) and quay walk (174..177) meet it, and on
            // the north where the stair apron runs up to the wall
            foreach (var r in CutRuns(MX1, WallX + WallThick + 4f, new[] { new Vector2(WallX - 28f, WallX - 12f), new Vector2(WallX - 8f, WallX - 5f) }))
            { Block("EastCausewayWall", mStone, st, r.x, r.y, 0f, 0.5f, EcZ0, EcZ0 + 0.3f, 2f); Barrier(r.x, r.y, 0f, 1.6f, EcZ0 - 0.3f, EcZ0); }
            foreach (var r in CutRuns(MX1, WallX + WallThick + 4f, new[] { new Vector2(WallX - 28f, WallX - 12f), new Vector2(WallX - 8f, WallX) }))
            { Block("EastCausewayWall", mStone, st, r.x, r.y, 0f, 0.5f, EcZ1 - 0.3f, EcZ1, 2f); Barrier(r.x, r.y, 0f, 1.6f, EcZ1, EcZ1 + 0.3f); }
            float fx = WallX + WallThick + 4f;   // 190: the steps run down to the field's edge at 195
            for (int i = 0; i < 4; i++) Block("FieldStep", mStone, st, fx + i * 1.25f, fx + (i + 1) * 1.25f, -1.6f, -(i + 1) * 0.3f, EcZ0, EcZ1, 1f);
            Barrier(fx, FieldX0, -1.6f, 0.6f, EcZ0 - 0.3f, EcZ0); Barrier(fx, FieldX0, -1.6f, 0.6f, EcZ1, EcZ1 + 0.3f);
            Merge(st);
            NameRoom("The North Causeway", -2.5f, 2.5f, PZ1 + 0.6f, WallZN, -1.5f, 4f);
            NameRoom("The South Causeway", -2.5f, 2.5f, WallZS, -114f, -1.5f, 4f);
            NameRoom("The East Causeway", MX1, WallX, EcZ0 - 0.5f, EcZ1 + 0.5f, -1.5f, 4f);
        }

        /// <summary>A causeway along z whose side walls are open at the given ranges (west side, east side).</summary>
        void CausewayZ(Transform st, float x0, float x1, float z0, float z1, Vector2[] westCuts, Vector2[] eastCuts)
        {
            Block("Causeway", mStoneDark, st, x0, x1, -6f, -0.01f, z0, z1, 3f);
            Block("CausewayTop", mPaving, st, x0, x1, -0.01f, 0f, z0, z1, 3f, false);
            foreach (var r in CutRuns(z0, z1, westCuts)) { Block("CausewayWall", mStone, st, x0, x0 + 0.3f, 0f, 0.5f, r.x, r.y, 2f); Barrier(x0 - 0.3f, x0, 0f, 1.6f, r.x, r.y); }
            foreach (var r in CutRuns(z0, z1, eastCuts)) { Block("CausewayWall", mStone, st, x1 - 0.3f, x1, 0f, 0.5f, r.x, r.y, 2f); Barrier(x1, x1 + 0.3f, 0f, 1.6f, r.x, r.y); }
        }

        void CausewayZ(Transform st, float x0, float x1, float z0, float z1, float gap0 = 0f, float gap1 = 0f)
        {
            Block("Causeway", mStoneDark, st, x0, x1, -6f, -0.01f, z0, z1, 3f);
            Block("CausewayTop", mPaving, st, x0, x1, -0.01f, 0f, z0, z1, 3f, false);
            Block("CausewayWall", mStone, st, x0, x0 + 0.3f, 0f, 0.5f, z0, z1, 2f);
            Barrier(x0 - 0.3f, x0, 0f, 1.6f, z0, z1);
            // the east side, open from gap0 to gap1 where a stair's landing joins it
            var runs = gap1 > gap0 ? new[] { new Vector2(z0, gap0), new Vector2(gap1, z1) } : new[] { new Vector2(z0, z1) };
            foreach (var r in runs) { if (r.y <= r.x) continue; Block("CausewayWall", mStone, st, x1 - 0.3f, x1, 0f, 0.5f, r.x, r.y, 2f); Barrier(x1, x1 + 0.3f, 0f, 1.6f, r.x, r.y); }
        }

        bool WaterGateOpenNear(Vector3 p)
        {
            foreach (var g in waterGates) if (g.grille != null && (new Vector2(g.grille.position.x - p.x, g.grille.position.z - p.z)).magnitude < 8f) return g.open;
            return true;
        }

        /// <summary>The water gates rise by day and drop at night, unless you've worked a winch this visit.</summary>
        void UpdateWaterGates(float dt)
        {
            bool day = tod != Tod.Night;
            foreach (var g in waterGates)
            {
                if (g.grille == null) continue;
                if (!g.forced) g.open = day;
                var p = g.grille.position;
                float want = g.open ? 2.3f : 0f;   // open, the grille's foot clears a canoe; its top hides in the lintel
                p.y = Mathf.MoveTowards(p.y, want, dt * 1.2f);
                g.grille.position = p;
            }
        }

        /// <summary>A stone landing on the lake outside a gate, with a low wall round its three open sides.</summary>
        void Landing(Transform st, float x0, float x1, float z0, float z1, bool north)
        {
            Block("Landing", mStoneDark, st, x0, x1, -6f, 0f, z0, z1, 3f);
            float zo = north ? z1 : z0;
            Block("LandingWall", mStone, st, x0, x1, 0f, 0.6f, north ? zo - 0.3f : zo, north ? zo : zo + 0.3f, 1f);
            Block("LandingWall", mStone, st, x0, x0 + 0.3f, 0f, 0.6f, z0, z1, 1f);
            Block("LandingWall", mStone, st, x1 - 0.3f, x1, 0f, 0.6f, z0, z1, 1f);
            Barrier(x0, x1, 0f, 1.6f, north ? zo : zo - 0.3f, north ? zo + 0.3f : zo);
            Barrier(x0 - 0.3f, x0, 0f, 1.6f, z0, z1); Barrier(x1, x1 + 0.3f, 0f, 1.6f, z0, z1);
            // a few canoes moored at the landing
            for (int k = 0; k < 2; k++)
            {
                var hull = Piece("MooredCanoe", Meshes.Box(0.95f, 0.42f, 3.4f, 1f), Lit(CityTex.Wood(), C(150, 96, 60)), st);
                hull.transform.position = new Vector3(k == 0 ? x0 - 1.2f : x1 + 1.2f, -1.6f, north ? z1 - 0.5f : z0 + 0.5f);   // clear of the gate towers
            }
        }
    }
}
