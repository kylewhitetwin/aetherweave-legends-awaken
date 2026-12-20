using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>More rooms and a trip: three heroes' homes on the west bank (Toma, Vesper, Kael), a bathhouse on the
    /// east bank's south end, and a canoe from a pier on the market's east edge out to the chinampa fields.</summary>
    public partial class LodgeCityScreen
    {
        class NamedRoom { public string name; public Rect area; public float y0, y1; }
        readonly List<NamedRoom> namedRooms = new List<NamedRoom>();

        void NameRoom(string name, float x0, float x1, float z0, float z1, float y0 = -2f, float y1 = 3f)
        {
            namedRooms.Add(new NamedRoom { name = name, area = Rect.MinMaxRect(x0, z0, x1, z1), y0 = y0, y1 = y1 });
        }

        /// <summary>The name of the room you're in, if any (checked before the district names).</summary>
        string RoomName(Vector3 p)
        {
            // the smallest named area you're in wins (a workshop inside a quarter, a camp inside its lagoon)
            NamedRoom best = null;
            foreach (var r in namedRooms)
                if (p.y > r.y0 && p.y < r.y1 && r.area.Contains(new Vector2(p.x, p.z)) && (best == null || r.area.width * r.area.height < best.area.width * best.area.height)) best = r;
            if (best != null) return best.name;
            if (p.x > 148f) return "Chinampa Fields";   // (190 before the east wall came in)
            return null;
        }

        // ---------- heroes' homes: a street house you can walk into ----------

        /// <summary>A west-bank house built hollow: front (local -z) faces the street; inside are a bed, a table, a
        /// shelf and the owner's own things. Same outside as its neighbours.</summary>
        void HeroHome(Transform statics, Transform live, Vector3 front, float yaw, float w, float d, float h, Material wall, string owner)
        {
            var hs = new GameObject("Home_" + owner).transform;
            hs.SetParent(live, false);   // not merged: it has its own lights and things
            hs.position = front; hs.rotation = Quaternion.Euler(0, yaw, 0);
            float hw = w * 0.5f; const float t = 0.25f;
            // shell with an open doorway in the middle of the front
            LBlock("WallF", wall, hs, -hw, -0.62f, 0f, h, 0f, t, 3f, true);
            LBlock("WallF", wall, hs, 0.62f, hw, 0f, h, 0f, t, 3f, true);
            LBlock("WallF", wall, hs, -0.62f, 0.62f, 2.42f, h, 0f, t, 3f, true);
            LBlock("WallB", wall, hs, -hw, hw, 0f, h, d - t, d, 3f, true);
            LBlock("WallL", wall, hs, -hw, -hw + t, 0f, h, t, d - t, 3f, true);
            LBlock("WallR", wall, hs, hw - t, hw, 0f, h, t, d - t, 3f, true);
            LBlock("Ceiling", mWood, hs, -hw + t, hw - t, h - 0.3f, h - 0.15f, t, d - t, 2f);
            LBlock("Floor", mWood, hs, -hw + t, hw - t, 0f, 0.03f, t, d - t, 2f);
            // outside: the same dress as the other houses
            LBlock("BaseCourse", mStone, hs, -hw - 0.07f, -0.62f, 0f, 0.45f, -0.07f, 0.02f, 2f);
            LBlock("BaseCourse", mStone, hs, 0.62f, hw + 0.07f, 0f, 0.45f, -0.07f, 0.02f, 2f);
            LBlock("RoofSlab", mStone, hs, -hw - 0.16f, hw + 0.16f, h, h + 0.14f, -0.16f, d + 0.16f, 2f);
            Parapet(hs, wall, -hw - 0.16f, hw + 0.16f, -0.16f, d + 0.16f, h + 0.14f, 0.5f);
            LBlock("Cornice", mFrieze, hs, -hw - 0.04f, hw + 0.04f, h - 0.7f, h - 0.1f, -0.04f, 0.02f, 0.6f);
            for (float x = -hw + 0.45f; x <= hw - 0.3f; x += 0.9f) LBlock("Beam", mWood, hs, x - 0.09f, x + 0.09f, h - 0.06f, h + 0.12f, -0.5f, 0.2f, 1f);
            LBlock("Jamb", mStone, hs, -0.8f, -0.62f, 0f, 2.42f, -0.16f, 0.02f, 1f);
            LBlock("Jamb", mStone, hs, 0.62f, 0.8f, 0f, 2.42f, -0.16f, 0.02f, 1f);
            LBlock("Lintel", mWood, hs, -0.95f, 0.95f, 2.42f, 2.68f, -0.2f, 0.02f, 1f);
            if (w > 3.6f) { WindowFrame(hs, -hw + 0.95f, 2.3f); WindowFrame(hs, hw - 0.95f, 2.3f); }
            // inside: bed at the back left, table at the back right, a shelf, a rug, a lamp
            bool workshop = IsTownShop(owner) || owner == "potter" || owner == "weaver" || owner == "lanterns" || owner == "feathers" || owner == "jeweller" || owner == "garrick" || owner == "nets" || owner == "bartholomew" || owner == "hildergrant" || owner == "kael";
            float bx = -hw + t + 1.0f;
            if (!workshop) {
            LBlock("Bed", mWood, hs, bx - 0.8f, bx + 0.8f, 0f, 0.45f, d - t - 2.2f, d - t - 0.1f, 1f, true);
            LBlock("Blanket", mCloth, hs, bx - 0.78f, bx + 0.78f, 0.45f, 0.55f, d - t - 1.7f, d - t - 0.12f, 1f);
            LBlock("Pillow", Lit(CityTex.Plaster(), C(240, 228, 206)), hs, bx - 0.55f, bx + 0.55f, 0.45f, 0.62f, d - t - 2.15f, d - t - 1.75f, 1f);
            }
            float tx = hw - t - 1.0f;
            LBlock("Table", mWood, hs, tx - 0.6f, tx + 0.6f, 0f, 0.8f, d - t - 1.6f, d - t - 0.6f, 1f, true);
            Round("Stool", mWood, hs, hs.TransformPoint(new Vector3(tx - 0.2f, 0f, d - t - 2.0f)), 0.22f, 0.46f, 10, 1f);
            LBlock("Shelf", mWood, hs, -hw + t, -hw + t + 0.35f, 1.2f, 1.3f, 0.8f, 2.6f, 1f);
            var rug = Piece("Rug", Meshes.FlatQuad(1.8f, 1.4f), BannerCloth(), hs);
            rug.transform.localPosition = new Vector3(0f, 0.04f, d * 0.5f);
            Torch(hs, hs.TransformPoint(new Vector3(0f, 2.3f, d - t - 0.1f)), 6f, 0.3f, front.y);
            // the owner's own things
            if (owner.StartsWith("town_")) TownProps(hs, owner, hw, d, t);
            else switch (owner)
            {
                case "potter":   // a wheel, a kiln in the back corner, shelves of drying pots, a lump of clay
                    QuarterProps.Potter(this, hs, hw, d, t);
                    break;
                case "weaver":   // a backstrap loom, dye vats, lengths of cloth hung from the beams
                    QuarterProps.Weaver(this, hs, hw, d, h, t);
                    break;
                case "feathers":   // baskets of plumes by colour, a half-made headdress, the worktable
                    QuarterProps.Feathers(this, hs, hw, d, h, t);
                    break;
                case "jeweller":   // a little furnace, jade and gold on the bench, a banded chest
                    QuarterProps.Jeweller(this, hs, hw, d, h, t);
                    break;
                case "nets":   // the net-mender's: nets hung and heaped, floats on a string, a half-mended net on the bench
                    QuarterProps.Nets(this, hs, hw, d, h, t);
                    break;
                case "marrek":   // a sea chest, carved boats, a map of the lake, his father's compass
                    QuarterProps.Marrek(this, hs, hw, d, h, t, tx);
                    break;
                case "kael":   // his fencing salle
                    QuarterProps.Kael(this, hs, hw, d, h, t, tx);
                    break;
                case "hildergrant":   // his card parlour
                    QuarterProps.Hildergrant(this, hs, hw, d, h, t, tx);
                    break;
                case "bartholomew":   // his armourer's workshop
                    QuarterProps.Bartholomew(this, hs, hw, d, h, t, tx);
                    break;
                case "corin":   // his clinic: a cot for patients, bandages, yarrow drying, salves, a wash basin
                    QuarterProps.Corin(this, hs, hw, d, h, t, tx);
                    break;
                case "kesh":   // backgammon mid-game, a teapot, cloth from the night market, a scale
                    QuarterProps.Kesh(this, hs, hw, d, h, t, tx);
                    break;
                case "aurelian":   // shells and sea glass, a jug of cold water, the crown-cloth he won't wear, a rain chime
                    QuarterProps.Aurelian(this, hs, hw, d, h, t, tx);
                    break;
                case "brannoc":   // his bakery: the oven, loaves on a rack, flour sacks, his grandmother's recipes
                    QuarterProps.Brannoc(this, hs, hw, d, h, t, tx);
                    break;
                case "griff":   // barrels, a stew pot, mugs, his old shield
                    QuarterProps.Griff(this, hs, hw, d, h, t, tx);
                    break;
                case "ishan":   // star charts, stick charts, cold tea, a pastry, a paddle
                    QuarterProps.Ishan(this, hs, hw, d, h, t, tx);
                    break;
                case "thane":   // acorns, seedlings on the sill, his oakwarden's staff, a bark map of the old grove
                    QuarterProps.Thane(this, hs, hw, d, h, t, tx);
                    break;
                case "elden":   // books and slates, a copying desk, ink
                    QuarterProps.Elden(this, hs, hw, d, h, t, tx);
                    break;
                case "garrick":   // his forge: the hearth, bellows, an anvil on a stump, tools on the wall
                    QuarterProps.Garrick(this, hs, hw, d, h, t);
                    break;
                case "jasper":   // quills, ink, stacks of paper, letters on a string, a wide hat by the door
                    QuarterProps.Jasper(this, hs, hw, d, h, t, tx);
                    break;
                case "ozric":   // a kettle on the boil, jars of leaves and worse, a toad who has seen things
                    QuarterProps.Ozric(this, hs, hw, d, h, t, tx);
                    break;
                case "lanterns":   // Toma's workshop: lanterns everywhere, frames and paper on the table
                case "toma":   // a lantern maker: frames and paper on the table, lanterns hung from the beams
                    for (int k = 0; k < 4; k++)
                    {
                        var lp = hs.TransformPoint(new Vector3(-hw + 1.2f + k * (w - 2.4f) / 3f, h - 0.9f, d * 0.45f));
                        Round("Lantern", Lit(CityTex.Plaster(), k % 2 == 0 ? C(240, 150, 60) : C(220, 80, 60)), hs, lp, 0.22f, 0.45f, 10, 1f, false);
                    }
                    LBlock("PaperStack", Lit(CityTex.Plaster(), C(244, 232, 205)), hs, tx - 0.4f, tx + 0.1f, 0.8f, 0.9f, d - t - 1.4f, d - t - 0.9f, 1f);
                    LBlock("Frames", mWood, hs, tx + 0.15f, tx + 0.5f, 0.8f, 1.15f, d - t - 1.35f, d - t - 1.0f, 1f);
                    if (owner == "lanterns")
                    {
                        LookAt("Look at the lanterns", hs.TransformPoint(new Vector3(0f, 0f, d * 0.45f)), "Lanterns hung from every beam, half of them still unpainted. Each finished one has a little fox in the corner.");
                        LookAt("Look at the paper and frames", hs.TransformPoint(new Vector3(tx - 0.2f, 0f, d - t - 2.2f)), "Stacks of bark paper and bundles of thin reed frames. There's glue on everything, the bench included.");
                    }
                    break;
                case "vesper":   // candles, a writing desk of letters, dark drapes
                    LBlock("Drape", Lit(CityTex.Cloth(), C(70, 40, 90)), hs, -hw + t + 0.02f, -hw + t + 0.06f, 0.6f, h - 0.35f, 2.9f, d - t - 2.4f, 1f);
                    for (int k = 0; k < 3; k++)
                        Round("Candle", Lit(null, C(236, 224, 196)), hs, hs.TransformPoint(new Vector3(tx - 0.35f + k * 0.3f, 0.8f, d - t - 0.8f)), 0.04f, 0.22f + k * 0.06f, 8, 1f, false);
                    for (int k = 0; k < 4; k++)
                    {
                        var lt = Piece("Letter", Meshes.FlatQuad(0.3f, 0.22f), Lit(CityTex.Plaster(), C(240, 230, 205)), hs);
                        lt.transform.localPosition = new Vector3(tx - 0.3f + k * 0.18f, 0.81f + k * 0.004f, d - t - 1.3f + (k % 2) * 0.1f);
                        lt.transform.localRotation = Quaternion.Euler(0, k * 17f, 0);
                    }
                    break;
                default:   // kael: a weapon rack, a whetstone, a practice post
                    LBlock("Rack", mWood, hs, -hw + t, -hw + t + 0.3f, 0f, 1.9f, 0.9f, 2.7f, 1f, true);
                    for (int k = 0; k < 3; k++)
                        LBlock("Blade", Lit(null, C(190, 196, 206)), hs, -hw + t + 0.32f, -hw + t + 0.36f, 0.3f, 1.75f, 1.2f + k * 0.5f, 1.26f + k * 0.5f, 1f);
                    Round("Whetstone", mStoneDark, hs, hs.TransformPoint(new Vector3(tx, 0.8f, d - t - 1.1f)), 0.18f, 0.1f, 12, 1f, false);
                    Round("PracticePost", mWood, hs, hs.TransformPoint(new Vector3(hw - t - 0.6f, 0f, 1.0f)), 0.16f, 1.7f, 10, 1f);
                    break;
            }
            // its name, for the place title when you step in
            var c0 = hs.TransformPoint(new Vector3(-hw, 0f, 0f)); var c1 = hs.TransformPoint(new Vector3(hw, 0f, d));
            var who = Game.DB.Character(owner);
            TownKeeper tk;
            string roomName = TownKeepers.TryGetValue(owner, out tk) ? tk.room : owner == "potter" ? "The Potter's Workshop" : owner == "weaver" ? "The Weaver's Workshop" : owner == "lanterns" ? "Toma's Lantern Workshop" : owner == "feathers" ? "The Feather-worker's" : owner == "jeweller" ? "The Jeweller's" : owner == "garrick" ? "Garrick's Forge" : owner == "nets" ? "The Net-mender's" : owner == "brannoc" ? "Brannoc's Bakery" : owner == "corin" ? "Corin's Clinic" : owner == "bartholomew" ? "Bartholomew's Workshop" : owner == "hildergrant" ? "Hildergrant's Parlour" : owner == "kael" ? "Kael's Salle" : (who != null ? who.ShortName : owner) + "'s Home";
            NameRoom(roomName, Mathf.Min(c0.x, c1.x) + 0.2f, Mathf.Max(c0.x, c1.x) - 0.2f, Mathf.Min(c0.z, c1.z) + 0.2f, Mathf.Max(c0.z, c1.z) - 0.2f);
        }

        // ---------- the bathhouse: east bank, x -28.6..-22, z -29.2..-23, door on the north-west ----------

        void Bathhouse(Transform root)
        {
            var s = Holder(root, "Bathhouse");
            const float x0 = -28.6f, x1 = -22f, z0 = -29.2f, z1 = -23f, h = 4.2f, t = 0.3f, dx0 = -28.0f, dx1 = -26.6f;
            LBlock("WallN", mPlaster, s, x0, dx0, 0f, h, z1 - t, z1, 3f, true);
            LBlock("WallN", mPlaster, s, dx1, x1, 0f, h, z1 - t, z1, 3f, true);
            LBlock("WallN", mPlaster, s, dx0, dx1, 2.5f, h, z1 - t, z1, 3f, true);
            LBlock("WallS", mPlaster, s, x0, x1, 0f, h, z0, z0 + t, 3f, true);
            LBlock("WallW", mPlaster, s, x0, x0 + t, 0f, h, z0 + t, z1 - t, 3f, true);
            LBlock("WallE", mPlaster, s, x1 - t, x1, 0f, h, z0 + t, z1 - t, 3f, true);
            LBlock("Ceiling", mWood, s, x0 + t, x1 - t, h - 0.35f, h - 0.2f, z0 + t, z1 - t, 2f);
            LBlock("RoofSlab", mStone, s, x0 - 0.15f, x1 + 0.15f, h, h + 0.14f, z0 - 0.15f, z1 + 0.15f, 2f);
            Parapet(s, mPlaster, x0 - 0.15f, x1 + 0.15f, z0 - 0.15f, z1 + 0.15f, h + 0.14f, 0.45f);
            LBlock("Cornice", mFrieze, s, x0 - 0.04f, x1 + 0.04f, h - 0.75f, h - 0.1f, z0 - 0.04f, z1 + 0.04f, 0.65f);
            LBlock("DoorLintel", mWood, s, dx0 - 0.25f, dx1 + 0.25f, 2.5f, 2.75f, z1 - 0.05f, z1 + 0.15f, 1f);
            LBlock("Floor", mTile, s, x0 + t, x1 - t, 0f, 0.03f, z0 + t, z1 - t, 2f);
            // a stone pool with warm water, and the steam rising off it
            LBlock("PoolRim", mStone, s, -26.4f, -22.6f, 0f, 0.55f, -28.6f, -25.6f, 1f, true);
            var water = Piece("PoolWater", Meshes.FlatQuad(3.5f, 2.7f), mPool, s);
            water.transform.position = new Vector3(-24.5f, 0.5f, -27.1f);
            for (int k = 0; k < 3; k++)
            {
                var steam = Piece("Steam", Meshes.Quad(2.4f, 1.8f, 0f), Unlit(Soft, new Color(1f, 1f, 1f, 0.18f), 2950), s);
                steam.transform.position = new Vector3(-25.4f + k * 0.9f, 0.6f, -27.1f);
                flames.Add(steam.transform);   // faces you like a flame does
            }
            // the sweat lodge: a little stone beehive in the south-west corner
            var lodge = new Vector3(-27.1f, 0f, -27.6f);
            float[] r = { 1.15f, 1.0f, 0.8f, 0.55f };
            for (int k = 0; k < r.Length; k++) Round("Temazcal", mStone, s, lodge + new Vector3(0, k * 0.45f, 0), r[k], 0.45f, 16, 1.5f);
            LBlock("TemazcalDoor", Lit(null, C(24, 16, 12)), s, -26.75f, -26.6f, 0f, 0.7f, -28.0f, -27.2f, 1f);
            // benches and towels, lamps
            LBlock("Bench", mWood, s, -28.2f, -27.7f, 0f, 0.45f, -25.4f, -23.6f, 1f, true);
            AddSeat(new Vector3(-27.95f, 0.45f, -24.5f), 90f);
            LBlock("Towels", Lit(CityTex.Plaster(), C(236, 226, 206)), s, -22.6f, -22.32f, 0.8f, 1.1f, -24.8f, -23.6f, 1f);
            Torch(s, new Vector3(-22.5f, 2.4f, -28.6f), 7f, 0.3f, 0f);
            Torch(s, new Vector3(-27f, 2.6f, -23.5f), 6f, 0.3f, 0f);
            NameRoom("Bathhouse", x0 + t, x1 - t, z0 + t, z1 - t);
        }

        // ---------- the chinampa trip: a pier on the market's east edge, a canoe out to the fields ----------

        static readonly Vector3 FarmPier = new Vector3(45.6f, 0f, -20f), FarmLanding = new Vector3(159f, -1.2f, -9.6f);   // on the first field, by its dock on the south side (20 Dec)
        static readonly Vector3[] FarmRoute =
        {
            // along the lane south of the East Causeway, out through the East gate's water gate, round to the field's dock
            new Vector3(46.4f, -1.45f, -21.6f), new Vector3(56f, -1.45f, -20f), new Vector3(144f, -1.45f, -20f), new Vector3(157f, -1.45f, -17.5f), new Vector3(159f, -1.45f, -14.6f)
        };

        void ChinampaTrip(Transform root)
        {
            var s = Holder(root, "ChinampaTrip");
            // the pier off the market's east edge, with rails
            Block("FarmPier", mWood, s, MX1 - 0.4f, 47.6f, -1.2f, 0f, -21.5f, -18.5f, 1f);
            Barrier(MX1 - 0.4f, 47.6f, 0f, 1.6f, -21.8f, -21.5f); Barrier(MX1 - 0.4f, 47.6f, 0f, 1.6f, -18.5f, -18.2f); Barrier(47.6f, 47.9f, 0f, 1.6f, -21.8f, -18.2f);
            for (int k = 0; k < 2; k++) Round("PierPost", mWood, s, new Vector3(47.3f, -1.8f, k == 0 ? -21.3f : -18.7f), 0.15f, 2.6f, 8, 1f, false);
            // the canoe that goes out to the fields
            Canoe(s, FarmRoute[0], 0f, false);
            var boat = canoes[canoes.Count - 1];
            boat.route = FarmRoute; boat.dockA = FarmPier; boat.dockB = FarmLanding; boat.yawA = 90f; boat.yawB = 270f; boat.trip = "To the chinampa fields";
            // the landing field (row 3, column 0 of the east fields: x 153..173, z -11..11, since step 5) can be walked on
            Barrier(153f, 173f, -1.8f, -1.2f, -11f, 11f);
            Barrier(152.7f, 153f, -1.2f, 0.4f, -11f, -10f); Barrier(152.7f, 153f, -1.2f, 0.4f, -6f, 11f);   // open where the East Causeway's steps come down
            Barrier(173f, 173.3f, -1.2f, 0.4f, -11f, 11f);
            Barrier(153f, 157f, -1.2f, 0.4f, -11.3f, -11f); Barrier(161f, 173f, -1.2f, 0.4f, -11.3f, -11f); Barrier(153f, 173f, -1.2f, 0.4f, 11f, 11.3f);   // open at the dock
            Block("FarmDock", mWood, s, 157f, 161f, -1.5f, -1.15f, -13.8f, -10.6f, 1f);
            // a farmer's hut, rows of flowers, a little field shrine
            LBlock("Hut", mPlaster, s, 163f, 167f, -1.2f, 1.6f, 6f, 9.5f, 2f, true);
            LBlock("HutRoof", mStraw ?? mWood, s, 162.6f, 167.4f, 1.6f, 2.2f, 5.6f, 9.9f, 1.5f);
            LBlock("HutDoor", Lit(null, C(26, 18, 14)), s, 164.4f, 165.6f, -1.2f, 0.8f, 5.97f, 6.0f, 1f);
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 7; k++)
                    Flowers(s, new Vector3(156.5f + k * 2.2f, -1.2f, -8.5f + row * 1.6f), 900 + row * 10 + k);
            LBlock("ShrineBase", mStone, s, 169.4f, 170.6f, -1.2f, -0.2f, -1.6f, -0.4f, 1f, true);
            LBlock("ShrineTop", mJade ?? mStone, s, 169.5f, 170.5f, -0.2f, 0.6f, -1.5f, -0.5f, 1f, true);
            Brazier(s, new Vector3(158f, -1.2f, 4f), 1.0f);
            AddSeat(new Vector3(160.5f, -0.75f, 5.2f), 0f);
            LBlock("Bench", mWood, s, 159.5f, 161.5f, -1.2f, -0.75f, 5f, 5.4f, 1f, true);
            // the farmer working his field
            PlaceCitizen(s, "farmer_deer", new Vector3(162f, -1.2f, -3f), 2f);
        }
    }
}
