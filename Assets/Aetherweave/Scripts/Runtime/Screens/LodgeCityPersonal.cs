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
    /// water jars round it, a jar of dry-country sand, his father's bow and waterskin, a star chart with the Lost Goat
    /// circled, a tracking wall of arrowheads and footprint casts joined with red cord, and a scout's workbench. Reyn is
    /// there late at night (21:00 to 4:59). Lines are DRAFTS until the owner approves the "Reyn's island camp" doc.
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
            LookAt("Look at the star chart", lt + new Vector3(2.0f, 0f, 1.4f), "Stars pricked through a stretched hide, so the firelight shines through them. One small group is circled in charcoal: the Lost Goat.");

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
    public static class PersonalTex
    {
        static Texture2D starChart, trackingWall;

        /// <summary>A dark hide with stars pricked through, a few joined, one group circled in charcoal (the Lost Goat).</summary>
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
