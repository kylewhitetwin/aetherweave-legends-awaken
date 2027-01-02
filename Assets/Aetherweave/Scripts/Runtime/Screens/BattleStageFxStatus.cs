using UnityEngine;

namespace Aetherweave
{
    /// <summary>What a fighter is under right now, as it shows on him. Set every frame from what the player has seen land.</summary>
    public class Aura
    {
        public bool shield, ward, seal, stun, poison, up, down, regrow, taunt, counter, kiss, mark, thorns, rage, shelled, raised, scent; public int burn, glow;
        /// <summary>The top of his head from his feet, in metres, in the pose he holds now (the stars circle it). Zero: a guess from his height.</summary>
        public Vector2 head;
        internal readonly float[] k = new float[17], next = new float[17]; internal float t; internal bool started, flick;
    }

    /// <summary>
    /// Shields, heals, buffs and statuses on the fighter himself (Kyle, 1 Jan: they were a word and a dot). Each has a moment when it
    /// lands and, while it lasts, a quiet sign: a woven shield round him, flames on him, stars round his head, his arms bound by
    /// thread, a feather at his shoulder. Same sheet and same draw call as the element hits (Tools/art/stage3d/elements.py).
    /// feet: where he stands (with his hover); h: how tall he is.
    /// </summary>
    public partial class StageFx
    {
        const int Shell = 16, Shard = 17, ArrowUp = 18, ArrowDown = 19, Flower = 20, Petal = 21, Twinkle = 22, Bubble = 23, Star = 24, Knot = 25, Band = 26, Feather = 27, LeafRing = 28, GoldRing = 29, WineRing = 30, Crackle = 31;

        static P Pic(int cell, Vector3 pos, float life, float s0, float s1, float alpha = 1f) { return Cut((Shape)cell, pos, life, s0, s1, alpha); }
        static Vector3 Up(float y) { return new Vector3(0f, y, 0f); }
        void Floor(int cell, Vector3 feet, float s0, float s1, float life, float alpha) { var p = Pic(cell, new Vector3(feet.x, 0.08f, feet.z), life, s0, s1, alpha); p.aspect = 0.34f; p.fadeIn = 0.1f; p.fadeOut = 0.5f; p.bias = 0.1f; Add(p); }
        void Glow(Vector3 pos, Color c, float life, float s0, float s1) { var p = Make(SoftB, pos, c, life, s0, s1); p.fadeIn = 0.15f; p.fadeOut = 0.3f; p.bias = 0.3f; Add(p); }
        void Twinkles(Vector3 feet, float h, Color c, int n, float from, float to)
        {
            for (int i = 0; i < n; i++) { var p = Pic(Twinkle, feet + new Vector3(R(-0.42f, 0.42f) * h, R(0.1f, 0.95f) * h, 0f), R(0.3f, 0.55f), R(0.3f, 0.55f), 0.1f); p.col = c; p.vel = Up(R(0.3f, 1f)); p.delay = R(from, to); p.fadeIn = 0.25f; p.fadeOut = 0.5f; p.bias = 0.9f; Add(p); }
        }

        readonly System.Collections.Generic.Dictionary<string, float> heard = new System.Collections.Generic.Dictionary<string, float>();
        /// <summary>True when this sound hasn't just played: a shield on the whole team is one sound, not five.</summary>
        public bool Once(string key) { float at, now = Time.unscaledTime; if (heard.TryGetValue(key, out at) && now - at < 0.4f) return false; heard[key] = now; return true; }
        /// <summary>One of the battle's own clips (Resources/Audio/Elements), at most once in that time.</summary>
        public void Hear(string key, float volume) { if (!(key == lastKey && Time.unscaledTime - lastSaid < 0.4f) && Once(key)) Clip(key, volume); }

