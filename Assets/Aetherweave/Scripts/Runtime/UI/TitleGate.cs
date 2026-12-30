using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The title's "Tap to begin" (Kyle, 29 Dec, from the preview he approved): Muse's name bar, its two carved ends closed together.
    /// They slide apart with sparkles and the words fade in; a tap splits the bar in the middle, light comes through, the halves
    /// slide off with a burst of sparkles, and the title fades over Home (it moves out of the screen layer to do so, and then goes).
    /// Reduce motion: the bar is simply there, and the title fades. The bar is one picture (Rail/namebar), shown in pieces.
    /// </summary>
    public class TitleGate : MonoBehaviour
    {
        const float H = 120f, Open = 525f, Collar = 18f;         // its height, the dark middle when open, the band at a cut edge
        const float Rest = 0.82f;   // the gold's brightness while it waits
        const float OpenTime = 0.9f, LeaveTime = 0.95f, HomeAt = 0.75f, FadeTime = 0.6f;

        RectTransform page;          // the whole title screen
        RectTransform box;
        CanvasGroup boxGroup, pageGroup;
        RawImage capL, capR, midL, midR, colL, colR;
        Text words;
        Image glow;
        SparkField sparks;
        float capU, capW, unitU;     // the end's share of the picture, its width here, and the picture's share of one unit
        float shownAt = -1f, leaveAt = -1f, homeAt = -1f, idle, trail;
        bool calm;

        public bool Leaving { get { return leaveAt >= 0f; } }

        public static TitleGate Build(RectTransform page, string label, float y)
        {
            var bar = Resources.Load<Sprite>("Rail/namebar");
            if (bar == null || bar.border.x <= 0f) return null;
            var add = Shader.Find("Aetherweave/SparkUI");
            var light = add != null ? new Material(add) : null;
            var holder = UI.Node("Gate", page);
            UI.Place(holder, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, y), Vector2.zero);
            var g = holder.gameObject.AddComponent<TitleGate>();
            g.page = page; g.calm = Settings.ReduceMotion || Settings.BatterySaver;
            g.glow = UI.Image(holder, new Color(1f, 0.77f, 0.38f, 0f), UI.Soft, "Light");
            g.glow.raycastTarget = false; if (light != null) g.glow.material = light;
            UI.Place(g.glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 300));
            g.box = UI.Node("Bar", holder);
            UI.Place(g.box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Open + 200f, H));
            g.boxGroup = g.box.gameObject.AddComponent<CanvasGroup>(); g.boxGroup.alpha = 0f; g.boxGroup.blocksRaycasts = false;
            float k = H / bar.rect.height;   // one picture dot in units
            g.unitU = 1f / (bar.rect.width * k); g.capW = bar.border.x * k; g.capU = bar.border.x / bar.rect.width;
            g.midL = Piece(g.box, bar, "MiddleL"); g.midR = Piece(g.box, bar, "MiddleR");
            g.colL = Piece(g.box, bar, "EdgeL"); g.colR = Piece(g.box, bar, "EdgeR");
            g.words = UI.Text(g.box, label, 46, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Shadow(g.words, 3); g.words.raycastTarget = false;
            UI.Place(g.words.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Open - 20f, H - 20f));
            g.capL = Piece(g.box, bar, "EndL"); g.capR = Piece(g.box, bar, "EndR");
            var sp = UI.Node("Sparkles", holder);
            UI.Place(sp, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            g.sparks = sp.gameObject.AddComponent<SparkField>(); g.sparks.raycastTarget = false;
            if (light != null) g.sparks.material = light;
            g.Lay(0f, 0f); g.words.color = Color.clear;
            return g;
        }

        static RawImage Piece(Transform parent, Sprite bar, string name)
        {
            var r = UI.Node(name, parent).gameObject.AddComponent<RawImage>();
            r.texture = bar.texture; r.raycastTarget = false;
            UI.Place(r.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, H));
            return r;
        }

        static void Set(RawImage r, float x, float w, float u0, float u1)
        {
            bool on = w > 0.5f; if (r.enabled != on) r.enabled = on;
            if (!on) return;
            r.rectTransform.anchoredPosition = new Vector2(x, 0); r.rectTransform.sizeDelta = new Vector2(w, H);
            r.uvRect = new Rect(u0, 0, u1 - u0, 1);
        }

        /// <summary>Half the dark middle's width, and half the gap broken in it.</summary>
        void Lay(float half, float gap)
        {
            gap = Mathf.Min(gap, half);
            float len = half - gap, end = capU + Open * unitU;   // each half keeps its hold on its own end; open, the pattern meets in the middle
            Set(midL, -half, len, capU, capU + len * unitU);
            Set(midR, gap, len, end - len * unitU, end);
            bool cut = gap > 0f && len > Collar;
            Set(colL, -gap - Collar, cut ? Collar : 0f, capU - Collar * unitU, capU);
            Set(colR, gap, cut ? Collar : 0f, 1f - capU, 1f - capU + Collar * unitU);
            Set(capL, -half - capW + 1f, capW, 0f, capU);
            Set(capR, half - 1f, capW, 1f - capU, 1f);
        }

        /// <summary>Shows the bar and slides it open (the title's opening is over).</summary>
        public void Show() { if (shownAt < 0f) { shownAt = Time.unscaledTime; if (!calm) Stones(); } }

        /// <summary>The tap: opens the way to Home. A second tap goes straight there.</summary>
        public void Leave()
        {
            if (leaveAt >= 0f) { GoHome(); return; }
            Show();
            leaveAt = Time.unscaledTime;
            if (calm) return;
            Stones();
            for (int i = 0; i < 150; i++)
            {
                float a = Random.value * Mathf.PI * 2f, v = Random.Range(140f, 930f);
                sparks.Add(new Vector2(Random.Range(-225f, 225f), Random.Range(-30f, 30f)), new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.8f + 180f), Random.Range(0.7f, 1.5f));
            }
        }

        void Stones()   // the turquoise stones light up
        {
            float x = Half() + capW * 0.62f;
            foreach (float s in new[] { -1f, 1f }) sparks.Add(new Vector2(s * x, 0), Vector2.zero, 0.3f, 190f, new Color(0.5f, 0.95f, 0.9f), 0f);
        }

        float Half()
        {
            if (shownAt < 0f) return 0f;
            float u = calm ? 1f : 1f - Mathf.Pow(1f - Mathf.Clamp01((Time.unscaledTime - shownAt - 0.25f) / OpenTime), 3f);
            return Open * 0.5f * u;
        }

        void GoHome()
        {
            if (homeAt >= 0f) return;
            homeAt = Time.unscaledTime;
            // out of the screen layer, above the menus: Home is built underneath and the title fades over it
            var min = page.offsetMin; var max = page.offsetMax;
            page.SetParent(page.parent.parent, false);
            page.offsetMin = min; page.offsetMax = max;
            page.SetAsLastSibling();
            pageGroup = page.GetComponent<CanvasGroup>(); if (pageGroup == null) pageGroup = page.gameObject.AddComponent<CanvasGroup>();
            pageGroup.blocksRaycasts = false; pageGroup.interactable = false;
            GameRoot.I.Navigate(ScreenId.Home);
            homeAt = -2f;   // the clock starts on the next frame, after Home has been built
        }

        void Update()
        {
            float now = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.034f);
            if (homeAt == -2f) homeAt = now;
            if (homeAt >= 0f && pageGroup != null)
            {
                float f = Mathf.Clamp01((now - homeAt) / (calm ? 0.35f : FadeTime));
                pageGroup.alpha = 1f - f;
                if (f >= 1f) { Destroy(page.gameObject); return; }
            }
            if (shownAt < 0f) return;
            float t = now - shownAt, half = Half(), gap = 0f, light = 0f, spread = 60f + half;
            float say = Mathf.Clamp01((t - (calm ? 0f : OpenTime)) / 0.4f) * (calm ? 1f : 0.86f + 0.14f * Mathf.Cos((t - OpenTime) * 2.6f));
            boxGroup.alpha = Mathf.Clamp01(t / 0.25f);
            if (leaveAt >= 0f)
            {
                float l = now - leaveAt;
                if (calm) { if (l > 0.05f) GoHome(); }
                else
                {
                    float e = Mathf.Clamp01(l / LeaveTime); e = e * e * (3f - 2f * e);
                    float wide = half + e * 615f;
                    gap = e * 1050f; say *= Mathf.Clamp01(1f - l / 0.09f);
                    boxGroup.alpha *= 1f - Mathf.Clamp01((l - 0.6f) / 0.35f);
                    light = Mathf.Clamp01(l / 0.15f) * 0.75f * (1f - Mathf.Clamp01((l - 0.45f) / 0.6f)); spread = 200f + wide;
                    half = wide;
                    if (l < 0.6f) for (trail += dt * 360f; trail >= 1f; trail -= 1f)
                    {
                        float s = Random.value < 0.5f ? -1f : 1f, x = Random.value < 0.5f ? half : Mathf.Min(gap, half);
                        sparks.Add(new Vector2(s * x, Random.Range(-56f, 56f)), new Vector2(-s * Random.Range(0f, 330f), Random.Range(-90f, 300f)), Random.Range(0.5f, 1.1f));
                    }
                    if (l >= HomeAt) GoHome();
                }
            }
            else if (!calm)
            {
                if (t > 0.25f && t < 0.25f + OpenTime * 0.85f)
                {
                    light = 0.5f * Mathf.Sin(Mathf.PI * (t - 0.25f) / (OpenTime * 0.85f));
                    for (trail += dt * 300f; trail >= 1f; trail -= 1f)
                    {
                        float s = Random.value < 0.5f ? -1f : 1f;
                        sparks.Add(new Vector2(s * (half + 6f), Random.Range(-54f, 54f)), new Vector2(s * Random.Range(-135f, 285f), Random.Range(30f, 345f)), Random.Range(0.6f, 1.2f));
                    }
                }
                else if (t > 1.2f && now > idle)
                {
                    idle = now + 0.17f;
                    float s = Random.value < 0.5f ? -1f : 1f;
                    sparks.Add(new Vector2(Random.Range(-half - capW, half + capW), s * 57f), new Vector2(Random.Range(-20f, 20f), Random.Range(90f, 150f)), Random.Range(0.8f, 1.4f));
                }
            }
            Lay(half, gap);
            // a little dimmer than the title while it waits (Kyle, 29 Dec); the tap lights it up
            float lit = leaveAt >= 0f ? Mathf.Lerp(Rest, 1f, Mathf.Clamp01((now - leaveAt) / 0.15f)) : Rest;
            var face = new Color(lit, lit, lit, 1f);
            foreach (var p in new[] { capL, capR, midL, midR, colL, colR }) p.color = face;
            words.color = new Color(UI.Parchment.r, UI.Parchment.g, UI.Parchment.b, say);
            glow.color = new Color(1f, 0.77f, 0.38f, light);
            glow.rectTransform.sizeDelta = new Vector2(spread * 2.4f, 200f + (leaveAt >= 0f ? Mathf.Min(gap, 900f) * 0.9f : 60f));
        }
    }

    /// <summary>Sparkles in one mesh: gold and turquoise glints that fly, slow down, fall a little and twinkle out.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SparkField : MaskableGraphic
    {
        struct Spark { public Vector2 at, v; public float age, life, size, seed, fall; public Color c; }
        readonly List<Spark> live = new List<Spark>(400);
        static readonly Color[] Hues = { new Color(1f, 0.84f, 0.47f), new Color(1f, 0.93f, 0.7f), new Color(1f, 0.7f, 0.32f), new Color(0.47f, 0.92f, 0.86f) };

        public override Texture mainTexture { get { return RelicSparkles.Glint().texture; } }

        public void Add(Vector2 at, Vector2 v, float life) { Add(at, v, life, Random.Range(22f, 58f), Hues[Random.Range(0, Hues.Length)], 195f); }

        public void Add(Vector2 at, Vector2 v, float life, float size, Color c, float fall)
        {
            if (live.Count >= 420) return;
            live.Add(new Spark { at = at, v = v, life = life, size = size, seed = Random.value * 6f, fall = fall, c = c });
        }

        void Update()
        {
            if (live.Count == 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.034f), drag = Mathf.Pow(0.965f, dt * 30f);   // a slow frame (Home being built) doesn't make them jump
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var s = live[i];
                s.age += dt;
                if (s.age >= s.life) { live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); continue; }
                s.at += s.v * dt; s.v *= drag; s.v.y -= s.fall * dt;
                live[i] = s;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < live.Count; i++)
            {
                var s = live[i];
                float u = s.age / s.life, a = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.96f + 0.04f)) * (0.75f + 0.25f * Mathf.Sin(s.age * 22f + s.seed));
                var c = s.c; c.a = a * color.a;
                float r = s.size * 0.5f * (0.75f + 0.25f * a);
                int n = vh.currentVertCount;
                vh.AddVert(s.at + new Vector2(-r, -r), c, new Vector4(0, 0, 0, 0)); vh.AddVert(s.at + new Vector2(-r, r), c, new Vector4(0, 1, 0, 0));
                vh.AddVert(s.at + new Vector2(r, r), c, new Vector4(1, 1, 0, 0)); vh.AddVert(s.at + new Vector2(r, -r), c, new Vector4(1, 0, 0, 0));
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
