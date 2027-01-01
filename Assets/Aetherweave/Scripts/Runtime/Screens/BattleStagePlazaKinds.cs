using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The story's own versions of the temple plaza (31 Dec): the schoolyard (1-7, 1-8), the star tower's top at night (5-9), the palace steps (6-10),
    /// and the plaza after the burning and in the siege (any smoke or war air: broken walls, rubble, barricades). Chosen by the fight's extras
    /// (StageDress School, Stars, Palace) in BattleStagePlaces.
    /// </summary>
    public partial class CourtyardStage
    {
        bool School { get { return (look.dress & StageDress.School) != 0; } }
        bool Tower { get { return (look.dress & StageDress.Stars) != 0; } }
        bool Palace { get { return (look.dress & StageDress.Palace) != 0; } }
        bool Own1 { get { return School || Tower || Palace; } }
        Material bluePaint, thatch, darkStone, channel;

        /// <summary>A painted line on the floor through these points (x, z), as chalk or inlay.</summary>
        void Stroke(StageMesh.Builder b, float width, Color c, float y, params float[] xz)
        {
            for (int i = 0; i + 3 < xz.Length; i += 2)
            {
                var a = new Vector3(xz[i], y, xz[i + 1]); var e = new Vector3(xz[i + 2], y, xz[i + 3]); var d = (e - a).normalized; var s = Vector3.Cross(Vector3.up, d) * (width * 0.5f); a -= d * (width * 0.3f); e += d * (width * 0.3f);
                int k = b.Count; b.Quad(a - s, e - s, e + s, a + s, new Vector2(a.x, a.z) * 0.4f, new Vector2(e.x, e.z) * 0.4f, new Vector2(e.x, e.z) * 0.4f, new Vector2(a.x, a.z) * 0.4f); for (; k < b.Count; k++) { b.n[k] = Vector3.up; var o = c; o.a = Slab(b.v[k].x, b.v[k].z).r * c.a; b.col[k] = o; }
            }
        }
        void Ring(StageMesh.Builder b, float x, float z, float r, float width, Color c, float y, int parts = 28, float from = 0f, float to = 1f)
        {
            var p = new float[(parts + 1) * 2]; for (int i = 0; i <= parts; i++) { float a = Mathf.PI * 2f * Mathf.Lerp(from, to, i / (float)parts); p[i * 2] = x + Mathf.Sin(a) * r; p[i * 2 + 1] = z + Mathf.Cos(a) * r; }
            Stroke(b, width, c, y, p);
        }

        // ================================================================ the schoolyard

        /// <summary>A long thatched schoolhouse with its lessons painted on the walls, mats and slates and drums in front of it, shade trees, and the children's chalk all over the yard.</summary>
        void SchoolHouse(Near k, Transform root)
        {
            var wall = k[stucco]; var red = k[redPaint]; var wood = k[woodM]; var s = k[solid]; var g = k[sprung]; var cream = new Color(0.98f, 0.93f, 0.82f, 1f); var low = new Color(0.90f, 0.82f, 0.70f, 0.66f); const float X0 = -7.6f, X1 = 19.5f, Z = 16.2f, H = 3.5f; float mid = (X0 + X1) * 0.5f, len = X1 - X0;
            Painted(wall, new Vector3(mid, T + H * 0.5f, Z + 1.5f), new Vector3(len, H, 3f), 3f, low, cream); Painted(red, new Vector3(mid, T + 0.35f, Z + 1.5f), new Vector3(len + 0.08f, 0.7f, 3.08f), 2f, new Color(0.9f, 0.9f, 0.9f, 0.7f), Color.white);
            Frieze(k, Carving.Suns, new Vector3(X0, T + H - 0.95f, Z - 0.04f), len, 0.85f, 0.72f);
            // doorways and the lessons between them
            for (int i = 0; i < 4; i++)
            {
                float x = X0 + 2.2f + i * 7.4f; Painted(wood, new Vector3(x, T + 1.25f, Z), new Vector3(1.9f, 2.5f, 0.24f), 1.5f, new Color(0.7f, 0.7f, 0.7f, 0.6f), Color.white); Painted(s, new Vector3(x, T + 1.15f, Z - 0.05f), new Vector3(1.45f, 2.3f, 0.2f), 1f, new Color(0.13f, 0.08f, 0.06f, 0.6f), new Color(0.20f, 0.13f, 0.09f, 0.7f));
                if (i == 3) break; Carve(k, i == 1 ? Carving.Mask : Carving.Glyphs, new Vector3(x + 2.75f, T + 0.78f, Z - 0.05f), 1.85f, 1.85f, 0.85f); Carve(k, i == 1 ? Carving.Glyphs : Carving.Mask, new Vector3(x + 4.75f, T + 0.78f, Z - 0.05f), 1.85f, 1.85f, 0.85f);
            }
            // the thatched porch on its posts
            for (float x = X0 - 0.2f; x <= X1 + 0.3f; x += 3.4f) { Beam(s, new Vector3(x, T, Z - 2.6f), new Vector3(x, T + 3.05f, Z - 2.6f), 0.15f, 0.12f, 7, new Color(0.34f, 0.22f, 0.13f, 0.6f), new Color(0.62f, 0.42f, 0.26f, 0.9f)); Beam(s, new Vector3(x, T + 2.3f, Z - 2.6f), new Vector3(x + 0.7f, T + 3.0f, Z - 2.6f), 0.07f, 0.07f, 5, new Color(0.5f, 0.34f, 0.2f, 0.7f), new Color(0.5f, 0.34f, 0.2f, 0.7f)); }
            Painted(wood, new Vector3(mid, T + 3.12f, Z - 2.6f), new Vector3(len + 1.4f, 0.2f, 0.22f), 1.5f, Color.white, Color.white);
            var roof = k[thatch]; for (int i = 0; i < 3; i++) { int q = roof.Count; roof.Box(new Vector3(mid, T + 3.38f + i * 0.72f, Z - 2.35f + i * 1.55f), new Vector3(len + 2.2f - i * 0.3f, 0.34f, 2.1f), Quaternion.Euler(-25f, 0f, 0f), 2.2f); for (; q < roof.Count; q++) roof.col[q] = Shaded(Color.white, 0.86f + 0.07f * i, roof.n[q].z < -0.5f ? 0.55f : 1f); }
            for (int i = 0; i < 42; i++) { float x = X0 - 1f + (len + 2f) * (i + Hash(i)) / 42f; Blade(g, new Vector3(x, T + 3.02f, Z - 3.32f), new Vector3(Hash(i * 2f) - 0.5f, -1f, -0.25f), Vector3.zero, 0.34f + 0.2f * Hash(i * 3f), 0.13f, SwordShape, 1, Vector3.back, 0f, t => Lit01(new Color(0.80f, 0.64f, 0.34f), 0.9f)); }
            // class things on the porch and along its steps: mats, slates, jars of brushes, drums, baskets, a ball
            var mats = new[] { new Color(0.84f, 0.30f, 0.20f), new Color(0.16f, 0.54f, 0.52f), new Color(0.95f, 0.66f, 0.20f), new Color(0.56f, 0.30f, 0.52f) };
            for (int i = 0; i < 7; i++) { float x = -5.2f + i * 3.5f; for (int j = 0; j < 5; j++) Painted(s, new Vector3(x - 0.8f + j * 0.4f, T + 0.03f, 13.1f), new Vector3(0.38f, 0.06f, 1.1f), 1f, mats[(i + j % 2 * 2) % 4], Paint(mats[(i + j % 2 * 2) % 4], 1f)); }
            for (int i = 0; i < 8; i++)
            {
                float x = -4.6f + i * 3.35f; var q = Quaternion.Euler(-16f, 20f * Hash(i) - 10f, 0f); int c = s.Count; s.Box(new Vector3(x, 0.62f, 10.65f), new Vector3(0.95f, 0.72f, 0.07f), q, 1f); Tone(s, c, new Color(0.15f, 0.20f, 0.19f, 0.8f), new Color(0.22f, 0.28f, 0.26f, 1f), 0.2f, 1f);
                c = s.Count; for (int e = -1; e <= 1; e += 2) { s.Box(new Vector3(x, 0.62f, 10.65f) + q * new Vector3(0f, e * 0.36f, 0f), new Vector3(1.05f, 0.08f, 0.10f), q, 1f); s.Box(new Vector3(x, 0.62f, 10.65f) + q * new Vector3(e * 0.49f, 0f, 0f), new Vector3(0.08f, 0.8f, 0.10f), q, 1f); } Tone(s, c, Shaded(Timber, 1f, 0.8f), Shaded(Timber, 1.25f, 1f), 0.2f, 1f);
                c = s.Count; for (int l = 0; l < 3; l++) s.Box(new Vector3(x, 0.62f, 10.65f) + q * new Vector3((Hash(i * 3f + l) - 0.5f) * 0.3f, 0.18f - l * 0.17f, -0.045f), new Vector3(0.34f + 0.2f * Hash(i + l * 2f), 0.045f, 0.01f), q, 1f); for (; c < s.Count; c++) s.col[c] = new Color(0.95f, 0.93f, 0.86f, 1f);
                if (i % 2 == 0) { Jar(s, new Vector3(x + 1.0f, 0f, 10.5f), 0.55f, 8, Clay, mats[i / 2 % 4]); for (int j = 0; j < 4; j++) Beam(s, new Vector3(x + 1.0f, 0.45f, 10.5f), new Vector3(x + 1.0f + (Hash(i + j) - 0.5f) * 0.4f, 0.95f, 10.5f + (Hash(j * 3f) - 0.5f) * 0.3f), 0.016f, 0.03f, 4, Shaded(Straw, 1f, 1f), Shaded(mats[j], 0.9f, 1f)); }
                else Basket(s, new Vector3(x + 1.05f, 0f, 10.5f), 0.42f, 9, i, i % 4 == 1 ? new Color(0.96f, 0.56f, 0.16f) : new Color(0.84f, 0.24f, 0.18f));
            }
            Drum(s, new Vector3(-2.2f, T, 12.5f), 1.25f, 12, new Color(0.62f, 0.34f, 0.19f), mats[1]); Drum(s, new Vector3(-1.1f, T, 12.2f), 0.95f, 12, new Color(0.54f, 0.28f, 0.16f), mats[2]); Drum(s, new Vector3(20.9f, 0f, 9.4f), 1.5f, 12, new Color(0.62f, 0.34f, 0.19f), mats[0]); Drum(s, new Vector3(22.2f, 0f, 8.8f), 1.1f, 12, new Color(0.54f, 0.28f, 0.16f), mats[1]); Ball(s, new Vector3(19.4f, 0.34f, 8.4f), 0.34f, 9, new Color(0.36f, 0.22f, 0.17f));
            for (int i = 0; i < 4; i++) { Jar(s, new Vector3(21.5f + i * 1.3f, T, 13.4f + 0.3f * (i % 2)), 1.2f + 0.3f * (i % 2), 10, Clay, mats[i]); }
            // washing line of little cloths between posts on the right
            Beam(s, new Vector3(21.5f, 0f, 11f), new Vector3(21.5f, 3.1f, 11f), 0.10f, 0.08f, 6, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1.1f, 1f)); Beam(s, new Vector3(31f, 0f, 9f), new Vector3(31f, 3.1f, 9f), 0.10f, 0.08f, 6, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1.1f, 1f)); Rope(s, new Vector3(21.5f, 3f, 11f), new Vector3(31f, 3f, 9f), 0.35f, 0.025f, 8, Shaded(Straw, 1f, 1f));
            for (int i = 0; i < 7; i++) { float u = (i + 1f) / 8f; var at = Vector3.Lerp(new Vector3(21.5f, 3f, 11f), new Vector3(31f, 3f, 9f), u) - Vector3.up * (1.4f * u * (1f - u)); Blade(g, at, -Vector3.up, Vector3.back * 0.06f, 0.95f, 0.42f, t => 1f, 2, Vector3.back, 0.1f, t => Lit01(mats[i % 4] * (0.9f + 0.15f * t), 0.95f)); }
            // shade trees at both ends, and a green line of them behind the roof
            var hi = new Color(0.56f, 0.70f, 0.26f); Tree(k[woodM], g, new Vector3(-13.4f, 0f, 13.2f), 7.8f, 5.2f, 3, lod, LeafLow, hi, Color.white, RestCam); Tree(k[woodM], g, new Vector3(27.5f, 0f, 14f), 8f, 6f, 8, lod, LeafLow, hi, Color.white, RestCam); Tree(k[woodM], g, new Vector3(33f, 0f, 6.5f), 7f, 5f, 11, lod, LeafLow, hi, Color.white, RestCam);
            for (int i = 0; i < (lod == 0 ? 9 : 13); i++) Crown(g, new Vector3(-17f + i * (lod == 0 ? 6f : 4.2f), 4.8f + Hash(i), 22.5f + 2f * Hash(i * 3f)), new Vector3(3.4f, 2.7f, 2.2f), lod == 0 ? 18 : 30, i * 3, LeafLow, Color.Lerp(LeafHigh, hi, Hash(i * 2f)), RestCam);
            Wall(k);
            // flower beds under the porch's edge
            for (int i = 0; i < 9; i++) FlowerClump(g, new Vector3(-3.2f + i * 2.9f, T, 12.35f), 0.62f, 0.42f, lod == 0 ? 4 : 6, i, mats[(i * 3) % 4] * 1.1f, new Color(1f, 0.84f, 0.34f), RestCam);
        }

        /// <summary>What the children drew: a sun with a face, a serpent, hopping squares, a house, a bird.</summary>
        void Chalk(Near k)
        {
            var b = k[inlay]; var white = new Color(1.18f, 1.14f, 1.04f, 1f); var rose = new Color(1.16f, 0.60f, 0.48f, 1f); var sky = new Color(0.55f, 0.88f, 0.98f, 1f); var gold = new Color(1.25f, 0.94f, 0.42f, 1f); const float Y = 0.011f;
            Ring(b, 0.2f, 0.6f, 2.1f, 0.13f, gold, Y); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7f, r = i % 2 == 0 ? 3.5f : 3.0f; Stroke(b, 0.12f, i % 2 == 0 ? gold : rose, Y, 0.2f + Mathf.Sin(a) * 2.4f, 0.6f + Mathf.Cos(a) * 2.4f, 0.2f + Mathf.Sin(a) * r, 0.6f + Mathf.Cos(a) * r); }
            // the face looks at the camera
            var mid = new Vector3(0.2f, 0f, 0.6f); System.Func<float, float, Vector3> f = (s, d) => mid + StageDraw.Right * s + StageDraw.Away * d; for (int e = -1; e <= 1; e += 2) { var p = f(e * 0.75f, 0.5f); Ring(b, p.x, p.z, 0.20f, 0.16f, sky, Y, 12); }
            var mouth = new float[18]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * (0.15f + 0.7f * i / 8f); var p = f(-Mathf.Cos(a) * 1.05f, -0.15f - Mathf.Sin(a) * 0.75f); mouth[i * 2] = p.x; mouth[i * 2 + 1] = p.z; } Stroke(b, 0.12f, rose, Y, mouth);
            // a serpent along the front
            var snake = new float[44]; for (int i = 0; i < 22; i++) { var p = At(-7.4f + i * 0.34f, 0f, -3.4f + 0.42f * Mathf.Sin(i * 0.95f)); snake[i * 2] = p.x; snake[i * 2 + 1] = p.z; } Stroke(b, 0.14f, sky, Y, snake); var head = At(-7.7f, 0f, -3.4f); Ring(b, head.x, head.z, 0.28f, 0.12f, sky, Y, 12);
            // hopping squares to the right
            for (int i = 0; i < 6; i++) { float s = 7.4f + i * 0.92f; for (int j = 0; j < (i % 3 == 2 ? 2 : 1); j++) { float d = -2.2f - 0.25f * i + (i % 3 == 2 ? (j - 0.5f) * 0.95f : 0f); Vector3 p0 = At(s - 0.42f, 0f, d - 0.42f), p1 = At(s - 0.42f, 0f, d + 0.42f), p2 = At(s + 0.42f, 0f, d + 0.42f), p3 = At(s + 0.42f, 0f, d - 0.42f); Stroke(b, 0.08f, i % 2 == 0 ? white : rose, Y, p0.x, p0.z, p1.x, p1.z, p2.x, p2.z, p3.x, p3.z, p0.x, p0.z); } }
            // a stepped house and a bird at the back
            System.Action<float, float, Color, float[]> draw = (s0, d0, c, pts) => { var o = new float[pts.Length]; for (int i = 0; i < pts.Length; i += 2) { var p = At(s0 + pts[i], 0f, d0 + pts[i + 1]); o[i] = p.x; o[i + 1] = p.z; } Stroke(b, 0.10f, c, Y, o); };
            draw(7.6f, 2.2f, rose, new[] { -1.5f, 0f, -1.5f, 0.5f, -1f, 0.5f, -1f, 1f, -0.5f, 1f, -0.5f, 1.5f, 0.5f, 1.5f, 0.5f, 1f, 1f, 1f, 1f, 0.5f, 1.5f, 0.5f, 1.5f, 0f, -1.5f, 0f }); draw(-7.2f, 1.6f, sky, new[] { -0.9f, 0.5f, -0.3f, 0.1f, 0f, 0.5f, 0.3f, 0.1f, 0.9f, 0.5f }); draw(-5.6f, 2.5f, white, new[] { -0.7f, 0.4f, -0.2f, 0.05f, 0f, 0.4f, 0.2f, 0.05f, 0.7f, 0.4f });
        }

        // ================================================================ the star tower

        /// <summary>The tower's round top: a star chart set in dark stone, a low wall with nothing beyond it, the domed chamber, sighting posts and the gold rings they measure the sky with; the lake city's lights far below.</summary>
        void StarTower(Near k, Transform root)
        {
            var dark = k[darkStone]; var s = k[solid]; var gold = k[goldM]; var wall = k[stucco]; var cool = new Color(0.80f, 0.84f, 0.96f, 1f); var low = new Color(0.62f, 0.66f, 0.80f, 0.6f); var mid = new Vector3(4f, 0f, -2f); const float R = 17.5f;
            // the wall round the edge, with its merlons; open at the sighting stones
            const int N = 44; for (int i = 0; i < N; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / N; var p = mid + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * R; if (p.z < 4f) continue; var q = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f); int c = dark.Count; dark.Box(p + Vector3.up * 0.5f, new Vector3(2.55f, 1.0f, 0.75f), q, 2f); dark.Box(p + Vector3.up * 1.06f, new Vector3(2.6f, 0.16f, 0.95f), q, 2f); Tone(dark, c, low, cool, 0f, 1.1f);
                if (i % 2 == 0) { c = wall.Count; wall.Box(p + Vector3.up * 1.45f, new Vector3(1.15f, 0.7f, 0.62f), q, 2f); Tone(wall, c, low, cool, 1f, 1.8f); } c = dark.Count; dark.Box(p - Vector3.up * 3.4f, new Vector3(2.55f, 7f, 0.7f), q, 2f); Tone(dark, c, Shaded(low, 0.5f, 0.3f), low, -6f, 0f);
            }
            // the domed chamber on the left
            var c0 = new Vector3(-13.0f, 0f, 10.9f); Turned(wall, c0, 1f, 24, low, cool, 4.5f, 0f, 4.5f, 0.5f, 4.15f, 0.55f, 4.0f, 3.2f, 4.35f, 3.3f, 4.35f, 3.7f, 3.9f, 3.75f, 3.5f, 4.9f, 2.5f, 5.9f, 1.2f, 6.5f, 0.01f, 6.7f); { var q = Quaternion.Euler(0f, 145f, 0f); var d = c0 + q * new Vector3(0f, 1.3f, 4.02f); int c = s.Count; s.Box(d, new Vector3(1.6f, 2.6f, 0.3f), q, 1f); for (; c < s.Count; c++) s.col[c] = new Color(0.98f, 0.46f, 0.16f, 1f); c = s.Count; for (int e = -1; e <= 1; e++) s.Box(d + q * new Vector3(e * 0.42f, 0f, 0.13f), new Vector3(0.10f, 2.6f, 0.08f), q, 1f); for (int e = 0; e < 4; e++) s.Box(d + q * new Vector3(0f, -0.9f + e * 0.62f, 0.13f), new Vector3(1.6f, 0.10f, 0.08f), q, 1f); for (; c < s.Count; c++) s.col[c] = new Color(0.20f, 0.12f, 0.10f, 0.7f); c = gold.Count; for (int e = -1; e <= 1; e += 2) gold.Box(d + q * new Vector3(e * 0.92f, 0f, 0.05f), new Vector3(0.22f, 2.9f, 0.4f), q, 1f); gold.Box(d + q * new Vector3(0f, 1.42f, 0.05f), new Vector3(2.3f, 0.26f, 0.42f), q, 1f); }
            for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10f; var p = c0 + new Vector3(Mathf.Sin(a) * 4.38f, 3.5f, Mathf.Cos(a) * 4.38f); Ball(gold, p, 0.16f, 6, Color.white); }
            // the gold rings on their stone, right of the middle
            var m = new Vector3(7.6f, 0f, 10.8f); Painted(dark, m + Vector3.up * 0.35f, new Vector3(3.2f, 0.7f, 3.2f), 2f, low, cool); Painted(dark, m + Vector3.up * 0.95f, new Vector3(2.0f, 0.5f, 2.0f), 2f, low, cool); Beam(gold, m + Vector3.up * 1.2f, m + Vector3.up * 1.9f, 0.20f, 0.12f, 8, Color.white, Color.white);
            var hub = m + Vector3.up * 3.35f; for (int j = 0; j < 4; j++) { var q = j == 0 ? Quaternion.Euler(0f, 30f, 0f) : j == 1 ? Quaternion.Euler(68f, 20f, 0f) : j == 2 ? Quaternion.Euler(24f, -40f, 0f) : Quaternion.Euler(8f, 84f, 30f); float r = 1.62f - j * 0.17f; Vector3 last = hub + q * new Vector3(0f, r, 0f); for (int i = 1; i <= 24; i++) { float a = i * Mathf.PI / 12f; var p = hub + q * new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f); Beam(gold, last, p, 0.055f, 0.055f, 5, Color.white, Color.white); last = p; } } Ball(s, hub, 0.42f, 12, new Color(0.35f, 0.72f, 0.96f));
            // sighting posts with a crossbar, a shadow stone, a slab carved with the sky
            for (int i = 0; i < 3; i++) { float x = 15.2f + i * 3.2f, z = 9.6f - i * 2.3f; Beam(s, new Vector3(x, 0f, z), new Vector3(x, 3.2f - 0.3f * i, z), 0.13f, 0.10f, 7, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1.2f, 1f)); Beam(s, new Vector3(x - 0.75f, 2.5f - 0.3f * i, z + 0.25f), new Vector3(x + 0.75f, 2.5f - 0.3f * i, z - 0.25f), 0.06f, 0.06f, 5, Shaded(Timber, 1f, 1f), Shaded(Timber, 1f, 1f)); Ball(gold, new Vector3(x, 3.3f - 0.3f * i, z), 0.17f, 8, Color.white); }
            Painted(dark, new Vector3(1.2f, 0.9f, 12.4f), new Vector3(2.5f, 1.8f, 0.5f), 2f, low, cool); Carve(k, Carving.Glyphs, new Vector3(1.2f, 0.12f, 12.12f), 1.6f, 1.6f, 0.95f); Painted(dark, new Vector3(12.6f, 0.9f, 11.6f), new Vector3(2.5f, 1.8f, 0.5f), 2f, low, cool); Carve(k, Carving.Mask, new Vector3(12.6f, 0.12f, 11.32f), 1.6f, 1.6f, 0.95f);
            // charts, jars of scrolls, a working table by the chamber
            Painted(s, new Vector3(-4.4f, 0.86f, 10.9f), new Vector3(2.5f, 0.12f, 1.25f), 1f, Shaded(Timber, 0.9f, 0.9f), Shaded(Timber, 1.2f, 1f)); for (int e = 0; e < 4; e++) Painted(s, new Vector3(-4.4f + (e % 2 * 2 - 1) * 1.1f, 0.4f, 10.9f + (e / 2 * 2 - 1) * 0.5f), new Vector3(0.14f, 0.8f, 0.14f), 1f, Shaded(Timber, 0.6f, 0.5f), Shaded(Timber, 0.9f, 0.8f));
            for (int i = 0; i < 4; i++) Beam(s, new Vector3(-5.3f + i * 0.5f, 0.99f, 10.5f + 0.15f * i), new Vector3(-4.8f + i * 0.5f, 0.99f, 11.2f), 0.08f, 0.08f, 6, Shaded(Cream, 0.95f, 1f), Shaded(Cream, 0.95f, 1f)); for (int i = 0; i < 3; i++) { var p = new Vector3(-2.3f + i * 0.85f, 0f, 11.6f - 0.2f * i); Jar(s, p, 0.95f, 9, new Color(0.24f, 0.34f, 0.52f), new Color(0.94f, 0.72f, 0.30f)); for (int j = 0; j < 4; j++) Beam(s, p + Vector3.up * 0.8f, p + new Vector3((Hash(i + j) - 0.5f) * 0.5f, 1.45f, (Hash(j * 2f) - 0.5f) * 0.4f), 0.05f, 0.05f, 5, Shaded(Cream, 0.9f, 0.9f), Shaded(Cream, 1f, 1f)); }
            foreach (var p in Lamps) Brazier(k, root, p, 0.9f, darkStone, goldM, bedM, 1f, false, p.x, 1.5f);
        }
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Vector3[] Lamps = { new Vector3(-7.4f, 0f, 9.4f), new Vector3(4.1f, 0f, 11.9f), new Vector3(10.6f, 0f, 10.9f), new Vector3(14.2f, 0f, 7.4f), new Vector3(19.4f, 0f, 1.4f) };

        /// <summary>The sky's picture in the floor: rings, the houses of the year, stars of gold joined by lines.</summary>
        void StarChart(Near k)
        {
            var b = k[inlay]; var gold = new Color(1.75f, 1.30f, 0.52f, 1f); var pale = new Color(1.25f, 1.45f, 1.75f, 1f); var teal = new Color(0.45f, 1.05f, 1.15f, 1f); const float Y = 0.011f; float x = 0f, z = 0.6f;
            float[] rings = { 1.3f, 3.3f, 3.55f, 5.9f, 7.7f, 7.95f }; for (int i = 0; i < 6; i++) Ring(b, x, z, rings[i], i % 2 == 0 ? 0.14f : 0.07f, i < 1 || i > 3 ? gold : teal, Y, 56);
            for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10f; Stroke(b, 0.07f, teal, Y, x + Mathf.Sin(a) * 5.9f, z + Mathf.Cos(a) * 5.9f, x + Mathf.Sin(a) * 7.7f, z + Mathf.Cos(a) * 7.7f); float m = a + Mathf.PI / 20f; Star(b, x + Mathf.Sin(m) * 6.8f, z + Mathf.Cos(m) * 6.8f, i % 5 == 0 ? 0.50f : 0.26f, i % 5 == 0 ? gold : pale, Y); }
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Stroke(b, i % 2 == 0 ? 0.16f : 0.08f, gold, Y, x + Mathf.Sin(a) * 1.4f, z + Mathf.Cos(a) * 1.4f, x + Mathf.Sin(a) * 3.2f, z + Mathf.Cos(a) * 3.2f); } Star(b, x, z, 1.15f, gold, Y + 0.002f);
            float[][] signs = { new[] { -4.4f, 1.6f, -3.9f, 2.9f, -2.7f, 3.9f, -1.4f, 4.3f, -0.3f, 5.1f }, new[] { 1.6f, 4.6f, 2.8f, 4.1f, 4.0f, 3.2f, 3.2f, 2.6f, 4.9f, 1.2f }, new[] { 4.7f, -1.2f, 3.6f, -2.5f, 2.2f, -3.5f, 1.2f, -4.8f }, new[] { -1.0f, -4.6f, -2.2f, -3.6f, -3.6f, -3.1f, -4.2f, -1.7f, -5.2f, -0.6f } };
            foreach (var q in signs) { var w = (float[])q.Clone(); for (int i = 0; i < w.Length; i += 2) { w[i] += x; w[i + 1] += z; } Stroke(b, 0.055f, pale, Y, w); for (int i = 0; i < w.Length; i += 2) Star(b, w[i], w[i + 1], 0.22f + 0.16f * Hash(w[i] * 3f), i % 4 == 0 ? gold : pale, Y + 0.002f); }
        }
        void Star(StageMesh.Builder b, float x, float z, float r, Color c, float y)
        {
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f, a0 = a - Mathf.PI / 8f, a1 = a + Mathf.PI / 8f, far = i % 2 == 0 ? r : r * 0.55f; int k = b.Count; var m = new Vector3(x, y, z); var p0 = m + new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)) * (r * 0.26f); var p1 = m + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * far; var p2 = m + new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1)) * (r * 0.26f); b.Quad(m, p0, p1, p2, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); for (; k < b.Count; k++) { b.n[k] = Vector3.up; var o = c; o.a = Slab(x, z).r; b.col[k] = o; } }
        }

        /// <summary>Far below: the lake city's lamps, each with its light drawn out on the water.</summary>
        void CityLights(Transform root)
        {
            var b = new StageMesh.Builder(); var dice = new System.Random(12); System.Func<float, float, float> roll = (x, y) => x + (float)dice.NextDouble() * (y - x);
            for (int q = 0; q < 26; q++)
            {
                float cs = roll(-62f, 76f), cd = roll(48f, 130f); int n = detail == 0 ? 8 : 15; bool road = q % 4 == 0; float dir = roll(0f, 3.1f);
                for (int i = 0; i < n; i++)
                {
                    float u = (i / (n - 1f) - 0.5f) * 30f, s = cs + (road ? Mathf.Cos(dir) * u : roll(-10f, 10f)), d = cd + (road ? Mathf.Sin(dir) * u : roll(-7f, 7f)), size = roll(0.5f, 1.05f) * (1f + cd * 0.008f); var p = At(s, -4.8f, d); float w = (float)dice.NextDouble();
                    b.color = new Color(1f, 0.62f + 0.24f * w, 0.26f + 0.3f * w, roll(0.55f, 1f)); b.Card(p, size, size, StageDraw.Right, Vector2.zero, Vector2.one); b.color = new Color(1f, 0.58f, 0.24f, 0.16f); b.Card(p - Vector3.up * (size * 0.5f), size * 3.6f, size * 2.2f, StageDraw.Right, Vector2.zero, Vector2.one); b.color = new Color(1f, 0.66f, 0.32f, 0.20f); b.Card(p - Vector3.up * (size * 3.6f), size * 0.7f, size * 3.6f, StageDraw.Right, Vector2.zero, Vector2.one);
                }
            }
            for (int i = 0; i < 160; i++) { var p = At(roll(-80f, 90f), -5.2f, roll(44f, 150f)); float size = roll(0.16f, 0.42f); b.color = new Color(0.80f, 0.90f, 1f, roll(0.25f, 0.8f)); b.Card(p, size * 1.7f, size, StageDraw.Right, Vector2.zero, Vector2.one); }      // the stars, in the water
            Piece("CityLights", b.ToMesh("CityLights"), Unlit(SoftDotTexture(), Color.white, 2860), root, false);
        }

        // ================================================================ the palace steps

        /// <summary>White walls and blue pillars over a broad stair, water running down both sides of it into long pools, and everything in flower.</summary>
        void PalaceSteps(Near k, Transform root)
        {
            var wall = k[stucco]; var blue = k[bluePaint]; var gold = k[goldM]; var s = k[solid]; var g = k[sprung]; var white = new Color(1f, 0.99f, 0.96f, 1f); var low = new Color(0.86f, 0.88f, 0.92f, 0.68f); const float X = 7f, W = 7.6f; int steps = lod == 0 ? 12 : 18; float top = 4.2f, run = 7.5f / steps, rise = top / steps;
            for (int i = 0; i < steps; i++) { float y = T + rise * (i + 1), z = 12.4f + run * i; Painted(wall, new Vector3(X, y - rise * 0.5f, z + 1f), new Vector3(W * 2f, rise, 2f), 2.4f, new Color(0.84f, 0.86f, 0.90f, 0.55f), white); Painted(blue, new Vector3(X, y - rise * 0.5f, z - 0.012f), new Vector3(3.4f, rise * 0.98f, 0.03f), 2f, new Color(0.8f, 0.8f, 0.8f, 0.6f), Color.white); Painted(blue, new Vector3(X, y + 0.006f, z + run * 0.5f), new Vector3(3.4f, 0.02f, run), 2f, Color.white, Color.white); for (int e = -1; e <= 1; e += 2) { Painted(gold, new Vector3(X + e * 1.78f, y + 0.010f, z + run * 0.5f), new Vector3(0.14f, 0.03f, run), 1f, Color.white, Color.white); Painted(gold, new Vector3(X + e * 1.78f, y - rise * 0.5f, z - 0.014f), new Vector3(0.14f, rise, 0.03f), 1f, Color.white, Color.white); } }
            // the terraces either side, one step back from the other, full of green
            for (int e = -1; e <= 1; e += 2) for (int j = 0; j < 3; j++)
            {
                float wide = 30f, xm = X + e * (W + 2.4f + wide * 0.5f), y = T + 1.5f * (j + 1), z = 13.2f + j * 2.5f; Painted(wall, new Vector3(xm, y - 0.95f, z + 3f), new Vector3(wide, 1.9f, 6f), 3f, low, white); Painted(blue, new Vector3(xm, y - 0.16f, z + 3f), new Vector3(wide + 0.16f, 0.30f, 6.16f), 2f, Color.white, Color.white); Frieze(k, j % 2 == 0 ? Carving.Serpents : Carving.Suns, new Vector3(xm - wide * 0.5f, y - 1.25f, z - 0.03f), wide, 0.82f, 0.95f);
                int n = lod == 0 ? 6 : 9; for (int i = 0; i < n; i++) { float x = X + e * (W + 3.4f + i * (lod == 0 ? 2.7f : 1.9f)); if (i % 3 == 2) Rosette(g, new Vector3(x, y, z + 0.9f), 1.25f, 11, i + j, new Color(0.14f, 0.34f, 0.24f), new Color(0.52f, 0.74f, 0.50f)); else FlowerClump(g, new Vector3(x, y, z + 0.8f), 0.95f, 0.72f, lod == 0 ? 5 : 7, i * 3 + j, i % 3 == 0 ? new Color(0.98f, 0.95f, 0.92f) : new Color(0.36f, 0.48f, 0.92f), new Color(1f, 0.82f, 0.32f), RestCam); }
                if (j < 2) for (int i = 0; i < 4; i++) Creeper(g, new Vector3(X + e * (W + 5f + i * 4.6f) - 1f, y - 0.05f, z - 0.05f), Vector3.right, Vector3.back, 2.2f, 1.3f, 6, i + j * 3, false, LeafLow, LeafHigh);
            }
            // water down each side of the stair, falling from basin to basin into the pools on the plaza's edge
            var w = k[channel]; for (int e = -1; e <= 1; e += 2)
            {
                float x = X + e * (W + 1.2f); for (int j = 0; j < 4; j++) { float y = T + 0.25f + 1.05f * j, z = 11.9f + j * 1.95f; Painted(wall, new Vector3(x, y - 0.5f, z + 1f), new Vector3(2.4f, 1.25f, 2f), 2f, low, white); Flat(w, x - 0.9f, x + 0.9f, z + 0.16f, z + 1.9f, y + 0.14f); int c = w.Count; w.Quad(new Vector3(x - 0.62f, y - 0.95f, z - 0.03f), new Vector3(x - 0.62f, y + 0.15f, z + 0.12f), new Vector3(x + 0.62f, y + 0.15f, z + 0.12f), new Vector3(x + 0.62f, y - 0.95f, z - 0.03f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); for (; c < w.Count; c++) { w.n[c] = Vector3.up; w.col[c] = new Color(1f, 1f, 0f, 1f); } }
                Painted(wall, new Vector3(x + e * 4.2f, 0.20f, 10.35f), new Vector3(11f, 0.4f, 1.9f), 2f, low, white); Painted(blue, new Vector3(x + e * 4.2f, 0.42f, 10.35f), new Vector3(11.1f, 0.06f, 2.0f), 2f, Color.white, Color.white); Flat(w, x + e * 4.2f - 5.2f, x + e * 4.2f + 5.2f, 9.65f, 11.05f, 0.47f);
                for (int i = 0; i < 7; i++) { var p = new Vector3(x + e * 4.2f - 4.6f + i * 1.5f, 0.485f, 10.1f + 0.5f * Hash(i * 2f + e)); for (int q = 0; q < 3; q++) { float a = q * 2.1f + i; Blade(g, p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.1f, new Vector3(Mathf.Sin(a), 0.02f, Mathf.Cos(a)), Vector3.zero, 0.42f, 0.22f, LeafShape, 2, Vector3.up, 0.05f, t => Lit01(new Color(0.24f, 0.46f, 0.20f), 0.9f)); } if (i % 2 == 0) Bloom(g, p + Vector3.up * 0.05f, Vector3.up - Vector3.forward * 0.3f, 0.24f, new Color(0.99f, 0.88f, 0.94f), new Color(1f, 0.82f, 0.30f), 6); }
            }
            // the front of the palace above the stair
            float zf = 21.5f, y0 = T + top; Painted(wall, new Vector3(X, y0 - 0.1f, 24f), new Vector3(70f, 0.3f, 9f), 3f, white, white); Painted(wall, new Vector3(X, y0 + 2.4f, zf + 2.2f), new Vector3(70f, 4.8f, 1f), 3f, new Color(0.74f, 0.78f, 0.88f, 0.5f), new Color(0.84f, 0.86f, 0.92f, 0.7f));
            for (int i = 0; i < 12; i++) { float x = X - 24.75f + i * 4.5f; Column(blue, gold, new Vector3(x, y0, zf), 0.42f, 4.2f, 12, Color.white, Color.white); } Painted(wall, new Vector3(X, y0 + 4.7f, zf + 1f), new Vector3(70f, 1f, 3.4f), 3f, white, white); Frieze(k, Carving.Suns, new Vector3(X - 20f, y0 + 4.28f, zf - 0.74f), 40f, 0.84f, 1f);
            for (int e = -1; e <= 1; e += 2) { Brazier(k, root, new Vector3(X + e * (W - 0.9f), T, 11.6f), 0.9f, stucco, goldM, bedM, 1f, false, e + 2f); if (carvings != null) Picture(k[carvings], 4, (int)Carving.Snake, new Vector3(X + e * (W - 2.9f), T - 0.02f, 11.95f), 1.9f, 1.9f, Vector3.right, e > 0, new Color(0.82f, 0.94f, 1f), 0.8f, 1f); }
            // pots of white flowers along the pools, tall jars, two stands of cloth
            for (int i = 0; i < 6; i++) { float x = i < 3 ? -2.2f + i * 1.25f : 16.2f + (i - 3) * 3.2f; Planter(g, new Vector3(x, 0f, 8.9f + (i < 3 ? 0.45f : 0f)), 1.35f, lod, i * 3, i % 2 == 0 ? new Color(0.98f, 0.96f, 0.94f) : new Color(0.44f, 0.54f, 0.94f)); }
            for (int i = 0; i < 4; i++) Jar(s, new Vector3(20.8f + i * 1.5f, 0f, 6.6f - i * 1.1f), 1.5f + 0.25f * (i % 2), 11, new Color(0.90f, 0.90f, 0.88f), new Color(0.20f, 0.42f, 0.80f)); Tree(k[woodM], g, new Vector3(27.5f, 0f, 4.5f), 6.5f, 4.6f, 5, lod, LeafLow, new Color(0.60f, 0.74f, 0.40f), Color.white, RestCam); Tree(k[woodM], g, new Vector3(-14.8f, 0f, 11.2f), 7f, 4.8f, 9, lod, LeafLow, new Color(0.60f, 0.74f, 0.40f), Color.white, RestCam);
        }
        static void Flat(StageMesh.Builder b, float x0, float x1, float z0, float z1, float y) { int k = b.Count; b.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); for (; k < b.Count; k++) b.col[k] = new Color(1f, 0.25f, 0f, 1f); }

        // ================================================================ after the burning, and in the siege

        /// <summary>Broken stone, burned beams, and in the siege what the defenders piled up against the next attack.</summary>
        void Wrecked(Near k)
        {
            var s = k[solid]; var pale = new Color(0.72f, 0.66f, 0.58f); var red = new Color(0.60f, 0.22f, 0.16f); var char0 = new Color(0.14f, 0.11f, 0.10f); int few = lod == 0 ? 8 : 13;
            float[,] heaps = { { -6.6f, 13.0f, 1.6f }, { 14.6f, 12.6f, 2.0f }, { 20.4f, 12.2f, 1.7f }, { 26.4f, 11.6f, 2.3f }, { -12.6f, 12.6f, 2.1f }, { 31f, 7.5f, 2.2f }, { 17.4f, 9.6f, 1.2f }, { -4.9f, 10.9f, 0.9f } };
            for (int i = 0; i < heaps.GetLength(0); i++) { float y = heaps[i, 1] > 11.9f ? T : 0f; Rubble(s, new Vector3(heaps[i, 0], y, heaps[i, 1]), heaps[i, 2], few, i * 7, i % 3 == 1 ? red : pale); if (i % 2 == 0) for (int j = 0; j < 3; j++) { float a = j * 1.1f + i; Beam(s, new Vector3(heaps[i, 0], y + 0.15f, heaps[i, 1]), new Vector3(heaps[i, 0] + Mathf.Sin(a) * 2.2f, y + 1.1f + 0.7f * Hash(i + j), heaps[i, 1] + 0.3f * Mathf.Cos(a)), 0.11f, 0.07f, 6, Shaded(char0, 1f, 0.6f), Shaded(char0, 1.8f, 1f)); } }
            // a fallen pillar in drums
            for (int i = 0; i < 4; i++) { var p = new Vector3(21.5f + i * 1.75f, 0.42f, 9.5f - i * 0.5f); var q = Quaternion.Euler(0f, 100f + 7f * i, 90f); int c = s.Count; s.Frustum(p, 0.46f, 0.45f, 1.5f, 11, 1f, true, q); Tone(s, c, Shaded(red, 0.7f, 0.5f), Shaded(red, 1.25f, 1f), 0f, 0.9f); }
            DeadTree(s, new Vector3(-13.6f, 0f, 12.2f), 6.5f, 4, char0 * 1.6f); DeadTree(s, new Vector3(25.5f, 0f, 9f), 6f, 9, char0 * 1.6f);
            if (!Siege) return;
            // stakes lashed in crosses, sandbags, spears in the ground, shields left where they fell
            for (int i = 0; i < 7; i++)
            {
                float x = i < 3 ? -4.9f + i * 2.1f : 12.6f + (i - 3) * 2.6f, z = i < 3 ? 11.0f : 9.7f; if (i == 2) continue; for (int e = -1; e <= 1; e += 2) Beam(s, new Vector3(x - e * 0.7f, 0f, z - 0.35f), new Vector3(x + e * 0.55f, 1.75f, z + 0.25f), 0.11f, 0.03f, 6, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1.25f, 1f)); Beam(s, new Vector3(x - 1.1f, 0.95f, z), new Vector3(x + 1.1f, 0.90f, z), 0.08f, 0.08f, 6, Shaded(Timber, 0.9f, 0.9f), Shaded(Timber, 0.9f, 0.9f));
                for (int j = 0; j < 3; j++) { int c = s.Count; Ball(s, new Vector3(x - 0.7f + j * 0.7f, 0.17f, z - 0.55f), 0.34f, 8, new Color(0.62f, 0.52f, 0.38f), 0.5f); }
            }
            for (int i = 0; i < 9; i++) { float x = -7.8f + i * 4.6f, z = 12.6f + 0.5f * Hash(i * 2f); var top = new Vector3(x + (Hash(i) - 0.5f) * 1.1f, T + 2.5f, z); Beam(s, new Vector3(x, T, z), top, 0.035f, 0.03f, 5, Shaded(Timber, 0.9f, 0.8f), Shaded(Timber, 1.1f, 1f)); Blade(s, top, top - new Vector3(x, T, z), Vector3.zero, 0.5f, 0.10f, LeafShape, 2, Vector3.back, 0.3f, t => Lit01(new Color(0.20f, 0.20f, 0.24f), 1f)); }
            for (int i = 0; i < 4; i++) { var p = new Vector3(-3.6f + i * 7.3f, T + 0.55f, 12.4f); var q = Quaternion.Euler(-70f, 20f * i, 0f); int c = s.Count; s.Frustum(p, 0.55f, 0.50f, 0.08f, 14, 1f, true, q); for (; c < s.Count; c++) s.col[c] = i % 2 == 0 ? new Color(0.72f, 0.24f, 0.16f, 0.9f) : new Color(0.18f, 0.48f, 0.48f, 0.9f); s.Frustum(p + q * new Vector3(0f, 0.08f, 0f), 0.2f, 0.1f, 0.08f, 10, 1f, true, q); for (; c < s.Count; c++) s.col[c] = new Color(0.94f, 0.76f, 0.36f, 1f); }
        }
    }
}
