using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The city's trade quarters (owner's plan, 20 Dec: "City streets plan: four trade quarters"). Each is a grid of
    /// straight streets beside straight canals, the Tenochtitlan way: rows of houses face a street on one side and
    /// back onto a canal on the other, and cross streets bridge the canals. The ground, quays, bridges and barriers
    /// are always built; the houses, plaza and walk-in buildings are a district, with a cheap outline shown from afar.
    /// First quarter: the potters and weavers, south-west (x -150..-44, z -142..-26).
    /// </summary>
    public partial class LodgeCityScreen
    {
        // ---------- a quarter's grid: strips of houses, streets and canals along z, columns along x ----------

        enum Strip { Street, HousesN, HousesS, Canal }   // HousesN: fronts face north (street to the north)

        struct Band { public float z0, z1; public Strip kind; public Band(float z0, float z1, Strip kind) { this.z0 = z0; this.z1 = z1; this.kind = kind; } }

        // the potters' quarter, north to south: a quay street, then (houses, canal, houses, street) four times
        static readonly Band[] SWBands =
        {
            new Band(-30f, -26f, Strip.Street),
            new Band(-40f, -30f, Strip.HousesN), new Band(-44f, -40f, Strip.Canal), new Band(-54f, -44f, Strip.HousesS), new Band(-58f, -54f, Strip.Street),
            new Band(-68f, -58f, Strip.HousesN), new Band(-72f, -68f, Strip.Canal), new Band(-82f, -72f, Strip.HousesS), new Band(-86f, -82f, Strip.Street),
            new Band(-96f, -86f, Strip.HousesN), new Band(-100f, -96f, Strip.Canal), new Band(-110f, -100f, Strip.HousesS), new Band(-114f, -110f, Strip.Street),
            // (step 6: the bottom row of blocks, z -142..-114, was cut)
        };
        // columns, west to east: cross streets (they bridge the canals) and the house segments between them
        static readonly float[] SWStreetsX0 = { -108f, -90f, -70f, -48f };   // each street is 4 m wide (step 3 of "A tighter city": the west 42 m cut away)
        const float SWx0 = -108f, SWx1 = -44f, SWz0 = -142f + SouthCut, SWz1 = -26f;
        const float SWReynX = -86f, SWReynZ = -72f;         // east of x -86 (was -100, before the quarter lost its west strip) and north of z -72 stays open water round Reyn's islet
        static readonly Rect SWPyramid = Rect.MinMaxRect(-100f, -110f, -70f, -86f);   // the quarter's pyramid on its platform
        static readonly Rect SWPlaza = Rect.MinMaxRect(-66f, -110f, -48f, -86f);      // the plaza and its shrine

        static bool InSWQuarter(Vector3 p) { return p.x > SWx0 - 1f && p.x < SWx1 + 1f && p.z > SWz0 - 1f && p.z < SWz1 + 1f && !(p.x > SWReynX + 0.5f && p.z > SWReynZ + 0.5f); }

        static bool SWLand(float x, float z)
        {
            if (x < SWx0 || x > SWx1 || z < SWz0 || z > SWz1) return false;
            return !(x > SWReynX && z > SWReynZ);
        }

        // where a band's ground (or canal) ends on the east: at x -100 north of z -72 (Reyn's water) and where the
        // pyramid platform and the plaza take over (z -110..-86)
        static float BandEnd(Band b)
        {
            if (b.z0 >= SWReynZ - 0.01f) return SWReynX;
            if (b.z0 >= SWPyramid.yMin - 0.01f && b.z1 <= SWPyramid.yMax + 0.01f) return SWPyramid.xMin;
            return SWx1;
        }

        // Ozric's home and Toma's workshop (fronts at z -82 facing south, and z -114 facing north; 7 m deep)
        static bool InOzricHome(Vector3 p) { return p.x > -60.5f && p.x < -53.5f && p.z > -82f && p.z < -75f && p.y < 3f; }
        static bool InJasperHome(Vector3 p) { return p.x > -100.5f && p.x < -93.5f && p.z > -1f && p.z < 6f && p.y < 3f; }
        static bool InTomaWorkshop(Vector3 p) { return p.x > -100.5f && p.x < -93.5f && p.z > -37f && p.z < -30f && p.y < 3f; }

        static bool SWIsStreetX(float x) { foreach (var s in SWStreetsX0) if (x >= s && x <= s + 4f) return true; return false; }

        void BuildQuarterSW(Transform root)
        {
            var s = Holder(root, "PottersQuarterShell");
            var st = Holder(s, "PottersQuarterGround");
            var kerb = mStoneDark;
            // ground: every band that isn't canal, across the quarter, cut back east of x -100 north of z -72
            foreach (var b in SWBands)
            {
                if (b.kind == Strip.Canal) continue;
                Block("QuarterGround", b.kind == Strip.Street ? mPaving : (mDirt ?? mPaving), st, SWx0, BandEnd(b), -6f, 0f, b.z0, b.z1, 3f);
            }
            // canals: water shows through; the cross streets bridge them with planks and low rails
            foreach (var b in SWBands)
            {
                if (b.kind != Strip.Canal) continue;
                float xb = BandEnd(b);
                float x = SWx0;
                foreach (var sx in SWStreetsX0)
                {
                    if (sx >= xb) break;
                    // the canal run from x to sx: kerbs and barriers on both banks
                    if (sx > x + 0.1f) CanalRun(st, kerb, x, sx, b.z0, b.z1);
                    // the bridge across at the cross street
                    Block("CanalBridge", mWood, st, sx, sx + 4f, -0.35f, 0f, b.z0, b.z1, 1f);
                    Block("BridgeRail", mStone, st, sx, sx + 0.3f, 0f, 0.6f, b.z0, b.z1, 1f);
                    Block("BridgeRail", mStone, st, sx + 3.7f, sx + 4f, 0f, 0.6f, b.z0, b.z1, 1f);
                    Barrier(sx - 0.3f, sx, 0f, 1.6f, b.z0, b.z1); Barrier(sx + 4f, sx + 4.3f, 0f, 1.6f, b.z0, b.z1);
                    x = sx + 4f;
                }
                if (xb > x + 0.1f) CanalRun(st, kerb, x, xb, b.z0, b.z1);
            }
            // the quarter's pyramid platform and the plaza are paved over the canal between them
            Block("PyramidPlatform", mStone, st, SWPyramid.xMin, SWPyramid.xMax, -6f, 0f, SWPyramid.yMin, SWPyramid.yMax, 3f);
            Block("PlazaFloor", mPaving, st, SWPlaza.xMin, SWPlaza.xMax, -6f, 0f, SWPlaza.yMin, SWPlaza.yMax, 3f);
            Block("PlazaFloorX", mPaving, st, -70f, -66f, -6f, 0f, SWPlaza.yMin, SWPlaza.yMax, 3f);
            Block("PlazaFloorE", mPaving, st, -48f, SWx1, -6f, 0f, SWPlaza.yMin, SWPlaza.yMax, 3f);
            Pyramid(st, new Vector3(-85f, 0f, -98f), 22f, 3);
            Barrier(-96.2f, -73.8f, 0f, 3f, -109.2f, -86.8f);   // the pyramid's tiers have no collider of their own

            // quays round the outside, open at the bridges
            // north edge: bridges up to the West Causeway at the two cross streets x -108 and -90
            QuayX(st, -104f, -90f, SWz1, true);
            foreach (var r in CutRuns(SWx0, SWx1, RSQuarterBridges)) QuayX(st, r.x, r.y, SWz0, false);   // open at the bridges from the south ring
            foreach (var r in CutRuns(SWz0, SWz1, new[] { new Vector2(-114f, -110f), new Vector2(-58f, -54f) })) QuayZ(st, SWx0, r.x, r.y, false);   // open at the bridges from the west ring
            QuayX(st, SWReynX, SWx1, SWReynZ, true);   // facing Reyn's water
            QuayZ(st, SWReynX, SWReynZ, SWz1, true);
            // east edge facing the temple plaza: open at the two bridges (z -86..-82 and -114..-110)
            QuayZ(st, SWx1, SWz0, -114f, true); QuayZ(st, SWx1, -110f, -86f, true); QuayZ(st, SWx1, -82f, SWReynZ, true);
            for (int k = 0; k < 2; k++)
            {
                float z0 = k == 0 ? -86f : -114f;
                Block("PlazaBridge", mStone, st, SWx1, -36f, -6f, 0f, z0, z0 + 4f, 2f);
                Block("PlazaBridgeRail", mStone, st, SWx1, -36f, 0f, 0.6f, z0, z0 + 0.3f, 1f);
                Block("PlazaBridgeRail", mStone, st, SWx1, -36f, 0f, 0.6f, z0 + 3.7f, z0 + 4f, 1f);
                Barrier(SWx1, -36f, 0f, 1.6f, z0 - 0.3f, z0); Barrier(SWx1, -36f, 0f, 1.6f, z0 + 4f, z0 + 4.3f);
            }
            for (int k = 0; k < 2; k++)
            {
                float x0 = k == 0 ? -108f : -90f;
                Block("CausewayBridge", mStone, st, x0, x0 + 4f, -6f, 0f, SWz1, CwZ0, 2f);
                Block("CausewayBridgeRail", mStone, st, x0, x0 + 0.3f, 0f, 0.6f, SWz1, CwZ0, 1f);
                Block("CausewayBridgeRail", mStone, st, x0 + 3.7f, x0 + 4f, 0f, 0.6f, SWz1, CwZ0, 1f);
                Barrier(x0 - 0.3f, x0, 0f, 1.6f, SWz1, CwZ0); Barrier(x0 + 4f, x0 + 4.3f, 0f, 1.6f, SWz1, CwZ0);
            }
            Merge(st);
            NameRoom("The Potters' Quarter", SWx0, SWx1, SWz0, SWz1, -1.5f, 12f);

            // from afar: a plain block per house, shown whenever the district itself is hidden
            var far = Holder(s, "PottersQuarterFar");
            var farMat = Lit(CityTex.Plaster(), C(214, 186, 150));
            foreach (var h in SWHouses()) Block("FarHouse", farMat, far, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(far);
            var d = AddDistrict("PottersQuarter", Rect.MinMaxRect(SWx0 - 40f, SWz0 - 40f, -20f, -10f), BuildQuarterSWInside);
            d.far = far;
        }

        void CanalRun(Transform st, Material kerb, float x0, float x1, float z0, float z1)
        {
            Block("CanalKerb", kerb, st, x0, x1, -1.6f, 0.25f, z1 - 0.3f, z1, 1f);
            Block("CanalKerb", kerb, st, x0, x1, -1.6f, 0.25f, z0, z0 + 0.3f, 1f);
            Barrier(x0, x1, 0f, 1.6f, z1 - 0.3f, z1); Barrier(x0, x1, 0f, 1.6f, z0, z0 + 0.3f);
        }

        // a quay along z = z (x0..x1): a low kerb and a barrier, on the land side (landBelow: the land is south of it)
        void QuayX(Transform st, float x0, float x1, float z, bool landBelow)
        {
            float a = landBelow ? z - 0.3f : z, b = landBelow ? z : z + 0.3f;
            Block("Quay", mStoneDark, st, x0, x1, -1.6f, 0.3f, a, b, 1f);
            Barrier(x0, x1, 0f, 1.6f, a, b);
        }

        void QuayZ(Transform st, float x, float z0, float z1, bool landWest)
        {
            float a = landWest ? x - 0.3f : x, b = landWest ? x : x + 0.3f;
            Block("Quay", mStoneDark, st, a, b, -1.6f, 0.3f, z0, z1, 1f);
            Barrier(a, b, 0f, 1.6f, z0, z1);
        }

        // ---------- the houses, laid out the same way for the outline and the district ----------

        struct HouseSlot { public Vector3 front, a, b; public float yaw, w, d, h; public int seed; public string special; }

        // the walk-in buildings: (band index, x centre, kind)
        [NoAutoStaticsCleanup] static readonly (int band, float x, float w, string kind)[] SWSpecial =
        {
            (3, -97f, 8f, "potter"),     // the potter's, on the south side of the first canal block, facing the street at z -54
            (5, -97f, 8f, "weaver"),     // the weaver's, facing north onto that street
            (7, -57f, 7f, "ozric"),       // Ozric's home, facing the street at z -82, by the plaza
            (1, -97f, 7f, "lanterns"),  // Toma's paper-lantern workshop, facing north onto the street at z -114
        };

        List<HouseSlot> swHouses;

        List<HouseSlot> SWHouses()
        {
            if (swHouses != null) return swHouses;
            swHouses = new List<HouseSlot>();
            var rng = new System.Random(2027);
            for (int bi = 0; bi < SWBands.Length; bi++)
            {
                var b = SWBands[bi];
                if (b.kind != Strip.HousesN && b.kind != Strip.HousesS) continue;
                bool north = b.kind == Strip.HousesN;
                float frontZ = north ? b.z1 : b.z0, yaw = north ? 180f : 0f;
                float depth = 7f;
                // segments between the cross streets
                float x = SWx0;
                var segs = new List<Vector2>();
                foreach (var sx in SWStreetsX0) { if (sx > x + 0.1f) segs.Add(new Vector2(x, sx)); x = sx + 4f; }
                if (SWx1 > x + 0.1f) segs.Add(new Vector2(x, SWx1));
                foreach (var seg in segs)
                {
                    float xa = seg.x + 0.4f;
                    while (xa < seg.y - 3.6f)
                    {
                        // a walk-in building starting here?
                        int spi = System.Array.FindIndex(SWSpecial, q => q.band == bi && q.x - q.w * 0.5f >= seg.x && q.x + q.w * 0.5f <= seg.y && xa >= q.x - q.w * 0.5f - 4.2f && xa <= q.x + q.w * 0.5f);
                        if (spi >= 0)
                        {
                            var sp = SWSpecial[spi];
                            if (!swHouses.Exists(q => q.special == sp.kind)) swHouses.Add(MakeSlot(new Vector3(sp.x, 0f, frontZ), yaw, sp.w, depth, 4.2f, 0, sp.kind));
                            xa = sp.x + sp.w * 0.5f + 0.5f;
                            continue;
                        }
                        float w = 5f + (float)rng.NextDouble() * 3f, h = 3.4f + (float)rng.NextDouble() * 3.2f;
                        float xb = Mathf.Min(xa + w, seg.y - 0.4f);
                        // stop short of a walk-in building further along
                        foreach (var q in SWSpecial) if (q.band == bi && q.x - q.w * 0.5f > xa && q.x - q.w * 0.5f - 0.5f < xb) xb = q.x - q.w * 0.5f - 0.5f;
                        float cx = (xa + xb) * 0.5f, cz = (b.z0 + b.z1) * 0.5f;
                        bool skip = !SWLand(cx, cz) || SWPyramid.Contains(new Vector2(cx, cz)) || SWPlaza.Contains(new Vector2(cx, cz));
                        if (!skip && xb - xa > 3.6f) swHouses.Add(MakeSlot(new Vector3(cx, 0f, frontZ), yaw, xb - xa, depth, h, 3000 + swHouses.Count, null));
                        xa = xb + 0.5f;
                    }
                }
            }
            return swHouses;
        }

        static HouseSlot MakeSlot(Vector3 front, float yaw, float w, float d, float h, int seed, string special)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            return new HouseSlot { front = front, yaw = yaw, w = w, d = d, h = h, seed = seed, special = special,
                a = front + rot * new Vector3(-w * 0.5f, 0f, 0f), b = front + rot * new Vector3(w * 0.5f, 0f, d) };
        }

        void BuildQuarterSWInside(Transform d)
        {
            var st = Holder(d, "PottersQuarterStatic");
            var live = Holder(d, "PottersQuarterLive");
            Color[] walls = { C(236, 214, 180), C(214, 176, 140), C(226, 196, 160), C(200, 150, 120), C(232, 200, 170) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.6f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0;
            int n = 0;
            foreach (var h in SWHouses())
            {
                var wm = mats[n++ % mats.Length];
                if (h.special != null) { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
            }
            BuildSWPlaza(st, live);
            // a few people about, no crowds
            PlaceCitizen(live, "merchant_armadillo", new Vector3(-97f, 0f, -56f), 3f);
            PlaceCitizen(live, "farmer_deer", new Vector3(-58f, 0f, -96f), 3f);
            PlaceCitizen(live, "noblewoman_macaw", new Vector3(-102f, 0f, -84f), 4f);
            Merge(st);
        }

        // =====================================================================
        // the feather-workers' and jewellers' quarter (north-west, x -150..-58, z -8..150), built 20 Dec
        // =====================================================================

        const float NWx0 = -108f, NWx1 = -58f, NWz0 = -8f, NWz1 = 150f - NorthCut;   // step 4: the top row of blocks cut
        static readonly float[] NWStreetsX0 = { -108f, -86f, -62f };   // step 3 of "A tighter city": the west 42 m cut away
        static readonly Rect NWPlaza = Rect.MinMaxRect(-104f, 94f, -86f, 118f);        // the feathered-serpent shrine and its fountain
        static readonly Rect NWPyramid = Rect.MinMaxRect(-86f, 94f, -58f, 118f);       // the pyramid platform (with the streets either side)
        [AutoStaticsCleanup] static Band[] nwBands;

        static Band[] NWBands()
        {
            if (nwBands != null) return nwBands;
            // north to south: a quay street, then (houses facing north, canal, houses facing south, street) five times, then
            // houses facing north and the south quay street along the canoe lane
            var l = new List<Band>();
            float z = NWz1;
            l.Add(new Band(z - 4f, z, Strip.Street)); z -= 4f;
            for (int k = 0; k < 4; k++)   // five before step 4
            {
                l.Add(new Band(z - 10f, z, Strip.HousesN)); z -= 10f;
                l.Add(new Band(z - 4f, z, Strip.Canal)); z -= 4f;
                l.Add(new Band(z - 10f, z, Strip.HousesS)); z -= 10f;
                l.Add(new Band(z - 4f, z, Strip.Street)); z -= 4f;
            }
            l.Add(new Band(z - 10f, z, Strip.HousesN)); z -= 10f;
            l.Add(new Band(NWz0, z, Strip.Street));
            nwBands = l.ToArray();
            return nwBands;
        }

        static bool InNWQuarter(Vector3 p) { return p.x > NWx0 - 1f && p.x < NWx1 + 1f && p.z > NWz0 - 1f && p.z < NWz1 + 1f; }

        // the x-ranges of a band that are its own ground: the plaza and pyramid take a run out of the middle bands
        static List<Vector2> NWRuns(Band b)
        {
            var runs = new List<Vector2>();
            bool cut = b.z0 >= NWPlaza.yMin - 0.01f && b.z1 <= NWPlaza.yMax + 0.01f;
            if (cut) { runs.Add(new Vector2(NWx0, NWPlaza.xMin)); runs.Add(new Vector2(NWPyramid.xMax, NWx1)); }
            else runs.Add(new Vector2(NWx0, NWx1));
            return runs;
        }

        // walk-in buildings: (front z, x centre, width, kind)
        [NoAutoStaticsCleanup] static readonly (float frontZ, float x, float w, string kind)[] NWSpecial =
        {
            (38f, -97f, 8f, "feathers"),   // the feather-worker's, facing the street at z 34..38
            (62f, -90f, 8f, "jeweller"),    // the jeweller's, facing the street at z 62..66
            (6f, -97f, 7f, "jasper"),      // Jasper's home, near the bridges from the causeway, facing the street at z 6..10
        };

        void BuildQuarterNW(Transform root)
        {
            var s = Holder(root, "FeatherQuarterShell");
            var st = Holder(s, "FeatherQuarterGround");
            var bands = NWBands();
            foreach (var b in bands)
            {
                if (b.kind == Strip.Canal) continue;
                foreach (var r in NWRuns(b)) Block("QuarterGround", b.kind == Strip.Street ? mPaving : (mDirt ?? mPaving), st, r.x, r.y, -6f, 0f, b.z0, b.z1, 3f);
            }
            foreach (var b in bands)
            {
                if (b.kind != Strip.Canal) continue;
                foreach (var r in NWRuns(b))
                {
                    float x = r.x;
                    foreach (var sx in NWStreetsX0)
                    {
                        if (sx < r.x - 0.01f || sx + 4f > r.y + 0.01f) continue;
                        if (sx > x + 0.1f) CanalRun(st, mStoneDark, x, sx, b.z0, b.z1);
                        Block("CanalBridge", mWood, st, sx, sx + 4f, -0.35f, 0f, b.z0, b.z1, 1f);
                        Block("BridgeRail", mStone, st, sx, sx + 0.3f, 0f, 0.6f, b.z0, b.z1, 1f);
                        Block("BridgeRail", mStone, st, sx + 3.7f, sx + 4f, 0f, 0.6f, b.z0, b.z1, 1f);
                        Barrier(sx - 0.3f, sx, 0f, 1.6f, b.z0, b.z1); Barrier(sx + 4f, sx + 4.3f, 0f, 1.6f, b.z0, b.z1);
                        x = sx + 4f;
                    }
                    if (r.y > x + 0.1f) CanalRun(st, mStoneDark, x, r.y, b.z0, b.z1);
                }
            }
            // the plaza and the pyramid platform, and the pyramid itself (the old north-west landmark)
            var paint = Lit(CityTex.Plaster(), C(214, 70, 56));
            Block("PlazaFloor", mPaving, st, NWPlaza.xMin, NWPlaza.xMax, -6f, 0f, NWPlaza.yMin, NWPlaza.yMax, 3f);
            Block("PyramidPlatform", mStone, st, NWPyramid.xMin, NWPyramid.xMax, -6f, 0f, NWPyramid.yMin, NWPyramid.yMax, 3f);
            Pyramid(st, new Vector3(-72f, 0f, 106f), 20f, 3);
            Barrier(-82.2f, -61.8f, 0f, 3f, 95.8f, 116.2f);
            // quays: open at the two humped bridges down to the West Causeway (x -108 and -86)
            QuayX(st, -104f, -86f, NWz0, false); QuayX(st, -82f, NWx1, NWz0, false);
            foreach (var r in CutRuns(NWx0, NWx1, RNQuarterBridges)) QuayX(st, r.x, r.y, NWz1, true);   // open at the bridges from the north ring
            foreach (var r in CutRuns(NWz0, NWz1, new[] { new Vector2(34f, 38f), new Vector2(118f, 122f) })) QuayZ(st, NWx0, r.x, r.y, false);   // open at the bridges from the west ring
            QuayZ(st, NWx1, NWz0, NWz1, true);
            for (int k = 0; k < 2; k++) HumpBridge(st, k == 0 ? -108f : -86f, CwZ1, NWz0);
            Merge(st);
            NameRoom("The Feather-workers' Quarter", NWx0, NWx1, NWz0, NWz1, -1.5f, 12f);

            var far = Holder(s, "FeatherQuarterFar");
            var farMat = Lit(CityTex.Plaster(), C(226, 190, 150));
            foreach (var h in NWHouses()) Block("FarHouse", farMat, far, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(far);
            var d = AddDistrict("FeatherQuarter", Rect.MinMaxRect(NWx0 - 40f, NWz0 - 24f, -30f, NWz1 + 40f), BuildQuarterNWInside);
            d.far = far;
        }

        /// <summary>A footbridge along z from z0 up to z1 that humps over a canoe lane: six steps up, a flat top, six down.</summary>
        void HumpBridge(Transform st, float x0, float z0, float z1)
        {
            float len = z1 - z0, run = Mathf.Min(1.8f, len * 0.3f), stepD = run / 6f, top = 1.2f;
            for (int i = 0; i < 6; i++)
            {
                float y = (i + 1) * top / 6f;
                // thin slabs, so a canoe's rider passes underneath without the camera going through stone
                Block("HumpStep", mStone, st, x0, x0 + 4f, y - 0.25f, y, z0 + i * stepD, z0 + (i + 1) * stepD, 1f);
                Block("HumpStep", mStone, st, x0, x0 + 4f, y - 0.25f, y, z1 - (i + 1) * stepD, z1 - i * stepD, 1f);
            }
            Block("HumpTop", mStone, st, x0, x0 + 4f, 0.8f, top, z0 + run, z1 - run, 1f);
            for (int side = 0; side < 2; side++)
            {
                float xa = side == 0 ? x0 : x0 + 3.7f;
                Block("HumpRail", mStone, st, xa, xa + 0.3f, top, top + 0.6f, z0 + run, z1 - run, 1f);
                Barrier(side == 0 ? x0 - 0.3f : x0 + 4f, side == 0 ? x0 : x0 + 4.3f, 0f, top + 1.6f, z0, z1);
            }
        }

        List<HouseSlot> nwHouses;

        List<HouseSlot> NWHouses()
        {
            if (nwHouses != null) return nwHouses;
            nwHouses = new List<HouseSlot>();
            var rng = new System.Random(2031);
            foreach (var b in NWBands())
            {
                if (b.kind != Strip.HousesN && b.kind != Strip.HousesS) continue;
                bool north = b.kind == Strip.HousesN;
                float frontZ = north ? b.z1 : b.z0, yaw = north ? 180f : 0f;
                foreach (var run in NWRuns(b))
                {
                    // the house segments of this run, between the cross streets
                    var segs = new List<Vector2>();
                    float x = run.x;
                    foreach (var sx in NWStreetsX0) { if (sx < run.x - 0.01f || sx >= run.y) continue; if (sx > x + 0.1f) segs.Add(new Vector2(x, sx)); x = sx + 4f; }
                    if (run.y > x + 0.1f) segs.Add(new Vector2(x, run.y));
                    foreach (var seg in segs)
                    {
                        float xa = seg.x + 0.4f;
                        while (xa < seg.y - 3.6f)
                        {
                            int spi = System.Array.FindIndex(NWSpecial, q => Mathf.Abs(q.frontZ - frontZ) < 0.01f && q.x - q.w * 0.5f >= seg.x && q.x + q.w * 0.5f <= seg.y && xa >= q.x - q.w * 0.5f - 4.2f && xa <= q.x + q.w * 0.5f);
                            if (spi >= 0)
                            {
                                var sp = NWSpecial[spi];
                                if (!nwHouses.Exists(q => q.special == sp.kind)) nwHouses.Add(MakeSlot(new Vector3(sp.x, 0f, frontZ), yaw, sp.w, 7f, 4.4f, 0, sp.kind));
                                xa = sp.x + sp.w * 0.5f + 0.5f;
                                continue;
                            }
                            float w = 5.5f + (float)rng.NextDouble() * 3f, h = 4.2f + (float)rng.NextDouble() * 3.4f;   // the richest streets: a little wider and taller
                            float xb = Mathf.Min(xa + w, seg.y - 0.4f);
                            foreach (var q in NWSpecial) if (Mathf.Abs(q.frontZ - frontZ) < 0.01f && q.x - q.w * 0.5f > xa && q.x - q.w * 0.5f - 0.5f < xb) xb = q.x - q.w * 0.5f - 0.5f;
                            float cx = (xa + xb) * 0.5f, cz = (b.z0 + b.z1) * 0.5f;
                            if (xb - xa > 3.6f && !NWPlaza.Contains(new Vector2(cx, cz)) && !NWPyramid.Contains(new Vector2(cx, cz)))
                                nwHouses.Add(MakeSlot(new Vector3(cx, 0f, frontZ), yaw, xb - xa, 7f, h, 4000 + nwHouses.Count, null));
                            xa = xb + 0.5f;
                        }
                    }
                }
            }
            return nwHouses;
        }

        void BuildQuarterNWInside(Transform d)
        {
            var st = Holder(d, "FeatherQuarterStatic");
            var live = Holder(d, "FeatherQuarterLive");
            // brighter, richer plaster than the potters': ochre, rose, jade-white, saffron
            Color[] walls = { C(240, 200, 150), C(230, 170, 150), C(210, 226, 200), C(246, 214, 140), C(236, 226, 206) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.5f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 2 : 1;
            int n = 0;
            foreach (var h in NWHouses())
            {
                var wm = mats[n++ % mats.Length];
                if (h.special != null) { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
            }
            BuildNWPlaza(st, live);
            PlaceCitizen(live, "nobleman_macaw", new Vector3(-97f, 0f, 36f), 4f);
            PlaceCitizen(live, "noblewoman_macaw", new Vector3(-92f, 0f, 64f), 4f);
            PlaceCitizen(live, "merchant_armadillo", new Vector3(-100f, 0f, 120f), 3f);
            Merge(st);
        }

        void BuildNWPlaza(Transform st, Transform live)
        {
            var c = new Vector3(-95f, 0f, 106f);
            var jade = mJade ?? Lit(null, C(60, 150, 110));
            var red = Lit(CityTex.Plaster(), C(200, 50, 40));
            Color[] plume = { new Color(0.1f, 0.6f, 0.45f, 1f), new Color(0.9f, 0.75f, 0.2f, 1f), new Color(0.8f, 0.2f, 0.15f, 1f), new Color(0.2f, 0.45f, 0.8f, 1f) };
            // the shrine on the plaza's west side: a painted platform, the feathered serpent's head rising from it, plumes all round
            var sh = new Vector3(-100.5f, 0f, 106f);
            LBlock("ShrineBase", red, st, sh.x - 2f, sh.x + 2f, 0f, 0.5f, sh.z - 2f, sh.z + 2f, 1f, true);
            LBlock("ShrineBand", jade, st, sh.x - 2.05f, sh.x + 2.05f, 0.3f, 0.45f, sh.z - 2.05f, sh.z + 2.05f, 1f);
            for (int k = 0; k < 5; k++)   // the serpent's body coiling up
            {
                var coil = Piece("SerpentCoil", Meshes.Rock(0.5f - k * 0.05f, 900 + k, 0.08f), jade, st);
                coil.transform.position = sh + new Vector3(Mathf.Cos(k * 1.3f) * 0.5f, 0.8f + k * 0.42f, Mathf.Sin(k * 1.3f) * 0.5f);
            }
            var head = Piece("SerpentHead", Meshes.Rock(0.55f, 910, 0.1f), jade, st);
            head.transform.position = sh + new Vector3(0.4f, 3.0f, 0f); head.transform.localScale = new Vector3(1.4f, 0.9f, 1f);
            for (int k = 0; k < 12; k++)   // the ruff of feathers round its head
            {
                float a = k * Mathf.PI * 2f / 12f;
                var f = Piece("Plume", Meshes.Quad(0.22f, 0.9f, 0.45f), Lit(null, plume[k % 4]), st);
                f.transform.position = sh + new Vector3(0.1f, 3.0f, 0f);
                f.transform.rotation = Quaternion.Euler(0f, 90f, a * Mathf.Rad2Deg);
            }
            Brazier(live, sh + new Vector3(2.6f, 0f, 2.2f), 1.0f);
            LookAt("Look at the shrine", sh + new Vector3(2.8f, 0f, -2.0f), "The feathered serpent, Quetzalcoatl, coils up out of a painted shrine, a ruff of green, gold and red plumes round his head. Children leave him their brightest feathers.");
            LookAt("Look at the pyramid", new Vector3(-84f, 0f, 106f), "The quarter's own pyramid, three tiers of dark stone with a red shrine on top. On feast days the feather-workers dress it in plumes.");
            // the fountain in the middle: a round basin, still water, a jade spout
            Round("FountainBasin", mStone, st, c, 2.2f, 0.6f, 28, 1f);
            var water = Piece("FountainWater", Meshes.Disc(2.0f, 28, 1f), mPool, st);
            water.transform.position = c + new Vector3(0f, 0.5f, 0f);
            Round("FountainSpout", jade, st, c, 0.3f, 1.6f, 12, 1f);
            LookAt("Look at the fountain", c + new Vector3(0f, 0f, -2.9f), "A round fountain with a jade spout. Copper beads glint on the bottom, and one very lost hummingbird feather floats on top.");
            // planters of bright flowers, benches, the map board, banners of feathers
            for (int k = 0; k < 4; k++)
            {
                var p = new Vector3(k % 2 == 0 ? NWPlaza.xMin + 1.6f : NWPlaza.xMax - 1.6f, 0f, k < 2 ? NWPlaza.yMin + 1.6f : NWPlaza.yMax - 1.6f);
                LBlock("Planter", red, st, p.x - 0.8f, p.x + 0.8f, 0f, 0.55f, p.z - 0.8f, p.z + 0.8f, 1f, true);
                for (int f = 0; f < 4; f++)
                {
                    var fl = Piece("Flower", Meshes.Rock(0.2f, 920 + k * 4 + f, 0.3f), Lit(null, plume[(k + f) % 4]), st);
                    fl.transform.position = p + new Vector3((f % 2 - 0.5f) * 0.7f, 0.68f, (f / 2 - 0.5f) * 0.7f);
                }
            }
            for (int k = 0; k < 2; k++)
            {
                float z = k == 0 ? NWPlaza.yMin + 1.2f : NWPlaza.yMax - 1.2f;
                LBlock("Bench", mWood, st, -93f, -89f, 0f, 0.45f, z - 0.25f, z + 0.25f, 1f, true);
                AddSeat(new Vector3(-91f, 0.45f, z), k == 0 ? 0f : 180f);
            }
            NameRoom("Plaza of the Feathered Serpent", NWPlaza.xMin, NWPlaza.xMax, NWPlaza.yMin, NWPlaza.yMax, -1.5f, 6f);
            MapBoard(live, new Vector3(-102.5f, 0f, 100f), 90f);
        }

        // =====================================================================
        // a quarter's grid, generic (used from the stonemasons' quarter on): the bands are strips along z, the cuts
        // are rectangles (plaza, pyramid) taken out of the bands they cover, the cross streets bridge the canals
        // =====================================================================

        struct QSpecial { public float frontZ, x, w; public string kind; public QSpecial(float frontZ, float x, float w, string kind) { this.frontZ = frontZ; this.x = x; this.w = w; this.kind = kind; } }

        class GridQuarter
        {
            public float x0, x1, z0, z1;
            public Band[] bands;
            public float[] streetsX;                 // the west edge of each 4 m cross street
            public Rect[] cuts;                      // taken out of every band they wholly cover
            public QSpecial[] special;
            public int seed; public float hMin = 3.4f, hVar = 3.2f, wMin = 5f;
            public List<HouseSlot> houses;
        }

        /// <summary>Bands from the north edge down: a quay street, then (houses facing north, canal, houses facing south,
        /// street) the given number of times.</summary>
        static Band[] GridBands(float zTop, int loops)
        {
            var l = new List<Band>();
            float z = zTop;
            l.Add(new Band(z - 4f, z, Strip.Street)); z -= 4f;
            for (int k = 0; k < loops; k++)
            {
                l.Add(new Band(z - 10f, z, Strip.HousesN)); z -= 10f;
                l.Add(new Band(z - 4f, z, Strip.Canal)); z -= 4f;
                l.Add(new Band(z - 10f, z, Strip.HousesS)); z -= 10f;
                l.Add(new Band(z - 4f, z, Strip.Street)); z -= 4f;
            }
            return l.ToArray();
        }

        static List<Vector2> GridRuns(GridQuarter q, Band b)
        {
            var runs = new List<Vector2> { new Vector2(q.x0, q.x1) };
            foreach (var c in q.cuts)
            {
                if (!(b.z0 >= c.yMin - 0.01f && b.z1 <= c.yMax + 0.01f)) continue;
                var next = new List<Vector2>();
                foreach (var r in runs)
                {
                    if (c.xMax <= r.x || c.xMin >= r.y) { next.Add(r); continue; }
                    if (c.xMin > r.x) next.Add(new Vector2(r.x, c.xMin));
                    if (c.xMax < r.y) next.Add(new Vector2(c.xMax, r.y));
                }
                runs = next;
            }
            return runs;
        }

        void GridGround(Transform st, GridQuarter q)
        {
            foreach (var b in q.bands)
            {
                var runs = GridRuns(q, b);
                if (b.kind != Strip.Canal) { foreach (var r in runs) Block("QuarterGround", b.kind == Strip.Street ? mPaving : (mDirt ?? mPaving), st, r.x, r.y, -6f, 0f, b.z0, b.z1, 3f); continue; }
                foreach (var r in runs)
                {
                    float x = r.x;
                    foreach (var sx in q.streetsX)
                    {
                        if (sx < r.x - 0.01f || sx + 4f > r.y + 0.01f) continue;
                        if (sx > x + 0.1f) CanalRun(st, mStoneDark, x, sx, b.z0, b.z1);
                        Block("CanalBridge", mWood, st, sx, sx + 4f, -0.35f, 0f, b.z0, b.z1, 1f);
                        Block("BridgeRail", mStone, st, sx, sx + 0.3f, 0f, 0.6f, b.z0, b.z1, 1f);
                        Block("BridgeRail", mStone, st, sx + 3.7f, sx + 4f, 0f, 0.6f, b.z0, b.z1, 1f);
                        Barrier(sx - 0.3f, sx, 0f, 1.6f, b.z0, b.z1); Barrier(sx + 4f, sx + 4.3f, 0f, 1.6f, b.z0, b.z1);
                        x = sx + 4f;
                    }
                    if (r.y > x + 0.1f) CanalRun(st, mStoneDark, x, r.y, b.z0, b.z1);
                }
            }
        }

        List<HouseSlot> GridHouses(GridQuarter q)
        {
            if (q.houses != null) return q.houses;
            var list = q.houses = new List<HouseSlot>();
            var rng = new System.Random(q.seed);
            foreach (var b in q.bands)
            {
                if (b.kind != Strip.HousesN && b.kind != Strip.HousesS) continue;
                bool north = b.kind == Strip.HousesN;
                float frontZ = north ? b.z1 : b.z0, yaw = north ? 180f : 0f;
                foreach (var run in GridRuns(q, b))
                {
                    var segs = new List<Vector2>();
                    float x = run.x;
                    foreach (var sx in q.streetsX) { if (sx < run.x - 0.01f || sx >= run.y) continue; if (sx > x + 0.1f) segs.Add(new Vector2(x, sx)); x = sx + 4f; }
                    if (run.y > x + 0.1f) segs.Add(new Vector2(x, run.y));
                    foreach (var seg in segs)
                    {
                        float xa = seg.x + 0.4f;
                        while (xa < seg.y - 3.6f)
                        {
                            int spi = System.Array.FindIndex(q.special, p => Mathf.Abs(p.frontZ - frontZ) < 0.01f && p.x - p.w * 0.5f >= seg.x && p.x + p.w * 0.5f <= seg.y && xa >= p.x - p.w * 0.5f - 4.2f && xa <= p.x + p.w * 0.5f);
                            if (spi >= 0)
                            {
                                var sp = q.special[spi];
                                if (!list.Exists(e => e.special == sp.kind)) list.Add(MakeSlot(new Vector3(sp.x, 0f, frontZ), yaw, sp.w, 7f, 4.4f, 0, sp.kind));
                                xa = sp.x + sp.w * 0.5f + 0.5f;
                                continue;
                            }
                            float w = q.wMin + (float)rng.NextDouble() * 3f, h = q.hMin + (float)rng.NextDouble() * q.hVar;
                            float xb = Mathf.Min(xa + w, seg.y - 0.4f);
                            foreach (var p in q.special) if (Mathf.Abs(p.frontZ - frontZ) < 0.01f && p.x - p.w * 0.5f > xa && p.x - p.w * 0.5f - 0.5f < xb) xb = p.x - p.w * 0.5f - 0.5f;
                            if (xb - xa > 3.6f) list.Add(MakeSlot(new Vector3((xa + xb) * 0.5f, 0f, frontZ), yaw, xb - xa, 7f, h, q.seed * 10 + list.Count, null));
                            xa = xb + 0.5f;
                        }
                    }
                }
            }
            return list;
        }

        Transform GridFar(Transform s, GridQuarter q, string name, Color tint)
        {
            var far = Holder(s, name);
            var farMat = Lit(CityTex.Plaster(), tint);
            foreach (var h in GridHouses(q)) Block("FarHouse", farMat, far, Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), 0f, h.h, Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z), 3f, false);
            Merge(far);
            return far;
        }

        // =====================================================================
        // the stonemasons' and builders' quarter (south-east, x 50..150, z -142..-26), built 20 Dec
        // =====================================================================

        static readonly Rect SEPlaza = Rect.MinMaxRect(78f, -110f, 98f, -86f);       // the shrine with its half-carved statue
        static readonly Rect SEPyramid = Rect.MinMaxRect(50f, -110f, 78f, -86f);     // (step 5: moved to the plaza's west side; the east strip was cut)    // the old south-east landmark, rebuilt on its platform
        [AutoStaticsCleanup] static GridQuarter seQ;
        static GridQuarter SEQ()
        {
            if (seQ != null) return seQ;
            seQ = new GridQuarter
            {
                x0 = 50f, x1 = 150f - EastCut, z1 = -26f, z0 = -142f + SouthCut,
                bands = GridBands(-26f, 3),
                streetsX = new[] { 50f, 74f, 98f },
                cuts = new[] { Rect.MinMaxRect(50f, -110f, 98f, -86f) },
                special = new[]
                {
                    new QSpecial(-30f, 64f, 8f, "garrick"),     // Garrick's workshop, by the bridge from Pip's stable, facing the north quay street
                    new QSpecial(-54f, 88f, 10f, "carving"),    // the carving yard (open), facing the street at z -58..-54
                    new QSpecial(-58f, 88f, 9f, "limekiln"),    // the builder's lime kiln (open), facing the same street from the south, across from the yard (step 5)
                },
                seed = 2035, hMin = 3.2f, hVar = 2.6f,
            };
            return seQ;
        }

        static bool InSEQuarter(Vector3 p) { var q = SEQ(); return p.x > q.x0 - 1f && p.x < q.x1 + 1f && p.z > q.z0 - 1f && p.z < q.z1 + 1f; }
        static bool InGarrickForge(Vector3 p) { return p.x > 60.5f && p.x < 67.5f && p.z > -37f && p.z < -30f && p.y < 3f; }
        static bool InCarvingYard(Vector3 p) { return p.x > 83f && p.x < 93f && p.z > -54f && p.z < -47f; }

        void BuildQuarterSE(Transform root)
        {
            var q = SEQ();
            var s = Holder(root, "MasonsQuarterShell");
            var st = Holder(s, "MasonsQuarterGround");
            GridGround(st, q);
            Block("PlazaFloor", mPaving, st, SEPlaza.xMin, SEPlaza.xMax, -6f, 0f, SEPlaza.yMin, SEPlaza.yMax, 3f);
            Block("PyramidPlatform", mStone, st, SEPyramid.xMin, SEPyramid.xMax, -6f, 0f, SEPyramid.yMin, SEPyramid.yMax, 3f);
            Pyramid(st, new Vector3(64f, 0f, -98f), 22f, 3);
            Barrier(52.8f, 75.2f, 0f, 3f, -109.2f, -86.8f);
            // quays: open on the west at the bridge from Pip's stable (z -36..-32) and the two from the temple plaza
            QuayX(st, q.x0, q.x1, q.z1, true);
            foreach (var r in CutRuns(q.x0, q.x1, RSQuarterBridges)) QuayX(st, r.x, r.y, q.z0, false);   // open at the bridges from the south ring
            foreach (var r in CutRuns(q.z0, q.z1, REQuarterBridges)) QuayZ(st, q.x1, r.x, r.y, true);   // open at the bridges from the east ring
            QuayZ(st, q.x0, q.z0, -114f, false); QuayZ(st, q.x0, -110f, -58f, false); QuayZ(st, q.x0, -54f, -36f, false); QuayZ(st, q.x0, -32f, q.z1, false);
            for (int k = 0; k < 2; k++)
            {
                float z0 = k == 0 ? -58f : -114f;
                Block("PlazaBridge", mStone, st, 36f, q.x0, -6f, 0f, z0, z0 + 4f, 2f);
                Block("PlazaBridgeRail", mStone, st, 36f, q.x0, 0f, 0.6f, z0, z0 + 0.3f, 1f);
                Block("PlazaBridgeRail", mStone, st, 36f, q.x0, 0f, 0.6f, z0 + 3.7f, z0 + 4f, 1f);
                Barrier(36f, q.x0, 0f, 1.6f, z0 - 0.3f, z0); Barrier(36f, q.x0, 0f, 1.6f, z0 + 4f, z0 + 4.3f);
            }
            Block("StableBridge", mWood, st, 44f, q.x0, -0.35f, 0f, -36f, -32f, 1f);
            Block("StableBridgeRail", mWood, st, 44f, q.x0, 0f, 0.7f, -36f, -35.8f, 1f);
            Block("StableBridgeRail", mWood, st, 44f, q.x0, 0f, 0.7f, -32.2f, -32f, 1f);
            Barrier(44f, q.x0, 0f, 1.6f, -36.3f, -36f); Barrier(44f, q.x0, 0f, 1.6f, -32f, -31.7f);
            Merge(st);
            NameRoom("The Stonemasons' Quarter", q.x0, q.x1, q.z0, q.z1, -1.5f, 12f);
            var far = GridFar(s, q, "MasonsQuarterFar", C(206, 186, 160));
            var d = AddDistrict("MasonsQuarter", Rect.MinMaxRect(q.x0 - 28f, q.z0 - 40f, q.x1 + 40f, q.z1 + 16f), BuildQuarterSEInside);
            d.far = far;
        }

        void BuildQuarterSEInside(Transform d)
        {
            var q = SEQ();
            var st = Holder(d, "MasonsQuarterStatic");
            var live = Holder(d, "MasonsQuarterLive");
            // plainer stone-and-lime houses: grey, sand, chalk
            Color[] walls = { C(214, 206, 192), C(200, 186, 164), C(228, 222, 210), C(190, 176, 156), C(220, 200, 176) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            foreach (var h in GridHouses(q))
            {
                var wm = mats[n++ % mats.Length];
                if (h.special == "carving") { CarvingYard(st, live, h); continue; }
                if (h.special == "limekiln") { LimeKiln(st, live, h); continue; }
                if (h.special != null) { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
            }
            BuildSEPlaza(st, live);
            PlaceCitizen(live, "merchant_armadillo", new Vector3(100f, 0f, -56f), 3f);
            PlaceCitizen(live, "farmer_deer", new Vector3(62f, 0f, -84f), 3f);
            Merge(st);
        }

        /// <summary>The carving yard: an open yard behind a low wall, blocks waiting, a half-carved stone head, a scaffold.</summary>
        void CarvingYard(Transform st, Transform live, HouseSlot h)
        {
            var y = new GameObject("CarvingYard").transform; y.SetParent(st, false); y.position = h.front; y.rotation = Quaternion.Euler(0f, h.yaw, 0f);
            float hw = h.w * 0.5f;
            LBlock("YardWall", mStone, y, -hw, -1.2f, 0f, 1.1f, 0f, 0.4f, 1f, true);
            LBlock("YardWall", mStone, y, 1.2f, hw, 0f, 1.1f, 0f, 0.4f, 1f, true);
            LBlock("YardWall", mStone, y, -hw, -hw + 0.4f, 0f, 1.1f, 0f, h.d, 1f, true);
            LBlock("YardWall", mStone, y, hw - 0.4f, hw, 0f, 1.1f, 0f, h.d, 1f, true);
            LBlock("YardWall", mStone, y, -hw, hw, 0f, 2.2f, h.d - 0.4f, h.d, 1f, true);
            LBlock("YardFloor", mDirt ?? mSand, y, -hw + 0.4f, hw - 0.4f, 0f, 0.02f, 0.4f, h.d - 0.4f, 2f);
            // the head: a big rough block with a face beginning to come out of one side
            LBlock("HeadBlock", mStone, y, -1.4f, 0.2f, 0f, 1.8f, 3.4f, 5.0f, 1f, true);
            var face = Piece("CarvedFace", Meshes.Rock(0.75f, 960, 0.06f), mStone, y);
            face.transform.localPosition = new Vector3(-0.6f, 1.1f, 3.3f); face.transform.localScale = new Vector3(1f, 1.1f, 0.5f);
            for (int k = 0; k < 4; k++) LBlock("StoneBlock", k % 2 == 0 ? mStone : mStoneDark, y, 1.4f + (k % 2) * 1.2f, 2.4f + (k % 2) * 1.2f, (k / 2) * 0.8f, 0.8f + (k / 2) * 0.8f, 4.6f, 5.8f, 1f, true);
            // a scaffold of poles along the back wall
            for (int k = 0; k < 4; k++) LBlock("ScaffoldPole", mWood, y, -hw + 1f + k * 2.4f, -hw + 1.12f + k * 2.4f, 0f, 3.4f, h.d - 1.2f, h.d - 1.08f, 1f);
            LBlock("ScaffoldPlank", mWood, y, -hw + 0.9f, hw - 0.9f, 2.2f, 2.3f, h.d - 1.4f, h.d - 0.9f, 1f);
            LBlock("ChiselBench", mWood, y, 2.0f, 3.6f, 0f, 0.8f, 1.2f, 1.8f, 1f, true);
            LookAt("Look at the stone head", y.TransformPoint(new Vector3(-0.6f, 0f, 2.0f)), "A great block of stone with a face just starting to come out of one side: a brow, a nose, one eye. It already looks annoyed.");
            LookAt("Look at the blocks", y.TransformPoint(new Vector3(1.9f, 0f, 3.6f)), "Squared blocks stacked and waiting, each with a chalk mark for the wall it's meant for. One just says: NOT YET.");
            LookAt("Look at the scaffold", y.TransformPoint(new Vector3(-hw + 2.0f, 0f, h.d - 2.2f)), "Poles lashed together along the back wall, with planks across. A mason's lunch hangs from the top in a cloth, out of reach of dogs.");
            NameRoom("The Carving Yard", Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z));
        }

        /// <summary>The builder's lime kiln: an open yard with a round stone kiln, sacks of lime, a heap of limestone.</summary>
        void LimeKiln(Transform st, Transform live, HouseSlot h)
        {
            var y = new GameObject("LimeKiln").transform; y.SetParent(st, false); y.position = h.front; y.rotation = Quaternion.Euler(0f, h.yaw, 0f);
            float hw = h.w * 0.5f;
            LBlock("YardWall", mStone, y, -hw, -hw + 0.4f, 0f, 1.1f, 0f, h.d, 1f, true);
            LBlock("YardWall", mStone, y, hw - 0.4f, hw, 0f, 1.1f, 0f, h.d, 1f, true);
            LBlock("YardWall", mStone, y, -hw, hw, 0f, 1.1f, h.d - 0.4f, h.d, 1f, true);
            LBlock("YardFloor", mSand, y, -hw + 0.4f, hw - 0.4f, 0f, 0.02f, 0f, h.d - 0.4f, 2f);
            Round("Kiln", mStoneDark, y, y.TransformPoint(new Vector3(1.4f, 0f, 4.4f)), 1.5f, 2.6f, 20, 1f);
            var mouth = Piece("KilnFire", Meshes.Quad(0.8f, 0.6f, 0f), Unlit(null, new Color(1f, 0.55f, 0.2f, 1f), 2003), y);
            mouth.transform.localPosition = new Vector3(1.4f, 0.45f, 2.88f); mouth.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            for (int k = 0; k < 5; k++)
            {
                var sack = Piece("LimeSack", Meshes.Rock(0.32f, 970 + k, 0.1f), Lit(CityTex.Cloth(), C(236, 232, 222)), y);
                sack.transform.localPosition = new Vector3(-hw + 1.0f + (k % 3) * 0.7f, 0.28f + (k / 3) * 0.45f, h.d - 1.0f); sack.transform.localScale = new Vector3(1f, 0.8f, 1.3f);
            }
            for (int k = 0; k < 6; k++)
            {
                var rock = Piece("Limestone", Meshes.Rock(0.35f, 980 + k, 0.2f), Lit(CityTex.Plaster(), C(226, 220, 200)), y);
                rock.transform.localPosition = new Vector3(-1.6f + (k % 3) * 0.6f, 0.25f + (k / 3) * 0.35f, 2.0f);
            }
            Torch(live, y.TransformPoint(new Vector3(hw - 0.6f, 2.0f, 0.6f)), 7f, 0.25f, 0f);
            LookAt("Look at the kiln", y.TransformPoint(new Vector3(1.4f, 0f, 2.2f)), "A round stone kiln, roaring. Limestone goes in, and lime comes out to make the mortar that holds the whole city together.");
            LookAt("Look at the lime sacks", y.TransformPoint(new Vector3(-hw + 1.7f, 0f, h.d - 2.2f)), "Sacks of white lime, stacked neatly. Everything within ten paces is faintly white, including the builder's eyebrows.");
            NameRoom("The Lime Kiln", Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z));
        }

        void BuildSEPlaza(Transform st, Transform live)
        {
            var c = new Vector3(88f, 0f, -98f);
            // the shrine: a stepped platform with a half-carved statue, the scaffold still up round it
            var sh = new Vector3(81.5f, 0f, -98f);
            LBlock("ShrineStep", mStone, st, sh.x - 2f, sh.x + 2f, 0f, 0.35f, sh.z - 2f, sh.z + 2f, 1f, true);
            LBlock("ShrineStep", mStone, st, sh.x - 1.5f, sh.x + 1.5f, 0.35f, 0.7f, sh.z - 1.5f, sh.z + 1.5f, 1f, true);
            LBlock("StatueBlock", mStone, st, sh.x - 0.7f, sh.x + 0.7f, 0.7f, 3.4f, sh.z - 0.6f, sh.z + 0.6f, 1f, true);
            var top = Piece("StatueHead", Meshes.Rock(0.7f, 990, 0.08f), mStone, st);
            top.transform.position = sh + new Vector3(0.3f, 3.8f, 0f);
            for (int k = 0; k < 4; k++)
            {
                float x = sh.x + (k % 2 == 0 ? -1.6f : 1.6f), z = sh.z + (k < 2 ? -1.6f : 1.6f);
                Block("ScaffoldPole", mWood, st, x - 0.06f, x + 0.06f, 0.35f, 4.6f, z - 0.06f, z + 0.06f, 1f, false);
            }
            Block("ScaffoldPlank", mWood, st, sh.x - 1.7f, sh.x + 1.7f, 2.4f, 2.5f, sh.z - 1.7f, sh.z - 1.3f, 1f, false);
            Block("ScaffoldPlank", mWood, st, sh.x - 1.7f, sh.x + 1.7f, 2.4f, 2.5f, sh.z + 1.3f, sh.z + 1.7f, 1f, false);
            Brazier(live, sh + new Vector3(2.8f, 0f, 2.4f), 1.0f);
            LookAt("Look at the statue", sh + new Vector3(2.9f, 0f, -2.0f), "A statue of Tlaltecuhtli, the earth, from whom every stone is cut. Only the top half is finished. The masons say they're taking their time. The masons have been saying that for nine years.");
            LookAt("Look at the trough", c + new Vector3(0f, 0f, 1.4f), "A long stone trough of clean water. Every mason in the quarter washes the dust off here at noon, all at once, and complains about the cold.");
            LookAt("Look at the pyramid", new Vector3(99.5f, 0f, -98f), "The quarter's own pyramid, every block cut and set by these streets' great-grandparents. Their marks are still scratched into the bottom row.");
            // a stone water trough for the masons, stacked blocks at the corners, benches made of offcuts, the map board
            LBlock("Trough", mStone, st, c.x - 1.6f, c.x + 1.6f, 0f, 0.7f, c.z - 0.6f, c.z + 0.6f, 1f, true);
            var water = Piece("TroughWater", Meshes.FlatQuad(3.0f, 1.0f), mPool, st);
            water.transform.position = c + new Vector3(0f, 0.62f, 0f);
            for (int k = 0; k < 4; k++)
            {
                var p = new Vector3(k % 2 == 0 ? SEPlaza.xMin + 1.6f : SEPlaza.xMax - 1.6f, 0f, k < 2 ? SEPlaza.yMin + 1.6f : SEPlaza.yMax - 1.6f);
                LBlock("StackedBlocks", mStone, st, p.x - 0.9f, p.x + 0.9f, 0f, 0.8f, p.z - 0.6f, p.z + 0.6f, 1f, true);
                LBlock("StackedBlocks", mStoneDark, st, p.x - 0.5f, p.x + 0.5f, 0.8f, 1.5f, p.z - 0.5f, p.z + 0.5f, 1f, true);
            }
            for (int k = 0; k < 2; k++)
            {
                float z = k == 0 ? SEPlaza.yMin + 1.2f : SEPlaza.yMax - 1.2f;
                LBlock("Bench", mStone, st, 86f, 90f, 0f, 0.45f, z - 0.3f, z + 0.3f, 1f, true);
                AddSeat(new Vector3(88f, 0.45f, z), k == 0 ? 0f : 180f);
            }
            NameRoom("The Masons' Plaza", SEPlaza.xMin, SEPlaza.xMax, SEPlaza.yMin, SEPlaza.yMax, -1.5f, 6f);
            MapBoard(live, new Vector3(96f, 0f, -92f), 270f);
        }

        // =====================================================================
        // the fishers' and boatbuilders' quarter (north-east, x 60..150, z 6..150), built 20 Dec
        // =====================================================================

        static readonly Rect NEPlaza = Rect.MinMaxRect(88f, 94f, 108f, 118f);        // (step 4: one block south, beside the pyramid)       // the dock plaza, open to the lake on the north
        static readonly Rect NEPyramid = Rect.MinMaxRect(64f, 66f, 88f, 90f);         // (step 5: one block south, to free the north quay for the boatshed and net-mender)       // the old north-east landmark on its platform
        const float NEDockX0 = 94f, NEDockX1 = 102f, NEDockZ1 = 164f - NorthCut;                // the dock out into the lake, the shrine at its end
        [AutoStaticsCleanup] static GridQuarter neQ;
        static GridQuarter NEQ()
        {
            if (neQ != null) return neQ;
            neQ = new GridQuarter
            {
                x0 = 60f, x1 = 150f - EastCut, z1 = 150f - NorthCut, z0 = 6f,
                bands = GridBands(150f - NorthCut, 4),
                streetsX = new[] { 60f, 84f },
                cuts = new[] { NEPlaza, NEPyramid },
                special = new[]
                {
                    new QSpecial(118f, 69f, 10f, "boatshed"),   // the boatbuilder's shed, open to the north quay (steps 4 and 5: moved with the quay)
                    new QSpecial(118f, 79f, 8f, "nets"),        // the net-mender's, on the north quay
                    new QSpecial(94f, 74f, 7f, "marrek"),       // Kanek's home, facing the street at z 90..94
                },
                seed = 2039, hMin = 3.0f, hVar = 2.4f,
            };
            return neQ;
        }

        static bool InMarrekHome(Vector3 p) { return p.x > 70.5f && p.x < 77.5f && p.z > 94f && p.z < 101f && p.y < 3f; }
        static bool InNetMenders(Vector3 p) { return p.x > 75f && p.x < 83f && p.z > 111f && p.z < 118f && p.y < 3f; }
        static bool OnFishersDock(Vector3 p) { return p.x > NEDockX0 - 2f && p.x < NEDockX1 + 2f && p.z > 150f - NorthCut && p.z < NEDockZ1 + 1f; }

        void BuildQuarterNE(Transform root)
        {
            var q = NEQ();
            var s = Holder(root, "FishersQuarterShell");
            var st = Holder(s, "FishersQuarterGround");
            GridGround(st, q);
            Block("PlazaFloor", mPaving, st, NEPlaza.xMin, NEPlaza.xMax, -6f, 0f, NEPlaza.yMin, NEPlaza.yMax, 3f);
            Block("PyramidPlatform", mStone, st, NEPyramid.xMin, NEPyramid.xMax, -6f, 0f, NEPyramid.yMin, NEPyramid.yMax, 3f);
            Pyramid(st, new Vector3(76f, 0f, 78f), 20f, 3);
            Barrier(65.8f, 86.2f, 0f, 3f, 67.8f, 88.2f);
            // quays: the north one open where the dock runs out, the west one open at the humped bridge from the market
            QuayX(st, q.x0, NEDockX0, q.z1, true);
            foreach (var r in CutRuns(NEDockX1, q.x1, RNQuarterBridges)) QuayX(st, r.x, r.y, q.z1, true);   // open at the bridge from the north ring
            QuayX(st, q.x0, q.x1, q.z0, false);
            foreach (var r in CutRuns(q.z0, q.z1, REQuarterBridges)) QuayZ(st, q.x1, r.x, r.y, true);   // open at the bridges from the east ring
            QuayZ(st, q.x0, 10f, q.z1, false);   // (the south street band z 6..10 is where the bridge lands)
            HumpBridgeX(st, MX1, q.x0, 6f);
            // the dock: planks out into the lake on posts, a wider platform at the end for the shrine
            Block("Dock", mWood, st, NEDockX0, NEDockX1, -0.4f, 0f, q.z1, NEDockZ1 - 6f, 1f);
            Block("DockEnd", mWood, st, NEDockX0 - 2f, NEDockX1 + 2f, -0.4f, 0f, NEDockZ1 - 6f, NEDockZ1, 1f);
            for (float z = q.z1 + 2f; z < NEDockZ1; z += 3f)
                for (int side = 0; side < 2; side++)
                {
                    float x = z < NEDockZ1 - 6f ? (side == 0 ? NEDockX0 + 0.2f : NEDockX1 - 0.2f) : (side == 0 ? NEDockX0 - 1.8f : NEDockX1 + 1.8f);
                    Round("DockPost", mWood, st, new Vector3(x, -2.4f, z), 0.14f, 3.0f, 8, 1f, false);
                }
            // Kanek's honest canoe, moored off the dock's end once you've seen his boat plans (owner, 26 Dec, "The first trip")
            if (SceneSeen("marrek", "marrek_home")) Canoe(st, new Vector3(NEDockX1 + 2.9f, -1.45f, NEDockZ1 - 3.4f), 0f, false);
            // the north ring's lane crosses the dock at z 154..158
            Barrier(NEDockX0 - 0.3f, NEDockX0, 0f, 1.6f, q.z1, WallZN - 28f); Barrier(NEDockX1, NEDockX1 + 0.3f, 0f, 1.6f, q.z1, WallZN - 28f);
            Barrier(NEDockX0 - 0.3f, NEDockX0, 0f, 1.6f, WallZN - 24f, NEDockZ1 - 6f); Barrier(NEDockX1, NEDockX1 + 0.3f, 0f, 1.6f, WallZN - 24f, NEDockZ1 - 6f);
            Barrier(NEDockX0 - 2.3f, NEDockX0 - 2f, 0f, 1.6f, NEDockZ1 - 6f, NEDockZ1); Barrier(NEDockX1 + 2f, NEDockX1 + 2.3f, 0f, 1.6f, NEDockZ1 - 6f, NEDockZ1);
            Barrier(NEDockX0 - 2f, NEDockX1 + 2f, 0f, 1.6f, NEDockZ1, NEDockZ1 + 0.3f);
            Barrier(NEDockX0 - 2f, NEDockX0, 0f, 1.6f, NEDockZ1 - 6.3f, NEDockZ1 - 6f); Barrier(NEDockX1, NEDockX1 + 2f, 0f, 1.6f, NEDockZ1 - 6.3f, NEDockZ1 - 6f);
            Merge(st);
            NameRoom("The Fishers' Quarter", q.x0, q.x1, q.z0, q.z1, -1.5f, 12f);
            NameRoom("The Fishers' Dock", NEDockX0 - 2f, NEDockX1 + 2f, q.z1, NEDockZ1, -1.5f, 6f);
            var far = GridFar(s, q, "FishersQuarterFar", C(214, 196, 168));
            var d = AddDistrict("FishersQuarter", Rect.MinMaxRect(q.x0 - 30f, q.z0 - 20f, q.x1 + 40f, NEDockZ1 + 30f), BuildQuarterNEInside);
            d.far = far;
        }

        /// <summary>A footbridge along x from x0 to x1 (4 m wide from z0) that humps over a canoe route.</summary>
        void HumpBridgeX(Transform st, float x0, float x1, float z0)
        {
            float len = x1 - x0, run = Mathf.Min(1.8f, len * 0.3f), stepD = run / 6f, top = 1.2f;
            Block("BridgeFoot", mStone, st, x0, x0 + 0.1f, -0.4f, 0.05f, z0, z0 + 4f, 1f);
            for (int i = 0; i < 6; i++)
            {
                float y = (i + 1) * top / 6f;
                Block("HumpStep", mStone, st, x0 + i * stepD, x0 + (i + 1) * stepD, y - 0.25f, y, z0, z0 + 4f, 1f);
                Block("HumpStep", mStone, st, x1 - (i + 1) * stepD, x1 - i * stepD, y - 0.25f, y, z0, z0 + 4f, 1f);
            }
            Block("HumpTop", mStone, st, x0 + run, x1 - run, 0.8f, top, z0, z0 + 4f, 1f);
            Block("HumpRail", mStone, st, x0 + run, x1 - run, top, top + 0.6f, z0, z0 + 0.3f, 1f);
            Block("HumpRail", mStone, st, x0 + run, x1 - run, top, top + 0.6f, z0 + 3.7f, z0 + 4f, 1f);
            Barrier(x0, x1, 0f, top + 1.6f, z0 - 0.3f, z0); Barrier(x0, x1, 0f, top + 1.6f, z0 + 4f, z0 + 4.3f);
        }

        void BuildQuarterNEInside(Transform d)
        {
            var q = NEQ();
            var st = Holder(d, "FishersQuarterStatic");
            var live = Holder(d, "FishersQuarterLive");
            // weathered waterside houses: pale blue-grey, driftwood, faded ochre
            Color[] walls = { C(196, 206, 210), C(214, 200, 176), C(206, 214, 204), C(226, 206, 170), C(190, 186, 176) };
            var plaster = CityTex.Load("plaster_wall");
            var mats = new Material[walls.Length];
            for (int i = 0; i < walls.Length; i++) mats[i] = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, Color.Lerp(walls[i], Color.white, 0.55f)) : Lit(CityTex.Plaster(), walls[i]);
            int detail = Quality >= 1 ? 1 : 0, n = 0;
            foreach (var h in GridHouses(q))
            {
                var wm = mats[n++ % mats.Length];
                if (h.special == "boatshed") { BoatShed(st, live, h); continue; }
                if (h.special != null) { HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.special); continue; }
                House(st, live, h.front, h.yaw, h.w, h.d, h.h, wm, h.seed, detail, true);
            }
            BuildNEPlaza(st, live);
            PlaceCitizen(live, "fisherman_otter", new Vector3(98f, 0f, 128f), 2f);
            PlaceCitizen(live, "fisherman_cormorant", new Vector3(92f, 0f, 112f), 3f);
            PlaceCitizen(live, "merchant_armadillo", new Vector3(98f, 0f, 64f), 3f);
            Merge(st);
        }

        /// <summary>The boatbuilder's shed: a roof on posts over a log being hollowed into a canoe, adzes, shavings.</summary>
        void BoatShed(Transform st, Transform live, HouseSlot h)
        {
            var y = new GameObject("BoatShed").transform; y.SetParent(st, false); y.position = h.front; y.rotation = Quaternion.Euler(0f, h.yaw, 0f);
            float hw = h.w * 0.5f;
            LBlock("ShedBack", mWood, y, -hw, hw, 0f, 3.2f, h.d - 0.3f, h.d, 1.5f, true);
            LBlock("ShedSide", mWood, y, -hw, -hw + 0.3f, 0f, 3.2f, 1.5f, h.d, 1.5f, true);
            LBlock("ShedSide", mWood, y, hw - 0.3f, hw, 0f, 3.2f, 1.5f, h.d, 1.5f, true);
            for (int k = 0; k < 2; k++) LBlock("ShedPost", mWood, y, (k == 0 ? -hw : hw - 0.25f), (k == 0 ? -hw + 0.25f : hw), 0f, 3.2f, 0f, 0.25f, 1f, true);
            LBlock("ShedRoof", mStraw ?? mWood, y, -hw - 0.3f, hw + 0.3f, 3.2f, 3.45f, -0.4f, h.d + 0.3f, 1.5f);
            LBlock("ShedFloor", mWood, y, -hw + 0.3f, hw - 0.3f, 0f, 0.03f, 0f, h.d - 0.3f, 2f);
            // the log on trestles, half of it hollowed into a canoe
            for (int k = 0; k < 2; k++) LBlock("Trestle", mWood, y, -2.6f + k * 4.6f, -2.3f + k * 4.6f, 0f, 0.6f, 2.6f, 4.4f, 1f, true);
            var log = Piece("Log", Meshes.Cylinder(0.55f, 6.4f, 14, 1f), Lit(CityTex.Wood(), C(140, 96, 60)), y);
            log.transform.localPosition = new Vector3(-3.2f, 1.15f, 3.5f); log.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            LBlock("Hollow", Lit(CityTex.Wood(), C(190, 150, 100)), y, -0.4f, 3.0f, 1.55f, 1.72f, 3.15f, 3.85f, 1f);
            for (int k = 0; k < 8; k++)
            {
                var sh = Piece("Shaving", Meshes.Rock(0.08f, 1100 + k, 0.4f), Lit(CityTex.Wood(), C(214, 180, 130)), y);
                sh.transform.localPosition = new Vector3(-2f + k * 0.55f, 0.05f, 2.4f + (k % 3) * 0.6f);
            }
            for (int k = 0; k < 3; k++) LBlock("Adze", mWood, y, hw - 0.5f, hw - 0.42f, 1.0f + k * 0.4f, 1.3f + k * 0.4f, h.d - 0.6f, h.d - 0.35f, 1f);
            LookAt("Look at the log", y.TransformPoint(new Vector3(0f, 0f, 1.6f)), "A whole cypress trunk being hollowed into a canoe, one careful scoop at a time. The finished end is smooth as a bowl.");
            LookAt("Look at the adzes", y.TransformPoint(new Vector3(hw - 1.4f, 0f, h.d - 1.4f)), "Curls of pale shavings everywhere, and a row of adzes on the wall, each handle worn to the builder's grip.");
            NameRoom("The Boatbuilder's Shed", Mathf.Min(h.a.x, h.b.x), Mathf.Max(h.a.x, h.b.x), Mathf.Min(h.a.z, h.b.z), Mathf.Max(h.a.z, h.b.z));
        }

        void BuildNEPlaza(Transform st, Transform live)
        {
            var c = new Vector3(98f, 0f, 106f);
            var jade = mJade ?? Lit(null, C(60, 150, 110));
            // the lake shrine at the end of the dock: a jade figure on a stepped base, offerings of fish and flowers
            var sh = new Vector3(98f, 0f, NEDockZ1 - 2.6f);
            LBlock("ShrineStep", mStone, st, sh.x - 1.6f, sh.x + 1.6f, 0f, 0.3f, sh.z - 1.6f, sh.z + 1.6f, 1f, true);
            LBlock("ShrineStep", mStone, st, sh.x - 1.1f, sh.x + 1.1f, 0.3f, 0.6f, sh.z - 1.1f, sh.z + 1.1f, 1f, true);
            var fig = Piece("LakeFigure", Meshes.Rock(0.55f, 1110, 0.08f), jade, st);
            fig.transform.position = sh + new Vector3(0f, 1.3f, 0f); fig.transform.localScale = new Vector3(0.8f, 1.5f, 0.8f);
            var head = Piece("LakeFigureHead", Meshes.Rock(0.32f, 1111, 0.06f), jade, st);
            head.transform.position = sh + new Vector3(0f, 2.3f, 0f);
            for (int k = 0; k < 5; k++)
            {
                var fish = Piece("OfferingFish", Meshes.Rock(0.12f, 1120 + k, 0.1f), Lit(null, C(150, 170, 180)), st);
                fish.transform.position = sh + new Vector3(-0.8f + k * 0.4f, 0.65f, -1.0f); fish.transform.localScale = new Vector3(0.6f, 0.4f, 1.6f);
                var fl = Piece("OfferingFlower", Meshes.Rock(0.1f, 1130 + k, 0.3f), Lit(null, C(240, 150, 40)), st);
                fl.transform.position = sh + new Vector3(-0.8f + k * 0.4f, 0.65f, 1.0f);
            }
            Brazier(live, sh + new Vector3(-2.4f, 0f, -1.2f), 1.0f);
            LookAt("Look at the lake shrine", new Vector3(98f, 0f, 131.2f), "Chalchiuhtlicue, she of the jade skirt, keeper of lakes and rivers. Every fisher leaves her the first fish of the morning, and the gulls take it by the second.");
            LookAt("Look at the dock", new Vector3(98f, 0f, 125f), "Planks worn silver by feet and weather. Fishers' marks are carved into nearly every post: a fish, a hook, a heron, some worn so soft you can only feel them.");
            LookAt("Look at the pyramid", new Vector3(87f, 0f, 78f), "The quarter's own pyramid, its steps green with lake damp. On the first day of the fishing season the whole quarter climbs it at dawn to watch the boats go out.");
            // the plaza: nets drying on frames, a fish-cleaning table, a water jar, benches, the map board
            for (int k = 0; k < 3; k++)
            {
                float x = NEPlaza.xMin + 3f + k * 6f;
                Block("NetFramePost", mWood, st, x - 0.08f, x + 0.08f, 0f, 2.4f, 112f, 112.16f, 1f, false);
                Block("NetFramePost", mWood, st, x + 3.4f, x + 3.56f, 0f, 2.4f, 112f, 112.16f, 1f, false);
                var net = Piece("DryingNet", Meshes.Quad(3.4f, 2.0f, 1.2f), Lit(CityTex.Cloth(), C(120, 110, 90)), st);
                net.transform.position = new Vector3(x + 1.74f, 0.2f, 112.08f);
            }
            LBlock("CleaningTable", mWood, st, c.x - 1.6f, c.x + 1.6f, 0f, 0.85f, c.z - 0.6f, c.z + 0.6f, 1f, true);
            LookAt("Look at the drying nets", new Vector3(101f, 0f, 110.4f), "Nets stretched on frames to dry in the wind off the lake, smelling of weed and sunlight.");
            LookAt("Look at the cleaning table", c + new Vector3(0f, 0f, -1.4f), "A long table scarred by a thousand knives. The gulls on the roof opposite watch it like a lesson.");
            for (int k = 0; k < 3; k++)
            {
                var fish = Piece("Fish", Meshes.Rock(0.12f, 1140 + k, 0.1f), Lit(null, C(150, 170, 180)), st);
                fish.transform.position = c + new Vector3(-0.8f + k * 0.7f, 0.9f, 0f); fish.transform.localScale = new Vector3(0.6f, 0.4f, 1.6f);
            }
            Round("WaterJar", Lit(CityTex.Plaster(), C(176, 110, 76)), st, c + new Vector3(3f, 0f, 1f), 0.4f, 0.8f, 12, 1f);
            for (int k = 0; k < 2; k++)
            {
                float z = k == 0 ? NEPlaza.yMin + 1.2f : 100f;
                LBlock("Bench", mWood, st, 94f, 98f, 0f, 0.45f, z - 0.25f, z + 0.25f, 1f, true);
                AddSeat(new Vector3(96f, 0.45f, z), k == 0 ? 0f : 180f);
            }
            NameRoom("The Dock Plaza", NEPlaza.xMin, NEPlaza.xMax, NEPlaza.yMin, NEPlaza.yMax, -1.5f, 6f);
            MapBoard(live, new Vector3(104f, 0f, 116f), 0f);
        }

        // ---------- the walk-in buildings' own things (called from HeroHome; local space, front at z 0, back at d) ----------

        static class QuarterProps
        {
            public static void Potter(LodgeCityScreen s, Transform hs, float hw, float d, float t)
            {
                var clay = Lit(CityTex.Plaster(), C(176, 108, 70));
                var wet = Lit(CityTex.Plaster(), C(140, 84, 56));
                // the turning plate in the middle (a low clay plate turned by hand, not a potter's wheel: no wheels in the Canopy,
                // owner 26 Dec), a stool beside it, a coiled pot half built on it
                s.Round("TurningPlateBase", clay, hs, hs.TransformPoint(new Vector3(0.6f, 0f, d * 0.45f)), 0.24f, 0.06f, 12, 1f);
                s.Round("TurningPlate", clay, hs, hs.TransformPoint(new Vector3(0.6f, 0.06f, d * 0.45f)), 0.36f, 0.04f, 16, 1f, false);
                s.Round("WetPot", wet, hs, hs.TransformPoint(new Vector3(0.6f, 0.1f, d * 0.45f)), 0.14f, 0.22f, 12, 1f, false);
                s.Round("PotterStool", s.mWood, hs, hs.TransformPoint(new Vector3(0.6f, 0f, d * 0.45f - 0.8f)), 0.2f, 0.4f, 10, 1f);
                // the kiln: a clay dome in the back right corner, glowing at the mouth
                var kiln = s.Piece("Kiln", Meshes.Rock(0.9f, 800, 0.05f), Lit(CityTex.Plaster(), C(150, 90, 60)), hs);
                kiln.transform.localPosition = new Vector3(hw - t - 1.0f, 0.5f, d - t - 1.0f); kiln.transform.localScale = new Vector3(1f, 0.9f, 1f);
                var mouth = s.Piece("KilnMouth", Meshes.Quad(0.4f, 0.3f, 0f), Unlit(null, new Color(1f, 0.55f, 0.2f, 1f), 2003), hs);
                mouth.transform.localPosition = new Vector3(hw - t - 1.0f, 0.3f, d - t - 1.86f); mouth.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                // shelves of drying pots along the left wall
                for (int r = 0; r < 2; r++)
                {
                    s.LBlock("PotShelf", s.mWood, hs, -hw + t, -hw + t + 0.4f, 0.7f + r * 0.7f, 0.76f + r * 0.7f, 0.8f, d - t - 0.4f, 1f);
                    for (int k = 0; k < 6; k++)
                        s.Round("DryingPot", clay, hs, hs.TransformPoint(new Vector3(-hw + t + 0.2f, 0.76f + r * 0.7f, 1.1f + k * (d - 2f) / 6f)), 0.1f + (k % 3) * 0.02f, 0.2f + (k % 2) * 0.08f, 10, 1f, false);
                }
                var lump = s.Piece("ClayLump", Meshes.Rock(0.25f, 801, 0.2f), wet, hs);
                lump.transform.localPosition = new Vector3(-0.8f, 0.15f, d - t - 0.6f);
                s.LookAt("Look at the turning block", hs.TransformPoint(new Vector3(0.6f, 0f, d * 0.45f - 1.3f)), "A heavy round block that you turn with your feet, with a pot half built on it in coils. Whoever left it means to be right back.");
                s.LookAt("Look at the kiln", hs.TransformPoint(new Vector3(hw - t - 1.0f, 0f, d - t - 2.4f)), "A clay kiln shaped like a beehive, warm from across the room. The pots inside glow orange at the mouth.");
                s.LookAt("Look at the drying pots", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, d * 0.5f)), "Shelves of pots drying pale in the warm air, every one a little different. One has a thumbprint pressed into the rim on purpose.");
            }

            public static void Weaver(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t)
            {
                // the backstrap loom: a beam tied to the back wall, the warp running down to the weaver's place
                s.LBlock("LoomBeam", s.mWood, hs, -1.0f, 1.0f, 1.3f, 1.4f, d - t - 0.15f, d - t - 0.05f, 1f);
                var cloth = s.Piece("LoomCloth", Meshes.Quad(1.8f, 1.3f, 0f), s.BannerCloth(), hs);
                cloth.transform.localPosition = new Vector3(0f, 0.7f, d - t - 0.9f); cloth.transform.localRotation = Quaternion.Euler(-55f, 0f, 0f);
                s.LBlock("LoomBar", s.mWood, hs, -1.0f, 1.0f, 0.2f, 0.28f, d - t - 1.7f, d - t - 1.62f, 1f);
                s.LookAt("Look at the loom", hs.TransformPoint(new Vector3(0f, 0f, d - t - 2.4f)), "A backstrap loom tied to the wall, a half-woven cloth of red and gold stretched across it. The pattern is a row of little hummingbirds.");
                s.LookAt("Look at the dye vats", hs.TransformPoint(new Vector3(hw - t - 1.5f, 0f, 2.1f)), "Three vats: red from cochineal, blue from indigo, yellow from marigolds. The weaver's paws are all three colours.");
                s.LookAt("Look at the hanging cloth", hs.TransformPoint(new Vector3(-hw + t + 1.5f, 0f, 2.0f)), "Lengths of dyed cloth hung from the beams, swaying in the draught from the door.");
                // dye vats along the right wall: red, indigo, yellow
                Color[] dyes = { new Color(0.7f, 0.1f, 0.12f), new Color(0.15f, 0.2f, 0.55f), new Color(0.9f, 0.7f, 0.15f) };
                for (int k = 0; k < 3; k++)
                {
                    var at = hs.TransformPoint(new Vector3(hw - t - 0.5f, 0f, 1.0f + k * 1.1f));
                    s.Round("DyeVat", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, at, 0.4f, 0.6f, 14, 1f);
                    s.Round("Dye", Lit(null, dyes[k]), hs, at + new Vector3(0f, 0.56f, 0f), 0.34f, 0.03f, 14, 1f, false);
                }
                // lengths of dyed cloth hung from the beams
                for (int k = 0; k < 3; k++)
                {
                    var hang = s.Piece("HangingCloth", Meshes.Quad(0.6f, 1.4f, -0.7f), Lit(CityTex.Cloth(), dyes[k]), hs);
                    hang.transform.localPosition = new Vector3(-hw + t + 0.7f + k * 0.8f, h - 0.4f, 1.2f);
                }
            }

            public static void Feathers(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t)
            {
                Color[] plume = { new Color(0.1f, 0.6f, 0.45f, 1f), new Color(0.9f, 0.75f, 0.2f, 1f), new Color(0.8f, 0.2f, 0.15f, 1f), new Color(0.2f, 0.45f, 0.8f, 1f) };
                // baskets of plumes sorted by colour along the left wall
                for (int k = 0; k < 4; k++)
                {
                    var at = hs.TransformPoint(new Vector3(-hw + t + 0.45f, 0f, 1.0f + k * 1.2f));
                    s.Round("PlumeBasket", Lit(CityTex.Wood(), C(190, 150, 90)), hs, at, 0.35f, 0.4f, 12, 1f, false);
                    for (int f = 0; f < 5; f++)
                    {
                        var fe = s.Piece("Plume", Meshes.Quad(0.12f, 0.6f, 0.3f), Lit(null, plume[k]), hs);
                        fe.transform.position = at + new Vector3(0f, 0.35f, 0f); fe.transform.rotation = hs.rotation * Quaternion.Euler(0f, f * 36f, (f - 2) * 9f);
                    }
                }
                // the half-made headdress on a stand in the middle
                var stand = hs.TransformPoint(new Vector3(0.5f, 0f, d * 0.5f));
                s.Round("HeaddressStand", s.mWood, hs, stand, 0.08f, 1.3f, 8, 1f);
                s.Round("HeaddressBand", s.mGold, hs, stand + new Vector3(0f, 1.3f, 0f), 0.22f, 0.1f, 14, 1f, false);
                for (int k = 0; k < 9; k++)
                {
                    var fe = s.Piece("HeaddressPlume", Meshes.Quad(0.14f, 0.8f, 0.4f), Lit(null, plume[k % 3 == 0 ? 0 : k % 3 == 1 ? 1 : 2]), hs);
                    fe.transform.position = stand + new Vector3(0f, 1.38f, 0f); fe.transform.rotation = hs.rotation * Quaternion.Euler(0f, 0f, (k - 4) * 14f);
                }
                s.LBlock("Worktable", s.mWood, hs, hw - t - 1.4f, hw - t - 0.2f, 0f, 0.8f, d - t - 2.2f, d - t - 0.6f, 1f, true);
                s.LookAt("Look at the plume baskets", hs.TransformPoint(new Vector3(-hw + t + 1.4f, 0f, 2.6f)), "Baskets of feathers sorted by colour: quetzal green, macaw red, parrot gold, a little heap of precious blue. Nobody is allowed to sneeze in here.");
                s.LookAt("Look at the headdress", hs.TransformPoint(new Vector3(0.5f, 0f, d * 0.5f - 1.2f)), "A headdress half made, green plumes on a gold band, taller than you are. One side is finished. The other is still a charcoal sketch on the stand.");
            }

            public static void Jeweller(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t)
            {
                var jade = s.mJade ?? Lit(null, C(60, 150, 110));
                // a little clay furnace with a glowing mouth, a bench with jade pieces and gold, a locked chest
                var furnace = s.Piece("Furnace", Meshes.Rock(0.6f, 930, 0.05f), Lit(CityTex.Plaster(), C(140, 86, 60)), hs);
                furnace.transform.localPosition = new Vector3(hw - t - 0.8f, 0.45f, d - t - 0.8f);
                var glow = s.Piece("FurnaceMouth", Meshes.Quad(0.3f, 0.22f, 0f), Unlit(null, new Color(1f, 0.6f, 0.2f, 1f), 2003), hs);
                glow.transform.localPosition = new Vector3(hw - t - 0.8f, 0.3f, d - t - 1.42f); glow.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                s.LBlock("JewelBench", s.mWood, hs, -hw + t + 0.2f, -hw + t + 1.0f, 0f, 0.8f, 1.0f, d - t - 0.6f, 1f, true);
                for (int k = 0; k < 7; k++)
                {
                    var piece = s.Piece(k % 2 == 0 ? "Jade" : "Gold", Meshes.Rock(0.05f + (k % 3) * 0.02f, 940 + k, 0.2f), k % 2 == 0 ? jade : s.mGold, hs);
                    piece.transform.localPosition = new Vector3(-hw + t + 0.6f, 0.84f, 1.3f + k * 0.5f);
                }
                s.LBlock("Chest", Lit(CityTex.Wood(), C(110, 70, 40)), hs, -0.5f, 0.5f, 0f, 0.55f, d - t - 0.7f, d - t - 0.1f, 1f, true);
                s.LBlock("ChestBand", s.mGold, hs, -0.52f, 0.52f, 0.3f, 0.36f, d - t - 0.72f, d - t - 0.08f, 1f);
                s.LookAt("Look at the furnace", hs.TransformPoint(new Vector3(hw - t - 1.0f, 0f, d - t - 2.1f)), "A little clay furnace, hot enough to melt gold. The jeweller keeps a pot of beans warming beside it, which is either clever or a fire hazard.");
                s.LookAt("Look at the jade and gold", hs.TransformPoint(new Vector3(-hw + t + 1.8f, 0f, d * 0.5f)), "Pieces of jade and scraps of gold laid out on the bench, each with a tiny note of who it's for. One note just says: THE CHIEF. DON'T DROP IT.");
                s.LookAt("Look at the chest", hs.TransformPoint(new Vector3(0f, 0f, d - t - 1.6f)), "A heavy chest banded in gold, with three seals. The jeweller says it's empty. The jeweller is lying.");
            }

            public static void Jasper(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a writer's home: quills in a jar, ink, stacks of paper, a row of letters on a string, a hat and cloak by the door
                s.Round("QuillJar", Lit(CityTex.Plaster(), C(170, 120, 80)), hs, hs.TransformPoint(new Vector3(tx - 0.3f, 0.8f, d - t - 1.0f)), 0.07f, 0.14f, 8, 1f, false);
                for (int k = 0; k < 4; k++)
                {
                    var q = s.Piece("Quill", Meshes.Quad(0.05f, 0.4f, 0.2f), Lit(null, k % 2 == 0 ? C(240, 236, 226) : C(60, 120, 100)), hs);
                    q.transform.position = hs.TransformPoint(new Vector3(tx - 0.3f, 0.9f, d - t - 1.0f)); q.transform.rotation = hs.rotation * Quaternion.Euler(0f, k * 45f, (k - 1.5f) * 10f);
                }
                s.LBlock("PaperStack", Lit(CityTex.Plaster(), C(244, 232, 205)), hs, tx + 0.05f, tx + 0.45f, 0.8f, 0.95f, d - t - 1.4f, d - t - 0.9f, 1f);
                s.LBlock("String", Lit(null, C(150, 130, 100)), hs, -hw + t + 0.3f, hw - t - 0.3f, h - 1.0f, h - 0.98f, 1.2f, 1.22f, 1f);
                for (int k = 0; k < 6; k++)
                {
                    var lt = s.Piece("PinnedLetter", Meshes.Quad(0.22f, 0.3f, -0.15f), Lit(CityTex.Plaster(), C(240, 230, 205)), hs);
                    lt.transform.localPosition = new Vector3(-hw + t + 0.6f + k * (2f * hw - 2f * t - 1.2f) / 5f, h - 1.0f, 1.21f);
                }
                var hat = s.Piece("WideHat", Meshes.Cylinder(0.32f, 0.06f, 16, 1f), Lit(CityTex.Cloth(), C(60, 50, 44)), hs);
                hat.transform.localPosition = new Vector3(hw - t - 0.3f, 1.75f, 0.6f);
                s.LookAt("Look at the brushes", hs.TransformPoint(new Vector3(tx - 0.3f, 0f, d - t - 2.2f)), "A jar of brushes, every one trimmed a little differently. A smudge of black paint on the table where he rests his paw.");
                s.LookAt("Look at the letters", hs.TransformPoint(new Vector3(0f, 0f, 2.2f)), "Letters pinned along a string across the room. Every one is addressed, and not one has been sent.");
                s.LookAt("Look at the hat", hs.TransformPoint(new Vector3(hw - t - 1.2f, 0f, 1.0f)), "A wide-brimmed courier's hat on its peg by the door, rain-stained and patched. It's seen every street in the city.");
            }

            public static void Garrick(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t)
            {
                // the forge: a stone hearth glowing in the back corner, blowpipes, an anvil on a stump, tools on the wall (no bellows
                // and no chimney hood: the Canopy's smiths blow the coals through reed pipes, owner 26 Dec)
                s.LBlock("Hearth", s.mStoneDark, hs, hw - t - 1.6f, hw - t - 0.1f, 0f, 0.9f, d - t - 1.4f, d - t - 0.1f, 1f, true);
                var coals = s.Piece("Coals", Meshes.FlatQuad(1.2f, 1.0f), Unlit(null, new Color(1f, 0.45f, 0.15f, 1f), 2003), hs);
                coals.transform.localPosition = new Vector3(hw - t - 0.85f, 0.92f, d - t - 0.75f);
                for (int k = 0; k < 3; k++)   // three long reed blowpipes leaning on the hearth, clay-tipped
                    s.LBlock("Blowpipe", Lit(null, C(176, 150, 96)), hs, hw - t - 1.75f + k * 0.12f, hw - t - 1.7f + k * 0.12f, 0f, 1.5f, d - t - 1.5f, d - t - 1.45f, 1f, false);
                var stump = hs.TransformPoint(new Vector3(0.2f, 0f, d * 0.5f));
                s.Round("AnvilStump", s.mWood, hs, stump, 0.32f, 0.5f, 12, 1f);
                s.LBlock("Anvil", Lit(null, C(70, 72, 78)), hs, -0.15f, 0.6f, 0.5f, 0.78f, d * 0.5f - 0.15f, d * 0.5f + 0.15f, 1f, true);
                s.LBlock("ToolRack", s.mWood, hs, -hw + t, -hw + t + 0.1f, 1.2f, 1.3f, 1.0f, d - t - 1.0f, 1f);
                for (int k = 0; k < 5; k++) s.LBlock("Tool", Lit(null, C(90, 92, 98)), hs, -hw + t + 0.1f, -hw + t + 0.14f, 0.6f, 1.25f, 1.3f + k * 0.5f, 1.36f + k * 0.5f, 1f);
                s.LookAt("Look at the hearth", hs.TransformPoint(new Vector3(hw - t - 0.9f, 0f, d - t - 2.4f)), "A stone hearth banked with coals that never quite go out. Garrick says a forge left cold forgets what it's for.");
                s.LookAt("Look at the anvil", hs.TransformPoint(new Vector3(0.2f, 0f, d * 0.5f - 1.2f)), "A dark anvil on an oak stump, its face worn smooth as a pond. There's a dent on one corner from the day he learned to stop showing off.");
                s.LookAt("Look at the tools", hs.TransformPoint(new Vector3(-hw + t + 1.1f, 0f, 2.6f)), "Tongs, hammers and punches hung in order of size. Not one weapon among them.");
            }

            public static void Nets(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t)
            {
                // nets heaped and hung everywhere, floats on strings, a bench with a half-mended net across it
                for (int k = 0; k < 3; k++)
                {
                    var net = s.Piece("HungNet", Meshes.Quad(1.4f, 2.2f, -1.1f), Lit(CityTex.Cloth(), C(120, 110, 90)), hs);
                    net.transform.localPosition = new Vector3(-hw + t + 0.8f + k * 1.5f, h - 0.4f, d - t - 0.15f);
                }
                var heap = s.Piece("NetHeap", Meshes.Rock(0.7f, 1150, 0.3f), Lit(CityTex.Cloth(), C(130, 118, 96)), hs);
                heap.transform.localPosition = new Vector3(hw - t - 1.0f, 0.25f, 1.6f); heap.transform.localScale = new Vector3(1.3f, 0.5f, 1.1f);
                s.LBlock("MendingBench", s.mWood, hs, -1.2f, 1.2f, 0f, 0.6f, d * 0.5f - 0.3f, d * 0.5f + 0.3f, 1f, true);
                var half = s.Piece("HalfMended", Meshes.FlatQuad(2.2f, 1.0f), Lit(CityTex.Cloth(), C(140, 126, 100)), hs);
                half.transform.localPosition = new Vector3(0f, 0.62f, d * 0.5f);
                for (int k = 0; k < 6; k++)
                {
                    var fl = s.Piece("Float", Meshes.Rock(0.08f, 1160 + k, 0.05f), Lit(CityTex.Wood(), C(200, 160, 100)), hs);
                    fl.transform.localPosition = new Vector3(-hw + t + 0.5f, 1.2f + k * 0.2f, 1.0f);
                }
                s.LookAt("Look at the nets", hs.TransformPoint(new Vector3(0f, 0f, d - t - 1.4f)), "Nets hung from every beam and heaped in the corners. The half-mended one on the bench has a hole shaped exactly like a very large, very annoyed fish.");
                s.LookAt("Look at the floats", hs.TransformPoint(new Vector3(-hw + t + 1.3f, 0f, 1.0f)), "Wooden floats on a string, each carved with a family's mark, so a lost net finds its way home.");
            }

            public static void Kanek(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a sea chest, little carved boats on the shelf, a map of the lake, his father's star-reading cord on the table
                s.LBlock("SeaChest", Lit(CityTex.Wood(), C(110, 76, 50)), hs, hw - t - 1.4f, hw - t - 0.3f, 0f, 0.55f, 0.8f, 1.5f, 1f, true);
                s.LBlock("ChestBand", Lit(null, C(150, 120, 70)), hs, hw - t - 1.42f, hw - t - 0.28f, 0.3f, 0.36f, 0.78f, 1.52f, 1f);
                for (int k = 0; k < 4; k++)
                {
                    var boat = s.Piece("ModelBoat", Meshes.Box(0.08f, 0.06f, 0.3f, 1f), Lit(CityTex.Wood(), C(160, 110, 70)), hs);
                    boat.transform.localPosition = new Vector3(-hw + t + 0.18f, 1.34f, 1.0f + k * 0.4f);
                }
                var map = s.Piece("LakeMap", Meshes.Quad(0.9f, 0.6f, 0f), Lit(CityTex.Plaster(), C(226, 214, 186)), hs);
                map.transform.localPosition = new Vector3(0f, 1.7f, d - t - 0.02f); map.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                s.Round("StarCord", Lit(null, C(150, 112, 72)), hs, hs.TransformPoint(new Vector3(tx, 0.8f, d - t - 1.1f)), 0.09f, 0.04f, 14, 1f, false);
                s.LookAt("Look at the sea chest", hs.TransformPoint(new Vector3(hw - t - 0.85f, 0f, 2.3f)), "A battered sea chest with a copper band. It has two bottoms. Possibly three. Kanek won't say.");
                s.LookAt("Look at the model boats", hs.TransformPoint(new Vector3(-hw + t + 1.1f, 0f, 1.6f)), "Tiny carved boats along the shelf, every one a boat he once sailed on. One is painted black and has no name.");
                s.LookAt("Look at the knotted cord", hs.TransformPoint(new Vector3(tx, 0f, d - t - 2.2f)), "His father's star-reading cord, a knot for every star a sailor steers by. It came back from the wreck. He didn't.");
            }

            public static void Mateo(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a long training floor: a scarred practice post, a rack of practice blades and one real sword apart, a mirror,
                // a small orange tree with three oranges, a pot of strong coffee
                s.LBlock("PracticePost", s.mWood, hs, -0.2f, 0.2f, 0f, 1.9f, d * 0.55f - 0.2f, d * 0.55f + 0.2f, 1f);
                for (int k = 0; k < 6; k++) s.LBlock("Cut", Lit(null, C(200, 170, 120)), hs, -0.22f, 0.22f, 1.05f + k * 0.03f, 1.06f + k * 0.03f, d * 0.55f - 0.22f, d * 0.55f + 0.22f, 1f, false);
                s.LBlock("BladeRack", s.mWood, hs, -hw + t + 0.1f, -hw + t + 0.35f, 0f, 1.6f, 1.2f, 4.2f, 1f);
                for (int k = 0; k < 5; k++) s.LBlock("PracticeBlade", Lit(null, C(170, 170, 175)), hs, -hw + t + 0.38f, -hw + t + 0.42f, 0.3f, 1.5f, 1.5f + k * 0.5f, 1.54f + k * 0.5f, 1f, false);
                s.LBlock("Sword", Lit(null, C(60, 40, 30)), hs, -hw + t + 0.05f, -hw + t + 0.1f, 1.0f, 2.0f, 5.0f, 5.1f, 1f, false);
                s.LBlock("Mirror", Lit(null, C(190, 205, 215)), hs, hw - t - 0.08f, hw - t - 0.02f, 0.3f, 2.2f, 2.0f, 4.0f, 1f, false);
                var pot = hs.TransformPoint(new Vector3(hw - t - 0.6f, 0f, d - t - 0.6f));
                s.Round("OrangePot", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, pot, 0.3f, 0.45f, 12, 1f);
                var tree = s.Piece("OrangeTree", Meshes.Rock(0.55f, 2900, 0.3f), Lit(null, C(60, 120, 60)), hs); tree.transform.position = pot + new Vector3(0f, 1.3f, 0f);
                for (int k = 0; k < 3; k++) { var o = s.Piece("Orange", Meshes.Rock(0.07f, 2905 + k, 0.1f), Lit(null, C(240, 140, 30)), hs); o.transform.position = pot + new Vector3(Mathf.Cos(k * 2.1f) * 0.45f, 1.2f + k * 0.1f, Mathf.Sin(k * 2.1f) * 0.45f); }
                s.Round("CoffeePot", Lit(null, C(60, 50, 45)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.6f, 0f, d - t - 0.5f)), 0.1f, 0.24f, 10, 1f, false);
                // approved 20 Dec ("Mateo and Noct: personal areas")
                s.LookAt("Look at the practice post", hs.TransformPoint(new Vector3(0.9f, 0f, d * 0.55f)), "A wooden post scarred with a thousand small, neat cuts, all at the same height.");
                s.LookAt("Look at the blades", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 2.7f)), "Practice blades on a rack, oiled and in order. One real sword hangs apart from the others, sheathed.");
                s.LookAt("Look at the orange tree", hs.TransformPoint(new Vector3(hw - t - 1.4f, 0f, d - t - 1.4f)), "A small orange tree in a pot, with exactly three oranges. He has named none of them. Probably.");
            }

            public static void Hildergrant(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a green-topped card table, two good chairs, lamps with coloured shades, a dice cup, a coat stand, spiced rum
                var tc = new Vector3(0f, 0f, d * 0.5f + 0.4f);
                s.LBlock("CardTable", s.mWood, hs, tc.x - 0.9f, tc.x + 0.9f, 0f, 0.74f, tc.z - 0.6f, tc.z + 0.6f, 1f);
                s.LBlock("GreenCloth", Lit(CityTex.Cloth(), C(40, 110, 60)), hs, tc.x - 0.85f, tc.x + 0.85f, 0.74f, 0.76f, tc.z - 0.55f, tc.z + 0.55f, 1f, false);
                for (int k = 0; k < 2; k++) s.LBlock("Chair", Lit(CityTex.Wood(), C(110, 60, 40)), hs, tc.x - 0.3f, tc.x + 0.3f, 0f, 0.95f, k == 0 ? tc.z - 1.3f : tc.z + 0.8f, k == 0 ? tc.z - 0.8f : tc.z + 1.3f, 1f);
                for (int k = 0; k < 5; k++) s.LBlock("Card", Lit(null, k == 2 ? C(200, 60, 40) : C(245, 240, 230)), hs, tc.x - 0.4f + k * 0.18f, tc.x - 0.28f + k * 0.18f, 0.76f, 0.77f, tc.z - 0.1f, tc.z + 0.08f, 1f, false);
                s.Round("DiceCup", Lit(CityTex.Wood(), C(90, 60, 40)), hs, hs.TransformPoint(new Vector3(tc.x + 0.6f, 0.76f, tc.z + 0.3f)), 0.07f, 0.14f, 10, 1f, false);
                Color[] shades = { C(220, 120, 60), C(120, 160, 220) };
                for (int k = 0; k < 2; k++)
                {
                    var lp = hs.TransformPoint(new Vector3(k == 0 ? -hw + t + 0.5f : hw - t - 0.5f, 0f, d - t - 0.6f));
                    s.Round("LampStand", s.mWood, hs, lp, 0.05f, 1.5f, 8, 1f, false);
                    var shade = s.Piece("LampShade", Meshes.Rock(0.22f, 2820 + k, 0.05f), Unlit(null, shades[k], 2990), hs); shade.transform.position = lp + new Vector3(0f, 1.6f, 0f);
                }
                s.LBlock("CoatStand", s.mWood, hs, hw - t - 0.55f, hw - t - 0.45f, 0f, 1.8f, 0.6f, 0.7f, 1f, false);
                s.LBlock("FineCoat", Lit(CityTex.Cloth(), C(30, 50, 110)), hs, hw - t - 0.7f, hw - t - 0.3f, 0.7f, 1.6f, 0.45f, 0.85f, 1f, false);
                s.Round("RumBottle", Lit(null, C(120, 70, 30)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.5f, 0f, 1.0f)), 0.08f, 0.32f, 8, 1f, false);
                // approved 20 Dec ("Hildergrant and Vesper: personal areas")
                s.LookAt("Look at the card table", hs.TransformPoint(new Vector3(tc.x - 1.4f, 0f, tc.z)), "Green cloth, worn pale at one seat. His. The house always sits with its back to the wall.");
                s.LookAt("Look at the fine coat", hs.TransformPoint(new Vector3(hw - t - 1.2f, 0f, 1.2f)), "A coat of deep blue with silver buttons, brushed to within an inch of its life.");
                s.LookAt("Look at the dice cup", hs.TransformPoint(new Vector3(tc.x + 1.4f, 0f, tc.z + 0.3f)), "A leather dice cup and three dice. Two are honest. He won't say which.");
            }

            public static void Bartholomew(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a long workbench with tools in a row, an anvil, a rack of armour with name cloths, a box of latches,
                // Pip's stool with a wooden sword, a whetstone
                s.LBlock("Workbench", s.mWood, hs, -hw + t + 0.1f, hw - t - 1.6f, 0.85f, 0.95f, d - t - 0.9f, d - t - 0.1f, 1f);
                for (int k = 0; k < 6; k++) s.LBlock("Tool", s.mStoneDark, hs, -hw + t + 0.4f + k * 0.45f, -hw + t + 0.46f + k * 0.45f, 0.95f, 0.98f, d - t - 0.7f, d - t - 0.7f + 0.15f + k * 0.04f, 1f, false);
                s.LBlock("AnvilStump", s.mWood, hs, -0.4f, 0.1f, 0f, 0.55f, 2.0f, 2.5f, 1f);
                s.LBlock("Anvil", s.mStoneDark, hs, -0.5f, 0.2f, 0.55f, 0.8f, 2.1f, 2.4f, 1f);
                s.LBlock("ArmourRack", s.mWood, hs, hw - t - 0.4f, hw - t - 0.1f, 0f, 1.9f, 1.0f, 4.6f, 1f);
                Color[] tags = { C(200, 60, 60), C(60, 120, 180), C(230, 200, 90), C(90, 150, 80) };
                for (int k = 0; k < 4; k++)
                {
                    var plate = s.Piece("Breastplate", Meshes.Rock(0.3f, 2600 + k, 0.1f), Lit(null, C(150, 150, 160)), hs);
                    plate.transform.localPosition = new Vector3(hw - t - 0.55f, 1.25f, 1.4f + k * 0.85f); plate.transform.localScale = new Vector3(0.5f, 1.2f, 1f);
                    s.LBlock("NameCloth", Lit(CityTex.Cloth(), tags[k]), hs, hw - t - 0.72f, hw - t - 0.68f, 1.5f, 1.75f, 1.3f + k * 0.85f, 1.42f + k * 0.85f, 1f, false);
                }
                s.LBlock("LatchBox", s.mWood, hs, -hw + t + 0.2f, -hw + t + 0.8f, 0f, 0.35f, 1.0f, 1.5f, 1f);
                s.LBlock("PipStool", s.mWood, hs, 0.6f, 1.0f, 0f, 0.4f, 2.0f, 2.4f, 1f);
                s.LBlock("WoodenSword", s.mWood, hs, 1.02f, 1.06f, 0f, 0.7f, 2.15f, 2.25f, 1f, false);
                s.Round("Whetstone", s.mStoneDark, hs, hs.TransformPoint(new Vector3(hw - t - 2.0f, 0f, d - t - 0.5f)), 0.25f, 0.6f, 12, 1f);
                // approved 20 Dec ("Bartholomew and Lucien: personal areas")
                s.LookAt("Look at the workbench", hs.TransformPoint(new Vector3(-0.8f, 0f, d - t - 1.6f)), "Tools laid out in a straight row, largest to smallest. Nothing is out of place. Nothing would dare.");
                s.LookAt("Look at the armour rack", hs.TransformPoint(new Vector3(hw - t - 1.4f, 0f, 3.2f)), "Breastplates and greaves from half the guard, each with a scrap of cloth tied on, naming its owner.");
                s.LookAt("Look at the pegs", hs.TransformPoint(new Vector3(-hw + t + 1.4f, 0f, 1.3f)), "A box of wooden pegs and cord loops, oiled and sorted. Every loose door in the ring ends up here eventually.");
                s.LookAt("Look at Tochin's stool", hs.TransformPoint(new Vector3(0.8f, 0f, 1.4f)), "A small stool by the bench, worn smooth. A child's wooden sword leans against it.");
            }

            public static void Corin(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a second cot for patients, clean bandages folded on a shelf, yarrow drying from a beam, jars of salve, a basin
                s.LBlock("PatientCot", Lit(CityTex.Cloth(), C(230, 226, 214)), hs, hw - t - 1.0f, hw - t - 0.1f, 0f, 0.5f, 1.0f, 2.9f, 1f);
                s.LBlock("BandageShelf", s.mWood, hs, -hw + t + 0.05f, -hw + t + 0.45f, 1.3f, 1.36f, 1.0f, 2.4f, 1f, false);
                for (int k = 0; k < 4; k++) s.LBlock("Bandages", Lit(CityTex.Cloth(), C(245, 244, 238)), hs, -hw + t + 0.1f, -hw + t + 0.4f, 1.36f, 1.5f, 1.1f + k * 0.32f, 1.36f + k * 0.32f, 1f, false);
                for (int k = 0; k < 5; k++)
                {
                    var bunch = s.Piece("Yarrow", Meshes.Rock(0.12f, 2200 + k, 0.4f), Lit(null, k % 2 == 0 ? C(240, 236, 200) : C(150, 170, 110)), hs);
                    bunch.transform.localPosition = new Vector3(-1.2f + k * 0.6f, h - 0.75f, d * 0.5f);
                }
                for (int k = 0; k < 4; k++) s.Round("SalveJar", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, hs.TransformPoint(new Vector3(tx - 0.3f + k * 0.2f, 0.8f, d - t - 0.7f)), 0.06f, 0.12f, 8, 1f, false);
                s.Round("Basin", Lit(CityTex.Plaster(), C(200, 190, 170)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.6f, 0f, d - t - 0.7f)), 0.35f, 0.8f, 12, 1f);
                var bear = s.Piece("CarvedBear", Meshes.Rock(0.08f, 2320, 0.15f), Lit(CityTex.Wood(), C(150, 100, 60)), hs);   // on the cot's pillow
                bear.transform.localPosition = new Vector3(hw - t - 0.55f, 0.6f, 2.6f);
                s.LBlock("KnockSign", Lit(PersonalTex.LedgerPage(5), Color.white), hs, 0.9f, 1.5f, 1.5f, 1.9f, -0.05f, 0f, 1f, false);   // the painted hands: come in
                // approved 20 Dec ("The south ring: lines for approval")
                s.LookAt("Look at the cot", hs.TransformPoint(new Vector3(hw - t - 1.6f, 0f, 2.0f)), "A narrow cot with a clean blanket folded at the foot. A small carved bear sits on the pillow.");
                s.LookAt("Look at the bandages", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 1.8f)), "Bandages, boiled and folded into perfect squares. Every stack is exactly the same height.");
                s.LookAt("Look at the yarrow", hs.TransformPoint(new Vector3(0f, 0f, d * 0.5f)), "Bunches of yarrow and marigold hang drying from the beam. The whole room smells of hay and honey.");
                s.LookAt("Look at the basin", hs.TransformPoint(new Vector3(-hw + t + 1.3f, 0f, d - t - 1.2f)), "A basin of clean water and a dish of soaproot, right by the doorway. Nobody gets past it unwashed.");
            }

            public static void Kesh(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a senet board mid-game (three rows of ten), a beer jar with a reed straw, rolls of cloth and a scale from the night market
                var board = s.Piece("SenetBoard", Meshes.FlatQuad(0.72f, 0.26f), Lit(CityTex.Wood(), C(170, 120, 70)), hs);
                board.transform.position = hs.TransformPoint(new Vector3(tx, 0.81f, d - t - 1.1f));
                for (int k = 0; k < 10; k++)
                {
                    var piece = s.Piece("SenetPiece", Meshes.Rock(0.03f, 1990 + k, 0.05f), Lit(null, k % 2 == 0 ? C(240, 235, 220) : C(40, 30, 30)), hs);
                    piece.transform.position = hs.TransformPoint(new Vector3(tx - 0.29f + (k % 5) * 0.14f, 0.83f, d - t - 1.18f + (k / 5) * 0.16f));
                }
                s.Round("BeerJar", Lit(CityTex.Plaster(), C(168, 104, 70)), hs, hs.TransformPoint(new Vector3(tx + 0.45f, 0.8f, d - t - 0.8f)), 0.1f, 0.22f, 10, 1f, false);
                s.Round("ReedStraw", Lit(null, C(200, 180, 110)), hs, hs.TransformPoint(new Vector3(tx + 0.47f, 0.95f, d - t - 0.8f)), 0.012f, 0.26f, 6, 1f, false);
                for (int k = 0; k < 3; k++) s.LBlock("ClothRoll", Lit(CityTex.Cloth(), k == 0 ? C(200, 60, 60) : k == 1 ? C(60, 120, 180) : C(220, 180, 60)), hs, -hw + t + 0.1f, -hw + t + 0.4f, 0.1f + k * 0.32f, 0.4f + k * 0.32f, 1.0f, 2.6f, 1f, false);
                s.LBlock("ScaleBeam", s.mWood, hs, hw - t - 0.9f, hw - t - 0.3f, 1.1f, 1.14f, 1.2f, 1.24f, 1f, false);
                s.LBlock("ScalePost", s.mWood, hs, hw - t - 0.62f, hw - t - 0.58f, 0f, 1.1f, 1.2f, 1.24f, 1f, false);
                var note = s.Piece("Note", Meshes.FlatQuad(0.14f, 0.1f), Lit(PersonalTex.LedgerPage(4), Color.white), hs);   // a drawing: a hand with a dart through it
                note.transform.position = hs.TransformPoint(new Vector3(tx + 0.42f, 0.815f, d - t - 1.35f));
                // approved 20 Dec ("The east ring: lines for approval")
                s.LookAt("Look at the senet board", hs.TransformPoint(new Vector3(tx, 0f, d - t - 1.9f)), "Three rows of ten squares, scratched into stone, and a game left mid-move. There's a small drawing beside it of a hand with a dart through it.");
                s.LookAt("Look at the cloth", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 1.8f)), "Rolls of cloth from the night market, each bought for far less than it was worth. He'll tell you exactly how much less.");
                s.LookAt("Look at the beer jar", hs.TransformPoint(new Vector3(tx + 1.2f, 0f, d - t - 1.2f)), "A clay beer jar with a reed straw in it, the way they drink it on his river. There is more honey in it than beer.");
            }

            public static void Aurelian(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // shells and sea glass on the sill, a jug of plain cold water, a folded crown-cloth he won't wear, a rain chime
                for (int k = 0; k < 6; k++)
                {
                    var sh = s.Piece("Shell", Meshes.Rock(0.05f, 2000 + k, 0.3f), Lit(null, k % 2 == 0 ? C(240, 220, 210) : C(120, 200, 190)), hs);
                    sh.transform.localPosition = new Vector3(-hw + t + 0.5f + k * 0.3f, 1.0f, 0.3f);
                }
                s.Round("WaterJug", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, hs.TransformPoint(new Vector3(tx + 0.3f, 0.8f, d - t - 0.8f)), 0.11f, 0.3f, 10, 1f, false);
                s.LBlock("CrownCloth", Lit(CityTex.Cloth(), C(120, 40, 140)), hs, hw - t - 0.9f, hw - t - 0.3f, 0f, 0.12f, d - t - 0.9f, d - t - 0.4f, 1f, false);
                for (int k = 0; k < 4; k++) s.LBlock("RainChime", Lit(null, C(150, 190, 200)), hs, -0.3f + k * 0.2f, -0.27f + k * 0.2f, h - 1.0f - (k % 2) * 0.2f, h - 0.3f, 0.6f, 0.63f, 1f, false);
                // approved 20 Dec ("The east ring: lines for approval")
                s.LookAt("Look at the shells", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 1.0f)), "Shells and sea glass in a row on the sill, from a shore a long way from here.");
                s.LookAt("Look at the crown-cloth", hs.TransformPoint(new Vector3(hw - t - 1.2f, 0f, d - t - 1.4f)), "A folded cloth of royal purple. He keeps it, but he doesn't wear it.");
                s.LookAt("Look at the rain chime", hs.TransformPoint(new Vector3(0f, 0f, 1.4f)), "Strips of blue glass that ring when the wind comes off the lake. He says it sounds like rain at sea.");
            }

            public static void Suamo(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // Suamo's guest house (owner-approved 26 Dec; it was Brannoc's bakery): a clay hearth with maize roasting round its edge
                var oven = hs.TransformPoint(new Vector3(hw - t - 1.1f, 0f, d - t - 1.1f));
                s.Round("HearthBase", s.mStoneDark, hs, oven, 0.95f, 0.5f, 14, 1f);
                var glow = s.Piece("HearthCoals", Meshes.Rock(0.55f, 1950, 0.12f), Lit(null, new Color(1f, 0.5f, 0.18f)), hs);
                glow.transform.position = oven + new Vector3(0f, 0.5f, 0f); glow.transform.localScale = new Vector3(1f, 0.25f, 1f);
                for (int k = 0; k < 9; k++)
                {
                    float a = k * Mathf.PI * 2f / 9f;
                    var cob = s.Piece("Cob", Meshes.Rock(0.09f, 1960 + k, 0.1f), Lit(null, k % 3 == 0 ? C(214, 150, 50) : C(236, 196, 84)), hs);
                    cob.transform.position = oven + new Vector3(Mathf.Cos(a) * 0.76f, 0.56f, Mathf.Sin(a) * 0.76f); cob.transform.localScale = new Vector3(0.7f, 0.7f, 2f); cob.transform.rotation = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f);
                }
                // his gold bench along the side wall: a tiny hammer and a row of small gold figures
                var gold = Lit(null, C(240, 190, 60));
                s.LBlock("GoldBench", s.mWood, hs, -hw + t + 0.1f, -hw + t + 0.6f, 0f, 0.55f, 1.0f, 2.6f, 1f);
                for (int k = 0; k < 6; k++)
                {
                    var fig = s.Piece("GoldFigure", Meshes.Rock(0.05f, 1980 + k, 0.35f), gold, hs);
                    fig.transform.localPosition = new Vector3(-hw + t + 0.35f, 0.6f, 1.15f + k * 0.2f); fig.transform.localScale = new Vector3(0.8f, 1.3f, 0.8f);
                }
                s.LBlock("SmallHammer", s.mStoneDark, hs, -hw + t + 0.26f, -hw + t + 0.32f, 0.55f, 0.6f, 2.36f, 2.5f, 1f, false);
                // the lidded bowl of water from his lake, on a stone of its own
                s.Round("BowlStone", s.mStone, hs, hs.TransformPoint(new Vector3(-hw + t + 0.45f, 0f, d - t - 0.5f)), 0.28f, 0.5f, 12, 1f);
                s.Round("LakeBowl", Lit(CityTex.Plaster(), C(150, 84, 56)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.45f, 0.5f, d - t - 0.5f)), 0.2f, 0.16f, 14, 1f, false);
                s.Round("BowlLid", Lit(null, C(31, 91, 143)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.45f, 0.66f, d - t - 0.5f)), 0.21f, 0.03f, 14, 1f, false);
                // owner-approved 26 Dec
                s.LookAt("Look at the hearth", hs.TransformPoint(new Vector3(hw - t - 1.1f, 0f, d - t - 2.5f)), "A clay hearth with maize roasting round the edge. There is always one more cob than there are people.");
                s.LookAt("Look at the bench", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 1.9f)), "A low bench with a tiny hammer and a row of gold figures no longer than a thumb. A frog. A canoe. A bear, asleep.");
                s.LookAt("Look at the bowl", hs.TransformPoint(new Vector3(-hw + t + 1.1f, 0f, d - t - 1.1f)), "A clay bowl of water with a lid. He carried it all the way from his lake. He hasn't spilled any.");
            }

            public static void Nsaku(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // great clay jars along one wall, a stew pot on a brazier, mugs hung on pegs, an old Spanish shield
                for (int k = 0; k < 3; k++) s.Round("PulqueJar", Lit(CityTex.Plaster(), C(158, 92, 60)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.5f, 0f, 1.0f + k * 0.95f)), 0.4f, 0.9f, 12, 1f);
                s.Round("Brazier", s.mStoneDark, hs, hs.TransformPoint(new Vector3(hw - t - 0.9f, 0f, d - t - 1.0f)), 0.35f, 0.5f, 10, 1f);
                s.Round("StewPot", Lit(null, C(50, 46, 44)), hs, hs.TransformPoint(new Vector3(hw - t - 0.9f, 0.5f, d - t - 1.0f)), 0.3f, 0.35f, 12, 1f, false);
                for (int k = 0; k < 5; k++) s.Round("Mug", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, hs.TransformPoint(new Vector3(-0.9f + k * 0.4f, 1.5f, d - t - 0.12f)), 0.07f, 0.14f, 8, 1f, false);
                var shield = s.Piece("OldShield", Meshes.Rock(0.4f, 1975, 0.02f), Lit(CityTex.Wood(), C(120, 80, 50)), hs);
                shield.transform.localPosition = new Vector3(hw - t - 0.06f, 1.7f, 1.6f); shield.transform.localScale = new Vector3(0.15f, 1f, 1f);
                var dog = s.Piece("ChildsDrawing", Meshes.Quad(0.32f, 0.24f, 0f), Lit(PersonalTex.HomeDrawing(false), Color.white), hs);   // a child's drawing of a dog where the badge was
                dog.transform.localPosition = new Vector3(hw - t - 0.13f, 1.72f, 1.6f); dog.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                // approved 20 Dec ("The north ring: lines for approval")
                s.LookAt("Look at the jars", hs.TransformPoint(new Vector3(-hw + t + 1.4f, 0f, 2.0f)), "Three jars. One's painted with a smile, one with a bigger smile, and one with a skull. The ladle's in the one with the skull.");
                s.LookAt("Look at the stew pot", hs.TransformPoint(new Vector3(hw - t - 0.9f, 0f, d - t - 2.0f)), "A black pot bubbling on a brazier. It smells of chilli, beans and something he won't name.");
                s.LookAt("Look at the shield", hs.TransformPoint(new Vector3(hw - t - 1.0f, 0f, 1.6f)), "A battered Spanish shield, scraped clean of its old crest. A child's drawing of a dog is stuck where the crest used to be.");
            }

            public static void Ishan(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // stick charts and star charts on the walls, a cup of cold cacao, a honey tamale half eaten, a coil of rope and a paddle
                for (int k = 0; k < 2; k++)
                {
                    var chart = s.Piece("StarChart", Meshes.Quad(0.7f, 0.5f, 0f), Lit(null, C(30, 40, 70)), hs);
                    chart.transform.localPosition = new Vector3(-0.9f + k * 1.4f, 1.7f, d - t - 0.02f); chart.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
                for (int k = 0; k < 4; k++) s.LBlock("ChartStick", s.mWood, hs, -hw + t + 0.02f, -hw + t + 0.06f, 1.2f + k * 0.15f, 1.23f + k * 0.15f, 1.0f, 2.2f, 1f, false);
                s.Round("CacaoCup", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, hs.TransformPoint(new Vector3(tx + 0.3f, 0.8f, d - t - 0.9f)), 0.06f, 0.09f, 8, 1f, false);
                var pastry = s.Piece("Tamale", Meshes.Rock(0.08f, 1970, 0.2f), Lit(null, C(210, 160, 90)), hs);
                pastry.transform.position = hs.TransformPoint(new Vector3(tx - 0.2f, 0.82f, d - t - 0.9f));
                s.LBlock("Paddle", s.mWood, hs, hw - t - 0.3f, hw - t - 0.22f, 0f, 1.7f, 0.5f, 0.66f, 1f);
                // approved 20 Dec ("The north ring: lines for approval")
                s.LookAt("Look at the star charts", hs.TransformPoint(new Vector3(-0.2f, 0f, d - t - 1.0f)), "Charts of the night sky, in his own hand. Every one has a little fox drawn in the corner, pointing the right way.");
                s.LookAt("Look at the stick chart", hs.TransformPoint(new Vector3(-hw + t + 0.9f, 0f, 1.6f)), "Sticks and shells lashed into a grid: a sea map from his people. The shells are islands. The curves are waves.");
                s.LookAt("Look at the cup", hs.TransformPoint(new Vector3(tx + 0.6f, 0f, d - t - 1.7f)), "A cup of cacao, long cold. He forgot it while counting stars, as usual.");
            }

            public static void Thane(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a bowl of acorns, seedlings in pots on the sill, an oakwarden's staff by the door, a bark map of the old grove
                s.Round("AcornBowl", Lit(CityTex.Wood(), C(150, 110, 70)), hs, hs.TransformPoint(new Vector3(tx, 0.8f, d - t - 1.0f)), 0.18f, 0.08f, 12, 1f, false);
                for (int k = 0; k < 6; k++)
                {
                    var acorn = s.Piece("Acorn", Meshes.Rock(0.035f, 1800 + k, 0.1f), Lit(null, C(130, 90, 50)), hs);
                    acorn.transform.position = hs.TransformPoint(new Vector3(tx - 0.08f + (k % 3) * 0.08f, 0.9f, d - t - 1.04f + (k / 3) * 0.08f));
                }
                for (int k = 0; k < 4; k++)
                {
                    var at = hs.TransformPoint(new Vector3(-hw + t + 0.5f + k * 0.5f, 0.9f, 0.35f));
                    s.Round("SeedlingPot", Lit(CityTex.Plaster(), C(170, 110, 76)), hs, at, 0.12f, 0.16f, 10, 1f, false);
                    var sp = s.Piece("Seedling", Meshes.Rock(0.09f, 1810 + k, 0.3f), Lit(null, C(90, 150, 70)), hs); sp.transform.position = at + new Vector3(0f, 0.24f, 0f);
                }
                s.LBlock("Staff", Lit(CityTex.Wood(), C(110, 80, 50)), hs, hw - t - 0.35f, hw - t - 0.27f, 0f, 1.9f, 0.5f, 0.58f, 1f);
                var map = s.Piece("BarkMap", Meshes.Quad(0.8f, 0.6f, 0f), Lit(CityTex.Wood(), C(150, 116, 80)), hs);
                map.transform.localPosition = new Vector3(0f, 1.7f, d - t - 0.02f); map.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                // approved 20 Dec ("The west ring: lines for approval")
                s.LookAt("Look at the acorns", hs.TransformPoint(new Vector3(tx, 0f, d - t - 1.7f)), "A bowl of acorns, sorted by size. A few have been planted in a pot, just in case.");
                s.LookAt("Look at the seedlings", hs.TransformPoint(new Vector3(-hw + t + 1.2f, 0f, 1.2f)), "Seedlings in a row along the sill, turned every morning so they grow straight.");
                s.LookAt("Look at the staff", hs.TransformPoint(new Vector3(hw - t - 0.9f, 0f, 1.0f)), "An oakwarden's staff of black oak. The grip is worn smooth by fifty years of one hand.");
                s.LookAt("Look at the bark map", hs.TransformPoint(new Vector3(-0.8f, 0f, d - t - 1.0f)), "A map of the old grove scratched into bark. One corner is charred. He hasn't trimmed it off.");
            }

            public static void Elden(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // stacks of books and bark-paper folds, a copying desk with two open books side by side, ink, a lamp, slates
                for (int k = 0; k < 5; k++)
                    s.LBlock("BookStack", Lit(CityTex.Plaster(), k % 2 == 0 ? C(150, 90, 60) : C(120, 100, 70)), hs, -hw + t + 0.1f, -hw + t + 0.6f, 0f, 0.4f + k * 0.15f, 0.8f + k * 0.55f, 1.2f + k * 0.55f, 1f);
                for (int pg = 0; pg < 2; pg++)
                {
                    var page = s.Piece("CopyPage", Meshes.FlatQuad(0.3f, 0.4f), Lit(PersonalTex.LedgerPage(pg), Color.white), hs);
                    page.transform.position = hs.TransformPoint(new Vector3(tx - 0.35f + pg * 0.36f, 0.82f, d - t - 1.1f));
                }
                s.Round("InkPot", Lit(null, C(30, 30, 40)), hs, hs.TransformPoint(new Vector3(tx + 0.45f, 0.8f, d - t - 0.8f)), 0.05f, 0.07f, 8, 1f, false);
                for (int k = 0; k < 4; k++)
                {
                    var slate = s.Piece("Slate", Meshes.Quad(0.4f, 0.3f, 0.15f), Lit(null, C(50, 54, 52)), hs);
                    slate.transform.localPosition = new Vector3(hw - t - 0.1f, 0.3f, 1.0f + k * 0.35f); slate.transform.localRotation = Quaternion.Euler(0f, -90f, 8f);
                }
                // approved 20 Dec ("The west ring: lines for approval")
                s.LookAt("Look at the books", hs.TransformPoint(new Vector3(-hw + t + 1.3f, 0f, 2.6f)), "Books stacked waist-high along one wall. Not one of them has a seal.");
                s.LookAt("Look at the copying desk", hs.TransformPoint(new Vector3(tx, 0f, d - t - 1.8f)), "Two books lie open side by side: an old one, and a new copy in Elden's tiny hand. The copy has pictures in the margins for children.");
                s.LookAt("Look at the boards", hs.TransformPoint(new Vector3(hw - t - 1.0f, 0f, 1.5f)), "A row of boards, white with lime, waiting to be marked. One just says THANK YOU in enormous letters.");
            }

            public static void Ozric(LodgeCityScreen s, Transform hs, float hw, float d, float h, float t, float tx)
            {
                // a clay pot on a little brazier, jars of leaves (and worse) on the shelf, a big clay pot, the toad
                s.Round("BrewPot", Lit(CityTex.Plaster(), C(150, 84, 56)), hs, hs.TransformPoint(new Vector3(tx, 0.8f, d - t - 1.1f)), 0.16f, 0.2f, 12, 1f, false);
                for (int k = 0; k < 5; k++)
                    s.Round("TeaJar", Lit(CityTex.Plaster(), k % 2 == 0 ? C(120, 150, 110) : C(150, 110, 150)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.18f, 1.3f, 0.95f + k * 0.32f)), 0.08f, 0.18f, 8, 1f, false);
                var pot = hs.TransformPoint(new Vector3(0.4f, 0f, d * 0.45f));
                s.Round("ClayPot", Lit(CityTex.Plaster(), C(140, 78, 52)), hs, pot, 0.45f, 0.55f, 14, 1f);
                s.Round("Brew", Lit(null, C(90, 160, 80)), hs, pot + new Vector3(0f, 0.5f, 0f), 0.4f, 0.03f, 14, 1f, false);
                var toad = s.Piece("Toad", Meshes.Rock(0.12f, 810, 0.15f), Lit(null, C(110, 130, 60)), hs);
                toad.transform.localPosition = new Vector3(tx - 0.35f, 0.9f, d - t - 0.8f); toad.transform.localScale = new Vector3(1.2f, 0.7f, 1f);
                s.LookAt("Look at the pot", hs.TransformPoint(new Vector3(0.4f, 0f, d * 0.45f - 1.2f)), "A clay pot bubbling with something green. It smells of marigold leaf and, faintly, of a decision you'll regret.");
                s.LookAt("Look at the toad", hs.TransformPoint(new Vector3(tx - 0.4f, 0f, d - t - 1.9f)), "Acoatl's toad, the one that rides on his totem when it isn't asleep on the table. It looks at you as if it knows what you did.");
                s.LookAt("Look at the jars", hs.TransformPoint(new Vector3(-hw + t + 1.1f, 0f, 1.6f)), "Jars of leaves and dried things. Each lid is tied with a different knot. Only he knows which is which.");
                for (int k = 0; k < 6; k++)
                {
                    var herb = s.Piece("HangingHerb", Meshes.Rock(0.12f, 820 + k, 0.3f), Lit(null, k % 2 == 0 ? C(90, 110, 60) : C(120, 90, 60)), hs);
                    herb.transform.localPosition = new Vector3(-hw + t + 0.6f + k * 0.5f, h - 0.7f, d * 0.3f); herb.transform.localScale = new Vector3(0.7f, 1.6f, 0.7f);
                }
            }
        }

        // ---------- the plaza: the shrine, a well, marigold planters, benches ----------

        void BuildSWPlaza(Transform st, Transform live)
        {
            var c = new Vector3(-57f, 0f, -98f);
            var marigold = Lit(null, C(240, 150, 40));
            // the shrine: a stepped platform on the plaza's west side, a carved figure, garlands, a brazier
            var sh = new Vector3(-62.4f, 0f, -98f);
            LBlock("ShrineStep", mStone, st, sh.x - 1.8f, sh.x + 1.8f, 0f, 0.3f, sh.z - 1.8f, sh.z + 1.8f, 1f, true);
            LBlock("ShrineStep", mStone, st, sh.x - 1.3f, sh.x + 1.3f, 0.3f, 0.6f, sh.z - 1.3f, sh.z + 1.3f, 1f, true);
            LBlock("ShrineFigure", mStoneDark, st, sh.x - 0.4f, sh.x + 0.4f, 0.6f, 2.1f, sh.z - 0.35f, sh.z + 0.35f, 1f, true);
            var head = Piece("ShrineHead", Meshes.Rock(0.42f, 720, 0.12f), mStoneDark, st);
            head.transform.position = sh + new Vector3(0f, 2.4f, 0f);
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2f / 9f;
                var g = Piece("Garland", Meshes.Rock(0.12f, 730 + k, 0.3f), marigold, st);
                g.transform.position = sh + new Vector3(Mathf.Cos(a) * 1.5f, 0.42f, Mathf.Sin(a) * 1.5f);
            }
            Brazier(live, sh + new Vector3(2.4f, 0f, 1.6f), 1.0f);
            LookAt("Look at the shrine", sh + new Vector3(2.4f, 0f, -1.4f), "A small stepped shrine to Xochiquetzal, keeper of flowers and weavers, ringed with marigolds. Someone has left a spindle and a fresh pot at her feet.");
            LookAt("Look at the pyramid", new Vector3(-68f, 0f, -98f), "The quarter's own pyramid, three tiers of painted stone. On feast days the potters carry the first pot of the year up its steps.");
            // the well in the middle
            Round("WellRing", mStone, st, c, 1.0f, 0.75f, 20, 1f);
            Round("WellWater", Lit(null, C(20, 30, 34)), st, c + new Vector3(0f, 0.6f, 0f), 0.82f, 0.05f, 20, 1f, false);
            Block("WellPost", mWood, st, c.x - 1.1f, c.x - 0.95f, 0.75f, 2.2f, c.z - 0.08f, c.z + 0.08f, 1f, false);
            Block("WellPost", mWood, st, c.x + 0.95f, c.x + 1.1f, 0.75f, 2.2f, c.z - 0.08f, c.z + 0.08f, 1f, false);
            Block("WellBeam", mWood, st, c.x - 1.1f, c.x + 1.1f, 2.1f, 2.25f, c.z - 0.08f, c.z + 0.08f, 1f, false);
            LookAt("Look at the well", c + new Vector3(1.6f, 0f, 1.2f), "A deep stone well with a wooden beam across it. The rope is worn smooth, and the water smells faintly of clay.");
            // marigold planters at the corners, benches along the north and south sides
            for (int k = 0; k < 4; k++)
            {
                var p = new Vector3(k % 2 == 0 ? SWPlaza.xMin + 1.6f : SWPlaza.xMax - 1.6f, 0f, k < 2 ? SWPlaza.yMin + 1.6f : SWPlaza.yMax - 1.6f);
                LBlock("Planter", mStone, st, p.x - 0.8f, p.x + 0.8f, 0f, 0.55f, p.z - 0.8f, p.z + 0.8f, 1f, true);
                for (int f = 0; f < 4; f++)
                {
                    var fl = Piece("Marigold", Meshes.Rock(0.2f, 740 + k * 4 + f, 0.3f), marigold, st);
                    fl.transform.position = p + new Vector3((f % 2 - 0.5f) * 0.7f, 0.68f, (f / 2 - 0.5f) * 0.7f);
                }
            }
            for (int k = 0; k < 2; k++)
            {
                float z = k == 0 ? SWPlaza.yMin + 1.2f : SWPlaza.yMax - 1.2f;
                LBlock("Bench", mWood, st, -59f, -55f, 0f, 0.45f, z - 0.25f, z + 0.25f, 1f, true);
                AddSeat(new Vector3(-57f, 0.45f, z), k == 0 ? 0f : 180f);
            }
            NameRoom("Potters' Plaza", SWPlaza.xMin, SWx1, SWPlaza.yMin, SWPlaza.yMax, -1.5f, 6f);
            // the quarter's own map board
            MapBoard(live, new Vector3(-50.5f, 0f, -92f), 270f);
        }
    }
}
