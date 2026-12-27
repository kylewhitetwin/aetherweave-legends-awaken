using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The trees of Lin's memory (The Gate That Knocks), brushed by code once and kept between fights, all in one picture:
    /// a willow, an old spreading pine and a tall one as pale shapes to be tinted, and a pine bough and a bamboo spray in colour.</summary>
    public static class InkArt
    {
        [AutoStaticsCleanup] static Texture2D trees;

        /// <summary>Where each thing lies in the picture: lower left and upper right corner.</summary>
        public static readonly Vector2 Willow0 = new Vector2(0.002f, 0f), Willow1 = new Vector2(0.248f, 1f), OldPine0 = new Vector2(0.252f, 0f), OldPine1 = new Vector2(0.498f, 1f), TallPine0 = new Vector2(0.502f, 0f), TallPine1 = new Vector2(0.748f, 1f);
        public static readonly Vector2 Bough0 = new Vector2(0.754f, 0.006f), Bough1 = new Vector2(0.996f, 0.494f), Spray0 = new Vector2(0.754f, 0.506f), Spray1 = new Vector2(0.996f, 0.994f);

        const int W = 1024, H = 512, Cell = 256;
        static Color[] px; static int left, low, high; static System.Random dice;
        static float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        public static Texture2D Trees()
        {
            if (trees != null) return trees;
            px = new Color[W * H]; dice = new System.Random(318);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = x < Cell * 3 ? new Color(1f, 1f, 1f, 0f) : y < Cell ? new Color(0.16f, 0.27f, 0.19f, 0f) : new Color(0.30f, 0.44f, 0.20f, 0f);
            Frame(0, 0, H); Willow(); Frame(Cell, 0, H); OldPine(); Frame(Cell * 2, 0, H); TallPine(); Frame(Cell * 3, 0, Cell); Bough(); Frame(Cell * 3, Cell, H); Spray();
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true); var c = new Color32[W * H]; for (int i = 0; i < c.Length; i++) c[i] = px[i];
            t.SetPixels32(c); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply(true, true);
            px = null; dice = null; trees = t;
            return t;
        }

        static void Frame(int x, int y0, int y1) { left = x; low = y0; high = y1; }

        /// <summary>One stroke inside the current cell, in pixels: from a to b, its half width changing on the way.</summary>
        static void Stroke(float x0, float y0, float x1, float y1, float r0, float r1, Color c)
        {
            float r = Mathf.Max(r0, r1) + 1f, dx = x1 - x0, dy = y1 - y0, len = Mathf.Max(0.0001f, dx * dx + dy * dy);
            int ax = Mathf.Max(3, (int)(Mathf.Min(x0, x1) - r)), bx = Mathf.Min(Cell - 4, (int)(Mathf.Max(x0, x1) + r) + 1), ay = Mathf.Max(0, (int)(Mathf.Min(y0, y1) - r)), by = Mathf.Min(high - low - 4, (int)(Mathf.Max(y0, y1) + r) + 1);
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    float t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / len), ex = x - x0 - dx * t, ey = y - y0 - dy * t, cover = Mathf.Lerp(r0, r1, t) + 0.5f - Mathf.Sqrt(ex * ex + ey * ey);
                    if (cover > 0f) FestivalArt.Over(ref px[(y + low) * W + x + left], c, cover);
                }
        }

        static readonly Color Ink = new Color(1f, 1f, 1f, 1f);

        static void Willow()
        {
            Stroke(122f, 0f, 112f, 120f, 13f, 9f, Ink); Stroke(112f, 120f, 128f, 250f, 9f, 6f, Ink);
            for (int i = 0; i < 7; i++) { float a = (-72f + i * 24f) * Mathf.Deg2Rad; Stroke(126f, 235f, 128f + 92f * Mathf.Sin(a), 330f + 105f * Mathf.Cos(a), 5f, 2f, Ink); }
            // long strands falling from the crown, some nearly to the ground
            for (int i = 0; i < 74; i++)
            {
                float u = Roll(-1f, 1f), x = 128f + 112f * u, y = 330f + 135f * Mathf.Sqrt(1f - u * u) * Roll(0.45f, 1f), end = Roll(70f, 230f) + 40f * (1f - Mathf.Abs(u)), sway = Roll(3f, 14f); int n = Mathf.Max(3, (int)((y - end) / 22f));
                for (int j = 0; j < n; j++)
                {
                    float t0 = j / (float)n, t1 = (j + 1) / (float)n, xa = x + sway * t0 * t0 + 3f * u * t0, xb = x + sway * t1 * t1 + 3f * u * t1, ya = Mathf.Lerp(y, end, t0), yb = Mathf.Lerp(y, end, t1);
                    Stroke(xa, ya, xb, yb, 1.5f, 1.3f, Ink); Stroke(xb, yb, xb + 5f, yb - 11f, 1.9f, 0.6f, Ink); Stroke(xa, ya - 8f, xa - 5f, ya - 19f, 1.9f, 0.6f, Ink);
                }
            }
        }

        /// <summary>A flat cushion of needles, all fanning upward.</summary>
        static void Pad(float cx, float cy, float rx, float ry, int n, float len, Color a, Color b)
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, u = Roll(-1f, 1f), v = Mathf.Lerp(1f, -0.35f, t) * Mathf.Sqrt(1f - u * u), g = u * 0.9f + Roll(-0.45f, 0.45f); float x = cx + u * rx, y = cy + v * ry;
                Stroke(x, y, x + Mathf.Sin(g) * len, y + Mathf.Cos(g) * len * 0.62f, 1.9f, 0.7f, Color.Lerp(a, b, Roll(0f, 1f) * (0.35f + 0.65f * (v + 0.35f))));
            }
        }

        static void OldPine()
        {
            Stroke(120f, 0f, 150f, 110f, 13f, 10f, Ink); Stroke(150f, 110f, 108f, 220f, 10f, 8f, Ink); Stroke(108f, 220f, 140f, 330f, 8f, 5f, Ink); Stroke(140f, 330f, 128f, 410f, 5f, 3f, Ink);
            float[,] arm = { { 146f, 140f, 216f, 176f }, { 122f, 190f, 44f, 218f }, { 118f, 250f, 204f, 278f }, { 128f, 295f, 52f, 326f }, { 138f, 350f, 196f, 372f }, { 130f, 400f, 122f, 438f } };
            for (int i = 0; i < 6; i++) { Stroke(arm[i, 0], arm[i, 1], arm[i, 2], arm[i, 3], 4.5f, 2f, Ink); float rx = i == 5 ? 52f : 42f; Pad(arm[i, 2] - (arm[i, 2] - 128f) * 0.14f, arm[i, 3], rx, 13f, 150, 17f, Ink, Ink); }
        }

        static void TallPine()
        {
            Stroke(128f, 0f, 131f, 490f, 9f, 2f, Ink);
            for (int i = 0; i < 15; i++)
            {
                float y = 165f + i * 22f, reach = Mathf.Lerp(98f, 14f, Mathf.Pow(i / 14f, 0.9f)) * Roll(0.72f, 1f), s = i % 2 == 0 ? 1f : -1f;
                for (int e = 0; e < 2; e++) { float x = 130f + s * (e == 0 ? 1f : -0.6f) * reach; Stroke(130f, y + 12f, x, y - 6f, 3f, 1.5f, Ink); Pad((130f + x) * 0.5f, y - 1f, Mathf.Abs(x - 130f) * 0.62f, 7f, 46, 13f, Ink, Ink); }
            }
        }

        static void Bough()
        {
            var bark = new Color(0.27f, 0.20f, 0.16f, 1f); var dark = new Color(0.09f, 0.18f, 0.14f, 1f); var pale = new Color(0.30f, 0.46f, 0.28f, 1f);
            Stroke(6f, 96f, 120f, 122f, 7f, 4f, bark); Stroke(120f, 122f, 232f, 108f, 4f, 1.5f, bark); Stroke(84f, 112f, 150f, 164f, 3.5f, 1.5f, bark); Stroke(130f, 120f, 196f, 78f, 3f, 1.5f, bark);
            Pad(196f, 76f, 46f, 16f, 170, 27f, dark, pale); Pad(76f, 108f, 58f, 16f, 180, 28f, dark, pale); Pad(188f, 114f, 58f, 18f, 210, 29f, dark, pale); Pad(140f, 164f, 62f, 20f, 230, 30f, dark, pale);
        }

        static void Spray()
        {
            var stem = new Color(0.36f, 0.46f, 0.20f, 1f); var dark = new Color(0.16f, 0.30f, 0.15f, 1f); var pale = new Color(0.52f, 0.66f, 0.30f, 1f);
            Stroke(4f, 160f, 110f, 176f, 2.4f, 2f, stem); Stroke(110f, 176f, 238f, 140f, 2f, 1f, stem); Stroke(70f, 170f, 150f, 214f, 1.8f, 1f, stem); Stroke(96f, 174f, 164f, 96f, 1.8f, 1f, stem);
            float[,] twig = { { 4f, 160f, 110f, 176f }, { 110f, 176f, 238f, 140f }, { 70f, 170f, 150f, 214f }, { 96f, 174f, 164f, 96f } };
            for (int i = 0; i < 62; i++)
            {
                // long pointed leaves, hanging
                int k = i % 4; float t = Roll(0.1f, 1f), x = Mathf.Lerp(twig[k, 0], twig[k, 2], t), y = Mathf.Lerp(twig[k, 1], twig[k, 3], t), a = Roll(-0.9f, 1.25f), len = Roll(38f, 66f), mx = x + Mathf.Sin(a) * len * 0.42f, my = y - Mathf.Cos(a) * len * 0.42f; var c = Color.Lerp(dark, pale, i / 62f * 0.6f + Roll(0f, 0.4f));
                Stroke(x, y, mx, my, 0.9f, 5.2f, c); Stroke(mx, my, x + Mathf.Sin(a * 0.86f) * len, y - Mathf.Cos(a * 0.86f) * len, 5.2f, 0.5f, c);
            }
        }
    }
}
