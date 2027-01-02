using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Skills and a boss's moments (Kyle, 1 Jan: 1 to 4). A Skill is the step between a hit and an Ultimate: he gathers light, and one
    /// piece of his element's finisher lands on each foe. A boss warns before his big blow (teeth of red close round whoever it will
    /// hit), flares when he grows angry, and breaks open with light when he falls.
    /// </summary>
    public partial class StageFx
    {
        const int WarShield = 32, Swords = 33, MarkEye = 34, ThornRing = 35, Warning = 36, DarkFlame = 37, LightCrack = 38, RoseFlame = 39;
        static readonly Color Rage = new Color(1f, 0.20f, 0.14f, 1f);

        /// <summary>He gathers himself for a Skill: a ring of his element and light drawn in, without the Ultimate's emblem.</summary>
        public void Gather(Vector3 feet, float h, Element element)
        {
            var col = ElementInfo.Color(element); var c = feet + Up(0.55f * h);
            var r = Make(RingB, Ground(feet), Color.Lerp(col, Color.white, 0.35f), 0.45f, 2.0f * h, 0.7f * h); r.aspect = 0.34f; r.fadeIn = 0.3f; r.fadeOut = 0.7f; r.bias = 0.05f; Add(r);
            Glow(c, new Color(col.r, col.g, col.b, 0.5f), 0.5f, 1.5f * h, 0.9f * h);
            for (int i = 0; i < 12; i++) { float a = R(0f, Mathf.PI * 2f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Make(GlowB, c + d * h * 1.05f, Color.Lerp(col, Color.white, R(0.2f, 0.7f)), 0.30f, 0.12f, 0.06f); p.vel = d * -h * 2.9f; p.stretch = 0.09f; p.delay = R(0f, 0.16f); p.fadeIn = 0.3f; p.fadeOut = 0.6f; p.bias = 0.4f; Add(p); }
        }

        /// <summary>A Skill's blow on one foe: bigger than a hit, one piece of the finisher.</summary>
        public void SkillHit(Vector3 pos, Vector3 feet, float h, Element element, bool big, bool toRight)
        {
            var col = ElementInfo.Color(element); var g = Ground(feet, 0f); float k = big ? 1.15f : 1f;
            Impact(pos, feet, element, big, toRight); Hear(element.ToString().ToLowerInvariant() + "_skill", 0.85f);
            var ring = Make(RingB, Ground(feet), Color.Lerp(col, Color.white, 0.4f), 0.45f, 0.5f * h, 2.3f * h * k); ring.aspect = 0.34f; ring.fadeOut = 0.25f; ring.bias = 0.05f; Add(ring);
            switch (element)
            {
                case Element.Ember:
                    for (int q = 0; q < 4; q++) { var p = Rooted(Pillar, g, 0.20f, 0.85f * h * (1f - 0.1f * q), 1.55f * h * k * (1.05f - 0.13f * q), 0.11f * q); p.pop = q == 0 ? 0.4f : 0f; if (q > 0) { p.size0 = p.size1 * 0.94f; p.fadeIn = 0.3f; } p.flip = q % 2 == 0; Add(p); }
                    break;
                case Element.Tide:
                    { var s = Rooted(Splash, g, 0.55f, 1.15f * h, 1.5f * h * k, 0f); Add(s); }
                    for (int i = 0; i < 12; i++) { var d = Cut(Shape.Drop, pos, R(0.5f, 0.85f), R(0.25f, 0.42f), 0.18f); d.vel = new Vector3(R(-3f, 3f), R(4f, 8.5f), 0f); d.gravity = 16f; d.along = true; d.fadeOut = 0.8f; d.bias = 0.9f; Add(d); }
                    break;
                case Element.Verdant:
                    for (int i = 0; i < 3; i++) { float x = i - 1f; var p = Rooted(Thorn, Ground(feet, -0.1f) + new Vector3(x * 0.36f * h, 0f, 0f), 0.75f, 1.25f * h, (1.45f - 0.35f * Mathf.Abs(x)) * h * k, 0.03f * i); p.flip = x < 0f; p.rot = -x * 0.38f; p.pop = 0.16f; p.fadeOut = 0.7f; Add(p); }
                    break;
                case Element.Solar:
                    { var b = Ult(Shaft, g, 0.45f, 5.5f * h, 5.5f * h, 0.95f); b.foot = true; b.wide = 1.15f * h * k; b.fadeOut = 0.3f; b.bias = 0.9f; Add(b); var r = Pic(GoldRing, Ground(feet), 0.7f, 0.5f * h, 1.9f * h * k); r.aspect = 0.34f; r.fadeOut = 0.45f; r.bias = 0.05f; Add(r); }
                    break;
                default:
                    { var w = Ult(Web, pos, 0.24f, 2.6f * h * k, 0.9f * h); w.spin = 4f; w.fadeIn = 0.15f; w.fadeOut = 0.8f; w.bias = 0.95f; Add(w); var w2 = Ult(Web, pos, 0.5f, 0.9f * h, 1.75f * h * k); w2.delay = 0.20f; w2.spin = -2f; w2.fadeOut = 0.25f; w2.bias = 0.9f; Add(w2); }
                    break;
            }
        }

        /// <summary>A Skill for an ally: his element's light lifts round him, over the heal or shield itself.</summary>
        public void SkillHelp(Vector3 feet, float h, Element element)
        {
            var col = Color.Lerp(ElementInfo.Color(element), Color.white, 0.35f); var s = Ult(Shaft, Ground(feet, 0f), 0.8f, 0.5f * h, 2.0f * h, 1f, true); s.col = new Color(col.r, col.g, col.b, 0.7f); s.foot = true; s.wide = 1.1f * h; s.pop = 0.3f; s.fadeOut = 0.4f; Add(s);
        }

        // ------------------------------------------------------------------ a boss
        /// <summary>He makes his entrance: the ground answers.</summary>
        public void Arrive(Vector3 feet, float h, Element element)
        {
            var col = ElementInfo.Color(element); var k = Ult(Cracks, Ground(feet), 1.6f, 1.2f * h, 3.4f * h); k.col = Color.Lerp(col, Color.white, 0.2f); k.aspect = 0.34f; k.pop = 0.16f; k.fadeOut = 0.5f; k.bias = 0.05f; k.delay = 0.28f; Add(k);
            for (int i = 0; i < 2; i++) { var r = Make(RingB, Ground(feet), Color.Lerp(col, Color.white, 0.4f), 0.7f, 0.8f * h, (4.6f - 1.4f * i) * h); r.aspect = 0.34f; r.delay = 0.28f + 0.09f * i; r.fadeOut = 0.25f; r.bias = 0.05f; Add(r); }
            for (int i = 0; i < 14; i++) { var p = Pic(DarkFlame, Ground(feet, 0.1f) + new Vector3(R(-0.6f, 0.6f) * h, 0f, 0f), R(0.5f, 0.9f), 0.18f * h, R(0.35f, 0.55f) * h); p.vel = Up(R(1.5f, 3.5f)); p.delay = 0.28f + R(0f, 0.3f); p.fadeIn = 0.15f; p.fadeOut = 0.45f; p.bias = 0.4f; Add(p); }
        }

        // ---- three entrances and three "Ultimate ready" looks to choose from (Kyle, 1 Jan)
        /// <summary>A: he drops out of the sky (he touches down at .35 s).</summary>
        public void ArriveA(Vector3 feet, float h, Element element)
        {
            const float T = 0.35f; var col = ElementInfo.Color(element); var w = Make(SoftB, Ground(feet), new Color(0f, 0f, 0f, 0.6f), T, 0.3f * h, 1.5f * h); w.aspect = 0.34f; w.fadeIn = 0.5f; w.fadeOut = 1f; w.bias = 0.04f; Add(w);
            Boom(feet + Up(0.3f * h), new Color(1f, 0.72f, 0.40f), T, 0.30f * h); var k = Ult(Cracks, Ground(feet), 1.9f, 1.0f * h, 4.0f * h); k.col = Color.Lerp(col, Color.white, 0.15f); k.aspect = 0.34f; k.pop = 0.12f; k.fadeOut = 0.55f; k.bias = 0.05f; k.delay = T; Add(k);
            for (int i = 0; i < 20; i++) { float x = R(-1f, 1f); var s = Make(SoftB, Ground(feet, 0.35f) + new Vector3(x * 0.4f * h, 0f, 0f), new Color(0.86f, 0.74f, 0.58f, 0.62f), R(0.7f, 1.2f), 0.35f * h, R(0.7f, 1.1f) * h); s.vel = new Vector3(x * R(5f, 11f), R(0.5f, 2.5f), 0f); s.drag = 3f; s.rot = R(0f, 6f); s.spin = R(-1f, 1f); s.delay = T; s.fadeOut = 0.3f; s.bias = i % 2 == 0 ? 0.6f : 0.05f; Add(s); }
            for (int i = 0; i < 16; i++) { var p = Make(SoftB, Ground(feet, 0.2f) + new Vector3(R(-0.5f, 0.5f) * h, 0f, 0f), new Color(0.24f, 0.18f, 0.14f, 1f), R(0.7f, 1.1f), R(0.18f, 0.34f), 0.15f); p.vel = new Vector3(R(-6f, 6f), R(6f, 13f), 0f); p.gravity = 24f; p.delay = T; p.fadeOut = 0.8f; p.bias = 0.8f; Add(p); }
        }
        /// <summary>B: a wall of dark fire stands up and he is in it when it parts (at about .75 s).</summary>
        public void ArriveB(Vector3 feet, float h, Element element)
        {
            for (int w = 0; w < 4; w++) for (int i = 0; i < 9; i++) { float x = (i - 4) / 4f; var p = Pic(DarkFlame, Ground(feet, -0.05f) + new Vector3((x * 0.62f + R(-0.05f, 0.05f)) * h, 0f, 0f), 0.55f, 0.3f * h, (1.75f - 0.75f * Mathf.Abs(x)) * h * R(0.85f, 1.1f)); p.foot = true; p.pop = 0.5f; p.delay = 0.05f + 0.20f * w + 0.02f * Mathf.Abs(i - 4); p.flip = (i + w) % 2 == 0; p.fadeIn = 0.2f; p.fadeOut = 0.5f; p.bias = 0.7f; Add(p); }
            var g = Make(SoftB, feet + Up(0.5f * h), new Color(1f, 0.12f, 0.08f, 0.55f), 1.3f, 1.2f * h, 2.8f * h); g.fadeIn = 0.3f; g.fadeOut = 0.6f; g.bias = 0.05f; Add(g); Boom(feet + Up(0.5f * h), Rage, 0.85f, 0.26f * h);
            for (int i = 0; i < 26; i++) { var p = Make(GlowB, feet + new Vector3(R(-0.6f, 0.6f) * h, R(0f, 0.8f) * h, 0f), Color.Lerp(Rage, new Color(1f, 0.75f, 0.35f), R(0f, 0.8f)), R(0.6f, 1.2f), 0.15f, 0.05f); p.vel = new Vector3(R(-2f, 2f), R(3f, 8f), 0f); p.stretch = 0.04f; p.delay = R(0.1f, 0.95f); p.bias = 0.9f; Add(p); }
        }
        /// <summary>C: three war drums, a ring for each, and on the last his emblem opens behind him.</summary>
        public void ArriveC(Vector3 feet, float h, Element element)
        {
            var col = ElementInfo.Color(element);
            for (int i = 0; i < 3; i++) { float at = 0.10f + 0.34f * i; for (int q = 0; q < 2; q++) { var r = Make(RingB, Ground(feet), Color.Lerp(col, Color.white, 0.35f), 0.6f, 0.6f * h, (2.0f + 1.1f * i - 0.5f * q) * h); r.aspect = 0.34f; r.delay = at + 0.05f * q; r.fadeOut = 0.25f; r.bias = 0.05f; Add(r); } var d = Make(SoftB, Ground(feet, 0.2f), new Color(col.r, col.g, col.b, 0.6f), 0.35f, 1.0f * h, (1.4f + 0.4f * i) * h); d.aspect = 0.4f; d.delay = at; d.fadeOut = 0.2f; d.bias = 0.05f; Add(d); }
            var e = Ult((int)EmblemOf("", element), feet + Up(0.66f * h), 1.35f, 0.2f * h, 1.9f * h, 1f, true); e.delay = 0.78f; e.pop = 0.26f; e.spin = 0.5f; e.fadeOut = 0.72f; Add(e); Boom(feet + Up(0.5f * h), col, 0.78f, 0.24f * h);
        }
        /// <summary>A: his emblem flashes small behind him.</summary>
        public void ReadyA(Vector3 feet, float h, Element element) { var col = ElementInfo.Color(element); var e = Ult((int)EmblemOf("", element), feet + Up(0.60f * h), 0.85f, 0.2f * h, 1.15f * h, 0.95f, true); e.pop = 0.25f; e.spin = 0.8f; e.fadeOut = 0.55f; Add(e); Glow(feet + Up(0.5f * h), new Color(col.r, col.g, col.b, 0.4f), 0.5f, 0.6f * h, 1.3f * h); Twinkles(feet, h, Color.Lerp(col, Color.white, 0.7f), 5, 0.1f, 0.4f); }
        /// <summary>B: light of his element climbs him from the feet up.</summary>
        public void ReadyB(Vector3 feet, float h, Element element)
        {
            var col = ElementInfo.Color(element); Glow(feet + Up(0.5f * h), new Color(col.r, col.g, col.b, 0.5f), 0.7f, 0.9f * h, 1.4f * h); for (int i = 0; i < 9; i++) { var r = Make(RingB, feet + Up((0.06f - 0.012f * (i % 3)) * h), Color.Lerp(col, Color.white, 0.4f), 0.6f, 1.1f * h, 0.8f * h); r.aspect = 0.34f; r.vel = Up(1.75f * h); r.delay = 0.13f * (i / 3); r.fadeIn = 0.1f; r.fadeOut = 0.55f; r.bias = 0.6f; Add(r); }
            for (int i = 0; i < 24; i++) { var p = Make(GlowB, Ground(feet, 0.1f) + new Vector3(R(-0.42f, 0.42f) * h, 0f, 0f), Color.Lerp(col, Color.white, 0.45f), R(0.4f, 0.7f), 0.16f, 0.06f); p.vel = Up(R(3.5f, 6f)); p.stretch = 0.12f; p.delay = R(0f, 0.35f); p.fadeIn = 0.2f; p.bias = 0.7f; Add(p); }
        }
        /// <summary>C: one bright star rings over his head.</summary>
        public void ReadyC(Vector3 feet, float h, Element element) { var c = feet + Up(1.08f * h); var s = Pic(Star, c, 0.7f, 0.1f * h, 0.42f * h); s.pop = 0.25f; s.spin = 1.2f; s.fadeOut = 0.6f; s.bias = 0.95f; Add(s); var r = Make(RingB, c, new Color(1f, 0.88f, 0.5f, 0.9f), 0.45f, 0.1f * h, 0.9f * h); r.fadeOut = 0.3f; r.bias = 0.9f; Add(r); for (int i = 0; i < 6; i++) { var t = Pic(Twinkle, c + new Vector3(R(-0.3f, 0.3f) * h, R(-0.1f, 0.15f) * h, 0f), 0.45f, 0.16f * h, 0.04f * h); t.col = new Color(1f, 0.94f, 0.7f, 1f); t.vel = Up(-R(0.4f, 1.2f)); t.delay = R(0.1f, 0.35f); t.fadeIn = 0.25f; t.bias = 0.9f; Add(t); } }

        /// <summary>Before his big blow: red teeth close round everyone it will hit, and the dark gathers on him. Lasts seconds.</summary>
        public void Warn(Vector3 boss, float h, List<Vector3> targets, float seconds)
        {
            var c = boss + Up(0.6f * h);
            for (int i = 0; i < targets.Count; i++)
            {
                var r = Pic(Warning, Ground(targets[i]), seconds + 0.10f, 3.8f, 2.25f); r.aspect = 0.34f; r.fadeIn = 0.18f; r.fadeOut = 0.88f; r.bias = 0.05f; Add(r);
                for (int q = 0; q < 2; q++) { var f = Make(SoftB, Ground(targets[i], 0.1f), new Color(1f, 0.10f, 0.08f, 0.50f), seconds * 0.45f, 2.6f, 3.0f); f.aspect = 0.34f; f.delay = seconds * 0.5f * q; f.fadeIn = 0.4f; f.fadeOut = 0.5f; f.bias = 0.04f; Add(f); }
            }
            var g = Make(SoftB, c, new Color(1f, 0.12f, 0.08f, 0.55f), seconds, 2.0f * h, 1.1f * h); g.fadeIn = 0.4f; g.fadeOut = 0.85f; g.bias = 0.15f; Add(g);
            for (int i = 0; i < 20; i++) { float a = R(0f, Mathf.PI * 2f); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var p = Make(GlowB, c + d * h * 1.3f, i % 2 == 0 ? Rage : new Color(1f, 0.62f, 0.34f, 1f), 0.36f, 0.14f, 0.06f); p.vel = d * -h * 3.1f; p.stretch = 0.10f; p.delay = R(0f, seconds * 0.65f); p.fadeIn = 0.3f; p.fadeOut = 0.6f; p.bias = 0.4f; Add(p); }
        }

        /// <summary>He grows angry (Enraged, Fury): a burst, and dark flames stand up round him.</summary>
        public void Enrage(Vector3 feet, float h)
        {
            var c = feet + Up(0.55f * h); Boom(c, new Color(1f, 0.16f, 0.10f), 0.12f, 0.24f * h); var k = Ult(Cracks, Ground(feet), 1.3f, 0.9f * h, 2.8f * h); k.col = Rage; k.aspect = 0.34f; k.pop = 0.18f; k.fadeOut = 0.5f; k.bias = 0.05f; k.delay = 0.10f; Add(k);
            for (int i = 0; i < 11; i++) { float x = (i - 5) / 5f; var p = Pic(DarkFlame, Ground(feet, 0f) + new Vector3(x * 0.62f * h, 0f, 0f), R(0.6f, 0.95f), 0.25f * h, (1.30f - 0.50f * Mathf.Abs(x)) * h * (i % 2 == 0 ? 0.5f : 1f)); p.foot = true; p.pop = 0.3f; p.delay = 0.10f + 0.03f * Mathf.Abs(i - 5); p.flip = i % 2 == 0; p.rot = -x * 0.22f; p.fadeOut = 0.5f; p.bias = i % 2 == 0 ? 0.5f : 0.1f; Add(p); }
            for (int i = 0; i < 22; i++) { var p = Make(GlowB, feet + new Vector3(R(-0.5f, 0.5f) * h, R(0f, 0.4f) * h, 0f), Color.Lerp(Rage, new Color(1f, 0.8f, 0.4f), R(0f, 0.7f)), R(0.5f, 1f), 0.15f, 0.05f); p.vel = new Vector3(R(-3f, 3f), R(5f, 11f), 0f); p.drag = 1f; p.stretch = 0.04f; p.delay = 0.1f + R(0f, 0.25f); p.bias = 0.9f; Add(p); }
        }

        /// <summary>He falls: cracks of light open in him one by one, then all of him goes at once. He should fade from about FallAt.</summary>
        public const float FallAt = 0.75f;
        public void Fall(Vector3 feet, float h, Element element)
        {
            var col = ElementInfo.Color(element); var light = Color.Lerp(col, Color.white, 0.55f); var c = feet + Up(0.5f * h);
            for (int i = 0; i < 11; i++) { float a = i * 2.4f + R(-0.2f, 0.2f), at = FallAt * (i / 11f) * 0.9f; var p = Pic(LightCrack, c, 0.95f - at, 1.0f * h, 2.3f * h); p.rot = a; p.col = new Color(light.r, light.g, light.b, 1f); p.pos = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.62f * h; p.aspect = 0.42f; p.delay = at; p.fadeIn = 0.12f; p.fadeOut = 0.75f; p.bias = 0.9f; Add(p); }
            for (int i = 0; i < 4; i++) { var f = Make(SoftB, c, new Color(col.r, col.g, col.b, 0.35f + 0.1f * i), 0.22f, (0.8f + 0.2f * i) * h, (1.3f + 0.3f * i) * h); f.delay = 0.18f * i; f.bias = 0.6f; Add(f); }
            Boom(c, col, FallAt, 0.36f * h);
            for (int i = 0; i < 46; i++) { var d = Round(0.9f, 0.25f); var p = Make(GlowB, feet + new Vector3(R(-0.35f, 0.35f) * h, R(0.1f, 0.95f) * h, 0f), Color.Lerp(col, Color.white, R(0f, 0.6f)), R(0.9f, 1.8f), R(0.16f, 0.28f), 0.05f); p.vel = d * R(2f, 9f); p.gravity = -1.4f; p.drag = 1.9f; p.delay = FallAt + R(0f, 0.12f); p.fadeOut = 0.5f; p.bias = 0.8f; Add(p); }
            for (int i = 0; i < 12; i++) { var s = Cut(Shape.Smoke, feet + new Vector3(R(-0.4f, 0.4f) * h, R(0f, 0.5f) * h, 0f), R(1f, 1.5f), 0.35f * h, R(0.6f, 0.9f) * h, 0.5f); s.vel = new Vector3(R(-1.5f, 1.5f), R(0.6f, 1.8f), 0f); s.rot = R(0f, 6f); s.spin = R(-0.6f, 0.6f); s.delay = FallAt + 0.05f; s.fadeIn = 0.15f; s.fadeOut = 0.35f; s.bias = 0.3f; Add(s); }
        }

        // ------------------------------------------------------------------ the last statuses, as they land
        void Stamp(int cell, Vector3 at, float s0, float s1, float life) { var p = Pic(cell, at, life, s0, s1); p.fadeIn = 0.2f; p.fadeOut = 0.6f; p.bias = 0.95f; Add(p); }
        public void Challenge(Vector3 feet, float h) { Stamp(WarShield, feet + Up(0.62f * h), 0.5f * h, 1.25f * h, 0.6f); for (int i = 0; i < 2; i++) { var r = Make(RingB, Ground(feet), new Color(1f, 0.55f, 0.25f, 0.95f), 0.6f, 0.5f * h, (2.6f + 0.9f * i) * h); r.aspect = 0.34f; r.delay = 0.12f * i; r.fadeOut = 0.3f; r.bias = 0.05f; Add(r); } Glow(feet + Up(0.5f * h), new Color(1f, 0.5f, 0.2f, 0.45f), 0.5f, 0.8f * h, 1.6f * h); }
        public void Poised(Vector3 feet, float h) { var c = feet + Up(0.62f * h); Stamp(Swords, c, 1.5f * h, 0.85f * h, 0.55f); for (int i = 0; i < 2; i++) { var g = Make(GlowB, c, Color.white, 0.16f, 0.16f, 0.05f); g.wide = 1.2f * h; g.rot = i == 0 ? 0.8f : -0.8f; g.delay = 0.16f; g.bias = 0.97f; Add(g); } Twinkles(feet, h, new Color(0.85f, 0.92f, 1f, 1f), 4, 0.15f, 0.35f); }
        public void Kissed(Vector3 feet, float h) { Glow(feet + Up(0.45f * h), new Color(1f, 0.42f, 0.45f, 0.5f), 0.6f, 0.7f * h, 1.5f * h); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; var p = Pic(RoseFlame, feet + new Vector3(Mathf.Cos(a) * 0.45f * h, (0.16f + 0.05f * i) * h, 0f), 0.55f, 0.10f * h, 0.28f * h); p.vel = Up(1.3f); p.delay = 0.035f * i; p.fadeIn = 0.15f; p.fadeOut = 0.5f; p.bias = Mathf.Sin(a) < 0f ? 0.8f : 0.1f; Add(p); } }
        public void Marked(Vector3 feet, float h) { var p = Pic(MarkEye, feet + Up(0.55f * h), 0.5f, 2.4f * h, 0.75f * h); p.spin = -2.4f; p.rot = 1.2f; p.fadeIn = 0.3f; p.fadeOut = 0.8f; p.bias = 0.95f; Add(p); var r = Make(RingB, feet + Up(0.55f * h), new Color(1f, 0.35f, 0.25f, 0.9f), 0.35f, 0.6f * h, 1.5f * h); r.delay = 0.4f; r.bias = 0.9f; Add(r); }
        public void Thorned(Vector3 feet, float h) { var r = Pic(ThornRing, Ground(feet), 0.8f, 0.4f * h, 1.7f * h); r.aspect = 0.36f; r.fadeOut = 0.6f; r.bias = 0.1f; Add(r); for (int i = 0; i < 4; i++) { float x = (i - 1.5f) / 1.5f; var p = Rooted(Thorn, Ground(feet, -0.1f) + new Vector3(x * 0.5f * h, 0f, 0f), 0.7f, 0.75f * h, (0.80f - 0.1f * Mathf.Abs(x)) * h, 0.03f * i); p.flip = x < 0f; p.rot = -x * 0.4f; Add(p); } }

        /// <summary>Their quiet signs, part of Wear. top: over his head.</summary>
        void WearMore(Aura a, Vector3 feet, float h, float side, Vector2 top, float dt)
        {
            Ease(a, 7, a.taunt, dt); Ease(a, 8, a.counter, dt); Ease(a, 9, a.mark, dt); Ease(a, 10, a.thorns, dt); Ease(a, 11, a.rage, dt); float s;
            if ((s = a.k[7]) > 0f) { float beat = Mathf.Repeat(a.t * 0.8f, 1f); var r = Make(RingB, Ground(feet), new Color(1f, 0.52f, 0.22f, 0.8f * (1f - beat)), 1f, (0.9f + 0.7f * beat) * h, 0f); r.size1 = r.size0; r.aspect = 0.34f; r.bias = 0.05f; Keep(r, s); var p = Pic(WarShield, feet + new Vector3(0.50f * side * h, (0.34f + 0.015f * Mathf.Sin(a.t * 2f)) * h, 0f), 1f, 0.42f * h, 0.42f * h); p.bias = 0.8f; Keep(p, s); }
            if ((s = a.k[8]) > 0f) { var p = Pic(Swords, feet + new Vector3(0.02f * h, top.y + 0.20f * h + 0.02f * h * Mathf.Sin(a.t * 2.3f), 0f), 1f, 0.32f * h, 0.32f * h); p.bias = 0.85f; Keep(p, s); if (Every(a, 7, 1.3f, dt)) { var g = Pic(Twinkle, p.pos + new Vector3(R(-0.1f, 0.1f) * h, 0.08f * h, 0f), 0.35f, 0.05f * h, 0.2f * h); g.fadeIn = 0.3f; g.bias = 0.95f; Add(g); } }
            if ((s = a.k[9]) > 0f) { float q = 0.38f + 0.03f * Mathf.Sin(a.t * 4f); var p = Pic(MarkEye, feet + Up(0.52f * h), 1f, q * h, q * h); p.rot = Mathf.Sin(a.t * 0.9f) * 0.25f; p.bias = 0.85f; Keep(p, s * 0.92f); }
            if ((s = a.k[10]) > 0f) { var p = Pic(ThornRing, Ground(feet), 1f, 1.3f * h, 1.3f * h); p.aspect = 0.36f; p.bias = 0.08f; Keep(p, s); }
            if ((s = a.k[11]) > 0f) { var g = Make(SoftB, feet + Up(0.25f * h), new Color(1f, 0.10f, 0.08f, 0.30f + 0.10f * Mathf.Sin(a.t * 5f)), 1f, 1.35f * h, 1.35f * h); g.aspect = 0.7f; g.bias = 0.05f; Keep(g, s); }
            if (a.rage && Every(a, 8, 0.13f, dt)) { var p = Pic(DarkFlame, Ground(feet, 0.05f) + new Vector3(R(-0.46f, 0.46f) * h, R(0f, 0.25f) * h, 0f), R(0.45f, 0.75f), 0.12f * h, R(0.24f, 0.40f) * h, 0.95f); p.vel = Up(R(0.9f, 1.8f)); p.flip = R(0f, 1f) < 0.5f; p.fadeIn = 0.15f; p.fadeOut = 0.5f; p.bias = R(0f, 1f) < 0.5f ? 0.7f : 0.05f; Add(p); }
            if (a.kiss && Every(a, 9, 0.11f, dt)) { float x = R(0f, 1f) < 0.5f ? -1f : 1f; var p = Pic(RoseFlame, feet + new Vector3(x * R(0.28f, 0.44f) * h, R(0.22f, 0.5f) * h, 0f), R(0.45f, 0.7f), 0.09f * h, R(0.20f, 0.30f) * h); p.vel = Up(R(0.6f, 1.1f)); p.fadeIn = 0.2f; p.fadeOut = 0.5f; p.bias = 0.75f; Add(p); }
        }
    }
}