        // ------------------------------------------------------------------ the moment it lands
        public void Cleansed(Vector3 feet, float h) { Glow(feet + Up(0.5f * h), new Color(0.95f, 1f, 0.9f, 0.45f), 0.5f, 0.7f * h, 1.4f * h); Twinkles(feet, h, Color.white, 9, 0f, 0.4f); }
        public void Healed(Vector3 feet, float h)
        {
            Floor(LeafRing, feet, 0.5f * h, 1.35f * h, 0.9f, 1f); Glow(feet + Up(0.5f * h), new Color(0.35f, 1f, 0.62f, 0.42f), 0.8f, 0.9f * h, 1.5f * h);
            for (int i = 0; i < 5; i++) { var p = Pic(Flower, feet + new Vector3((i - 2) * 0.19f * h, (i % 2 == 0 ? 0.16f : 0.05f) * h, 0f), R(0.7f, 0.95f), 0.05f, (i % 2 == 0 ? 0.27f : 0.20f) * h); p.vel = Up(R(0.7f, 1.3f)); p.drag = 0.8f; p.rot = R(-0.6f, 0.6f); p.spin = R(-1.6f, 1.6f); p.delay = 0.05f * i; p.fadeOut = 0.6f; p.bias = 0.8f; Add(p); }
            for (int i = 0; i < 8; i++) { var p = Pic(Petal, feet + new Vector3(R(-0.42f, 0.42f) * h, R(0f, 0.25f) * h, 0f), R(0.7f, 1.1f), 0.13f * h, 0.07f * h); p.vel = new Vector3(R(-0.5f, 0.5f), R(1.8f, 3.2f), 0f); p.drag = 1.1f; p.rot = R(0f, 6.28f); p.spin = R(-5f, 5f); p.delay = R(0f, 0.3f); p.fadeIn = 0.15f; p.fadeOut = 0.55f; p.bias = 0.75f; Add(p); }
            Twinkles(feet, h, new Color(0.88f, 1f, 0.80f, 1f), 6, 0.15f, 0.55f);
        }

        public void ShieldUp(Vector3 feet, float h)
        {
            var c = feet + Up(0.52f * h);
            // threads fly in from all round and close into the cloth
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f + R(-0.1f, 0.1f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Pic(Shard, c + d * h * 1.1f, 0.24f, 0.30f * h, 0.42f * h); p.vel = d * -h * 2.4f; p.rot = a + Mathf.PI * 0.5f; p.fadeIn = 0.3f; p.fadeOut = 0.75f; p.delay = R(0f, 0.06f); p.bias = 0.8f; Add(p); }
            var s = Pic(Shell, c, 0.34f, 1.65f * h, 1.14f * h); s.fadeIn = 0.35f; s.fadeOut = 0.55f; s.delay = 0.08f; s.bias = 0.85f; Add(s);
            Glow(c, new Color(0.45f, 0.78f, 1f, 0.55f), 0.45f, 0.8f * h, 1.7f * h); Floor(Shell, feet, 0.5f * h, 1.5f * h, 0.5f, 0.8f); Twinkles(feet, h, new Color(0.88f, 0.97f, 1f, 1f), 5, 0.2f, 0.4f);
        }

        public void ShieldBreak(Vector3 feet, float h)
        {
            var c = feet + Up(0.52f * h);
            var s = Pic(Shell, c, 0.22f, 1.14f * h, 1.5f * h); s.fadeOut = 0.1f; s.bias = 0.85f; Add(s); Glow(c, new Color(0.7f, 0.9f, 1f, 0.6f), 0.25f, 1.0f * h, 1.6f * h);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f + R(-0.15f, 0.15f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Pic(Shard, c + d * h * 0.52f, R(0.5f, 0.8f), R(0.20f, 0.34f) * h, 0.10f * h); p.vel = d * R(2.5f, 5f) + Up(1.2f); p.gravity = 7f; p.drag = 1.5f; p.rot = a + Mathf.PI * 0.5f; p.spin = R(-7f, 7f); p.fadeOut = 0.45f; p.bias = 0.8f; Add(p); }
        }

        /// <summary>A stat goes up (gold, rising) or down (wine red, sinking).</summary>
        public void Raised(Vector3 feet, float h, bool up)
        {
            var col = up ? new Color(1f, 0.80f, 0.30f, 0.45f) : new Color(0.85f, 0.12f, 0.32f, 0.45f);
            if (up) Floor(GoldRing, feet, 0.4f * h, 1.45f * h, 0.75f, 1f); else Floor(WineRing, feet, 1.5f * h, 0.7f * h, 0.75f, 1f);
            Glow(feet + Up((up ? 0.35f : 0.65f) * h), col, 0.6f, 0.8f * h, 1.4f * h);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.42f * h; bool mid = i == 1; var p = Pic(up ? ArrowUp : ArrowDown, feet + new Vector3(x, (up ? (mid ? 0.30f : 0.12f) : (mid ? 0.98f : 0.84f)) * h, 0f), 0.9f, (mid ? 0.44f : 0.32f) * h, (mid ? 0.58f : 0.42f) * h);
                p.vel = Up((up ? 2.9f : -2.5f)); p.drag = 1.6f; p.delay = mid ? 0f : 0.09f; p.fadeIn = 0.18f; p.fadeOut = 0.55f; p.bias = 0.9f; Add(p);
            }
            for (int i = 0; i < 8; i++) { var p = Make(GlowB, feet + new Vector3(R(-0.42f, 0.42f) * h, (up ? R(0f, 0.3f) : R(0.7f, 1f)) * h, 0f), up ? new Color(1f, 0.90f, 0.52f, 0.95f) : new Color(1f, 0.36f, 0.46f, 0.9f), R(0.4f, 0.65f), 0.10f, 0.06f); p.vel = Up(up ? R(2.5f, 4.5f) : -R(2f, 3.4f)); p.stretch = 0.10f; p.delay = R(0f, 0.2f); p.fadeIn = 0.2f; p.bias = 0.7f; Add(p); }
        }

