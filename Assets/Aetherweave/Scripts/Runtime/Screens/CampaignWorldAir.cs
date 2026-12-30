using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The air over the 3D world (Kyle, 30 Dec): mist round the Olmec heads (always the same) with their jade eyes glowing through, clouds in
    /// Intipacha's gorges and round its peaks, fire and smoke in the burning village, the volcano's glow and smoke, sunbeams in the river forest,
    /// dust in the red desert, gold on the capital's temple, cloud shadows over all of it (those are in the ground's own shader). The mist opens
    /// round every mission's stone. All of it moves by the clock in the shaders; weaker phones get fewer sheets.
    /// Also what moves on the map itself: Aldent's ships and camps, and Tezca's footprints as far as his story has come.
    /// </summary>
    public partial class CampaignMapScreen
    {
        class Sheets { public List<Vector3> v = new List<Vector3>(); public List<Color32> c = new List<Color32>(); public List<Vector4> wind = new List<Vector4>(), kind = new List<Vector4>(); public List<int> t = new List<int>(); }
        class Sparks { public List<Vector3> v = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<Vector4> card = new List<Vector4>(), go = new List<Vector4>(), way = new List<Vector4>(); public List<int> t = new List<int>(); }

        static float Soft01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void BuildAir()
        {
            var mistShader = Resources.Load<Shader>("Shaders/WorldMist"); var sparkShader = Resources.Load<Shader>("Shaders/WorldSpark");
            if (mistShader != null && mistShader.isSupported && !Settings.BatterySaver)
            {
                if (worldHeights == null) worldHeights = HeightPicture();
                var s = new Sheets();
                // how many sheets each place gets: two thick ones on a weak phone, up to five fine ones on a strong one
                int n = quality >= 2 ? 5 : quality == 1 ? 3 : 2; float more = quality >= 2 ? 1f : quality == 1 ? 1.35f : 1.7f;
                // the Olmec ruins: the swamp lies at about 0.2, the heads reach 1.1
                var mist = new Color(0.735f, 0.775f, 0.745f);
                for (int i = 0; i < n; i++)
                {
                    float q = n == 1 ? 0f : i / (n - 1f), y = Mathf.Lerp(0.30f, quality == 0 ? 0.62f : 0.95f, q);
                    Sheet(s, new Rect(4.8f, -2.6f, 10.4f, 9.2f), y, (x, z) => Soft01((4.4f - new Vector2((x - 9.9f) / 1.12f, z - 2f).magnitude) / 2.4f) * Soft01((x - 6.4f) / 1.3f), mist * (0.93f + 0.08f * q), Mathf.Lerp(0.66f, 0.30f, q) * more,
                          new Vector4(0.10f + 0.10f * q, i % 2 == 0 ? 0.035f : -0.035f, 1f, 0.17f), new Vector4(0.26f, 0.62f, 0.14f, i * 9f));
                }
                // Intipacha: clouds low in the gorges, and a bank round the peaks
                var cloud = new Color(0.93f, 0.945f, 0.975f); int g = Mathf.Min(n, 4);
                for (int i = 0; i < g; i++)
                {
                    float q = i / (g - 1f);
                    Sheet(s, new Rect(9f, -17.4f, 10f, 11.6f), Mathf.Lerp(0.26f, 0.70f, q), (x, z) => Soft01((1f - new Vector2((x - 14.2f) / 4.6f, (z + 11.6f) / 5.4f).magnitude) / 0.25f) * (1f - 0.8f * Mathf.Exp(-((x - 13.1f) * (x - 13.1f) + (z + 10.7f) * (z + 10.7f)) / 2f)), cloud, Mathf.Lerp(0.70f, 0.46f, q) * Mathf.Min(more, 1.35f),
                          new Vector4(0.13f + 0.09f * q, 0.05f, 1f, 0.17f), new Vector4(0.24f, 0.60f, 0.12f, i * 7f));
                }
                int w = quality == 0 ? 1 : quality == 1 ? 2 : 3;
                for (int i = 0; i < w; i++)
                    Sheet(s, new Rect(6.4f, -19f, 7.6f, 12.4f), w == 1 ? 2f : 1.75f + 0.3f * i, (x, z) => Mathf.Max(Soft01((2.9f - new Vector2((x - 10.4f) / 1.3f, (z + 9.8f) / 1.3f).magnitude) / 2f), Soft01((2.6f - new Vector2((x - 10.2f) / 1.2f, (z + 15.6f) / 1.2f).magnitude) / 2f)), Color.white, w == 1 ? 0.75f : 0.55f,
                          new Vector4(0.17f + 0.03f * i, 0.03f, 1f, 0.13f), new Vector4(0.40f, 0.70f, 0.3f, 20f + i * 5f));
                // the red desert: long streaks of dust
                for (int i = 0; i < w; i++)
                    Sheet(s, new Rect(-10f, -3.6f, 17.6f, 9f), 0.40f + 0.22f * i, (x, z) => Soft01((7f - new Vector2((x + 1.2f) / 1.15f, (z - 0.9f) / 0.62f).magnitude) / 2.4f), new Color(0.98f, 0.84f, 0.68f), w == 1 ? 0.6f : 0.5f - 0.08f * i,
                          new Vector4(0.62f + 0.2f * i, 0.02f, 0.42f, 0.16f), new Vector4(0.44f, 0.76f, 0.2f, i * 6f));
                var m = new Mesh { name = "Mist" };
                m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(s.v); m.SetColors(s.c); m.SetUVs(0, s.wind); m.SetUVs(1, s.kind); m.SetTriangles(s.t, 0); m.RecalculateBounds();
                worldMade.Add(m);
                var mat = Tell(new Material(mistShader)); mat.SetTexture("_Land", worldHeights); mat.renderQueue = 3010;
                Plain(m, mat);
            }
            if (sparkShader == null || !sparkShader.isSupported) return;
            var k = new Sparks(); var rng = new System.Random(5); System.Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);
            // the heads' eyes
            foreach (var e in Eyes) { Glow(k, e, 0.16f, new Color(0.10f, 0.75f, 0.58f, 0f), 1.3f, 0f); Glow(k, e, 0.05f, new Color(0.35f, 0.95f, 0.8f, 0f), 1.3f, 0f); }
            // the burning village: two fires, their embers and black smoke
            var fires = new[] { new Vector3(-2.96f, 0.42f, 11f), new Vector3(-2.32f, 0.42f, 10.48f) };
            for (int i = 0; i < 2; i++)
            {
                Glow(k, fires[i], 0.85f, new Color(0.55f, 0.20f, 0.03f, 0f), 9.1f, i * 2f); Glow(k, fires[i], 0.32f, new Color(0.75f, 0.32f, 0.05f, 0f), 14.7f, i);
                for (int j = 0; j < 9; j++) Rising(k, fires[i] + new Vector3(R(-0.16f, 0.16f), -0.05f, R(-0.12f, 0.12f)), R(0.12f, 0.17f), new Color(1f, 0.46f, 0.08f, 0.3f), R(1.2f, 2.2f), R(0f, 1f), 0.36f, new Vector4(0.02f, 0f, 0.02f, -0.6f));
                for (int j = 0; j < 16; j++) Rising(k, fires[i] + new Vector3(R(-0.2f, 0.2f), 0f, R(-0.2f, 0.2f)), R(0.03f, 0.045f), new Color(1f, 0.55f, 0.15f, 0f), R(0.18f, 0.38f), R(0f, 1f), R(1.2f, 2f), new Vector4(0.35f, 0.05f, 0.12f, 0f));
                for (int j = 0; j < 12; j++) Rising(k, fires[i] + new Vector3(0f, 0.1f, 0f), 0.24f, new Color(0.13f, 0.12f, 0.125f, 0.85f), 0.13f, j / 12f, 2.4f, new Vector4(0.9f, 0.3f, 0.05f, 2.0f));
            }
            // the volcano
            var top = VolcanoTop;
            Glow(k, top, 1.15f, new Color(0.62f, 0.17f, 0.03f, 0f), 2.1f, 0f); Glow(k, top, 0.45f, new Color(0.8f, 0.34f, 0.07f, 0f), 5.3f, 1f);
            Glow(k, new Vector3(top.x - 0.25f, top.y * 0.62f, top.z - 0.75f), 0.55f, new Color(0.42f, 0.11f, 0.02f, 0f), 1.7f, 2f);
            for (int j = 0; j < 14; j++) Rising(k, top + new Vector3(0f, 0.05f, 0f), 0.34f, new Color(0.40f, 0.365f, 0.36f, 0.72f), 0.075f, j / 14f, 3.0f, new Vector4(2.1f, 0.5f, 0.08f, 2.1f));
            // the river forest: sunbeams through the trees
            foreach (var b in new[] { new Vector3(22f, -12.9f, 0.20f), new Vector3(24.2f, -14.9f, 0.24f), new Vector3(25.4f, -12.7f, 0.24f), new Vector3(23.4f, -16.4f, 0.22f), new Vector3(21.4f, -15.2f, 0.20f), new Vector3(26.9f, -15.2f, 0.24f), new Vector3(24f, -13.5f, 0.28f), new Vector3(22.5f, -10.6f, 0.2f), new Vector3(20.3f, -13.3f, 0.19f) })
                Beam(k, new Vector3(b.x, Raw3D(b.x / 64f + 0.5f, b.y / 40f + 0.5f), b.y), b.z, 2.1f, new Color(0.40f, 0.32f, 0.11f, 0f), R(0.35f, 0.7f), R(0f, 6f));
            for (int j = 0; j < 26; j++) { float x = 24f + R(-3.2f, 3.2f), z = -13.4f + R(-2.8f, 2.4f); Glow(k, new Vector3(x, Raw3D(x / 64f + 0.5f, z / 40f + 0.5f) + R(0.35f, 1.1f), z), 0.035f, new Color(0.75f, 0.62f, 0.25f, 0f), R(0.8f, 1.8f), R(0f, 6f)); }
            // the capital's temple in the sun
            Glow(k, new Vector3(-12.2f, 0.75f, 5.35f), 0.95f, new Color(0.24f, 0.17f, 0.05f, 0f), 0.6f, 0f);
            var sm = new Mesh { name = "Sparks" };
            sm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            sm.SetVertices(k.v); sm.SetColors(k.c); sm.SetUVs(0, k.card); sm.SetUVs(1, k.go); sm.SetUVs(2, k.way); sm.SetTriangles(k.t, 0);
            sm.bounds = new Bounds(Vector3.zero, new Vector3(70f, 12f, 46f));
            worldMade.Add(sm);
            var spark = Tell(new Material(sparkShader)); spark.renderQueue = 3020;
            Plain(sm, spark);
        }

        /// <summary>One flat sheet of mist: how thick it lies where (mask), its colour and thickness, its wind (x, z, how long the wisps, how fine) and which of the noise shows.</summary>
        static void Sheet(Sheets s, Rect r, float y, System.Func<float, float, float> mask, Color col, float thick, Vector4 wind, Vector4 kind)
        {
            const float step = 0.4f; int nx = Mathf.CeilToInt(r.width / step), nz = Mathf.CeilToInt(r.height / step), b = s.v.Count; var a = new float[(nx + 1) * (nz + 1)];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = r.x + i * step, z = r.y + j * step, m = mask(x, z);
                    foreach (var q in landData.stone.Values)   // open round every stone, as seen from the camera
                    {
                        float dx = (x - q.x) / 0.62f, dz = (z - (q.y - y * 0.84f)) / 0.52f, d = dx * dx + dz * dz;
                        if (d < 9f) m *= 1f - 0.95f * Mathf.Exp(-Mathf.Pow(d, 1.4f));
                    }
                    a[j * (nx + 1) + i] = m;
                    var c = col; c.a = Mathf.Clamp01(m * thick);
                    s.v.Add(new Vector3(x, y, z)); s.c.Add(c); s.wind.Add(wind); s.kind.Add(kind);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = j * (nx + 1) + i;
                    if (a[k] + a[k + 1] + a[k + nx + 1] + a[k + nx + 2] < 0.01f) continue;   // nothing drawn where there is no mist
                    k += b; s.t.Add(k); s.t.Add(k + nx + 1); s.t.Add(k + nx + 2); s.t.Add(k); s.t.Add(k + nx + 2); s.t.Add(k + 1);
                }
        }

        static void Card(Sparks k, Vector3 at, float size, float tall, Color c, Vector4 go, Vector4 way)
        {
            int b = k.v.Count;
            for (int i = 0; i < 4; i++) { k.v.Add(at); k.c.Add(c); k.card.Add(new Vector4(i % 2 * 2 - 1, i / 2 * 2 - 1, size, tall)); k.go.Add(go); k.way.Add(way); }
            k.t.Add(b); k.t.Add(b + 2); k.t.Add(b + 3); k.t.Add(b); k.t.Add(b + 3); k.t.Add(b + 1);
        }
        static void Glow(Sparks k, Vector3 at, float size, Color c, float speed, float phase) { Card(k, at, size, 1f, c, new Vector4(0f, speed, phase, 0f), Vector4.zero); }
        static void Rising(Sparks k, Vector3 at, float size, Color c, float speed, float phase, float high, Vector4 way) { Card(k, at, size, 1f, c, new Vector4(1f, speed, phase, high), way); }
        static void Beam(Sparks k, Vector3 foot, float wide, float tall, Color c, float speed, float phase) { Card(k, foot, wide, tall, c, new Vector4(2f, speed, phase, 0f), new Vector4(-0.42f, 0.30f, 0f, 0f)); }

        static readonly Vector3 VolcanoTop = new Vector3(-19.4f, 3.1f, 7.6f);
        static readonly Vector3[] Eyes = { new Vector3(8.57f, 0.58f, 1.69f), new Vector3(8.87f, 0.58f, 1.74f), new Vector3(9.42f, 0.67f, 2.12f), new Vector3(9.78f, 0.67f, 2.12f), new Vector3(10.33f, 0.58f, 1.74f), new Vector3(10.63f, 0.58f, 1.69f) };

        static Texture2D HeightPicture()
        {
            var L = landData; var px = new Color32[L.w * L.h];
            for (int i = 0; i < px.Length; i++) { byte h = (byte)Mathf.Clamp(L.height[i] * 0.1f, 0f, 255f); px[i] = new Color32(h, h, h, 255); }
            var t = new Texture2D(L.w, L.h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        /// <summary>Two cloudy noises (red, green) that repeat without a seam.</summary>
        static Texture2D NoisePicture()
        {
            const int N = 256; var a = new float[2][];
            for (int c = 0; c < 2; c++)
            {
                a[c] = new float[N * N]; var rng = new System.Random(11 + c * 7); float amp = 1f;
                for (int cells = 4; cells <= 64; cells *= 2, amp *= 0.5f)
                {
                    var g = new float[cells * cells]; for (int i = 0; i < g.Length; i++) g[i] = (float)rng.NextDouble() - 0.5f;
                    for (int y = 0; y < N; y++)
                        for (int x = 0; x < N; x++)
                        {
                            float fx = x * cells / (float)N, fy = y * cells / (float)N; int i = (int)fx, j = (int)fy; float u = Soft01(fx - i), v = Soft01(fy - j); int i1 = (i + 1) % cells, j1 = (j + 1) % cells;
                            a[c][y * N + x] += amp * Mathf.Lerp(Mathf.Lerp(g[j * cells + i], g[j * cells + i1], u), Mathf.Lerp(g[j1 * cells + i], g[j1 * cells + i1], u), v);
                        }
                }
                float sum = 0f; foreach (var q in a[c]) sum += q * q; float k = 0.21f / Mathf.Sqrt(sum / (N * N));
                for (int i = 0; i < a[c].Length; i++) a[c][i] = Mathf.Clamp01(0.5f + a[c][i] * k);
            }
            var px = new Color32[N * N]; for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)(a[0][i] * 255f), (byte)(a[1][i] * 255f), 128, 255);
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        // =====================================================================
        // Aldent's ships and camps
        // =====================================================================

        Material propMat;
        Transform Prop(int which, string name)
        {
            if (propMat == null) { propMat = Tell(new Material(Resources.Load<Shader>("Shaders/WorldModel"))); propMat.SetTexture("_Stuff", worldStuff); propMat.SetFloat("_Loose", 1f); }
            var t = Piece(name, propMeshes[which], propMat, worldRoot).transform;
            t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        void Foes3D(int story)
        {
            propMat = null;
            var fleet = FleetAt[Mathf.Min(story, FleetAt.Length - 1)];
            for (int i = 0; i < fleet.Length; i++) AddFoe(Prop(0, "AldentShip"), WorldAt(fleet[i].x, fleet[i].y), 1f, 155f + i * 23f, 1.6f);
            if (story < 10) return;
            // Chapter XI: his boats on the lake, his camps all round it
            for (int i = 0; i < 5; i++) { float a = 0.5f + i * 1.25f; AddFoe(Prop(0, "AldentShip"), WorldAt(LakeAt.x, LakeAt.y) + new Vector3(Mathf.Cos(a) * 2.35f, 0f, Mathf.Sin(a) * 2.35f), 0.5f, 150f + i * 72f, 2.4f); }
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f + 0.2f, u = LakeAt.x + Mathf.Cos(a) * 4.6f / 64f, v = LakeAt.y + Mathf.Sin(a) * 4.6f / 40f, h = Raw3D(u, v);
                if (h < 0.03f || h > 0.6f) continue;
                bool near = false; foreach (var q in landData.stone.Values) near |= (new Vector2(q.x, q.y) - new Vector2((u - 0.5f) * 64f, (v - 0.5f) * 40f)).magnitude < 1.1f;
                if (!near) AddFoe(Prop(1, "Camp"), MapPoint(u, v), 0.75f, 0f, 0f);
            }
        }

        // =====================================================================
        // the story's trail: Tezca's footprints on the roads, a teal line at sea, and Aldent's red way in
        // =====================================================================

        GameObject trailNear3, trailFar3;

        void Trail3D()
        {
            if (actShown != 0) return;
            var sh = Resources.Load<Shader>("Shaders/WorldTrail");
            if (sh == null || !sh.isSupported) return;
            var mat = Tell(new Material(sh)); mat.mainTexture = TrailPicture(); mat.renderQueue = 2990; worldMade.Add(mat.mainTexture);
            trailNear3 = Piece("Trail", TrailMesh(0.44f), mat, worldRoot); trailFar3 = Piece("Trail far", TrailMesh(1.1f), mat, worldRoot);
            foreach (var g in new[] { trailNear3, trailFar3 }) g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void ShowTrail3D(bool ready)
        {
            if (trailNear3 == null) return;
            bool near = viewS >= 0.45f;
            if (trailNear3.activeSelf != (ready && near)) trailNear3.SetActive(ready && near);
            if (trailFar3.activeSelf != (ready && !near)) trailFar3.SetActive(ready && !near);
        }

        Mesh TrailMesh(float size)
        {
            var v = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector2>(); var t = new List<int>();
            // Aldent first: his ships' way in, and from Chapter X his army's march
            int story = StoryAt(); var way = new List<Vector2>();
            for (int i = 0; i < FleetWay.Length && i <= Mathf.Min(story, 9) + 1; i++) way.Add(Flat(FleetWay[i]));
            Dashes(v, c, uv, t, Smooth(way), 0.56f * size, 0.30f * size, 0.10f * size, AldentCol);
            if (story >= 9)
            {
                way.Clear(); for (int i = 0; i < (story >= 10 ? MarchWay.Length : 3); i++) way.Add(Flat(MarchWay[i]));
                Dashes(v, c, uv, t, Smooth(way), 0.6f * size, 0.34f * size, 0.13f * size, AldentCol);
            }
            // Tezca: every stretch of road his story has taken, once
            var walked = new HashSet<long>(); Vector3 last; var st = MapStages;
            if (!landData.stone.TryGetValue("gate", out last)) last = Vector3.zero;
            for (int i = 0; i < st.Count; i++)
            {
                Vector3 at; Place p;
                if (st[i] == null || st[i].chapter < 0 || st[i].chapter >= 11 || !chapterOpen[st[i].chapter] || !StoneOpen(i) || !places.TryGetValue(i, out p)) continue;
                var f = Flat(p.uv); at = new Vector3(f.x, f.y, 0f);
                if ((at - new Vector3(last.x, last.y, 0f)).sqrMagnitude < 0.01f) continue;
                var w = Way3D(new Vector2(last.x, last.y), f); last = at;
                if (w == null) continue;
                var run = new List<Vector2>(); bool sea = false;
                for (int k = 1; k <= w.Count; k++)
                {
                    bool more = k < w.Count, s = more && w[k].z > 0.5f, fresh = false;
                    if (more) { long a = Mathf.RoundToInt((w[k - 1].x + w[k].x) * 400f), b = Mathf.RoundToInt((w[k - 1].y + w[k].y) * 400f); fresh = walked.Add(a * 1000003L + b); }
                    if (run.Count > 1 && (!more || !fresh || s != sea))
                    {
                        if (sea) Dashes(v, c, uv, t, run, 0.42f * size, 0.27f * size, 0.10f * size, SeaCol); else Feet(v, c, uv, t, run, size);
                        run.Clear();
                    }
                    if (!fresh) { run.Clear(); continue; }
                    if (run.Count == 0) run.Add(new Vector2(w[k - 1].x, w[k - 1].y));
                    run.Add(new Vector2(w[k].x, w[k].y)); sea = s;
                }
            }
            var m = new Mesh { name = "Trail" };
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            worldMade.Add(m);
            return m;
        }

        static Vector2 Flat(Vector2 uv) { return new Vector2((uv.x - 0.5f) * 64f, (uv.y - 0.5f) * 40f); }

        static void Lay(List<Vector3> v, List<Color32> c, List<Vector2> uv, List<int> t, Vector2 mid, Vector2 ahead, float half, float wide, Color32 col, float u0)
        {
            int b = v.Count; var side = new Vector2(-ahead.y, ahead.x);
            for (int i = 0; i < 4; i++)
            {
                var p = mid + ahead * (i / 2 == 0 ? -half : half) + side * (i % 2 == 0 ? -wide : wide);
                v.Add(new Vector3(p.x, Raw3D(p.x / 64f + 0.5f, p.y / 40f + 0.5f), p.y)); c.Add(col); uv.Add(new Vector2(u0 + i / 2 * 0.5f, i % 2));
            }
            t.Add(b); t.Add(b + 2); t.Add(b + 3); t.Add(b); t.Add(b + 3); t.Add(b + 1);
        }

        static void Dashes(List<Vector3> v, List<Color32> c, List<Vector2> uv, List<int> t, List<Vector2> line, float step, float len, float wide, Color32 col)
        {
            if (line.Count < 2) return;
            foreach (var s in Steps(line, step)) Lay(v, c, uv, t, s.Key, s.Value, len * 0.5f, wide * 0.5f, col, 0.5f);
        }

        static void Feet(List<Vector3> v, List<Color32> c, List<Vector2> uv, List<int> t, List<Vector2> line, float size)
        {
            int n = 0;
            foreach (var s in Steps(line, 0.42f * size)) { Lay(v, c, uv, t, s.Key + new Vector2(-s.Value.y, s.Value.x) * (n++ % 2 == 0 ? -0.12f : 0.12f) * size, s.Value, 0.2f * size, 0.2f * size, new Color32(255, 255, 255, 235), 0f); }
        }

        /// <summary>Two marks side by side: a footprint with its pale rim, and a brushed dash.</summary>
        static Texture2D TrailPicture()
        {
            const int N = 64; var px = new Color32[N * 2 * N]; var foot = new Stamp { foot = true, a = new Vector2(0.5f, 0.5f), b = new Vector2(1f, 0f), r = 0.95f };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = StampDist(ref foot, new Vector2((x + 0.5f) / N, (y + 0.5f) / N)), rim = Mathf.Clamp01(0.5f - (d - 0.055f) / 0.04f), inside = Mathf.Clamp01(0.5f - d / 0.04f);
                    var q = Color32.Lerp(Cream, FootCol, inside); q.a = (byte)(255f * Mathf.Max(rim * 0.85f, inside)); px[y * N * 2 + x] = q;
                    float ex = Mathf.Abs((x + 0.5f) / N * 2f - 1f), ey = Mathf.Abs((y + 0.5f) / N * 2f - 1f), e = Mathf.Max(Mathf.Pow(Mathf.Pow(ex, 5f) + Mathf.Pow(ey, 3f), 0.3f), 0f);
                    px[y * N * 2 + N + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01((0.94f - e) / 0.12f)));
                }
            var t = new Texture2D(N * 2, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }
    }
}
