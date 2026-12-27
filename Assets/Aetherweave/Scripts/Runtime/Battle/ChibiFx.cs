using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>One flat effect piece: where (in hero heights, x right, y up from his feet, z &gt; 0 behind him), size,
    /// turn in its own plane, colour, and which picture (soft glow or playing card).</summary>
    public struct ChibiFxQuad
    {
        public Vector3 p;
        public float w, h, rot;
        public Color col;
        public bool card;
    }

    /// <summary>
    /// A chibi's Skill and Ultimate effects, without any drawing (owner, 22 Dec 2026: the chibis replace the cards, and
    /// effects are drawn live, never painted into the poses). Play("skill") or Play("ultimate") when the action starts,
    /// Step(dt) each frame, then draw Back (behind him) and Front (in front). The Ultimate effect is the set's
    /// <c>ultfx</c>: cardring (orbiting cards), sunburst (sun disc and rays), clover (a turning four-leaf clover of
    /// light), jadeflower (Pip, 26 Dec: a turning four-petal jade flower, pointed petals, gold centre), splash (a fountain of water); every set also gets a glow in its <c>fx</c> colour. Timings follow
    /// ChibiActor's skill (1.6 s) and ultimate (2.0 s). The 3D battle draws them with ChibiFxMesh, the 2D battle with
    /// ChibiFxGraphic.
    /// </summary>
    public class ChibiUltFx
    {
        readonly ChibiSet set;
        string playing = ""; float t;
        readonly List<P> parts = new List<P>();
        readonly System.Random rng = new System.Random();
        public readonly List<ChibiFxQuad> Back = new List<ChibiFxQuad>(), Front = new List<ChibiFxQuad>();

        class P { public Vector3 pos, vel; public float life, age, size, grav; public Color col; public bool front; }

        public ChibiUltFx(ChibiSet s) { set = s; }

        public void Play(string action) { if (action == "skill" || action == "ultimate") { playing = action; t = 0f; } }
        public bool Active { get { return playing != "" || parts.Count > 0; } }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        static float SS(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static float EOut(float u) { u = Mathf.Clamp01(u); return 1 - (1 - u) * (1 - u) * (1 - u); }

        void Quad(bool front, Vector3 p, float size, Color c) { (front ? Front : Back).Add(new ChibiFxQuad { p = p, w = size, h = size, col = c }); }

        public void Step(float dt)
        {
            Back.Clear(); Front.Clear();
            if (playing != "")
            {
                t += dt;
                bool ult = playing == "ultimate";
                float len = ult ? 2.0f : 1.6f, wind = ult ? 0.45f : 0.35f;
                if (t > len + 0.4f) playing = "";
                else
                {
                    var c = set.FxColor;
                    float k = SS(t / wind) * (1 - SS((t - (len - 0.4f)) / 0.4f)) * (ult ? 1.35f : 1f);
                    Quad(false, new Vector3(0, 0.5f, 0.05f), ult ? 2.1f : 1.55f, new Color(c.r, c.g * 0.9f, c.b * 0.6f, 0.5f * k));
                    if (ult)
                        switch (set.data.ultfx)
                        {
                            case "cardring": CardRing(t, len); break;
                            case "sunburst": Sunburst(t, len); break;
                            case "clover": Clover(t, len); break;
                            case "jadeflower": JadeFlower(t, len); break;
                            case "splash": Splash(t, len, dt); break;
                        }
                }
            }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.age += dt;
                if (p.age >= p.life) { parts.RemoveAt(i); continue; }
                p.vel.y += p.grav * dt; p.pos += p.vel * dt;
                var col = p.col; col.a *= 1 - p.age / p.life;
                Quad(p.front, p.pos, p.size, col);
            }
        }

        /// <summary>Twelve cards gather round him in the wind-up, spin wide at the peak and scatter as it ends.</summary>
        void CardRing(float u, float len)
        {
            const int n = 12;
            float grow = EOut((u - 0.2f) / 0.4f), fade = 1 - SS((u - (len - 0.35f)) / 0.35f);
            if (grow <= 0 || fade <= 0) return;
            float r = Mathf.Lerp(0.18f, 0.72f, grow) + 0.18f * SS((u - (len - 0.4f)) / 0.4f);
            var centre = new Vector3(0, 0.52f, 0);
            for (int i = 0; i < n; i++)
            {
                float a = u * 2.6f + i * Mathf.PI * 2 / n;
                var off = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * 0.18f * r + 0.035f * Mathf.Sin(u * 3 + i), Mathf.Sin(a) * r * 0.55f);
                float flip = Mathf.Abs(Mathf.Cos(a * 1.5f + u * 4));   // each card turns as it orbits
                (off.z > 0 ? Back : Front).Add(new ChibiFxQuad { p = centre + off, w = 0.115f * Mathf.Max(0.25f, flip), h = 0.17f, rot = a * Mathf.Rad2Deg * 0.4f + 15f * Mathf.Sin(u * 5 + i), col = new Color(1, 1, 1, fade * Mathf.Clamp01(grow * 1.5f)), card = true });
                if (rng.NextDouble() < 0.2) parts.Add(new P { pos = centre + off, life = 0.35f, size = R(0.015f, 0.025f), col = UI.GoldBright, front = off.z <= 0 });
            }
        }

        /// <summary>A sun disc rising behind him with slowly turning ember rays.</summary>
        void Sunburst(float u, float len)
        {
            float k = SS((u - 0.25f) / 0.35f) * (1 - SS((u - (len - 0.35f)) / 0.35f));
            if (k <= 0) return;
            var c = new Vector3(0, 0.68f, 0.08f);
            float s = Mathf.Lerp(0.6f, 1f, k);
            Quad(false, c, 1.2f * s, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b * 0.7f, 0.7f * k));
            Quad(false, c, 0.64f * s, new Color(UI.Parchment.r, UI.Parchment.g, UI.Parchment.b, 0.6f * k));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12 + u * 0.5f;
                for (int j = 1; j <= 3; j++)
                    Quad(false, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (0.25f + 0.2f * j) * k, 0.19f - 0.035f * j, new Color(UI.Ember.r, UI.Ember.g, UI.Ember.b, 0.45f * k / j));
            }
        }

        /// <summary>A four-leaf clover of light opening behind him, turning slowly, shedding green motes.</summary>
        void Clover(float u, float len)
        {
            float k = SS((u - 0.3f) / 0.3f) * (1 - SS((u - (len - 0.35f)) / 0.35f));
            if (k <= 0) return;
            var c = new Vector3(0, 0.6f, 0.08f);
            float spin = u * 0.7f, size = Mathf.Lerp(0.4f, 1f, EOut((u - 0.3f) / 0.4f));
            Quad(false, c, 1.43f * size, new Color(UI.Jade.r, UI.Jade.g, UI.Jade.b, 0.35f * k));
            for (int i = 0; i < 4; i++)
            {
                // each leaf is a heart: two lobes side by side along the leaf's direction
                float a = spin + i * Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var side = new Vector3(-dir.y, dir.x, 0);
                for (int j = -1; j <= 1; j += 2)
                    Quad(false, c + (dir * 0.3f + side * 0.093f * j) * size, 0.36f * size, new Color(UI.JadeBright.r, UI.JadeBright.g, UI.JadeBright.b, 0.75f * k));
            }
            Quad(false, c, 0.32f * size, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.8f * k));
            if (rng.NextDouble() < 0.5) parts.Add(new P { pos = c + new Vector3(R(-0.43f, 0.43f), R(-0.43f, 0.43f), 0) * size, vel = new Vector3(R(-0.07f, 0.07f), R(0.07f, 0.2f), 0), life = R(0.5f, 0.9f), size = R(0.018f, 0.036f), col = UI.JadeBright, front = rng.NextDouble() < 0.4 });
        }

        /// <summary>Pip's Ultimate (owner, 26 Dec: his emblem is a four-petal jade flower, not a clover): a jade flower of
        /// light opening behind him, four pointed petals turning slowly round a gold centre, shedding green and gold motes.</summary>
        void JadeFlower(float u, float len)
        {
            float k = SS((u - 0.3f) / 0.3f) * (1 - SS((u - (len - 0.35f)) / 0.35f));
            if (k <= 0) return;
            var c = new Vector3(0, 0.6f, 0.08f);
            float spin = u * 0.6f, size = Mathf.Lerp(0.4f, 1f, EOut((u - 0.3f) / 0.4f));
            Quad(false, c, 1.43f * size, new Color(UI.Jade.r, UI.Jade.g, UI.Jade.b, 0.35f * k));
            for (int i = 0; i < 4; i++)
            {
                // each petal is pointed: blobs shrinking from the centre out to a tip
                float a = spin + i * Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int j = 0; j < 4; j++)
                    Quad(false, c + dir * (0.13f + 0.12f * j) * size, (0.34f - 0.075f * j) * size, new Color(UI.JadeBright.r, UI.JadeBright.g, UI.JadeBright.b, 0.75f * k));
                // a thin gold vein down the middle of each petal
                Quad(false, c + dir * 0.24f * size, 0.08f * size, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.5f * k));
            }
            Quad(false, c, 0.3f * size, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0.85f * k));
            if (rng.NextDouble() < 0.5) parts.Add(new P { pos = c + new Vector3(R(-0.43f, 0.43f), R(-0.43f, 0.43f), 0) * size, vel = new Vector3(R(-0.07f, 0.07f), R(0.07f, 0.2f), 0), life = R(0.5f, 0.9f), size = R(0.018f, 0.036f), col = rng.NextDouble() < 0.3 ? UI.GoldBright : UI.JadeBright, front = rng.NextDouble() < 0.4 });
        }

        /// <summary>A fountain of water arcing up round him and raining back down.</summary>
        void Splash(float u, float len, float dt)
        {
            if (u < 0.4f || u > len - 0.1f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(240f * dt));
            for (int i = 0; i < n; i++)
            {
                float a = R(0, Mathf.PI * 2), s = R(0.45f, 0.85f);
                parts.Add(new P { pos = new Vector3(Mathf.Cos(a) * 0.25f, 0.05f, Mathf.Sin(a) * 0.14f), vel = new Vector3(Mathf.Cos(a) * s * 0.45f, R(1.7f, 2.4f), Mathf.Sin(a) * s * 0.2f), life = R(0.8f, 1.2f), size = R(0.03f, 0.06f), col = Color.Lerp(UI.Aether, UI.StarBlue, R(0, 0.6f)), front = Mathf.Sin(a) < 0, grav = -3.2f });
            }
        }

        static Texture2D cardTex;
        /// <summary>A playing card for the card ring: dark back, gold border, a red diamond (UIKit colours).</summary>
        public static Texture2D CardTexture()
        {
            if (cardTex != null) return cardTex;
            const int w = 64, h = 96;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color32[w * h];
            Color back = Color.Lerp(UI.Obsidian, UI.Amethyst, 0.25f), gold = UI.GoldBright, red = UI.Red;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Abs(x + 0.5f - w / 2f) - (w / 2f - 8f), cy = Mathf.Abs(y + 0.5f - h / 2f) - (h / 2f - 8f);
                    float d = Mathf.Sqrt(Mathf.Max(cx, 0) * Mathf.Max(cx, 0) + Mathf.Max(cy, 0) * Mathf.Max(cy, 0)) + Mathf.Min(Mathf.Max(cx, cy), 0) - 7f;
                    float a = Mathf.Clamp01(0.5f - d);
                    Color c = d > -5f ? gold : back;
                    if (d < -9f && d > -11f) c = Color.Lerp(back, gold, 0.6f);
                    float dm = Mathf.Abs(x + 0.5f - w / 2f) / 14f + Mathf.Abs(y + 0.5f - h / 2f) / 20f;
                    if (dm < 1f) c = dm > 0.75f ? gold : red;
                    px[y * w + x] = new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels32(px); t.Apply(); t.wrapMode = TextureWrapMode.Clamp;
            cardTex = t; return t;
        }

        static Texture2D softTex;
        /// <summary>The soft round glow used for every non-card piece.</summary>
        public static Texture SoftTexture()
        {
            if (UI.Soft != null) return UI.Soft.texture;
            if (softTex != null) return softTex;
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f); a = a * a * (3 - 2 * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(); softTex = t; return t;
        }
    }

    /// <summary>Draws a list of ChibiFxQuads as one world-space mesh facing the camera (the 3D battle).</summary>
    public class ChibiFxMesh
    {
        readonly Mesh mesh; public readonly MeshRenderer renderer; readonly bool cards;
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>();

        public ChibiFxMesh(Transform parent, bool cards, int queue)
        {
            this.cards = cards;
            mesh = new Mesh(); mesh.MarkDynamic();
            var go = new GameObject(cards ? "ChibiFxCards" : "ChibiFx"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = RenderKit.Unlit(cards ? (Texture)ChibiUltFx.CardTexture() : ChibiUltFx.SoftTexture(), Color.white, queue);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Removes the mesh and its object (an enemy chibi leaving the field).</summary>
        public void Destroy()
        {
            if (renderer != null) { if (renderer.sharedMaterial != null) Object.Destroy(renderer.sharedMaterial); Object.Destroy(renderer.gameObject); }
            if (mesh != null) Object.Destroy(mesh);
        }

        /// <summary>feet: the hero's feet in world space; heightM: his idle height in world units.</summary>
        public void Draw(List<ChibiFxQuad> quads, Vector3 feet, float heightM, Camera cam)
        {
            v.Clear(); c.Clear(); uv.Clear(); tri.Clear();
            var right = cam.transform.right; var up = cam.transform.up; var fwd = cam.transform.forward;
            foreach (var q in quads)
            {
                if (q.card != cards) continue;
                var at = feet + (right * q.p.x + up * q.p.y + fwd * q.p.z) * heightM;
                var rot = Quaternion.AngleAxis(q.rot, fwd);
                var r = rot * right * (q.w * 0.5f * heightM); var u = rot * up * (q.h * 0.5f * heightM);
                int i = v.Count;
                v.Add(at - r - u); v.Add(at - r + u); v.Add(at + r + u); v.Add(at + r - u);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                c.Add(q.col); c.Add(q.col); c.Add(q.col); c.Add(q.col);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.bounds = new Bounds(feet, Vector3.one * 100f);
        }
    }

    /// <summary>Draws a list of ChibiFxQuads in the UI (the 2D battle): positions in hero heights from the rect's pivot.</summary>
    [RequireComponent(typeof(CanvasRenderer))]   // without it Unity draws nothing (27 Dec: the 2D battle's figures were invisible)
    public class ChibiFxGraphic : MaskableGraphic
    {
        public List<ChibiFxQuad> quads;
        public bool cards;
        /// <summary>The hero's idle height in UI px.</summary>
        public float heightPx = 300f;

        public static ChibiFxGraphic Make(RectTransform parent, bool cards, float heightPx)
        {
            var go = new GameObject(cards ? "ChibiFxCards" : "ChibiFx", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<ChibiFxGraphic>();
            g.cards = cards; g.heightPx = heightPx; g.raycastTarget = false;
            var rt = g.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f); rt.sizeDelta = new Vector2(10, 10);
            return g;
        }

        public override Texture mainTexture { get { return cards ? (Texture)ChibiUltFx.CardTexture() : ChibiUltFx.SoftTexture(); } }

        public void Refresh() { SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (quads == null) return;
            foreach (var q in quads)
            {
                if (q.card != cards) continue;
                var at = new Vector2(q.p.x, q.p.y) * heightPx;
                var rot = Quaternion.Euler(0, 0, q.rot);
                Vector2 r = rot * new Vector3(q.w * 0.5f * heightPx, 0, 0), u = rot * new Vector3(0, q.h * 0.5f * heightPx, 0);
                int i = vh.currentVertCount;
                var vert = UIVertex.simpleVert; vert.color = q.col;
                vert.position = at - r - u; vert.uv0 = new Vector4(0, 0, 0, 0); vh.AddVert(vert);
                vert.position = at - r + u; vert.uv0 = new Vector4(0, 1, 0, 0); vh.AddVert(vert);
                vert.position = at + r + u; vert.uv0 = new Vector4(1, 1, 0, 0); vh.AddVert(vert);
                vert.position = at + r - u; vert.uv0 = new Vector4(1, 0, 0, 0); vh.AddVert(vert);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
