using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Small things that fly, drift and fade over a minigame (Kyle, 2 Jan 2027: they looked too simple): dust, sparks, petals, straw, drops, rings on
    /// the floor. Pictures are in Resources/Hearth/Fx, pale, and tinted here. One Fx to a layer; call Tick every frame. With reduced motion only
    /// what matters is shown (always = true), and the battery saver halves the rest.
    /// </summary>
    public class Fx
    {
        class Bit { public RawImage art; public Vector2 at, vel, size; public Color color; public float life, whole, pull, drag, turn, spin, grow, sway; }
        readonly RectTransform layer; readonly List<Bit> bits = new List<Bit>(); readonly Color tone; readonly int most;
        public static readonly Color Dust = new Color(0.82f, 0.7f, 0.54f, 0.55f), Straw = new Color(1f, 0.86f, 0.5f, 1f), Gold = new Color(1f, 0.84f, 0.42f, 1f);

        /// <summary>tone: the light of the place, over every colour.</summary>
        public Fx(RectTransform layer, Color tone, int most = 90) { this.layer = layer; this.tone = tone; this.most = most; }

        static Texture2D Art(string n) { return Resources.Load<Texture2D>(n.IndexOf('/') >= 0 ? "Hearth/" + n : "Hearth/Fx/" + n); }

        /// <summary>One bit: where, how fast, how long, how big. pull: down, a second; drag: how soon it slows; grow: how much larger it ends; sway: side to side.</summary>
        public void Add(string art, Vector2 at, Vector2 vel, float life, Vector2 size, Color color, float pull = 0f, float drag = 0f, float spin = 0f, float grow = 0f, float sway = 0f, float turn = 0f, bool always = false)
        {
            if (!always && (Settings.ReduceMotion || (Settings.BatterySaver && Random.value < 0.5f))) return;
            var b = bits.Find(x => x.life <= 0f); if (b == null) { if (bits.Count >= most) return; var n = UI.Node("Bit", layer); b = new Bit { art = n.gameObject.AddComponent<RawImage>() }; b.art.raycastTarget = false; UI.Place(n, Vector2.zero, new Vector2(0.5f, 0.5f), at, size); bits.Add(b); }
            b.art.texture = Art(art); b.art.enabled = true; b.at = at; b.vel = vel; b.size = size; b.color = color * tone; b.color.a = color.a; b.life = b.whole = life; b.pull = pull; b.drag = drag; b.turn = turn; b.spin = spin; b.grow = grow; b.sway = sway; Draw(b);
        }

        /// <summary>A little dust from a foot.</summary>
        public void Puff(Vector2 at, float size, float way = 0f) { Add("puff", at + new Vector2(Random.Range(-6f, 6f), 4f), new Vector2(way * Random.Range(20f, 60f), Random.Range(10f, 34f)), Random.Range(0.45f, 0.75f), Vector2.one * size * Random.Range(0.8f, 1.2f), Dust, 0f, 1.5f, Random.Range(-40f, 40f), 0.9f, 0f, Random.Range(0f, 360f)); }

        /// <summary>A handful thrown up from one place.</summary>
        public void Burst(string art, Vector2 at, int n, float speed, float life, Vector2 size, params Color[] colors)
        {
            for (int i = 0; i < n; i++) { float a = Random.Range(0.12f, 0.88f) * Mathf.PI, s = speed * Random.Range(0.45f, 1.15f); Add(art, at + new Vector2(Random.Range(-16f, 16f), Random.Range(0f, 20f)), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life * Random.Range(0.7f, 1.2f), size * Random.Range(0.75f, 1.2f), colors[Random.Range(0, colors.Length)], 620f, 1.4f, Random.Range(-320f, 320f), 0f, 26f, Random.Range(0f, 360f)); }
        }

        /// <summary>A ring that runs out over the floor (flat: how much of its width its height is).</summary>
        public void Ring(Vector2 at, float size, float flat, Color color, float life = 0.55f) { Add("ripple", at, Vector2.zero, life, new Vector2(size, size * flat), color, 0f, 0f, 0f, 1.1f); }

        public void Tick(float dt)
        {
            foreach (var b in bits)
            {
                if (b.life <= 0f) { if (b.art.enabled) b.art.enabled = false; continue; }
                b.life -= dt; b.vel.y -= b.pull * dt; if (b.drag > 0f) b.vel *= Mathf.Exp(-b.drag * dt); b.at += b.vel * dt; b.turn += b.spin * dt; Draw(b);
            }
        }
        static void Draw(Bit b)
        {
            float k = 1f - Mathf.Clamp01(b.life / b.whole), a = Mathf.Min(1f, Mathf.Min(k * 8f, (1f - k) * 2.2f)); var c = b.color; c.a *= a; b.art.color = c; var r = b.art.rectTransform; r.anchoredPosition = b.at + new Vector2(b.sway > 0f ? Mathf.Sin(k * b.whole * 5f + b.whole * 40f) * b.sway : 0f, 0f); r.sizeDelta = b.size * (1f + b.grow * k); r.localEulerAngles = new Vector3(0, 0, b.turn);
        }
        public void Clear() { foreach (var b in bits) { b.life = 0f; b.art.enabled = false; } }
    }
}
