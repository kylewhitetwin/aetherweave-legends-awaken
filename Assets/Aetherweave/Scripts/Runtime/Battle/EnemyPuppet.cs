using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Enemies drawn as one picture, brought to life (Kyle, 1 Jan: 24 enemies were still pictures in half the fights). Nothing is
    /// redrawn: each picture gets joints (head, weapon arm, other arm, tail, cape) and its grid of points bends round them. The
    /// body leans from the feet up, so the feet stay planted. Timing comes from ChibiActor, so a blow lands when a chibi's does.
    /// Joints are in tenths of the picture, x right and y down, from the measuring sheets (Tools/art/stage3d/puppets.py draws them).
    /// </summary>
    public class EnemyPuppet
    {
        public const int Grid = 20;

        enum Part { Head, Weapon, Other, Shield, Sway }

        class Bone
        {
            public Part part; public Vector2[] line; public float r;
            public float wind, strike, pull, push, sway;      // degrees at the wind-up and the blow (+ = clockwise); how far it draws back and thrusts
            public float[] weight, along;
            public Vector2 dir;
        }

        readonly List<Bone> bones = new List<Bone>();
        /// <summary>Where the feet stand (tenths, y down).</summary>
        public float feet = 9.9f;
        float back = 6f, into = 11f;                         // the whole body's lean: away at the wind-up, toward the heroes at the blow
        float kick;                                          // a crossbow's kick after the shot
        float bob;                                           // floats (the mask)
        Vector2[] rest;

        // ---------- the table ----------

        static EnemyPuppet New(float feet, float back, float into) { return new EnemyPuppet { feet = feet, back = back, into = into }; }
        EnemyPuppet Add(Part part, float r, float wind, float strike, float pull, float push, float sway, params float[] xy)
        {
            var l = new Vector2[xy.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            bones.Add(new Bone { part = part, r = r, wind = wind, strike = strike, pull = pull, push = push, sway = sway, line = l, dir = (l[l.Length - 1] - l[0]).normalized }); return this;
        }
        EnemyPuppet Head(float r, float wind, float strike, params float[] xy) { return Add(Part.Head, r, wind, strike, 0f, 0f, 1.5f, xy); }
        EnemyPuppet Weapon(float r, float wind, float strike, float pull, float push, params float[] xy) { return Add(Part.Weapon, r, wind, strike, pull, push, 1.3f, xy); }
        EnemyPuppet Other(float r, float wind, float strike, params float[] xy) { return Add(Part.Other, r, wind, strike, 0f, 0f, 1.1f, xy); }
        EnemyPuppet Shield(float r, float pull, float push, params float[] xy) { return Add(Part.Shield, r, 0f, 0f, pull, push, 0.4f, xy); }
        EnemyPuppet Sway(float r, float sway, params float[] xy) { return Add(Part.Sway, r, 0f, 0f, 0f, 0f, sway, xy); }

        static readonly Dictionary<string, EnemyPuppet> made = new Dictionary<string, EnemyPuppet>();
        public static readonly string[] Ids = { "coyote_raider", "warhound_tracker", "tetzcatlan_guard", "tlaxcatlan_warrior", "lakamtun_guard", "chain_keeper", "stone_guardian", "intipacha_warrior",
            "boss_leoncio", "ironshod_soldier", "glassfang_viper", "ahuizotl", "cragroller", "weeping_mask", "ironshod_crossbow", "ironshod_standard", "ironshod_shieldman", "ironshod_surgeon", "river_warrior", "boss_carrasco", "boss_aldent" };

        /// <summary>The joints for this picture. One nobody has measured still breathes, leans, strikes and recoils as a whole.</summary>
        public static EnemyPuppet For(string art)
        {
            EnemyPuppet p; if (art == null) art = "";
            if (made.TryGetValue(art, out p)) return p;
            p = Make(art); p.Measure(); made[art] = p; return p;
        }

        static EnemyPuppet Make(string art)
        {
            switch (art)
            {
                // a low spear, thrust up and in; the sack of maize stays on his back
                case "coyote_raider": return New(9.85f, 7f, 11f).Head(1.25f, 8f, -6f, 4.3f, 3.5f, 2.3f, 4.1f).Weapon(0.75f, 6f, 20f, 0.9f, 1.5f, 3.7f, 4.7f, 2.8f, 7.0f, 0.3f, 9.6f).Sway(0.8f, 9f, 7.4f, 5.9f, 9.7f, 7.4f);
                // a knife from below
                case "warhound_tracker": return New(8.68f, 8f, 13f).Head(1.3f, 9f, -8f, 3.1f, 3.6f, 1.0f, 5.1f).Weapon(0.62f, 34f, -10f, 0.2f, 0.9f, 3.7f, 5.5f, 3.0f, 6.8f, 0.5f, 7.5f).Sway(0.85f, 12f, 7.2f, 4.9f, 8.8f, 5.3f, 9.7f, 4.2f);
                // a straight thrust from behind the shield; the plumes follow
                case "tetzcatlan_guard": return New(9.88f, 5f, 9f).Head(1.0f, 4f, -5f, 5.6f, 3.0f, 5.3f, 1.4f).Weapon(0.5f, 3f, -2f, 0.7f, 1.2f, 4.9f, 4.4f, 4.1f, 5.7f, 0.4f, 5.9f).Sway(0.8f, 6f, 5.8f, 1.2f, 7.7f, 1.8f).Sway(0.9f, 7f, 7.3f, 6.6f, 9.3f, 8.5f);
                // the sword goes up over the shoulder and comes down
                case "tlaxcatlan_warrior": return New(9.88f, 7f, 12f).Head(1.5f, 6f, -7f, 4.7f, 3.9f, 3.2f, 2.5f).Weapon(0.66f, 36f, -9f, 0f, 0.5f, 4.3f, 4.8f, 3.2f, 6.4f, 0.2f, 8.2f).Sway(0.75f, 10f, 7.5f, 7.5f, 9.0f, 7.7f, 9.6f, 6.3f);
                // the tall spear tips over the shield
                case "lakamtun_guard": return New(9.9f, 5f, 9f).Head(1.6f, 4f, -4f, 5.0f, 3.5f, 3.2f, 1.7f).Weapon(0.55f, 9f, -34f, 0f, 0.5f, 2.3f, 5.2f, 1.9f, 4.2f, 0.4f, 0.3f).Shield(1.5f, 0.1f, 0.55f, 5.8f, 7.2f, 3.4f, 7.0f);
                // the fist with the glowing chain swings over
                case "chain_keeper": return New(9.88f, 7f, 12f).Head(0.95f, 5f, -6f, 5.0f, 2.8f, 5.0f, 1.2f).Weapon(1.45f, 14f, -30f, 0f, 0.3f, 6.0f, 3.4f, 7.3f, 3.2f, 7.7f, 1.6f).Other(0.8f, -8f, 8f, 2.6f, 3.3f, 2.0f, 5.2f, 2.3f, 6.9f);
                // stone fists: one draws back, then both drive in
                case "stone_guardian": return New(9.85f, 7f, 13f).Head(1.45f, 7f, -8f, 4.3f, 2.5f, 3.0f, 1.5f).Weapon(0.9f, -18f, 25f, 0f, 0.7f, 2.9f, 3.2f, 2.2f, 4.9f, 1.5f, 6.5f).Other(1.0f, -9f, 12f, 7.0f, 2.3f, 8.1f, 4.8f, 7.8f, 6.7f);
                // the sling whirls and lets go
                case "intipacha_warrior": return New(9.88f, 6f, 10f).Head(0.95f, 4f, -5f, 5.0f, 3.1f, 4.6f, 1.4f).Weapon(0.7f, 24f, -42f, 0f, 0.3f, 4.1f, 3.1f, 3.1f, 2.3f, 3.9f, 1.0f, 5.6f, 0.4f, 6.5f, 1.7f).Other(0.5f, 14f, -18f, 6.0f, 3.7f, 6.8f, 5.0f, 7.1f, 6.3f);
                // a great hammer, lifted slowly and dropped
                case "boss_leoncio": return New(9.85f, 8f, 13f).Head(1.3f, 6f, -8f, 4.5f, 2.4f, 2.8f, 1.9f).Weapon(0.9f, 25f, -12f, 0f, 0.3f, 4.6f, 4.4f, 2.8f, 6.3f, 1.0f, 7.2f).Sway(1.8f, 5f, 6.3f, 2.4f, 8.0f, 4.0f, 9.5f, 5.0f);
                // the torch comes down first, the sword follows
                case "ironshod_soldier": return New(9.88f, 6f, 11f).Head(1.15f, 5f, -6f, 4.7f, 3.1f, 4.0f, 1.9f).Weapon(0.85f, 16f, -46f, 0f, 0.4f, 3.1f, 4.0f, 1.6f, 3.3f, 1.8f, 0.4f).Other(0.65f, -12f, 15f, 6.4f, 3.4f, 7.2f, 6.3f, 9.0f, 8.6f);
                // he rears, then strikes with his whole neck
                case "glassfang_viper": return New(9.88f, 5f, 6f).Add(Part.Head, 1.75f, 13f, -7f, 1.1f, 2.1f, 2.2f, 5.9f, 3.2f, 4.6f, 1.6f, 1.2f, 3.6f).Sway(0.6f, 11f, 9.0f, 8.0f, 9.7f, 6.8f, 8.9f, 5.6f, 7.7f, 5.1f);
                // the hand on his tail snatches over his back
                case "ahuizotl": return New(9.3f, 6f, 10f).Head(1.25f, 8f, -7f, 3.3f, 5.0f, 0.9f, 6.1f).Weapon(0.75f, 9f, -32f, 0f, 0.4f, 8.2f, 4.8f, 9.6f, 3.6f, 8.7f, 1.9f, 6.3f, 1.9f, 5.4f, 3.1f);
                // he tucks his head in, then rams
                case "cragroller": return New(9.85f, 6f, 9f).Add(Part.Head, 1.25f, 7f, -6f, 1.3f, 1.2f, 1.6f, 3.3f, 6.0f, 0.6f, 8.0f);
                // no arms: it tips back, then bows, and its feathers stream
                case "weeping_mask": { var p = New(9.88f, 10f, 13f).Sway(2.3f, 7f, 4.8f, 5.9f, 4.8f, 9.6f).Sway(0.85f, 9f, 7.5f, 2.4f, 7.5f, 4.3f).Sway(0.75f, 9f, 2.4f, 3.7f, 2.4f, 5.3f); p.bob = 0.22f; return p; }
                // aim, shoot, kick
                case "ironshod_crossbow": { var p = New(9.88f, 2f, 3f).Head(0.95f, -2f, 3f, 5.1f, 2.8f, 4.5f, 1.5f).Weapon(0.85f, -2f, 2f, -0.1f, 0.1f, 5.5f, 3.3f, 2.8f, 3.4f, 0.2f, 3.4f).Sway(0.6f, 8f, 7.6f, 6.1f, 9.7f, 7.1f); p.kick = 1f; return p; }
                // he leans the pole in; the boot flag snaps
                case "ironshod_standard": return New(9.88f, 5f, 10f).Head(1.25f, 4f, -6f, 4.1f, 3.0f, 3.8f, 1.1f).Weapon(0.5f, 7f, -20f, 0f, 0.3f, 2.4f, 5.4f, 2.0f, 3.8f, 1.5f, 0.3f).Sway(1.5f, 7f, 5.0f, 2.3f, 6.8f, 2.8f, 8.8f, 4.2f).Sway(0.9f, 6f, 5.4f, 5.2f, 8.2f, 6.6f);
                // the shield shoves, the mace comes over the top
                case "ironshod_shieldman": return New(9.9f, 5f, 10f).Head(0.85f, 3f, -4f, 3.6f, 2.9f, 2.4f, 2.1f).Weapon(0.85f, 14f, -44f, 0f, 0.2f, 6.9f, 5.3f, 7.6f, 5.2f, 8.2f, 3.5f).Shield(2.0f, 0.25f, 0.7f, 5.4f, 5.6f, 2.8f, 5.8f);
                // a flick of the wrist
                case "ironshod_surgeon": return New(9.88f, 4f, 7f).Head(1.0f, 5f, -7f, 4.8f, 2.5f, 3.9f, 1.5f).Weapon(0.6f, 26f, -34f, 0f, 0.5f, 3.8f, 4.1f, 3.0f, 3.5f, 2.3f, 2.3f).Sway(0.75f, 7f, 6.5f, 6.0f, 7.7f, 7.8f);
                // the long thrust of a river hunter
                case "river_warrior": return New(9.5f, 5f, 8f).Head(1.1f, 7f, -6f, 3.7f, 5.4f, 1.5f, 5.8f).Weapon(0.6f, 4f, 13f, 0.9f, 1.6f, 4.3f, 6.5f, 3.2f, 7.8f, 0.3f, 9.7f).Sway(0.8f, 8f, 7.6f, 6.6f, 9.6f, 8.6f);
                // the sabre up, the wings wide
                case "boss_carrasco": return New(9.85f, 6f, 11f).Head(0.95f, 6f, -8f, 4.6f, 2.6f, 3.5f, 2.0f).Weapon(0.55f, 42f, -7f, 0f, 0.5f, 3.6f, 4.3f, 2.8f, 6.2f, 0.3f, 8.3f).Sway(1.7f, 5f, 6.9f, 2.2f, 8.6f, 4.0f, 9.4f, 6.6f).Sway(0.7f, 4f, 7.2f, 6.2f, 8.2f, 8.2f);
                // he doesn't swing: he lifts his hand and it is done
                case "boss_aldent": return New(9.88f, 4f, 7f).Head(0.95f, 4f, -6f, 5.1f, 2.5f, 5.1f, 1.0f).Weapon(0.8f, -16f, 30f, 0.2f, 0.5f, 3.9f, 2.9f, 3.2f, 4.1f, 2.3f, 4.2f).Sway(0.95f, 5f, 6.9f, 4.4f, 7.8f, 8.2f).Sway(0.8f, 5f, 2.7f, 5.3f, 2.1f, 8.4f);
                default: return New(9.88f, 6f, 11f);
            }
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        /// <summary>How much each point of the grid follows each joint: full near the limb, easing in from its root.</summary>
        void Measure()
        {
            int n = Grid + 1; rest = new Vector2[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) rest[j * n + i] = new Vector2(10f * i / Grid, 10f * j / Grid);
            foreach (var b in bones)
            {
                b.weight = new float[n * n]; b.along = new float[n * n]; float len = 0f; for (int s = 1; s < b.line.Length; s++) len += (b.line[s] - b.line[s - 1]).magnitude;
                for (int k = 0; k < rest.Length; k++)
                {
                    float best = 1e9f, at = 0f, run = 0f;
                    for (int s = 1; s < b.line.Length; s++)
                    {
                        var a = b.line[s - 1]; var d = b.line[s] - a; float l = d.magnitude, t = Vector2.Dot(rest[k] - a, d) / (l * l), c = Mathf.Clamp01(t), e = (rest[k] - (a + d * c)).magnitude;
                        if (e < best) { best = e; at = run + (s == 1 && t < 0f ? t * l : c * l); }
                        run += l;
                    }
                    b.along[k] = Mathf.Clamp01(at / len);
                    b.weight[k] = (1f - Smooth(b.r, b.r * 1.5f, best)) * Smooth(-0.25f * b.r, Mathf.Min(len * 0.55f, b.r * 1.1f), at);
                }
            }
        }

        // ---------- the acting ----------

        static float EOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }

        /// <summary>-1 = drawn all the way back, 1 = the blow.</summary>
        static float Swing(ChibiActor a, out float after)
        {
            float u = a.Seconds, hit = a.ImpactAt, len = ChibiActor.Length(a.Action); after = 0f;
            if (a.Action == "attack")
            {
                float wind = hit - 0.10f;
                if (u < wind) return -EOut(u / (wind * 0.85f));
                if (u < hit) { float k = (u - wind) / 0.10f; return -1f + 2f * k * k; }
                after = u - hit;
                if (u < hit + 0.24f) return 1f - 0.12f * (u - hit) / 0.24f;
                return 0.88f * (1f - Smooth(0f, 1f, (u - hit - 0.24f) / (len - hit - 0.24f)));
            }
            if (a.Action == "skill" || a.Action == "ultimate")
            {
                float wind = a.Action == "ultimate" ? 0.45f : 0.35f;
                if (u < wind) return -1.15f * EOut(u / (wind * 0.8f));
                if (u < wind + 0.10f) { float k = (u - wind) / 0.10f; return -1.15f + 2.3f * k * k; }
                after = u - wind - 0.10f;
                return 1.15f * (1f - Smooth(0.35f, 1f, (u - wind) / (len - wind)));
            }
            if (a.Action == "cheer" || a.Action == "entrance") return -0.45f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / Mathf.Max(0.1f, len)));
            return 0f;
        }

        /// <summary>Fills verts (canvas pixels, y down, feet at 0) and uvs for this frame; both are (Grid+1)^2 long.</summary>
        public void Build(ChibiActor a, ChibiFrame c, float canvas, Vector2[] verts, Vector2[] uvs)
        {
            float u = a.Seconds, life = a.Life, after, sw = Swing(a, out after), px = canvas / 10f;
            float hurt = a.Action == "hurt" ? (u < 0.07f ? u / 0.07f : Mathf.Exp(-(u - 0.07f) * 7f) * Mathf.Cos((u - 0.07f) * 9f)) : 0f;
            float brace = a.Action == "guard" ? EOut(u / 0.10f) * (1f - Smooth(0.5f, 0.9f, u)) : 0f;
            float fall = a.Down ? (a.Action == "downed" ? EOut(u / 0.45f) : 1f) : 0f;
            float jolt = kick > 0f && after > 0f && after < 0.5f ? kick * Mathf.Exp(-after * 11f) : 0f;
            float breath = Mathf.Sin(2f * Mathf.PI * life / 2.4f);
            // toward the heroes is left, which is anticlockwise
            float lean = -(sw < 0f ? back * sw : into * sw) + 11f * hurt + 5f * brace + 5f * jolt + 46f * fall + 0.7f * Mathf.Sin(life * 1.3f);
            float sx = 1f + (c.sx - 1f) * 0.24f - 0.004f * breath, sy = 1f + (c.sy - 1f) * 0.24f + 0.006f * breath, drop = (sw < 0f ? -0.11f * sw : 0f) + 0.12f * brace;
            sy *= 1f - 0.35f * drop; sx *= 1f + 0.18f * drop;
            float lift = bob > 0f && fall <= 0f ? bob * (1.2f + Mathf.Sin(life * 1.7f)) : 0f;

            int m = bones.Count; if (ang == null) { ang = new float[m]; push = new float[m]; }
            for (int b = 0; b < m; b++)
            {
                var B = bones[b]; float idle = B.sway * Mathf.Sin(life * (1.7f + 0.23f * b) + b * 1.9f);
                ang[b] = (sw < 0f ? -B.wind * sw : B.strike * sw) + idle; push[b] = sw < 0f ? B.pull * sw : B.push * sw;
                if (B.part == Part.Head) ang[b] += 12f * hurt - 5f * brace + 10f * fall - 4f * jolt;
                else if (B.part == Part.Weapon) { ang[b] += 14f * hurt + 7f * jolt + 16f * fall; push[b] -= 0.7f * jolt + 0.2f * hurt; }
                else if (B.part == Part.Other) ang[b] -= 10f * hurt;
                else if (B.part == Part.Shield) { push[b] += 0.5f * brace - 0.2f * hurt; }
            }
            for (int k = 0; k < rest.Length; k++)
            {
                var p = rest[k]; var d = Vector2.zero;
                for (int b = 0; b < m; b++)
                {
                    var B = bones[b]; float w = B.weight[k]; if (w <= 0f) continue;
                    float an = ang[b];
                    if (B.part == Part.Sway) an = B.sway * ((0.35f + 0.9f * B.along[k]) * Mathf.Sin(life * 2.3f - B.along[k] * 2.2f + b) * 0.8f + sw * 1.1f * B.along[k] - 1.5f * hurt * B.along[k]);
                    float cs = Mathf.Cos(an * Mathf.Deg2Rad), sn = Mathf.Sin(an * Mathf.Deg2Rad); var v = p - B.line[0];
                    d += w * (new Vector2(cs * v.x - sn * v.y, sn * v.x + cs * v.y) + B.dir * (push[b] * Mathf.Clamp01(0.3f + B.along[k] * 1.4f)) - v);
                }
                var q = p + d - new Vector2(5f, feet); float up = Mathf.Clamp01(-q.y / feet * 1.15f);
                float le = lean * (fall > 0f ? Mathf.Lerp(up, 1f, fall) : up) * Mathf.Deg2Rad; float c0 = Mathf.Cos(le), s0 = Mathf.Sin(le); q = new Vector2(c0 * q.x - s0 * q.y, s0 * q.x + c0 * q.y);
                verts[k] = new Vector2(q.x * sx * px, (q.y * sy - lift) * px); uvs[k] = new Vector2(rest[k].x / 10f, 1f - rest[k].y / 10f);
            }
        }
        float[] ang, push;

        /// <summary>Triangle indices for the grid (two per cell).</summary>
        public static int[] Triangles()
        {
            int n = Grid + 1, k = 0; var tri = new int[Grid * Grid * 6];
            for (int j = 0; j < Grid; j++) for (int i = 0; i < Grid; i++) { int a = j * n + i, b = a + 1, c = a + n, d = c + 1; tri[k++] = a; tri[k++] = c; tri[k++] = d; tri[k++] = a; tri[k++] = d; tri[k++] = b; }
            return tri;
        }

        /// <summary>For the measuring sheets and the tests: each joint's line, in tenths.</summary>
        public IEnumerable<Vector2[]> Lines { get { foreach (var b in bones) yield return b.line; } }
    }
}
