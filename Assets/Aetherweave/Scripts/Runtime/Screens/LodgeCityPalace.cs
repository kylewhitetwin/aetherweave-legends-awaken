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
            public readonly List<Light> lights = new List<Light>();
        }
        readonly List<District> districts = new List<District>();
        float districtTimer;

        void AddDistrict(string name, Rect near, Action<Transform> build)
        {
            var d = new District { name = name, near = near, build = build };
            d.root = new GameObject("District_" + name).transform;
            d.root.SetParent(world.transform, false);
            d.root.gameObject.SetActive(false);
            districts.Add(d);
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
                    for (int i = before; i < torches.Count; i++) d.lights.Add(torches[i]);
                }
                if (want == d.shown && d.built) continue;
                d.shown = want;
                d.root.gameObject.SetActive(want);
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
            districts.Clear(); cageBirds.Clear(); glowMat = null;
            PalaceMaterials();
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
            Merge(statics);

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
            Block("GateDoors", mDarkDoor, s, -4.2f, 4.2f, 0f, 5.2f, PZ1 - 0.2f, PZ1 + 0.2f, 1.5f);
            Block("GateBand", mGold, s, -4.2f, 4.2f, 2.4f, 2.6f, PZ1 - 0.28f, PZ1 - 0.2f, 1f, false);
            AddAct("Look at the north gate", new Vector3(0f, TerraceY, PZ1 - 2f), 2.6f, () => GameRoot.I.Toast("The north gate opens onto the city streets. Coming in a later update."));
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

        void RoyalWingShell(Transform s)
        {
            Block("RoyalWing", mPlaster, s, 24f, PX1 - WallT * 0.5f, 0f, 7.5f, 84f, PZ1 - WallT * 0.5f, 3f);
            Block("RoyalBase", mStoneDark, s, 23.85f, PX1 - WallT * 0.5f, 0f, 0.9f, 83.85f, PZ1 - WallT * 0.5f, 2f, false);
            Block("RoyalBand", mJadePaint, s, 23.9f, PX1 - WallT * 0.5f, 5.6f, 6.4f, 83.9f, PZ1 - WallT * 0.5f, 2f, false);
            Block("RoyalFret", mFrieze, s, 23.88f, PX1 - WallT * 0.5f, 6.4f, 7.5f, 83.88f, PZ1 - WallT * 0.5f, 0.7f, false);
            Block("RoyalRoof", mRedPaint, s, 23.7f, PX1 - WallT * 0.5f, 7.5f, 7.8f, 83.7f, PZ1 - WallT * 0.5f, 3f, false);
            for (int i = 0; i < 6; i++)
            {
                float x = 25.5f + i * 3.4f;
                Block("RoyalCrest", mPlaster, s, x - 0.6f, x + 0.6f, 7.8f, 8.8f, 83.8f, 84.6f, 1f, false);
                Block("RoyalCrestTop", mGold, s, x - 0.25f, x + 0.25f, 8.8f, 9.2f, 84f, 84.4f, 1f, false);
            }
            // Balam's great door (south face, toward the court) and Tezca's door (west face, onto the gardens)
            Block("BalamDoorFrame", mGold, s, 23.7f, 24f, TerraceY, TerraceY + 5.4f, 94.6f, 99.4f, 1f, false);
            Block("BalamDoor", mDarkDoor, s, 23.6f, 23.75f, TerraceY, TerraceY + 5f, 95f, 99f, 1f, false);
            Block("BalamJaguar", mGold, s, 23.55f, 23.62f, TerraceY + 3.6f, TerraceY + 4.4f, 96.6f, 97.4f, 1f, false);
            Block("TezcaDoorFrame", mGold, s, 23.7f, 24f, 0f, 3.4f, 88.4f, 91.6f, 1f, false);
            Block("TezcaDoor", mDarkDoor, s, 23.6f, 23.75f, 0f, 3.1f, 88.7f, 91.3f, 1f, false);
            AddAct("Knock on Lord Balam's door", new Vector3(22.4f, TerraceY, 97f), 2.4f, () => GameRoot.I.Toast("No answer. Lord Balam's rooms are closed."));
            AddAct("Knock on Tezca's door", new Vector3(22.6f, 0f, 90f), 2.2f, () => GameRoot.I.Toast("Tezca's room opens in the next update."));
        }

        // =====================================================================
        // the inside (a district): built when you first come near
        // =====================================================================

        void BuildPalaceInside(Transform d)
        {
            var statics = Holder(d, "PalaceStatic");
            AudienceHallInside(statics, d);
            InnerCourt(statics, d);
            CouncilInside(statics, d);
            HouseOfBirds(statics, d);
            KitchenYard(statics, d);
            GuardYard(statics, d);
            Gardens(statics, d);
            Merge(statics);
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
            LBlock("GalleryDado", mRedPaint, s, west ? back1 : back0 - 0.03f, west ? back1 + 0.03f : back0, 0f, 0.9f, z0, z1, 2f);
            LBlock("GalleryFloor", mTile, s, Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0.01f, 0.05f, z0, z1, 2f);
            LBlock("GalleryRoof", mStoneDark, s, Mathf.Min(x0, x1) - (west ? 0.2f : 0f), Mathf.Max(x0, x1) + (west ? 0f : 0.2f), h, h + 0.4f, z0, z1, 3f, true);
            LBlock("GalleryBeam", mBeam, s, Mathf.Min(x0, x1), Mathf.Max(x0, x1), h - 0.3f, h, z0, z1, 2f);
            LBlock("GalleryEave", mRedPaint, s, west ? edge - 0.05f : edge - 0.25f, west ? edge + 0.25f : edge + 0.05f, h, h + 0.55f, z0, z1, 2f);
            for (float z = z0 + 1.6f; z < z1 - 1f; z += 3.6f)
            {
                var at = new Vector3(edge + (west ? -0.4f : 0.4f), 0f, z);
                Round("GalleryColumn", mStone, s, at, 0.28f, h - 0.3f, 12, 1.5f);
                LBlock("GalleryCap", mGold, s, at.x - 0.36f, at.x + 0.36f, h - 0.55f, h - 0.3f, z - 0.36f, z + 0.36f, 1f);
            }
            // murals on the back wall; the fourth one on the west side has been chiselled away
            float face = west ? back1 + 0.03f : back0 - 0.03f;
            int idx = 0;
            for (float z = z0 + 3f; z < z1 - 2f; z += 4.6f, idx++)
            {
                if (z > d0 - 1.8f && z < d1 + 1.8f) continue;
                bool chiselled = west && idx == 3;
                var m = Piece(chiselled ? "ChiselledMural" : "Mural", Meshes.Quad(3.4f, 2.2f, 0f), Unlit(PalaceTex.Mural(idx + (west ? 0 : 20), chiselled), Dim(Color.white), 2001), s);
                m.transform.position = new Vector3(face, 1.3f, z);
                m.transform.rotation = Quaternion.Euler(0, west ? -90f : 90f, 0);
                if (chiselled)
                    AddAct("Look at the mural", new Vector3(edge - (west ? 1.2f : -1.2f), 0f, z), 2.2f,
                        () => GameRoot.I.Toast("One panel of the mural has been chiselled away. Only a few painted feathers are left at its edge."));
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
            LBlock("GalleryDadoN", mRedPaint, s, -20f, 20f, 0f, 0.9f, z1 - 0.43f, z1 - 0.4f, 2f);
            LBlock("GalleryFloorN", mTile, s, -20f, 20f, 0.01f, 0.05f, z0, z1, 2f);
            LBlock("GalleryRoofN", mStoneDark, s, -24f, 24f, h, h + 0.4f, z0 - 0.2f, z1, 3f, true);
            LBlock("GalleryBeamN", mBeam, s, -20f, 20f, h - 0.3f, h, z0, z1, 2f);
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
                m.transform.position = new Vector3(x, 1.3f, z1 - 0.43f);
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
            // the seat of the Grand Chief, opposite the door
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
            AddAct("Look at the map table", table + new Vector3(1.4f, 0f, 0f), 1.8f, () => GameRoot.I.Toast("A map of the Jade Canopy, the Saltreed Coast and the Maizecrown highlands, weighted with jade stones."));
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
            LBlock("Hedge", mHedge, s, gx0 + 1f, -5.6f, 0f, 0.9f, GardenZ0 + 0.6f, GardenZ0 + 1.3f, 2f, true);
            LBlock("Hedge", mHedge, s, 5.6f, gx1 - 1f, 0f, 0.9f, GardenZ0 + 0.6f, GardenZ0 + 1.3f, 2f, true);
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
                                new Vector3(-10f, TerraceY, 102.6f), new Vector3(2f, TerraceY, 102.6f), new Vector3(20.5f, TerraceY, 100f) };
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

        /// <summary>The cage birds' flight (called from UpdateLife).</summary>
        void UpdatePalace(float dt)
        {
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

    /// <summary>Code-made textures for the palace (placeholders until the artist's tex_* versions exist):
    /// painted murals in the city's colours, a chiselled-away panel, painted beams, a lattice and a map.</summary>
    public static class PalaceTex
    {
        static readonly Dictionary<int, Texture2D> murals = new Dictionary<int, Texture2D>();
        static Texture2D beam, lattice, map;

        static Color32 Px(Color c) { return c; }

        /// <summary>A painted mural: a red ground, a band of fret at top and bottom, and figures (sun discs,
        /// feathered heads, stepped temples) in ochre, jade, white and black. chiselled: the middle hacked away.</summary>
        public static Texture2D Mural(int seed, bool chiselled)
        {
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

        /// <summary>The council's map: blue sea to the east, green canopy, brown highlands, a gold sun for the capital.</summary>
        public static Texture2D MapTable()
        {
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
