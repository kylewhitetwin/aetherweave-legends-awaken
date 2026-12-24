using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The Chinampa Fields' lighting (owner, 24 Dec: "can I get a lighting engine here going").
    /// - Lamps: the shrine's flame (always lit, small by day), and after dusk a lantern on the hut's porch, one on the
    ///   dock and paper lanterns floating in the canals between the plots. Each is a real point light while the
    ///   quality budget allows (Low 2, Medium 4, High 7) and always a glowing lantern you can see.
    /// - Flicker: the flames breathe and flutter; the floating lanterns drift and bob.
    /// - Fireflies give off light: a few carry a tiny real light (Medium 3, High 6) and all of them light the plants they pass.
    /// - The painted plants, lilies, egret and workers are unlit pictures, so they take the lamps' light by hand: each
    ///   is tinted by the lamps near it (every lamp counts, with or without a real light), on top of the time of day.
    /// - A colour grade per time of day (URP, Medium and up): warm dawn and dusk, cool moonlit night with soft bloom
    ///   round every lamp.
    /// Labs: Aetherweave > Labs > Farm: time of day (Auto, Dawn, Day, Dusk, Night) to see each one.
    /// </summary>
    public partial class FarmScreen
    {
        /// <summary>-1 follows the clock; 0 dawn, 1 day, 2 dusk, 3 night (the Labs menu sets it).</summary>
        public static int TodOverride = -1;

        class Lamp
        {
            public Transform t;          // the lantern (it can drift)
            public Light light;          // null when over the light budget: the cards still see it
            public Color col;
            public float range, power, flicker, seed, now;
            public Material glow; public Color glowCol;
            public Vector3 home; public bool floats;
        }
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Light> flyLights = new List<Light>();
        static readonly Color FlyColor = new Color(0.78f, 1f, 0.42f);
        readonly List<Renderer> litCards = new List<Renderer>();
        MaterialPropertyBlock cardBlock;
        float nextCollect, nextTint;
        ScriptableObject farmPost;

        void BuildLights(Transform root)
        {
            lamps.Clear();
            bool dark = tod == Tod.Dusk || tod == Tod.Night;
            int budget = quality <= 0 ? 2 : quality == 1 ? 4 : 7;
            var warm = new Color(1f, 0.66f, 0.32f);
            // the shrine's flame first, so it always gets a real light
            AddLamp(root, shrineFire + new Vector3(0f, 0.12f, 0f), warm, dark ? 7.5f : 4.5f, dark ? 2.4f : 0.9f, 1f, false, ref budget, false);
            if (dark)
            {
                // the hut's porch lantern and the dock's, on posts
                AddLamp(root, new Vector3(11.1f, 1.9f, 0.9f), warm, 7f, 2.1f, 0.35f, false, ref budget, true);
                AddLamp(root, new Vector3(-7.9f, 1.25f, -2.7f), warm, 6f, 1.8f, 0.35f, false, ref budget, true);
                // paper lanterns floating in the canal between your two rows, and at the front
                var spots = new List<Vector3> {
                    new Vector3(-1.5f * SpanX, 0.12f, RowZ * 0.5f), new Vector3(0.5f * SpanX, 0.12f, RowZ * 0.5f),
                    new Vector3(-0.5f * SpanX, 0.12f, RowZ * 0.5f + 0.3f), new Vector3(1.5f * SpanX, 0.12f, RowZ * 0.5f - 0.2f),
                    new Vector3(-0.9f * SpanX, 0.12f, -2.3f), new Vector3(1.1f * SpanX, 0.12f, -2.4f) };
                int n = quality <= 0 ? 2 : quality == 1 ? 4 : 6;
                for (int k = 0; k < n; k++)
                    AddLamp(root, spots[k], new Color(1f, 0.58f + 0.08f * (k % 2), 0.3f), 4.6f, 1.5f, 0.5f, true, ref budget, false);
            }
            // owner, 24 Dec: fireflies that give off light: a few carry a real tiny light (Medium 3, High 6) and every one
            // lights the plants it passes in the cards' lamplight below
            flyLights.Clear();
            int flies = quality <= 0 ? 0 : quality == 1 ? 3 : 6;
            for (int k = 0; k < fireflies.Count; k++)
            {
                fireflies[k].t.localScale = Vector3.one * 1.25f;   // a touch bigger, so the glow reads as light
                if (k >= flies) { flyLights.Add(null); continue; }
                var l = fireflies[k].t.gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.color = FlyColor; l.range = 2.2f; l.intensity = 0f; l.shadows = LightShadows.None;
                flyLights.Add(l);
            }
            cardBlock = new MaterialPropertyBlock();
            nextCollect = 0f;

            // the colour grade
            RenderKit.Grade g;
            switch (tod)
            {
                case Tod.Dawn: g = new RenderKit.Grade { exposure = 0.12f, contrast = 8f, saturation = 6f, temperature = 14f, tint = 4f, bloom = 0.55f, bloomThreshold = 0.92f, vignette = 0.24f, splitShadows = new Color(0.44f, 0.46f, 0.56f), splitHighlights = new Color(0.58f, 0.52f, 0.44f) }; break;
                case Tod.Dusk: g = new RenderKit.Grade { exposure = 0.08f, contrast = 12f, saturation = 8f, temperature = 20f, bloom = 0.75f, bloomThreshold = 0.85f, vignette = 0.3f, splitShadows = new Color(0.42f, 0.42f, 0.58f), splitHighlights = new Color(0.62f, 0.5f, 0.38f) }; break;
                case Tod.Night: g = new RenderKit.Grade { exposure = 0.32f, contrast = 14f, saturation = -4f, temperature = -12f, bloom = 1.05f, bloomThreshold = 0.72f, vignette = 0.38f, splitShadows = new Color(0.38f, 0.44f, 0.62f), splitHighlights = new Color(0.62f, 0.52f, 0.4f) }; break;
                default: g = new RenderKit.Grade { exposure = 0.04f, contrast = 10f, saturation = 10f, temperature = 4f, bloom = 0.4f, bloomThreshold = 1f, vignette = 0.2f }; break;
            }
            farmPost = RenderKit.PostFX(root, g, quality);
        }

        void AddLamp(Transform root, Vector3 at, Color col, float range, float power, float flicker, bool floats, ref int budget, bool post)
        {
            var go = new GameObject(floats ? "FloatingLantern" : "Lamp");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            var lp = new Lamp { t = go.transform, col = col, range = range, power = power, flicker = flicker, seed = Random.value * 50f, home = at, floats = floats };
            if (post)
            {
                // a carved post with the lantern hung from its arm
                var p = Piece("Post", Meshes.Cylinder(0.06f, at.y + 0.3f, 6, 1f), mBark, root, new Vector3(at.x, 0f, at.z));
                p.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the lantern itself: a small shade that glows, and a soft halo round it
            var body = RenderKit.Lit(null, new Color(0.95f, 0.6f, 0.3f), 0.2f);
            RenderKit.Emit(body, col * (floats ? 1.6f : 2.2f));
            var shadeGo = Piece("Shade", floats ? Meshes.Box(0.24f, 0.26f, 0.24f, 1f) : Meshes.Cylinder(0.13f, 0.3f, 8, 1f), body, go.transform, floats ? new Vector3(0f, 0.13f, 0f) : new Vector3(0f, -0.15f, 0f));
            shadeGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (floats) Piece("Raft", Meshes.Box(0.34f, 0.04f, 0.34f, 1f), mWood, go.transform, Vector3.zero);
            lp.glowCol = new Color(col.r, col.g, col.b, floats ? 0.5f : 0.6f);
            lp.glow = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, lp.glowCol, 3000);
            var halo = Piece("Halo", Meshes.Quad(floats ? 1.3f : 1.6f, floats ? 1.3f : 1.6f, 0.5f), lp.glow, go.transform, new Vector3(0f, floats ? 0.15f : -0.1f, 0f));
            halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - cam.transform.position);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (budget > 0)
            {
                budget--;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = col; l.range = range; l.intensity = power;
                l.shadows = LightShadows.None;   // point shadows cost too much on phones
                lp.light = l;
            }
            lp.now = power;
            lamps.Add(lp);
        }

        /// <summary>The flames flicker and the paper lanterns drift; the unlit pictures take the lamps' light.</summary>
        void UpdateLights(float t, float dt)
        {
            if (lamps.Count == 0 && fireflies.Count == 0) return;
            // each firefly's light follows its blink (UpdateLife sets the glow's alpha: 0..0.9)
            for (int k = 0; k < flyLights.Count && k < fireflies.Count; k++)
                if (flyLights[k] != null) flyLights[k].intensity = fireflies[k].m.color.a * 1.6f;
            foreach (var lp in lamps)
            {
                // two slow waves and a fast flutter: a flame breathing, never strobing
                float f = 1f + lp.flicker * (0.12f * Mathf.Sin(t * 2.1f + lp.seed) + 0.08f * Mathf.Sin(t * 5.3f + lp.seed * 1.7f) + 0.05f * Mathf.PerlinNoise(t * 9f, lp.seed));
                lp.now = lp.power * f;
                if (lp.light != null) lp.light.intensity = lp.now;
                if (lp.glow != null) { var c = lp.glowCol; c.a = lp.glowCol.a * Mathf.Clamp(f, 0.6f, 1.3f); lp.glow.color = c; }
                if (lp.floats)
                {
                    var p = lp.home + new Vector3(Mathf.Sin(t * 0.13f + lp.seed) * 0.6f, Mathf.Sin(t * 1.3f + lp.seed) * 0.03f, Mathf.Cos(t * 0.11f + lp.seed) * 0.25f);
                    lp.t.localPosition = p;
                    lp.t.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f + lp.seed) * 3f, t * 6f + lp.seed * 20f, Mathf.Cos(t * 0.9f + lp.seed) * 3f);
                }
            }
            if (Time.unscaledTime >= nextCollect) { nextCollect = Time.unscaledTime + 1f; CollectCards(); }
            if (Time.unscaledTime < nextTint) return;
            nextTint = Time.unscaledTime + 0.08f;
            foreach (var r in litCards)
            {
                if (r == null) continue;
                var pos = r.bounds.center;
                Color add = Color.black;
                foreach (var lp in lamps)
                {
                    float d = Vector3.Distance(pos, lp.t.position);
                    if (d >= lp.range) continue;
                    float k = 1f - d / lp.range; k *= k;
                    add += lp.col * (k * lp.now * 0.32f);
                }
                foreach (var f in fireflies)
                {
                    float a = f.m.color.a;
                    if (a < 0.05f) continue;
                    float d = Vector3.Distance(pos, f.t.position);
                    if (d >= 1.8f) continue;
                    float k = 1f - d / 1.8f; k *= k;
                    add += FlyColor * (k * a * 0.45f);
                }
                var c = new Color(Mathf.Min(1.25f, shade.r + add.r), Mathf.Min(1.25f, shade.g + add.g), Mathf.Min(1.25f, shade.b + add.b), 1f);
                r.GetPropertyBlock(cardBlock);
                cardBlock.SetColor("_Color", c);
                r.SetPropertyBlock(cardBlock);
            }
        }

        /// <summary>The painted pictures that take the light by hand: the plants, lilies, the egret and the workers
        /// (unlit sprite materials between the water and the glows), gathered again as crops and workers change.</summary>
        void CollectCards()
        {
            litCards.Clear();
            if (world == null) return;
            foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader != RenderKit.SpriteShader) continue;
                if (m.renderQueue < 2502 || m.renderQueue > 2960) continue;
                litCards.Add(r);
            }
        }

        void CloseLights()
        {
            lamps.Clear(); litCards.Clear(); flyLights.Clear();
            if (farmPost != null) { Object.Destroy(farmPost); farmPost = null; }
        }
    }
}
