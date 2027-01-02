using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// How the six everyday enemies' tricks look (Kyle, 1 Jan 2027; the rules are in BattleTricks.cs): a moment when it happens, and a sign that
    /// stays while it matters, so you can see what is coming and answer it.
    /// </summary>
    public partial class StageFx
    {
        // cells of the effects sheet (Tools/art/stage3d/elements.py)
        const int CrabShell = 42, Quill = 43, Paw = 44, Blade = 45, SunFace = 12;
        static readonly Color SunCol = new Color(1f, 0.78f, 0.28f, 1f), Hot = new Color(1f, 0.42f, 0.14f, 1f);

        /// <summary>The crab shuts: the shell drops over it and knocks up dust.</summary>
        public void ShellShut(Vector3 feet, float h)
        {
            var p = Pic(CrabShell, feet + Up(0.95f * h), 0.26f, 1.15f * h, 1.30f * h); p.vel = Up(-2.1f * h); p.fadeIn = 0.3f; p.fadeOut = 1f; p.bias = 0.9f; Add(p);
            for (int i = 0; i < 8; i++) { float x = i < 4 ? -1f : 1f; var d = Make(SoftB, Ground(feet) + new Vector3(x * R(0.3f, 0.5f) * h, 0f, 0f), new Color(0.80f, 0.74f, 0.62f, 0.5f), R(0.35f, 0.6f), 0.22f * h, 0.5f * h); d.vel = new Vector3(x * R(0.8f, 1.9f), R(0.1f, 0.5f), 0f); d.drag = 3f; d.delay = 0.2f; d.fadeOut = 0.3f; Add(d); }
            var r = Make(RingB, Ground(feet), new Color(0.55f, 0.95f, 0.85f, 0.8f), 0.4f, 0.7f * h, 2.0f * h); r.aspect = 0.34f; r.delay = 0.2f; r.fadeOut = 0.3f; Add(r);
        }

        /// <summary>The moth drinks: his light streams from the hero into it.</summary>
        public void LightEaten(Vector3 from, Vector3 moth, float h)
        {
            Glow(from, new Color(1f, 0.85f, 0.40f, 0.6f), 0.4f, 1.1f * h, 0.3f * h); var way = moth - from;
            for (int i = 0; i < 14; i++)
            {
                float life = R(0.34f, 0.5f); var p = Pic(Twinkle, from + new Vector3(R(-0.25f, 0.25f) * h, R(-0.30f, 0.30f) * h, 0f), life, R(0.20f, 0.34f) * h, 0.10f * h);
                p.col = i % 3 == 0 ? new Color(1f, 1f, 0.85f, 1f) : SunCol; p.vel = (way + Up(0.5f * h)) / life; p.gravity = 1.0f * h / (life * life) * 0.9f; p.delay = i * 0.022f; p.fadeIn = 0.15f; p.fadeOut = 0.85f; p.bias = 0.9f; Add(p);
            }
            var g = Make(GlowB, moth, new Color(1f, 0.80f, 0.35f, 0.9f), 0.5f, 0.2f * h, 0.9f * h); g.delay = 0.45f; g.fadeOut = 0.3f; g.bias = 0.9f; Add(g);
        }

        /// <summary>Quills shoot out of the boar; most of them toward whoever struck it. toRight: which way he is.</summary>
        public void Pricked(Vector3 boar, Vector3 hero, float h)
        {
            var c = boar + Up(0.60f * h); var at = hero + Up(0.50f * h);
            for (int i = 0; i < 15; i++)
            {
                bool his = i < 7; var to = his ? at + new Vector3(R(-0.2f, 0.2f) * h, R(-0.28f, 0.28f) * h, 0f) : c + new Vector3(R(-1.1f, 1.1f) * h, R(0.35f, 1.1f) * h, 0f);
                float life = his ? 0.17f : R(0.25f, 0.4f); var p = Pic(Quill, c + new Vector3(R(-0.2f, 0.2f) * h, R(0f, 0.25f) * h, 0f), life, 0.72f * h, 0.72f * h); p.aspect = 1.5f; p.vel = (to - p.pos) / life; p.along = true; if (!his) { p.gravity = 9f; p.drag = 1.5f; } p.fadeIn = 0.05f; p.fadeOut = 0.75f; p.bias = 0.9f; Add(p);
            }
            for (int i = 0; i < 5; i++) { var p = Pic(Quill, at + new Vector3(R(-0.18f, 0.18f) * h, R(-0.25f, 0.25f) * h, 0f), 0.6f, 0.58f * h, 0.56f * h); p.aspect = 1.4f; p.rot = Mathf.Atan2(at.y - c.y, at.x - c.x) + R(-0.35f, 0.35f); p.delay = 0.16f; p.fadeOut = 0.6f; p.bias = 0.9f; p.on = On; Add(p); }   // stuck in him a moment
        }

        /// <summary>The golem's light comes up (1) and up again (2).</summary>
        public void GlowUp(Vector3 feet, float h, int level)
        {
            var c = feet + Up(0.55f * h); Glow(c, new Color(1f, 0.74f, 0.22f, 0.4f + 0.2f * level), 0.6f, 0.8f * h, (1.4f + 0.4f * level) * h);
            for (int i = 0; i < 8 + 6 * level; i++) { float a = R(0f, Mathf.PI * 2f), life = R(0.35f, 0.6f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Make(GlowB, c + d * R(0.9f, 1.3f) * h, SunCol, life, 0.05f * h, 0.16f * h); p.vel = -d * 0.9f * h / life; p.stretch = 0.06f; p.fadeIn = 0.3f; p.bias = 0.8f; Add(p); }   // drawn into him
            Floor(GoldRing, feet, 1.9f * h, 1.0f * h, 0.55f, 0.9f);
        }

        /// <summary>It gives the sun back: a low sun bursts at the golem and a wall of light runs over the whole front row.</summary>
        public void Sunburst(Vector3 feet, float h, List<Vector3> row)
        {
            var c = feet + Up(0.55f * h); var s = Pic(SunFace, c, 0.5f, 0.6f * h, 2.9f * h); s.spin = 1.4f; s.fadeIn = 0.1f; s.fadeOut = 0.5f; s.bias = 0.9f; Add(s);
            for (int i = 0; i < 2; i++) { var g = Make(GlowB, c, Color.white, 0.28f, 1.8f * h, 0.4f * h); g.bias = 0.95f; Add(g); }
            foreach (var t in row)
            {
                var at = t + Up(0.45f * h); var way = at - c;
                for (int i = 0; i < 7; i++) { var p = Pic((int)Shape.Lance, c + Up(R(-0.3f, 0.3f) * h), 0.26f, 0.9f * h, 1.25f * h); p.aspect = 0.42f; p.vel = (way + Up(R(-0.3f, 0.3f) * h)) / 0.26f; p.along = true; p.delay = 0.05f + i * 0.02f; p.fadeIn = 0.1f; p.fadeOut = 0.8f; p.bias = 0.9f; Add(p); }
                var f = Pic(GoldRing, Ground(t), 0.55f, 0.5f * h, 1.9f * h); f.aspect = 0.34f; f.delay = 0.28f; f.fadeOut = 0.4f; Add(f);
            }
        }

        /// <summary>Its light goes out with a puff.</summary>
        public void LightOut(Vector3 feet, float h)
        {
            var c = feet + Up(0.6f * h); var s = Pic(SunFace, c, 0.35f, 1.5f * h, 0.3f * h); s.spin = -3f; s.fadeOut = 0.5f; s.bias = 0.9f; s.col = new Color(0.8f, 0.65f, 1f, 1f); Add(s);
            for (int i = 0; i < 7; i++) { var p = Cut(Shape.Smoke, c + new Vector3(R(-0.3f, 0.3f) * h, R(-0.1f, 0.3f) * h, 0f), R(0.5f, 0.9f), 0.25f * h, 0.6f * h, 0.7f); p.vel = new Vector3(R(-0.4f, 0.4f), R(0.5f, 1.1f), 0f); p.rot = R(-1f, 1f); p.fadeIn = 0.1f; p.fadeOut = 0.3f; p.bias = 0.8f; Add(p); }
        }

        /// <summary>The hounds have his scent: the print stamps onto him.</summary>
        public void Scented(Vector3 feet, float h)
        {
            var c = feet + Up(0.55f * h); var p = Pic(Paw, c, 0.5f, 2.3f * h, 0.8f * h); p.fadeIn = 0.3f; p.fadeOut = 0.8f; p.bias = 0.9f; p.rot = 0.25f; Add(p);
            for (int i = 0; i < 2; i++) { var r = Make(RingB, c, new Color(1f, 0.36f, 0.26f, 0.9f), 0.45f, (0.7f + 0.3f * i) * h, (1.5f + 0.5f * i) * h); r.delay = 0.24f + 0.07f * i; r.fadeOut = 0.3f; r.bias = 0.6f; Add(r); }
        }

        /// <summary>A sword goes up: you have a turn to answer it.</summary>
        public void SwordUp(Vector3 feet, float h)
        {
            var c = feet + Up(0.95f * h); var p = Pic(Blade, c, 0.55f, 0.4f * h, 1.25f * h); p.pop = 0.35f; p.fadeOut = 0.7f; p.bias = 0.95f; Add(p); Floor(Warning, feet, 2.0f * h, 1.25f * h, 0.6f, 0.9f);
            for (int i = 0; i < 12; i++) { var s = Make(GlowB, feet + new Vector3(R(-0.35f, 0.35f) * h, R(0.1f, 0.5f) * h, 0f), Hot, R(0.35f, 0.6f), 0.14f * h, 0.03f * h); s.vel = Up(R(1.6f, 3f)); s.stretch = 0.06f; s.bias = 0.6f; Add(s); }
        }

        /// <summary>The big swing lands.</summary>
        public void BigSwing(Vector3 at, Vector3 feet, float h)
        {
            var p = Pic(DarkFlame, Ground(feet), 0.45f, 0.9f * h, 1.7f * h); p.foot = true; p.pop = 0.3f; p.fadeOut = 0.5f; p.bias = 0.7f; Add(p);
            for (int i = 0; i < 2; i++) { var g = Make(GlowB, at, new Color(1f, 0.85f, 0.6f, 1f), 0.16f, 1.5f * h, 0.2f * h); g.bias = 0.95f; Add(g); }
            for (int i = 0; i < 9; i++) { float a = R(0f, Mathf.PI * 2f); var c = Pic(LightCrack, at, 0.28f, 0.9f * h, 1.7f * h); c.rot = a; c.aspect = 0.25f; c.col = new Color(1f, 0.6f, 0.3f, 1f); c.pos = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.55f * h; c.fadeOut = 0.4f; c.bias = 0.9f; Add(c); }
            var r = Make(RingB, Ground(feet), new Color(1f, 0.55f, 0.25f, 0.95f), 0.45f, 0.6f * h, 2.6f * h); r.aspect = 0.34f; r.fadeOut = 0.3f; Add(r);
        }

        /// <summary>The signs that stay: a shut shell, a growing sun, the paw print, the raised sword.</summary>
        void WearTricks(Aura a, Vector3 feet, float h, float side, Vector2 top, float dt)
        {
            Ease(a, 12, a.shelled, dt); Ease(a, 13, a.glow > 0, dt); Ease(a, 14, a.scent, dt); Ease(a, 15, a.raised, dt); Ease(a, 16, a.glow > 1, dt); float s;
            if ((s = a.k[12]) > 0f) { var p = Pic(CrabShell, feet + Up(0.47f * h), 1f, 1.24f * h, 1.24f * h); p.bias = 0.8f; Keep(p, s); if (Every(a, 12, 1.5f, dt)) { var g = Pic(Twinkle, feet + new Vector3(R(-0.35f, 0.35f) * h, R(0.45f, 0.8f) * h, 0f), 0.4f, 0.05f * h, 0.24f * h); g.col = new Color(0.8f, 1f, 0.95f, 1f); g.fadeIn = 0.4f; g.fadeOut = 0.6f; g.bias = 0.95f; Add(g); } }
            if ((s = a.k[13]) > 0f)
            {
                float two = a.k[16], beat = 0.5f + 0.5f * Mathf.Sin(a.t * (2.4f + 3.6f * two)); var c = feet + Up(0.60f * h);
                var sun = Pic(GoldRing, c, 1f, (1.62f + 0.30f * two + 0.08f * beat) * h, 0f); sun.size1 = sun.size0; sun.rot = a.t * (0.4f + 0.6f * two); sun.bias = -0.3f; Keep(sun, s * (0.45f + 0.35f * two));   // a carved sun round him: its open middle leaves him in sight
                var g = Make(SoftB, c, new Color(1f, 0.72f, 0.20f, 0.22f + 0.12f * two + 0.08f * beat), 1f, (1.5f + 0.6f * two) * h, (1.5f + 0.6f * two) * h); g.bias = -0.3f; Keep(g, s);
                if (Every(a, 13, two > 0.5f ? 0.10f : 0.24f, dt)) { var m = Make(GlowB, feet + new Vector3(R(-0.45f, 0.45f) * h, R(0f, 0.5f) * h, 0f), SunCol, R(0.5f, 0.9f), 0.09f * h, 0.02f * h); m.vel = Up(R(0.7f, 1.5f)); m.bias = 0.6f; Add(m); }
                if (two > 0.5f) { float w = Mathf.Repeat(a.t * 1.2f, 1f); var r = Pic(Warning, Ground(feet), 1f, (1.9f - 0.7f * w) * h, 0f, w * 0.9f); r.size1 = r.size0; r.aspect = 0.34f; r.bias = 0.05f; Keep(r, s); }
            }
            if ((s = a.k[14]) > 0f)
            {
                float q = 0.46f + 0.05f * Mathf.Max(0f, Mathf.Sin(a.t * 5f)); var p = Pic(Paw, feet + new Vector3(0.02f * h, top.y + 0.27f * h, 0f), 1f, q * h, q * h); p.bias = 0.9f; Keep(p, s);
                if (Every(a, 14, 0.30f, dt)) { var m = Make(SoftB, Ground(feet, 0.1f) + new Vector3(R(-0.4f, 0.4f) * h, 0f, 0f), new Color(1f, 0.34f, 0.22f, 0.34f), R(0.7f, 1.1f), 0.18f * h, 0.42f * h); m.vel = new Vector3(0.5f * side, R(0.3f, 0.7f), 0f); m.fadeIn = 0.3f; m.fadeOut = 0.4f; m.bias = 0.4f; Add(m); }   // the trail drifts toward the hounds
            }
            if ((s = a.k[15]) > 0f)
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(a.t * 6f); var p = Pic(Blade, feet + new Vector3(0f, top.y + (0.36f + 0.02f * beat) * h, 0f), 1f, (0.58f + 0.05f * beat) * h, 0f); p.size1 = p.size0; p.rot = 0.16f * side; p.bias = 0.9f; Keep(p, s);
                float w = Mathf.Repeat(a.t * 0.9f, 1f); var r = Pic(Warning, Ground(feet), 1f, (1.7f - 0.5f * w) * h, 0f, w * 0.9f); r.size1 = r.size0; r.aspect = 0.34f; r.bias = 0.05f; Keep(r, s);
                if (Every(a, 15, 0.16f, dt)) { var m = Make(GlowB, feet + new Vector3(R(-0.35f, 0.35f) * h, R(0.1f, 0.6f) * h, 0f), Hot, R(0.4f, 0.7f), 0.08f * h, 0.02f * h); m.vel = Up(R(0.9f, 1.7f)); m.bias = 0.6f; Add(m); }
            }
        }
    }
}
