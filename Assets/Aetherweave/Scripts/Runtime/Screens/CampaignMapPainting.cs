using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The world map's painted land (Muse's painting, 29 Dec) and the story trail on it (Kyle, 29 Dec): Tezca's footprints
    /// on land and a teal line at sea as far as his story has come, and Aldent's ships, a little closer every chapter: one
    /// sail far off the coast, then Chalchapan's harbour, his march inland, and at last his camps round the lake.
    /// The painting, its close-up grounds and where each ground lies are in Resources/MapArt (made by Tools/art/map_world.py,
    /// which also fits the painting to Land()). Without them the map draws itself in ink as it did before.
    /// </summary>
    public partial class CampaignMapScreen
    {
        class Pic { public Color32[] px; public int w, h; }
        [AutoStaticsCleanup] static Pic painting;
        [AutoStaticsCleanup] static Pic[] cover;       // three pictures: how much of each ground lies where (r, g, b)
        [AutoStaticsCleanup] static Pic[] grounds;     // in the order of GroundNames
        static readonly string[] GroundNames = { "jungle", "highland_grass", "maize", "swamp", "sand", "rock", "sea", "lake" };
        const float GroundRepeat = 0.067f;             // one close-up picture covers this much of the world (u)

        static Pic LoadPic(string name)
        {
            var ta = Resources.Load<TextAsset>("MapArt/" + name);
            if (ta == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Pic p = null;
            if (t.LoadImage(ta.bytes)) p = new Pic { px = t.GetPixels32(), w = t.width, h = t.height };
            Object.Destroy(t);
            Resources.UnloadAsset(ta);
            return p;
        }

        static void LoadPainting()
        {
            if (painting != null) return;
            var p = LoadPic("world_painting");
            var c = new Pic[3]; var g = new Pic[GroundNames.Length];
            for (int i = 0; i < c.Length; i++) if ((c[i] = LoadPic("cover_" + i)) == null) return;
            for (int i = 0; i < g.Length; i++) if ((g[i] = LoadPic("detail_" + GroundNames[i])) == null) return;
            cover = c; grounds = g; painting = p;
        }

        /// <summary>The pixels are only needed while the map is painted: let them go with the screen.</summary>
        static void FreePainting() { trailMask = -1; painting = null; cover = null; grounds = null; }

        static float Cubic(float a, float b, float c, float d, float t)
        {
            return b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
        }

        /// <summary>The painted world at a point (0 to 255), with its ground's close-up brushwork mixed in by detail (0 to 1).</summary>
        static void Painted(float u, float v, float detail, out float r, out float g, out float b)
        {
            var P = painting;
            float x = u * P.w - 0.5f, y = v * P.h - 0.5f;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            if (detail <= 0f)
            {
                int xa = Mathf.Clamp(xi, 0, P.w - 1), xb = Mathf.Clamp(xi + 1, 0, P.w - 1), ya = Mathf.Clamp(yi, 0, P.h - 1) * P.w, yb = Mathf.Clamp(yi + 1, 0, P.h - 1) * P.w;
                var p00 = P.px[ya + xa]; var p10 = P.px[ya + xb]; var p01 = P.px[yb + xa]; var p11 = P.px[yb + xb];
                float k00 = (1f - fx) * (1f - fy), k10 = fx * (1f - fy), k01 = (1f - fx) * fy, k11 = fx * fy;
                r = p00.r * k00 + p10.r * k10 + p01.r * k01 + p11.r * k11;
                g = p00.g * k00 + p10.g * k10 + p01.g * k01 + p11.g * k11;
                b = p00.b * k00 + p10.b * k10 + p01.b * k01 + p11.b * k11;
                return;
            }
            // close up the painting is stretched: a cubic keeps its strokes smooth
            float r0 = 0f, r1 = 0f, r2 = 0f, r3 = 0f, g0 = 0f, g1 = 0f, g2 = 0f, g3 = 0f, b0 = 0f, b1 = 0f, b2 = 0f, b3 = 0f;
            int c0 = Mathf.Clamp(xi - 1, 0, P.w - 1), c1 = Mathf.Clamp(xi, 0, P.w - 1), c2 = Mathf.Clamp(xi + 1, 0, P.w - 1), c3 = Mathf.Clamp(xi + 2, 0, P.w - 1);
            for (int j = 0; j < 4; j++)
            {
                int row = Mathf.Clamp(yi - 1 + j, 0, P.h - 1) * P.w;
                var q0 = P.px[row + c0]; var q1 = P.px[row + c1]; var q2 = P.px[row + c2]; var q3 = P.px[row + c3];
                float cr = Cubic(q0.r, q1.r, q2.r, q3.r, fx), cg = Cubic(q0.g, q1.g, q2.g, q3.g, fx), cb = Cubic(q0.b, q1.b, q2.b, q3.b, fx);
                if (j == 0) { r0 = cr; g0 = cg; b0 = cb; } else if (j == 1) { r1 = cr; g1 = cg; b1 = cb; } else if (j == 2) { r2 = cr; g2 = cg; b2 = cb; } else { r3 = cr; g3 = cg; b3 = cb; }
            }
            r = Cubic(r0, r1, r2, r3, fy); g = Cubic(g0, g1, g2, g3, fy); b = Cubic(b0, b1, b2, b3, fy);
            float tu = Mathf.Repeat(u / GroundRepeat, 1f), tv = Mathf.Repeat(v / Aspect / GroundRepeat, 1f);
            for (int i = 0; i < cover.Length; i++)
            {
                var C = cover[i];
                float cx = Mathf.Clamp(u * C.w - 0.5f, 0f, C.w - 1.001f), cy = Mathf.Clamp(v * C.h - 0.5f, 0f, C.h - 1.001f);
                int ci = (int)cx, cj = (int)cy; float kx = cx - ci, ky = cy - cj;
                var a00 = C.px[cj * C.w + ci]; var a10 = C.px[cj * C.w + ci + 1]; var a01 = C.px[(cj + 1) * C.w + ci]; var a11 = C.px[(cj + 1) * C.w + ci + 1];
                float w00 = (1f - kx) * (1f - ky), w10 = kx * (1f - ky), w01 = (1f - kx) * ky, w11 = kx * ky;
                for (int ch = 0; ch < 3 && i * 3 + ch < grounds.Length; ch++)
                {
                    float w = ch == 0 ? a00.r * w00 + a10.r * w10 + a01.r * w01 + a11.r * w11 : ch == 1 ? a00.g * w00 + a10.g * w10 + a01.g * w01 + a11.g * w11 : a00.b * w00 + a10.b * w10 + a01.b * w01 + a11.b * w11;
                    if (w < 6f) continue;
                    var G = grounds[i * 3 + ch];
                    float gx = tu * G.w, gy = tv * G.h; int gi = (int)gx % G.w, gj = (int)gy % G.h; float hx = gx - (int)gx, hy = gy - (int)gy;
                    int gi1 = (gi + 1) % G.w, gj1 = (gj + 1) % G.h;
                    var d00 = G.px[gj * G.w + gi]; var d10 = G.px[gj * G.w + gi1]; var d01 = G.px[gj1 * G.w + gi]; var d11 = G.px[gj1 * G.w + gi1];
                    float e00 = (1f - hx) * (1f - hy), e10 = hx * (1f - hy), e01 = (1f - hx) * hy, e11 = hx * hy, s = w / 255f * 0.75f * detail;
                    r += (d00.r * e00 + d10.r * e10 + d01.r * e01 + d11.r * e11 - 128f) * s;
                    g += (d00.g * e00 + d10.g * e10 + d01.g * e01 + d11.g * e11 - 128f) * s;
                    b += (d00.b * e00 + d10.b * e10 + d01.b * e01 + d11.b * e11 - 128f) * s;
                }
            }
        }

        // ---------------------------------------------------------------------
        // the story trail, stamped on the painting: footprints and brushed strokes
        // ---------------------------------------------------------------------

        /// <summary>One mark in stretched map space (u times Aspect, v): a stroke from a to b as wide as r, or a footprint at a, heading along b.</summary>
        struct Stamp { public Vector2 a, b; public float r; public bool foot; public Color32 c, rim; public float rimW; }
        [AutoStaticsCleanup] static List<Stamp> trailNear, trailFar;
        [AutoStaticsCleanup] static int trailMask = -1;

        static readonly Color32 Cream = new Color32(255, 242, 212, 255), FootCol = new Color32(104, 38, 18, 255), SeaCol = new Color32(12, 88, 96, 255), AldentCol = new Color32(158, 18, 20, 255);

        // where Aldent's fleet lies in each chapter (I to X; it stays at X's place in XI), and the way it came
        static Vector2[][] FleetAt =
        {
            new[] { new Vector2(0.7f, 0.915f) },
            new[] { new Vector2(0.705f, 0.89f) },
            new[] { new Vector2(0.69f, 0.865f), new Vector2(0.725f, 0.88f) },
            new[] { new Vector2(0.7f, 0.83f), new Vector2(0.735f, 0.85f) },
            new[] { new Vector2(0.735f, 0.775f), new Vector2(0.745f, 0.72f), new Vector2(0.71f, 0.745f) },
            new[] { new Vector2(0.625f, 0.835f), new Vector2(0.65f, 0.79f), new Vector2(0.66f, 0.84f), new Vector2(0.645f, 0.745f) },
            new[] { new Vector2(0.665f, 0.735f), new Vector2(0.69f, 0.72f), new Vector2(0.675f, 0.765f) },
            new[] { new Vector2(0.645f, 0.72f), new Vector2(0.67f, 0.705f), new Vector2(0.665f, 0.745f) },
            new[] { new Vector2(0.625f, 0.722f), new Vector2(0.65f, 0.7f), new Vector2(0.65f, 0.735f) },
            new[] { new Vector2(0.605f, 0.716f), new Vector2(0.625f, 0.7f), new Vector2(0.635f, 0.728f), new Vector2(0.655f, 0.705f) },
        };
        static Vector2[] FleetWay =
        {
            new Vector2(0.72f, 0.965f), new Vector2(0.7f, 0.915f), new Vector2(0.705f, 0.89f), new Vector2(0.71f, 0.87f), new Vector2(0.72f, 0.835f), new Vector2(0.73f, 0.745f),
            new Vector2(0.645f, 0.805f), new Vector2(0.675f, 0.74f), new Vector2(0.655f, 0.72f), new Vector2(0.635f, 0.715f), new Vector2(0.615f, 0.71f),
        };
        // the high road his army takes from there: near Ehecatepec by X, at the lake by XI
        static Vector2[] MarchWay = { new Vector2(0.585f, 0.675f), new Vector2(0.53f, 0.63f), new Vector2(0.475f, 0.585f), new Vector2(0.43f, 0.555f), new Vector2(0.39f, 0.57f), new Vector2(0.365f, 0.6f) };

        /// <summary>The furthest chapter reached (0 is Chapter I).</summary>
        static int StoryAt() { int c = 0; for (int i = 0; i < chapterOpen.Length; i++) if (chapterOpen[i]) c = i; return c; }

        static List<Stamp> Trail(bool near)
        {
            if (trailNear == null || trailFar == null || trailMask != PaintKey()) { trailNear = BuildTrail(0.44f); trailFar = BuildTrail(1f); trailMask = PaintKey(); }
            return near ? trailNear : trailFar;
        }

        static Vector2 Stretch(Vector2 uv) { return new Vector2(uv.x * Aspect, uv.y); }

        static List<Vector2> Smooth(List<Vector2> p)
        {
            for (int n = 0; n < 3; n++)
            {
                var q = new List<Vector2> { p[0] };
                for (int i = 1; i < p.Count; i++) { q.Add(Vector2.Lerp(p[i - 1], p[i], 0.25f)); q.Add(Vector2.Lerp(p[i - 1], p[i], 0.75f)); }
                q.Add(p[p.Count - 1]); p = q;
            }
            return p;
        }

        /// <summary>Points at an even step along a line, each with the way it heads.</summary>
        static List<KeyValuePair<Vector2, Vector2>> Steps(List<Vector2> p, float step)
        {
            var o = new List<KeyValuePair<Vector2, Vector2>>(); float at = 0f;
            for (int i = 1; i < p.Count; i++)
            {
                var d = p[i] - p[i - 1]; float l = d.magnitude;
                if (l < 1e-6f) continue;
                d /= l;
                for (; at <= l; at += step) o.Add(new KeyValuePair<Vector2, Vector2>(p[i - 1] + d * at, d));
                at -= l;
            }
            return o;
        }

        /// <summary>Every mark of the trail; big ones for the whole-world view, small ones (size below 1) close up.</summary>
        static List<Stamp> BuildTrail(float size)
        {
            var o = new List<Stamp>();
            if (actShown != 0) return o;   // Act II begins with a clean map
            int story = StoryAt();
            // Aldent first, so Tezca's own steps lie on top
            var way = new List<Vector2>();
            for (int i = 0; i < FleetWay.Length && i <= Mathf.Min(story, 9) + 1; i++) way.Add(Stretch(FleetWay[i]));
            foreach (var s in Steps(Smooth(way), 0.014f * size)) o.Add(new Stamp { a = s.Key, b = s.Key + s.Value * 0.007f * size, r = 0.0016f * size, c = AldentCol, rim = Cream, rimW = 0.0008f * size });
            if (story >= 9)
            {
                var road = new List<Vector2>();
                for (int i = 0; i < (story >= 10 ? MarchWay.Length : 3); i++) road.Add(Stretch(MarchWay[i]));
                foreach (var s in Steps(Smooth(road), 0.016f * size))
                {
                    var side = new Vector2(-s.Value.y, s.Value.x); var tip = s.Key + s.Value * 0.0045f * size;
                    foreach (float k in new[] { -1f, 1f }) o.Add(new Stamp { a = tip, b = s.Key - s.Value * 0.002f * size + side * k * 0.0055f * size, r = 0.0014f * size, c = AldentCol, rim = Cream, rimW = 0.0007f * size });
                }
            }
            if (legPaths == null) return o;
            for (int leg = 0; leg < legPaths.Length; leg++)
            {
                if (leg + 1 >= chapterOpen.Length || !chapterOpen[leg + 1] || legPaths[leg] == null) continue;
                var lp = legPaths[leg]; int from = 0;
                while (from < lp.uv.Count - 1)
                {
                    bool sea = lp.sea[from + 1]; int to = from + 1;
                    while (to + 1 < lp.uv.Count && lp.sea[to + 1] == sea) to++;
                    var line = new List<Vector2>(); for (int i = from; i <= to; i++) line.Add(Stretch(lp.uv[i]));
                    if (sea)
                    {
                        var st = Steps(line, 0.0035f * size); Vector2 last = Vector2.zero;
                        for (int i = 0; i < st.Count; i++)
                        {
                            var p = st[i].Key + new Vector2(-st[i].Value.y, st[i].Value.x) * Mathf.Sin(i * 0.7f) * 0.003f * size;
                            if (i > 0) o.Add(new Stamp { a = last, b = p, r = 0.0016f * size, c = SeaCol, rim = Cream, rimW = 0.0011f * size });
                            last = p;
                        }
                    }
                    else
                    {
                        var st = Steps(line, 0.0125f * size);
                        for (int i = 0; i < st.Count; i++)
                            o.Add(new Stamp { foot = true, a = st[i].Key + new Vector2(-st[i].Value.y, st[i].Value.x) * (i % 2 == 0 ? -0.0042f : 0.0042f) * size, b = st[i].Value, r = 0.0145f * size, c = FootCol, rim = Cream, rimW = 0.001f * size });
                    }
                    from = to;
                }
            }
            return o;
        }

        static float Ell(float x, float y, float rx, float ry) { return (Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry)) - 1f) * Mathf.Min(rx, ry); }

        /// <summary>How far outside a mark a point is (below 0 inside it).</summary>
        static float StampDist(ref Stamp s, Vector2 p)
        {
            if (!s.foot)
            {
                var ab = s.b - s.a; float t = Mathf.Clamp01(Vector2.Dot(p - s.a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                return (p - (s.a + ab * t)).magnitude - s.r;
            }
            // a footprint: heel, ball and three toes, r long
            var d = (p - s.a) / s.r; float x = d.x * s.b.x + d.y * s.b.y, y = -d.x * s.b.y + d.y * s.b.x;
            float f = Mathf.Min(Ell(x + 0.3f, y, 0.2f, 0.16f), Ell(x - 0.03f, y, 0.26f, 0.21f));
            f = Mathf.Min(f, Ell(x - 0.4f, y, 0.09f, 0.075f));
            f = Mathf.Min(f, Mathf.Min(Ell(x - 0.35f, y - 0.19f, 0.08f, 0.07f), Ell(x - 0.35f, y + 0.19f, 0.08f, 0.07f)));
            return f * s.r;
        }

        /// <summary>Stamps the trail on rows y0 to y1 of an area's picture: first every mark's pale rim, then its colour.</summary>
        static void PaintTrail(float u0, float v0, float u1, float v1, int W, int H, Color32[] px, int y0, int y1)
        {
            float perV = H / (v1 - v0), perX = W / ((u1 - u0) * Aspect), soft = 0.6f / perV;
            var marks = Trail(perV > 2400f);
            for (int pass = 0; pass < 2; pass++)
                for (int n = 0; n < marks.Count; n++)
                {
                    var s = marks[n];
                    float reach = (s.foot ? s.r * 0.62f : s.r) + s.rimW + soft * 2f;
                    float lo = (s.foot ? s.a.y : Mathf.Min(s.a.y, s.b.y)) - reach, hi = (s.foot ? s.a.y : Mathf.Max(s.a.y, s.b.y)) + reach;
                    int ya = Mathf.Max(y0, Mathf.FloorToInt((lo - v0) * perV)), yb = Mathf.Min(y1, Mathf.CeilToInt((hi - v0) * perV));
                    if (ya >= yb) continue;
                    float le = (s.foot ? s.a.x : Mathf.Min(s.a.x, s.b.x)) - reach, ri = (s.foot ? s.a.x : Mathf.Max(s.a.x, s.b.x)) + reach;
                    int xa = Mathf.Max(0, Mathf.FloorToInt((le - u0 * Aspect) * perX)), xb = Mathf.Min(W, Mathf.CeilToInt((ri - u0 * Aspect) * perX));
                    for (int y = ya; y < yb; y++)
                        for (int x = xa; x < xb; x++)
                        {
                            float d = StampDist(ref s, new Vector2(u0 * Aspect + (x + 0.5f) / perX, v0 + (y + 0.5f) / perV));
                            float k = Mathf.Clamp01(0.5f - (pass == 0 ? d - s.rimW : d) / (soft * 2f)) * (pass == 0 ? 0.8f : 0.92f);
                            if (k <= 0f) continue;
                            var c = pass == 0 ? s.rim : s.c; var o = px[y * W + x];
                            px[y * W + x] = new Color32((byte)Mathf.Lerp(o.r, c.r, k), (byte)Mathf.Lerp(o.g, c.g, k), (byte)Mathf.Lerp(o.b, c.b, k), 255);
                        }
                }
        }

        // ---------------------------------------------------------------------
        // Aldent's ships, his boats on the lake and his camps
        // ---------------------------------------------------------------------

        class Foe { public Transform t; public Folder f; public Vector3 scale; public float yaw, roll; }
        readonly List<Foe> foes = new List<Foe>();

        void BuildFoes()
        {
            foes.Clear();
            int story = StoryAt();
            if (world3D) { Foes3D(story); return; }
            var hull = RenderKit.Lit(null, new Color32(92, 52, 32, 255), 0.2f);
            var deck = RenderKit.Lit(null, new Color32(150, 104, 62, 255), 0.15f);
            var cloth = RenderKit.Lit(null, new Color32(248, 244, 232, 255), 0.1f);
            var red = RenderKit.Lit(null, new Color32(160, 24, 24, 255), 0.15f);
            var fleet = FleetAt[Mathf.Min(story, FleetAt.Length - 1)];
            bool pic = MarkMat("ship_aldent") != null;
            if (pic) for (int i = 0; i < fleet.Length; i++) PaintedShip(WorldAt(fleet[i].x, fleet[i].y), 1.35f - 0.12f * (i % 2));
            else for (int i = 0; i < fleet.Length; i++) AddFoe(BuildShip(hull, deck, cloth, red, 2), WorldAt(fleet[i].x, fleet[i].y) + Vector3.up * 0.015f, 1f, 205f + i * 13f, 1.6f);
            if (story < 10) return;
            // Chapter XI: his small boats on the lake, his camps all round it
            for (int i = 0; i < 5; i++)
            {
                float a = 0.35f + i * 1.25f;
                if (pic) { PaintedShip(WorldAt(LakeAt.x + Mathf.Cos(a) * LakeRX * 0.8f / Aspect, LakeAt.y + Mathf.Sin(a) * LakeRY * 0.86f), 0.7f); continue; }
                AddFoe(BuildShip(hull, deck, cloth, red, 1), WorldAt(LakeAt.x + Mathf.Cos(a) * LakeRX * 0.66f / Aspect, LakeAt.y + Mathf.Sin(a) * LakeRY * 0.7f) + Vector3.up * 0.02f, 0.55f, 150f + i * 22f, 2.4f);
            }
            var fire = RenderKit.Lit(null, new Color32(255, 176, 80, 255), 0.2f); RenderKit.Emit(fire, new Color(1f, 0.5f, 0.15f) * 1.8f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f, u = LakeAt.x + Mathf.Cos(a) * 0.118f / Aspect, v = LakeAt.y + Mathf.Sin(a) * 0.118f, f = Land(u, v);
                if (f < 0.01f || Height(u, v, f) > 0.4f) continue;   // not in the sea, not on the volcanoes
                var g = new GameObject("Camp").transform; g.SetParent(worldRoot, false);
                for (int k = 0; k < 3; k++)
                {
                    var tv = new List<Vector3>(); var tn = new List<Vector3>(); var tt = new List<int>(); const float w = 0.1f, l = 0.13f, h = 0.13f;
                    foreach (float s in new[] { -1f, 1f }) Face(tv, tn, tt, new Vector3(s * w, 0f, -l), new Vector3(0f, h, -l), new Vector3(0f, h, l), new Vector3(s * w, 0f, l));
                    foreach (float e in new[] { -l, l }) Face(tv, tn, tt, new Vector3(-w, 0f, e), new Vector3(0f, h, e), new Vector3(0f, h, e), new Vector3(w, 0f, e));
                    Merged("Tent", tv, tn, tt, k == 1 ? cloth : red, g);
                    g.GetChild(g.childCount - 1).localPosition = new Vector3((k - 1) * 0.25f, 0f, k == 1 ? 0.14f : 0f);
                }
                Piece("Fire", Meshes.Blob(0.035f, 8, 3), fire, g).transform.localPosition = new Vector3(0f, 0.01f, -0.1f);
                AddFoe(g, MapPoint(u, v), 1f, i * 37f, 0f);
            }
        }

        void PaintedShip(Vector3 at, float w)
        {
            var t = MarkCard("ship_aldent", worldRoot, at, w, 1f);
            AddFoe(t, t.localPosition, 1f, 0f, 1.4f);
        }

        void AddFoe(Transform t, Vector3 at, float scale, float yaw, float roll)
        {
            t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f); t.localScale = Vector3.one * scale;
            foes.Add(new Foe { t = t, f = Fold(t, 0.35f), scale = Vector3.one * scale, yaw = yaw, roll = roll });
        }

        /// <summary>From far off the ships and camps stand bigger, so they still read with the whole world in view.</summary>
        void SizeFoes()
        {
            float k = Mathf.Lerp(world3D ? 1.6f : 2.1f, 1f, Mathf.InverseLerp(0.25f, 0.95f, viewS));
            foreach (var f in foes) f.f.baseScale = f.scale * k;
            foreach (var l in landmarks) l.baseScale = Vector3.one * Mathf.Lerp(1.7f, 1f, Mathf.InverseLerp(0.25f, 0.95f, viewS));
        }

        void RockFoes(float time)
        {
            for (int i = 0; i < foes.Count; i++)
                if (foes[i].roll > 0f && foes[i].t != null) foes[i].t.localRotation = Quaternion.Euler(Mathf.Sin(time * 0.9f + i) * foes[i].roll * 0.6f, foes[i].yaw, Mathf.Sin(time * 1.3f + i * 2.1f) * foes[i].roll);
        }

        const float Rake = 0.5f;   // the masts lean back, so the white sails show from above

        /// <summary>A foreign sailing ship, about one world unit long, its bow toward +z.</summary>
        Transform BuildShip(Material hull, Material deck, Material cloth, Material red, int masts)
        {
            var t = new GameObject("AldentShip").transform; t.SetParent(worldRoot, false);
            // the hull in slices from stern to bow: how far along, half its width, the rail's height
            var cut = new[] { new Vector3(-0.5f, 0.1f, 0.26f), new Vector3(-0.28f, 0.15f, 0.2f), new Vector3(0f, 0.16f, 0.15f), new Vector3(0.28f, 0.12f, 0.17f), new Vector3(0.52f, 0.012f, 0.24f) };
            var hv = new List<Vector3>(); var hn = new List<Vector3>(); var ht = new List<int>(); var dv = new List<Vector3>(); var dn = new List<Vector3>(); var dt = new List<int>();
            for (int i = 0; i + 1 < cut.Length; i++)
            {
                var a = cut[i]; var b = cut[i + 1];
                foreach (float s in new[] { -1f, 1f })
                    Face(hv, hn, ht, new Vector3(s * a.y * 0.55f, 0f, a.x), new Vector3(s * a.y, a.z, a.x), new Vector3(s * b.y, b.z, b.x), new Vector3(s * b.y * 0.55f, 0f, b.x));
                Face(dv, dn, dt, new Vector3(-a.y, a.z - 0.03f, a.x), new Vector3(a.y, a.z - 0.03f, a.x), new Vector3(b.y, b.z - 0.03f, b.x), new Vector3(-b.y, b.z - 0.03f, b.x));
            }
            Face(hv, hn, ht, new Vector3(-0.055f, 0f, -0.5f), new Vector3(-0.1f, 0.26f, -0.5f), new Vector3(0.1f, 0.26f, -0.5f), new Vector3(0.055f, 0f, -0.5f));
            Merged("Hull", hv, hn, ht, hull, t); Merged("Deck", dv, dn, dt, deck, t);
            var sv = new List<Vector3>(); var sn = new List<Vector3>(); var st = new List<int>(); var fv = new List<Vector3>(); var fn = new List<Vector3>(); var ft = new List<int>();
            for (int m = 0; m < masts; m++)
            {
                float z = masts == 1 ? 0.04f : m == 0 ? -0.17f : 0.17f, h = m == 0 ? 0.74f : 0.64f;
                Piece("Mast", Meshes.Cylinder(0.014f, h, 6, 1f), hull, t).transform.localPosition = new Vector3(0f, 0.12f, z); t.GetChild(t.childCount - 1).localRotation = Quaternion.Euler(-Rake * Mathf.Rad2Deg, 0f, 0f);
                // a square sail, bellied forward
                float top = 0.12f + h - 0.07f, foot = 0.29f, w = 0.27f;
                for (int k = 0; k < 4; k++)
                {
                    float y0 = Mathf.Lerp(foot, top, k / 4f), y1 = Mathf.Lerp(foot, top, (k + 1) / 4f);
                    float z0 = z + 0.02f - (y0 - 0.12f) * Rake + Mathf.Sin(k / 4f * Mathf.PI) * 0.07f, z1 = z + 0.02f - (y1 - 0.12f) * Rake + Mathf.Sin((k + 1) / 4f * Mathf.PI) * 0.07f;
                    Face(sv, sn, st, new Vector3(-w, y0, z0), new Vector3(-w * 0.94f, y1, z1), new Vector3(w * 0.94f, y1, z1), new Vector3(w, y0, z0));
                }
                float fz = z - h * Rake;
                Face(fv, fn, ft, new Vector3(0f, 0.12f + h - 0.03f, fz), new Vector3(0f, 0.12f + h + 0.05f, fz), new Vector3(0.16f, 0.12f + h + 0.04f, fz), new Vector3(0.16f, 0.12f + h - 0.01f, fz));
            }
            Merged("Sails", sv, sn, st, cloth, t); Merged("Flags", fv, fn, ft, red, t);
            return t;
        }

        /// <summary>A flat four-sided face, seen from both sides.</summary>
        static void Face(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var nm = Vector3.Cross(b - a, d - a).normalized;
            for (int side = 0; side < 2; side++)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int i = 0; i < 4; i++) n.Add(side == 0 ? nm : -nm);
                if (side == 0) { t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); }
                else { t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
            }
        }

        /// <summary>For the checks: what is wrong with the trail (a ship on land, a road in the water); empty when all is well.</summary>
        public static string TrailFaults()
        {
            string s = "";
            for (int c = 0; c < FleetAt.Length; c++) foreach (var p in FleetAt[c]) if (Land(p.x, p.y) > -0.008f) s += "ship " + Roman[c] + " (" + p.x + ", " + p.y + ") ";
            for (int i = 0; i < Legs.Length; i++)
            {
                var lp = BuildLegPath(i);
                for (int k = 1; k < lp.uv.Count; k++) if (!lp.sea[k] && (k + 1 >= lp.sea.Count || !lp.sea[k + 1]) && !lp.sea[k - 1] && Land(lp.uv[k].x, lp.uv[k].y) < -0.004f) { s += "road " + Roman[i] + "-" + Roman[i + 1] + " (" + lp.uv[k].x.ToString("0.000") + ", " + lp.uv[k].y.ToString("0.000") + ") "; break; }
            }
            return s;
        }
    }
}