        public void Lit(Vector3 feet, float h) { Glow(feet + Up(0.3f * h), new Color(1f, 0.45f, 0.08f, 0.55f), 0.5f, 0.7f * h, 1.4f * h); for (int i = 0; i < 9; i++) { var p = Flame(feet, h, R(0.45f, 0.7f), 1.35f); p.pos = feet + new Vector3((i - 4) * 0.09f * h, R(0f, 0.15f) * h, 0f); p.delay = 0.025f * Mathf.Abs(i - 4); Add(p); } }
        public void Poisoned(Vector3 feet, float h) { Glow(feet + Up(0.45f * h), new Color(0.45f, 0.85f, 0.15f, 0.45f), 0.6f, 0.6f * h, 1.4f * h); for (int i = 0; i < 10; i++) { var p = Bub(feet, h, 1.5f); p.vel += new Vector3(R(-1.6f, 1.6f), R(0.3f, 1.2f), 0f); p.drag = 1.5f; p.delay = R(0f, 0.18f); Add(p); } }

        public void Stunned(Vector3 feet, float h)
        {
            var c = feet + Up(0.66f * h); Flash(c, new Color(1f, 0.82f, 0.30f), 0.9f);
            for (int i = 0; i < 4; i++) { var z = Pic(Crackle, c + new Vector3(R(-0.2f, 0.2f) * h, (0.22f - 0.16f * i) * h, 0f), 0.22f, 0.5f * h, 0.85f * h); z.rot = R(-0.5f, 0.5f); z.delay = 0.05f * i; z.flip = i % 2 == 1; z.fadeOut = 0.5f; z.bias = 0.9f; Add(z); }
            for (int i = 0; i < 7; i++) { float a = Mathf.PI * (i + 0.5f) / 7f; var p = Pic(Star, feet + Up(0.9f * h), R(0.4f, 0.6f), 0.18f * h, 0.07f * h); p.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(2.6f, 4.2f); p.drag = 2.2f; p.spin = R(-6f, 6f); p.bias = 0.85f; Add(p); }
        }

        /// <summary>The seal comes down on him like a stamp and the threads close.</summary>
        public void Sealed(Vector3 feet, float h)
        {
            var c = feet + Up(0.44f * h); var s = Pic(Knot, c, 0.30f, 1.5f * h, 0.20f * h); s.rot = 1.2f; s.spin = -4f; s.fadeIn = 0.25f; s.fadeOut = 0.85f; s.bias = 0.95f; Add(s);
            for (int i = 0; i < 3; i++) { var b = Pic(Band, c + Up((0.20f - 0.18f * i) * h), 0.30f, 1.5f * h, 0.85f * h); b.delay = 0.14f + 0.05f * i; b.fadeIn = 0.2f; b.fadeOut = 0.5f; b.bias = 0.85f; Add(b); }
            var g = Make(SoftB, c, new Color(0.55f, 0.22f, 1f, 0.6f), 0.45f, 0.6f * h, 1.6f * h); g.delay = 0.22f; g.fadeOut = 0.15f; g.bias = 0.4f; Add(g);
            var r = Make(RingB, c, new Color(0.80f, 0.58f, 1f, 0.95f), 0.32f, 0.3f * h, 1.4f * h); r.delay = 0.24f; r.fadeOut = 0.3f; r.bias = 0.8f; Add(r);
        }

        public void Warded(Vector3 feet, float h, float side)
        {
            for (int i = 0; i < 5; i++) { var p = Pic(Feather, feet + new Vector3((i - 2) * 0.20f * h, 0.50f * h, 0f), 0.6f, 0.45f * h, 0.66f * h); p.rot = -(i - 2) * 0.34f; p.vel = Up(0.8f); p.delay = 0.04f * Mathf.Abs(i - 2); p.fadeIn = 0.2f; p.fadeOut = 0.5f; p.bias = 0.8f; Add(p); }
            Glow(feet + Up(0.6f * h), new Color(0.20f, 0.95f, 0.75f, 0.4f), 0.5f, 0.7f * h, 1.4f * h); Twinkles(feet, h, new Color(0.75f, 1f, 0.92f, 1f), 5, 0.1f, 0.4f);
        }

