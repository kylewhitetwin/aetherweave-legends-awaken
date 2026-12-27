using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The heroes' own areas (owner's rule, 20 Dec: every hero's room invitation goes to his own room or personal
    /// area; each is built when his turn comes). Tezca's room is in LodgeCityPalace. Here:
    /// Reyn's island camp (owner's choices, 20 Dec): a sandy islet out on the lake south-west of the streets, reached by
    /// canoe from a pier by the west canal's water stair. A windbreak, a lean-to with a bedroll, a low fire with five
    /// water jars round it, a jar of dry-country sand, his father's bow and waterskin, a star chart with the Lost Deer
    /// circled, a tracking wall of arrowheads and footprint casts joined with red cord, and a scout's workbench. Reyn is
    /// there late at night (21:00 to 4:59). Lines approved by the owner, 20 Dec.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly Vector3 ReynIsle = new Vector3(-72f, 0f, -40f);
        const float ReynIsleR = 10f;

        static bool InReynCamp(Vector3 p) { var d = p - ReynIsle; d.y = 0f; return d.magnitude < ReynIsleR + 4f && p.y > -1f; }

        // the canoe: from the west canal by the water stair, down and out past the causeway's west side, to the jetty
        static readonly Vector3[] ReynRoute =
        {
            new Vector3(-33.4f, -1.45f, -21f), new Vector3(-33.2f, -1.45f, -33f), new Vector3(-41f, -1.45f, -40.5f),
            new Vector3(-52f, -1.45f, -41f), new Vector3(-58.4f, -1.45f, -40f)
        };
        static readonly Vector3 ReynPier = new Vector3(-37.2f, 0f, -21f), ReynLanding = new Vector3(-61.2f, 0.05f, -40f);

        /// <summary>The islet, its jetty, the canal pier and the canoe (always built), and the camp itself (a district).</summary>
        void BuildReynCamp(Transform root)
        {
            var s = Holder(root, "ReynCampShell");
            var c = ReynIsle;
            // the islet: sand on a stone base, a pale shallow ring round it, reeds and a lone cypress
            Round("ReynIslet", mSand, s, c + new Vector3(0f, -3f, 0f), ReynIsleR, 3f, 40, 4f);
            var shallows = Piece("ReynShallows", Meshes.Disc(ReynIsleR + 3f, 40, 3f), mSand, s);
            shallows.transform.position = c + new Vector3(0f, -2.4f, 0f);
            for (int k = 0; k < 6; k++)
            {
                float a = 0.6f + k * 0.95f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f)) < 25f) continue;   // keep the jetty side clear
                Reeds(s, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (ReynIsleR + 0.6f) + new Vector3(0f, -1.6f, 0f), 70 + k);
            }
            Cypress(s, c + new Vector3(-6.2f, 0f, -6.4f), 77);
            // a ring of invisible barriers round the shore, open where the jetty runs out east
            const int seg = 20;
            for (int i = 0; i < seg; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / seg;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f)) < 8f) continue;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                RotBarrier(c + dir * (ReynIsleR - 0.3f), 90f - a * Mathf.Rad2Deg, 2f * ReynIsleR * Mathf.Sin(Mathf.PI / seg) + 0.4f, 0f, 1.6f, 0.3f);
            }
            // the jetty
            Block("ReynJetty", mWood, s, c.x + ReynIsleR - 0.8f, c.x + ReynIsleR + 3.4f, -0.3f, 0f, c.z - 0.8f, c.z + 0.8f, 1f);
            for (int k = 0; k < 3; k++)
                for (int side = -1; side <= 1; side += 2)
                    Round("JettyPost", mWood, s, new Vector3(c.x + ReynIsleR + k * 1.6f, -2f, c.z + side * 0.85f), 0.11f, 2.3f, 8, 1f, false);
            Barrier(c.x + ReynIsleR - 0.3f, c.x + ReynIsleR + 3.4f, 0f, 1.6f, c.z - 1.1f, c.z - 0.8f);
            Barrier(c.x + ReynIsleR - 0.3f, c.x + ReynIsleR + 3.4f, 0f, 1.6f, c.z + 0.8f, c.z + 1.1f);
            Barrier(c.x + ReynIsleR + 3.4f, c.x + ReynIsleR + 3.7f, 0f, 1.6f, c.z - 1.1f, c.z + 1.1f);
            // the pier on the west canal, beside the water stair, and the canoe
            Block("ReynPier", mWood, s, -36.2f, -34.6f, -1.2f, 0f, -22.2f, -19.8f, 1f);
            Round("ReynPierPost", mWood, s, new Vector3(-34.75f, -1.8f, -22f), 0.13f, 2.6f, 8, 1f, false);
            Round("ReynPierPost", mWood, s, new Vector3(-34.75f, -1.8f, -20f), 0.13f, 2.6f, 8, 1f, false);
            Canoe(s, ReynRoute[0], 0f, false);
            var boat = canoes[canoes.Count - 1];
            boat.route = ReynRoute; boat.dockA = ReynPier; boat.dockB = ReynLanding; boat.yawA = 90f; boat.yawB = 270f; boat.trip = "To Reyn's camp";
            NameRoom("Reyn's Camp", c.x - ReynIsleR - 1f, c.x + ReynIsleR + 4f, c.z - ReynIsleR - 1f, c.z + ReynIsleR + 1f, -1f, 4f);
            AddDistrict("ReynCamp", Rect.MinMaxRect(c.x - 50f, c.z - 45f, c.x + 45f, c.z + 45f), BuildReynCampInside);
        }

        void BuildReynCampInside(Transform d)
        {
            var s = Holder(d, "ReynCampStatic");
            var c = ReynIsle;
            var hide = Lit(CityTex.Cloth(), C(176, 140, 98));
            var leather = Lit(null, C(120, 78, 48));
            var clay = Lit(CityTex.Plaster(), C(190, 120, 80));

            // the windbreak: a low arc of stacked stones on the west, hides lashed along the top
            for (int k = 0; k < 9; k++)
            {
                float a = (145f + k * 9f) * Mathf.Deg2Rad;
                var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6.8f;
                RotBlock("Windbreak", mStoneDark, s, at, 90f - a * Mathf.Rad2Deg, 1.15f, 0f, 1.05f, 0.5f, true);
                RotBlock("WindbreakHide", hide, s, at + new Vector3(0f, 0f, 0f), 90f - a * Mathf.Rad2Deg, 1.1f, 1.05f, 1.35f, 0.12f, false);
            }
            LookAt("Look at the windbreak", c + new Vector3(-5.2f, 0f, 1.6f), "Flat stones stacked waist high, hides lashed over the top. There's barely a breeze on the lake. He built it anyway.");

            // the lean-to: two poles, a sloping hide, the bedroll and a folded blanket under it
            var lt = c + new Vector3(-4.6f, 0f, -0.6f);
            Round("LeanPole", mWood, s, lt + new Vector3(0.9f, 0f, -1.1f), 0.06f, 1.7f, 8, 1f, false);
            Round("LeanPole", mWood, s, lt + new Vector3(0.9f, 0f, 1.1f), 0.06f, 1.7f, 8, 1f, false);
            var roof = RotBlock("LeanHide", hide, s, lt + new Vector3(0.2f, 0f, 0f), 0f, 2.5f, 0f, 0.04f, 1.9f, false);
            roof.transform.position = lt + new Vector3(0.15f, 1.2f, 0f); roof.transform.rotation = Quaternion.Euler(0f, 90f, -33f);
            var bedroll = Piece("Bedroll", Meshes.Cylinder(0.18f, 1.7f, 12, 1f), hide, s);
            bedroll.transform.position = lt + new Vector3(0.1f, 0.18f, -0.85f); bedroll.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            LBlock("Blanket", Lit(CityTex.Cloth(), C(120, 60, 40)), s, lt.x - 0.2f, lt.x + 0.4f, 0f, 0.1f, lt.z + 0.3f, lt.z + 0.9f, 1f);
            LookAt("Look at the bedroll", lt + new Vector3(1.6f, 0f, 0.2f), "One bedroll, rolled tight, and a blanket folded into a perfect square. No bed. Beds are for people who plan to stay asleep.");

            // the star chart: stars pricked through a hide on a frame, pegged to the lean-to's side
            var chart = Piece("StarChart", Meshes.Quad(1.3f, 0.95f, 0f), Unlit(PersonalTex.StarChart(), Dim(Color.white), 2002), s);
            chart.transform.position = lt + new Vector3(0.95f, 0.5f, 1.1f); chart.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // facing the fire
            LookAt("Look at the star chart", lt + new Vector3(2.0f, 0f, 1.4f), "Stars pricked through a stretched hide, so the firelight shines through them. One small group is circled in charcoal: the Lost Deer.");

            // the jar of desert sand on a crate by the bedroll
            var crate = c + new Vector3(-3.2f, 0f, 1.9f);
            LBlock("Crate", mWood, s, crate.x - 0.35f, crate.x + 0.35f, 0f, 0.5f, crate.z - 0.3f, crate.z + 0.3f, 1f, true);
            Round("SandJar", clay, s, crate + new Vector3(0f, 0.5f, 0f), 0.13f, 0.26f, 10, 1f, false);
            Round("SandJarLid", leather, s, crate + new Vector3(0f, 0.76f, 0f), 0.11f, 0.04f, 10, 1f, false);
            LookAt("Look at the jar of sand", crate + new Vector3(0.9f, 0f, 0.6f), "A small clay jar of pale, fine sand. It's from the dry country. He has never opened it here, not once.");

            // the fire: a ring of lake stones, embers, a few logs, a low flame
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2f / 9f;
                var st = Piece("FireStone", Meshes.Rock(0.2f, 300 + k, 0.3f), mStoneDark, s);
                st.transform.position = c + new Vector3(Mathf.Cos(a) * 0.62f, 0.08f, Mathf.Sin(a) * 0.62f);
            }
            var coals = Piece("Embers", Meshes.Disc(0.5f, 14, 1f), Unlit(Soft, new Color(1f, 0.45f, 0.15f, 0.9f), 2980), s);
            coals.transform.position = c + new Vector3(0f, 0.05f, 0f);
            for (int k = 0; k < 3; k++)
            {
                var log = RotBlock("FireLog", mBark, s, c + new Vector3(0f, 0.04f, 0f), k * 60f, 0.12f, 0f, 0.12f, 0.8f, false);
                log.transform.rotation = Quaternion.Euler(18f, k * 60f, 0f);
            }
            Torch(d, c + new Vector3(0f, 0.3f, 0f), 10f, 0.7f, 0f);
            LookAt("Look at the fire", c + new Vector3(1.1f, 0f, -1.2f), "A ring of lake stones round a small fire, kept low. Out on the dunes, a big fire tells everyone where you are.");

            // five water jars, all within reach of the bedroll
            for (int k = 0; k < 5; k++)
            {
                float a = (110f + k * 26f) * Mathf.Deg2Rad;
                Round("WaterJar", clay, s, c + new Vector3(Mathf.Cos(a) * 2.4f, 0f, Mathf.Sin(a) * 2.4f), 0.2f + (k % 2) * 0.04f, 0.5f + (k % 3) * 0.08f, 10, 1f, true);
            }
            LookAt("Look at the water jars", c + new Vector3(-1.2f, 0f, 1.4f), "Five jars of water, all full, all within reach of the bedroll. Water, always. Even surrounded by a lake.");

            // his father's bow and waterskin on a post
            var post = c + new Vector3(-2.4f, 0f, -3f);
            Round("FatherPost", mWood, s, post, 0.09f, 2.2f, 8, 1f, true);
            LBlock("Peg", mWood, s, post.x - 0.02f, post.x + 0.3f, 1.7f, 1.75f, post.z - 0.02f, post.z + 0.02f, 1f);
            var bow = Piece("FatherBow", Meshes.Box(0.05f, 1.3f, 0.05f, 1f), Lit(CityTex.Wood(), C(110, 70, 40)), s);
            bow.transform.position = post + new Vector3(0.22f, 0.95f, 0.05f); bow.transform.rotation = Quaternion.Euler(0f, 0f, 6f);
            var skin = Piece("Waterskin", Meshes.Rock(0.18f, 310, 0.1f), leather, s);
            skin.transform.position = post + new Vector3(-0.15f, 1.3f, 0.12f); skin.transform.localScale = new Vector3(0.8f, 1.3f, 0.6f);
            LookAt("Look at the bow and waterskin", post + new Vector3(1.1f, 0f, 0.6f), "An old recurve bow, its grip worn smooth by a hand bigger than Reyn's, and a cracked leather waterskin. Both hang where he can see them from the bedroll.");

            // the tracking wall: a board on two posts facing the fire
            var wall = c + new Vector3(2.4f, 0f, -3.4f);
            float wyaw = Mathf.Atan2(c.x - wall.x, c.z - wall.z) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                var p = wall + Quaternion.Euler(0f, wyaw, 0f) * new Vector3(side * 1.15f, 0f, 0f);
                Round("WallPost", mWood, s, p, 0.07f, 1.9f, 8, 1f, true);
            }
            var board = Piece("TrackingWall", Meshes.Quad(2.2f, 1.3f, 0f), Unlit(PersonalTex.TrackingWall(), Dim(Color.white), 2002), s);
            board.transform.position = wall + new Vector3(0f, 0.5f, 0f); board.transform.rotation = Quaternion.Euler(0f, wyaw + 180f, 0f);
            LookAt("Look at the tracking wall", wall + Quaternion.Euler(0f, wyaw, 0f) * new Vector3(0f, 0f, 1.3f), "Iron arrowheads, clay casts of footprints, and a map of the jungle's edge, all joined by red cord. Every cord ends at the same blank space.");

            // the workbench by the jetty: feathers, half-made arrows, a whetstone, a bow rack
            var wb = c + new Vector3(5.2f, 0f, 2.4f);
            LBlock("Workbench", mWood, s, wb.x - 0.9f, wb.x + 0.9f, 0f, 0.8f, wb.z - 0.4f, wb.z + 0.4f, 1f, true);
            for (int k = 0; k < 6; k++)
                LBlock("HalfArrow", Lit(CityTex.Wood(), C(200, 170, 120)), s, wb.x - 0.7f + k * 0.08f, wb.x - 0.68f + k * 0.08f, 0.8f, 0.82f, wb.z - 0.3f, wb.z + 0.3f, 1f);
            var feathers = Lit(null, C(90, 70, 60));
            for (int k = 0; k < 5; k++)
            {
                var f = Piece("Feather", Meshes.FlatQuad(0.05f, 0.22f), feathers, s);
                f.transform.position = new Vector3(wb.x + 0.1f + k * 0.1f, 0.81f, wb.z);
            }
            var whet = Piece("Whetstone", Meshes.Rock(0.12f, 320, 0.05f), mStoneDark, s);
            whet.transform.position = wb + new Vector3(0.6f, 0.86f, 0.15f); whet.transform.localScale = new Vector3(1.4f, 0.5f, 0.8f);
            LBlock("BowRack", mWood, s, wb.x - 0.9f, wb.x + 0.9f, 0f, 1.5f, wb.z + 0.6f, wb.z + 0.7f, 1f, true);
            for (int k = 0; k < 2; k++)
            {
                var rb = Piece("RackBow", Meshes.Box(0.04f, 1.25f, 0.04f, 1f), Lit(CityTex.Wood(), C(130, 84, 50)), s);
                rb.transform.position = new Vector3(wb.x - 0.4f + k * 0.8f, 0.15f, wb.z + 0.57f); rb.transform.rotation = Quaternion.Euler(0f, 0f, 4f);
            }
            LookAt("Look at the workbench", wb + new Vector3(0f, 0f, -1.2f), "Feathers sorted by length, a row of half-made arrows and a whetstone worn into a curve. Every arrow on the rack is finished. Every one on the bench is not.");
            Merge(s);
        }

        // ---------- Pip's stable loft (owner's choices, 20 Dec): a small stable on a platform south of the market, a dog and turkeys
        // and four hens downstairs, Pip's hayloft up a narrow stair. Lines approved by the owner 20 Dec. Pip is there at bedtime, 20:00 to 21:59. ----------

        const float SBx0 = 34.4f, SBx1 = 43.2f, SBz0 = -38.8f, SBz1 = -32f, LoftY = 2.65f;
        class Critter { public Transform t; public Vector3 home; public float phase; public bool hen; }
        readonly List<Critter> critters = new List<Critter>();

        static bool InPipLoft(Vector3 p) { return p.x > SBx0 && p.x < SBx1 && p.z > SBz0 && p.z < SBz1 && p.y > LoftY - 0.6f; }

        void BuildPipLoft(Transform root)
        {
            critters.Clear();
            var s = Holder(root, "PipStable");
            var st = Holder(s, "PipStatic");
            var straw = mStraw ?? mWood;
            // the platform south of the market, low walls round it (the market's south wall has a gap at x 37.4..39.6)
            Block("StablePlatform", mStoneDark, st, 33.6f, 44f, -6f, 0f, -39.6f, MZ0, 3f);
            Block("StablePaving", mPaving, st, 33.6f, 44f, 0f, 0.01f, -39.6f, MZ0, 3f, false);
            Block("PlatformEdge", mStoneDark, st, 33.6f, 34f, 0f, 0.9f, -39.6f, MZ0, 1f);
            Block("PlatformEdge", mStoneDark, st, 43.6f, 44f, 0f, 0.9f, -39.6f, -36f, 1f);   // open at z -36..-32 to the bridge into the stonemasons' quarter
            Block("PlatformEdge", mStoneDark, st, 43.6f, 44f, 0f, 0.9f, -32f, MZ0, 1f);
            Block("PlatformEdge", mStoneDark, st, 33.6f, 44f, 0f, 0.9f, -39.6f, -39.2f, 1f);

            // the stable: plank walls on three sides, open in front between posts; the loft walls above; a straw gable roof
            Block("StableW", mWood, st, SBx0, SBx0 + 0.2f, 0f, 4.6f, SBz0, SBz1, 1.5f);
            Block("StableE", mWood, st, SBx1 - 0.2f, SBx1, 0f, 4.6f, SBz0, SBz1, 1.5f);
            Block("StableS", mWood, st, SBx0, SBx1, 0f, 4.6f, SBz0, SBz0 + 0.2f, 1.5f);
            for (int k = 0; k < 4; k++)
            {
                float x = SBx0 + 0.25f + k * (SBx1 - SBx0 - 0.5f) / 3f;
                Block("StablePost", mWood, st, x - 0.12f, x + 0.12f, 0f, LoftY, SBz1 - 0.25f, SBz1, 1f);
            }
            // the loft floor (with the stair's hole on the east side) and the loft's front wall with its window
            Block("LoftFloor", mWood, st, SBx0, 41.9f, LoftY - 0.15f, LoftY, SBz0, SBz1, 1.5f);
            Block("LoftFloorE", mWood, st, 41.9f, SBx1, LoftY - 0.15f, LoftY, SBz0, -36.4f, 1.5f);
            Block("LoftFront", mWood, st, SBx0, 37f, LoftY, 4.6f, SBz1 - 0.2f, SBz1, 1.5f);
            Block("LoftFront", mWood, st, 40f, SBx1, LoftY, 4.6f, SBz1 - 0.2f, SBz1, 1.5f);
            Block("LoftFront", mWood, st, 37f, 40f, LoftY, 3.3f, SBz1 - 0.2f, SBz1, 1.5f);
            Block("LoftFront", mWood, st, 37f, 40f, 4.3f, 4.6f, SBz1 - 0.2f, SBz1, 1.5f);
            Block("Windowsill", mWood, st, 37f, 40f, 3.25f, 3.32f, SBz1 - 0.35f, SBz1 + 0.05f, 1f, false);
            Barrier(41.8f, 41.9f, LoftY, LoftY + 1.4f, -36.4f, SBz1);   // the loft's edge beside the stair hole
            float ridge = 6.1f, mid = (SBz0 + SBz1) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var roofSlab = Piece("StableRoof", Meshes.Box(SBx1 - SBx0 + 0.6f, 0.18f, 4.3f, 2f), straw, st);
                roofSlab.transform.position = new Vector3((SBx0 + SBx1) * 0.5f, 5.3f, mid + side * 1.7f);
                roofSlab.transform.rotation = Quaternion.Euler(side * -32f, 0f, 0f);
            }
            Block("RoofRidge", mWood, st, SBx0 - 0.3f, SBx1 + 0.3f, ridge - 0.1f, ridge + 0.1f, mid - 0.12f, mid + 0.12f, 1f, false);
            // the gable ends: stepped plank triangles
            for (int k = 0; k < 4; k++)
            {
                float hw = 3.2f - k * 0.8f;
                Block("Gable", mWood, st, SBx0, SBx0 + 0.2f, 4.6f + k * 0.38f, 4.98f + k * 0.38f, mid - hw, mid + hw, 1f, false);
                Block("Gable", mWood, st, SBx1 - 0.2f, SBx1, 4.6f + k * 0.38f, 4.98f + k * 0.38f, mid - hw, mid + hw, 1f, false);
            }
            // the stair up the inside of the east wall, from the front (north) to the loft at the back
            for (int i = 0; i < 10; i++)
            {
                float za = -32.4f - i * 0.4f;
                Block("StableStep", mWood, st, 41.9f, 43.0f, 0f, (i + 1) * LoftY / 10f, za - 0.4f, za, 1f);
            }
            Barrier(41.75f, 41.9f, 0f, 3.4f, -36.4f, -32.4f);   // the stair's open side

            // downstairs: the dog pen (west) and the turkey coop (east) (owner, 26 Dec: no goats or chickens before the Spanish)
            var fence = Lit(CityTex.Wood(), C(150, 110, 70));
            Block("PenFence", fence, st, SBx0 + 0.2f, 38.6f, 0f, 0.9f, -34.2f, -34.05f, 1f);
            Block("PenFence", fence, st, 38.45f, 38.6f, 0f, 0.9f, SBz0 + 0.2f, -34.05f, 1f);
            LBlock("PenHay", straw, st, SBx0 + 0.3f, 36.4f, 0f, 0.35f, SBz0 + 0.3f, -37.4f, 1f);
            LBlock("Coop", mWood, st, 39.2f, 41.4f, 0f, 1.2f, SBz0 + 0.25f, -37.2f, 1f, true);
            LBlock("CoopRoof", mRed, st, 39.1f, 41.5f, 1.2f, 1.32f, SBz0 + 0.2f, -37.1f, 1f);
            LBlock("CoopDoor", Lit(null, C(30, 20, 16)), st, 39.9f, 40.6f, 0f, 0.55f, -37.22f, -37.18f, 1f);
            var white = Lit(null, C(236, 230, 220)); var brown = Lit(null, C(150, 100, 62)); var dark = Lit(null, C(40, 32, 28));
            Dog(s, new Vector3(36.2f, 0f, -36.0f), Lit(null, C(60, 52, 50)), dark, 0);   // a hairless xoloitzcuintli
            var comb = Lit(null, C(200, 40, 30)); var hen = Lit(null, C(70, 52, 40)); var henW = Lit(null, C(110, 84, 60));
            for (int h = 0; h < 3; h++)
            {
                var t = new GameObject("Turkey").transform; t.SetParent(s, false);
                var home = new Vector3(39.5f + h * 0.7f, 0f, -36.6f + (h % 2) * 0.9f);
                t.position = home;
                var body = Piece("TurkeyBody", Meshes.Rock(0.22f, 400 + h, 0.1f), h % 2 == 0 ? hen : henW, t);
                body.transform.localPosition = new Vector3(0f, 0.32f, 0f); body.transform.localScale = new Vector3(0.9f, 0.95f, 1.2f);
                var fan = Piece("TurkeyTail", Meshes.Box(0.42f, 0.34f, 0.03f, 1f), henW, t);
                fan.transform.localPosition = new Vector3(0f, 0.5f, -0.24f); fan.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
                var head = Piece("TurkeyHead", Meshes.Rock(0.06f, 410 + h, 0.05f), Lit(null, C(150, 170, 200)), t);
                head.transform.localPosition = new Vector3(0f, 0.6f, 0.22f);
                LBlock("Wattle", comb, t, -0.015f, 0.015f, 0.5f, 0.58f, 0.24f, 0.28f, 1f);
                critters.Add(new Critter { t = t, home = home, phase = h * 1.7f, hen = true });
            }
            LookAt("Look at the turkeys and the dog", new Vector3(38.9f, 0f, -33.3f), "A small hairless dog who looks at you like you owe him something, and three turkeys who gobble at every footstep on the stair.");

            // the loft: Pip's hay nest, the list, the drawing, the shelf of home things, the armor, kites, buttons, book, rolls
            float y = LoftY;
            var nest = Piece("HayNest", Meshes.Rock(1.0f, 420, 0.2f), straw, st);
            nest.transform.position = new Vector3(35.9f, y - 0.05f, -37.7f); nest.transform.localScale = new Vector3(1.4f, 0.35f, 1.0f);
            var blanket = Piece("Blanket", Meshes.FlatQuad(1.3f, 1.0f), Lit(CityTex.Cloth(), C(90, 130, 170)), st);
            blanket.transform.position = new Vector3(36.0f, y + 0.33f, -37.6f); blanket.transform.rotation = Quaternion.Euler(0f, 12f, 4f);
            var bookL = Piece("BookPage", Meshes.FlatQuad(0.22f, 0.3f), Unlit(PersonalTex.DragonPage(), Dim(Color.white), 2452), st);
            bookL.transform.position = new Vector3(36.5f, y + 0.36f, -37.3f); bookL.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
            LookAt("Look at the bed", new Vector3(37.6f, y, -36.6f), "A nest of hay with a patched blanket on top, shaped exactly like a curled-up rabbit. There's a dent where his helmet goes at night.");
            LookAt("Look at the picture book", new Vector3(37.1f, y, -37.6f), "A picture book about Quetzalcoatl, the feathered serpent, worn soft at the corners. It's open at the page where the warrior wins. That page is worn softest of all.");
            var list = Piece("NightlyList", Meshes.Quad(0.8f, 1.0f, 0f), Unlit(PersonalTex.NightList(), Dim(Color.white), 2002), st);
            list.transform.position = new Vector3(35.6f, y + 0.85f, SBz0 + 0.22f);
            LookAt("Look at the list", new Vector3(35.6f, y, -37.9f + 1.0f), "Every name in the palace in wobbly glyphs, each with a column of ticks. One tick per night, for every single one who came back. Yours is the longest column.");
            var drawing = Piece("HomeDrawing", Meshes.Quad(0.7f, 0.5f, 0f), Unlit(PersonalTex.HomeDrawing(), Dim(Color.white), 2002), st);
            drawing.transform.position = new Vector3(36.6f, y + 1.1f, SBz0 + 0.22f);
            LookAt("Look at the drawing", new Vector3(36.8f, y, -37.0f), "Crayon hills, a crooked house, a round sun, and a lot of rabbits. Someone has added a tall warrior standing beside the house.");
            Block("Shelf", mWood, st, SBx0 + 0.2f, SBx0 + 0.55f, y + 0.75f, y + 0.81f, -36.6f, -35.2f, 1f, false);
            var carving = Piece("CharredRabbit", Meshes.Rock(0.09f, 430, 0.15f), Lit(null, C(45, 34, 28)), st);
            carving.transform.position = new Vector3(SBx0 + 0.38f, y + 0.9f, -36.2f); carving.transform.localScale = new Vector3(0.8f, 1.3f, 0.8f);
            for (int e = -1; e <= 1; e += 2) LBlock("Ear", Lit(null, C(60, 44, 34)), st, SBx0 + 0.36f + e * 0.03f - 0.012f, SBx0 + 0.36f + e * 0.03f + 0.012f, y + 0.98f, y + 1.1f, -36.21f, -36.19f, 1f);
            Round("SoilJar", Lit(CityTex.Plaster(), C(170, 120, 80)), st, new Vector3(SBx0 + 0.38f, y + 0.81f, -35.6f), 0.1f, 0.2f, 10, 1f, false);
            Round("JarCloth", Lit(CityTex.Cloth(), C(220, 210, 190)), st, new Vector3(SBx0 + 0.38f, y + 1.01f, -35.6f), 0.11f, 0.02f, 10, 1f, false);
            LookAt("Look at the carving", new Vector3(SBx0 + 1.3f, y, -36.4f), "A little wooden rabbit, blackened on one side. It's the only thing he brought out of his village. He keeps it facing the window.");
            LookAt("Look at the jar of soil", new Vector3(SBx0 + 1.3f, y, -35.2f), "Dark hill-country soil in a jar with a cloth tied over the top. Pressed on the cloth, a thumbprint.");
            // Bartholomew's armor on its stand by the window, left half polished, right half not; Pip's helmet and sword
            var stand = new Vector3(35.6f, y, -32.8f);
            Round("ArmorPost", mWood, st, stand, 0.06f, 1.4f, 8, 1f, false);
            var shiny = RenderKit.Lit(null, C(210, 214, 220), 0.85f, 0.9f);
            var dull = RenderKit.Lit(null, C(150, 150, 150), 0.25f, 0.6f);
            LBlock("BreastplateL", shiny, st, stand.x - 0.3f, stand.x, y + 0.9f, y + 1.5f, stand.z - 0.15f, stand.z + 0.15f, 1f);
            LBlock("BreastplateR", dull, st, stand.x, stand.x + 0.3f, y + 0.9f, y + 1.5f, stand.z - 0.15f, stand.z + 0.15f, 1f);
            var helm = Piece("PipHelmet", Meshes.Rock(0.24f, 440, 0.02f), dull, st);
            helm.transform.position = new Vector3(stand.x + 0.5f, y + 0.25f, stand.z); helm.transform.localScale = new Vector3(1f, 0.85f, 1f);
            var sword = Piece("WoodenSword", Meshes.Box(0.06f, 0.9f, 0.02f, 1f), Lit(CityTex.Wood(), C(190, 150, 100)), st);
            sword.transform.position = new Vector3(stand.x - 0.55f, y, stand.z + 0.05f); sword.transform.rotation = Quaternion.Euler(0f, 0f, -12f);
            LookAt("Look at the armor", new Vector3(stand.x + 0.2f, y, stand.z - 1.1f), "Sir Bartholomew's armor, the left half polished to a mirror and the right half not yet. A rag hangs off the gauntlet, waiting.");
            LookAt("Look at the helmet and sword", new Vector3(stand.x - 0.6f, y, stand.z - 1.6f), "A helmet three sizes too big, stuffed with straw so it stays on, and a wooden sword with \"SIR PIP\" scratched along the blade.");
            // buttons on the sill, kites from the rafters, the honey rolls behind the hay
            Round("ButtonJar", RenderKit.Lit(null, C(200, 220, 225), 0.9f), st, new Vector3(38.6f, 3.32f, -32.2f), 0.09f, 0.16f, 10, 1f, false);
            LookAt("Look at the jar of beads", new Vector3(38.6f, y, -33.0f), "Beads of shell, bone, copper and one real gold one, sorted by shininess. The gold one has its own little cloth.");
            Color[] kiteCols = { new Color(0.85f, 0.25f, 0.2f, 1f), new Color(0.95f, 0.8f, 0.3f, 1f), new Color(0.3f, 0.6f, 0.75f, 1f) };
            for (int k = 0; k < 3; k++)
            {
                var holder = new GameObject("KiteHang").transform; holder.SetParent(s, false);
                holder.position = new Vector3(36.4f + k * 1.6f, 4.75f, -35.6f + (k % 2) * 0.8f);
                var kite = Piece(k == 1 ? "SirFlaps" : "Kite", Meshes.Quad(0.8f, 0.9f, 1f), Unlit(PersonalTex.Kite(k == 1), Dim(kiteCols[k]), 2453), holder);
                swayFlags.Add(kite.transform);
            }
            LookAt("Look at the kites", new Vector3(38.2f, y, -35.2f), "Paper kites hang from the rafters like sleeping bats. The lopsided eagle in the middle has a name stitched on its tail: Sir Flaps.");
            Round("RollBasket", Lit(CityTex.Wood(), C(200, 160, 100)), st, new Vector3(37.6f, y, -38.3f), 0.26f, 0.22f, 10, 1f, false);
            for (int k = 0; k < 4; k++)
            {
                var roll = Piece("HoneyRoll", Meshes.Rock(0.07f, 450 + k, 0.1f), Lit(null, C(210, 160, 80)), st);
                roll.transform.position = new Vector3(37.5f + (k % 2) * 0.14f, y + 0.25f, -38.35f + (k / 2) * 0.12f);
            }
            LookAt("Look at the honey rolls", new Vector3(38.6f, y, -37.9f), "A basket of honey rolls from the market, hidden behind the hay. You can see it from the stair. Everyone can see it from the stair.");
            Torch(s, new Vector3(40.6f, y + 1.2f, -38.5f), 6f, 0.22f);
            Merge(st);
            NameRoom("Tochin's Loft", SBx0, SBx1, SBz0, SBz1, LoftY - 0.6f, 5f);
            NameRoom("The Stable", SBx0, SBx1, SBz0, SBz1, -1f, LoftY - 0.6f);
        }

        /// <summary>A small hairless dog (a xoloitzcuintli) in the stable pen; his head nods like a dog listening.</summary>
        void Dog(Transform root, Vector3 at, Material coat, Material dark, int seed)
        {
            var t = new GameObject("Dog").transform; t.SetParent(root, false);
            t.position = at; t.rotation = Quaternion.Euler(0f, 70f + seed * 140f, 0f);
            var body = Piece("DogBody", Meshes.Rock(0.28f, 460 + seed, 0.1f), coat, t);
            body.transform.localPosition = new Vector3(0f, 0.4f, 0f); body.transform.localScale = new Vector3(0.65f, 0.7f, 1.3f);
            for (int l = 0; l < 4; l++)
                LBlock("DogLeg", dark, t, (l % 2 == 0 ? -0.11f : 0.08f), (l % 2 == 0 ? -0.08f : 0.11f), 0f, 0.28f, (l < 2 ? 0.18f : -0.22f), (l < 2 ? 0.22f : -0.18f), 1f);
            var tail = Piece("DogTail", Meshes.Box(0.03f, 0.03f, 0.22f, 1f), dark, t);
            tail.transform.localPosition = new Vector3(0f, 0.5f, -0.42f); tail.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var head = new GameObject("DogHead").transform; head.SetParent(t, false); head.localPosition = new Vector3(0f, 0.58f, 0.38f);
            var hd = Piece("Head", Meshes.Rock(0.13f, 470 + seed, 0.05f), coat, head);
            hd.transform.localScale = new Vector3(0.8f, 0.85f, 1.3f);
            for (int e = -1; e <= 1; e += 2)
            {
                var ear = Piece("Ear", Meshes.Box(0.05f, 0.14f, 0.02f, 1f), coat, head);
                ear.transform.localPosition = new Vector3(e * 0.07f, 0.12f, -0.03f); ear.transform.localRotation = Quaternion.Euler(0f, 0f, e * -12f);
            }
            critters.Add(new Critter { t = head, home = head.localPosition, phase = seed * 2.3f, hen = false });
        }

        /// <summary>Turkeys pecking and the dog listening (called from UpdatePalace).</summary>
        void UpdateCritters(float dt)
        {
            float t = Time.time;
            foreach (var c in critters)
            {
                if (c.t == null) continue;
                if (c.hen)
                {
                    float peck = Mathf.Max(0f, Mathf.Sin(t * 3.1f + c.phase * 3f)) ;
                    c.t.position = c.home + new Vector3(Mathf.Sin(t * 0.3f + c.phase) * 0.25f, 0f, Mathf.Cos(t * 0.23f + c.phase) * 0.2f);
                    c.t.rotation = Quaternion.Euler(peck * 35f, Mathf.Sin(t * 0.3f + c.phase) * 90f, 0f);
                }
                else c.t.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f + c.phase) * 8f + 6f, Mathf.Sin(t * 0.4f + c.phase) * 20f, 0f);
            }
        }

        // ---------- Bram's training yard (owner's choices, 20 Dec): on the mainland shore about 480 m west of the city,
        // reached by the West Causeway from the back of Vesper's alley, by canoe beside it, or by the map board.
        // Training gear only; Bram trains there at dawn, 5:00 to 7:59. Lines approved 20 Dec. ----------

        // "A tighter city" (owner's plan, 20 Dec): the shore came in from x -478 to -252, about 70 m past the west wall, and
        // everything beyond it (the mainland, the hills, the mountain and the far range) came in by the same WestIn.
        const float WestIn = 226f + WestCut;   // and 42 more when the west wall came in (step 3)
        const float ShoreX = -478f + WestIn, CwZ0 = -18.25f, CwZ1 = -14.25f, CwX1 = -50.3f;   // the causeway: x ShoreX..CwX1, z CwZ0..CwZ1
        const float YX0 = ShoreX - 52f, YZ0 = -34f, YZ1 = 14f;                               // the yard's walkable ground: x YX0..ShoreX
        static Vector3 BramRing { get { return new Vector3(ShoreX - 24f, 0f, -8f); } }   // a property, not a static field: the Outings list (another file) reads it while statics are still being set, and a field read then was still zero, so Bram's yard outing put you at the courtyard fountain
        static readonly Vector3[] BramRoute = { new Vector3(-54.4f, -1.45f, -12.8f), new Vector3(-120f, -1.45f, -12.8f), new Vector3(ShoreX + 2.6f, -1.45f, -12.8f) };
        static readonly Vector3 BramPier = new Vector3(-52.4f, 0f, -13.0f), BramJetty = new Vector3(ShoreX + 1.6f, 0f, -11.2f);

        static bool InBramYard(Vector3 p) { return p.x > YX0 - 1f && p.x < ShoreX + 1f && p.z > YZ0 - 1f && p.z < YZ1 + 1f && p.y > -1f; }

        /// <summary>The mainland shore, the causeway, the piers and the canoe (always built); the yard is a district.</summary>
        void BuildBramYard(Transform root)
        {
            var s = Holder(root, "Mainland");
            var st = Holder(s, "MainlandStatic");
            // the mainland: grass running back toward the mountains, a sand beach, a shelf under the shallows
            Block("Mainland", mGrass, st, -830f + WestIn, ShoreX - 14f, -6f, 0f, -560f, 520f, 12f);   // longer north and south now it's closer
            Block("Beach", mSand, st, ShoreX - 14f, ShoreX, -6f, 0.02f, -560f, 520f, 6f);
            Block("Shelf", mSand, st, ShoreX, ShoreX + 6f, -6f, -2.15f, -560f, 520f, 6f, false);
            var rng = new System.Random(81);
            for (int k = 0; k < 14; k++)   // low hills rolling back from the beach
            {
                var hill = Piece("Hill", Meshes.Rock(30f + (float)rng.NextDouble() * 40f, 500 + k, 0.15f), mGrass, st);
                float z = -300f + k * 44f + (float)rng.NextDouble() * 20f;
                hill.transform.position = new Vector3(-600f + WestIn - (float)rng.NextDouble() * 160f, -14f, z);
                hill.transform.localScale = new Vector3(1.6f, 0.45f, 1.2f);
            }
            for (int k = 0; k < 70; k++)   // trees along the shore and behind the yard, none on the yard or the beach
            {
                float x = ShoreX - 18f - (float)rng.NextDouble() * 110f, z = -260f + (float)rng.NextDouble() * 520f;
                if (x > YX0 - 6f && z > YZ0 - 6f && z < YZ1 + 6f) continue;
                float th = 5f + (float)rng.NextDouble() * 3f;
                // stylized models when present (pines further back, toward the mountain), else the code-made tree
                if (NatureTree(st, new Vector3(x, 0f, z), 520 + k, x < ShoreX - 60f ? th * 1.4f : x > ShoreX - 40f ? th * 1.2f : th, x < ShoreX - 60f, x > ShoreX - 40f)) continue;   // palms along the beach
                var tree = Piece("Tree", Meshes.Rock(1.8f + (float)rng.NextDouble() * 1.4f, 520 + k, 0.3f), mLeaves, st);
                tree.transform.position = new Vector3(x, 1.6f, z);
                Block("Trunk", mBark ?? mWood, st, x - 0.18f, x + 0.18f, 0f, 1.6f, z - 0.18f, z + 0.18f, 1f, false);
            }
            for (int k = 0; k < 8; k++)   // reeds along the waterline
            {
                float z = -60f + k * 13f;
                if (z > CwZ0 - 4f && z < -9f) continue;
                Reeds(st, new Vector3(ShoreX + 1.2f, -1.6f, z), 90 + k);
            }

            // the West Causeway: from the back of Vesper's alley (the west bank's barrier is open there) to the beach
            Block("Causeway", mStoneDark, st, ShoreX - 0.5f, CwX1, -6f, -0.01f, CwZ0, CwZ1, 3f);
            Block("CausewayTop", mPaving, st, ShoreX - 0.5f, CwX1, -0.01f, 0f, CwZ0, CwZ1, 3f, false);
            // the south wall, open at Linden's garden and at the two bridges down into the potters' quarter
            // also open where the west ring's garden strip, quay walk and lane meet it
            float[] cuts = { ShoreX, LGx0, LGx1, -140f, -132f, -116f, -112f, -108f, -104f, -90f, -86f, CwX1 };   // (step 3: the potters' bridges at x -108 and -90)
            for (int k = 0; k + 1 < cuts.Length; k += 2)
            {
                Block("CausewayWallS", mStone, st, cuts[k], cuts[k + 1], 0f, 0.5f, CwZ0, CwZ0 + 0.3f, 2f);
                Barrier(cuts[k], cuts[k + 1], 0f, 1.6f, CwZ0 - 0.3f, CwZ0);
            }
            // the north wall, open at the canoe pier and at the two humped bridges up into the feather-workers' quarter
            float[] cutsN = { ShoreX, -136f, -132f, -116f, -112f, -108f, -104f, -86f, -82f, -53.2f, -51.6f, CwX1 };   // (step 3: the feather-workers' humps at x -108 and -86)   // and at the west ring's humped bridges
            for (int k = 0; k + 1 < cutsN.Length; k += 2)
            {
                Block("CausewayWallN", mStone, st, cutsN[k], cutsN[k + 1], 0f, 0.5f, CwZ1 - 0.3f, CwZ1, 2f);
                Barrier(cutsN[k], cutsN[k + 1], 0f, 1.6f, CwZ1, CwZ1 + 0.3f);
            }
            for (float x = -82f; x > ShoreX + 10f; x -= 32f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side < 0 ? CwZ0 + 0.15f : CwZ1 - 0.15f;
                    Block("CausewayPost", mStone, st, x - 0.25f, x + 0.25f, 0f, 1.5f, z - 0.25f, z + 0.25f, 1f);
                    Block("PostCap", mRed, st, x - 0.3f, x + 0.3f, 1.5f, 1.62f, z - 0.3f, z + 0.3f, 1f, false);
                }
            // the canoe pier on the causeway's north side, by the city, and its jetty on the mainland
            Block("BramPier", mWood, st, -53.2f, -51.6f, -1.2f, 0f, CwZ1, -12.0f, 1f);
            Barrier(-53.5f, -53.2f, 0f, 1.6f, CwZ1, -11.7f); Barrier(-51.6f, -51.3f, 0f, 1.6f, CwZ1, -11.7f); Barrier(-53.5f, -51.3f, 0f, 1.6f, -12.0f, -11.7f);
            Block("BramJetty", mWood, st, ShoreX - 0.5f, ShoreX + 3.4f, -1.2f, 0f, -11.9f, -10.5f, 1f);
            Barrier(ShoreX, ShoreX + 3.4f, 0f, 1.6f, -12.2f, -11.9f); Barrier(ShoreX, ShoreX + 3.4f, 0f, 1.6f, -10.5f, -10.2f); Barrier(ShoreX + 3.4f, ShoreX + 3.7f, 0f, 1.6f, -12.2f, -10.2f);
            for (int k = 0; k < 2; k++) Round("JettyPost", mWood, st, new Vector3(ShoreX + 1.2f + k * 2f, -2f, -10.4f), 0.11f, 2.3f, 8, 1f, false);
            Canoe(s, BramRoute[0], 270f, false);
            var boat = canoes[canoes.Count - 1];
            boat.route = BramRoute; boat.dockA = BramPier; boat.dockB = BramJetty; boat.yawA = 270f; boat.yawB = 270f; boat.trip = "To the mainland"; boat.speed = 9f;

            // the yard's edges: the shore (open at the causeway and the jetty) and invisible walls behind the trees
            Barrier(ShoreX, ShoreX + 0.3f, 0f, 1.6f, YZ0, CwZ0);
            Barrier(ShoreX, ShoreX + 0.3f, 0f, 1.6f, CwZ1, -11.9f);
            Barrier(ShoreX, ShoreX + 0.3f, 0f, 1.6f, -10.5f, YZ1);
            Barrier(YX0 - 0.3f, YX0, 0f, 1.6f, YZ0, YZ1);
            Barrier(YX0, ShoreX, 0f, 1.6f, YZ0 - 0.3f, YZ0);
            Barrier(YX0, ShoreX, 0f, 1.6f, YZ1, YZ1 + 0.3f);
            Merge(st);
            NameRoom("The West Causeway", ShoreX, CwX1, CwZ0 - 0.5f, CwZ1 + 2.5f, -1.5f, 4f);
            NameRoom("Bram's Training Yard", YX0, ShoreX + 4f, YZ0, YZ1, -1.5f, 5f);
            AddDistrict("BramYard", Rect.MinMaxRect(YX0 - 60f, YZ0 - 60f, ShoreX + 70f, YZ1 + 60f), BuildBramYardInside);
        }

        void BuildBramYardInside(Transform d)
        {
            var s = Holder(d, "BramYardStatic");
            var R = BramRing;
            var rope = Lit(CityTex.Cloth(), C(200, 170, 120));
            var cotton = Lit(CityTex.Cloth(), C(236, 230, 214));
            // a path of flat stones from the causeway's end to the ring
            for (int k = 0; k < 9; k++)
            {
                float x = ShoreX - 2f - k * 2.3f, z = -16f + k * 0.9f;
                Block("PathStone", mPaving, s, x - 0.9f, x + 0.9f, 0f, 0.04f, z - 0.8f, z + 0.8f, 1f, false);
            }
            // the sand ring, roped off between eight posts
            var ring = Piece("SandRing", Meshes.Cylinder(5.2f, 0.06f, 40, 3f), mSand, s);
            ring.transform.position = R + new Vector3(0f, 0.01f, 0f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, b = (k + 1) * Mathf.PI / 4f;
                var p = R + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.5f;
                var q = R + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 5.5f;
                Round("RingPost", mWood, s, p, 0.1f, 1.2f, 8, 1f);
                if (k == 0) continue;   // the gap on the east side, toward the causeway
                var mid = (p + q) * 0.5f;
                RotBlock("Rope", rope, s, mid, Mathf.Atan2(q.x - p.x, q.z - p.z) * Mathf.Rad2Deg - 90f, (q - p).magnitude, 0.95f, 1.0f, 0.04f, false);
                RotBlock("Rope", rope, s, mid, Mathf.Atan2(q.x - p.x, q.z - p.z) * Mathf.Rad2Deg - 90f, (q - p).magnitude, 0.55f, 0.6f, 0.04f, false);
            }
            LookAt("Look at the sand ring", R + new Vector3(4.2f, 0f, 1.2f), "A ring of packed sand, raked smooth every morning. At one edge there's a deep groove where Bram always plants his heel to start.");

            // the stone weights, smallest to BOULDER
            for (int k = 0; k < 5; k++)
            {
                float r = 0.16f + k * 0.09f;
                var at = new Vector3(ShoreX - 31f + k * 1.25f, r * 0.7f, -16.4f);
                var w = Piece(k == 4 ? "Boulder" : "Weight", Meshes.Rock(r, 540 + k, 0.12f), mStoneDark, s);
                w.transform.position = at; w.transform.localScale = new Vector3(1f, 0.8f, 1f);
                LBlock("Handle", rope, s, at.x - 0.03f, at.x + 0.03f, at.y + r * 0.6f, at.y + r * 0.6f + 0.12f, at.z - r * 0.5f, at.z + r * 0.5f, 1f);
            }
            LookAt("Look at the stone weights", new Vector3(ShoreX - 28.5f, 0f, -14.8f), "River stones with rope handles, from \"heavy\" to \"why\". The biggest has a name scratched into it: BOULDER.");

            // the sparring dummy, more patch than matting, with a surprised charcoal face
            var dm = R + new Vector3(-3.4f, 0f, 3.2f);
            Round("DummyPost", mWood, s, dm, 0.12f, 1.9f, 8, 1f);
            var body = Piece("DummyBody", Meshes.Cylinder(0.32f, 1.0f, 12, 1f), Lit(CityTex.Cloth(), C(170, 150, 104)), s);
            body.transform.position = dm + new Vector3(0f, 0.65f, 0f);
            var head = Piece("DummyHead", Meshes.Rock(0.24f, 550, 0.05f), Lit(CityTex.Cloth(), C(176, 156, 110)), s);
            head.transform.position = dm + new Vector3(0f, 1.95f, 0f);
            var face = Piece("DummyFace", Meshes.Quad(0.3f, 0.3f, 0f), Unlit(PersonalTex.DummyFace(), Dim(Color.white), 2454), s);
            face.transform.position = dm + new Vector3(0.26f, 1.95f, -0.24f); face.transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            for (int e = -1; e <= 1; e += 2) LBlock("DummyArm", mWood, s, dm.x - 0.06f, dm.x + 0.06f, 1.35f, 1.47f, dm.z + e * 0.3f - 0.32f, dm.z + e * 0.3f + 0.32f, 1f);
            for (int k = 0; k < 3; k++)
            {
                var patch = Piece("Patch", Meshes.Quad(0.22f, 0.18f, 0f), Lit(CityTex.Cloth(), k == 1 ? C(150, 60, 50) : C(110, 120, 90)), s);
                float a = (60f + k * 70f) * Mathf.Deg2Rad;
                patch.transform.position = dm + new Vector3(Mathf.Cos(a) * 0.33f, 0.5f + k * 0.28f, Mathf.Sin(a) * 0.33f);
                patch.transform.rotation = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f);
            }
            LookAt("Look at the sparring dummy", dm + new Vector3(1.0f, 0f, -0.6f), "A post wrapped in reed matting and more patches than matting. Someone has drawn a face on it in charcoal. It looks surprised.");

            // the hand wraps, drying on a line between two posts
            var w0 = new Vector3(ShoreX - 35f, 0f, -3.5f);
            Round("LinePost", mWood, s, w0, 0.07f, 1.8f, 8, 1f);
            Round("LinePost", mWood, s, w0 + new Vector3(0f, 0f, 4f), 0.07f, 1.8f, 8, 1f);
            LBlock("Line", rope, s, w0.x - 0.015f, w0.x + 0.015f, 1.72f, 1.75f, w0.z, w0.z + 4f, 1f);
            for (int k = 0; k < 6; k++)
            {
                var wrap = Piece("Wrap", Meshes.Quad(k < 2 ? 0.18f : 0.11f, 0.9f, -0.45f), cotton, s);
                wrap.transform.position = w0 + new Vector3(0f, 1.72f, 0.5f + k * 0.6f); wrap.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                swayFlags.Add(wrap.transform);
            }
            LookAt("Look at the hand wraps", w0 + new Vector3(1.2f, 0f, 2f), "Long cotton wraps drying in the lake breeze. The ones for his left hand are wound twice as thick.");

            // the cold plunge pool: lake water walled in with stones just off the beach, south of the causeway
            float px0 = ShoreX + 0.3f, px1 = ShoreX + 5.3f, pz0 = -27f, pz1 = -22f;
            Block("PoolWall", mStone, s, px0, px1, -2.4f, 0.3f, pz0, pz0 + 0.4f, 1f);
            Block("PoolWall", mStone, s, px0, px1, -2.4f, 0.3f, pz1 - 0.4f, pz1, 1f);
            Block("PoolWall", mStone, s, px1 - 0.4f, px1, -2.4f, 0.3f, pz0, pz1, 1f);
            Block("PoolStep", mStone, s, ShoreX - 0.4f, px0 + 0.6f, -0.6f, 0f, -25.3f, -23.7f, 1f, false);
            LookAt("Look at the cold pool", new Vector3(ShoreX - 1.4f, 0f, -24.5f), "Lake water walled in with stones, cold enough to stand your whiskers up. Bram gets in every morning and swears it's warm.");

            // the rack of blunted practice clubs, beside the pool, one far too small for Bram
            var rk = new Vector3(ShoreX - 4f, 0f, -29.5f);
            Block("RackPost", mWood, s, rk.x - 0.08f, rk.x + 0.08f, 0f, 1.3f, rk.z - 1.3f, rk.z - 1.14f, 1f);
            Block("RackPost", mWood, s, rk.x - 0.08f, rk.x + 0.08f, 0f, 1.3f, rk.z + 1.14f, rk.z + 1.3f, 1f);
            Block("RackBar", mWood, s, rk.x - 0.06f, rk.x + 0.06f, 1.12f, 1.22f, rk.z - 1.3f, rk.z + 1.3f, 1f, false);
            for (int k = 0; k < 5; k++)
            {
                bool small = k == 4;
                var club = Piece(small ? "SmallClub" : "PracticeClub", Meshes.Box(0.1f, small ? 0.7f : 1.15f, 0.05f, 1f), Lit(CityTex.Wood(), C(170, 130, 90)), s);
                club.transform.position = rk + new Vector3(0.18f, small ? 0.36f : 0.58f, -0.9f + k * 0.45f);
                club.transform.rotation = Quaternion.Euler(0f, 0f, -10f);
            }
            LookAt("Look at the practice clubs", rk + new Vector3(1.2f, 0f, 0f), "Wooden practice blades with the edges blunted to stubs. One is far too small for Bram. It's for visitors. It's for you.");
            Brazier(s, R + new Vector3(5.6f, 0f, -5.6f), 1.2f);
            Merge(s);
        }

        /// <summary>By the market under the tavern roof, where Breno loiters in his hours (owner, 26 Dec).</summary>
        static bool InBrenoMarket(Vector3 p) { return p.x > 33f && p.x < 40f && p.z > 5f && p.z < 17f && p.y < 7f; }

        /// <summary>On the festival steps where Cuica dances in his hours (owner, 26 Dec).</summary>
        static bool InCuicaSteps(Vector3 p) { return p.x > -8.5f && p.x < -1.5f && p.z > -54.5f && p.z < -47.5f && p.y < 3f; }

        /// <summary>In Lanu's night garden, the palace garden's far corner (owner, 26 Dec).</summary>
        static bool InLanuGarden(Vector3 p) { return p.x > -18.5f && p.x < -11.5f && p.z > 1f && p.z < 8f && p.y < 1.5f; }

        /// <summary>Along the Great Ball Court's wall, where Xico drills at dawn (his early-morning hours; owner, 26 Dec).</summary>
        /// <summary>On the causeway just inside the West Gate, where Kusi stretches at dawn (owner, 26 Dec).</summary>
        static bool InKusiCauseway(Vector3 p) { return p.x > -140f && p.x < -126f && p.z > -21f && p.z < -11f && p.y < 2f; }

        /// <summary>At the Dawn Mural and on its scaffold, where Nilo paints in his daytime hours (owner, 26 Dec).</summary>
        static bool InNiloMural(Vector3 p) { return p.x > 18.5f && p.x < 28.5f && p.z > -53.5f && p.z < -48.5f && p.y < 3.5f; }

        static bool InXicoCourt(Vector3 p) { return p.x > 34f && p.x < 42f && p.z > -86f && p.z < -78f && p.y < 1.5f; }

        /// <summary>In the reed shallows by the pier on the west canal (Pizo's early-morning hours; owner, 26 Dec).</summary>
        static bool InPizoReeds(Vector3 p) { return p.x > -31.5f && p.x < -27.5f && p.z > 8f && p.z < 12.5f && p.y < 1.5f; }

        /// <summary>By the Palace Stair, where the messengers wait (Tavi's early-morning hours; owner, 26 Dec).</summary>
        static bool InLinPlaza(Vector3 p) { return p.x > -25f && p.x < -17f && p.z > -52f && p.z < -46f && p.y < 2f; }   // Lin's sword forms (owner, 26 Dec)
        static bool InTaviStair(Vector3 p) { return p.x > 10.5f && p.x < 14.5f && p.z > 16f && p.z < 20f && p.y < 1.5f; }

        /// <summary>At Renzo's food stall, the one nearest the tavern (his sunrise hours; owner, 26 Dec).</summary>
        static bool InRenzoStall(Vector3 p) { return p.x > 28.5f && p.x < 33.5f && p.z > 7.5f && p.z < 12.5f && p.y < 1.5f; }

        // ---------- Ollin's steward's room (owner, 26 Dec): the upper floor beside the guest loft, through the wall from your room ----------

        const float OSx0 = 7f, OSx1 = 13f, OSz0 = 23.2f, OSz1 = 32f, OSh = 4f;

        static bool InOllinRoom(Vector3 p) { return p.x > OSx0 - 0.4f && p.x < OSx1 && p.z > OSz0 && p.z < OSz1 && p.y > Upper - 0.6f && p.y < Upper + OSh; }

        void BuildOllinRoom(Transform root)
        {
            var s = Holder(root, "OllinRoom");
            float y = Upper;
            var cream = Lit(CityTex.Cloth(), C(236, 224, 196));
            var green = Lit(CityTex.Cloth(), C(60, 130, 95));
            Block("OSFloor", Lit(CityTex.Wood(), new Color(0.74f, 0.54f, 0.38f)), s, OSx0, OSx1, y, y + 0.03f, OSz0, OSz1, 2f, false);
            // a sleeping mat along the north wall, its blanket folded into a perfect square
            Block("OSMat", cream, s, 10.2f, 12.8f, y, y + 0.12f, 30.2f, 31.8f, 1f, false);
            Block("OSBlanket", green, s, 12.0f, 12.7f, y + 0.12f, y + 0.3f, 30.4f, 31.1f, 1f, false);
            LookAt("Look at the sleeping mat", new Vector3(11.4f, y, 29.6f), "A thin mat with a blanket folded into a perfect square on the end. It doesn't look slept on. It looks folded on.");
            // shelves of folded linen on the east wall
            Block("OSShelves", mWood, s, 12.5f, 12.95f, y, y + 2.4f, 24f, 28.6f, 1f);
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 4; k++)
                    Block("OSLinen", k % 2 == 0 ? cream : green, s, 12.55f, 12.9f, y + 0.25f + r * 0.75f, y + 0.6f + r * 0.75f, 24.2f + k * 1.1f, 25.1f + k * 1.1f, 1f, false);
            LookAt("Look at the linen shelves", new Vector3(11.8f, y, 26.3f), "Sheets, towels and spare blankets, folded and stacked by size. One shelf is labelled, in tidy glyphs: THE GUEST LOFT.");
            // his mother's shawl on a peg by the door
            Block("OSPeg", mWood, s, OSx0 + 0.02f, OSx0 + 0.15f, y + 1.9f, y + 2.0f, 26.9f, 27.1f, 1f, false);
            var shawl = Piece("OSShawl", Meshes.Quad(0.6f, 1.1f, 0f), Lit(CityTex.Cloth(), C(170, 70, 60)), s);
            shawl.transform.position = new Vector3(OSx0 + 0.05f, y + 1.35f, 27f); shawl.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            LookAt("Look at the shawl", new Vector3(7.9f, y, 26.6f), "A red shawl, worn soft. His mother's. She left it here \"by accident\". It's been here a year.");
            // the tally board of the palace stores, and a low lamp
            var board = Piece("OSTally", Meshes.Quad(1.2f, 0.8f, 0f), Lit(null, C(120, 92, 62)), s);
            board.transform.position = new Vector3(10f, y + 1.6f, OSz0 + 0.02f);
            LookAt("Look at the tally board", new Vector3(10f, y, 24.2f), "Grain, beans, squash, cacao, pitch, torches: rows of neat marks. Next to \"torches\" someone has pressed the mark so hard it went through.");
            Block("OSLampStand", mWood, s, 8.2f, 8.7f, y, y + 0.7f, 30.9f, 31.4f, 1f);
            Torch(s, new Vector3(8.45f, y + 0.9f, 31.15f), 6f, 0.3f);
            Round("OSJar", Lit(null, C(176, 112, 76)), s, new Vector3(9.4f, y, 31.4f), 0.2f, 0.42f, 12, 1f, false);
            LookAt("Look at the jar", new Vector3(9.4f, y, 30.6f), "A clay jar like the one by your door, but empty. A spare, in case. He hasn't needed it. He keeps it anyway.");
        }

        // ---------- Tlachi's warden's room (owner's choices, 20 Dec): the gatehouse's ground floor, made bigger for it
        // (LodgeCityPlaces.Gatehouse). The ledger, his family's warden gear, his canoe-cup keepsakes and his watch
        // comforts. He's there at dusk, 17:00 to 19:59, closing up the gate. Lines approved 20 Dec. ----------

        static bool InHectorRoom(Vector3 p) { return p.x > GHx0 && p.x < GHx1 && p.z > GHz0 && p.z < GHz1 && p.y < GHRoomH - 0.5f; }

        void BuildHectorRoom(Transform root)
        {
            var s = Holder(root, "HectorRoom");
            float ix0 = GHx0 + 0.3f, ix1 = GHx1 - 0.3f, iz0 = GHz0 + 0.3f, iz1 = GHz1 - 0.3f;
            var bronze = RenderKit.Lit(null, C(176, 130, 70), 0.6f, 0.8f);
            var copper = RenderKit.Lit(null, C(214, 130, 84), 0.85f, 0.9f);
            var clay = Lit(CityTex.Plaster(), C(170, 100, 70));
            var wool = Lit(CityTex.Cloth(), C(46, 50, 64));
            // the desk against the south wall: the ledger open on it, the chocolate pot and two cups
            LBlock("Desk", mWood, s, -11.4f, -8.6f, 0f, 0.8f, iz0, iz0 + 0.8f, 1f, true);
            LBlock("Bench", mWood, s, -10.8f, -9.2f, 0f, 0.45f, iz0 + 1.05f, iz0 + 1.45f, 1f, true);
            for (int pg = 0; pg < 2; pg++)
            {
                var page = Piece("LedgerPage", Meshes.FlatQuad(0.34f, 0.46f), Lit(PersonalTex.LedgerPage(pg), Color.white), s);
                page.transform.position = new Vector3(-10.35f + pg * 0.35f, 0.83f, iz0 + 0.45f);
                page.transform.rotation = Quaternion.Euler(0f, 0f, pg == 0 ? 4f : -4f);
            }
            LBlock("LedgerSpine", Lit(null, C(90, 50, 30)), s, -10.2f, -10.15f, 0.8f, 0.86f, iz0 + 0.2f, iz0 + 0.7f, 1f);
            LookAt("Look at the gate book", new Vector3(-10.2f, 0f, iz0 + 1.8f), "The gate book, open to today. A hundred and twelve years of names, three hands, one rule: never lie in the book. Today's page has three arrivals and one turkey.");
            Round("ChocolatePot", clay, s, new Vector3(-9.1f, 0.8f, iz0 + 0.4f), 0.12f, 0.24f, 10, 1f, false);
            for (int c = 0; c < 2; c++) Round("Cup", clay, s, new Vector3(-8.85f, 0.8f, iz0 + 0.2f + c * 0.32f), 0.05f, 0.09f, 8, 1f, false);
            LookAt("Look at the chocolate pot", new Vector3(-8.6f, 0f, iz0 + 1.6f), "A clay pot of chocolate, cold for hours. There's a second cup beside it. There's always a second cup.");
            Torch(s, new Vector3(-12.6f, 2.5f, iz0 + 0.2f), 7f, 0.25f, 0f);

            // over the door: his grandfather's spear; beside it the ring of gate keys on a hook
            LBlock("Spear", mWood, s, ix1 - 0.12f, ix1 - 0.06f, 2.75f, 2.81f, GHDoorZ0 - 1.1f, GHDoorZ1 + 1.1f, 1f);
            LBlock("SpearHead", Lit(null, C(24, 22, 28)), s, ix1 - 0.13f, ix1 - 0.05f, 2.72f, 2.84f, GHDoorZ1 + 1.1f, GHDoorZ1 + 1.45f, 1f);
            LookAt("Look at the spear", new Vector3(ix1 - 1.3f, 0f, (GHDoorZ0 + GHDoorZ1) * 0.5f), "His grandfather's spear, the obsidian edge long dulled. The shaft is worn smooth in two places, exactly where two generations of hands held it.");
            LBlock("KeyHook", mWood, s, ix1 - 0.1f, ix1, 1.55f, 1.6f, GHDoorZ0 - 0.7f, GHDoorZ0 - 0.62f, 1f);
            var ring = Piece("KeyRing", Meshes.Rock(0.07f, 600, 0.02f), bronze, s);
            ring.transform.position = new Vector3(ix1 - 0.06f, 1.47f, GHDoorZ0 - 0.66f); ring.transform.localScale = new Vector3(0.3f, 1f, 1f);
            for (int k = 0; k < 5; k++)
            {
                var key = Piece("Key", Meshes.Box(0.02f, 0.2f, 0.03f, 1f), bronze, s);
                key.transform.position = new Vector3(ix1 - 0.07f, 1.32f, GHDoorZ0 - 0.74f + k * 0.04f); key.transform.rotation = Quaternion.Euler(-12f + k * 6f, 0f, 0f);
            }
            LookAt("Look at the gate pins", new Vector3(ix1 - 1.1f, 0f, GHDoorZ0 - 0.9f), "A ring of heavy bronze gate pins. Most open gates that were torn down before Tlachi was born. He oils them every month anyway.");

            // the cloak on its peg by the west wall
            LBlock("Peg", mWood, s, ix0, ix0 + 0.15f, 2.05f, 2.1f, -49.05f, -48.95f, 1f);
            var cloak = Piece("Cloak", Meshes.Quad(0.8f, 1.4f, -0.7f), wool, s);
            cloak.transform.position = new Vector3(ix0 + 0.08f, 2.1f, -49f); cloak.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            LBlock("CloakCollar", mGold, s, ix0 + 0.06f, ix0 + 0.12f, 1.98f, 2.08f, -49.38f, -48.62f, 1f);
            LookAt("Look at the cloak", new Vector3(ix0 + 1.1f, 0f, -49f), "Dark cotton with the city's sun stitched at the collar. It was his father's. It's a little too long for him, so he stands very straight.");

            // the north wall: the shelf with the cup, the cracked paddle, the race map; the stool and blanket by the slit
            LBlock("Shelf", mWood, s, -14.2f, -12.6f, 1.45f, 1.5f, iz1 - 0.3f, iz1, 1f);
            var cup = Round("CanoeCup", copper, s, new Vector3(-13.3f, 1.5f, iz1 - 0.15f), 0.08f, 0.16f, 12, 1f, false);
            cup.transform.rotation = Quaternion.Euler(0f, 17f, 0f);
            LookAt("Look at the canoe cup", new Vector3(-13.3f, 0f, iz1 - 1.2f), "A small copper cup, dented and polished bright, marked with a wolf's-head glyph, his name sign. It's tucked behind the old gate books, where his father won't see it.");
            var paddle = new GameObject("CrackedPaddle").transform; paddle.SetParent(s, false);
            paddle.position = new Vector3(-15.4f, 1.6f, iz1 - 0.05f); paddle.rotation = Quaternion.Euler(0f, 0f, -20f);
            var shaft = Piece("Shaft", Meshes.Box(0.05f, 1.0f, 0.04f, 1f), mWood, paddle); shaft.transform.localPosition = new Vector3(0f, 0f, 0f);
            var blade = Piece("Blade", Meshes.Box(0.18f, 0.4f, 0.03f, 1f), mWood, paddle); blade.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            var twine = Piece("Twine", Meshes.Box(0.2f, 0.04f, 0.04f, 1f), Lit(CityTex.Cloth(), C(200, 180, 130)), paddle); twine.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            LookAt("Look at the paddle", new Vector3(-15.2f, 0f, iz1 - 1.2f), "A child's paddle with a crack down the blade, bound with twine. He finished the race on it.");
            var map = Piece("RaceMap", Meshes.Quad(0.7f, 0.5f, 0f), Unlit(PersonalTex.RaceMap(), Dim(Color.white), 2002), s);
            map.transform.position = new Vector3(-11.6f, 1.75f, iz1 - 0.02f); map.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            LookAt("Look at the race map", new Vector3(-11.6f, 0f, iz1 - 1.2f), "The canal course, drawn in a careful child's hand. One corner says GO WIDE HERE, underlined three times.");
            Round("Stool", mWood, s, new Vector3(-7.12f, 0f, iz1 - 0.55f), 0.22f, 0.45f, 10, 1f);
            LBlock("Blanket", Lit(CityTex.Cloth(), C(150, 60, 48)), s, -7.38f, -6.86f, 0.45f, 0.53f, iz1 - 0.8f, iz1 - 0.3f, 1f);
            LookAt("Look out of the window", new Vector3(-7.12f, 0f, iz1 - 1.3f), "A three-legged stool by the arrow slit, a folded blanket on it. From here you can see the whole causeway.");
            Merge(s);
        }

        // ---------- Linden's herb garden (owner's choices, 20 Dec): his own raised chinampa plot in the west fields,
        // beside the West Causeway (entered through a gap in its south wall). Herb beds, a reed drying hut with his
        // mother's mortar, remedy jars and seeds from home, the night-blooming bed, a fledgling and a three-legged
        // lizard. He's there 5:00 to 7:59. Lines approved 20 Dec. ----------

        const float LGx0 = -206.6f + WestCut, LGx1 = -204.6f + WestCut;                                    // the gap in the causeway's south wall
        const float LPx0 = -215f + WestCut, LPx1 = -195f + WestCut, LPz0 = -41f, LPz1 = CwZ0;               // the plot

        static bool InLindenGarden(Vector3 p) { return p.x > LPx0 && p.x < LPx1 && p.z > LPz0 && p.z < LPz1 && p.y > -1f; }

        void BuildLindenGarden(Transform root)
        {
            var s = Holder(root, "LindenGardenShell");
            Block("LindenPlot", mDirt ?? mSand, s, LPx0, LPx1, -6f, 0f, LPz0, LPz1, 4f);
            Block("PlotEdge", mWood, s, LPx0, LPx1, -0.4f, 0.12f, LPz0, LPz0 + 0.25f, 2f, false);
            Block("PlotEdge", mWood, s, LPx0, LPx0 + 0.25f, -0.4f, 0.12f, LPz0, LPz1, 2f, false);
            Block("PlotEdge", mWood, s, LPx1 - 0.25f, LPx1, -0.4f, 0.12f, LPz0, LPz1, 2f, false);
            Barrier(LPx0 - 0.3f, LPx0, 0f, 1.6f, LPz0, LPz1); Barrier(LPx1, LPx1 + 0.3f, 0f, 1.6f, LPz0, LPz1); Barrier(LPx0, LPx1, 0f, 1.6f, LPz0 - 0.3f, LPz0);
            NameRoom("Mazātl's Herb Garden", LPx0, LPx1, LPz0, LPz1, -1.5f, 4f);
            AddDistrict("LindenGarden", Rect.MinMaxRect(LPx0 - 50f, LPz0 - 45f, LPx1 + 50f, LPz1 + 45f), BuildLindenGardenInside);
        }

        void BuildLindenGardenInside(Transform d)
        {
            var s = Holder(d, "LindenGardenStatic");
            var reed = mReed ?? mStraw ?? mWood;
            var leaf = Lit(null, C(70, 130, 60));
            var marigold = Lit(null, C(240, 150, 40));
            var clay = Lit(CityTex.Plaster(), C(176, 110, 76));
            var cotton = Lit(CityTex.Cloth(), C(238, 234, 224));
            bool night = tod == Tod.Night || tod == Tod.Dusk;
            // a path of flat stones from the causeway gap down the middle
            for (int k = 0; k < 8; k++) { float z = LPz1 - 1f - k * 2.1f; Block("PathStone", mPaving, s, -206.5f + WestCut, -204.7f + WestCut, 0f, 0.04f, z - 0.8f, z + 0.8f, 1f, false); }
            // the herb beds: four raised rows on the east side, herbs and marigolds, a marker at each row's end
            for (int r = 0; r < 4; r++)
            {
                float x = -202.6f + WestCut + r * 1.9f;
                Block("HerbBed", mDirt ?? mWood, s, x - 0.55f, x + 0.55f, 0f, 0.22f, -38.5f, -21.5f, 2f, false);
                for (int k = 0; k < 11; k++)
                {
                    bool m = (r == 2);
                    var plant = Piece(m ? "Marigold" : "Herb", Meshes.Rock(m ? 0.22f : 0.28f, 610 + r * 20 + k, 0.35f), m ? marigold : leaf, s);
                    plant.transform.position = new Vector3(x, 0.32f, -37.6f + k * 1.5f);
                }
                Block("RowMarker", mWood, s, x - 0.06f, x + 0.06f, 0f, 0.6f, -21.4f, -21.3f, 1f, false);
                Block("MarkerBoard", Lit(CityTex.Wood(), C(220, 200, 160)), s, x - 0.18f, x + 0.18f, 0.42f, 0.6f, -21.42f, -21.36f, 1f, false);
            }
            LookAt("Look at the herb beds", new Vector3(-203.6f + WestCut, 0f, -26f), "Rows of herbs in black lake soil: hoja santa, epazote, marigold, feverleaf. Every row has a little wooden marker in careful letters.");

            // the night-blooming bed along the causeway wall: buds by day, white stars after dark
            Block("NightBed", mDirt ?? mWood, s, -213.6f + WestCut, -207.6f + WestCut, 0f, 0.22f, -20.6f, -18.6f, 2f, false);
            var white = Unlit(null, new Color(1f, 0.98f, 0.92f, 1f), 2455);
            for (int k = 0; k < 14; k++)
            {
                var at = new Vector3(-213.2f + WestCut + (k % 7) * 0.85f, 0.38f, -20.1f + (k / 7) * 0.95f);
                var stem = Piece("Stem", Meshes.Rock(0.16f, 640 + k, 0.3f), leaf, s); stem.transform.position = at + new Vector3(0f, -0.08f, 0f);
                if (night)
                {
                    var star = Piece("NightFlower", Meshes.FlatQuad(0.34f, 0.34f), white, s);
                    star.transform.position = at + new Vector3(0f, 0.1f, 0f); star.transform.rotation = Quaternion.Euler(0f, k * 23f, 0f);
                }
                else { var bud = Piece("Bud", Meshes.Rock(0.07f, 660 + k, 0.1f), Lit(null, C(190, 210, 160)), s); bud.transform.position = at + new Vector3(0f, 0.12f, 0f); }
            }
            LookAt("Look at the night flowers", new Vector3(-210.6f + WestCut, 0f, -21.8f), night ? "The buds have opened into white stars, the whole bed of them, and the garden smells like honey." : "A bed of tight green buds. After dark they open into white stars, and the whole garden smells like honey.");

            // the drying hut at the back, open to the east: herbs hanging from the roof, the bench, the shelf
            float hx0 = -214.4f + WestCut, hx1 = -208.6f + WestCut, hz0 = -40.4f, hz1 = -34.4f;
            Block("HutW", reed, s, hx0, hx0 + 0.2f, 0f, 2.6f, hz0, hz1, 1.5f);
            Block("HutS", reed, s, hx0, hx1, 0f, 2.6f, hz0, hz0 + 0.2f, 1.5f);
            Block("HutN", reed, s, hx0, hx1, 0f, 2.6f, hz1 - 0.2f, hz1, 1.5f);
            Round("HutPost", mWood, s, new Vector3(hx1 - 0.1f, 0f, hz0 + 0.1f), 0.08f, 2.6f, 8, 1f);
            Round("HutPost", mWood, s, new Vector3(hx1 - 0.1f, 0f, hz1 - 0.1f), 0.08f, 2.6f, 8, 1f);
            Block("HutRoof", mStraw ?? reed, s, hx0 - 0.3f, hx1 + 0.4f, 2.6f, 2.8f, hz0 - 0.3f, hz1 + 0.3f, 1.5f, false);
            for (int k = 0; k < 10; k++)
            {
                float x = hx0 + 0.8f + (k % 5) * 1.0f, z = hz0 + 1.4f + (k / 5) * 2.8f;
                Block("String", Lit(null, C(150, 130, 100)), s, x - 0.01f, x + 0.01f, 2.0f, 2.6f, z - 0.01f, z + 0.01f, 1f, false);
                var bundle = Piece("HerbBundle", Meshes.Rock(0.16f, 680 + k, 0.3f), Lit(null, k % 3 == 0 ? C(120, 110, 60) : C(90, 120, 70)), s);
                bundle.transform.position = new Vector3(x, 1.85f, z); bundle.transform.localScale = new Vector3(0.8f, 1.6f, 0.8f);
            }
            LookAt("Look at the drying hut", new Vector3(hx1 + 1.4f, 0f, -37.4f), "A reed hut hung with bundles of drying herbs, upside down like sleeping bats. It smells green and a little like pepper.");
            LBlock("Workbench", mWood, s, hx0 + 0.25f, hx0 + 1.0f, 0f, 0.85f, -39.6f, -37.2f, 1f, true);
            Round("Mortar", mStoneDark, s, new Vector3(hx0 + 0.62f, 0.85f, -38.9f), 0.16f, 0.16f, 12, 1f, false);
            var pestle = Piece("Pestle", Meshes.Box(0.05f, 0.26f, 0.05f, 1f), mStone, s);
            pestle.transform.position = new Vector3(hx0 + 0.66f, 1.05f, -38.9f); pestle.transform.rotation = Quaternion.Euler(0f, 0f, 22f);
            LookAt("Look at the mortar and pestle", new Vector3(hx0 + 1.9f, 0f, -38.9f), "A stone mortar worn into a smooth bowl, and a pestle with a fawn's hoofprint scratched into the handle. It was his mother's.");
            LBlock("Shelf", mWood, s, hx0 + 0.2f, hx0 + 0.5f, 1.3f, 1.35f, -36.9f, -35.0f, 1f);
            float[] jar = { 0.08f, 0.09f, 0.08f, 0.14f };
            for (int k = 0; k < 4; k++) Round("RemedyJar", clay, s, new Vector3(hx0 + 0.35f, 1.35f, -36.7f + k * 0.42f), jar[k], jar[k] * 2.4f, 10, 1f, false);
            LookAt("Look at the remedy jars", new Vector3(hx0 + 1.6f, 0f, -36.2f), "Clay jars, each one labelled: FEVER. COUGH. BEE STINGS. BRAM. The last one is the biggest.");
            LBlock("SeedShelf", mWood, s, hx0 + 0.2f, hx0 + 0.5f, 0.75f, 0.8f, -36.9f, -35.0f, 1f);
            var glass = RenderKit.Lit(null, C(200, 214, 200), 0.85f);
            for (int k = 0; k < 5; k++)
            {
                Round("SeedJar", glass, s, new Vector3(hx0 + 0.35f, 0.8f, -36.75f + k * 0.37f), 0.06f, 0.14f, 8, 1f, false);
                Round("Wax", Lit(null, C(190, 60, 40)), s, new Vector3(hx0 + 0.35f, 0.94f, -36.75f + k * 0.37f), 0.062f, 0.02f, 8, 1f, false);
            }
            LookAt("Look at the seeds from home", new Vector3(hx0 + 1.6f, 0f, -35.4f), "Small jars of seed from his family's field at the forest edge, each sealed with wax. One jar is almost empty.");
            Round("BandageBasket", Lit(CityTex.Wood(), C(200, 160, 100)), s, new Vector3(hx0 + 1.5f, 0f, -39.6f), 0.3f, 0.3f, 12, 1f, false);
            for (int k = 0; k < 5; k++)
            {
                var roll = Piece("Bandage", Meshes.Cylinder(0.07f, 0.12f, 10, 1f), cotton, s);
                roll.transform.position = new Vector3(hx0 + 1.4f + (k % 3) * 0.1f, 0.3f + (k / 3) * 0.08f, -39.7f + (k % 2) * 0.12f);
            }
            LookAt("Look at the bandages", new Vector3(hx0 + 2.4f, 0f, -39.4f), "Neat rolls of boiled cotton, far more than one small healer could need. He makes more whenever he's worried.");

            // the fledgling in its moss basket on a stool by the hut, and the three-legged lizard on its warm stone
            Round("BasketStool", mWood, s, new Vector3(-207.4f + WestCut, 0f, -33.4f), 0.22f, 0.5f, 10, 1f);
            Round("MossBasket", Lit(CityTex.Wood(), C(190, 150, 90)), s, new Vector3(-207.4f + WestCut, 0.5f, -33.4f), 0.24f, 0.14f, 12, 1f, false);
            Round("Moss", Lit(null, C(80, 120, 60)), s, new Vector3(-207.4f + WestCut, 0.6f, -33.4f), 0.2f, 0.03f, 12, 1f, false);
            var bird = new GameObject("Fledgling").transform; bird.SetParent(s, false); bird.position = new Vector3(-207.4f + WestCut, 0.7f, -33.4f);
            var bb = Piece("Body", Meshes.Rock(0.08f, 700, 0.05f), Lit(null, C(140, 110, 80)), bird); bb.transform.localScale = new Vector3(0.9f, 0.9f, 1.2f);
            LBlock("Splint", cotton, bird, 0.06f, 0.08f, -0.02f, 0.03f, -0.07f, 0.07f, 1f);
            var bh = new GameObject("Head").transform; bh.SetParent(bird, false); bh.localPosition = new Vector3(0f, 0.08f, 0.06f);
            Piece("Head", Meshes.Rock(0.05f, 701, 0.03f), Lit(null, C(150, 120, 90)), bh);
            LBlock("Beak", Lit(null, C(230, 190, 60)), bh, -0.012f, 0.012f, -0.01f, 0.01f, 0.04f, 0.08f, 1f);
            critters.Add(new Critter { t = bh, home = bh.localPosition, phase = 1.1f, hen = false });
            LookAt("Look at the fledgling", new Vector3(-206.2f + WestCut, 0f, -33.4f), "A fledgling in a basket of moss, one wing bound in a tiny splint. It opens its beak at you like you owe it breakfast.");
            var stone = new Vector3(-198.4f + WestCut, 0f, -39.4f);
            Round("WarmStone", mStone, s, stone, 0.5f, 0.12f, 12, 1f, false);
            var liz = new GameObject("Lizard").transform; liz.SetParent(s, false); liz.position = stone + new Vector3(0f, 0.16f, 0f); liz.rotation = Quaternion.Euler(0f, 40f, 0f);
            var green = Lit(null, C(110, 150, 70));
            LBlock("LizardBody", green, liz, -0.05f, 0.05f, 0f, 0.05f, -0.14f, 0.14f, 1f);
            LBlock("LizardTail", green, liz, -0.02f, 0.02f, 0f, 0.03f, -0.36f, -0.14f, 1f);
            var lh = new GameObject("LizardHead").transform; lh.SetParent(liz, false); lh.localPosition = new Vector3(0f, 0.02f, 0.16f);
            LBlock("Head", green, lh, -0.04f, 0.04f, -0.02f, 0.03f, 0f, 0.08f, 1f);
            for (int l = 0; l < 3; l++) LBlock("Leg", green, liz, l == 1 ? 0.05f : -0.08f, l == 1 ? 0.08f : -0.05f, -0.02f, 0.01f, l == 2 ? -0.1f : 0.08f, l == 2 ? -0.06f : 0.12f, 1f);
            critters.Add(new Critter { t = lh, home = lh.localPosition, phase = 2.7f, hen = false });
            LookAt("Look at the lizard", stone + new Vector3(1.1f, 0f, 0.4f), "A lizard sunning itself on a warm stone. It has three legs and doesn't seem to have noticed.");
            Torch(s, new Vector3(hx1 + 0.1f, 2.2f, hz1 - 0.2f), 7f, 0.25f, 0f);
            Merge(s);
        }

        /// <summary>An invisible wall turned yaw degrees: w wide, d deep, from y0 to y1, centred at "at".</summary>
        void RotBarrier(Vector3 at, float yaw, float w, float y0, float y1, float d)
        {
            if (barriers == null || world == null || !barriers.IsChildOf(world.transform))
            {
                barriers = new GameObject("Barriers").transform;
                barriers.SetParent(world.transform, false);
            }
            var go = new GameObject("Barrier");
            go.transform.SetParent(barriers, false);
            go.transform.position = new Vector3(at.x, at.y + (y0 + y1) * 0.5f, at.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(w, y1 - y0, d);
        }
    }

    /// <summary>Code-made textures for the heroes' own areas (placeholders until the artist's tex_* versions exist).</summary>
    public static partial class PersonalTex
    {
        [AutoStaticsCleanup] static Texture2D starChart, trackingWall;

        /// <summary>The sparring dummy's charcoal face: two round eyes and a little round mouth, on a clear background.</summary>
        public static Texture2D DummyFace()
        {
            const int W = 48;
            var px = new Color32[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float e1 = (new Vector2(x, y) - new Vector2(16, 30)).magnitude, e2 = (new Vector2(x, y) - new Vector2(32, 30)).magnitude, m = (new Vector2(x, y) - new Vector2(24, 15)).magnitude;
                    bool ink = e1 < 3.2f || e2 < 3.2f || (m > 3.2f && m < 5.2f) || (y > 37 && y < 40 && (Mathf.Abs(x - 16) < 4 || Mathf.Abs(x - 32) < 4));
                    px[y * W + x] = ink ? new Color(0.12f, 0.1f, 0.09f, 0.9f) : new Color(1f, 1f, 1f, 0f);
                }
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.Apply(true);
            return t;
        }

        /// <summary>A page of the gate ledger: a date line, then rows of square, careful writing in two columns.
        /// Sides 0 and 1 are Tlachi's gate ledger and use the painted tex_hector_ledger when it's there; other sides are
        /// the plain written pages used round the city (signs, notes, recipes), which stay code-drawn.</summary>
        public static Texture2D LedgerPage(int side)
        {
            if (side < 2) { var a = CityTex.Load("hector_ledger"); if (a != null) return a; }
            return Paper(68, 92, 60 + side, (x, y, c) =>
            {
                int row = (92 - y - 8) / 6, ry = (92 - y - 8) % 6;
                if (row < 0 || row > 12 || ry < 2 || ry > 3) return c;
                bool col1 = x > 5 && x < 38 && Mathf.PerlinNoise(x * 0.45f, row * 2.3f + side * 7f) > 0.4f;
                bool col2 = x > 42 && x < 64 && Mathf.PerlinNoise(x * 0.45f + 9f, row * 2.3f + side * 7f) > 0.45f;
                if (side == 1 && row > 7) return c;   // today's page isn't full yet
                return col1 || col2 ? new Color(0.18f, 0.14f, 0.12f) : c;
            });
        }

        /// <summary>Tlachi's childhood race map: a blue canal course with corners, one marked in red.</summary>
        public static Texture2D RaceMap()
        {
            var a = CityTex.Load("hector_race_map"); if (a != null) return a;
            return Paper(112, 80, 61, (x, y, c) =>
            {
                float cx = 56f + Mathf.Sin(y * 0.09f) * 26f;
                if (Mathf.Abs(x - cx) < 3f && y > 8 && y < 72) c = new Color(0.35f, 0.55f, 0.8f);
                float d = (new Vector2(x, y) - new Vector2(56f + Mathf.Sin(52 * 0.09f) * 26f + 9f, 52)).magnitude;
                if (d > 5f && d < 6.5f) c = new Color(0.8f, 0.15f, 0.1f);
                if (y > 22 && y < 24 && x > 70 && x < 100) c = new Color(0.8f, 0.15f, 0.1f);
                return c;
            });
        }

        /// <summary>Pip's nightly list: rows of wobbly glyph-names, each followed by a long run of ticks.</summary>
        public static Texture2D NightList()
        {
            var a = CityTex.Load("pip_night_list"); if (a != null) return a;
            return Paper(96, 120, 51, (x, y, c) =>
            {
                int row = (y - 8) / 10, ry = (y - 8) % 10;
                if (row < 0 || row > 10 || ry < 3 || ry > 6) return c;
                if (x > 8 && x < 30 && Mathf.PerlinNoise(x * 0.5f, row * 3.1f) > 0.45f) return new Color(0.2f, 0.16f, 0.13f);
                int len = 30 + (row * 17) % 50 + (row == 5 ? 20 : 0);
                if (x > 34 && x < 34 + len && (x - 34) % 4 < 2) return new Color(0.2f, 0.3f, 0.6f);
                return c;
            });
        }

        /// <summary>Pip's crayon drawing of home: green hills, a crooked house, a big sun, little rabbits, a tall warrior.</summary>
        public static Texture2D HomeDrawing(bool pips = true)
        {
            if (pips) { var a = CityTex.Load("pip_home_drawing"); if (a != null) return a; }
            return Paper(112, 80, 52, (x, y, c) =>
            {
                float hill = 28f + Mathf.Sin(x * 0.07f) * 8f;
                if (y < hill) c = new Color(0.4f, 0.7f, 0.3f);
                if (x > 40 && x < 62 && y >= hill - 2 && y < hill + 16) c = new Color(0.75f, 0.5f, 0.3f);
                if (y >= hill + 16 && y < hill + 26 && Mathf.Abs(x - 51 + (y - hill - 16) * 0.2f) < 26 - (y - hill - 16) * 2.2f) c = new Color(0.7f, 0.2f, 0.15f);
                if ((new Vector2(x, y) - new Vector2(92, 64)).sqrMagnitude < 90) c = new Color(1f, 0.82f, 0.2f);
                if (x > 70 && x < 74 && y > hill && y < hill + 34) c = new Color(0.55f, 0.58f, 0.62f);
                foreach (var r in new[] { 14, 24, 30, 82 }) if ((new Vector2(x, y) - new Vector2(r, hill + 3)).sqrMagnitude < 9) c = new Color(0.95f, 0.92f, 0.88f);
                return c;
            });
        }

        /// <summary>A page of the picture book: Quetzalcoatl, the green feathered serpent, and a little warrior, in bright picture-book colours.</summary>
        public static Texture2D DragonPage()
        {
            var a = CityTex.Load("pip_dragon_page"); if (a != null) return a;
            return Paper(64, 88, 53, (x, y, c) =>
            {
                if ((new Vector2(x, y) - new Vector2(40, 56)).sqrMagnitude < 160) c = new Color(0.15f, 0.6f, 0.45f);
                if (x > 14 && x < 20 && y > 12 && y < 34) c = new Color(0.6f, 0.62f, 0.68f);
                if (x > 18 && x < 30 && Mathf.Abs(y - 30) < 1.2f) c = new Color(0.8f, 0.8f, 0.82f);
                return c;
            });
        }

        /// <summary>A paper kite shape (the colour comes from the material); Sir Flaps is lopsided with a tail.</summary>
        public static Texture2D Kite(bool sirFlaps)
        {
            const int W = 64, H = 72;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Abs(x - 32f) * (sirFlaps && x < 32 ? 1.3f : 1f), dy = y - 44f;
                    bool body = dx / 28f + Mathf.Abs(dy) / (dy > 0 ? 26f : 40f) < 1f;
                    bool tail = sirFlaps && Mathf.Abs(x - 32 - Mathf.Sin(y * 0.4f) * 3f) < 1.2f && y < 8;
                    bool spar = body && (Mathf.Abs(x - 32) < 1 || Mathf.Abs(y - 44) < 1);
                    px[y * W + x] = body || tail ? (spar ? new Color(0.35f, 0.25f, 0.15f, 1f) : new Color(1f, 1f, 1f, 1f)) : new Color(1f, 1f, 1f, 0f);
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.Apply(true);
            return t;
        }

        static Texture2D Paper(int w, int h, int seed, System.Func<int, int, Color, Color> ink)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.1f + seed, y * 0.1f) * 0.08f;
                    var c = ink(x, y, new Color(0.93f - n, 0.88f - n, 0.76f - n));
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.Apply(true);
            return t;
        }

        /// <summary>A dark hide with stars pricked through, a few joined, one group circled in charcoal (the Lost Deer).</summary>
        public static Texture2D StarChart()
        {
            if (starChart != null) return starChart;
            starChart = CityTex.Load("reyn_star_chart");
            if (starChart != null) return starChart;
            const int W = 192, H = 140;
            var rng = new System.Random(31);
            var stars = new List<Vector2>();
            for (int i = 0; i < 70; i++) stars.Add(new Vector2(8 + rng.Next(W - 16), 8 + rng.Next(H - 16)));
            var goat = new[] { new Vector2(120, 80), new Vector2(132, 92), new Vector2(146, 88), new Vector2(150, 72), new Vector2(138, 66) };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.08f;
                    Color c = new Color(0.36f + n, 0.27f + n, 0.18f + n);
                    if (x < 4 || y < 4 || x > W - 5 || y > H - 5) c = new Color(0.25f, 0.18f, 0.12f);
                    var p = new Vector2(x, y);
                    foreach (var s in stars) if ((p - s).sqrMagnitude < 2.2f) c = new Color(1f, 0.93f, 0.7f);
                    for (int i = 0; i < goat.Length; i++)
                    {
                        if ((p - goat[i]).sqrMagnitude < 4f) c = new Color(1f, 0.95f, 0.75f);
                        var a = goat[i]; var b = goat[(i + 1) % goat.Length];
                        var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                        if ((a + ab * t - p).sqrMagnitude < 0.6f) c = new Color(0.85f, 0.75f, 0.55f);
                    }
                    float r = (p - new Vector2(136, 80)).magnitude;
                    if (Mathf.Abs(r - 24f) < 1.3f && Mathf.Sin(Mathf.Atan2(y - 80, x - 136) * 9f) > -0.7f) c = new Color(0.1f, 0.08f, 0.07f);
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            starChart = new Texture2D(W, H, TextureFormat.RGBA32, true);
            starChart.SetPixels32(px); starChart.wrapMode = TextureWrapMode.Clamp; starChart.Apply(true);
            return starChart;
        }

        /// <summary>A tracking board: a sketch map of the jungle's edge, grey arrowheads, pale footprint casts and red
        /// cords that all run to one blank patch.</summary>
        public static Texture2D TrackingWall()
        {
            if (trackingWall != null) return trackingWall;
            trackingWall = CityTex.Load("reyn_tracking_wall");
            if (trackingWall != null) return trackingWall;
            const int W = 220, H = 130;
            var pins = new[] { new Vector2(30, 30), new Vector2(60, 95), new Vector2(110, 40), new Vector2(150, 100), new Vector2(40, 70) };
            var blank = new Vector2(185, 65);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    Color c = new Color(0.55f + n * 0.08f, 0.42f + n * 0.06f, 0.28f);   // the board
                    if (x > 12 && x < 170 && y > 10 && y < 120) c = n > 0.55f ? new Color(0.42f, 0.55f, 0.32f) : new Color(0.82f, 0.74f, 0.58f);   // the map
                    if ((x - 100) % 27 == 0 && y > 10 && y < 120 && x < 170) c = new Color(0.4f, 0.32f, 0.24f);
                    var p = new Vector2(x, y);
                    if ((p - blank).sqrMagnitude < 220f) c = new Color(0.9f, 0.85f, 0.72f);
                    foreach (var pin in pins)
                    {
                        var ab = blank - pin; float t = Mathf.Clamp01(Vector2.Dot(p - pin, ab) / ab.sqrMagnitude);
                        if ((pin + ab * t - p).sqrMagnitude < 0.9f) c = new Color(0.72f, 0.1f, 0.08f);
                        var d = p - pin;
                        if (Mathf.Abs(d.x) < 6f - Mathf.Abs(d.y) * 0.6f && d.y > -9f && d.y < 8f) c = new Color(0.45f, 0.46f, 0.5f);   // an arrowhead
                    }
                    foreach (var cast in new[] { new Vector2(80, 70), new Vector2(125, 75) })
                    {
                        var d = p - cast;
                        if (d.x * d.x / 90f + d.y * d.y / 40f < 1f) c = new Color(0.86f, 0.8f, 0.7f);
                        if (d.x * d.x / 40f + (d.y + 1) * (d.y + 1) / 14f < 1f) c = new Color(0.6f, 0.52f, 0.42f);
                    }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            trackingWall = new Texture2D(W, H, TextureFormat.RGBA32, true);
            trackingWall.SetPixels32(px); trackingWall.wrapMode = TextureWrapMode.Clamp; trackingWall.Apply(true);
            return trackingWall;
        }
    }
}
