using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// A hit and a shot of its own for every element (Kyle, 1 Jan: every hit was one burst in another colour). Ember burns, Tide
    /// splashes, Verdant claws and scatters leaves, Solar bursts like a carved sun under a lance of light, Arcane pulls threads
    /// tight until they snap. The shapes are one sheet, tex_fx_elements (Tools/art/stage3d/elements.py), drawn in one batch.
    /// </summary>
    public partial class StageFx
    {
        const int ElemB = 4;
        enum Shape { FlameA, FlameB, FlameC, Smoke, Crown, Drop, Wave, Foam, Claw, LeafA, LeafB, Swing, Sun, Lance, Threads, Needle }

        static P Cut(Shape s, Vector3 pos, float life, float s0, float s1, float alpha = 1f)
        {
            var p = Make(ElemB, pos, new Color(1f, 1f, 1f, alpha), life, s0, s1); p.cell = (int)s; p.frames = 1; p.bias = 0.7f; return p;
        }

        Vector3 Round(float flat = 1f, float lift = 0f) { float a = R(0f, Mathf.PI * 2f); return new Vector3(Mathf.Cos(a), Mathf.Sin(a) * flat + lift, R(-0.25f, 0.25f)); }

        /// <summary>The short flash under every hit, so a blow still reads in the first frame.</summary>
        void Flash(Vector3 pos, Color col, float k)
        {
            var halo = Make(SoftB, pos, new Color(col.r, col.g, col.b, 0.62f), 0.24f * k, 1.4f * k, 3.0f * k); halo.fadeOut = 0.15f; halo.bias = 0.5f; Add(halo);
            var core = Make(GlowB, pos, Color.white, 0.10f * k, 1.15f * k, 0.5f * k); core.fadeOut = 0.3f; core.bias = 0.9f; Add(core);
        }

        void Sparks(Vector3 pos, Color a, Color b, int n, float speed, float size, float gravity, float k)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Make(GlowB, pos, i % 2 == 0 ? a : b, R(0.24f, 0.46f) * k, size * k, size * 0.4f); p.vel = Round(0.8f, 0.25f).normalized * R(0.6f, 1f) * speed * k;
                p.stretch = 0.045f; p.gravity = gravity; p.drag = 3.2f; p.fadeOut = 0.5f; p.bias = 0.85f; Add(p);
            }
        }

        /// <summary>A melee swing: one quick arc of light between the two fighters, leaning the way he strikes.</summary>
        public void Swing(Vector3 pos, bool toRight, Color col, bool heavy)
        {
            var p = Cut(Shape.Swing, pos, heavy ? 0.24f : 0.18f, heavy ? 3.4f : 2.8f, heavy ? 4.8f : 3.9f); p.col = Color.Lerp(new Color(col.r, col.g, col.b, 1f), Color.white, 0.5f);
            p.rot = toRight ? -1.0f : 1.0f; p.spin = (toRight ? -1f : 1f) * 5f; p.fadeOut = 0.25f; p.bias = 0.9f; p.flip = !toRight; p.aspect = 1.25f; Add(p);
            var q = p; q.col = new Color(1f, 1f, 1f, 1f); q.size0 *= 0.94f; q.size1 *= 0.94f; q.aspect = 0.8f; q.life *= 0.8f; q.bias = 0.95f; Add(q);   // its bright edge
        }

        /// <summary>The hit, by element. feet: where the target stands (splashes and rings lie there). big: a crit or a weak spot.
        /// toRight: which way the blow goes; the claws curve into the target (Kyle, 1 Jan: they were the wrong way round).</summary>
        public void Impact(Vector3 pos, Vector3 feet, Element element, bool big, bool toRight)
        {
            Say(element, "_hit", big ? 1f : 0.8f);
            float way = toRight ? 1f : -1f;
            float k = big ? 1.4f : 1f; var col = ElementInfo.Color(element);
            switch (element)
            {
                case Element.Ember:
                {
                    Flash(pos, new Color(1f, 0.52f, 0.12f), k);
                    for (int i = 0; i < (big ? 9 : 6); i++)
                    {
                        float a = -0.95f + 1.9f * (i + 0.5f) / (big ? 9 : 6) + R(-0.12f, 0.12f); var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                        bool small = i % 2 == 1; var p = Cut(small ? Shape.FlameB : Shape.FlameA, pos + dir * R(0.3f, 0.6f) * k - Vector3.up * 0.3f, R(0.26f, 0.42f) * k, 0.35f * k, (small ? R(0.55f, 0.85f) : R(1.0f, 1.35f)) * k, 0.92f);
                        p.frames = small ? 2 : 3; p.vel = dir * (small ? R(6.5f, 9.5f) : R(4.0f, 6.0f)) * k; p.drag = 4f; p.gravity = -4f; p.rot = -a * 0.9f; p.fadeOut = 0.45f; p.delay = R(0f, 0.09f); p.bias = small ? 0.85f : 0.6f; Add(p);
                    }
                    var heart = Cut(Shape.FlameA, pos + Vector3.up * 0.2f, 0.30f * k, 0.8f * k, 2.0f * k); heart.frames = 3; heart.fadeOut = 0.5f; heart.vel = Vector3.up * 1.2f; heart.bias = 0.75f; Add(heart);
                    for (int i = 0; i < 3; i++) { var s = Cut(Shape.Smoke, pos + new Vector3(R(-0.5f, 0.5f), 0.5f, 0f) * k, R(0.6f, 0.85f), 0.5f * k, R(1.2f, 1.7f) * k, 0.55f); s.vel = new Vector3(R(-0.4f, 0.4f), R(1.3f, 2.0f), 0f); s.spin = R(-1f, 1f); s.rot = R(0f, 6f); s.fadeIn = 0.2f; s.fadeOut = 0.35f; s.delay = 0.14f + 0.05f * i; s.bias = 0.45f; Add(s); }
                    var heat = Make(SoftB, pos, new Color(1f, 0.45f, 0.08f, 0.5f), 0.45f * k, 1.2f * k, 3.6f * k); heat.fadeOut = 0.2f; heat.bias = 0.4f; Add(heat);
                    Sparks(pos, new Color(1f, 0.86f, 0.40f, 1f), new Color(1f, 0.48f, 0.12f, 1f), big ? 16 : 10, 9f, 0.17f, 5f, k);
                    break;
                }
                case Element.Tide:
                {
                    Flash(pos, new Color(0.35f, 0.85f, 1f), k);
                    var c = Cut(Shape.Crown, pos + Vector3.up * 0.15f * k, 0.38f * k, 0.8f * k, 2.8f * k); c.fadeOut = 0.45f; c.vel = Vector3.up * 0.8f; Add(c);
                    for (int i = 0; i < 2; i++) { var w = Cut(Shape.Wave, pos, 0.28f * k, 1.4f * k, 3.4f * k); w.rot = i == 0 ? 0.9f : -2.1f; w.spin = i == 0 ? -4f : -4f; w.fadeOut = 0.35f; w.delay = 0.04f * i; Add(w); }
                    for (int i = 0; i < (big ? 18 : 11); i++) { var d = Cut(Shape.Drop, pos, R(0.45f, 0.70f), R(0.30f, 0.50f) * k, 0.20f); d.vel = (Round(0.7f, 0.9f) * R(3.5f, 6.5f)) * k; d.gravity = 16f; d.drag = 0.6f; d.along = true; d.fadeOut = 0.75f; d.bias = 0.8f; Add(d); }
                    var foam = Cut(Shape.Foam, feet + Vector3.up * 0.12f, 0.55f * k, 0.8f * k, 3.4f * k, 0.9f); foam.aspect = 0.34f; foam.fadeOut = 0.3f; foam.delay = 0.05f; foam.bias = 0.15f; Add(foam);
                    break;
                }
                case Element.Verdant:
                {
                    Flash(pos, new Color(0.45f, 1f, 0.35f), k * 0.85f);
                    for (int i = 0; i < 3; i++) { var s = Cut(Shape.Claw, pos + new Vector3((-0.86f + 0.34f * i) * way, -0.34f + 0.24f * i, 0f) * k, 0.26f * k, 1.9f * k, 3.0f * k); s.rot = -0.85f * way; s.flip = toRight; s.fadeOut = 0.4f; s.delay = 0.035f * i; s.aspect = 1.1f; s.bias = 0.9f; Add(s); }
                    for (int i = 0; i < (big ? 14 : 9); i++) { var l = Cut(i % 2 == 0 ? Shape.LeafA : Shape.LeafB, pos, R(0.65f, 1.0f), R(0.45f, 0.72f) * k, R(0.38f, 0.5f)); l.vel = Round(0.8f, 0.45f) * R(3.0f, 5.6f) * k; l.drag = 2.6f; l.gravity = 2.2f; l.rot = R(0f, 6.28f); l.spin = R(-9f, 9f); l.fadeOut = 0.65f; l.delay = 0.03f; Add(l); }
                    Sparks(pos, new Color(0.80f, 1f, 0.45f, 1f), new Color(0.40f, 0.95f, 0.35f, 1f), big ? 9 : 5, 8f, 0.15f, 8f, k);
                    break;
                }
                case Element.Solar:
                {
                    Flash(pos, new Color(1f, 0.82f, 0.35f), k * 1.1f);
                    var up = Cut(Shape.Lance, pos + new Vector3(0f, 2.7f * k, 0f), 0.26f * k, 1.5f * k, 0.5f * k); up.rot = -Mathf.PI * 0.5f; up.wide = 5.6f * k; up.fadeOut = 0.35f; up.bias = 0.5f; Add(up);
                    var sun = Cut(Shape.Sun, pos, 0.42f * k, 0.9f * k, 3.5f * k); sun.spin = 1.1f; sun.fadeOut = 0.35f; Add(sun);
                    var sun2 = Cut(Shape.Sun, pos, 0.30f * k, 0.5f * k, 2.1f * k); sun2.rot = 0.2f; sun2.spin = -1.6f; sun2.fadeOut = 0.4f; sun2.bias = 0.8f; Add(sun2);
                    var ring = Make(RingB, feet + Vector3.up * 0.1f, new Color(1f, 0.85f, 0.42f, 0.95f), 0.40f * k, 0.8f, 3.8f * k); ring.aspect = 0.32f; ring.fadeOut = 0.3f; ring.bias = 0.15f; Add(ring);
                    for (int i = 0; i < (big ? 11 : 7); i++) { var m = Cut(Shape.Sun, pos, R(0.45f, 0.75f), R(0.40f, 0.66f) * k, 0.10f); m.vel = Round(0.8f, 0.5f) * R(2.2f, 4.2f) * k; m.drag = 2.4f; m.gravity = -0.8f; m.spin = R(-3f, 3f); m.fadeOut = 0.5f; m.bias = 0.85f; Add(m); }
                    break;
                }
                default:
                {
                    Flash(pos, new Color(0.62f, 0.32f, 1f), k);
                    // the threads draw in tight, hold a beat, then snap
                    var t = Cut(Shape.Threads, pos, 0.20f, 4.2f * k, 1.5f * k); t.spin = 2.2f; t.fadeIn = 0.1f; t.fadeOut = 0.85f; t.bias = 0.9f; Add(t);
                    var t2 = Cut(Shape.Threads, pos, 0.20f, 3.4f * k, 1.1f * k); t2.rot = 0.5f; t2.spin = -3f; t2.fadeOut = 0.85f; t2.bias = 0.85f; Add(t2);
                    for (int i = 0; i < (big ? 14 : 9); i++) { float a = i * Mathf.PI * 2f / (big ? 14 : 9) + R(-0.15f, 0.15f); var n = Cut(Shape.Needle, pos, R(0.26f, 0.40f) * k, R(0.7f, 1.05f) * k, 0.3f); n.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(7f, 11f) * k; n.drag = 4.5f; n.along = true; n.fadeOut = 0.5f; n.delay = 0.17f; Add(n); }
                    var ring = Make(RingB, pos, new Color(0.76f, 0.52f, 1f, 0.95f), 0.30f * k, 0.4f, 3.2f * k); ring.fadeOut = 0.3f; ring.delay = 0.17f; ring.bias = 0.7f; Add(ring);
                    var halo = Make(SoftB, pos, new Color(0.50f, 0.18f, 1f, 0.6f), 0.34f * k, 0.8f * k, 3.0f * k); halo.delay = 0.15f; halo.fadeOut = 0.2f; halo.bias = 0.45f; Add(halo);
                    break;
                }
            }
            if (big)
            {
                for (int i = 0; i < 2; i++) { var g = Make(GlowB, pos, Color.white, 0.16f, 0.34f, 0.10f); g.wide = i == 0 ? 4.2f : 2.6f; g.rot = (i == 0 ? 0.35f : 0.35f + Mathf.PI * 0.5f) * way; g.fadeOut = 0.3f; g.bias = 0.95f; Add(g); }   // a glint, not a cartoon star
                var ring = Make(RingB, pos, Color.Lerp(new Color(col.r, col.g, col.b, 0.9f), Color.white, 0.35f), 0.38f, 0.4f, 4.4f); ring.fadeIn = 0.15f; ring.fadeOut = 0.35f; ring.bias = 0.55f; Add(ring);
            }
        }

        /// <summary>Burn or poison biting at the start of a turn: a small flare on him, nothing flies.</summary>
        public void Bite(Vector3 pos, Element element)
        {
            var col = ElementInfo.Color(element); Flash(pos, col, 0.6f);
            if (element == Element.Ember) for (int i = 0; i < 4; i++) { var p = Cut(i % 2 == 0 ? Shape.FlameA : Shape.FlameB, pos + new Vector3(R(-0.5f, 0.5f), R(-0.6f, 0.2f), 0f), R(0.3f, 0.5f), 0.35f, R(0.6f, 0.9f)); p.frames = 2; p.vel = Vector3.up * R(0.8f, 1.8f); p.delay = 0.05f * i; p.fadeOut = 0.5f; Add(p); }
            else for (int i = 0; i < 6; i++) { var p = Make(SoftB, pos + new Vector3(R(-0.5f, 0.5f), R(-0.6f, 0.3f), 0f), new Color(col.r, col.g, col.b, 0.8f), R(0.4f, 0.7f), 0.28f, 0.12f); p.vel = Vector3.up * R(0.6f, 1.5f); p.delay = 0.04f * i; p.fadeIn = 0.2f; p.bias = 0.7f; Add(p); }
        }

        [AutoStaticsCleanup] static readonly System.Collections.Generic.Dictionary<string, AudioClip> sounds = new System.Collections.Generic.Dictionary<string, AudioClip>();
        float lastSaid; string lastKey;
        /// <summary>The element's own sound (Resources/Audio/Elements, made by Tools/art/stage3d/element_sounds.py), a little different each time.</summary>
        void Say(Element element, string what, float volume)
        {
            string key = element.ToString().ToLowerInvariant() + what; float now = Time.unscaledTime; if (key == lastKey && now - lastSaid < 0.07f) return; lastKey = key; lastSaid = now; Clip(key, volume);
        }
        void Clip(string key, float volume)
        {
            AudioClip c; if (!sounds.TryGetValue(key, out c)) { c = Resources.Load<AudioClip>("Audio/Elements/" + key); sounds[key] = c; }
            if (c != null && AudioManager.I != null) AudioManager.I.PlayClip(c, volume, R(0.95f, 1.06f));
        }

        /// <summary>A ranged shot, by element, from one fighter to the other.</summary>
        public void Bolt(Vector3 from, Vector3 to, Element element, float seconds)
        {
            var b = new Shot { from = from, to = to, col = ElementInfo.Color(element), seconds = Mathf.Max(0.02f, seconds), element = (int)element }; bolts.Add(b); Say(element, "_shot", 0.7f);
            var puff = Make(SoftB, from, new Color(b.col.r, b.col.g, b.col.b, 0.7f), 0.2f, 0.6f, 1.8f); puff.bias = 0.6f; Add(puff);
        }

        /// <summary>One step of a shot: k is how far it has come (0 to 1). Returns false for a plain one.</summary>
        bool Fly(Shot b, float k, float dt)
        {
            if (b.element < 0) return false;
            var d = b.to - b.from; float dist = d.magnitude; var dir = dist > 0.001f ? d / dist : Vector3.right; var head = Vector3.Lerp(b.from, b.to, k); var el = (Element)b.element;
            if (el == Element.Ember || el == Element.Verdant) head += Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.45f;   // thrown, so it arcs a little
            b.emit += dist * Mathf.Min(dt, b.seconds) / b.seconds; float gap = el == Element.Solar ? 0.6f : el == Element.Ember ? 0.24f : 0.42f; bool side = false;
            while (b.emit > gap && k < 1f)
            {
                b.emit -= gap; side = !side;
                switch (el)
                {
                    case Element.Ember: { var f = Cut(Shape.FlameA, head + Round() * 0.12f, R(0.16f, 0.30f), R(0.8f, 1.15f), 0.3f); f.frames = 3; f.vel = Vector3.up * R(0.6f, 1.6f); f.rot = R(-0.5f, 0.5f); f.bias = 0.5f; Add(f); var s = Cut(Shape.Smoke, head, 0.45f, 0.35f, 0.8f, side ? 0.35f : 0f); s.vel = Vector3.up * 0.8f; s.rot = R(0f, 6f); s.delay = 0.08f; s.bias = 0.35f; Add(s); break; }
                    case Element.Tide: for (int i = 0; i < 2; i++) { var w = Cut(Shape.Drop, head, R(0.28f, 0.45f), R(0.25f, 0.42f), 0.15f); w.vel = dir * R(0f, 3f) + Round(0.8f, 0.4f) * R(1f, 2.4f); w.gravity = 11f; w.along = true; w.bias = 0.5f; Add(w); } break;
                    case Element.Verdant: { var l = Cut(side ? Shape.LeafA : Shape.LeafB, head + Round() * 0.2f, R(0.35f, 0.6f), 0.5f, 0.3f); l.vel = Round() * 0.9f; l.gravity = 1.5f; l.spin = R(-8f, 8f); l.rot = R(0f, 6f); l.bias = 0.45f; Add(l); break; }
                    case Element.Solar: { var m = Cut(Shape.Sun, head, R(0.25f, 0.4f), 0.55f, 0.12f); m.vel = Round() * 0.7f; m.spin = 3f; m.bias = 0.5f; Add(m); break; }
                    default: { var m = Make(SoftB, head, new Color(0.56f, 0.24f, 1f, 0.55f), 0.26f, 0.6f, 0.2f); m.bias = 0.4f; Add(m); break; }
                }
            }
            if (k >= 1f) return true;
            float ang = Mathf.PI * 2f * k * 2.2f;
            var halo = Make(SoftB, head, new Color(b.col.r, b.col.g, b.col.b, 0.6f), 1f, 1.5f, 1.5f); halo.fadeOut = 1f; halo.bias = 0.5f; halo.oneFrame = true; Add(halo);
            switch (el)
            {
                case Element.Ember: One(Cut((Shape)((int)(b.age * 24f) % 3), head, 1f, 1.5f, 1.5f), dir, -Mathf.PI * 0.5f * -1f); break;    // the flame's tip trails behind
                case Element.Tide: { var w = Cut(Shape.Wave, head, 1f, 1.9f, 1.9f); One(w, dir, -Mathf.PI * 0.5f); var q = Cut(Shape.Drop, head - dir * 0.15f, 1f, 1.1f, 1.1f); One(q, dir, 0f); break; }
                case Element.Verdant: { var glow = Make(GlowB, head - dir * 0.7f, new Color(0.78f, 1f, 0.45f, 0.85f), 1f, 0.34f, 0.34f); glow.vel = dir * 0.0001f; glow.stretch = -1.7f; glow.fadeOut = 1f; glow.oneFrame = true; glow.bias = 0.5f; Add(glow); } for (int i = 0; i < 3; i++) { float a = ang * 1.6f + i * 2.094f; var l = Cut(i == 1 ? Shape.LeafB : Shape.LeafA, head + new Vector3(0f, Mathf.Sin(a) * 0.34f, 0f) - dir * (0.22f * i), 1f, 1.15f, 1.15f); One(l, dir, 0.5f * Mathf.Cos(a)); } break;
                case Element.Solar: { var l = Cut(Shape.Lance, head - dir * 1.1f, 1f, 0.95f, 0.95f); l.wide = 3.4f; One(l, dir, 0f); break; }
                default:
                {
                    var n = Cut(Shape.Needle, head, 1f, 0.9f, 0.9f); n.wide = 1.7f; One(n, dir, 0f);
                    // two threads wound round its path
                    for (int s = 0; s < 2; s++) { Vector3 last = Vector3.zero; for (int i = 0; i < 8; i++) { float u = Mathf.Max(0f, k - i * 0.045f); var q = Vector3.Lerp(b.from, b.to, u) + Vector3.up * Mathf.Sin(u * 22f + s * Mathf.PI) * 0.30f; if (i > 0 && (q - last).sqrMagnitude > 0.0001f) { var m = Make(GlowB, (q + last) * 0.5f, new Color(0.82f, 0.62f, 1f, 0.9f - 0.1f * i), 1f, 0.10f, 0.10f); m.vel = (last - q).normalized * 0.0001f; m.stretch = -(last - q).magnitude; m.fadeOut = 1f; m.oneFrame = true; m.bias = 0.55f; Add(m); } last = q; } }
                    break;
                }
            }
            return true;
        }

        /// <summary>Lives one frame, pointing along dir (plus turn).</summary>
        void One(P p, Vector3 dir, float turn) { p.fadeOut = 1f; p.oneFrame = true; p.along = true; p.vel = dir * 0.0001f; p.rot = turn; p.bias = 0.65f; Add(p); }
    }
}
