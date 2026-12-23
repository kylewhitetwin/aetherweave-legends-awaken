using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The look of the Chinampa Fields (owner, 23 Dec: "real materials, living chinampas, better crops, life and light"):
    /// painted plant pictures for every crop at three stages, woven-reed raft sides, furrowed soil, thatch, an egret,
    /// and the surfaces the farm view and the Lodge's beds share.
    ///
    /// Plants: Muse's growth pictures Resources/Farm/grow_&lt;crop&gt;_&lt;1|2|3&gt;.png (1 sprout, 2 growing, 3 ripe;
    /// transparent, the plant's foot at the bottom centre) are used when present; until then each is drawn here in
    /// code in the same shape, so dropping the files in changes nothing else.
    /// </summary>
    public static class FarmArt
    {
        // =====================================================================
        // plants
        // =====================================================================

        /// <summary>The art stage for a farm stage (0 just planted .. 4 ready): 0 sprout, 1 growing, 2 ripe.</summary>
        public static int ArtStage(int stage) { return stage <= 0 ? 0 : stage <= 2 ? 1 : 2; }

        /// <summary>How tall a crop's picture stands in the world, in metres (its ripe plant fills the picture).</summary>
        public static float CardHeight(string id)
        {
            switch (id)
            {
                case "maize": return 1.9f; case "beans": return 1.45f; case "squash": return 0.8f; case "chili": return 1.0f;
                case "tule": return 1.75f; case "amaranth": return 1.6f; case "marigold": return 0.85f; case "cacao": return 1.75f;
                case "maguey": return 1.55f; case "metz": return 1.05f;
            }
            return 1f;
        }

        public const float CardAspect = 0.8f;   // width / height of every plant picture (drawn in 128 x 160 units)
        const int PW = 128, PH = 160, PScale = 2;   // drawn at 256 x 320 so the near plots stay sharp (about 0.4 MB each)

        [AutoStaticsCleanup] static readonly Dictionary<string, Texture2D> plants = new Dictionary<string, Texture2D>();

        /// <summary>The picture of crop id at art stage 0..2 (Muse's file if delivered, else drawn here).</summary>
        public static Texture2D Plant(string id, int artStage)
        {
            artStage = Mathf.Clamp(artStage, 0, 2);
            string key = id + "_" + artStage;
            Texture2D t;
            if (plants.TryGetValue(key, out t) && t != null) return t;
            t = Resources.Load<Texture2D>("Farm/grow_" + id + "_" + (artStage + 1));
            if (t == null) t = DrawPlant(id, artStage);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            plants[key] = t;
            return t;
        }

        // ---------- a tiny painter: soft-edged shapes with an ink outline ----------

        class Paint
        {
            public readonly int w, h;
            public readonly Color[] px;
            readonly float S;   // drawing units to pixels: plants are drawn in 128 x 160 units on a bigger canvas
            public int pass;    // 0 outline and fill together, 1 outline only, 2 fill only (curves draw every outline first)
            public Paint(int w, int h, float scale = 1f) { this.w = w; this.h = h; S = scale; px = new Color[w * h]; }

            void Blend(int x, int y, Color c, float a)
            {
                if (a <= 0f || x < 0 || y < 0 || x >= w || y >= h) return;
                int i = y * w + x;
                var d = px[i];
                float oa = a + d.a * (1f - a);
                if (oa <= 0f) return;
                px[i] = new Color((c.r * a + d.r * d.a * (1f - a)) / oa, (c.g * a + d.g * d.a * (1f - a)) / oa, (c.b * a + d.b * d.a * (1f - a)) / oa, oa);
            }

            static Color Ink(Color c) { return new Color(c.r * 0.38f, c.g * 0.38f, c.b * 0.36f, 1f); }

            /// <summary>Fills where dist(x, y) &lt; 0 (in pixels), outlined in a darker ink first.</summary>
            void Shape(float x0, float y0, float x1, float y1, Func<float, float, float> distU, Color c, bool outline, Color? light = null)
            {
                x0 *= S; y0 *= S; x1 *= S; y1 *= S;
                float sc = S;
                Func<float, float, float> dist = (x, y) => distU(x / sc, y / sc) * sc;
                int ax = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1)) - 2), bx = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(x0, x1)) + 2);
                int ay = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1)) - 2), by = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(y0, y1)) + 2);
                var ink = Ink(c);
                for (int y = ay; y <= by; y++)
                    for (int x = ax; x <= bx; x++)
                    {
                        float d = dist(x + 0.5f, y + 0.5f);
                        if (outline && pass != 2) Blend(x, y, ink, Mathf.Clamp01(0.5f - (d - 1.1f * sc)));
                        if (pass == 1) continue;
                        float a = Mathf.Clamp01(0.5f - d);
                        if (a <= 0f) continue;
                        var col = c;
                        if (light.HasValue) col = Color.Lerp(c, light.Value, Mathf.Clamp01(-d / (4f * sc)) * 0.6f);   // lighter towards the middle
                        Blend(x, y, col, a);
                    }
            }

            public void Disc(float cx, float cy, float r, Color c, bool outline = true, Color? light = null)
            {
                Shape(cx - r - 2, cy - r - 2, cx + r + 2, cy + r + 2, (x, y) => new Vector2(x - cx, y - cy).magnitude - r, c, outline, light);
            }

            /// <summary>An ellipse rx × ry turned deg degrees anticlockwise.</summary>
            public void Ellipse(float cx, float cy, float rx, float ry, float deg, Color c, bool outline = true, Color? light = null)
            {
                float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a), m = Mathf.Max(rx, ry) + 2;
                Shape(cx - m, cy - m, cx + m, cy + m, (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    float u = dx * cs + dy * sn, v = -dx * sn + dy * cs;
                    float k = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry));
                    return (k - 1f) * Mathf.Min(rx, ry);
                }, c, outline, light);
            }

            /// <summary>A tapered stroke from (x0, y0) radius r0 to (x1, y1) radius r1.</summary>
            public void Line(float x0, float y0, float x1, float y1, float r0, float r1, Color c, bool outline = true)
            {
                var a = new Vector2(x0, y0); var b = new Vector2(x1, y1); var ab = b - a; float l2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
                float m = Mathf.Max(r0, r1) + 2;
                Shape(Mathf.Min(x0, x1) - m, Mathf.Min(y0, y1) - m, Mathf.Max(x0, x1) + m, Mathf.Max(y0, y1) + m, (x, y) =>
                {
                    var p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    return (a + ab * t - p).magnitude - Mathf.Lerp(r0, r1, t);
                }, c, outline);
            }

            /// <summary>A curved, tapered leaf or vine through three points (a quadratic curve).</summary>
            public void Curve(Vector2 p0, Vector2 p1, Vector2 p2, float r0, float r1, Color c, bool outline = true, int seg = 8)
            {
                // every segment's outline first, then every fill, so the joins don't show
                int keep = pass;
                for (int ps = outline ? 1 : 2; ps <= 2; ps++)
                {
                    pass = ps;
                    Vector2 prev = p0;
                    for (int i = 1; i <= seg; i++)
                    {
                        float t = i / (float)seg, t0 = (i - 1) / (float)seg;
                        var q = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                        Line(prev.x, prev.y, q.x, q.y, Mathf.Lerp(r0, r1, t0), Mathf.Lerp(r0, r1, t), c, outline);
                        prev = q;
                    }
                }
                pass = keep;
            }

            /// <summary>A pointed leaf from its foot (x, y) along deg (0 = straight up, positive = to the right).</summary>
            public void Leaf(float x, float y, float deg, float len, float wid, Color c, Color? vein = null)
            {
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                var mid = new Vector2(x, y) + dir * len * 0.5f;
                // an ellipse turned so its long axis follows dir
                Ellipse(mid.x, mid.y, wid * 0.5f, len * 0.5f, -deg, c, true, Color.Lerp(c, Color.white, 0.35f));
                if (vein.HasValue) Line(x, y, x + dir.x * len * 0.85f, y + dir.y * len * 0.85f, 0.6f, 0.3f, vein.Value, false);
            }

            public Texture2D Done()
            {
                var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
                // bleed colour into the clear pixels so mipmaps don't fringe dark
                var outPx = new Color[px.Length];
                for (int i = 0; i < px.Length; i++) { var c = px[i]; outPx[i] = c.a > 0f ? c : new Color(0.3f, 0.45f, 0.22f, 0f); }
                t.SetPixels(outPx);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                t.Apply(true);
                return t;
            }
        }

        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }
        static readonly Color Leaf1 = C(86, 150, 62), Leaf2 = C(112, 172, 74), LeafDark = C(58, 112, 48), Stalk = C(104, 156, 70), Pole = C(128, 92, 58);

        static Texture2D DrawPlant(string id, int st)
        {
            var p = new Paint(PW * PScale, PH * PScale, PScale);
            int hash = 0; foreach (char ch in id) hash = hash * 31 + ch;   // stable on every runtime
            var rng = new System.Random(hash * 7 + st);
            Func<float, float> R = (s) => (float)(rng.NextDouble() * 2.0 - 1.0) * s;
            float cx = PW * 0.5f, y0 = 3f;
            float k = st == 0 ? 0.32f : st == 1 ? 0.7f : 1f;   // how much of the picture the plant fills
            switch (id)
            {
                case "maize":
                {
                    float H = 150f * k;
                    p.Line(cx, y0, cx + 2, y0 + H, 3.2f * k + 1f, 1.4f, Stalk);
                    int n = st == 0 ? 3 : st == 1 ? 6 : 8;
                    for (int i = 0; i < n; i++)
                    {
                        float t = (i + 1f) / (n + 1f), y = y0 + H * t * 0.92f;
                        float s = i % 2 == 0 ? 1f : -1f, L = (st == 0 ? 26f : 46f) * (1.1f - t * 0.4f) * Mathf.Max(0.6f, k);
                        p.Curve(new Vector2(cx, y), new Vector2(cx + s * L * 0.5f, y + L * 0.45f), new Vector2(cx + s * L, y - L * 0.1f), 4.2f * Mathf.Max(0.55f, k), 0.6f, i % 2 == 0 ? Leaf1 : Leaf2);
                    }
                    if (st == 2)
                    {
                        foreach (var e in new[] { new Vector2(-1f, 0.46f), new Vector2(1f, 0.6f) })
                        {
                            float y = y0 + H * e.y, x = cx + e.x * 8f;
                            p.Ellipse(x, y, 5.5f, 14f, -e.x * 14f, C(244, 206, 84), true, C(255, 236, 150));
                            p.Ellipse(x + e.x * 3f, y - 3f, 3.5f, 12f, -e.x * 22f, Leaf2);   // the husk
                            p.Line(x, y + 12f, x + e.x * 3f, y + 18f, 1f, 0.5f, C(196, 150, 90), false);   // silk
                        }
                        for (int i = -2; i <= 2; i++) p.Line(cx + 2, y0 + H, cx + 2 + i * 6f, y0 + H - 4f + Mathf.Abs(i) * -2f + 12f, 1.2f, 0.5f, C(214, 180, 96));   // the tassel
                    }
                    break;
                }
                case "beans":
                {
                    float H = 150f * k;
                    if (st > 0) p.Line(cx, y0, cx, y0 + H, 2.6f, 2f, Pole);
                    Vector2 prev = new Vector2(cx, y0);
                    int steps = st == 0 ? 4 : 18;
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = i / (float)steps;
                        var q = new Vector2(cx + Mathf.Sin(t * 11f) * (st == 0 ? 2f : 7f), y0 + (st == 0 ? 18f : H) * t);
                        p.Line(prev.x, prev.y, q.x, q.y, 1.6f, 1.4f, Stalk, false);
                        if (i % 2 == 0 || st == 0)
                        {
                            float s = i % 4 == 0 ? -1f : 1f;
                            float r = st == 0 ? 5f : 6.5f;
                            p.Disc(q.x + s * 7f, q.y, r, i % 3 == 0 ? Leaf2 : Leaf1, true, Leaf2);
                            p.Disc(q.x + s * 11f, q.y + 3f, r * 0.8f, Leaf1, true, Leaf2);
                        }
                        prev = q;
                    }
                    if (st >= 1)
                        for (int i = 0; i < 6; i++)
                        {
                            float t = 0.25f + i * 0.11f, x = cx + Mathf.Sin(t * 11f) * 7f + (i % 2 == 0 ? -5f : 5f), y = y0 + H * t;
                            if (st == 2) p.Ellipse(x, y - 8f, 2.6f, 10f, i % 2 == 0 ? 8f : -8f, i % 3 == 0 ? C(120, 80, 110) : C(108, 150, 70));
                            else p.Disc(x, y, 2.4f, C(250, 236, 240), true);
                        }
                    break;
                }
                case "squash":
                {
                    float S = k;
                    for (int i = 0; i < (st == 0 ? 2 : 6); i++)
                    {
                        float x = cx + (st == 0 ? (i == 0 ? -7f : 7f) : R(42f * S)), y = y0 + (st == 0 ? 10f : 8f + rng.Next(0, (int)(48 * S)));
                        float r = st == 0 ? 6f : 13f + R(3f);
                        p.Line(cx, y0, x, y - r * 0.6f, 1.4f, 1f, Stalk, false);
                        p.Disc(x, y, r * S + (st == 0 ? 0f : 3f), i % 2 == 0 ? LeafDark : Leaf1, true, Leaf2);
                        for (int v = 0; v < 3; v++) p.Line(x, y - r * 0.5f, x + (v - 1) * r * 0.6f, y + r * 0.6f, 0.5f, 0.3f, C(150, 196, 120), false);
                    }
                    if (st == 1) p.Disc(cx + 8f, y0 + 40f * S, 6f, C(250, 196, 40), true, C(255, 236, 140));
                    if (st == 2)
                        foreach (var f in new[] { new Vector3(-20f, 14f, 17f), new Vector3(22f, 12f, 14f) })
                        {
                            p.Ellipse(cx + f.x, y0 + f.y, f.z, f.z * 0.75f, 0f, C(236, 132, 40), true, C(255, 190, 90));
                            for (int r = -1; r <= 1; r++) p.Line(cx + f.x + r * f.z * 0.45f, y0 + f.y - f.z * 0.6f, cx + f.x + r * f.z * 0.4f, y0 + f.y + f.z * 0.6f, 0.7f, 0.7f, C(190, 92, 26), false);
                            p.Line(cx + f.x, y0 + f.y + f.z * 0.7f, cx + f.x + 2f, y0 + f.y + f.z * 0.7f + 5f, 1.6f, 1.2f, C(110, 130, 60));
                        }
                    break;
                }
                case "chili":
                {
                    float H = 128f * k;
                    p.Line(cx, y0, cx, y0 + H * 0.55f, 2.4f * k + 0.8f, 1.4f, C(96, 130, 64));
                    var tips = new List<Vector2>();
                    for (int b = 0; b < (st == 0 ? 2 : 5); b++)
                    {
                        float a = -55f + b * (110f / Mathf.Max(1, (st == 0 ? 1 : 4)));
                        var from = new Vector2(cx, y0 + H * 0.4f);
                        var to = from + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * H * 0.55f;
                        p.Line(from.x, from.y, to.x, to.y, 1.4f, 0.9f, C(96, 130, 64), false);
                        tips.Add(to);
                        for (int l = 0; l < 4; l++)
                        {
                            float t = 0.35f + l * 0.2f;
                            var at = Vector2.Lerp(from, to, t);
                            p.Leaf(at.x, at.y, a + (l % 2 == 0 ? 50f : -50f), 12f * Mathf.Max(0.6f, k), 6f * Mathf.Max(0.6f, k), l % 2 == 0 ? Leaf1 : Leaf2);
                        }
                    }
                    if (st == 1) foreach (var tp in tips) p.Disc(tp.x, tp.y, 2.4f, C(248, 246, 236));
                    if (st == 2)
                        for (int i = 0; i < tips.Count + 3; i++)
                        {
                            var tp = tips[i % tips.Count] + new Vector2(R(10f), -6f - R(6f));
                            var col = i % 4 == 3 ? C(84, 150, 60) : C(214, 40, 28);
                            p.Line(tp.x, tp.y, tp.x + R(3f), tp.y - 16f, 3.2f, 0.8f, col);
                        }
                    break;
                }
                case "tule":
                {
                    int n = st == 0 ? 4 : 11;
                    for (int i = 0; i < n; i++)
                    {
                        float bx = cx + R(8f), tx = cx + R(36f) * k, ty = y0 + 150f * k * (0.72f + (float)rng.NextDouble() * 0.28f);
                        var col = Color.Lerp(C(118, 150, 70), C(150, 160, 86), (float)rng.NextDouble());
                        p.Curve(new Vector2(bx, y0), new Vector2((bx + tx) * 0.5f, ty * 0.6f), new Vector2(tx, ty), 2.2f, 0.7f, col, true, 6);
                        if (st == 2 && i % 2 == 0) p.Ellipse(tx, ty - 10f, 3f, 8f, 0f, C(126, 86, 48), true, C(170, 120, 70));
                    }
                    break;
                }
                case "amaranth":
                {
                    float H = 140f * k;
                    p.Line(cx, y0, cx + 1, y0 + H * 0.85f, 3f * k + 0.8f, 1.4f, C(150, 90, 80));
                    int n = st == 0 ? 2 : 7;
                    for (int i = 0; i < n; i++)
                    {
                        float t = (i + 1f) / (n + 1.5f), y = y0 + H * t * 0.8f, s = i % 2 == 0 ? 1f : -1f;
                        p.Leaf(cx, y, s * (55f - t * 20f), (st == 0 ? 14f : 30f) * (1.1f - t * 0.4f), st == 0 ? 8f : 15f, i % 3 == 0 ? C(120, 120, 60) : Leaf1, C(170, 60, 90));
                    }
                    if (st >= 1)
                    {
                        // the plume: a drooping crimson head (just a tuft while it's growing)
                        int dots = st == 2 ? 46 : 10;
                        for (int i = 0; i < dots; i++)
                        {
                            float t = i / (float)dots;
                            var at = new Vector2(cx + 1 + Mathf.Sin(t * 2.2f) * 20f * t * k, y0 + H * (0.84f + 0.16f * Mathf.Sin(t * Mathf.PI * 0.9f)) - t * t * 30f * k);
                            p.Disc(at.x + R(4f), at.y + R(4f), (st == 2 ? 5f : 3.2f) * (1f - t * 0.4f), i % 3 == 0 ? C(220, 60, 110) : C(190, 30, 80), true, C(250, 120, 160));
                        }
                    }
                    break;
                }
                case "marigold":
                {
                    float S = k;
                    for (int i = 0; i < (st == 0 ? 5 : 40); i++)
                    {
                        float a = R(75f), L = (st == 0 ? 14f : 20f + R(8f)) * Mathf.Max(0.7f, S);
                        float fx = cx + R(30f * S), fy = y0 + (st == 0 ? 0f : rng.Next(0, (int)(30 * S)));
                        p.Leaf(fx, fy, a, L, 5f, i % 2 == 0 ? LeafDark : Leaf1);
                    }
                    if (st == 1) for (int i = 0; i < 5; i++) p.Disc(cx + R(30f), y0 + 40f + R(10f), 4f, C(150, 160, 70), true, C(240, 170, 60));
                    if (st == 2)
                        for (int i = 0; i < 7; i++)
                        {
                            float fx = cx + R(38f), fy = y0 + 40f + R(16f);
                            p.Disc(fx, fy, 10f, C(240, 126, 18), true, C(255, 190, 60));
                            for (int r = 0; r < 8; r++) { float a = r * Mathf.PI / 4f; p.Disc(fx + Mathf.Cos(a) * 5f, fy + Mathf.Sin(a) * 5f, 3.5f, C(252, 168, 30), false); }
                            p.Disc(fx, fy, 2.4f, C(170, 80, 16), false);
                        }
                    break;
                }
                case "cacao":
                {
                    float H = 150f * k;
                    p.Line(cx, y0, cx - 2, y0 + H * 0.6f, 4.6f * k + 1f, 2.6f * k + 0.8f, C(112, 80, 56));
                    if (st > 0)
                    {
                        p.Line(cx - 2, y0 + H * 0.5f, cx - 26f * k, y0 + H * 0.75f, 2.4f, 1.4f, C(112, 80, 56));
                        p.Line(cx - 2, y0 + H * 0.55f, cx + 24f * k, y0 + H * 0.8f, 2.4f, 1.4f, C(112, 80, 56));
                    }
                    int n = st == 0 ? 3 : 22;
                    for (int i = 0; i < n; i++)
                    {
                        float x = cx + R(36f * k), y = y0 + H * (st == 0 ? 0.6f : 0.62f + (float)rng.NextDouble() * 0.36f);
                        var col = i % 5 == 0 ? C(176, 90, 56) : i % 2 == 0 ? LeafDark : Leaf1;   // a few bronze new leaves
                        p.Leaf(x, y, R(90f), (st == 0 ? 14f : 24f), st == 0 ? 7f : 10f, col);
                    }
                    if (st == 2)
                        foreach (var pod in new[] { new Vector3(-7f, 0.32f, 0f), new Vector3(8f, 0.24f, 1f), new Vector3(-5f, 0.14f, 2f), new Vector3(9f, 0.42f, 0f) })
                        {
                            var col = pod.z == 0f ? C(232, 170, 50) : pod.z == 1f ? C(200, 96, 40) : C(150, 60, 50);
                            p.Ellipse(cx + pod.x, y0 + H * pod.y + 10f, 6f, 12f, pod.x > 0 ? -10f : 10f, col, true, Color.Lerp(col, Color.white, 0.4f));
                            p.Line(cx + pod.x, y0 + H * pod.y, cx + pod.x, y0 + H * pod.y + 20f, 0.6f, 0.6f, Color.Lerp(col, Color.black, 0.3f), false);
                        }
                    break;
                }
                case "maguey":
                {
                    float S = st == 0 ? 0.35f : st == 1 ? 0.75f : 0.85f;
                    var blue = C(100, 152, 138);
                    int n = st == 0 ? 5 : 11;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -78f + i * (156f / (n - 1)) + R(4f);
                        float L = (52f + R(8f)) * S * (1f - Mathf.Abs(a) / 260f);
                        var dir = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
                        var tip = new Vector2(cx, y0) + dir * L;
                        p.Curve(new Vector2(cx, y0), new Vector2(cx, y0) + dir * L * 0.55f + new Vector2(0f, 4f * S), tip, 7.5f * S + 1f, 0.6f, i % 2 == 0 ? blue : C(120, 170, 150), true, 6);
                        p.Line(tip.x, tip.y, tip.x + dir.x * 4f, tip.y + dir.y * 4f, 0.8f, 0.3f, C(70, 50, 40), false);   // the spine
                    }
                    if (st == 2)
                    {
                        // the flowering stalk (quiote) with golden flower tufts
                        p.Line(cx, y0 + 20f, cx + 2f, PH - 6f, 3f, 1.6f, C(128, 132, 76));
                        for (int i = 0; i < 5; i++)
                        {
                            float y = 96f + i * 12f, s = i % 2 == 0 ? 1f : -1f;
                            p.Line(cx + 1.5f, y, cx + s * 14f, y + 6f, 1.2f, 0.8f, C(128, 132, 76), false);
                            p.Disc(cx + s * 15f, y + 8f, 4.5f, C(236, 196, 60), true, C(255, 236, 130));
                        }
                    }
                    break;
                }
                case "metz":
                {
                    float H = 140f * k;
                    if (st > 0)
                    {
                        p.Line(cx - 14f, y0, cx - 14f, y0 + H, 1.6f, 1.4f, Pole);
                        p.Line(cx + 14f, y0, cx + 14f, y0 + H, 1.6f, 1.4f, Pole);
                        for (int i = 1; i <= 3; i++) p.Line(cx - 15f, y0 + H * i / 3.4f, cx + 15f, y0 + H * i / 3.4f, 1.1f, 1.1f, Pole);
                    }
                    Vector2 prev = new Vector2(cx, y0);
                    int steps = st == 0 ? 3 : 14;
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = i / (float)steps;
                        var q = new Vector2(cx + Mathf.Sin(t * 9f) * (st == 0 ? 3f : 12f), y0 + (st == 0 ? 16f : H * 0.95f) * t);
                        p.Line(prev.x, prev.y, q.x, q.y, 1.3f, 1.1f, Stalk, false);
                        if (i % 2 == 0 || st == 0) { float s = i % 4 == 0 ? -1f : 1f; p.Disc(q.x + s * 5f, q.y, st == 0 ? 4.5f : 5.5f, Leaf1, true, Leaf2); p.Disc(q.x + s * 8f, q.y - 2f, st == 0 ? 3.6f : 4.5f, LeafDark, true, Leaf1); }
                        prev = q;
                    }
                    if (st == 1) for (int i = 0; i < 4; i++) p.Ellipse(cx + R(14f), y0 + H * (0.45f + i * 0.13f), 2.4f, 7f, R(30f), C(214, 228, 200));
                    if (st == 2)
                        for (int i = 0; i < 5; i++)
                        {
                            float fx = cx + R(16f), fy = y0 + H * (0.38f + i * 0.13f);
                            p.Disc(fx, fy, 10.5f, C(244, 248, 255), true, Color.white);
                            p.Disc(fx, fy, 4f, C(190, 214, 255), false);
                            for (int r = 0; r < 5; r++) { float a = r * Mathf.PI * 0.4f + 0.3f; p.Line(fx, fy, fx + Mathf.Cos(a) * 9f, fy + Mathf.Sin(a) * 9f, 0.5f, 0.3f, C(200, 214, 236), false); }
                        }
                    break;
                }
                default: return null;
            }
            return p.Done();
        }

        // =====================================================================
        // surfaces
        // =====================================================================

        [AutoStaticsCleanup] static Texture2D wattle, soil, thatch, reedCard, egret, ripple, lily;

        static Texture2D Make(int w, int h, bool alpha, Func<int, int, Color> f)
        {
            var t = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, true);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels32(px);
            t.wrapMode = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(true);
            return t;
        }

        static float Noise(float x, float y) { return Mathf.PerlinNoise(x, y); }

        /// <summary>The raft's woven side: bundles of reeds lying along it, held by stakes (one repeat per metre).</summary>
        public static Texture2D Wattle()
        {
            if (wattle == null) wattle = CityTex.Load("farm_wattle");
            if (wattle == null) wattle = Make(128, 64, false, (x, y) =>
            {
                int band = y / 8; float fy = (y % 8) / 8f;
                float sh = Mathf.Sin(fy * Mathf.PI);                                  // each reed bundle is round
                float n = Noise(x * 0.08f + band * 3.1f, band * 1.7f) * 0.25f + Noise(x * 0.6f, y * 0.6f) * 0.12f;
                bool stake = x % 32 < 5 && ((x / 32 + band) % 2 == 0 || x % 32 < 3);
                float v = 0.42f + sh * 0.42f + n;
                var c = new Color(0.66f * v, 0.58f * v, 0.34f * v, 1f);
                if (stake) { float s = Mathf.Sin((x % 32) / 5f * Mathf.PI); c = new Color(0.34f, 0.24f, 0.15f) * (0.6f + s * 0.5f); c.a = 1f; }
                if ((x + band * 11) % 41 < 2) c *= 0.75f;                               // the reed ends
                c.a = 1f; return c;
            });
            return wattle;
        }

        /// <summary>The planted soil of a plot: dark loam with two raised furrows running front to back (u across the plot).</summary>
        public static Texture2D Soil()
        {
            if (soil == null) soil = CityTex.Load("farm_soil");
            if (soil == null) soil = Make(128, 128, false, (x, y) =>
            {
                float u = x / 128f;
                float ridge = Mathf.Max(Mathf.Exp(-Mathf.Pow((u - 0.26f) / 0.1f, 2f)), Mathf.Exp(-Mathf.Pow((u - 0.74f) / 0.1f, 2f)));
                float n = Noise(x * 0.09f, y * 0.09f) * 0.35f + Noise(x * 0.5f + 3f, y * 0.5f) * 0.25f;
                float v = 0.5f + ridge * 0.35f + (n - 0.3f) * 0.5f;
                if (Noise(x * 0.35f + 9f, y * 0.35f) > 0.78f) v *= 0.75f;              // clods
                return new Color(v, v * 0.9f, v * 0.82f, 1f);
            });
            return soil;
        }

        /// <summary>Thatch: golden straw hanging in overlapping courses.</summary>
        public static Texture2D Thatch()
        {
            if (thatch == null) thatch = CityTex.Load("farm_thatch");
            if (thatch == null) thatch = Make(64, 64, false, (x, y) =>
            {
                float course = (y % 16) / 16f;
                float strand = Noise(x * 0.9f, y * 0.05f) * 0.5f + Noise(x * 2.3f, 3f) * 0.3f;
                float v = 0.55f + strand * 0.4f - (1f - course) * 0.22f;
                return new Color(0.86f * v, 0.72f * v, 0.42f * v, 1f);
            });
            return thatch;
        }

        /// <summary>A clump of reeds for the canal edges (transparent).</summary>
        public static Texture2D ReedCard()
        {
            if (reedCard == null) reedCard = Resources.Load<Texture2D>("Farm/reed_clump");
            if (reedCard == null)
            {
                var p = new Paint(96, 128);
                var rng = new System.Random(5);
                for (int i = 0; i < 14; i++)
                {
                    float bx = 48f + (float)(rng.NextDouble() - 0.5) * 18f, tx = 48f + (float)(rng.NextDouble() - 0.5) * 80f, ty = 70f + (float)rng.NextDouble() * 56f;
                    var col = Color.Lerp(C(96, 136, 62), C(146, 156, 84), (float)rng.NextDouble());
                    p.Curve(new Vector2(bx, 0f), new Vector2((bx + tx) * 0.5f, ty * 0.6f), new Vector2(tx, ty), 2f, 0.6f, col, true, 6);
                    if (i % 4 == 0) p.Ellipse(tx, ty - 8f, 2.6f, 7f, 0f, C(120, 84, 50));
                }
                reedCard = p.Done();
            }
            return reedCard;
        }

        /// <summary>A white egret standing in the shallows, side on (transparent).</summary>
        public static Texture2D Egret()
        {
            if (egret == null) egret = Resources.Load<Texture2D>("Farm/egret");
            if (egret == null)
            {
                var p = new Paint(96, 128);
                var white = C(246, 246, 242); var leg = C(40, 40, 36);
                p.Line(40f, 4f, 44f, 44f, 1.2f, 1.2f, leg, false);
                p.Line(52f, 4f, 50f, 44f, 1.2f, 1.2f, leg, false);
                p.Ellipse(48f, 54f, 22f, 12f, 18f, white, true, Color.white);                // the body
                p.Line(28f, 46f, 16f, 40f, 4f, 1f, white);                                     // the tail
                p.Curve(new Vector2(62f, 60f), new Vector2(76f, 74f), new Vector2(64f, 92f), 4.5f, 3f, white, true, 8);   // the S neck
                p.Disc(66f, 96f, 6f, white, true, Color.white);                                // the head
                p.Line(70f, 96f, 92f, 92f, 1.8f, 0.5f, C(236, 190, 60));                        // the beak
                p.Disc(67f, 98f, 1.1f, C(20, 20, 20), false);
                egret = p.Done();
            }
            return egret;
        }

        [AutoStaticsCleanup] static Texture2D butterfly;

        /// <summary>One butterfly wing pair seen from above, wings spread (transparent); the farm flaps it by squashing x.</summary>
        public static Texture2D Butterfly()
        {
            if (butterfly == null) butterfly = Resources.Load<Texture2D>("Farm/butterfly");
            if (butterfly == null)
            {
                var p = new Paint(64, 64);
                var wing = Color.white;   // tinted per butterfly
                p.Ellipse(20f, 40f, 16f, 12f, 30f, wing, true, Color.white);
                p.Ellipse(44f, 40f, 16f, 12f, -30f, wing, true, Color.white);
                p.Ellipse(23f, 22f, 10f, 8f, -20f, wing, true, Color.white);
                p.Ellipse(41f, 22f, 10f, 8f, 20f, wing, true, Color.white);
                p.Line(32f, 16f, 32f, 48f, 2f, 1.4f, C(40, 34, 30), false);
                butterfly = p.Done();
            }
            return butterfly;
        }

        /// <summary>A soft ring for fish rising in the canals.</summary>
        public static Texture2D Ripple()
        {
            if (ripple == null) ripple = Make(64, 64, true, (x, y) =>
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f;
                float a = Mathf.Exp(-Mathf.Pow((d - 0.8f) / 0.08f, 2f)) * 0.9f + Mathf.Exp(-Mathf.Pow((d - 0.55f) / 0.06f, 2f)) * 0.4f;
                return new Color(1f, 1f, 1f, a);
            });
            return ripple;
        }

        /// <summary>A lily pad with its notch (transparent).</summary>
        public static Texture2D Lily()
        {
            if (lily == null) lily = Resources.Load<Texture2D>("Farm/lily_pad");
            if (lily == null)
            {
                var p = new Paint(64, 64);
                p.Disc(32f, 32f, 28f, C(70, 132, 66), true, C(110, 170, 90));
                // the notch: clear a wedge
                for (int y = 0; y < 64; y++)
                    for (int x = 32; x < 64; x++)
                        if (Mathf.Abs(y - 32f) < (x - 32f) * 0.28f) p.px[y * 64 + x] = new Color(0f, 0f, 0f, 0f);
                for (int r = 0; r < 7; r++) { float a = r * Mathf.PI * 2f / 7f + 0.4f; p.Line(32f, 32f, 32f + Mathf.Cos(a) * 24f, 32f + Mathf.Sin(a) * 24f, 0.5f, 0.3f, C(130, 180, 110), false); }
                lily = p.Done();
            }
            return lily;
        }

        /// <summary>A lit surface: the 3D Lodge's painted tex_&lt;name&gt; with its normal map when present (one repeat per
        /// tileMetres on the farm's 1 m UVs), else the code-made fallback tinted to the palette with a normal map made from it.</summary>
        public static Material Surface(string name, Texture2D fallback, Color tint, float tileMetres, float smooth = 0.12f, float bump = 1f, Color? texTint = null)
        {
            var tex = name != null ? CityTex.Load(name) : null;
            Material m;
            if (tex == null)
            {
                m = RenderKit.Lit(fallback, tint, smooth);
                RenderKit.Bump(m, RenderKit.NormalFrom(fallback, 2.5f), bump);
            }
            else
            {
                m = RenderKit.Lit(tex, texTint ?? Color.white, smooth);
                RenderKit.Bump(m, CityTex.LoadNormal(name), bump);
            }
            m.mainTextureScale = new Vector2(1f / tileMetres, 1f / tileMetres);
            return m;
        }
    }
}