        // ------------------------------------------------------------------ while it lasts
        P Flame(Vector3 feet, float h, float life, float k)
        {
            bool big = R(0f, 1f) < 0.55f; var p = Cut(big ? Shape.FlameA : Shape.FlameB, feet + new Vector3(R(-0.36f, 0.36f) * h, (R(0f, 1f) < 0.6f ? R(0.04f, 0.16f) : R(0.16f, 0.46f)) * h, 0f), life, 0.15f * h * k, (big ? 0.31f : 0.22f) * h * k, 0.95f);
            p.frames = big ? 3 : 2; p.vel = Up(R(0.7f, 1.3f) * k); p.rot = R(-0.15f, 0.15f); p.fadeIn = 0.15f; p.fadeOut = 0.5f; p.bias = 0.7f; return p;
        }
        P Bub(Vector3 feet, float h, float k) { var p = Pic(Bubble, feet + new Vector3(R(-0.36f, 0.36f) * h, R(0.05f, 0.6f) * h, 0f), R(0.7f, 1.1f), 0.05f * h * k, R(0.10f, 0.16f) * h * k, 0.95f); p.vel = new Vector3(R(-0.15f, 0.15f), R(0.45f, 0.9f), 0f); p.fadeIn = 0.1f; p.fadeOut = 0.82f; p.bias = 0.7f; return p; }
        void Keep(P p, float alpha) { p.col.a *= alpha; p.fadeOut = 1f; p.fadeIn = 0f; p.oneFrame = true; Add(p); }
        bool Every(Aura a, int i, float gap, float dt) { a.next[i] -= dt; if (a.next[i] > 0f) return false; a.next[i] = gap * R(0.8f, 1.2f); return true; }

