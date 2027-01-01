using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>What the rebuilt places share for painting light and wear into their meshes (the market first, 31 Dec; then the jungle).</summary>
    public abstract partial class StagePlace
    {
        protected static float Bell(float x) { return Mathf.Exp(-x * x); }

        /// <summary>Soft round shade under a thing: side, depth, half width, half depth, how dark.</summary>
        protected readonly List<float[]> shade = new List<float[]>();

        protected void Darken(float side, float depth, float w, float d, float dark) { shade.Add(new[] { side, depth, w, d, dark }); }

        protected float LightAt(float s, float d)
        {
            float l = 1f;
            for (int i = 0; i < shade.Count; i++)
            {
                var q = shade[i]; float x = (s - q[0]) / q[2], z = (d - q[1]) / q[3], r = x * x + z * z;
                if (r < 5f) l *= 1f - q[4] * Mathf.Exp(-r * r * 0.55f);
            }
            return l;
        }

        /// <summary>A floor in small squares, each corner painted.</summary>
        protected static void PaintedFloor(StageMesh.Builder b, float s0, float s1, float d0, float d1, float step, float tile, System.Func<float, float, Color> paint, float y = 0f)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / step)), nz = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / step)), at = b.Count;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float s = s0 + (s1 - s0) * i / nx, d = d0 + (d1 - d0) * j / nz;
                    b.v.Add(At(s, y, d)); b.n.Add(Vector3.up); b.uv.Add(new Vector2(s / tile, d / tile)); b.col.Add(paint(s, d));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = at + j * (nx + 1) + i, c = a + nx + 1;
                    b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1);
                }
        }

        protected static Color Paint(Color c, float light) { c.a = light; return c; }

        /// <summary>Takes the edges off what was just added from i on: a heap of meal or a full sack is round, not cut like a gem.</summary>
        protected static void Round(StageMesh.Builder b, int i, Vector3 middle)
        {
            for (; i < b.Count; i++) { var d = b.v[i] - middle; d.y = d.y * 1.5f + 0.05f; b.n[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up; }
        }

        /// <summary>The fighters take the light of this place: the sun's colour and the air's, its edge, its shade.</summary>
        protected void FightersTake(Color tint, float edge, float side, float shadow)
        {
            LightsFighters = true; FighterTint = tint;
            var s = Sun.color; FighterRim = new Color(s.r, s.g * 0.96f, s.b * 0.86f, edge);
            FighterShade = new Color(0.66f, 0.66f, 0.76f, side); ShadowTint = new Color(0.08f, 0.08f, 0.13f, shadow);
        }

        /// <summary>Beams of sun slanting in from the upper left: side, depth and width of each. Soft cards; they fade at the ground.</summary>
        protected void Sunbeams(Transform root, float[,] beams, float strength)
        {
            var s = new StageMesh.Builder(); var c = Sun.color; c.a = strength;
            for (int i = 0; i < beams.GetLength(0); i++)
            {
                float side = beams[i, 0], d = beams[i, 1], w = beams[i, 2]; s.color = c;
                Vector3 l = At(side - w * 0.5f, -1.4f, d), r = At(side + w * 0.5f, -1.4f, d), up = At(side - 4.6f, 10.5f, d) - At(side, 0f, d);
                s.Quad(l, l + up, r + up, r, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            Piece("Sunbeams", s.ToMesh("Sunbeams"), Unlit(SoftDotTexture(), Color.white, 2990), root, false);
        }

        /// <summary>The sun's own glow in the haze: wide and faint, a smaller one brighter.</summary>
        protected void SunGlow(Transform root, float side, float y, float depth, float size, float strength)
        {
            var b = new StageMesh.Builder(); var c = Color.Lerp(Sun.color, Color.white, 0.25f); var right = StageDraw.Right;
            for (int i = 0; i < 2; i++) { float s = size * (i == 0 ? 1f : 0.42f); b.color = new Color(c.r, c.g, c.b, strength * (i == 0 ? 0.6f : 1f)); b.Card(At(side, y - s * 0.3f, depth - i * 0.2f), s * 1.8f, s * 0.9f, right, Vector2.zero, Vector2.one); }
            Piece("SunGlow", b.ToMesh("SunGlow"), Unlit(SoftDotTexture(), Color.white, 2850), root, false);
        }

        /// <summary>Banks of low mist sliding past at a few depths.</summary>
        protected void LowMist(Transform root, int count, float d0, float d1, float high, System.Random dice)
        {
            var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank"); mistBanks = new Drift[count];
            for (int i = 0; i < count; i++) mistBanks[i] = new Drift { p = new Vector3(-20f + 44f * (float)dice.NextDouble(), high - 0.35f * (float)dice.NextDouble(), Mathf.Lerp(d1, d0, (i + (float)dice.NextDouble()) / count)), speed = 0.15f + 0.25f * (float)dice.NextDouble(), phase = 6.28f * (float)dice.NextDouble(), size = 9f + 6f * (float)dice.NextDouble() };
            mistB = Batch("LowMist", count, Unlit(t != null ? t : SoftDotTexture(), Color.white, 2989), root);
        }
        Drift[] mistBanks; StageMesh.QuadBatch mistB;
        protected void TickMist(float time, Vector3 eye, float strength) { if (mistB != null) MistBanks(mistB, mistBanks, time, eye, strength); }

        /// <summary>Small bright wings over the plants: butterflies, dragonflies. tints: one each.</summary>
        protected class Flutter { public StageMesh.QuadBatch b; public Color[] tints; public float[,] home; public float high, size; }
        protected Flutter MakeWings(Transform root, float[,] home, float high, float size, Color[] tints) { return new Flutter { b = Batch("Wings", home.GetLength(0) * 2, Unlit(SoftDotTexture(), Color.white, 2994), root), tints = tints, home = home, high = high, size = size }; }
        protected static void Fly(Flutter f, float time)
        {
            int n = f.home.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                float a = time * 0.28f + i * 2.4f; var at = At(f.home[i, 0] + 2f * Mathf.Sin(a) + 0.5f * Mathf.Sin(a * 3.1f), f.high + 0.45f * Mathf.Sin(a * 2.3f + i) + 0.1f * Mathf.Sin(time * 5f + i), f.home[i, 1] + 0.7f * Mathf.Cos(a * 1.3f));
                float open = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(time * 7f + i * 1.9f));
                for (int s = 0; s < 2; s++) { var side = StageDraw.Right * (s == 0 ? 1f : -1f); f.b.SetLean(i * 2 + s, at + side * (f.size * 0.45f * open), f.size * open, f.size, StageDraw.Right, side * (f.size * 0.2f), f.tints[i % f.tints.Length]); }
            }
            f.b.Apply();
        }

        /// <summary>One picture from a painted sheet of cells by cells, on an upright card. As leaves it is lit like a clump; flat, like the wall it hangs on.
        /// v1 cuts the picture's empty top off (the friezes fill the lower two thirds of their cell).</summary>
        protected static void Picture(StageMesh.Builder b, int cells, int cell, Vector3 foot, float w, float h, Vector3 right, bool flip, Color tint, float low, float high, bool flat = false, float v1 = 1f)
        {
            int i = b.Count; Foliage(b, foot, w, h, right, flip, tint, low, high); float s = 1f / cells, pad = cells == 2 ? 0.004f : 0.006f;
            var face = new Vector3(right.z, 0f, -right.x);
            for (int j = 0; j < 4; j++) { var u = b.uv[i + j]; b.uv[i + j] = new Vector2((cell % cells + pad + u.x * (1f - 2f * pad)) * s, (cell / cells + pad + u.y * (v1 - 2f * pad)) * s); if (flat) b.n[i + j] = face; }
        }

        /// <summary>A tube through points with its own thickness and paint at each, smooth all round: trunks, roots, lianas. swell(angle, t) widens it.</summary>
        protected static void Limb(StageMesh.Builder b, Vector3[] path, System.Func<float, float> thick, System.Func<float, float, float> swell, System.Func<float, float, Color> paint, int sides, float tile)
        {
            int n = path.Length, at = b.Count; float run = 0f; var ring = new Vector3[n, sides + 1];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                var dir = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.7f ? StageDraw.Right : Vector3.up).normalized; var v = Vector3.Cross(dir, u);
                for (int k = 0; k <= sides; k++) { float a = (k % sides) * 2f * Mathf.PI / sides; ring[i, k] = path[i] + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (thick(t) * swell(a, t)); }
            }
            float round = Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * thick(0.5f) / tile));
            for (int i = 0; i < n; i++)
            {
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                for (int k = 0; k <= sides; k++)
                {
                    var along = ring[Mathf.Min(n - 1, i + 1), k] - ring[Mathf.Max(0, i - 1), k]; var about = ring[i, (k + 1) % sides] - ring[i, (k + sides - 1) % sides];
                    var nm = Vector3.Cross(along, about); if (Vector3.Dot(nm, ring[i, k] - path[i]) < 0f) nm = -nm; float len = nm.magnitude;
                    b.v.Add(ring[i, k]); b.n.Add(len > 1e-9f ? nm / len : Vector3.up); b.uv.Add(new Vector2(round * k / sides, run / tile)); b.col.Add(paint(k * 2f * Mathf.PI / sides, i / (n - 1f)));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = at + i * (sides + 1) + k, c = a + sides + 1;
                    // whichever way round the corners face outward
                    bool flip = Vector3.Dot(Vector3.Cross(b.v[c] - b.v[a], b.v[c + 1] - b.v[a]), b.n[a]) < 0f;
                    if (flip) { b.t.Add(a); b.t.Add(c + 1); b.t.Add(c); b.t.Add(a); b.t.Add(a + 1); b.t.Add(c + 1); }
                    else { b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1); }
                }
        }

        /// <summary>A card of leaves: darker at the foot, and its light falls as on a rounded clump, not on a flat board.</summary>
        protected static void Foliage(StageMesh.Builder b, Vector3 foot, float w, float h, Vector3 right, bool flip, Color tint, float low, float high, bool hangs = false)
        {
            int i = b.Count; float v0 = hangs ? 1f : 0f;
            b.Card(foot, w, h, right, new Vector2(flip ? 1f : 0f, v0), new Vector2(flip ? 0f : 1f, 1f - v0));
            var face = new Vector3(right.z, 0f, -right.x);
            for (int k = 0; k < 4; k++)
            {
                bool top = k == 1 || k == 2; float s = k < 2 ? -1f : 1f;
                b.n[i + k] = (-face * -0.55f + right * (s * 0.55f) + Vector3.up * (top ? 0.95f : 0.35f)).normalized;
                b.col[i + k] = Paint(tint, top ? high : low);
            }
        }
    }
}
