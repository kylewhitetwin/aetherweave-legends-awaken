using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Sun Temple Relic ornaments drawn from code: sun-disc medallions, red gem notification dots, woven red pennants,
    /// obsidian tablets and the turquoise aether thread. Motion stops when Settings > Battery saver is on (the reduced-motion path).
    /// </summary>
    public static partial class Relic
    {
        static bool Still { get { return Settings.BatterySaver; } }

        [AutoStaticsCleanup] static Sprite shimmerBand;
        /// <summary>A soft vertical band: clear at the edges, brightest in the middle.</summary>
        internal static Sprite ShimmerBand()
        {
            if (shimmerBand != null) return shimmerBand;
            const int w = 64;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w];
            for (int i = 0; i < w; i++)
            {
                float x = (i + 0.5f) / w * 2f - 1f;
                px[i] = new Color(1, 1, 1, Mathf.Exp(-x * x * 6f) * (1f - x * x));
            }
            tex.SetPixels(px); tex.Apply();
            shimmerBand = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
            return shimmerBand;
        }

        /// <summary>Adds a faint diagonal shimmer over a card. strength is the band's peak opacity; phase staggers cards.</summary>
        public static void Shimmer(RectTransform card, float strength = 0.16f, float phase = 0f)
        {
            var clip = UI.Node("Shimmer", card);
            UI.Fill(clip);
            clip.gameObject.AddComponent<RectMask2D>();
            var band = UI.Image(clip, new Color(1f, 0.94f, 0.78f, strength), ShimmerBand(), "Band");
            band.raycastTarget = false;
            var rt = band.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(120, 1000);
            rt.localEulerAngles = new Vector3(0, 0, -45f);   // the band lies across the sweep, top-right to bottom-left
            band.enabled = false;
            var sh = clip.gameObject.AddComponent<RelicShimmer>();
            sh.band = band; sh.phase = phase;
        }

        /// <summary>A sun-disc medallion: gold rays around a carved ring and a bright core. Spins slowly when spin != 0.</summary>
        public static RectTransform Sun(Transform parent, float size, float spin = 0f, Color? tint = null)
        {
            var c = tint ?? UI.Gold;
            var root = UI.Node("Sun", parent);
            UI.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            if (UI.SunMedallion != null)
            {
                // the painted medallion; a tint only shades it, so it stays gold and jade
                var art = UI.Image(root, tint.HasValue ? Color.Lerp(Color.white, c, 0.45f) : Color.white, UI.SunMedallion, "Medallion");
                art.preserveAspect = true;
                UI.Fill(art.rectTransform);
                if (spin != 0f) art.gameObject.AddComponent<RelicSpin>().degreesPerSecond = spin;
                return root;
            }
            var rays = UI.Node("Rays", root);
            UI.Fill(rays);
            for (int i = 0; i < 12; i++)
            {
                var r = UI.Image(rays, i % 2 == 0 ? c : UI.GoldDeep, UI.Diamond, "Ray");
                var rt = r.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                float len = i % 2 == 0 ? 0.5f : 0.4f;
                rt.sizeDelta = new Vector2(size * 0.16f, size * len);
                rt.anchoredPosition = Vector2.zero;
                rt.localEulerAngles = new Vector3(0, 0, i * 30f);
            }
            var disc = UI.Image(root, UI.GoldDeep, UI.Circle, "Disc");
            UI.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.56f, size * 0.56f));
            var ring = UI.Image(root, UI.GoldBright, UI.Ring, "Ring");
            UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.56f, size * 0.56f));
            var core = UI.Image(root, c, UI.Circle, "Core");
            UI.Place(core.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.34f, size * 0.34f));
            var shine = UI.Image(core.transform, new Color(1f, 0.97f, 0.85f, 0.7f), UI.Soft, "Shine");
            UI.Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-size * 0.04f, size * 0.04f), new Vector2(size * 0.24f, size * 0.24f));
            if (spin != 0f) rays.gameObject.AddComponent<RelicSpin>().degreesPerSecond = spin;
            return root;
        }

        /// <summary>The kit's notification mark: a small red gem, never a numbered badge.</summary>
        public static Image GemDot(Transform parent, float size = 22f)
        {
            if (UI.NotifDot != null)
            {
                // the painted red dot in its gold ring
                var dot = UI.Image(parent, Color.white, UI.NotifDot, "GemDot");
                dot.raycastTarget = false;
                UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(size * 1.25f, size * 1.25f));
                dot.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                return dot;
            }
            var gem = UI.Image(parent, UI.BannerRed, UI.Diamond, "GemDot");
            UI.Place(gem.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(size, size));
            var edge = UI.Image(gem.transform, UI.GoldBright, UI.Diamond, "Edge");
            UI.Fill(edge.rectTransform, -2, -2, -2, -2);
            edge.transform.SetAsFirstSibling();
            // the gem sits on its gold setting: draw the setting first, then the gem face over it
            var face = UI.Image(gem.transform, new Color32(255, 90, 110, 255), UI.Diamond, "Face");
            UI.Fill(face.rectTransform, 2, 2, 2, 2);
            var glint = UI.Image(face.transform, new Color(1, 1, 1, 0.75f), UI.Soft, "Glint");
            UI.Place(glint.rectTransform, new Vector2(0.4f, 0.65f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.4f, size * 0.4f));
            gem.color = new Color(0, 0, 0, 0); // the setting and face carry the colour
            return gem;
        }

        /// <summary>A red woven banner hanging from the top of `parent`: stepped red cloth, gold trim and a gold gem.
        /// Sways gently when sway is true.</summary>
        public static RectTransform Pennant(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool sway = true)
        {
            var holder = UI.Node("Pennant", parent);
            UI.Place(holder, anchor, new Vector2(0.5f, 1f), pos, size);
            holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (UI.BannerArt != null)
            {
                var woven = UI.Image(holder, Color.white, UI.BannerArt, "Cloth");   // the painted banner
                UI.Fill(woven.rectTransform);
                if (sway) holder.gameObject.AddComponent<RelicSway>();
                return holder;
            }
            var cloth = UI.Image(holder, Color.white, UI.Rounded, "Cloth");
            UI.Fill(cloth.rectTransform);
            var g = cloth.gameObject.AddComponent<UIGradient>(); g.top = UI.BannerRed; g.bottom = UI.BannerRedDeep;
            UI.Trim(cloth, UI.GoldDeep);
            // woven stripes
            for (int i = 1; i <= 3; i++)
            {
                var band = UI.Image(cloth.transform, new Color(0, 0, 0, 0.18f), UI.White, "Weave");
                var rt = band.rectTransform;
                rt.anchorMin = new Vector2(0, 1 - i * 0.24f); rt.anchorMax = new Vector2(1, 1 - i * 0.24f);
                rt.sizeDelta = new Vector2(-size.x * 0.3f, 4); rt.anchoredPosition = Vector2.zero;
            }
            var gem = UI.Image(cloth.transform, UI.GoldBright, UI.Diamond, "Gem");
            UI.Place(gem.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, size.x * 0.35f), new Vector2(size.x * 0.4f, size.x * 0.4f));
            if (sway) holder.gameObject.AddComponent<RelicSway>();
            return holder;
        }

        /// <summary>An obsidian tablet with carved gold trim and its contents centred (title prompts, plaques).</summary>
        public static Image Tablet(Transform parent, Vector2 size, bool small = false)
        {
            var img = UI.Image(parent, UI.PanelColor, small ? UI.Pill : UI.Rounded, "Tablet");
            UI.Trim(img, small ? UI.SandstoneDark : UI.Gold);
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// <summary>The signature turquoise aether thread: a glowing wave of `width` that drifts slowly. Use sparingly.</summary>
        public static RectTransform AetherThread(Transform parent, float width, float amplitude, float thickness = 10f)
        {
            var root = UI.Node("AetherThread", parent);
            UI.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, amplitude * 2 + thickness * 4));
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var fx = root.gameObject.AddComponent<RelicThread>();
            fx.Build(width, amplitude, thickness);
            return root;
        }
    }

    /// <summary>Slow rotation for sun discs. Holds still on Battery saver.</summary>
    /// <summary>
    /// A faint band of warm light that sweeps a card from its top-left corner to its bottom-right, then rests.
    /// Clipped to the card, never takes taps, and hides on Battery saver. Shop cards use it (Relic.Shimmer).
    /// </summary>
    public class RelicShimmer : MonoBehaviour
    {
        public float period = 7f;      // seconds from one pass to the next
        public float sweep = 2f;        // seconds a pass takes
        public float phase;             // stagger, so a grid of cards doesn't flash at once
        public Image band;

        void Update()
        {
            if (band == null) return;
            float t = Mathf.Repeat(Time.unscaledTime + phase, period);
            if (Settings.BatterySaver || t > sweep) { band.enabled = false; return; }
            band.enabled = true;
            var r = ((RectTransform)transform).rect;
            float m = band.rectTransform.sizeDelta.x;   // run fully off both corners
            var from = new Vector2(-r.width / 2 - m, r.height / 2 + m);
            var to = new Vector2(r.width / 2 + m, -r.height / 2 - m);
            float p = Mathf.SmoothStep(0f, 1f, t / sweep);
            band.rectTransform.anchoredPosition = Vector2.Lerp(from, to, p);
            band.rectTransform.sizeDelta = new Vector2(m, (r.width + r.height) * 1.2f);
        }
    }

    /// <summary>
    /// A featured item that floats: a slow bob with a slight tilt, its glow breathing underneath, and a gleam of light
    /// that runs across the item's own shape every few seconds. Holds still on Battery saver.
    /// </summary>
    public class RelicFloat : MonoBehaviour
    {
        public float rise = 14f;        // how far it bobs up and down
        public float period = 3.4f;     // seconds per bob
        public Image glow;
        Color glowColor;
        Vector2 home;
        bool ready;

        void Start() { home = ((RectTransform)transform).anchoredPosition; if (glow != null) glowColor = glow.color; ready = true; }

        void Update()
        {
            if (!ready) return;
            var rt = (RectTransform)transform;
            if (Settings.BatterySaver) { rt.anchoredPosition = home; rt.localEulerAngles = Vector3.zero; if (glow != null) { glow.color = glowColor; glow.transform.localScale = Vector3.one; } return; }
            float w = Time.unscaledTime * Mathf.PI * 2f / period;
            rt.anchoredPosition = home + new Vector2(0, Mathf.Sin(w) * rise);
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(w * 0.5f + 0.8f) * 2.2f);
            if (glow != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(w);   // brightest at the top of the bob
                glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * Mathf.Lerp(0.7f, 1.25f, k));
                glow.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.06f, k);
            }
        }

        /// <summary>Makes an item image float and gleam. The gleam is clipped to the item's own outline.</summary>
        public static void On(Image item, Image glow)
        {
            var f = item.gameObject.AddComponent<RelicFloat>();
            f.glow = glow;
            var m = item.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = true;
            var band = UI.Image(item.transform, new Color(1f, 0.96f, 0.82f, 0.6f), Relic.ShimmerBand(), "Gleam");
            band.raycastTarget = false;
            var brt = band.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(70, 1000);
            brt.localEulerAngles = new Vector3(0, 0, -45f);
            band.enabled = false;
            var sh = item.gameObject.AddComponent<RelicShimmer>();
            sh.band = band; sh.period = 3.6f; sh.sweep = 1.1f;
            // sparkles twinkle around it, in front of the glow and behind nothing; they ride along with the bob
            var sp = UI.Node("Sparkles", item.transform.parent);
            var irt = item.rectTransform;
            sp.anchorMin = irt.anchorMin; sp.anchorMax = irt.anchorMax; sp.pivot = irt.pivot;
            sp.anchoredPosition = irt.anchoredPosition; sp.sizeDelta = irt.sizeDelta;
            sp.SetSiblingIndex(item.transform.GetSiblingIndex() + 1);
            var tw = sp.gameObject.AddComponent<RelicSparkles>();
            tw.follow = irt;
        }
    }

    /// <summary>Little stars that wink in and out around a featured item, drifting up as they fade. Hidden on Battery saver.</summary>
    public partial class RelicSparkles : MonoBehaviour
    {
        public RectTransform follow;
        public int count = 12;
        public float radius = 200f;
        Image[] stars; Vector2[] at; float[] born, life, size;
        Vector2 offset;

        void Start()
        {
            if (follow != null) offset = ((RectTransform)transform).anchoredPosition - follow.anchoredPosition;
            stars = new Image[count]; at = new Vector2[count]; born = new float[count]; life = new float[count]; size = new float[count];
            for (int i = 0; i < count; i++)
            {
                stars[i] = UI.Image(transform, Color.white, Glint(), "Spark");
                stars[i].raycastTarget = false;
                stars[i].rectTransform.sizeDelta = Vector2.one * 40f;
                Respawn(i, Time.unscaledTime - Random.value * 1.8f);
            }
        }

        [AutoStaticsCleanup] static Sprite glint;
        /// <summary>A four-pointed glint: two thin crossing rays with a soft bright core.</summary>
        internal static Sprite Glint()
        {
            if (glint != null) return glint;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float au = Mathf.Abs(u), av = Mathf.Abs(v);
                    float ray = Mathf.Max(Mathf.Clamp01(1f - av / Mathf.Max(0.001f, 0.16f * (1f - au))) * (1f - au),
                                          Mathf.Clamp01(1f - au / Mathf.Max(0.001f, 0.16f * (1f - av))) * (1f - av));
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) / 0.35f);
                    float a = Mathf.Clamp01(ray + core * core);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px); tex.Apply();
            glint = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return glint;
        }

        void Respawn(int i, float now)
        {
            var d = Random.insideUnitCircle;
            at[i] = new Vector2(d.x * radius, d.y * radius * 0.85f);
            born[i] = now; life[i] = Random.Range(1.1f, 2.0f); size[i] = Random.Range(14f, 34f);
            // mostly warm gold-white, now and then an ember orange
            stars[i].color = Random.value < 0.75f ? new Color(1f, 0.95f, 0.75f, 1f) : new Color(1f, 0.62f, 0.3f, 1f);
        }

        void Update()
        {
            if (stars == null) return;
            var rt = (RectTransform)transform;
            if (follow != null) { rt.anchoredPosition = follow.anchoredPosition + offset; }
            bool off = Settings.BatterySaver;
            float now = Time.unscaledTime;
            for (int i = 0; i < stars.Length; i++)
            {
                if (off) { stars[i].enabled = false; continue; }
                float t = (now - born[i]) / life[i];
                if (t >= 1f) { Respawn(i, now); t = 0f; }
                stars[i].enabled = true;
                float k = Mathf.Sin(t * Mathf.PI);              // grows in, winks out
                var srt = stars[i].rectTransform;
                srt.anchoredPosition = at[i] + new Vector2(0, t * 26f);
                srt.localScale = Vector3.one * (k * size[i] / 40f);
                srt.localEulerAngles = new Vector3(0, 0, t * 45f);
                var c = stars[i].color; c.a = k; stars[i].color = c;
            }
        }
    }

    /// <summary>A glow that breathes: its brightness and size swell and ease. Holds steady on Battery saver.</summary>
    public class RelicPulse : MonoBehaviour
    {
        public float period = 1.6f;
        Image img; Color baseColor;
        void Start() { img = GetComponent<Image>(); if (img != null) baseColor = img.color; }
        void Update()
        {
            if (img == null) return;
            if (Settings.BatterySaver) { img.color = baseColor; transform.localScale = Vector3.one; return; }
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / period);
            img.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * Mathf.Lerp(0.55f, 1f, k));
            transform.localScale = Vector3.one * Mathf.Lerp(0.97f, 1.05f, k);
        }
    }

    public class RelicSpin : MonoBehaviour
    {
        public float degreesPerSecond = 6f;
        void Update()
        {
            if (Settings.BatterySaver) return;
            transform.localEulerAngles = new Vector3(0, 0, transform.localEulerAngles.z - degreesPerSecond * Time.unscaledDeltaTime);
        }
    }

    /// <summary>A gentle hanging sway for banners. Holds still on Battery saver.</summary>
    public class RelicSway : MonoBehaviour
    {
        float seed;
        void Awake() { seed = Random.value * 10f; }
        void Update()
        {
            if (Settings.BatterySaver) { transform.localEulerAngles = Vector3.zero; return; }
            transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 0.8f + seed) * 1.6f);
        }
    }

    /// <summary>Draws the aether thread as a chain of soft glowing beads along two crossing sine waves.</summary>
    public class RelicThread : MonoBehaviour
    {
        const int Beads = 64;
        RectTransform[] a, b;
        Image[] ia, ib;
        float w, amp, thick;

        public void Build(float width, float amplitude, float thickness)
        {
            w = width; amp = amplitude; thick = thickness;
            a = new RectTransform[Beads]; b = new RectTransform[Beads];
            ia = new Image[Beads]; ib = new Image[Beads];
            for (int i = 0; i < Beads; i++)
            {
                ia[i] = UI.Image(transform, UI.Aether, UI.Soft, "Bead"); a[i] = ia[i].rectTransform;
                ib[i] = UI.Image(transform, new Color(0.72f, 1f, 0.96f, 1f), UI.Soft, "Bead"); b[i] = ib[i].rectTransform;
                a[i].anchorMin = a[i].anchorMax = b[i].anchorMin = b[i].anchorMax = new Vector2(0.5f, 0.5f);
            }
            Layout(0f);
        }

        void Update() { if (!Settings.BatterySaver) Layout(Time.unscaledTime); }

        void Layout(float t)
        {
            for (int i = 0; i < Beads; i++)
            {
                float u = i / (float)(Beads - 1);
                float x = (u - 0.5f) * w;
                float fade = Mathf.Sin(u * Mathf.PI); // thin out at both ends
                float y1 = Mathf.Sin(u * Mathf.PI * 3f + t * 0.9f) * amp * fade;
                float y2 = Mathf.Sin(u * Mathf.PI * 3f + t * 0.9f + 2.4f) * amp * 0.55f * fade;
                float s = thick * (1.6f + fade * 1.8f);
                a[i].anchoredPosition = new Vector2(x, y1); a[i].sizeDelta = new Vector2(s * 2.2f, s * 2.2f);
                b[i].anchoredPosition = new Vector2(x, y2); b[i].sizeDelta = new Vector2(s * 1.2f, s * 1.2f);
                ia[i].color = new Color(UI.Aether.r, UI.Aether.g, UI.Aether.b, 0.7f * fade);
                ib[i].color = new Color(0.72f, 1f, 0.96f, 0.85f * fade);
            }
        }
    }
}
