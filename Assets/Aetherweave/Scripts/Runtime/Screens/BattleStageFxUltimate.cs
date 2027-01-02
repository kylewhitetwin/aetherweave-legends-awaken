using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>What opens behind a hero as he charges his Ultimate (his set's ultfx, or by element for those who had none).</summary>
    public enum Emblem { Sun, JadeFlower, Tree, Whirlpool, FireWreath, Loom, Bloom, Cards }

    /// <summary>
    /// The Ultimates (Kyle, 1 Jan: the build-up was big and the hit was small). Two beats: his emblem opens behind him while he
    /// charges, and a finisher by element falls on the enemies: pillars of fire, a breaking wave, thorns and a great bloom, a shaft
    /// of the sun, a web that snaps shut. An Ultimate for allies lays the emblem under the team and lifts light round each of them.
    /// Art: tex_fx_ultimate (Tools/art/stage3d/ultimates.py), two batches that draw only while one plays: behind the fighters and in front.
    /// </summary>
    public partial class StageFx
    {
        const int UltBack = 5, UltFront = 6;
        const int CardPic = 7, Pillar = 8, WavePic = 9, Thorn = 10, Shaft = 11, Cracks = 12, Splash = 13, Web = 14, GreatBloom = 15;
        /// <summary>A finisher starts this long before its blow lands.</summary>
        public const float FinisherLead = 0.35f;

        static P Ult(int cell, Vector3 pos, float life, float s0, float s1, float alpha = 1f, bool back = false) { var p = Make(back ? UltBack : UltFront, pos, new Color(1f, 1f, 1f, alpha), life, s0, s1); p.cell = cell; p.frames = 1; p.bias = back ? 0f : 0.6f; return p; }
        static Vector3 Ground(Vector3 p, float y = 0.08f) { return new Vector3(p.x, y, p.z); }

        /// <summary>The emblem for a hero: his set's own, or one of his element.</summary>
        public static Emblem EmblemOf(string ultfx, Element e)
        {
            switch (ultfx)
            {
                case "cardring": return Emblem.Cards; case "jadeflower": return Emblem.JadeFlower; case "clover": return Emblem.Tree;
                case "sunburst": return e == Element.Ember ? Emblem.FireWreath : Emblem.Sun; case "splash": return e == Element.Verdant ? Emblem.Bloom : Emblem.Whirlpool;
            }
            return e == Element.Ember ? Emblem.FireWreath : e == Element.Tide ? Emblem.Whirlpool : e == Element.Solar ? Emblem.Sun : e == Element.Arcane ? Emblem.Loom : Emblem.Bloom;
        }

        class Deck { public Vector3 feet; public float h, age, life; }
        readonly List<Deck> decks = new List<Deck>();

        /// <summary>He charges: the emblem opens behind him and light is drawn in to it. seconds: until he leaps or strikes.</summary>
        public void Charge(Vector3 feet, float h, Emblem kind, Element element, float seconds)
        {
            var col = ElementInfo.Color(element); var c = feet + Up((kind == Emblem.Tree ? 0.80f : 0.62f) * h);
            if (kind == Emblem.Cards) { decks.Add(new Deck { feet = feet, h = h, life = seconds }); var w = Ult((int)Emblem.FireWreath, c, seconds, 0.3f * h, 2.0f * h, 0.9f, true); w.pop = 0.35f / seconds; w.spin = 0.5f; w.fadeOut = 0.82f; Add(w); }
            else
            {
                var g = Ult((int)kind, c, seconds, 0.3f * h, 2.75f * h, 0.28f, true); g.pop = 0.45f / seconds; g.spin = kind == Emblem.Tree ? 0f : -0.35f; g.fadeOut = 0.7f; Add(g);
                var e = Ult((int)kind, c, seconds, 0.2f * h, 2.1f * h, 1f, true); e.pop = 0.35f / seconds; bool still = kind == Emblem.Tree; e.rot = still ? 0f : -0.9f; e.spin = still ? 0f : kind == Emblem.Whirlpool ? -2.4f : 0.55f; e.fadeOut = 0.84f; if (kind == Emblem.Sun || kind == Emblem.FireWreath) e.col = new Color(0.84f, 0.76f, 0.72f, 1f); Add(e);
            }
            var flash = Make(SoftB, c, new Color(col.r, col.g, col.b, 0.75f), 0.4f, 0.8f * h, 3.2f * h); flash.fadeOut = 0.1f; flash.bias = 0.1f; Add(flash);
            var ring = Make(RingB, Ground(feet), Color.Lerp(col, Color.white, 0.4f), 0.5f, 0.4f * h, 2.6f * h); ring.aspect = 0.34f; ring.fadeOut = 0.3f; Add(ring);
            var halo = Make(SoftB, Ground(feet, 0.3f), new Color(col.r, col.g, col.b, 0.45f), seconds, 2.0f * h, 2.4f * h); halo.aspect = 0.34f; halo.fadeIn = 0.15f; halo.fadeOut = 0.8f; halo.bias = 0.05f; Add(halo);
            // light drawn in from all round, and threads of it rising past him
            for (int i = 0; i < 22; i++) { float a = R(0f, Mathf.PI * 2f), at = R(0f, seconds * 0.6f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Make(GlowB, c + d * h * 1.5f, Color.Lerp(col, Color.white, R(0.2f, 0.7f)), 0.38f, 0.13f, 0.06f); p.vel = d * -h * 3.4f; p.stretch = 0.10f; p.delay = at; p.fadeIn = 0.3f; p.fadeOut = 0.6f; p.bias = 0.3f; Add(p); }
            for (int i = 0; i < 12; i++) { var p = Make(GlowB, Ground(feet, 0.1f) + new Vector3(R(-0.7f, 0.7f) * h, 0f, 0f), Color.Lerp(col, Color.white, 0.35f), R(0.5f, 0.8f), 0.10f, 0.05f); p.vel = Up(R(4f, 7f)); p.stretch = 0.16f; p.delay = R(0.1f, seconds * 0.75f); p.fadeIn = 0.2f; p.bias = 0.4f; Add(p); }
        }

        /// <summary>Hildergrant's cards: twelve of them wheel round her, half behind and half in front.</summary>
        void TickDecks(float dt)
        {
            for (int d = decks.Count - 1; d >= 0; d--)
            {
                var k = decks[d]; k.age += dt; if (k.age >= k.life) { decks.RemoveAt(d); continue; }
                float open = Mathf.Clamp01(k.age / 0.4f), fade = Mathf.Clamp01((k.life - k.age) / 0.18f); open = 1f - (1f - open) * (1f - open);
                for (int i = 0; i < 12; i++)
                {
                    float a = k.age * 3.2f + i * Mathf.PI / 6f, z = Mathf.Sin(a), r = Mathf.Lerp(0.2f, 0.92f, open) * k.h;
                    var p = Ult(CardPic, k.feet + new Vector3(Mathf.Cos(a) * r, (0.56f - 0.17f * z + 0.03f * Mathf.Sin(k.age * 3f + i)) * k.h, 0f), 1f, 0.40f * k.h * (1f - 0.18f * z), 0f, fade, z > 0f);
                    p.size1 = p.size0; p.wide = p.size0 * Mathf.Max(0.22f, Mathf.Abs(Mathf.Cos(a * 1.5f + k.age * 3f))); p.rot = 0.25f * Mathf.Cos(a); p.bias = z > 0f ? 0f : 0.8f; Keep(p, 1f);
                }
            }
        }

        /// <summary>Her cards fly at them, edge on, just before the blow.</summary>
        public void Volley(Vector3 from, List<Vector3> feet, float h)
        {
            for (int i = 0; i < 14 && feet.Count > 0; i++)
            {
                var to = feet[i % feet.Count] + Up(R(0.4f, 0.9f) * h); var d = to - from; var p = Ult(CardPic, from + Up(R(-0.5f, 0.5f)), 0.26f, 0.8f, 0.8f); p.vel = d / 0.26f; p.wide = 0.42f; p.rot = R(0f, 6f); p.spin = 24f; p.delay = 0.012f * i; p.fadeOut = 0.9f; Add(p);
                var s = Make(GlowB, p.pos, new Color(1f, 0.72f, 0.25f, 0.9f), 0.26f, 0.22f, 0.22f); s.vel = p.vel; s.stretch = 0.05f; s.delay = p.delay; s.fadeOut = 0.9f; s.bias = 0.5f; Add(s);
            }
        }

        // ------------------------------------------------------------------ the finishers
        P Rooted(int cell, Vector3 ground, float life, float wide, float tall, float delay) { var p = Ult(cell, ground, life, tall * 0.15f, tall); p.foot = true; p.wide = wide; p.pop = 0.22f; p.delay = delay; p.fadeOut = 0.6f; p.flip = R(0f, 1f) < 0.5f; return p; }
        void Shake(Vector3 mid, Color col, float size) { var k = Ult(Cracks, Ground(mid), 1.5f, size * 0.3f, size); k.col = col; k.aspect = 0.34f; k.pop = 0.16f; k.fadeOut = 0.55f; k.bias = 0.05f; Add(k); }
        void Boom(Vector3 mid, Color col, float delay, float k = 1f)
        {
            var w = Make(SoftB, mid, new Color(1f, 1f, 1f, 0.85f), 0.22f, 3f * k, 7.5f * k); w.delay = delay; w.fadeOut = 0.05f; w.bias = 0.9f; Add(w);
            var s = Make(SoftB, mid, new Color(col.r, col.g, col.b, 0.75f), 0.7f, 4f * k, 11f * k); s.delay = delay; s.fadeOut = 0.1f; s.bias = 0.2f; Add(s);
            for (int i = 0; i < 2; i++) { var r = Make(RingB, Ground(mid), Color.Lerp(col, Color.white, 0.45f), 0.55f, 1f, (i == 0 ? 11f : 7f) * k); r.aspect = 0.34f; r.delay = delay + 0.07f * i; r.fadeOut = 0.25f; r.bias = 0.1f; Add(r); }
        }

        /// <summary>The blow of an Ultimate, FinisherLead seconds after the call. feet: where each enemy it hits stands; h: how tall a fighter is.</summary>
        public void Finisher(List<Vector3> feet, float h, Element element, bool toRight)
        {
            if (feet.Count == 0) return; var mid = Vector3.zero; foreach (var f in feet) mid += f; mid /= feet.Count; float reach = 0f; foreach (var f in feet) reach = Mathf.Max(reach, (f - mid).magnitude); float span = 2f * reach + 3f; float way = toRight ? 1f : -1f; const float T = FinisherLead; var col = ElementInfo.Color(element); var chest = mid + Up(0.55f * h);
            Clip(element.ToString().ToLowerInvariant() + "_ult", 1f);
            switch (element)
            {
                case Element.Ember:
                    Shake(mid, new Color(1f, 0.50f, 0.12f, 1f), span * 1.35f); Boom(chest, new Color(1f, 0.45f, 0.10f), T);
                    foreach (var f in feet)
                        for (int i = 0; i < 3; i++)
                        {
                            var g = Ground(f, 0f) + new Vector3((i - 1) * 1.0f, 0f, i == 1 ? -0.3f : 0.2f); float tall = (i == 1 ? 2.35f : 1.65f) * h, wide = (i == 1 ? 1.05f : 0.75f) * h, at = T + 0.05f * i;
                            var p = Rooted(Pillar, g, 0.30f, wide, tall, at); p.fadeOut = 0.8f; Add(p);
                            for (int q = 1; q < 5; q++) { var r = Rooted(Pillar, g, 0.20f, wide * (1f - 0.09f * q), tall * (1.08f - 0.11f * q), at + 0.05f + 0.13f * q); r.pop = 0f; r.size0 = r.size1 * 0.94f; r.fadeIn = 0.3f; r.fadeOut = 0.55f; r.flip = q % 2 == 0; Add(r); }
                        }
                    for (int i = 0; i < 26; i++) { var p = Cut(i % 3 == 0 ? Shape.FlameA : Shape.FlameB, mid + new Vector3(R(-0.5f, 0.5f) * span, R(0f, 0.6f) * h, 0f), R(0.4f, 0.8f), 0.3f * h, R(0.15f, 0.3f) * h); p.frames = 2; p.vel = new Vector3(R(-1.5f, 1.5f), R(3f, 8f), 0f); p.drag = 1.5f; p.delay = T + R(0f, 0.35f); p.fadeOut = 0.5f; Add(p); }
                    for (int i = 0; i < 9; i++) { var s = Cut(Shape.Smoke, mid + new Vector3(R(-0.45f, 0.45f) * span, R(0.3f, 1f) * h, 0f), R(0.9f, 1.3f), 0.5f * h, R(0.9f, 1.3f) * h, 0.6f); s.vel = Up(R(1.5f, 3f)); s.rot = R(0f, 6f); s.spin = R(-0.8f, 0.8f); s.fadeIn = 0.3f; s.fadeOut = 0.4f; s.delay = T + 0.35f + R(0f, 0.3f); s.bias = 0.3f; Add(s); }
                    for (int i = 0; i < 30; i++) { var p = Make(GlowB, mid + new Vector3(R(-0.5f, 0.5f) * span, 0.3f, 0f), new Color(1f, R(0.5f, 0.9f), 0.2f, 1f), R(0.6f, 1.2f), 0.16f, 0.06f); p.vel = new Vector3(R(-3f, 3f), R(6f, 13f), 0f); p.stretch = 0.03f; p.gravity = 7f; p.drag = 0.8f; p.delay = T + R(0f, 0.3f); p.bias = 0.9f; Add(p); }
                    break;
                case Element.Tide:
                {
                    // it rises behind the heroes' side, runs over them and breaks
                    float run = span * 0.5f + 3.2f; var from = Ground(mid, -0.1f) - new Vector3(run, 0f, 0f) * way;
                    for (int i = 0; i < 2; i++) { var w = Ult(WavePic, from + new Vector3(0f, 0f, i == 0 ? 0.6f : -0.5f), 0.78f, 0.8f * h, (i == 0 ? 2.5f : 1.9f) * h, i == 0 ? 0.9f : 1f); w.foot = true; w.pop = 0.42f; w.vel = new Vector3((run + 1.2f) / 0.62f * way, 0f, 0f); w.flip = !toRight; w.fadeOut = 0.78f; w.delay = 0.05f * i; Add(w); }
                    Boom(chest, new Color(0.25f, 0.75f, 1f), T + 0.04f);
                    foreach (var f in feet) { var s = Rooted(Splash, Ground(f, 0f), 0.62f, 1.5f * h, 1.95f * h, T + 0.08f); Add(s); var o = Cut(Shape.Foam, Ground(f, 0.1f), 0.9f, 0.8f * h, 2.2f * h); o.aspect = 0.34f; o.delay = T + 0.1f; o.fadeOut = 0.35f; o.bias = 0.1f; Add(o); }
                    for (int i = 0; i < 44; i++) { var p = Cut(Shape.Drop, mid + new Vector3(R(-0.5f, 0.5f) * span, R(0.2f, 1.2f) * h, 0f), R(0.7f, 1.2f), R(0.25f, 0.55f), 0.2f); p.vel = new Vector3(R(-3f, 5f) * way, R(4f, 12f), 0f); p.gravity = 17f; p.along = true; p.fadeOut = 0.8f; p.delay = T + R(0f, 0.25f); p.bias = 0.9f; Add(p); }
                    break;
                }
                case Element.Verdant:
                    Shake(mid, new Color(0.55f, 1f, 0.35f, 0.9f), span * 1.25f); Boom(chest, new Color(0.45f, 1f, 0.35f), T, 0.9f);
                    foreach (var f in feet)
                        for (int i = 0; i < 4; i++) { float x = (i - 1.5f) / 1.5f; var p = Rooted(Thorn, Ground(f, -0.1f) + new Vector3(x * 0.50f * h, 0f, 0f), 1.05f, 1.75f * h, (2.05f - 0.55f * Mathf.Abs(x)) * h * R(0.9f, 1.1f), T - 0.05f + 0.03f * i); p.flip = x < 0f; p.rot = -x * 0.35f; p.pop = 0.13f; p.fadeOut = 0.75f; Add(p); }
                    { var b = Ult(GreatBloom, mid + Up(1.05f * h), 1.0f, 0.2f * h, 2.1f * h); b.pop = 0.4f; b.delay = T + 0.20f; b.spin = 0.7f; b.fadeOut = 0.6f; b.bias = 0.9f; Add(b); }
                    for (int i = 0; i < 34; i++) { int n = i % 3; var p = n == 0 ? Pic(Petal, chest, 1f, 0.22f * h, 0.14f * h) : Cut(n == 1 ? Shape.LeafA : Shape.LeafB, chest, 1f, 0.26f * h, 0.16f * h); p.life = R(0.9f, 1.4f); p.vel = new Vector3(R(-9f, 9f), R(1f, 9f), 0f); p.drag = 2f; p.gravity = 2.5f; p.rot = R(0f, 6f); p.spin = R(-7f, 7f); p.delay = T + (i < 14 ? 0f : 0.28f); p.fadeOut = 0.65f; Add(p); }
                    break;
                case Element.Solar:
                    // a thin line of light picks the spot, then the sun comes down it
                    { var a = Ult(Shaft, Ground(mid, 0f), T + 0.08f, 7f * h, 7f * h, 0.9f); a.foot = true; a.wide = 0.35f * h; a.fadeIn = 0.3f; a.fadeOut = 0.8f; Add(a); }
                    { var r = Pic(GoldRing, Ground(mid), 1.5f, span * 0.3f, span * 1.1f); r.aspect = 0.34f; r.pop = 0.2f; r.fadeOut = 0.6f; r.bias = 0.05f; Add(r); }
                    Boom(chest, new Color(1f, 0.80f, 0.30f), T, 1.1f);
                    for (int i = 0; i < 2; i++) { var b = Ult(Shaft, Ground(mid, 0f), i == 0 ? 0.85f : 0.55f, 7f * h, 7f * h, i == 0 ? 0.95f : 1f); b.foot = true; b.wide = span * (i == 0 ? 1.5f : 0.75f); b.delay = T; b.fadeOut = 0.35f; b.bias = 0.9f; Add(b); }
                    { var s = Ult((int)Emblem.Sun, mid + Up(1.25f * h), 1.05f, 0.4f * h, 2.5f * h, 0.95f); s.pop = 0.3f; s.delay = T; s.spin = 1.2f; s.fadeOut = 0.5f; s.bias = 1f; Add(s); }
                    for (int i = 0; i < 24; i++) { var m = Cut(Shape.Sun, Ground(mid, 0.3f) + new Vector3(R(-0.5f, 0.5f) * span, 0f, 0f), R(0.7f, 1.3f), R(0.15f, 0.28f) * h, 0.1f); m.vel = new Vector3(R(-2f, 2f), R(3f, 9f), 0f); m.drag = 1.2f; m.spin = R(-4f, 4f); m.delay = T + R(0f, 0.35f); m.fadeOut = 0.5f; Add(m); }
                    break;
                default:
                    // the web comes in from wide, draws tight on them and snaps
                    for (int i = 0; i < 2; i++) { var w = Ult(Web, chest, T + 0.05f, span * (i == 0 ? 2.6f : 1.9f), span * (i == 0 ? 0.55f : 0.40f)); w.spin = i == 0 ? 3.5f : -4.5f; w.fadeIn = 0.35f; w.fadeOut = 0.92f; w.bias = 0.9f; Add(w); }
                    Boom(chest, new Color(0.55f, 0.20f, 1f), T + 0.04f);
                    { var l = Ult((int)Emblem.Loom, chest, 0.75f, span * 0.35f, span * 1.05f); l.delay = T + 0.04f; l.spin = -1.6f; l.pop = 0.35f; l.fadeOut = 0.35f; l.bias = 0.9f; Add(l); }
                    for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15f + R(-0.1f, 0.1f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0f); var n = Cut(Shape.Needle, chest, R(0.35f, 0.6f), R(0.5f, 0.95f) * h, 0.2f * h); n.vel = d * R(10f, 19f); n.drag = 3f; n.along = true; n.delay = T + 0.05f; n.fadeOut = 0.45f; Add(n); }
                    for (int i = 0; i < 16; i++) { var s = Pic(Shard, chest, R(0.8f, 1.3f), R(0.2f, 0.35f) * h, 0.1f * h); s.col = new Color(0.78f, 0.55f, 1f, 1f); s.vel = new Vector3(R(-7f, 7f), R(0f, 8f), 0f); s.gravity = 6f; s.drag = 1.4f; s.rot = R(0f, 6f); s.spin = R(-6f, 6f); s.delay = T + 0.06f; s.fadeOut = 0.5f; Add(s); }
                    break;
            }
        }

        /// <summary>An Ultimate for allies: his emblem lies lit under the whole team and light lifts round each of them.</summary>
        public void Blessing(List<Vector3> feet, float h, Emblem kind, Element element)
        {
            if (feet.Count == 0) return; var mid = Vector3.zero; foreach (var f in feet) mid += f; mid /= feet.Count; float reach = 0f; foreach (var f in feet) reach = Mathf.Max(reach, (f - mid).magnitude); var col = ElementInfo.Color(element); var soft = Color.Lerp(col, Color.white, 0.35f); float size = 2f * reach + 3.5f;
            Clip("bless_ult", 0.9f);
            var e = Ult((int)(kind == Emblem.Cards ? Emblem.FireWreath : kind), Ground(mid, 0.06f), 1.9f, size * 0.25f, size, 1f, true); e.aspect = 0.36f; e.pop = 0.28f; e.fadeOut = 0.7f; Add(e);
            var r = Make(RingB, Ground(mid), soft, 0.8f, size * 0.3f, size * 1.25f); r.aspect = 0.36f; r.delay = 0.15f; r.fadeOut = 0.4f; r.bias = 0.05f; Add(r);
            for (int i = 0; i < feet.Count; i++)
            {
                float at = 0.18f + 0.07f * i; var s = Ult(Shaft, Ground(feet[i], 0f), 1.1f, 0.6f * h, 2.5f * h, 0.8f, true); s.col = new Color(soft.r, soft.g, soft.b, 0.85f); s.foot = true; s.wide = 1.35f * h; s.pop = 0.3f; s.delay = at; s.fadeOut = 0.45f; Add(s); s.batch = UltFront; s.col.a = 0.22f; s.bias = 0.4f; Add(s);
                for (int q = 0; q < 7; q++) { var p = Pic(q % 2 == 0 ? Petal : Twinkle, Ground(feet[i], 0.1f) + new Vector3(R(-0.5f, 0.5f) * h, R(0f, 0.3f) * h, 0f), R(0.9f, 1.4f), 0.14f * h, 0.07f * h); if (q % 2 == 1) p.col = Color.Lerp(col, Color.white, 0.6f); p.vel = Up(R(1.6f, 3.4f)); p.drag = 0.7f; p.rot = R(0f, 6f); p.spin = R(-3f, 3f); p.delay = at + R(0f, 0.5f); p.fadeIn = 0.2f; p.fadeOut = 0.55f; p.bias = 0.8f; Add(p); }
            }
        }
    }
}
