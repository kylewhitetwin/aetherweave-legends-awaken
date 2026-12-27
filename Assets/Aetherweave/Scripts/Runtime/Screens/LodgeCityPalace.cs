using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The palace precinct behind the palace front (owner-approved plan, 20 Dec): x -46..46, z 36..104 on its own
    /// island, walled, with four corner towers (the north-west one climbable). Through the two doors behind the throne:
    /// the Grand Audience Hall, the Inner Court with its reflecting pool and painted galleries (one mural panel
    /// chiselled away), the round Council Chamber (west), the House of Birds (east), the kitchens and stores
    /// (south-west yard), the guard yard (south-east), the Royal Gardens on two terraces with a stream, falls, pools
    /// and a pavilion, the closed north gate, and the royal wing in the north-east (Balam's rooms, closed, and Tezca's
    /// room, which comes in the next update).
    ///
    /// Districts: the walls, towers and big roofs (what you see from afar) are always built; everything inside is a
    /// district that is built the first time you come near and hidden (with its lights) when you're far away.
    /// The city streets, outer walls and farms will join the same list.
    /// </summary>
    public partial class LodgeCityScreen
    {
        // the precinct's island and walls
        const float PX0 = -46f, PX1 = 46f, PZ0 = 36f, PZ1 = 104f, WallH = 7f, WallT = 1.2f;

        // =====================================================================
        // districts: built on first approach, hidden (with their lights) when far
        // =====================================================================

        class District
        {
            public string name;
            public Rect near;                    // x/z area where it's shown (with a margin)
            public Transform root;
            public bool built, shown;
            public Action<Transform> build;
            public Transform far;                // optional low-detail stand-in, shown while the district is hidden
            public readonly List<Light> lights = new List<Light>();
        }
        readonly List<District> districts = new List<District>();
        float districtTimer;

        District AddDistrict(string name, Rect near, Action<Transform> build)
        {
            var d = new District { name = name, near = near, build = build };
            d.root = new GameObject("District_" + name).transform;
            d.root.SetParent(world.transform, false);
            d.root.gameObject.SetActive(false);
            districts.Add(d);
            return d;
        }

        /// <summary>Shows the districts you're near (building them the first time) and hides the rest.</summary>
        void UpdateDistricts(float dt, bool force)
        {
            if (player == null || districts.Count == 0) return;
            districtTimer -= dt;
            if (!force && districtTimer > 0f) return;
            districtTimer = 0.4f;
            var p = new Vector2(player.position.x, player.position.z);
            foreach (var d in districts)
            {
                bool want = d.near.Contains(p);
                if (want && !d.built)
                {
                    d.built = true;
                    d.root.gameObject.SetActive(true);
                    int before = torches.Count;
                    d.build(d.root);
                    SpawnDistrictFolk(d);   // its townsfolk (LodgeCityFolk)
                    WetSurfaces(d.root);    // rain on its paving too (LodgeCityWeather)
                    for (int i = before; i < torches.Count; i++) d.lights.Add(torches[i]);
                }
                if (want == d.shown && d.built) continue;
                d.shown = want;
                d.root.gameObject.SetActive(want);
                if (d.far != null) d.far.gameObject.SetActive(!want);
            }
        }

        // =====================================================================
        // materials and textures for the palace
        // =====================================================================

        Material mJadePaint, mOchre, mRedPaint, mBeam, mDarkDoor, mHedge;

        void PalaceMaterials()
        {
            var plaster = CityTex.Load("plaster_wall");
            mJadePaint = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, C(120, 196, 170), 0.12f, 0f, 0.6f) : RenderKit.Lit(CityTex.Plaster(), C(96, 170, 150), 0.12f);
            mOchre = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, C(236, 186, 110), 0.08f, 0f, 0.6f) : RenderKit.Lit(CityTex.Plaster(), C(214, 160, 86), 0.08f);
            mRedPaint = plaster != null ? Surface("plaster_wall", null, Color.white, 4f, C(196, 70, 52), 0.14f, 0f, 0.6f) : RenderKit.Lit(CityTex.Plaster(), C(168, 52, 40), 0.14f);
            mBeam = RenderKit.Lit(PalaceTex.Beam(), Color.white, 0.2f);
            mDarkDoor = Surface("door_wood_carved", CityTex.Wood(), C(110, 72, 48), 2f, Color.white, 0.25f, 0f, 1.3f);
            mHedge = Rough(ProtoTextures.Leaves(), C(70, 132, 70), 0.25f, 1f);
        }

        // =====================================================================
        // the shell: island, walls, towers and the big roofs (always built)
        // =====================================================================

        void BuildPalaceGrounds(Transform root)
        {
            districts.Clear(); cageBirds.Clear(); fish.Clear(); smokers.Clear(); bathSteam.Clear(); mtnFacing.Clear(); glowMat = null; huitzi = null;
            PalaceMaterials();
            blockBevel = PalaceBevel;
            var shell = Holder(root, "PalaceShell");
            var statics = Holder(shell, "ShellStatic");

            // the island: its top is the precinct's floor (y 0); paving over the open parts
            Block("PrecinctIsland", mStoneDark, statics, PX0 - 3f, PX1 + 3f, -6f, 0f, PZ0, PZ1 + 3f, 4f);
            Block("PrecinctPaving", mPaving, statics, PX0, PX1, 0f, 0.01f, PZ0, PZ1, 3f, false);

            // the outer wall: west, east and north, and the south stretches either side of the palace front
            OuterWall(statics, PX0 - WallT * 0.5f, PX0 + WallT * 0.5f, PZ0, PZ1);
            OuterWall(statics, PX1 - WallT * 0.5f, PX1 + WallT * 0.5f, PZ0, PZ1);
            OuterWall(statics, PX0, -4.2f, PZ1 - WallT * 0.5f, PZ1 + WallT * 0.5f);   // the north gate's gap is x -4.2..4.2
            OuterWall(statics, 4.2f, PX1, PZ1 - WallT * 0.5f, PZ1 + WallT * 0.5f);
            OuterWall(statics, PX0, -24f, PZ0 - WallT * 0.5f, PZ0 + WallT * 0.5f);
            OuterWall(statics, 24f, PX1, PZ0 - WallT * 0.5f, PZ0 + WallT * 0.5f);
            NorthGate(statics);

            // corner towers
            Tower(statics, new Vector3(PX0, 0f, PZ1), true);
            Tower(statics, new Vector3(PX1, 0f, PZ1), false);
            Tower(statics, new Vector3(PX0, 0f, PZ0), false);
            Tower(statics, new Vector3(PX1, 0f, PZ0), false);

            // the big buildings' outsides: the audience hall, the council drum, the royal wing
            AudienceHallShell(statics);
            CouncilShell(statics);
            RoyalWingShell(statics);
            PalaceDressing(statics, shell);
            Merge(statics);
            blockBevel = 0f;

            // everything inside is one district, shown when you're near the precinct or in the palace front
            AddDistrict("Palace", Rect.MinMaxRect(PX0 - 30f, 14f, PX1 + 30f, PZ1 + 30f), BuildPalaceInside);

            // room and area names for the place title
            NameRoom("Grand Audience Hall", -10.5f, 10.5f, 36.4f, 54.6f);
            NameRoom("Council Chamber", -42.6f, -27.4f, 62f, 77f);
            NameRoom("Inner Court", -24f, 24f, 55f, 84f);
            NameRoom("House of Birds", 24f, PX1, 56f, 83f);
            NameRoom("Kitchens and Stores", PX0, -11f, PZ0, 55f);
            NameRoom("Guard Yard", 11f, PX1, PZ0, 55f);
            NameRoom("Royal Gardens", PX0, 24f, 84f, PZ1, -2f, 4f);
            NameRoom("Royal Wing", 24f, PX1, 84f, PZ1);
            NameRoom("North-west Tower", PX0 - 3.5f, PX0 + 3.5f, PZ1 - 3.5f, PZ1 + 3.5f, 8f, 13f);
        }

        void OuterWall(Transform s, float x0, float x1, float z0, float z1)
        {
            Block("OuterWall", mStone, s, x0, x1, 0f, WallH, z0, z1, 3f);
            Block("WallBase", mStoneDark, s, x0 - 0.15f, x1 + 0.15f, 0f, 0.9f, z0 - 0.15f, z1 + 0.15f, 2f, false);
            Block("WallFret", mFrieze, s, x0 - 0.04f, x1 + 0.04f, WallH - 1.3f, WallH - 0.6f, z0 - 0.04f, z1 + 0.04f, 0.7f, false);
            Block("WallCoping", mRedPaint, s, x0 - 0.1f, x1 + 0.1f, WallH, WallH + 0.25f, z0 - 0.1f, z1 + 0.1f, 2f, false);
            // stepped merlons along the top
            bool alongX = x1 - x0 > z1 - z0;
            float len = alongX ? x1 - x0 : z1 - z0;
            int n = Mathf.Max(1, Mathf.FloorToInt(len / 3f));
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                float cx = alongX ? Mathf.Lerp(x0, x1, t) : (x0 + x1) * 0.5f, cz = alongX ? (z0 + z1) * 0.5f : Mathf.Lerp(z0, z1, t);
                float hw = alongX ? 0.6f : (x1 - x0) * 0.5f, hd = alongX ? (z1 - z0) * 0.5f : 0.6f;
                Block("Merlon", mPlaster, s, cx - hw, cx + hw, WallH + 0.25f, WallH + 1.0f, cz - hd, cz + hd, 1f, false);
                Block("MerlonCap", mStone, s, cx - hw * 0.5f, cx + hw * 0.5f, WallH + 1.0f, WallH + 1.35f, cz - hd * 0.5f, cz + hd * 0.5f, 1f, false);
            }
        }

        void NorthGate(Transform s)
        {
            // two jambs, a lintel with a gold sun, and closed carved doors (the city streets come later)
            Block("GateJamb", mStoneDark, s, -5.4f, -4.2f, 0f, WallH + 1.5f, PZ1 - 1.1f, PZ1 + 1.1f, 2f);
            Block("GateJamb", mStoneDark, s, 4.2f, 5.4f, 0f, WallH + 1.5f, PZ1 - 1.1f, PZ1 + 1.1f, 2f);
            Block("GateLintel", mStone, s, -5.4f, 5.4f, 5.2f, WallH + 1.5f, PZ1 - 1.1f, PZ1 + 1.1f, 2f);
            Block("GateFret", mFrieze, s, -5.45f, 5.45f, 6.2f, 7.0f, PZ1 - 1.15f, PZ1 + 1.15f, 0.7f, false);
            Block("GateSun", mGold, s, -0.7f, 0.7f, 7.1f, 8.3f, PZ1 - 1.2f, PZ1 - 1.1f, 1f, false);
            // the doors stand open now (20 Dec): the North Causeway runs out to the city's North gate
            Block("GateDoor", mDarkDoor, s, -4.2f, -3.9f, TerraceY, TerraceY + 5f, PZ1 - 4.4f, PZ1 - 0.6f, 1.5f);
            Block("GateDoor", mDarkDoor, s, 3.9f, 4.2f, TerraceY, TerraceY + 5f, PZ1 - 4.4f, PZ1 - 0.6f, 1.5f);
        }

        /// <summary>A square corner tower, 6 m across and 12 m tall; the climbable one has a lookout at 9 m.</summary>
        void Tower(Transform s, Vector3 c, bool lookout)
        {
            const float h = 3f;
            float top = lookout ? 9f : 12f;
            Block("Tower", mStone, s, c.x - h, c.x + h, 0f, top, c.z - h, c.z + h, 3f);
            Block("TowerBase", mStoneDark, s, c.x - h - 0.3f, c.x + h + 0.3f, 0f, 1.4f, c.z - h - 0.3f, c.z + h + 0.3f, 2f, false);
            Block("TowerBand", mRedPaint, s, c.x - h - 0.05f, c.x + h + 0.05f, top - 2.2f, top - 1.4f, c.z - h - 0.05f, c.z + h + 0.05f, 2f, false);
            Block("TowerFret", mFrieze, s, c.x - h - 0.06f, c.x + h + 0.06f, top - 1.4f, top - 0.6f, c.z - h - 0.06f, c.z + h + 0.06f, 0.7f, false);
            if (lookout)
            {
                // a lookout platform with a parapet, open on the side the stair arrives (south-east corner)
                Block("LookoutFloor", mTile, s, c.x - h, c.x + h, top, top + 0.03f, c.z - h, c.z + h, 2f, false);
                Block("Parapet", mPlaster, s, c.x - h, c.x + h, top, top + 1.1f, c.z + h - 0.35f, c.z + h, 1f);
                Block("Parapet", mPlaster, s, c.x - h, c.x - h + 0.35f, top, top + 1.1f, c.z - h, c.z + h, 1f);
                Block("Parapet", mPlaster, s, c.x + h - 0.35f, c.x + h, top, top + 1.1f, c.z - h + 2.2f, c.z + h, 1f);
                Block("Parapet", mPlaster, s, c.x - h, c.x + h - 2.2f, top, top + 1.1f, c.z - h, c.z - h + 0.35f, 1f);
                Block("ParapetCap", mGold, s, c.x - h, c.x + h, top + 1.1f, top + 1.18f, c.z + h - 0.4f, c.z + h + 0.05f, 1f, false);
                // a shade roof on four posts
                for (int i = 0; i < 4; i++)
                {
                    float px = c.x + (i % 2 == 0 ? -h + 0.5f : h - 0.5f), pz = c.z + (i < 2 ? -h + 0.5f : h - 0.5f);
                    Block("ShadePost", mWood, s, px - 0.12f, px + 0.12f, top, top + 3f, pz - 0.12f, pz + 0.12f, 1f, false);
                }
                Block("ShadeRoof", mRedPaint, s, c.x - h - 0.2f, c.x + h + 0.2f, top + 3f, top + 3.3f, c.z - h - 0.2f, c.z + h + 0.2f, 2f, false);
                Block("ShadeCrest", mGold, s, c.x - 0.5f, c.x + 0.5f, top + 3.3f, top + 3.8f, c.z - 0.5f, c.z + 0.5f, 1f, false);
                // the stair up the inside of the west wall, from the gardens to the lookout's south-east corner
                const int steps = 36; const float rise = 0.25f, run = 0.3f;
                float x0 = PX0 + WallT * 0.5f, x1 = x0 + 1.6f, zTop = c.z - h;
                for (int i = 0; i < steps; i++)
                {
                    float za = zTop - (steps - i) * run;
                    Block("TowerStep", mStone, s, x0, x1, 0f, (i + 1) * rise, za, za + run, 1f);
                }
                Block("StairRail", mStoneDark, s, x1, x1 + 0.2f, 0f, 1f, zTop - steps * run, zTop - steps * run + 0.4f, 1f, false);
                for (int i = 0; i < steps; i += 4)
                {
                    float za = zTop - (steps - i) * run;
                    Barrier(x1, x1 + 0.25f, 0f, Mathf.Min((i + 4) * rise, top) + 1.6f, za, za + run * 4f);
                }
                // the open corner beside the stair's top: close the bit of each edge the stair doesn't use
                Barrier(x1, c.x + h, top, top + 1.6f, c.z - h - 0.25f, c.z - h);
                Barrier(c.x + h, c.x + h + 0.25f, top, top + 1.6f, c.z - h, c.z - h + 2.3f);
            }
            else
            {
                Block("TowerTop", mPlaster, s, c.x - h + 0.3f, c.x + h - 0.3f, top, top + 0.9f, c.z - h + 0.3f, c.z + h - 0.3f, 1f, false);
                Block("TowerCrest", mGold, s, c.x - 0.6f, c.x + 0.6f, top + 0.9f, top + 1.5f, c.z - 0.6f, c.z + 0.6f, 1f, false);
            }
        }

        // ---------- the grand audience hall: x -11..11, z 36..55 (its south wall is the palace front's back) ----------

        const float AHx = 11f, AHz0 = 36f, AHz1 = 55f, AHh = 8f;

        void AudienceHallShell(Transform s)
        {
            const float t = 0.5f;
            Block("HallWallW", mStone, s, -AHx, -AHx + t, 0f, AHh, AHz0, AHz1, 3f);
            Block("HallWallE", mStone, s, AHx - t, AHx, 0f, AHh, AHz0, AHz1, 3f);
            // the north wall with the great doorway into the court (x -2..2, 4.5 m tall)
            Block("HallWallN", mStone, s, -AHx, -2f, 0f, AHh, AHz1 - t, AHz1, 3f);
            Block("HallWallN", mStone, s, 2f, AHx, 0f, AHh, AHz1 - t, AHz1, 3f);
            Block("HallWallN", mStone, s, -2f, 2f, 4.5f, AHh, AHz1 - t, AHz1, 3f);
            Block("HallDoorFrame", mGold, s, -2.3f, 2.3f, 4.5f, 4.8f, AHz1 - 0.05f, AHz1 + 0.12f, 1f, false);
            // the roof: a slab, a painted band and a stepped crest
            Block("HallRoof", mStoneDark, s, -AHx - 0.3f, AHx + 0.3f, AHh, AHh + 0.5f, AHz0, AHz1 + 0.3f, 3f);
            Block("HallBand", mRedPaint, s, -AHx - 0.05f, AHx + 0.05f, AHh - 1.4f, AHh - 0.6f, AHz0, AHz1 + 0.05f, 2f, false);
            Block("HallFret", mFrieze, s, -AHx - 0.06f, AHx + 0.06f, AHh - 0.6f, AHh, AHz0, AHz1 + 0.06f, 0.7f, false);
            for (int i = 0; i < 8; i++)
            {
                float z = AHz0 + 1.5f + i * 2.3f;
                for (int side = -1; side <= 1; side += 2)
                    Block("HallMerlon", mPlaster, s, side * AHx - 0.5f, side * AHx + 0.5f, AHh + 0.5f, AHh + 1.3f, z - 0.5f, z + 0.5f, 1f, false);
            }
        }

        // ---------- the council chamber: a drum, centre (-35, 69.5), radius 7.5, door facing east ----------

        static readonly Vector3 CouncilC = new Vector3(-35f, 0f, 69.5f);
        const float CouncilR = 7.5f, CouncilH = 6f;

        void CouncilShell(Transform s)
        {
            const int seg = 32;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg, am = (a0 + a1) * 0.5f;
                var dir = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                bool door = Mathf.Abs(am) < 0.2f || Mathf.Abs(am - Mathf.PI * 2f) < 0.2f;   // east, facing the gallery
                float w = 2f * CouncilR * Mathf.Sin(Mathf.PI / seg) + 0.08f;
                var at = CouncilC + dir * (CouncilR - 0.25f);
                float yaw = 90f - am * Mathf.Rad2Deg;
                if (!door) RotBlock("CouncilWall", mPlaster, s, at, yaw, w, 0f, CouncilH, 0.5f, true);
                else RotBlock("CouncilLintel", mPlaster, s, at, yaw, w, 3.4f, CouncilH, 0.5f, true);
                RotBlock("CouncilBand", mRedPaint, s, CouncilC + dir * (CouncilR + 0.02f), yaw, w, CouncilH - 1.2f, CouncilH - 0.5f, 0.06f, false);
                RotBlock("CouncilBase", mStoneDark, s, CouncilC + dir * (CouncilR + 0.05f), yaw, w, 0f, door ? 0.02f : 0.8f, 0.2f, false);
            }
            // a stepped round roof
            Round("CouncilRoof", mStoneDark, s, CouncilC + new Vector3(0, CouncilH, 0), CouncilR + 0.4f, 0.5f, 32, 3f, false);
            Round("CouncilRoof2", mRedPaint, s, CouncilC + new Vector3(0, CouncilH + 0.5f, 0), CouncilR - 1.5f, 0.8f, 32, 3f, false);
            Round("CouncilRoof3", mJadePaint, s, CouncilC + new Vector3(0, CouncilH + 1.3f, 0), CouncilR - 3.5f, 0.8f, 24, 2f, false);
            Round("CouncilFinial", mGold, s, CouncilC + new Vector3(0, CouncilH + 2.1f, 0), 0.6f, 1f, 12, 1f, false);
        }

        // ---------- the royal wing: Balam's rooms (closed) and Tezca's room (next update), x 24..46, z 84..104;
        // both doors face west onto the gardens: Tezca's on the lawn, his father's on the upper terrace ----------

        // Tezca's room: x 24..33.4, z 84..94.8 (inside 24.4..33, 84.4..94.4), door in the west wall at z 88.7..91.3,
        // a window in the south wall over the House of Birds; Balam's rooms fill the rest of the wing (solid for now)
        const float TRx0 = 24.4f, TRx1 = 33f, TRz0 = 84.4f, TRz1 = 94.4f, TRh = 5f;

        void RoyalWingShell(Transform s)
        {
            float x1 = PX1 - WallT * 0.5f, z1 = PZ1 - WallT * 0.5f;
            const float h = 7.5f;
            // Balam's rooms (solid) and the strip north of Tezca's room
            Block("BalamWing", mPlaster, s, TRx1, x1, 0f, h, 84f, z1, 3f);
            Block("RoyalNorth", mPlaster, s, 24f, TRx1, 0f, h, TRz1, z1, 3f);
            // Tezca's room: west wall with the doorway, south wall with the window, the roof over it
            Block("TezcaWallW", mPlaster, s, 24f, TRx0, 0f, h, 84f, 88.7f, 3f);
            Block("TezcaWallW", mPlaster, s, 24f, TRx0, 0f, h, 91.3f, TRz1, 3f);
            Block("TezcaWallW", mPlaster, s, 24f, TRx0, 3.1f, h, 88.7f, 91.3f, 3f);
            Block("TezcaWallS", mPlaster, s, 24f, 27.4f, 0f, h, 84f, TRz0, 3f);
            Block("TezcaWallS", mPlaster, s, 30.2f, TRx1, 0f, h, 84f, TRz0, 3f);
            Block("TezcaWallS", mPlaster, s, 27.4f, 30.2f, 0f, 1.1f, 84f, TRz0, 3f);
            Block("TezcaWallS", mPlaster, s, 27.4f, 30.2f, 2.7f, h, 84f, TRz0, 3f);
            Block("TezcaRoof", mStoneDark, s, 24f, TRx1, TRh, h, TRz0, TRz1, 3f);
            // the outside dressing as thin strips on the faces, so nothing pokes into the room
            WingStrips(s, mStoneDark, 0f, 0.9f, 0.15f, 2f);
            WingStrips(s, mJadePaint, 5.6f, 6.4f, 0.1f, 2f);
            WingStrips(s, mFrieze, 6.4f, h, 0.12f, 0.7f);
            Block("RoyalRoof", mRedPaint, s, 23.7f, x1, h, h + 0.3f, 83.7f, z1, 3f, false);
            for (int i = 0; i < 6; i++)
            {
                float x = 25.5f + i * 3.4f;
                Block("RoyalCrest", mPlaster, s, x - 0.6f, x + 0.6f, h + 0.3f, h + 1.3f, 83.8f, 84.6f, 1f, false);
                Block("RoyalCrestTop", mGold, s, x - 0.25f, x + 0.25f, h + 1.3f, h + 1.7f, 84f, 84.4f, 1f, false);
            }
            // Tezca's doorway (open) and Lord Balam's great door (closed), both facing the gardens
            Block("TezcaDoorFrame", mGold, s, 23.75f, 24.05f, 3.1f, 3.4f, 88.4f, 91.6f, 1f, false);
            Block("TezcaDoorJamb", mGold, s, 23.75f, 24.05f, 0f, 3.1f, 88.4f, 88.7f, 1f, false);
            Block("TezcaDoorJamb", mGold, s, 23.75f, 24.05f, 0f, 3.1f, 91.3f, 91.6f, 1f, false);
            Block("BalamDoorFrame", mGold, s, 23.7f, 24f, TerraceY, TerraceY + 5.4f, 94.6f, 99.4f, 1f, false);
            Block("BalamDoor", mDarkDoor, s, 23.6f, 23.75f, TerraceY, TerraceY + 5f, 95f, 99f, 1f, false);
            Block("BalamJaguar", mGold, s, 23.55f, 23.62f, TerraceY + 3.6f, TerraceY + 4.4f, 96.6f, 97.4f, 1f, false);
            AddAct("Knock on Lord Balam's door", new Vector3(22.4f, TerraceY, 97f), 2.4f, () => GameRoot.I.Toast("No answer. Lord Balam's rooms are closed."));
            NameRoom("Tezca's Room", TRx0, TRx1, TRz0, TRz1);
        }

        /// <summary>A band round the royal wing's outside faces (west and south; the east and north meet the walls),
        /// broken where it would cross Tezca's doorway or Lord Balam's door.</summary>
        void WingStrips(Transform s, Material m, float y0, float y1, float t, float uv)
        {
            float x1 = PX1 - WallT * 0.5f, z1 = PZ1 - WallT * 0.5f;
            var cuts = new List<Vector2>();
            if (y0 < 3.4f) cuts.Add(new Vector2(88.4f, 91.6f));
            if (y0 < TerraceY + 5.4f) cuts.Add(new Vector2(94.6f, 99.4f));
            float z = 84f - t;
            foreach (var c in cuts) { if (c.x > z) Block("WingStripW", m, s, 24f - t, 24f, y0, y1, z, c.x, uv, false); z = c.y; }
            if (z1 > z) Block("WingStripW", m, s, 24f - t, 24f, y0, y1, z, z1, uv, false);
            Block("WingStripS", m, s, 24f - t, x1, y0, y1, 84f - t, 84f, uv, false);
        }

        // =====================================================================
        // the inside (a district): built when you first come near
        // =====================================================================

        void BuildPalaceInside(Transform d)
        {
            blockBevel = PalaceBevel;
            var statics = Holder(d, "PalaceStatic");
            AudienceHallInside(statics, d);
            InnerCourt(statics, d);
            CouncilInside(statics, d);
            HouseOfBirds(statics, d);
            KitchenYard(statics, d);
            GuardYard(statics, d);
            Gardens(statics, d);
            TezcaRoom(statics, d);
            Merge(statics);
            blockBevel = 0f;
            PalaceLife(d);
        }

        // ---------- the audience hall inside ----------

        void AudienceHallInside(Transform s, Transform live)
        {
            const float t = 0.5f;
            LBlock("HallFloor", mTile, s, -AHx + t, AHx - t, 0f, 0.03f, AHz0, AHz1 - t, 2f);
            LBlock("HallCeiling", mBeam, s, -AHx + t, AHx - t, AHh - 0.3f, AHh, AHz0, AHz1 - t, 2f);
            for (int i = 0; i < 7; i++)
            {
                float z = AHz0 + 1.6f + i * 2.7f;
                LBlock("CeilingBeam", mWood, s, -AHx + t, AHx - t, AHh - 0.65f, AHh - 0.3f, z - 0.18f, z + 0.18f, 1f);
            }
            // wainscot and a painted band on the long walls; murals between the columns
            for (int side = -1; side <= 1; side += 2)
            {
                float wx = side * (AHx - t);
                LBlock("HallDado", mRedPaint, s, Mathf.Min(wx, wx - side * 0.04f), Mathf.Max(wx, wx - side * 0.04f), 0.03f, 1.1f, AHz0, AHz1 - t, 2f);
                LBlock("HallFrieze", mFrieze, s, Mathf.Min(wx, wx - side * 0.05f), Mathf.Max(wx, wx - side * 0.05f), AHh - 1.6f, AHh - 0.9f, AHz0, AHz1 - t, 0.7f);
                for (int k = 0; k < 3; k++)
                {
                    var mural = Piece("HallMural", Meshes.Quad(3.6f, 2.4f, 0f), Unlit(PalaceTex.Mural(10 + k + (side > 0 ? 5 : 0), false), Dim(Color.white), 2001), s);
                    mural.transform.position = new Vector3(wx - side * 0.06f, 2.0f, AHz0 + 4.4f + k * 5f);
                    mural.transform.rotation = Quaternion.Euler(0, side > 0 ? 90f : -90f, 0);
                }
                // high windows: dark by day, glowing after dusk
                for (int k = 0; k < 4; k++)
                {
                    float z = AHz0 + 3f + k * 4.2f;
                    LBlock("HallWindow", GlowMat(), s, Mathf.Min(wx, wx - side * 0.03f), Mathf.Max(wx, wx - side * 0.03f), 5.4f, 6.4f, z - 0.4f, z + 0.4f, 1f);
                }
            }
            // two rows of carved columns (jade bands, gold capitals)
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 4; k++)
                {
                    var at = new Vector3(side * 5.2f, 0f, AHz0 + 5.2f + k * 3.9f);
                    Round("HallColumn", mStone, s, at, 0.5f, AHh - 0.65f, 16, 1.5f);
                    Round("ColumnBand", mJadePaint, s, at + new Vector3(0, 1.2f, 0), 0.53f, 0.35f, 16, 1f, false);
                    Round("ColumnBand", mJadePaint, s, at + new Vector3(0, 4.6f, 0), 0.53f, 0.35f, 16, 1f, false);
                    LBlock("ColumnBase", mStoneDark, s, at.x - 0.65f, at.x + 0.65f, 0f, 0.35f, at.z - 0.65f, at.z + 0.65f, 1f);
                    LBlock("ColumnCap", mGold, s, at.x - 0.62f, at.x + 0.62f, AHh - 1.05f, AHh - 0.65f, at.z - 0.62f, at.z + 0.62f, 1f);
                }
            // the dais and raised seat at the south end (behind the throne hall), between the two doors
            LBlock("AHDais", mStone, s, -3.4f, 3.4f, 0f, 0.35f, AHz0, AHz0 + 3.4f, 1f, true);
            LBlock("AHDais2", mStoneDark, s, -2.4f, 2.4f, 0.35f, 0.7f, AHz0, AHz0 + 2.4f, 1f, true);
            LBlock("AHSeat", mGold, s, -0.85f, 0.85f, 0.7f, 1.25f, AHz0 + 0.6f, AHz0 + 1.5f, 1f, true);
            LBlock("AHSeatBack", mJadePaint, s, -1.1f, 1.1f, 0.7f, 3.4f, AHz0 + 0.3f, AHz0 + 0.6f, 1f, true);
            LBlock("AHSeatSun", mGold, s, -0.7f, 0.7f, 2.4f, 3.8f, AHz0 + 0.24f, AHz0 + 0.3f, 1f);
            AddSeat(new Vector3(0f, 1.25f, AHz0 + 1.05f), 0f);
            var runner = Piece("AHRunner", Meshes.FlatQuad(2.4f, 14f), BannerCloth(), s);
            runner.transform.position = new Vector3(0f, 0.04f, AHz0 + 10.6f);
            Banner(s, new Vector3(-4.2f, 7f, AHz0 + 0.55f), 0f);
            Banner(s, new Vector3(4.2f, 7f, AHz0 + 0.55f), 0f);
            Brazier(live, new Vector3(-2.8f, 0.35f, AHz0 + 3.9f), 0.9f);
            Brazier(live, new Vector3(2.8f, 0.35f, AHz0 + 3.9f), 0.9f);
            for (int k = 0; k < 3; k++)
                for (int side = -1; side <= 1; side += 2)
                    Torch(live, new Vector3(side * (AHx - 0.75f), 3.2f, AHz0 + 6f + k * 5.5f), 9f, 0.4f, 0f);
        }

        // ---------- the inner court and its galleries: court x -20..20, z 55..80; galleries 4 m deep ----------

        void InnerCourt(Transform s, Transform live)
        {
            LBlock("CourtFloor", mFloor, s, -20f, 20f, 0.01f, 0.03f, 55f, 80f, 3f);
            // the reflecting pool, with a stone kerb
            LBlock("PoolKerbS", mStone, s, -9f, 9f, 0f, 0.45f, 61f, 61.4f, 1f, true);
            LBlock("PoolKerbN", mStone, s, -9f, 9f, 0f, 0.45f, 73.6f, 74f, 1f, true);
            LBlock("PoolKerbW", mStone, s, -9f, -8.6f, 0f, 0.45f, 61.4f, 73.6f, 1f, true);
            LBlock("PoolKerbE", mStone, s, 8.6f, 9f, 0f, 0.45f, 61.4f, 73.6f, 1f, true);
            LBlock("PoolCap", mGold, s, -9.05f, 9.05f, 0.45f, 0.5f, 60.95f, 61.45f, 1f);
            LBlock("PoolCap", mGold, s, -9.05f, 9.05f, 0.45f, 0.5f, 73.55f, 74.05f, 1f);
            LBlock("PoolBed", mJadePaint, s, -8.6f, 8.6f, 0.03f, 0.05f, 61.4f, 73.6f, 2f);
            var pool = Piece("CourtPool", Meshes.FlatQuad(17.2f, 12.2f), mPool, s);
            pool.transform.position = new Vector3(0f, 0.36f, 67.5f);
            for (int k = 0; k < 4; k++)
            {
                var lily = Piece("Lily", Meshes.Disc(0.45f + (k % 2) * 0.15f, 10, 1f), Lit(null, C(70, 140, 70)), s);
                lily.transform.position = new Vector3(-6f + k * 3.7f, 0.38f, 63.5f + (k % 3) * 3.4f);
            }
            // planters with plants at the court's corners
            foreach (var c in new[] { new Vector3(-17f, 0f, 58f), new Vector3(17f, 0f, 58f), new Vector3(-17f, 0f, 77f), new Vector3(17f, 0f, 77f) })
            {
                LBlock("Planter", mStone, s, c.x - 1.2f, c.x + 1.2f, 0f, 0.7f, c.z - 1.2f, c.z + 1.2f, 1f, true);
                LBlock("PlanterSoil", mDirt, s, c.x - 1.05f, c.x + 1.05f, 0.7f, 0.72f, c.z - 1.05f, c.z + 1.05f, 1f);
                Plant(live, c + new Vector3(0f, 0.7f, 0f), 1.3f, (int)(c.x * 3 + c.z));
            }
            Brazier(live, new Vector3(-11f, 0f, 67.5f), 1.1f);
            Brazier(live, new Vector3(11f, 0f, 67.5f), 1.1f);

            // galleries: west and east (z 55..84) and north (x -24..24)
            Gallery(s, live, true, -24f, -20f);
            Gallery(s, live, true, 20f, 24f);
            GalleryNorth(s, live);
            AddSeat(new Vector3(-6f, 0.5f, 61.2f), 180f);
            AddSeat(new Vector3(6f, 0.5f, 61.2f), 180f);
        }

        /// <summary>A covered gallery along the court's west or east side: a back wall with murals (and its doors),
        /// a roof, and columns on the court side.</summary>
        void Gallery(Transform s, Transform live, bool sideways, float x0, float x1)
        {
            bool west = x0 < 0f;
            float back0 = west ? x0 : x1 - 0.4f, back1 = west ? x0 + 0.4f : x1;
            float edge = west ? x1 : x0;
            const float z0 = 55f, z1 = 84f, h = 4.4f;
            // the back wall, with a doorway to the council (west, z 68..71) or the birds (east, z 66.5..70.5)
            float d0 = west ? 68f : 66.5f, d1 = west ? 71f : 70.5f;
            LBlock("GalleryBack", mPlaster, s, back0, back1, 0f, h, z0, d0, 3f, true);
            LBlock("GalleryBack", mPlaster, s, back0, back1, 0f, h, d1, z1, 3f, true);
            LBlock("GalleryBack", mPlaster, s, back0, back1, 3.4f, h, d0, d1, 3f, true);
            LBlock("GalleryDoorFrame", mGold, s, back0 - 0.05f, back1 + 0.05f, 3.4f, 3.6f, d0 - 0.2f, d1 + 0.2f, 1f);
            LBlock("GalleryDado", mRedPaint, s, west ? back1 : back0 - 0.03f, west ? back1 + 0.03f : back0, 0f, 0.9f, z0, d0, 2f);   // broken at the doorway
            LBlock("GalleryDado", mRedPaint, s, west ? back1 : back0 - 0.03f, west ? back1 + 0.03f : back0, 0f, 0.9f, d1, z1, 2f);
            LBlock("GalleryFloor", mTile, s, Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0.01f, 0.05f, z0, z1, 2f);
            LBlock("GalleryRoof", mStoneDark, s, Mathf.Min(x0, x1) - (west ? 0.2f : 0f), Mathf.Max(x0, x1) + (west ? 0f : 0.2f), h, h + 0.4f, z0, z1, 3f, true);
            LBlock("GalleryBeam", mBeam, s, west ? back1 : x0, west ? x1 : back0, h - 0.3f, h, z0, z1, 2f);   // stops at the back wall
            LBlock("GalleryEave", mRedPaint, s, west ? edge - 0.05f : edge - 0.25f, west ? edge + 0.25f : edge + 0.05f, h, h + 0.55f, z0, z1, 2f);
            for (float z = z0 + 1.6f; z < z1 - 1f; z += 3.6f)
            {
                var at = new Vector3(edge + (west ? -0.4f : 0.4f), 0f, z);
                Round("GalleryColumn", mStone, s, at, 0.28f, h - 0.3f, 12, 1.5f);
                LBlock("GalleryCap", mGold, s, at.x - 0.36f, at.x + 0.36f, h - 0.55f, h - 0.3f, z - 0.36f, z + 0.36f, 1f);
            }
            // murals on the back wall; the fourth one on the west side has been chiselled away
            float face = west ? back1 + 0.05f : back0 - 0.05f;   // just off the dado
            int idx = 0;
            for (float z = z0 + 3f; z < z1 - 2f; z += 4.6f, idx++)
            {
                if (z > d0 - 1.8f && z < d1 + 1.8f) continue;
                bool chiselled = west && idx == 3;
                var m = Piece(chiselled ? "ChiselledMural" : "Mural", Meshes.Quad(3.4f, 2.2f, 0f), Unlit(PalaceTex.Mural(idx + (west ? 0 : 20), chiselled), Dim(Color.white), 2001), s);
                m.transform.position = new Vector3(face, 2.0f, z);
                m.transform.rotation = Quaternion.Euler(0, west ? -90f : 90f, 0);
                if (chiselled)
                    AddAct("Look at the mural", new Vector3(edge - (west ? 1.2f : -1.2f), 0f, z), 2.2f,
                        () => ShowLook("One panel of the mural has been chiselled away. Only a few painted feathers are left at its edge."));
            }
            Torch(live, new Vector3(face + (west ? 0.35f : -0.35f), 2.8f, 60f), 7f, 0.32f, 0f);
            Torch(live, new Vector3(face + (west ? 0.35f : -0.35f), 2.8f, 78f), 7f, 0.32f, 0f);
        }

        void GalleryNorth(Transform s, Transform live)
        {
            const float z0 = 80f, z1 = 84f, h = 4.4f;
            // the back wall with the doorway to the gardens (x -2..2)
            LBlock("GalleryBackN", mPlaster, s, -24f, -2f, 0f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("GalleryBackN", mPlaster, s, 2f, 24f, 0f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("GalleryBackN", mPlaster, s, -2f, 2f, 3.4f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("GalleryDoorFrame", mGold, s, -2.2f, 2.2f, 3.4f, 3.6f, z1 - 0.45f, z1 + 0.05f, 1f);
            LBlock("GalleryDadoN", mRedPaint, s, -20f, -2f, 0f, 0.9f, z1 - 0.43f, z1 - 0.4f, 2f);   // broken at the garden doorway (it ran across it)
            LBlock("GalleryDadoN", mRedPaint, s, 2f, 20f, 0f, 0.9f, z1 - 0.43f, z1 - 0.4f, 2f);
            LBlock("GalleryFloorN", mTile, s, -20f, 20f, 0.01f, 0.05f, z0, z1, 2f);
            LBlock("GalleryRoofN", mStoneDark, s, -24f, 24f, h, h + 0.4f, z0 - 0.2f, z1, 3f, true);
            LBlock("GalleryBeamN", mBeam, s, -20f, 20f, h - 0.3f, h, z0, z1 - 0.4f, 2f);   // stops at the back wall (its end showed through the wall's garden face)
            LBlock("GalleryEaveN", mRedPaint, s, -24f, 24f, h, h + 0.55f, z0 - 0.25f, z0 + 0.05f, 2f);
            for (float x = -18f; x <= 18.1f; x += 3.6f)
            {
                if (Mathf.Abs(x) < 1f) continue;
                var at = new Vector3(x, 0f, z0 + 0.4f);
                Round("GalleryColumn", mStone, s, at, 0.28f, h - 0.3f, 12, 1.5f);
                LBlock("GalleryCap", mGold, s, x - 0.36f, x + 0.36f, h - 0.55f, h - 0.3f, at.z - 0.36f, at.z + 0.36f, 1f);
            }
            for (int k = 0; k < 6; k++)
            {
                float x = -18f + k * 7.2f;
                if (Mathf.Abs(x) < 3f) continue;
                var m = Piece("Mural", Meshes.Quad(3.4f, 2.2f, 0f), Unlit(PalaceTex.Mural(40 + k, false), Dim(Color.white), 2001), s);
                m.transform.position = new Vector3(x, 2.0f, z1 - 0.45f);   // above the dado and just off the wall (they flickered together)
            }
        }

        // ---------- the council chamber inside: two rings of stone seats, a brazier, a map table ----------

        void CouncilInside(Transform s, Transform live)
        {
            var c = CouncilC;
            var floor = Piece("CouncilFloor", Meshes.Disc(CouncilR - 0.4f, 32, 2f), mTile, s);
            floor.transform.position = c + new Vector3(0, 0.03f, 0);
            var ceil = Piece("CouncilCeiling", Meshes.Disc(CouncilR - 0.4f, 32, 2f), mBeam, s);
            ceil.transform.position = c + new Vector3(0, CouncilH - 0.02f, 0); ceil.transform.rotation = Quaternion.Euler(180f, 0, 0);
            // the seats: two tiers in a ring, open toward the door
            for (int tier = 0; tier < 2; tier++)
            {
                float r = tier == 0 ? 5.4f : 6.4f, sh = tier == 0 ? 0.45f : 0.9f;
                const int n = 20;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / n;
                    if (a < 0.55f || a > Mathf.PI * 2f - 0.55f) continue;   // the gap at the door
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    RotBlock("CouncilSeat", tier == 0 ? mStone : mStoneDark, s, c + dir * r, 90f - a * Mathf.Rad2Deg, 2f * r * Mathf.Sin(Mathf.PI / n) + 0.05f, 0f, sh, 0.9f, true);
                    if (tier == 0 && i % 3 == 0) AddSeat(c + dir * r + new Vector3(0, sh, 0), Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg);
                }
            }
            // the seat of the Great Chief, opposite the door
            var chief = c + new Vector3(-4.2f, 0f, 0f);
            Block("ChiefDais", mStoneDark, s, chief.x - 0.9f, chief.x + 0.7f, 0f, 0.5f, chief.z - 1.1f, chief.z + 1.1f, 1f);
            Block("ChiefSeat", mGold, s, chief.x - 0.5f, chief.x + 0.5f, 0.5f, 1.0f, chief.z - 0.6f, chief.z + 0.6f, 1f);
            Block("ChiefBack", mJadePaint, s, chief.x - 0.7f, chief.x - 0.5f, 0.5f, 2.8f, chief.z - 0.8f, chief.z + 0.8f, 1f);
            // the central brazier and a map table beside it
            Brazier(live, c + new Vector3(0f, 0f, 0f), 0.8f);
            var table = c + new Vector3(2.6f, 0f, 0f);
            Block("MapTable", mWood, s, table.x - 0.9f, table.x + 0.9f, 0f, 0.85f, table.z - 1.3f, table.z + 1.3f, 1f);
            var map = Piece("MapTableTop", Meshes.FlatQuad(1.7f, 2.5f), Unlit(PalaceTex.MapTable(), Dim(Color.white), 2002), s);
            map.transform.position = table + new Vector3(0, 0.87f, 0);
            AddAct("Look at the map table", table + new Vector3(1.4f, 0f, 0f), 1.8f, () => ShowLook("A map of the Jade Canopy, the Saltreed Coast and the Maizecrown highlands, weighted with jade stones."));
            for (int k = 0; k < 4; k++)
            {
                float a = 0.9f + k * 1.5f;
                Torch(live, c + new Vector3(Mathf.Cos(a) * (CouncilR - 0.8f), 3.2f, Mathf.Sin(a) * (CouncilR - 0.8f)), 7f, 0.32f, 0f);
            }
        }

        // ---------- the house of birds: an open cage court x 24..45, z 56..83, with trees and birds ----------

        readonly List<Bird> cageBirds = new List<Bird>();
        static readonly Vector3 CageC = new Vector3(34.6f, 0f, 69.5f);

        void HouseOfBirds(Transform s, Transform live)
        {
            const float x0 = 24f, x1 = 45.4f, z0 = 56f, z1 = 83f, h = 9f;
            LBlock("CageFloor", mGrass, s, x0, x1, 0.01f, 0.04f, z0, z1, 4f);
            var post = Lit(null, C(60, 44, 34));
            var mesh = Unlit(PalaceTex.Lattice(), new Color(0.2f, 0.16f, 0.12f, 0.9f), 2440);
            // posts and the lattice: on the open sides (south and north) and over the top
            for (float x = x0 + 1f; x < x1; x += 3f)
            {
                LBlock("CagePost", post, s, x - 0.12f, x + 0.12f, 0f, h, z0 - 0.12f, z0 + 0.12f, 1f, true);
                LBlock("CagePost", post, s, x - 0.12f, x + 0.12f, 0f, h, z1 - 0.12f, z1 + 0.12f, 1f, true);
            }
            for (float z = z0; z <= z1 + 0.1f; z += 3f)
                LBlock("CageRib", post, s, x0, x1, h - 0.12f, h, z - 0.1f, z + 0.1f, 1f);
            var south = Piece("CageMesh", Meshes.Quad(x1 - x0, h, 0f), mesh, s);
            south.transform.position = new Vector3((x0 + x1) * 0.5f, 0f, z0);
            var north = Piece("CageMesh", Meshes.Quad(x1 - x0, h, 0f), mesh, s);
            north.transform.position = new Vector3((x0 + x1) * 0.5f, 0f, z1); north.transform.rotation = Quaternion.Euler(0, 180f, 0);
            var roof = Piece("CageMeshTop", Meshes.FlatQuad(x1 - x0, z1 - z0), mesh, s);
            roof.transform.position = new Vector3((x0 + x1) * 0.5f, h, (z0 + z1) * 0.5f);
            Barrier(x0, x1, 0f, 3f, z0 - 0.2f, z0 + 0.2f);
            Barrier(x0, x1, 0f, 3f, z1 - 0.2f, z1 + 0.2f);
            // trees, perches and a little pond
            for (int k = 0; k < 5; k++)
            {
                var t = new Vector3(x0 + 4f + k * 4.2f, 0f, k % 2 == 0 ? 62f : 77f);
                Round("BirdTreeTrunk", mBark, s, t, 0.3f, 4.6f, 10, 1.5f);
                for (int j = 0; j < 3; j++)
                {
                    var crown = Piece("BirdTreeCrown", Meshes.Rock(1.9f - j * 0.4f, 500 + k * 7 + j, 0.35f), mLeaves, s);
                    crown.transform.position = t + new Vector3(Random.Range(-0.4f, 0.4f), 4.4f + j * 1.1f, Random.Range(-0.4f, 0.4f));
                }
                LBlock("Perch", mWood, s, t.x - 1.6f, t.x + 1.6f, 2.8f, 2.92f, t.z - 0.06f, t.z + 0.06f, 1f);
            }
            var pond = Piece("BirdPond", Meshes.Disc(2.6f, 24, 1f), mPool, s);
            pond.transform.position = CageC + new Vector3(2f, 0.16f, 0f);
            Round("BirdPondRim", mStone, s, CageC + new Vector3(2f, 0f, 0f), 2.8f, 0.14f, 24, 1f, false);
            for (int k = 0; k < 4; k++) Plant(live, CageC + new Vector3(-6f + k * 4f, 0f, (k % 2 == 0 ? -4f : 4.5f)), 1.1f, 70 + k);
            // the birds: bright little flyers looping round inside the cage
            Color[] plumes = { C(40, 170, 120), C(220, 60, 50), C(250, 190, 40), C(60, 120, 220), C(230, 110, 40), C(40, 170, 120), C(220, 60, 50), C(250, 190, 40) };
            cageBirds.Clear();
            for (int i = 0; i < plumes.Length; i++)
            {
                var bm = Lit(null, plumes[i]);
                var b = new Bird { radius = Random.Range(3f, 8f), height = Random.Range(3.5f, 7.5f), speed = Random.Range(0.5f, 0.9f) * (i % 2 == 0 ? 1 : -1), angle = Random.value * 6.3f, flap = Random.value * 6f };
                b.root = new GameObject("CageBird").transform; b.root.SetParent(live, false);
                b.l = Piece("WingL", Meshes.Wing(-1), bm, b.root).transform;
                b.r = Piece("WingR", Meshes.Wing(1), bm, b.root).transform;
                b.root.localScale = Vector3.one * 0.32f;
                cageBirds.Add(b);
            }
        }

        // ---------- the kitchens and stores: the south-west yard ----------

        void KitchenYard(Transform s, Transform live)
        {
            // the storehouse along the west wall, with a doorway you can't enter
            LBlock("Storehouse", mOchre, s, PX0 + 0.6f, PX0 + 8f, 0f, 4.2f, PZ0 + 1.5f, PZ0 + 15f, 3f, true);
            LBlock("StoreRoof", mWood, s, PX0 + 0.5f, PX0 + 8.4f, 4.2f, 4.5f, PZ0 + 1.3f, PZ0 + 15.2f, 2f);
            LBlock("StoreDoor", mDarkDoor, s, PX0 + 8f, PX0 + 8.08f, 0f, 2.6f, PZ0 + 7f, PZ0 + 9f, 1f);
            // bread ovens: domes on round bases
            for (int k = 0; k < 2; k++)
            {
                var o = new Vector3(-30f + k * 5f, 0f, PZ0 + 4f);
                Round("OvenBase", mStoneDark, s, o, 1.3f, 0.5f, 16, 1f);
                var dome = Piece("OvenDome", Meshes.Rock(1.25f, 800 + k, 0.05f), mOchre, s);
                dome.transform.position = o + new Vector3(0, 0.5f, 0); dome.transform.localScale = new Vector3(1f, 0.8f, 1f);
                LBlock("OvenMouth", Lit(null, C(30, 20, 16)), s, o.x - 0.35f, o.x + 0.35f, 0.5f, 1.05f, o.z + 1.1f, o.z + 1.2f, 1f);
            }
            // jars, sacks of maize and a woodpile
            var clay = Lit(CityTex.Plaster(), C(190, 110, 70));
            for (int k = 0; k < 9; k++)
            {
                var j = new Vector3(PX0 + 9.5f + (k % 3) * 0.9f, 0f, PZ0 + 11f + (k / 3) * 0.9f);
                Round("Jar", clay, s, j, 0.35f + (k % 2) * 0.08f, 0.8f + (k % 3) * 0.15f, 10, 1f, k % 3 == 0);
            }
            var sack = Lit(CityTex.Cloth(), C(214, 196, 150));
            for (int k = 0; k < 5; k++)
            {
                var b = Piece("Sack", Meshes.Rock(0.45f, 820 + k, 0.08f), sack, s);
                b.transform.position = new Vector3(-20f + k * 0.85f, 0.35f, PZ0 + 2f); b.transform.localScale = new Vector3(1f, 0.8f, 0.9f);
            }
            for (int k = 0; k < 6; k++)
                LBlock("Log", mBark, s, -16f, -13f, k * 0.22f % 0.66f, k * 0.22f % 0.66f + 0.2f, PZ0 + 1.6f + (k / 3) * 0.24f + (k % 3) * 0.24f, PZ0 + 1.8f + (k / 3) * 0.24f + (k % 3) * 0.24f, 1f);
            // a drying rack with strings of red chillies
            LBlock("RackPost", mWood, s, -28f, -27.85f, 0f, 2.2f, 48f, 48.15f, 1f, true);
            LBlock("RackPost", mWood, s, -22f, -21.85f, 0f, 2.2f, 48f, 48.15f, 1f, true);
            LBlock("RackBar", mWood, s, -28f, -21.85f, 2.1f, 2.2f, 48.02f, 48.13f, 1f);
            var chilli = Lit(null, C(190, 40, 30));
            for (int k = 0; k < 10; k++)
            {
                float x = -27.6f + k * 0.6f;
                LBlock("Chillies", chilli, s, x - 0.06f, x + 0.06f, 1.1f, 2.1f, 48.02f, 48.13f, 1f);
            }
            // a well
            Round("Well", mStone, s, new Vector3(-18f, 0f, 44f), 1f, 0.8f, 16, 1f);
            var well = Piece("WellWater", Meshes.Disc(0.82f, 16, 1f), mPool, s);
            well.transform.position = new Vector3(-18f, 0.6f, 44f);
            Torch(live, new Vector3(PX0 + 8.35f, 2.8f, PZ0 + 6f), 8f, 0.34f, 0f);
        }

        // ---------- the guard yard: the south-east yard ----------

        void GuardYard(Transform s, Transform live)
        {
            LBlock("Barracks", mOchre, s, PX1 - 9f, PX1 - 0.6f, 0f, 4.4f, PZ0 + 1.5f, PZ0 + 16f, 3f, true);
            LBlock("BarracksRoof", mRedPaint, s, PX1 - 9.4f, PX1 - 0.5f, 4.4f, 4.7f, PZ0 + 1.3f, PZ0 + 16.2f, 2f);
            LBlock("BarracksDoor", mDarkDoor, s, PX1 - 9.08f, PX1 - 9f, 0f, 2.6f, PZ0 + 7f, PZ0 + 9f, 1f);
            // training posts with crossbars, and straw targets
            for (int k = 0; k < 3; k++)
            {
                var p = new Vector3(20f + k * 4f, 0f, 44f);
                Round("TrainingPost", mWood, s, p, 0.18f, 1.9f, 10, 1f);
                LBlock("TrainingArm", mWood, s, p.x - 0.6f, p.x + 0.6f, 1.4f, 1.5f, p.z - 0.06f, p.z + 0.06f, 1f);
            }
            var straw = Lit(CityTex.Wood(), C(220, 190, 110));
            for (int k = 0; k < 2; k++)
            {
                var t = new Vector3(22f + k * 6f, 0f, 51f);
                Round("TargetStand", mWood, s, t, 0.1f, 1.2f, 8, 1f);
                var face = Piece("Target", Meshes.Disc(0.7f, 20, 1f), straw, s);
                face.transform.position = t + new Vector3(0, 1.5f, 0); face.transform.rotation = Quaternion.Euler(-90f, 0, 0);
                var ring = Piece("TargetRing", Meshes.Disc(0.25f, 16, 1f), mRedPaint, s);
                ring.transform.position = t + new Vector3(0, 1.5f, -0.02f); ring.transform.rotation = Quaternion.Euler(-90f, 0, 0);
            }
            // a weapon rack and shields against the barracks
            LBlock("WeaponRack", mWood, s, PX1 - 9.6f, PX1 - 9.1f, 0f, 1.8f, PZ0 + 10f, PZ0 + 14f, 1f, true);
            for (int k = 0; k < 6; k++)
            {
                float z = PZ0 + 10.3f + k * 0.62f;
                LBlock("Spear", mBark, s, PX1 - 9.75f, PX1 - 9.68f, 0.1f, 2.6f, z - 0.03f, z + 0.03f, 1f);
            }
            for (int k = 0; k < 3; k++)
            {
                var sh = Piece("Shield", Meshes.Disc(0.5f, 16, 1f), k % 2 == 0 ? mRedPaint : mJadePaint, s);
                sh.transform.position = new Vector3(PX1 - 9.12f, 2.6f, PZ0 + 3.5f + k * 1.3f); sh.transform.rotation = Quaternion.Euler(0, 0, 90f);
            }
            Torch(live, new Vector3(PX1 - 9.35f, 2.8f, PZ0 + 6f), 8f, 0.34f, 0f);
        }

        // ---------- the royal gardens: two terraces, a stream with falls, pools, a pavilion ----------

        const float GardenZ0 = 84f, TerraceZ = 93f, TerraceY = 1.2f;

        void Gardens(Transform s, Transform live)
        {
            float gx0 = PX0 + WallT * 0.5f, gx1 = 24f;
            LBlock("GardenLawn", mGrass, s, gx0, gx1, 0.01f, 0.04f, GardenZ0, TerraceZ, 4f);
            // the upper terrace, with a stone face and a broad stair in the middle
            LBlock("UpperTerrace", mStone, s, gx0, gx1, 0f, TerraceY, TerraceZ, PZ1 - WallT * 0.5f, 3f, true);
            LBlock("UpperLawn", mGrass, s, gx0, gx1, TerraceY, TerraceY + 0.03f, TerraceZ + 0.6f, PZ1 - WallT * 0.5f, 4f);
            LBlock("TerraceEdge", mPaving, s, gx0, gx1, TerraceY, TerraceY + 0.04f, TerraceZ, TerraceZ + 0.6f, 2f);
            LBlock("TerraceFret", mFrieze, s, gx0, gx1, 0.3f, 0.9f, TerraceZ - 0.04f, TerraceZ, 0.7f);
            for (int i = 0; i < 6; i++)
            {
                float y = (i + 1) * TerraceY / 6f, z = TerraceZ - (6 - i) * 0.32f;
                LBlock("GardenStep", mStone, s, -5f, 5f, 0f, y, z, z + 0.32f, 1f, true);
            }
            // a paved path from the gallery door to the stair and across the upper terrace
            LBlock("GardenPath", mPaving, s, -2.2f, 2.2f, 0.02f, 0.05f, GardenZ0, TerraceZ - 1.9f, 2f);
            LBlock("UpperPath", mPaving, s, gx0 + 3f, gx1 - 1f, TerraceY + 0.03f, TerraceY + 0.06f, 96.6f, 98.4f, 2f);

            // the stream: a channel along the upper terrace from the north-west, a fall, and the lower pool
            LBlock("ChannelBed", mJadePaint, s, -40f, -18.6f, TerraceY - 0.2f, TerraceY - 0.15f, 100f, 101.6f, 2f);
            LBlock("ChannelKerb", mStone, s, -40f, -18.6f, TerraceY, TerraceY + 0.25f, 99.8f, 100f, 1f, true);
            LBlock("ChannelKerb", mStone, s, -40f, -18.6f, TerraceY, TerraceY + 0.25f, 101.6f, 101.8f, 1f, true);
            var channel = Piece("Channel", Meshes.FlatQuad(21.4f, 1.6f), mPool, s);
            channel.transform.position = new Vector3(-29.3f, TerraceY - 0.04f, 100.8f);
            LBlock("ChannelTurn", mJadePaint, s, -20.4f, -18.6f, TerraceY - 0.2f, TerraceY - 0.15f, TerraceZ, 100f, 2f);
            LBlock("ChannelKerb", mStone, s, -20.6f, -20.4f, TerraceY, TerraceY + 0.25f, TerraceZ, 99.8f, 1f, true);
            LBlock("ChannelKerb", mStone, s, -18.6f, -18.4f, TerraceY, TerraceY + 0.25f, TerraceZ, 101.8f, 1f, true);
            var turn = Piece("ChannelTurnWater", Meshes.FlatQuad(1.8f, 7f), mPool, s);
            turn.transform.position = new Vector3(-19.5f, TerraceY - 0.04f, 96.5f);
            var fall = Piece("Fall", Meshes.Quad(1.6f, TerraceY + 0.1f, 0f), Unlit(Soft, new Color(0.85f, 0.95f, 1f, 0.55f), 2503), s);
            fall.transform.position = new Vector3(-19.5f, 0.3f, TerraceZ - 0.05f); fall.transform.rotation = Quaternion.Euler(0, 180f, 0);
            flames.Add(Piece("FallMist", Meshes.Quad(2.4f, 1.4f, 0f), Unlit(Soft, new Color(0.9f, 0.97f, 1f, 0.25f), 2950), live).transform);
            flames[flames.Count - 1].position = new Vector3(-19.5f, 0.3f, TerraceZ - 0.8f);
            GardenPool(s, -26f, -12f, 86.5f, 92.7f);   // the fall drops into this one
            GardenPool(s, 7f, 19f, 85.5f, 90.5f);

            // the pavilion on the upper terrace: a platform, four columns, a stepped roof and a bench
            var pv = new Vector3(12f, TerraceY, 99f);
            LBlock("PavilionFloor", mTile, s, pv.x - 3.2f, pv.x + 3.2f, pv.y, pv.y + 0.25f, pv.z - 2.8f, pv.z + 2.8f, 1f, true);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(pv.x + (i % 2 == 0 ? -2.7f : 2.7f), pv.y + 0.25f, pv.z + (i < 2 ? -2.3f : 2.3f));
                Round("PavilionColumn", mJadePaint, s, at, 0.2f, 2.9f, 10, 1f);
            }
            LBlock("PavilionRoof", mRedPaint, s, pv.x - 3.5f, pv.x + 3.5f, pv.y + 3.15f, pv.y + 3.45f, pv.z - 3.1f, pv.z + 3.1f, 2f);
            LBlock("PavilionRoof2", mGold, s, pv.x - 2.2f, pv.x + 2.2f, pv.y + 3.45f, pv.y + 3.8f, pv.z - 1.9f, pv.z + 1.9f, 2f);
            LBlock("PavilionRoof3", mRedPaint, s, pv.x - 1f, pv.x + 1f, pv.y + 3.8f, pv.y + 4.3f, pv.z - 0.8f, pv.z + 0.8f, 1f);
            LBlock("PavilionBench", mWood, s, pv.x - 1.6f, pv.x + 1.6f, pv.y + 0.25f, pv.y + 0.7f, pv.z + 1.4f, pv.z + 1.9f, 1f, true);
            AddSeat(new Vector3(pv.x - 0.7f, pv.y + 0.7f, pv.z + 1.65f), 180f);
            AddSeat(new Vector3(pv.x + 0.7f, pv.y + 0.7f, pv.z + 1.65f), 180f);

            // hedges, flower beds and fruit trees
            LBlock("Hedge", mHedge, s, gx0 + 1f, -5.6f, 0f, 0.9f, GardenZ0 + 0.6f, GardenZ0 + 1.3f, 2f, false);   // no collider: the owner walks through it
            LBlock("Hedge", mHedge, s, 5.6f, gx1 - 1f, 0f, 0.9f, GardenZ0 + 0.6f, GardenZ0 + 1.3f, 2f, false);
            var bloom = new[] { C(230, 80, 90), C(250, 190, 60), C(240, 140, 50), C(200, 90, 180) };
            for (int k = 0; k < 14; k++)
            {
                float x = gx0 + 3f + k * 4.9f;
                if ((x > -6f && x < 6f) || (x > -22.2f && x < -16.8f)) continue;   // the stair and the stream's turn
                if (x > gx1 - 1f) break;
                var bed = new Vector3(x, TerraceY, 94.4f);
                LBlock("FlowerBed", mDirt, s, bed.x - 1.3f, bed.x + 1.3f, bed.y, bed.y + 0.15f, bed.z - 0.5f, bed.z + 0.5f, 1f);
                var fl = Lit(null, bloom[k % bloom.Length]);
                for (int j = 0; j < 5; j++)
                {
                    var f = Piece("Flower", Meshes.Rock(0.2f, 900 + k * 5 + j, 0.2f), fl, s);
                    f.transform.position = bed + new Vector3(-1f + j * 0.5f, 0.3f, (j % 2) * 0.3f - 0.15f);
                }
            }
            var trees = new[] { new Vector3(-40f, 0f, 88f), new Vector3(-32f, 0f, 87.5f), new Vector3(-8.5f, 0f, 88.5f), new Vector3(21.5f, 0f, 88f),
                                new Vector3(-10f, TerraceY, 102.6f), new Vector3(20.5f, TerraceY, 100f) };   // the one in the North Gate (2, 102.6) removed, owner 20 Dec
            for (int k = 0; k < trees.Length; k++)
            {
                var t = trees[k];
                Round("FruitTrunk", mBark, s, t, 0.24f, 2.6f, 10, 1.5f);
                for (int j = 0; j < 3; j++)
                {
                    var crown = Piece("FruitCrown", Meshes.Rock(1.4f - j * 0.25f, 600 + k * 5 + j, 0.3f), mLeaves, s);
                    crown.transform.position = t + new Vector3(Random.Range(-0.5f, 0.5f), 2.6f + j * 0.8f, Random.Range(-0.5f, 0.5f));
                }
            }
            for (int k = 0; k < 6; k++) Plant(live, new Vector3(gx0 + 2f + k * 3.1f, TerraceY, 102.3f), 1.0f, 110 + k);
            Torch(live, new Vector3(-2.4f, 2.4f, GardenZ0 + 0.7f), 7f, 0.3f, 0f);
            Torch(live, new Vector3(2.4f, 2.4f, GardenZ0 + 0.7f), 7f, 0.3f, 0f);
        }

        void GardenPool(Transform s, float x0, float x1, float z0, float z1)
        {
            LBlock("GardenPoolKerb", mStone, s, x0, x1, 0f, 0.4f, z0, z0 + 0.35f, 1f, true);
            LBlock("GardenPoolKerb", mStone, s, x0, x1, 0f, 0.4f, z1 - 0.35f, z1, 1f, true);
            LBlock("GardenPoolKerb", mStone, s, x0, x0 + 0.35f, 0f, 0.4f, z0, z1, 1f, true);
            LBlock("GardenPoolKerb", mStone, s, x1 - 0.35f, x1, 0f, 0.4f, z0, z1, 1f, true);
            LBlock("GardenPoolBed", mJadePaint, s, x0 + 0.35f, x1 - 0.35f, 0.03f, 0.05f, z0 + 0.35f, z1 - 0.35f, 2f);
            var w = Piece("GardenPoolWater", Meshes.FlatQuad(x1 - x0 - 0.7f, z1 - z0 - 0.7f), mPool, s);
            w.transform.position = new Vector3((x0 + x1) * 0.5f, 0.32f, (z0 + z1) * 0.5f);
            for (int k = 0; k < 3; k++)
            {
                var lily = Piece("Lily", Meshes.Disc(0.4f, 10, 1f), Lit(null, C(70, 140, 70)), s);
                lily.transform.position = new Vector3(x0 + 1.5f + k * (x1 - x0 - 3f) / 2f, 0.34f, (z0 + z1) * 0.5f + (k - 1) * 0.9f);
            }
        }

        // ---------- Tezca's room: grand but messy (contents and lines approved by the owner, 20 Dec) ----------

        Transform huitzi; Vector3 huitziHome;

        /// <summary>True inside Tezca's room (for his room lines).</summary>
        static bool InTezcaRoom(Vector3 p) { return p.x > TRx0 && p.x < TRx1 && p.z > TRz0 && p.z < TRz1 && p.y < 3f; }

        void LookAt(string label, Vector3 at, string text) { AddAct(label, at, 1.0f, () => ShowLook(text)); }

        void TezcaRoom(Transform s, Transform live)
        {
            var floorWood = Lit(CityTex.Wood(), C(170, 122, 84));
            LBlock("TRFloor", floorWood, s, TRx0, TRx1, 0.01f, 0.04f, TRz0, TRz1, 1.5f);
            LBlock("TRCeiling", mBeam, s, TRx0, TRx1, TRh - 0.2f, TRh, TRz0, TRz1, 2f);
            for (int i = 0; i < 4; i++)
            {
                float z = TRz0 + 1.3f + i * 2.5f;
                LBlock("TRBeam", mWood, s, TRx0, TRx1, TRh - 0.5f, TRh - 0.2f, z - 0.14f, z + 0.14f, 1f);
            }
            // a red dado round the walls (broken at the door and the window)
            LBlock("TRDado", mRedPaint, s, TRx0, TRx0 + 0.03f, 0.04f, 0.9f, TRz0, 88.7f, 2f);
            LBlock("TRDado", mRedPaint, s, TRx0, TRx0 + 0.03f, 0.04f, 0.9f, 91.3f, TRz1, 2f);
            LBlock("TRDado", mRedPaint, s, TRx1 - 0.03f, TRx1, 0.04f, 0.9f, TRz0, TRz1, 2f);
            LBlock("TRDado", mRedPaint, s, TRx0, TRx1, 0.04f, 0.9f, TRz1 - 0.03f, TRz1, 2f);
            LBlock("TRDado", mRedPaint, s, TRx0, TRx1, 0.04f, 0.9f, TRz0, TRz0 + 0.03f, 2f);
            var jaguar = PalaceTex.Jaguar();
            var jaguarMat = Lit(jaguar, Color.white);
            var cream = Lit(CityTex.Cloth(), C(236, 224, 196));
            var leather = Lit(null, C(120, 78, 48));

            // the unmade bed, north-east, its jaguar blanket sliding off
            LBlock("Bed", mWood, s, 29.8f, 32.9f, 0f, 0.45f, 90.8f, 94.3f, 1f, true);
            LBlock("Mattress", cream, s, 29.9f, 32.8f, 0.45f, 0.62f, 90.9f, 94.2f, 1f);
            LBlock("Blanket", jaguarMat, s, 30.4f, 32.8f, 0.62f, 0.66f, 90.9f, 92.6f, 1f);
            var slide = Piece("BlanketSlide", Meshes.FlatQuad(0.7f, 1.6f), jaguarMat, s);
            slide.transform.position = new Vector3(30.05f, 0.33f, 91.7f); slide.transform.rotation = Quaternion.Euler(0f, 0f, 68f);
            var pillow = Piece("Pillow", Meshes.Rock(0.35f, 951, 0.05f), cream, s);
            pillow.transform.position = new Vector3(31.4f, 0.72f, 93.7f); pillow.transform.localScale = new Vector3(1.6f, 0.45f, 0.9f);
            AddSeat(new Vector3(31.3f, 0.62f, 91.1f), 180f);
            LookAt("Look at the bed", new Vector3(29.2f, 0f, 91.8f), "The blanket has slid half onto the floor. From the dent in the pillow, he sleeps the way he does everything: all at once and at full speed.");

            // Balam's cloak, hung like a banner over the bed, and the sun medallion on its hook
            LBlock("CloakRod", mGold, s, 30.1f, 32.6f, 4.45f, 4.55f, 94.25f, 94.37f, 1f);
            var cloak = Piece("JaguarCloak", Meshes.Quad(2.3f, 3.1f, 1f), Unlit(jaguar, Dim(Color.white), 2001), s);
            cloak.transform.position = new Vector3(31.35f, 4.45f, 94.36f);
            LookAt("Look at the cloak", new Vector3(29.3f, 0f, 93.7f), "Lord Balam's old ceremonial cloak, hung on the wall like a banner. Its hem would drag a full stride behind Tezca. He has hung it where it's the first thing he sees each morning.");
            LBlock("MedalHook", mWood, s, 28.25f, 28.35f, 3.3f, 3.4f, 94.2f, 94.4f, 1f);
            LBlock("MedalCord", Lit(null, C(150, 40, 30)), s, 28.28f, 28.32f, 2.85f, 3.32f, 94.33f, 94.36f, 1f);
            var medal = Piece("SunMedallion", Meshes.Disc(0.2f, 16, 1f), mGold, s);
            medal.transform.position = new Vector3(28.3f, 2.72f, 94.33f); medal.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            LookAt("Look at the sun medallion", new Vector3(27.8f, 0f, 93.8f), "A gold sun on a worn cord. On the back, in careful glyphs: \"Rising sun.\" The cord has been knotted and re-knotted where it broke.");

            // the desk under the obsidian mirror (south of the door), wax tablets, the mural sketch pinned above
            LBlock("Desk", mWood, s, TRx0, 25.6f, 0f, 0.8f, 84.8f, 87.8f, 1f, true);
            var wax = Lit(null, C(92, 96, 70));
            for (int i = 0; i < 3; i++)
                RotBlock("WaxTablet", wax, s, new Vector3(25.05f, 0.8f, 85.3f + i * 0.55f), 8f * (i - 1), 0.35f, 0f, 0.03f, 0.45f, false);
            var frame = Piece("MirrorFrame", Meshes.Disc(0.5f, 24, 1f), mGold, s);
            frame.transform.position = new Vector3(TRx0 + 0.02f, 1.95f, 86.3f); frame.transform.rotation = Quaternion.Euler(0f, 0f, -90f); frame.transform.localScale = new Vector3(1.35f, 1f, 1f);
            var mirror = Piece("ObsidianMirror", Meshes.Disc(0.44f, 24, 1f), RenderKit.Lit(null, C(12, 10, 14), 0.95f, 0.3f), s);
            mirror.transform.position = new Vector3(TRx0 + 0.04f, 1.95f, 86.3f); mirror.transform.rotation = Quaternion.Euler(0f, 0f, -90f); mirror.transform.localScale = new Vector3(1.35f, 1f, 1f);
            LookAt("Look at the mirror", new Vector3(26.3f, 0f, 86.4f), "A black mirror on a carved stand. Smudges on the glass at exactly the height of a fifteen-year-old practising a serious face.");
            LookAt("Look at the wax tablets", new Vector3(26.3f, 0f, 85.1f), "Speeches for a future ruler. \"People of Tonatitlan, I stand before you...\" is crossed out. So is \"Friends!\" So is \"Hello.\"");
            var sketch = Piece("MuralSketch", Meshes.Quad(0.9f, 0.62f, 0f), Unlit(PalaceTex.Sketch(), Dim(Color.white), 2002), s);
            sketch.transform.position = new Vector3(TRx0 + 0.03f, 1.0f, 87.35f); sketch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            LookAt("Look at the sketch", new Vector3(26.3f, 0f, 87.7f), "A drawing of the gallery mural, copied panel by panel. Where the chiselled-away panel should be, Tezca has drawn a question mark and three guesses, each crossed out.");
            // the basket of crumpled drafts (the unsent letter)
            Round("DraftBasket", Lit(CityTex.Wood(), C(214, 180, 110)), s, new Vector3(25.0f, 0f, 88.25f), 0.28f, 0.4f, 12, 1f, false);
            for (int i = 0; i < 4; i++)
            {
                var ball = Piece("Draft", Meshes.Rock(0.09f, 960 + i, 0.4f), cream, s);
                ball.transform.position = new Vector3(24.9f + (i % 2) * 0.16f, 0.42f + (i / 2) * 0.06f, 88.15f + (i % 3) * 0.09f);
            }
            LookAt("Look at the letter", new Vector3(25.9f, 0f, 89.0f), "\"Father. I turned the wheel. I know you told me not to. I'm sorry that I...\" It stops there. The basket beneath the desk is full of drafts that stop in the same place.");

            // the ballgame corner: a scuffed target on the south wall, a ball, hip pads
            var target = Piece("WallTarget", Meshes.Quad(1.3f, 1.3f, 0f), Unlit(PalaceTex.Target(), Dim(Color.white), 2002), s);
            target.transform.position = new Vector3(31.9f, 0.7f, TRz0 + 0.03f);
            var ballMat = Lit(null, C(40, 30, 26));
            var rubber = Piece("RubberBall", Meshes.Rock(0.15f, 970, 0.02f), ballMat, s);
            rubber.transform.position = new Vector3(31.5f, 0.15f, 85.4f);
            LBlock("HipPads", leather, s, 32.2f, 32.8f, 0.04f, 0.26f, 84.7f, 85.5f, 1f);
            LookAt("Look at the ballgame corner", new Vector3(31.2f, 0f, 86.3f), "A scuffed target is painted on the wall. Ball marks pepper the plaster around it, and none of them are in the middle.");

            // the window over the House of Birds, and Huitzi in her reed cage on the sill
            LBlock("WindowSill", mStone, s, 27.4f, 30.2f, 1.05f, 1.12f, 84f, 84.7f, 1f);
            var reeds = Unlit(PalaceTex.Lattice(), new Color(0.55f, 0.45f, 0.28f, 0.95f), 2445);
            Round("HummingbirdCage", reeds, s, new Vector3(28.9f, 1.12f, 84.45f), 0.2f, 0.42f, 12, 1f, false);
            Round("CageTop", Lit(CityTex.Wood(), C(200, 170, 110)), s, new Vector3(28.9f, 1.54f, 84.45f), 0.23f, 0.04f, 12, 1f, false);
            var bird = new GameObject("Huitzi").transform;
            bird.SetParent(live, false);
            huitziHome = new Vector3(28.9f, 1.36f, 84.45f);
            bird.localPosition = huitziHome;
            var body = Piece("HuitziBody", Meshes.Rock(0.045f, 980, 0.05f), Lit(null, C(40, 170, 110)), bird);
            body.transform.localScale = new Vector3(0.8f, 0.8f, 1.5f);
            var beak = Piece("HuitziBeak", Meshes.Box(0.008f, 0.008f, 0.07f, 1f), Lit(null, C(30, 24, 20)), bird);
            beak.transform.localPosition = new Vector3(0f, 0f, 0.09f);
            huitzi = bird;
            LookAt("Look at the hummingbird", new Vector3(28.9f, 0f, 85.4f), "A tiny hummingbird, green as jade, darts round its reed cage. A note on the cage reads: \"Feed at dawn. Tell her good morning. She likes that.\"");

            // sandals: by the door, under the desk, on the window ledge (the fourth is nowhere to be found)
            LBlock("Sandal", leather, s, 24.75f, 24.95f, 0.04f, 0.07f, 89.4f, 89.75f, 1f);
            RotBlock("Sandal", leather, s, new Vector3(25.95f, 0.04f, 86.1f), 30f, 0.2f, 0f, 0.03f, 0.35f, false);
            RotBlock("Sandal", leather, s, new Vector3(29.9f, 1.12f, 84.3f), 75f, 0.2f, 0f, 0.03f, 0.35f, false);
            LookAt("Look at the sandals", new Vector3(25.7f, 0f, 90.6f), "One sandal by the door. One under the desk. One on the window ledge, somehow. The fourth is nowhere to be found.");

            // the chest at the foot of the bed (it won't quite close), the cold cacao and half a tamale, the practice weapons
            LBlock("Chest", mWood, s, 30.0f, 32.2f, 0f, 0.62f, 89.7f, 90.5f, 1f, true);
            LBlock("ChestBand", mGold, s, 29.98f, 32.22f, 0.4f, 0.47f, 89.68f, 90.52f, 1f);
            RotBlock("ChestLid", mWood, s, new Vector3(31.1f, 0.62f, 90.1f), 0f, 2.2f, 0f, 0.06f, 0.82f, false).transform.rotation = Quaternion.Euler(-4f, 0f, 0f);
            Round("CacaoCup", Lit(CityTex.Plaster(), C(190, 110, 70)), s, new Vector3(30.5f, 0.69f, 90.1f), 0.07f, 0.1f, 10, 1f, false);
            var tamale = Piece("Tamale", Meshes.Rock(0.07f, 990, 0.1f), Lit(null, C(214, 180, 90)), s);
            tamale.transform.position = new Vector3(30.85f, 0.73f, 90.1f); tamale.transform.localScale = new Vector3(1.7f, 0.6f, 0.9f);
            LookAt("Look at the cacao and tamale", new Vector3(30.6f, 0f, 88.9f), "A cup of cacao, long gone cold, and half a tamale. He was clearly called away mid-bite. Probably by Ollin. Probably for something important.");
            var club = Piece("PracticeMacuahuitl", Meshes.Box(0.12f, 1.0f, 0.04f, 1f), mWood, s);
            club.transform.position = new Vector3(32.45f, 0f, 89.9f); club.transform.rotation = Quaternion.Euler(0f, 0f, 14f);
            var obsidian = Lit(null, C(20, 18, 22));
            for (int i = 0; i < 5; i++)
            {
                var tooth = Piece("Tooth", Meshes.Box(0.04f, 0.07f, 0.03f, 1f), obsidian, club.transform);
                tooth.transform.localPosition = new Vector3(-0.07f, 0.45f + i * 0.11f, 0f);
            }
            LBlock("Sling", leather, s, 31.6f, 32.1f, 0.68f, 0.69f, 89.8f, 89.86f, 1f);
            LookAt("Look at the practice weapons", new Vector3(32.2f, 0f, 88.9f), "A wooden macuahuitl, its edges chipped from practice, and a sling with a frayed strap. The chest underneath won't quite close.");

            // the rug by the bed, and the loose tile under its corner
            var rug = Piece("Rug", Meshes.FlatQuad(2.2f, 1.6f), BannerCloth(), s);
            rug.transform.position = new Vector3(28.5f, 0.045f, 92.0f);
            RotBlock("LooseTile", mTile, s, new Vector3(27.9f, 0.04f, 93.1f), 7f, 0.5f, 0f, 0.035f, 0.5f, false);
            LookAt("Look at the loose tile", new Vector3(27.5f, 0f, 92.4f), "One tile by the bed rocks when you step on it. Underneath: charcoal rubbings of the Sunwheel's glyphs, and a heavy copper seal stamped with the temple's sign. Now you know how he got in that night.");

            // light: a lamp on the desk and a torch by the bed
            Torch(live, new Vector3(25.1f, 1.05f, 87.4f), 5f, 0.22f);
            Torch(live, new Vector3(TRx1 - 0.35f, 2.8f, 89.2f), 7f, 0.3f, 0f);
        }

        // =====================================================================
        // dressing on the shell: glowing windows, carved reliefs, tower banners (owner-approved, 20 Dec)
        // =====================================================================

        const float PalaceBevel = 0.035f;

        /// <summary>While above 0 (the palace is being built), Block and LBlock make boxes with softened edges.</summary>
        float blockBevel;

        /// <summary>A plain box, or a bevelled one while blockBevel is set and the box is big enough to take it.</summary>
        Mesh BoxMesh(float w, float h, float d, float uv)
        {
            if (blockBevel > 0f && Mathf.Min(w, Mathf.Min(h, d)) > blockBevel * 4f) return Meshes.BevelBox(w, h, d, blockBevel, uv);
            return Meshes.Box(w, h, d, uv);
        }

        void PalaceDressing(Transform s, Transform live)
        {
            var reliefTex = PalaceTex.Relief();
            var relief = RenderKit.Lit(reliefTex, C(206, 190, 166), 0.12f);
            RenderKit.Bump(relief, CityTex.LoadNormal("stone_relief") ?? RenderKit.NormalFrom(reliefTex, 5f), 1.6f);   // the artist's version gets its normal map from the Graphics menu
            var glow = GlowMat();
            foreach (var c in new[] { new Vector3(PX0, 0f, PZ1), new Vector3(PX1, 0f, PZ1), new Vector3(PX0, 0f, PZ0), new Vector3(PX1, 0f, PZ0) })
            {
                bool lookout = c.x < 0f && c.z > 50f;
                float top = lookout ? 9f : 12f;
                const float h = 3f, o = 0.06f;
                // a carved band and two lit windows on every face; banners on the two faces turned to the precinct
                Block("TowerRelief", relief, s, c.x - h - o, c.x + h + o, 3.2f, 5f, c.z - h - o, c.z + h + o, 2.2f, false);
                for (int f = 0; f < 4; f++)
                {
                    var n = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.forward : Vector3.back;
                    var side = new Vector3(n.z, 0f, n.x);
                    for (int k = 0; k < (lookout ? 1 : 2); k++)
                    {
                        var at = c + n * (h + 0.04f) + new Vector3(0f, k == 0 ? 6.2f : 9.4f, 0f);
                        Block("TowerWindow", glow, s, at.x - Mathf.Abs(side.x) * 0.35f - Mathf.Abs(n.x) * 0.03f, at.x + Mathf.Abs(side.x) * 0.35f + Mathf.Abs(n.x) * 0.03f,
                            at.y, at.y + 1.2f, at.z - Mathf.Abs(side.z) * 0.35f - Mathf.Abs(n.z) * 0.03f, at.z + Mathf.Abs(side.z) * 0.35f + Mathf.Abs(n.z) * 0.03f, 1f, false);
                    }
                    bool inward = (n.x != 0f && Mathf.Sign(n.x) != Mathf.Sign(c.x)) || (n.z != 0f && (n.z > 0f) == (c.z < 70f));
                    if (inward && !(lookout && n.z < 0f)) TowerBanner(live, c + n * (h + 0.08f) + side * 1.8f + new Vector3(0f, top - 1.5f, 0f), n);   // beside the windows
                }
            }
            // the audience hall: lit windows on its outside, and a carved band along both long walls
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (AHx + 0.04f);
                for (int k = 0; k < 4; k++)
                {
                    float z = AHz0 + 3f + k * 4.2f;
                    Block("HallWindowOut", glow, s, Mathf.Min(x, x + side * 0.03f), Mathf.Max(x, x + side * 0.03f), 5.4f, 6.4f, z - 0.4f, z + 0.4f, 1f, false);
                }
                Block("HallRelief", relief, s, side < 0 ? -AHx - 0.07f : AHx, side < 0 ? -AHx : AHx + 0.07f, 2.4f, 4.0f, AHz0 + 1f, AHz1 - 1f, 2.2f, false);
            }
            // the north gate's jambs, carved
            foreach (var jx in new[] { -4.8f, 4.8f })
                Block("GateRelief", relief, s, jx - 0.66f, jx + 0.66f, 1.6f, 4.6f, PZ1 - 1.17f, PZ1 + 1.17f, 1.6f, false);
            // the royal wing: Balam's windows on the south face (Tezca's window is the open one), and a carved panel by his door
            for (int k = 0; k < 3; k++)
            {
                float x = 36f + k * 3.6f;
                Block("RoyalWindow", glow, s, x - 0.5f, x + 0.5f, 3.2f, 4.6f, 83.92f, 83.96f, 1f, false);
            }
            Block("RoyalRelief", relief, s, 23.86f, 23.92f, 1.4f, 3.0f, 84.6f, 88.0f, 2.2f, false);
            // the council drum: four small lit windows
            for (int k = 0; k < 4; k++)
            {
                float a = 0.8f + k * 1.55f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                RotBlock("CouncilWindow", glow, s, CouncilC + dir * (CouncilR + 0.03f), 90f - a * Mathf.Rad2Deg, 0.6f, 3.4f, 4.4f, 0.04f, false);
            }
        }

        /// <summary>A banner hanging from a tower face, swaying in the wind.</summary>
        void TowerBanner(Transform live, Vector3 top, Vector3 normal)
        {
            var holder = new GameObject("TowerBanner").transform;
            holder.SetParent(live, false);
            holder.position = top;
            holder.rotation = Quaternion.LookRotation(-normal);
            var b = Piece("Banner", Meshes.Quad(1.5f, 4f, 1f), BannerCloth(), holder);
            b.transform.localPosition = Vector3.zero;
            swayFlags.Add(b.transform);
        }

        // =====================================================================
        // palace life (owner-approved, 20 Dec): guards at posts day and night (torches after dark); by day servants
        // in the kitchens and sweeping the galleries, a gardener, a noble couple by the pool; fish in the pools,
        // fireflies in the gardens after dark, smoke from the kitchen ovens by day
        // =====================================================================

        class Fish { public Transform t; public Vector3 c; public float rx, rz, speed, phase; }
        readonly List<Fish> fish = new List<Fish>();
        readonly List<Vector3> smokers = new List<Vector3>();
        float smokeTimer;

        void PalaceLife(Transform live)
        {
            bool night = tod == Tod.Night;
            int q = Mathf.Clamp(Quality, 0, 2);
            var rng = new System.Random(20261221);
            var soldiers = Citizens.OfRole(CitizenRole.Soldier);
            // guards: the hall doors and Lord Balam's door always; the north gate from Medium; the lookout on High
            var posts = new List<Vector3> { new Vector3(-8.6f, 0f, AHz0 + 1.4f), new Vector3(8.6f, 0f, AHz0 + 1.4f),
                                            new Vector3(22.7f, TerraceY, 94.2f), new Vector3(22.7f, TerraceY, 99.8f) };
            if (q >= 1) { posts.Add(new Vector3(-3f, TerraceY, PZ1 - 1.8f)); posts.Add(new Vector3(3f, TerraceY, PZ1 - 1.8f)); }
            if (q >= 2) posts.Add(new Vector3(PX0 - 1f, 9f, PZ1 + 0.5f));
            for (int i = 0; i < posts.Count; i++)
            {
                var w = PalaceCitizen(live, soldiers[i % soldiers.Count], posts[i], rng);
                w.radius = posts[i].y > 5f ? 0.8f : 0.25f;
                if (night || tod == Tod.Dusk) Torch(live, posts[i] + new Vector3(posts[i].x > 0f ? -0.7f : 0.7f, 1.7f, 0.4f), 6f, 0.35f, posts[i].y);
            }
            if (!night)
            {
                // the kitchens: the rabbit family carries food from the stores to the ovens and the well; a xolo cook by the ovens
                var route = new[] { new Vector3(-37.2f, 0f, 44f), new Vector3(-30f, 0f, 43.5f), new Vector3(-24f, 0f, 46f), new Vector3(-19.5f, 0f, 42f) };
                var members = Citizens.Family("rabbit");
                Walker lead = null, prev = null;
                for (int i = 0; i < members.Count && i < (q == 0 ? 2 : 4); i++)
                {
                    var w = PalaceCitizen(live, members[i], route[0] + new Vector3(0f, 0f, -i * 0.9f), rng);
                    if (lead == null) { lead = w; w.route = route; w.leg = 1; w.speed = 0.7f; }
                    else { w.leader = prev; w.lag = members[i].child ? 0.8f : 1.0f; w.side = (i % 2 == 0 ? 1f : -1f) * 0.45f; }
                    prev = w;
                }
                var cook = PalaceCitizen(live, Citizens.Get("servant_xolo_woman"), new Vector3(-27.5f, 0f, 46f), rng);
                cook.radius = 1.6f;
                // a deer servant sweeping round the galleries
                var sweeper = PalaceCitizen(live, Citizens.Get("servant_deer_man"), new Vector3(-22f, 0f, 57f), rng);
                sweeper.route = new[] { new Vector3(-22f, 0f, 57f), new Vector3(-22f, 0f, 82f), new Vector3(22f, 0f, 82f), new Vector3(22f, 0f, 57f) };
                sweeper.leg = 1; sweeper.speed = 0.45f;
                // the gardener among the beds on the lawn
                var gardener = PalaceCitizen(live, Citizens.Get("farmer_deer"), new Vector3(-36f, 0f, 88f), rng);
                gardener.x0 = -43f; gardener.x1 = -28.5f; gardener.z0 = 84.8f; gardener.z1 = 91.6f; gardener.y = 0f; gardener.radius = -1f; gardener.speed = 0.4f;
                // the macaw nobles strolling along the west side of the pool, she a step behind him
                if (q >= 1)
                {
                    var lord = PalaceCitizen(live, Citizens.Get("nobleman_macaw"), new Vector3(-12f, 0f, 64f), rng);
                    lord.x0 = -15.4f; lord.x1 = -12f; lord.z0 = 60f; lord.z1 = 75f; lord.y = 0f; lord.radius = -1f; lord.speed = 0.4f;
                    var lady = PalaceCitizen(live, Citizens.Get("noblewoman_macaw"), new Vector3(-13f, 0f, 64f), rng);
                    lady.leader = lord; lady.lag = 1.1f; lady.side = 0.6f; lady.y = 0f;
                }
                // smoke from the two bread ovens
                smokers.Add(new Vector3(-30f, 1.6f, PZ0 + 4f)); smokers.Add(new Vector3(-25f, 1.6f, PZ0 + 4f));
            }
            // fish: orange, white and gold, circling under the surface of the court pool and the two garden pools
            var fishCols = new[] { new Color(1f, 0.5f, 0.15f, 0.95f), new Color(1f, 0.95f, 0.88f, 0.95f), new Color(1f, 0.78f, 0.25f, 0.95f) };
            var pools = new[] { new Vector4(0f, 67.5f, 7.6f, 5.2f), new Vector4(-19f, 89.6f, 6f, 2.4f), new Vector4(13f, 88f, 5f, 1.8f) };
            int perPool = q == 0 ? 2 : q == 1 ? 4 : 6;
            for (int p = 0; p < pools.Length; p++)
                for (int i = 0; i < (p == 0 ? perPool : perPool / 2 + 1); i++)
                {
                    var f = Piece("Fish", Meshes.FlatQuad(0.32f, 0.12f), Unlit(Soft, fishCols[(p + i) % fishCols.Length], 2450), live);
                    fish.Add(new Fish { t = f.transform, c = new Vector3(pools[p].x, p == 0 ? 0.22f : 0.18f, pools[p].y), rx = pools[p].z * (0.4f + 0.55f * (float)rng.NextDouble()),
                                        rz = pools[p].w * (0.4f + 0.55f * (float)rng.NextDouble()), speed = (0.15f + 0.2f * (float)rng.NextDouble()) * (i % 2 == 0 ? 1f : -1f), phase = (float)rng.NextDouble() * 6.3f });
                }
            // fireflies over the gardens at dusk and after dark
            if ((tod == Tod.Dusk || night) && !Settings.BatterySaver && mGlint != null)
                for (int i = 0; i < (q == 0 ? 8 : 20); i++)
                {
                    var m = NewMote(mGlint, new Color(0.85f, 1f, 0.45f, 1f), 0.2f, 0);
                    m.p = new Vector3(Random.Range(-42f, 20f), Random.Range(0.6f, 2.8f), Random.Range(85f, 92f));
                    if (Random.value < 0.4f) m.p = new Vector3(Random.Range(-42f, 20f), TerraceY + Random.Range(0.6f, 2.6f), Random.Range(94f, 102f));
                    m.seed = Random.value * 100f; m.life = 1e9f;
                    fireflies.Add(m);
                }
        }

        /// <summary>A townsperson who belongs to the palace district (hidden with it when you're far away).</summary>
        Walker PalaceCitizen(Transform live, Citizens.Type type, Vector3 at, System.Random rng)
        {
            if (citizenRoot == null) { citizenRoot = new GameObject("Citizens").transform; citizenRoot.SetParent(world.transform, false); }
            var w = AddCitizen(type, at, rng);
            w.t.SetParent(live, true);
            return w;
        }

        /// <summary>Fish swimming and oven smoke rising (called from UpdatePalace).</summary>
        void UpdatePalaceLife(float dt)
        {
            float t = Time.time;
            foreach (var f in fish)
            {
                if (f.t == null || !f.t.gameObject.activeInHierarchy) continue;
                float a = f.phase + t * f.speed;
                float wob = Mathf.Sin(t * 0.7f + f.phase * 3f) * 0.15f;
                f.t.position = f.c + new Vector3(Mathf.Cos(a) * f.rx * (1f + wob), 0f, Mathf.Sin(a) * f.rz * (1f - wob));
                var dir = new Vector3(-Mathf.Sin(a) * f.rx, 0f, Mathf.Cos(a) * f.rz) * Mathf.Sign(f.speed);
                if (dir.sqrMagnitude > 0.0001f) f.t.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f + Mathf.Sin(t * 6f + f.phase) * 12f, 0f);
            }
            if (smokers.Count == 0 || Settings.BatterySaver || mSoftAdd == null || player == null) return;
            if ((player.position - smokers[0]).sqrMagnitude > 70f * 70f) return;
            if ((smokeTimer -= dt) > 0f) return;
            smokeTimer = Random.Range(0.9f, 1.6f);
            foreach (var at in smokers)
                Spawn(mSoftAdd, new Color(0.78f, 0.75f, 0.72f, 0.3f), at + new Vector3(Random.Range(-0.2f, 0.2f), 0f, Random.Range(-0.2f, 0.2f)),
                      new Vector3(Random.Range(0.05f, 0.25f), 0.7f, Random.Range(-0.1f, 0.1f)), 1.0f, 4.5f, 1);
        }

        // =====================================================================
        // little helpers
        // =====================================================================

        /// <summary>A box w wide (along its local x), d deep, from y0 to y1, centred at "at" and turned yaw degrees.</summary>
        GameObject RotBlock(string name, Material mat, Transform parent, Vector3 at, float yaw, float w, float y0, float y1, float d, bool solid)
        {
            float h = y1 - y0;
            var go = Piece(name, Meshes.Box(w, h, d, 2f), mat, parent);
            go.transform.position = new Vector3(at.x, at.y + y0, at.z);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (solid)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, h * 0.5f, 0); bc.size = new Vector3(w, h, d);
            }
            return go;
        }

        Material glowMat;

        /// <summary>A window pane: dark glass by day, warm lamplight after dusk (bright enough for bloom).</summary>
        Material GlowMat()
        {
            if (glowMat != null) return glowMat;
            bool lit = tod == Tod.Night || tod == Tod.Dusk;
            glowMat = Unlit(null, lit ? new Color(1f, 0.72f, 0.36f, 1f) : C(36, 30, 28), 2000);
            return glowMat;
        }

        RectTransform lookCard; UnityEngine.UI.Text lookText; float lookUntil;

        /// <summary>A short narration card over the controls, for things you look at (fades after a few seconds).</summary>
        void ShowLook(string text)
        {
            if (lookCard == null)
            {
                var p = UI.Panel(hud, new Color32(23, 19, 16, 235), false, "LookCard");
                lookCard = p.rectTransform;
                UI.Place(lookCard, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(1180f, 150f));
                p.raycastTarget = false;
                UI.Outline(p, UI.GoldDeep, 2);
                lookText = UI.Text(lookCard, "", 28, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(lookText.rectTransform, 30, 12, 30, 12);
                lookText.raycastTarget = false;
            }
            lookText.text = text;
            lookCard.gameObject.SetActive(true);
            lookCard.SetAsLastSibling();
            lookUntil = Time.unscaledTime + 4f + text.Length * 0.035f;
        }

        /// <summary>The cage birds' flight and Huitzi's hovering (called from UpdateLife).</summary>
        void UpdatePalace(float dt)
        {
            if (lookCard != null && lookCard.gameObject.activeSelf && Time.unscaledTime > lookUntil) lookCard.gameObject.SetActive(false);
            UpdatePalaceLife(dt);
            UpdateCritters(dt);
            UpdateWaterGates(dt);
            UpdateBathSteam(dt);
            UpdateStageMusic(dt);
            UpdateNoctBell();
            UpdateMountainFacing();
            if (huitzi != null && huitzi.gameObject.activeInHierarchy)
            {
                float t = Time.time;
                huitzi.localPosition = huitziHome + new Vector3(Mathf.Sin(t * 1.7f) * 0.12f, Mathf.Sin(t * 5.3f) * 0.03f + Mathf.Sin(t * 0.9f) * 0.05f, Mathf.Cos(t * 1.3f) * 0.08f);
                huitzi.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 90f, 0f);
            }
            foreach (var b in cageBirds)
            {
                if (b.root == null || !b.root.gameObject.activeInHierarchy) continue;
                b.angle += b.speed * dt;
                b.flap += dt * 16f;
                var pos = CageC + new Vector3(Mathf.Cos(b.angle) * b.radius, b.height + Mathf.Sin(b.angle * 2.3f) * 0.8f, Mathf.Sin(b.angle) * b.radius * 1.4f);
                var tangent = new Vector3(-Mathf.Sin(b.angle), 0, Mathf.Cos(b.angle) * 1.4f) * Mathf.Sign(b.speed);
                b.root.position = pos;
                b.root.rotation = Quaternion.LookRotation(tangent);
                float f = Mathf.Sin(b.flap) * 40f;
                b.l.localRotation = Quaternion.Euler(0, 0, f);
                b.r.localRotation = Quaternion.Euler(0, 0, -f);
            }
        }
    }

    public static partial class Meshes
    {
        /// <summary>A box like Box (base at y 0, no bottom) with its top and upright edges cut back by b, so the edges
        /// catch the light instead of ending in a hard line. Faces keep Box's UV scheme.</summary>
        public static Mesh BevelBox(float w, float h, float d, float b, float uvScale)
        {
            var bl = new Builder();
            float hw = w * 0.5f, hd = d * 0.5f;
            // the four sides: from the ground to h - b, inset b at the corners
            for (int f = 0; f < 4; f++)
            {
                var n = f == 0 ? Vector3.forward : f == 1 ? Vector3.back : f == 2 ? Vector3.right : Vector3.left;
                var side = new Vector3(n.z, 0f, -n.x);
                float half = n.x != 0f ? hd : hw, off = n.x != 0f ? hw : hd;
                var c = n * off;
                int a0 = bl.V(c - side * (half - b), n, new Vector2(b / uvScale, 0f), Color.white);
                int a1 = bl.V(c - side * (half - b) + Vector3.up * (h - b), n, new Vector2(b / uvScale, (h - b) / uvScale), Color.white);
                int a2 = bl.V(c + side * (half - b) + Vector3.up * (h - b), n, new Vector2((2f * half - b) / uvScale, (h - b) / uvScale), Color.white);
                int a3 = bl.V(c + side * (half - b), n, new Vector2((2f * half - b) / uvScale, 0f), Color.white);
                bl.Quad(a0, a1, a2, a3);
                // the slope from this side up onto the top
                var sn = (n + Vector3.up).normalized;
                int t0 = bl.V(c - side * (half - b) + Vector3.up * (h - b), sn, new Vector2(b / uvScale, (h - b) / uvScale), Color.white);
                int t1 = bl.V(c - n * b - side * (half - b) + Vector3.up * h, sn, new Vector2(b / uvScale, h / uvScale), Color.white);
                int t2 = bl.V(c - n * b + side * (half - b) + Vector3.up * h, sn, new Vector2((2f * half - b) / uvScale, h / uvScale), Color.white);
                int t3 = bl.V(c + side * (half - b) + Vector3.up * (h - b), sn, new Vector2((2f * half - b) / uvScale, (h - b) / uvScale), Color.white);
                bl.Quad(t0, t1, t2, t3);
            }
            // the four upright corners, cut at 45 degrees, and their little top triangles
            for (int k = 0; k < 4; k++)
            {
                float sx = k == 0 || k == 3 ? 1f : -1f, sz = k < 2 ? 1f : -1f;
                var cn = new Vector3(sx, 0f, sz).normalized;
                var p0 = new Vector3(sx * hw, 0f, sz * (hd - b)); var p1 = new Vector3(sx * (hw - b), 0f, sz * hd);
                int c0 = bl.V(p0, cn, new Vector2(0f, 0f), Color.white);
                int c1 = bl.V(p0 + Vector3.up * (h - b), cn, new Vector2(0f, (h - b) / uvScale), Color.white);
                int c2 = bl.V(p1 + Vector3.up * (h - b), cn, new Vector2(b * 1.41f / uvScale, (h - b) / uvScale), Color.white);
                int c3 = bl.V(p1, cn, new Vector2(b * 1.41f / uvScale, 0f), Color.white);
                bl.Quad(c0, c1, c2, c3);
                var tn = new Vector3(sx, 1f, sz).normalized;
                int q0 = bl.V(p0 + Vector3.up * (h - b), tn, Vector2.zero, Color.white);
                int q1 = bl.V(p1 + Vector3.up * (h - b), tn, new Vector2(b / uvScale, 0f), Color.white);
                int q2 = bl.V(new Vector3(sx * (hw - b), h, sz * (hd - b)), tn, new Vector2(0f, b / uvScale), Color.white);
                bl.Tri(q0, q1, q2);
            }
            // the top, inset b all round
            int u0 = bl.V(new Vector3(-hw + b, h, -hd + b), Vector3.up, new Vector2(0f, 0f), Color.white);
            int u1 = bl.V(new Vector3(-hw + b, h, hd - b), Vector3.up, new Vector2(0f, (d - 2f * b) / uvScale), Color.white);
            int u2 = bl.V(new Vector3(hw - b, h, hd - b), Vector3.up, new Vector2((w - 2f * b) / uvScale, (d - 2f * b) / uvScale), Color.white);
            int u3 = bl.V(new Vector3(hw - b, h, -hd + b), Vector3.up, new Vector2((w - 2f * b) / uvScale, 0f), Color.white);
            bl.Quad(u0, u1, u2, u3);
            return bl.Build();
        }
    }

    /// <summary>Code-made textures for the palace (placeholders until the artist's tex_* versions exist):
    /// painted murals in the city's colours, a chiselled-away panel, painted beams, a lattice and a map.</summary>
    public static partial class PalaceTex
    {
        [AutoStaticsCleanup] static readonly Dictionary<int, Texture2D> murals = new Dictionary<int, Texture2D>();
        [AutoStaticsCleanup] static Texture2D beam, lattice, map, jaguar, target, sketch, relief;

        static Color32 Px(Color c) { return c; }

        /// <summary>The artist's version from Resources/Textures/Lodge3D/tex_&lt;name&gt;.png when it's there (see the
        /// palace texture spec doc), else null and the code-made placeholder is used.</summary>
        static Texture2D Art(string name) { return CityTex.Load(name); }

        /// <summary>A painted mural: a red ground, a band of fret at top and bottom, and figures (sun discs,
        /// feathered heads, stepped temples) in ochre, jade, white and black. chiselled: the middle hacked away.</summary>
        public static Texture2D Mural(int seed, bool chiselled)
        {
            var art = chiselled ? Art("mural_chiselled") : Art("mural_" + (1 + Mathf.Abs(seed) % 6));
            if (art != null) return art;
            int key = seed * 2 + (chiselled ? 1 : 0);
            Texture2D t;
            if (murals.TryGetValue(key, out t) && t != null) return t;
            const int W = 256, H = 160;
            var rng = new System.Random(seed * 131 + 7);
            Color ground = new Color(0.62f, 0.2f, 0.14f), ochre = new Color(0.9f, 0.68f, 0.32f), jade = new Color(0.3f, 0.62f, 0.52f),
                  white = new Color(0.94f, 0.9f, 0.8f), ink = new Color(0.12f, 0.08f, 0.07f), blue = new Color(0.25f, 0.48f, 0.66f);
            var px = new Color32[W * H];
            // figures: three per panel, each a disc (sun or head) on a stepped body, with feathers
            var fx = new float[3]; var kind = new int[3];
            for (int i = 0; i < 3; i++) { fx[i] = 45f + i * 83f + rng.Next(-10, 10); kind[i] = rng.Next(3); }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = ground;
                    float n = Mathf.PerlinNoise(x * 0.08f + seed, y * 0.08f) * 0.12f;
                    // borders: a stepped fret band top and bottom
                    if (y < 18 || y >= H - 18)
                    {
                        int yy = y < 18 ? y : H - 1 - y;
                        int step = ((x / 12) % 2 == 0) ? (x % 12) : 11 - (x % 12);
                        c = yy < 4 ? ink : (yy > 4 + step && yy < 15) ? ochre : jade;
                    }
                    else
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float dx = x - fx[i], dy = y - 95f;
                            if (kind[i] == 0)
                            {
                                // a sun disc with rays
                                float r = Mathf.Sqrt(dx * dx + dy * dy);
                                float ang = Mathf.Atan2(dy, dx);
                                if (r < 18f) c = r < 15f ? ochre : ink;
                                else if (r < 32f && Mathf.Abs(Mathf.Sin(ang * 8f)) > 0.85f) c = ochre;
                                if (r < 6f) c = white;
                            }
                            else if (kind[i] == 1)
                            {
                                // a feathered figure: a head, a body, a fan of jade and blue feathers
                                float hr = Mathf.Sqrt(dx * dx + (dy - 28f) * (dy - 28f));
                                if (hr < 10f) c = hr < 8f ? white : ink;
                                if (Mathf.Abs(dx) < 9f && dy > -30f && dy < 18f) c = Mathf.Abs(dx) < 7f ? ochre : ink;
                                float fr = Mathf.Sqrt(dx * dx + (dy - 36f) * (dy - 36f));
                                float fa = Mathf.Atan2(dy - 36f, dx);
                                if (fr > 14f && fr < 34f && fa > 0.3f && fa < 2.85f) c = (Mathf.FloorToInt(fa * 5f) % 2 == 0) ? jade : blue;
                            }
                            else
                            {
                                // a stepped temple
                                float ay = dy + 40f;
                                if (ay > 0f && ay < 60f)
                                {
                                    int tier = Mathf.FloorToInt(ay / 15f);
                                    float half = 30f - tier * 7f;
                                    if (Mathf.Abs(dx) < half) c = Mathf.Abs(dx) > half - 2f || ((int)ay % 15) < 2 ? ink : (tier % 2 == 0 ? white : ochre);
                                }
                            }
                        }
                    }
                    c = new Color(c.r * (0.94f + n), c.g * (0.94f + n), c.b * (0.94f + n), 1f);
                    if (chiselled && y >= 18 && y < H - 18 && x > 30 && x < W - 30)
                    {
                        // hacked away: rough grey plaster with gouges; a few feathers left at the edges
                        float g = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                        bool edge = x < 42 || x > W - 42;
                        if (!edge || g > 0.45f)
                        {
                            float v = 0.55f + g * 0.25f - ((x * 7 + y * 3) % 23 < 2 ? 0.2f : 0f);
                            c = new Color(v * 0.95f, v * 0.9f, v * 0.84f, 1f);
                        }
                    }
                    px[y * W + x] = Px(c);
                }
            t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
            t.Apply(true);
            murals[key] = t;
            return t;
        }

        /// <summary>Painted beams: wood with bands of red, jade and a gold stripe.</summary>
        public static Texture2D Beam()
        {
            if (beam != null) return beam;
            beam = Art("beam_painted");
            if (beam != null) return beam;
            const int S = 128;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.04f, y * 0.6f) * 0.25f;
                    Color c = new Color(0.5f + grain, 0.33f + grain * 0.7f, 0.2f + grain * 0.4f);
                    int band = (x / 16) % 8;
                    if (band == 2) c = new Color(0.62f, 0.18f, 0.13f);
                    else if (band == 3) c = new Color(0.86f, 0.66f, 0.28f);
                    else if (band == 4) c = new Color(0.25f, 0.55f, 0.46f);
                    px[y * S + x] = c;
                }
            beam = new Texture2D(S, S, TextureFormat.RGBA32, true);
            beam.SetPixels32(px); beam.wrapMode = TextureWrapMode.Repeat; beam.Apply(true);
            return beam;
        }

        /// <summary>A woven reed lattice (alpha) for the bird cage.</summary>
        public static Texture2D Lattice()
        {
            if (lattice != null) return lattice;
            lattice = Art("reed_lattice");
            if (lattice != null) return lattice;
            const int S = 64;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool on = (x + y) % 16 < 2 || (x - y + 64) % 16 < 2;
                    px[y * S + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            lattice = new Texture2D(S, S, TextureFormat.RGBA32, true);
            lattice.SetPixels32(px); lattice.wrapMode = TextureWrapMode.Repeat; lattice.Apply(true);
            return lattice;
        }

        /// <summary>A jaguar pelt: warm ochre with black rosettes (the cloak and the blanket).</summary>
        public static Texture2D Jaguar()
        {
            if (jaguar != null) return jaguar;
            jaguar = Art("jaguar_pelt");
            if (jaguar != null) return jaguar;
            const int S = 128;
            var px = new Color32[S * S];
            var rng = new System.Random(77);
            var spots = new List<Vector3>();
            for (int i = 0; i < 40; i++) spots.Add(new Vector3(rng.Next(S), rng.Next(S), 5f + (float)rng.NextDouble() * 4f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.15f;
                    Color c = new Color(0.86f + n, 0.6f + n, 0.26f + n * 0.5f);
                    foreach (var sp in spots)
                    {
                        float dx = Mathf.Abs(x - sp.x), dy = Mathf.Abs(y - sp.y);
                        dx = Mathf.Min(dx, S - dx); dy = Mathf.Min(dy, S - dy);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < sp.z && d > sp.z - 2.2f && Mathf.Sin(Mathf.Atan2(dy, dx) * 5f) > -0.6f) c = new Color(0.12f, 0.08f, 0.06f);
                        else if (d < sp.z - 2.2f) c = new Color(0.72f, 0.46f, 0.2f);
                    }
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            jaguar = new Texture2D(S, S, TextureFormat.RGBA32, true);
            jaguar.SetPixels32(px); jaguar.wrapMode = TextureWrapMode.Repeat; jaguar.Apply(true);
            return jaguar;
        }

        /// <summary>A painted ballgame target on plaster, ringed red and white, peppered with ball marks off-centre.</summary>
        public static Texture2D Target()
        {
            if (target != null) return target;
            target = Art("ballgame_target");
            if (target != null) return target;
            const int S = 128;
            var px = new Color32[S * S];
            var rng = new System.Random(5);
            var marks = new List<Vector2>();
            for (int i = 0; i < 22; i++)
            {
                float a = (float)rng.NextDouble() * 6.28f, r = 18f + (float)rng.NextDouble() * 42f;
                marks.Add(new Vector2(64f + Mathf.Cos(a) * r, 64f + Mathf.Sin(a) * r));
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float r = Mathf.Sqrt((x - 64f) * (x - 64f) + (y - 64f) * (y - 64f));
                    Color c = new Color(0.93f, 0.87f, 0.74f, 0f);
                    if (r < 56f) { int ring = Mathf.FloorToInt(r / 11f); c = ring % 2 == 0 ? new Color(0.68f, 0.18f, 0.13f, 1f) : new Color(0.95f, 0.9f, 0.8f, 1f); }
                    foreach (var m in marks) if ((new Vector2(x, y) - m).sqrMagnitude < 14f) c = new Color(0.35f, 0.3f, 0.26f, 0.85f);
                    px[y * S + x] = c;
                }
            target = new Texture2D(S, S, TextureFormat.RGBA32, true);
            target.SetPixels32(px); target.wrapMode = TextureWrapMode.Clamp; target.Apply(true);
            return target;
        }

        /// <summary>Tezca's sketch of the mural on bark paper: charcoal panels, the missing one a question mark.</summary>
        public static Texture2D Sketch()
        {
            if (sketch != null) return sketch;
            sketch = Art("mural_sketch");
            if (sketch != null) return sketch;
            const int W = 160, H = 110;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.2f, y * 0.05f) * 0.1f;
                    Color c = new Color(0.84f - n, 0.76f - n, 0.6f - n);
                    int panel = x / 40, px0 = x % 40;
                    bool border = px0 < 2 || y < 8 || y > H - 9 || (y > 8 && y < 11);
                    if (border && x > 4 && x < W - 4) c = new Color(0.2f, 0.17f, 0.15f);
                    if (panel != 2 && !border)
                    {
                        float dx = px0 - 20f, dy = y - 55f;
                        if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 11f) < 1.4f) c = new Color(0.25f, 0.21f, 0.18f);
                    }
                    if (panel == 2)
                    {
                        // a big question mark, and three crossed-out scribbles
                        float dx = px0 - 20f, dy = y - 62f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        if (Mathf.Abs(r - 10f) < 1.6f && (dy > -2f || dx > 0f)) c = new Color(0.15f, 0.12f, 0.1f);
                        if (Mathf.Abs(px0 - 20f) < 1.6f && y > 40 && y < 52) c = new Color(0.15f, 0.12f, 0.1f);
                        if (Mathf.Abs(px0 - 20f) < 1.8f && y > 32 && y < 36) c = new Color(0.15f, 0.12f, 0.1f);
                        for (int k = 0; k < 3; k++)
                        {
                            int sy = 20 + k * 6;
                            if (y == sy && px0 > 6 && px0 < 34) c = new Color(0.3f, 0.25f, 0.2f);
                            if (Mathf.Abs((y - sy) - (px0 - 20) * 0.2f) < 0.6f && px0 > 6 && px0 < 34) c = new Color(0.5f, 0.12f, 0.1f);
                        }
                    }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            sketch = new Texture2D(W, H, TextureFormat.RGBA32, true);
            sketch.SetPixels32(px); sketch.Apply(true);
            return sketch;
        }

        /// <summary>Carved stone: a band of stepped-fret spirals (xicalcoliuhqui) cut into the face; grooves dark, faces light,
        /// so the code-made normal map reads as relief. The artist's tex_stone_relief replaces it.</summary>
        public static Texture2D Relief()
        {
            if (relief != null) return relief;
            relief = Art("stone_relief");
            if (relief != null) return relief;
            const int S = 256;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.12f;
                    int cx = x % 128, cy = y % 128;
                    bool flip = (x / 128) % 2 == 1;
                    if (flip) cx = 127 - cx;
                    // a square spiral stepping inwards: grooves 6 px wide every 16 px, opened on one side to make the step
                    int ring = Mathf.Min(Mathf.Min(cx, 127 - cx), Mathf.Min(cy, 127 - cy));
                    bool groove = (ring % 16) < 5 && !(cy > 64 && cx > 56 && cx < 72 && ring > 8);
                    bool border = y % 128 < 6 || y % 128 > 121;
                    float v = groove || border ? 0.38f : 0.82f;
                    v += n;
                    px[y * S + x] = new Color(v, v * 0.97f, v * 0.92f, 1f);
                }
            relief = new Texture2D(S, S, TextureFormat.RGBA32, true);
            relief.SetPixels32(px); relief.wrapMode = TextureWrapMode.Repeat; relief.anisoLevel = 4; relief.Apply(true);
            return relief;
        }

        /// <summary>The council's map: blue sea to the east, green canopy, brown highlands, a gold sun for the capital.</summary>
        public static Texture2D MapTable()
        {
            if (map != null) return map;
            map = Art("council_map");
            if (map != null) return map;
            const int W = 128, H = 192;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f + 3f, y * 0.05f);
                    float coast = 90f + Mathf.Sin(y * 0.06f) * 14f + n * 18f;
                    Color c;
                    if (x > coast) c = new Color(0.3f, 0.5f, 0.62f);
                    else if (y > 120 + n * 20f) c = new Color(0.6f, 0.48f, 0.32f);
                    else c = new Color(0.34f, 0.56f, 0.32f) * (0.85f + n * 0.3f);
                    float dx = x - 50f, dy = y - 70f;
                    if (dx * dx + dy * dy < 30f) c = new Color(0.95f, 0.75f, 0.3f);
                    if (x < 3 || y < 3 || x > W - 4 || y > H - 4) c = new Color(0.86f, 0.78f, 0.6f);
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            map = new Texture2D(W, H, TextureFormat.RGBA32, true);
            map.SetPixels32(px); map.Apply(true);
            return map;
        }
    }
}