        /// <summary>Call once a frame for each fighter, before Tick. side: +1 when his back is to the left (a hero), -1 for an enemy.</summary>
        public void Wear(Aura a, Vector3 feet, float h, float side, float dt)
        {
            if (!(a.shield || a.ward || a.seal || a.stun || a.poison || a.up || a.down || a.regrow || a.taunt || a.counter || a.kiss || a.mark || a.thorns || a.rage || a.shelled || a.raised || a.scent || a.glow > 0 || a.burn > 0)) { bool left = false; for (int i = 0; i < a.k.Length; i++) left |= a.k[i] > 0f; if (!left) return; }
            if (!a.started) { a.started = true; a.t = R(0f, 5f); } a.t += dt;
            Ease(a, 0, a.shield, dt); Ease(a, 1, a.ward, dt); Ease(a, 2, a.seal, dt); Ease(a, 3, a.stun, dt); Ease(a, 4, a.regrow, dt); Ease(a, 5, a.burn > 0, dt); Ease(a, 6, a.poison, dt);
            float s;
            if ((s = a.k[4]) > 0f) { var p = Pic(LeafRing, new Vector3(feet.x, 0.08f, feet.z), 1f, 1.05f * h, 1.05f * h); p.aspect = 0.34f; p.bias = 0.1f; Keep(p, s * (0.72f + 0.16f * Mathf.Sin(a.t * 2.4f))); }
            if ((s = a.k[5]) > 0f) { var p = Make(SoftB, feet + Up(0.22f * h), new Color(1f, 0.42f, 0.08f, 0.34f + 0.08f * Mathf.Sin(a.t * 13f)), 1f, 1.15f * h, 1.15f * h); p.aspect = 0.7f; p.bias = 0.2f; Keep(p, s); }
            if ((s = a.k[6]) > 0f) { var p = Make(SoftB, feet + Up(0.20f * h), new Color(0.42f, 0.78f, 0.12f, 0.34f), 1f, 1.15f * h, 1.15f * h); p.aspect = 0.5f; p.bias = 0.2f; Keep(p, s); }
            if ((s = a.k[2]) > 0f)
            {
                float beat = 1f + 0.05f * Mathf.Sin(a.t * 3.2f); var c = feet + Up(0.42f * h);
                for (int i = 0; i < 2; i++) { var b = Pic(Band, c + Up((i == 0 ? 0.13f : -0.10f) * h), 1f, 0.66f * h, 0.66f * h); b.rot = i == 0 ? 0.10f : -0.10f; b.bias = 0.55f; Keep(b, s * 0.85f); }
                var k = Pic(Knot, c, 1f, 0.23f * h * beat, 0.23f * h * beat); k.bias = 0.7f; Keep(k, s);
            }
            if ((s = a.k[0]) > 0f) { var p = Pic(Shell, feet + Up(0.52f * h), 1f, 1.14f * h, 1.14f * h); p.rot = Mathf.Sin(a.t * 0.5f) * 0.12f; p.bias = 0.9f; Keep(p, s * (0.80f + 0.12f * Mathf.Sin(a.t * 2f))); }
            if ((s = a.k[1]) > 0f) { var p = Pic(Feather, feet + new Vector3(-0.50f * side * h, (0.86f + 0.02f * Mathf.Sin(a.t * 2.1f)) * h, 0f), 1f, 0.50f * h, 0.50f * h); p.rot = (0.18f + 0.07f * Mathf.Sin(a.t * 1.6f)) * side; p.bias = 0.8f; Keep(p, s); }
            var top = a.head.y > 0f ? a.head : new Vector2(0f, 0.90f * h); WearMore(a, feet, h, side, top, dt); WearTricks(a, feet, h, side, top, dt);
            if ((s = a.k[3]) > 0f)
                for (int i = 0; i < 4; i++)
                {
                    float q = a.t * 3.1f + i * Mathf.PI * 0.5f, near = 0.5f - 0.5f * Mathf.Sin(q);   // 1 in front of his head, 0 behind it
                    var p = Pic(Star, feet + new Vector3(top.x + Mathf.Cos(q) * 0.27f * h, top.y + 0.065f * Mathf.Sin(q) * h, 0f), 1f, (0.13f + 0.06f * near) * h, 0f); p.size1 = p.size0; p.rot = a.t * 1.7f; p.bias = 0.5f + 0.4f * near; Keep(p, s * (0.55f + 0.45f * near));
                }
            if (a.burn > 0) { if (Every(a, 0, 0.12f / Mathf.Min(3, a.burn) + 0.03f, dt)) Add(Flame(feet, h, R(0.4f, 0.65f), 0.9f + 0.08f * a.burn)); if (Every(a, 1, 0.9f, dt)) { var p = Cut(Shape.Smoke, feet + new Vector3(R(-0.2f, 0.2f), 0.8f * h, 0f), 1f, 0.3f, 0.9f, 0.34f); p.vel = Up(0.9f); p.fadeIn = 0.3f; p.fadeOut = 0.4f; p.rot = R(0f, 6f); p.bias = 0.3f; Add(p); } }
            if (a.poison && Every(a, 2, 0.24f, dt)) Add(Bub(feet, h, 1f));
            if (a.stun && Every(a, 3, 0.75f, dt)) { var z = Pic(Crackle, feet + new Vector3(R(-0.2f, 0.2f) * h, R(0.25f, 0.7f) * h, 0f), 0.16f, 0.34f * h, 0.44f * h); z.rot = R(-1f, 1f); z.bias = 0.8f; Add(z); }
            if (a.regrow && Every(a, 4, 0.38f, dt)) { var p = Pic(R(0f, 1f) < 0.35f ? Flower : Petal, feet + new Vector3(R(-0.42f, 0.42f) * h, 0.05f * h, 0f), 1.1f, 0.05f * h, 0.11f * h); p.vel = new Vector3(R(-0.2f, 0.2f), R(0.8f, 1.3f), 0f); p.rot = R(0f, 6f); p.spin = R(-2f, 2f); p.fadeIn = 0.2f; p.bias = 0.6f; Add(p); }
            if (a.up && Every(a, 5, 0.7f, dt)) { var p = Pic(ArrowUp, feet + new Vector3(R(0.34f, 0.46f) * (a.flick ? 1f : -1f) * h, 0.20f * h, 0f), 1.1f, 0.20f * h, 0.27f * h); p.vel = Up(1.0f); p.fadeIn = 0.2f; p.fadeOut = 0.5f; p.bias = 0.7f; Add(p); a.flick = !a.flick; }
            if (a.down && Every(a, 6, 0.7f, dt)) { var p = Pic(ArrowDown, feet + new Vector3(R(0.34f, 0.46f) * (a.flick ? 1f : -1f) * h, 0.72f * h, 0f), 1.1f, 0.27f * h, 0.20f * h); p.vel = Up(-1.0f); p.fadeIn = 0.2f; p.fadeOut = 0.5f; p.bias = 0.7f; Add(p); a.flick = !a.flick; }
        }
        static void Ease(Aura a, int i, bool on, float dt) { a.k[i] = Mathf.MoveTowards(a.k[i], on ? 1f : 0f, dt * (on ? 5f : 6f)); }
    }
}
