using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The kit the rebuilt battle places are made from (31 Dec): modelled pots, baskets, sacks, crates, rocks, rubble, trees, reeds and the like,
    /// each coloured by its corners. Plain things go into one surface (solid) and everything with leaves into another (sprung), so a
    /// whole place's clutter is two draws. Corner colours: rgb paint, alpha the light painted into it.
    /// </summary>
    public abstract partial class StagePlace
    {
        /// <summary>0 low, 1 medium, 2 high; what the clouds do (how dark, size, speed, direction); the two shared surfaces.</summary>
        protected int lod; protected Vector4 overhead; protected Material solid, sprung;

        /// <summary>Call once the air is set (airMist, mistTint, distance, hearths): makes the shared surfaces.</summary>
        protected void StartKit(Near k, int quality, float cloudShade)
        {
            lod = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2); overhead = new Vector4(cloudShade, 13f, 0.5f, 0.25f);
            solid = WornMat(null, null, Color.white, 0f, new Vector4(0.5f, 0.35f, 0.5f, 0.10f), new Color(0.55f, 0.48f, 0.40f), overhead); sprung = LeafMat(null, Color.white, overhead); sprung.SetFloat("_Wind", 1f); k.flat.Add(sprung);
        }

        static readonly Color Grime0 = new Color(0.52f, 0.46f, 0.38f);
        /// <summary>A worn wall, roof or timber surface from one of the city's pictures.</summary>
        protected Material Aged(string tex, Color tint, float bump = 1f, float grime = 1.1f, float streaks = 0.16f) { return WornMat(CityTex.Load(tex), CityTex.LoadNormal(tex), tint, bump, new Vector4(grime, 0.65f, 0.9f, streaks), Grime0, overhead); }
        protected Material Trodden(string tex, string loose, Color tint, float bump, Color earth) { return GroundMat(CityTex.Load(tex), CityTex.LoadNormal(tex), loose == null ? ProtoTextures.Dirt() : (Texture)CityTex.Load(loose), tint, bump, earth, new Vector4(0.42f, 0f, 1f, 0f), overhead); }

        /// <summary>Firelight on the surfaces: up to six fires (set before the surfaces are made).</summary>
        protected void Hearths(float strength, params Vector3[] at) { hearths = new Vector4[Mathf.Min(6, at.Length)]; for (int i = 0; i < hearths.Length; i++) hearths[i] = new Vector4(at[i].x, at[i].y, at[i].z, strength); }

        protected static void Tone(StageMesh.Builder b, int from, Color low, Color high, float y0, float y1) { for (int i = from; i < b.Count; i++) b.col[i] = Color.Lerp(low, high, Mathf.Clamp01((b.v[i].y - y0) / Mathf.Max(0.01f, y1 - y0))); }
        protected static Color Shaded(Color c, float paint, float light) { return new Color(c.r * paint, c.g * paint, c.b * paint, light); }

        /// <summary>A box square to the camera (or turned by yaw), darker at its foot.</summary>
        protected static void Ashlar(StageMesh.Builder b, float side, float foot, float depth, float w, float h, float d, float tile, Color low, Color high, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            int i = b.Count; b.Box(At(side, foot + h * 0.5f, depth), new Vector3(w, h, d), StageDraw.Facing * Quaternion.Euler(pitch, yaw, roll), tile); Tone(b, i, low, high, foot, foot + h);
        }
        protected static void Ashlar(StageMesh.Builder b, float side, float foot, float depth, float w, float h, float d, float tile, Color c, float yaw = 0f) { Ashlar(b, side, foot, depth, w, h, d, tile, Shaded(c, 0.94f, c.a * 0.66f), c, yaw); }

        /// <summary>A turned shape: rings of radius and height from the foot up.</summary>
        protected static void Turned(StageMesh.Builder b, Vector3 foot, float size, int sides, Color low, Color high, params float[] radiusHeight)
        {
            int at = b.Count, n = radiusHeight.Length / 2;
            for (int j = 0; j < n; j++)
            {
                float r = radiusHeight[j * 2] * size, y = radiusHeight[j * 2 + 1] * size, r0 = radiusHeight[Mathf.Max(0, j - 1) * 2], r1 = radiusHeight[Mathf.Min(n - 1, j + 1) * 2], y0 = radiusHeight[Mathf.Max(0, j - 1) * 2 + 1], y1 = radiusHeight[Mathf.Min(n - 1, j + 1) * 2 + 1];
                for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2f / sides; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); b.v.Add(foot + o * r + Vector3.up * y); b.n.Add((o * (y1 - y0 + 1e-4f) - Vector3.up * (r1 - r0)).normalized); b.uv.Add(new Vector2(i / (float)sides, y)); b.col.Add(Color.Lerp(low, high, j / (n - 1f))); }
            }
            for (int j = 0; j < n - 1; j++) for (int i = 0; i < sides; i++) { int q = at + j * (sides + 1) + i, r = q + sides + 1; b.t.Add(q + 1); b.t.Add(r + 1); b.t.Add(r); b.t.Add(q + 1); b.t.Add(r); b.t.Add(q); }
        }

        protected static readonly Color Clay = new Color(0.74f, 0.42f, 0.27f), Straw = new Color(0.80f, 0.64f, 0.36f), Cream = new Color(0.97f, 0.92f, 0.82f), Timber = new Color(0.50f, 0.34f, 0.21f), Rock = new Color(0.60f, 0.58f, 0.55f);

        /// <summary>A round-bellied jar with a painted band.</summary>
        protected static void Jar(StageMesh.Builder b, Vector3 foot, float h, int sides, Color clay, Color band)
        {
            Turned(b, foot, h, sides, Shaded(clay, 0.72f, 0.55f), Shaded(clay, 0.95f, 0.85f), 0.20f, 0f, 0.36f, 0.22f, 0.40f, 0.42f); Turned(b, foot, h, sides, Shaded(band, 1f, 0.9f), Shaded(band, 1f, 0.95f), 0.402f, 0.42f, 0.395f, 0.54f);
            Turned(b, foot, h, sides, Shaded(clay, 0.98f, 0.95f), Shaded(clay, 1.05f, 1f), 0.395f, 0.54f, 0.30f, 0.74f, 0.17f, 0.86f, 0.24f, 1f); Turned(b, foot, h, sides, new Color(0.10f, 0.07f, 0.05f, 0.4f), new Color(0.06f, 0.04f, 0.03f, 0.3f), 0.235f, 0.995f, 0.14f, 0.93f, 0.001f, 0.90f);
        }

        /// <summary>A woven basket heaped with something round.</summary>
        protected static void Basket(StageMesh.Builder b, Vector3 foot, float r, int sides, int seed, Color fill)
        {
            Turned(b, foot, r, sides, Shaded(Straw, 0.55f, 0.5f), Shaded(Straw, 0.85f, 0.85f), 0.74f, 0f, 0.90f, 0.34f); Turned(b, foot, r, sides, Shaded(new Color(0.60f, 0.28f, 0.16f), 1f, 0.9f), Shaded(new Color(0.60f, 0.28f, 0.16f), 1f, 0.9f), 0.905f, 0.34f, 0.935f, 0.46f); Turned(b, foot, r, sides, Shaded(Straw, 0.9f, 0.9f), Shaded(Straw, 1.1f, 1f), 0.935f, 0.46f, 1f, 0.74f, 0.90f, 0.78f);
            int n = sides <= 7 ? 5 : 8; for (int i = 0; i < n; i++) { float a = i * 2.39996f + seed, d = 0.62f * Mathf.Sqrt((i + 0.2f) / n); Ball(b, foot + new Vector3(Mathf.Sin(a) * d * r, r * (0.84f + 0.22f * (1f - d)), Mathf.Cos(a) * d * r), r * 0.29f, 5, fill * (0.85f + 0.25f * Hash(i + seed * 1.3f))); }
        }

        protected static void Ball(StageMesh.Builder b, Vector3 mid, float r, int sides, Color c, float squash = 1f) { float q = squash; Turned(b, mid - Vector3.up * (r * q), r, sides, Shaded(c, 0.62f, 0.55f), Shaded(c, 1.05f, 1f), 0.05f, 0f, 0.78f, 0.38f * q, 1f, 1f * q, 0.72f, 1.68f * q, 0.02f, 2f * q); }

        /// <summary>A full sack, tied at the neck.</summary>
        protected static void Sack(StageMesh.Builder b, Vector3 foot, float h, int sides, Color cloth) { Turned(b, foot, h, sides, Shaded(cloth, 0.62f, 0.5f), Shaded(cloth, 1f, 1f), 0.34f, 0f, 0.47f, 0.18f, 0.46f, 0.46f, 0.30f, 0.72f, 0.09f, 0.80f, 0.17f, 0.93f, 0.02f, 0.95f); }

        /// <summary>A plank box with its corner battens.</summary>
        protected static void Crate(StageMesh.Builder b, Vector3 foot, float w, float h, float yaw, Color wood)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); int i = b.Count; b.Box(foot + Vector3.up * (h * 0.5f), new Vector3(w * 0.94f, h * 0.96f, w * 0.94f), q, 1f); Tone(b, i, Shaded(wood, 0.55f, 0.5f), Shaded(wood, 0.86f, 0.9f), foot.y, foot.y + h); i = b.Count;
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) b.Box(foot + q * new Vector3(x * w * 0.45f, h * 0.5f, z * w * 0.45f), new Vector3(w * 0.13f, h, w * 0.13f), q, 1f);
            for (int e = 0; e < 2; e++) for (int s = -1; s <= 1; s += 2) { float y = e == 0 ? h * 0.07f : h * 0.93f; b.Box(foot + q * new Vector3(0f, y, s * w * 0.47f), new Vector3(w * 0.80f, h * 0.13f, w * 0.06f), q, 1f); b.Box(foot + q * new Vector3(s * w * 0.47f, y, 0f), new Vector3(w * 0.06f, h * 0.13f, w * 0.80f), q, 1f); }
            Tone(b, i, Shaded(wood, 0.78f, 0.6f), Shaded(wood, 1.12f, 1f), foot.y, foot.y + h);
        }

        /// <summary>A rock with flat faces and a lit top.</summary>
        protected static void Boulder(StageMesh.Builder b, Vector3 at, float r, float h, int seed, Color c, float moss = 0f)
        {
            int i = b.Count; Stone(b, at, r, h, seed); var green = new Color(0.34f, 0.44f, 0.20f);
            for (; i < b.Count; i++) { float u = Mathf.Clamp01((b.v[i].y - at.y) / h); var d = b.v[i] - at; d.y *= r / h; b.n[i] = (b.n[i] * 0.55f + d.normalized * 0.55f).normalized; var p = Color.Lerp(c, green, moss * Mathf.Clamp01(b.n[i].y * 1.3f)); b.col[i] = Shaded(p, 0.80f + 0.28f * u, 0.45f + 0.55f * u); }
        }

        /// <summary>Broken masonry thrown in a heap.</summary>
        protected static void Rubble(StageMesh.Builder b, Vector3 at, float r, int count, int seed, Color c)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f + seed, d = r * Mathf.Sqrt((i + 0.4f) / count), s = r * (0.20f + 0.22f * Hash(seed + i * 1.7f)); int k = b.Count; float y = (1f - d / r) * r * 0.42f; var p = at + new Vector3(Mathf.Sin(a) * d, y + s * 0.3f, Mathf.Cos(a) * d);
                b.Box(p, new Vector3(s * (0.9f + 0.9f * Hash(i * 3.3f + seed)), s * 0.72f, s), Quaternion.Euler(Hash(i + seed) * 60f - 30f, Hash(i * 2.1f) * 180f, Hash(i * 5.7f + seed) * 60f - 30f), 1f); var tint = c * (0.85f + 0.3f * Hash(i * 4.9f + seed)); Tone(b, k, Shaded(tint, 0.7f, 0.45f), Shaded(tint, 1f, 1f), at.y, at.y + r * 0.7f);
            }
        }

        protected static void Beam(StageMesh.Builder b, Vector3 from, Vector3 to, float r0, float r1, int sides, Color c0, Color c1) { int i = b.Count; var d = to - from; b.Frustum(from, r0, r1, d.magnitude, sides, 1f, true, Quaternion.FromToRotation(Vector3.up, d.normalized)); for (; i < b.Count; i++) { float u = Vector3.Dot(b.v[i] - from, d) / d.sqrMagnitude; b.col[i] = Color.Lerp(c0, c1, u); } }

        /// <summary>A round column with a base and a cap.</summary>
        protected static void Column(StageMesh.Builder shaft, StageMesh.Builder ends, Vector3 foot, float r, float h, int sides, Color c, Color end)
        {
            int i = shaft.Count; shaft.Frustum(foot, r, r * 0.92f, h, sides, 2.2f, false, Quaternion.identity); Tone(shaft, i, Shaded(c, 0.9f, 0.6f), c, foot.y, foot.y + h); i = ends.Count;
            ends.Frustum(foot, r * 1.5f, r * 1.4f, r * 0.6f, sides, 2f, true, Quaternion.identity); ends.Frustum(foot + Vector3.up * (h - r * 0.9f), r * 1.05f, r * 1.55f, r * 0.9f, sides, 2f, true, Quaternion.identity); for (; i < ends.Count; i++) ends.col[i] = end;
        }

        // ================================================================ things that grow

        protected static readonly Color GreenLow = new Color(0.13f, 0.27f, 0.12f), GreenHigh = new Color(0.47f, 0.64f, 0.26f);

        /// <summary>A tree: a bending trunk, two or three limbs, a crown of leaves on each.</summary>
        protected static void Tree(StageMesh.Builder bark, StageMesh.Builder leaves, Vector3 foot, float h, float spread, int seed, int lod, Color low, Color high, Color wood, Vector3 eye)
        {
            var bend = new Vector3(Hash(seed) - 0.5f, 0f, Hash(seed * 2.3f) - 0.5f) * (h * 0.16f); var top = foot + bend + Vector3.up * (h * 0.58f); Beam(bark, foot, foot + bend * 0.35f + Vector3.up * (h * 0.3f), h * 0.062f, h * 0.045f, 7, Shaded(wood, 0.6f, 0.5f), Shaded(wood, 1f, 0.9f)); Beam(bark, foot + bend * 0.35f + Vector3.up * (h * 0.29f), top, h * 0.045f, h * 0.03f, 7, Shaded(wood, 1f, 0.9f), Shaded(wood, 0.8f, 0.7f));
            int n = lod == 0 ? 2 : 3;
            for (int i = 0; i < n; i++) { float a = i * 2.2f + seed; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (spread * 0.5f); var c = top + o + Vector3.up * (h * (0.16f + 0.12f * (i % 2))); Beam(bark, top - Vector3.up * 0.2f, c, h * 0.024f, h * 0.012f, 5, Shaded(wood, 0.8f, 0.7f), Shaded(wood, 0.7f, 0.5f)); Crown(leaves, c, new Vector3(spread * 0.62f, spread * 0.46f, spread * 0.58f), lod == 0 ? 20 : lod == 1 ? 30 : 38, seed * 3 + i, low, high, eye); }
        }

        /// <summary>A dead tree: bare limbs.</summary>
        protected static void DeadTree(StageMesh.Builder bark, Vector3 foot, float h, int seed, Color wood)
        {
            var bend = new Vector3(Hash(seed) - 0.5f, 0f, 0f) * (h * 0.3f); var mid = foot + bend * 0.5f + Vector3.up * (h * 0.45f); var c0 = Shaded(wood, 0.7f, 0.5f); var c1 = Shaded(wood, 1f, 0.9f); Beam(bark, foot, mid, h * 0.05f, h * 0.034f, 7, c0, c1);
            for (int i = 0; i < 4; i++) { float a = i * 1.9f + seed; var o = new Vector3(Mathf.Sin(a), 0.9f + 0.4f * Hash(i + seed), Mathf.Cos(a) * 0.5f) * (h * 0.26f); var e = mid + o; Beam(bark, mid - Vector3.up * (h * 0.04f * i), e, h * 0.024f, h * 0.012f, 5, c1, c0); Beam(bark, e, e + new Vector3(Mathf.Sin(a + 0.9f), 0.7f, 0f) * (h * 0.16f), h * 0.011f, 0.01f, 4, c0, c0); Beam(bark, e, e + new Vector3(Mathf.Sin(a - 0.9f), 0.9f, 0f) * (h * 0.14f), h * 0.010f, 0.01f, 4, c0, c0); }
        }

        /// <summary>A palm: a ringed, leaning trunk and a head of fronds cut into leaflets.</summary>
        protected static void Palm(StageMesh.Builder bark, StageMesh.Builder leaves, Vector3 foot, float h, float lean, int seed, int lod)
        {
            var wood = new Color(0.52f, 0.40f, 0.27f); var p = foot; const int N = 5; var right = StageDraw.Right; for (int i = 0; i < N; i++) { float u = (i + 1f) / N; var q = foot + Vector3.up * (h * u) + right * (lean * u * u); Beam(bark, p, q, h * (0.040f - 0.012f * i / N), h * (0.032f - 0.012f * i / N), 7, Shaded(wood, 0.72f, 0.5f + 0.4f * u), Shaded(wood, 1.05f, 0.6f + 0.4f * u)); p = q; }
            int fronds = lod == 0 ? 8 : 11;
            for (int i = 0; i < fronds; i++) { float a = i * Mathf.PI * 2f / fronds + seed; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Frond(leaves, p, o + Vector3.up * (0.35f + 0.5f * Hash(i * 1.7f + seed)), h * 0.40f, lod == 0 ? 5 : 8, new Color(0.14f, 0.32f, 0.12f), Color.Lerp(new Color(0.44f, 0.62f, 0.22f), new Color(0.66f, 0.68f, 0.28f), Hash(i * 2.9f))); }
            for (int i = 0; i < 3; i++) Ball(bark, p + new Vector3(Mathf.Sin(i * 2.1f), -0.5f, Mathf.Cos(i * 2.1f)) * (h * 0.045f), h * 0.032f, 6, new Color(0.46f, 0.30f, 0.16f));
        }

        /// <summary>A feather-leaf: a drooping rib with leaflets down both sides.</summary>
        protected static void Frond(StageMesh.Builder b, Vector3 foot, Vector3 dir, float len, int pairs, Color low, Color high)
        {
            dir.Normalize(); var flat = new Vector3(dir.x, 0f, dir.z); if (flat.sqrMagnitude < 1e-4f) flat = Vector3.right; flat.Normalize(); var side = Vector3.Cross(Vector3.up, flat); System.Func<float, Vector3> on = t => foot + (dir * t + (flat * 0.15f - Vector3.up * 0.55f) * (t * t)) * len;
            for (int i = 0; i < pairs; i++) { float t = (i + 0.8f) / pairs, w = len * 0.40f * Mathf.Sin(Mathf.PI * (0.18f + 0.74f * t)); var p = on(t * 0.96f); var run = (on(t) - on(t - 0.1f)).normalized; for (int s = -1; s <= 1; s += 2) Blade(b, p, side * s + run * 0.75f, -Vector3.up * 0.30f, w, len / pairs * 0.42f, LeafShape, 2, Vector3.up, 0.25f, q => Lit01(Color.Lerp(low, high, 0.35f + 0.65f * q), 0.55f + 0.45f * t)); }
            Blade(b, on(0.9f), run0(on), Vector3.zero, len * 0.2f, len * 0.03f, LeafShape, 2, Vector3.up, 0.25f, q => Lit01(high, 1f));
        }
        static Vector3 run0(System.Func<float, Vector3> on) { return (on(1f) - on(0.9f)).normalized; }

        /// <summary>A fern: fronds from one root.</summary>
        protected static void Fern(StageMesh.Builder b, Vector3 foot, float h, int fronds, int seed, int lod, Color low, Color high) { for (int i = 0; i < fronds; i++) { float a = i * Mathf.PI * 2f / fronds + seed; Frond(b, foot, new Vector3(Mathf.Sin(a), 1.1f + 0.5f * Hash(i + seed), Mathf.Cos(a)), h * (0.95f + 0.3f * Hash(i * 2.1f + seed)), lod == 0 ? 4 : 6, low, Color.Lerp(high * 0.85f, high, Hash(i * 3.7f + seed))); } }

        /// <summary>Reeds and cattails.</summary>
        protected static void Reeds(StageMesh.Builder b, Vector3 foot, float h, float r, int stems, int seed, Color low, Color high)
        {
            for (int i = 0; i < stems; i++)
            {
                float a = i * 2.39996f + seed, d = r * Mathf.Sqrt((i + 0.3f) / stems); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var at = foot + o * d; float mine = h * (0.72f + 0.4f * Hash(i * 1.3f + seed));
                Blade(b, at, Vector3.up + o * (0.06f + 0.22f * Hash(i * 2.7f + seed)), o * 0.16f - Vector3.up * 0.05f, mine, h * 0.017f + 0.012f, SwordShape, 3, o + Vector3.up * 0.3f - StageDraw.Away * 0.6f, 0.15f, t => Lit01(Color.Lerp(low, high, t), 0.4f + 0.6f * t));
                if (i % 4 == 0) { var top = at + o * (mine * 0.06f) + Vector3.up * (mine * 0.92f); int k = b.Count; b.Frustum(at, 0.012f, 0.010f, mine * 0.92f, 4, 1f, false, Quaternion.FromToRotation(Vector3.up, (top - at).normalized)); for (; k < b.Count; k++) b.col[k] = Shaded(high, 0.8f, 0.8f); b.Frustum(top, 0.04f, 0.035f, h * 0.15f, 5, 1f, true, Quaternion.identity); for (; k < b.Count; k++) b.col[k] = new Color(0.40f, 0.24f, 0.13f, 0.95f); }
            }
        }

        /// <summary>A maize plant: stalk, arching leaves, an ear, a tassel.</summary>
        protected static void Maize(StageMesh.Builder b, Vector3 foot, float h, int leaves, int seed, Color low, Color high)
        {
            int k = b.Count; b.Frustum(foot, h * 0.020f, h * 0.012f, h * 0.90f, 4, 1f, false, Quaternion.identity); Tone(b, k, Shaded(low, 1f, 0.35f), Shaded(high, 0.9f, 0.9f), foot.y, foot.y + h * 0.9f);
            for (int i = 0; i < leaves; i++) { float a = (i % 2) * Mathf.PI + Hash(seed + i * 0.7f) * 1.2f + seed, u = (i + 0.6f) / leaves; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = Color.Lerp(low, high, 0.45f + 0.55f * u); Blade(b, foot + Vector3.up * (h * (0.12f + 0.66f * u)), o * 0.75f + Vector3.up, o * 0.35f - Vector3.up * 0.62f, h * (0.46f - 0.12f * Mathf.Abs(u - 0.4f)), h * 0.030f, SwordShape, 3, Vector3.up - o * 0.3f, 0.3f, t => Lit01(c * (1f + 0.15f * t), 0.35f + 0.45f * u + 0.2f * t)); }
            if (seed % 2 == 0) Blade(b, foot + Vector3.up * (h * 0.46f), new Vector3(Mathf.Sin(seed), 1.6f, Mathf.Cos(seed)), Vector3.zero, h * 0.17f, h * 0.030f, LeafShape, 2, -StageDraw.Away, 0.5f, t => Lit01(Color.Lerp(new Color(0.58f, 0.66f, 0.28f), new Color(0.98f, 0.78f, 0.28f), t), 0.95f));
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + seed; Blade(b, foot + Vector3.up * (h * 0.88f), new Vector3(Mathf.Sin(a) * 0.45f, 1f, Mathf.Cos(a) * 0.45f), Vector3.zero, h * 0.16f, h * 0.010f, LeafShape, 1, -StageDraw.Away, 0f, t => Lit01(new Color(0.88f, 0.74f, 0.40f), 1f)); }
        }

        /// <summary>A mountain pine: tiers of drooping boughs.</summary>
        protected static void Pine(StageMesh.Builder bark, StageMesh.Builder b, Vector3 foot, float h, int seed, int lod, Color low, Color high, float snow)
        {
            Beam(bark, foot, foot + Vector3.up * (h * 0.9f), h * 0.035f, h * 0.008f, 6, new Color(0.26f, 0.19f, 0.14f, 0.5f), new Color(0.34f, 0.25f, 0.18f, 0.8f)); int tiers = lod == 0 ? 5 : 7;
            for (int t = 0; t < tiers; t++)
            {
                float u = t / (float)tiers, y = h * (0.16f + 0.80f * u), r = h * 0.27f * (1f - u * 0.90f); int n = lod == 0 ? 6 : 8;
                for (int i = 0; i < n; i++) { float a = (i + t * 0.5f) * Mathf.PI * 2f / n + seed; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = Color.Lerp(low, high, 0.3f + 0.5f * u + 0.3f * Hash(i * 1.9f + t + seed)); var tip = Color.Lerp(c, new Color(0.94f, 0.97f, 1f), snow); Blade(b, foot + Vector3.up * y, o + Vector3.up * 0.15f, -Vector3.up * 0.48f, r * (0.9f + 0.25f * Hash(i * 3.1f + t)), r * 0.46f, LeafShape, 2, Vector3.up, 0.35f, q => Lit01(Color.Lerp(c * 0.8f, tip, q), 0.45f + 0.3f * u + 0.25f * q)); }
            }
        }

        /// <summary>A canoe: a hollow hull with raised ends. yaw is its heading against the camera's left-right.</summary>
        protected static void Canoe(StageMesh.Builder b, Vector3 mid, float len, float yaw, Color wood)
        {
            const int N = 8; var q = StageDraw.Facing * Quaternion.Euler(0f, yaw, 0f); int at = b.Count;
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N * 2f - 1f, w = len * 0.105f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - u * u * u * u)), rise = len * 0.075f * u * u * u * u, high = len * 0.085f;
                float[,] ring = { { -w * 0.45f, rise * 0.7f }, { -w, high + rise }, { -w * 0.80f, high + rise }, { -w * 0.35f, high * 0.25f + rise * 0.8f }, { w * 0.35f, high * 0.25f + rise * 0.8f }, { w * 0.80f, high + rise }, { w, high + rise }, { w * 0.45f, rise * 0.7f } };
                for (int j = 0; j < 8; j++) { b.v.Add(mid + q * new Vector3(u * len * 0.5f, ring[j, 1], ring[j, 0])); var n = j < 2 ? new Vector3(0f, 0.1f, -1f) : j == 2 || j == 5 ? Vector3.up : j == 3 ? new Vector3(0f, 0.6f, 0.8f) : j == 4 ? new Vector3(0f, 0.6f, -0.8f) : new Vector3(0f, 0.1f, 1f); b.n.Add(q * n.normalized); b.uv.Add(new Vector2(u, j)); b.col.Add(j == 3 || j == 4 ? Shaded(wood, 0.45f, 0.45f) : j == 0 || j == 7 ? Shaded(wood, 0.6f, 0.55f) : Shaded(wood, 1.1f, 1f)); }
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < 7; j++) { int a = at + i * 8 + j, c = a + 8; b.t.Add(a); b.t.Add(a + 1); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(c); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1); b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); }
        }

        /// <summary>A rope or line sagging between two points.</summary>
        protected static void Rope(StageMesh.Builder b, Vector3 a, Vector3 c, float sag, float r, int parts, Color color) { var p = a; for (int i = 1; i <= parts; i++) { float t = i / (float)parts; var q = Vector3.Lerp(a, c, t) - Vector3.up * (sag * 4f * t * (1f - t)); Beam(b, p, q, r, r, 4, color, color); p = q; } }

        /// <summary>A hide-headed drum with cords.</summary>
        protected static void Drum(StageMesh.Builder b, Vector3 foot, float h, int sides, Color wood, Color band)
        {
            Turned(b, foot, h, sides, Shaded(wood, 0.6f, 0.5f), Shaded(wood, 1f, 0.95f), 0.30f, 0f, 0.28f, 0.2f, 0.36f, 0.86f); Turned(b, foot, h, sides, Shaded(band, 1f, 0.95f), Shaded(band, 1f, 1f), 0.38f, 0.84f, 0.385f, 0.94f, 0.37f, 0.98f); Turned(b, foot, h, sides, new Color(0.90f, 0.80f, 0.62f, 1f), new Color(0.96f, 0.88f, 0.70f, 1f), 0.37f, 0.98f, 0.20f, 1f, 0.001f, 1.005f);
        }
    }
}
