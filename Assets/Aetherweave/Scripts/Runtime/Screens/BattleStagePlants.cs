using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Modelled plants and featherwork for the battle places (Kyle, 31 Dec, on the temple plaza: no "flat fan and plant textures in the background").
    /// Every leaf, petal and feather is a small folded blade of its own, coloured by its corners and drawn with one plain leaf surface
    /// (LeafMat with no picture), so a whole place's plants are one draw.
    /// </summary>
    public abstract partial class StagePlace
    {
        /// <summary>A leaf, petal or feather: it runs from its foot along dir and bends toward bend, folded along its rib. wide(t) is its half width from foot (0) to tip (1); up is the side that takes the light.</summary>
        protected static void Blade(StageMesh.Builder b, Vector3 foot, Vector3 dir, Vector3 bend, float length, float half, System.Func<float, float> wide, int segs, Vector3 up, float fold, System.Func<float, Color> paint, bool still = false)
        {
            dir.Normalize(); int at = b.Count;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs; var along = (dir + bend * (2f * t)).normalized; var side = Vector3.Cross(up, along); if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(Vector3.forward, along); side.Normalize();
                var n = Vector3.Cross(along, side).normalized; if (Vector3.Dot(n, up) < 0f) n = -n;
                var p = foot + (dir * t + bend * (t * t)) * length; float w = half * wide(t); var c = paint(t); var tip = new Vector2(0f, still ? 0f : t * Mathf.Min(1f, length)); var rib = c * 1.1f; rib.a = c.a;
                b.v.Add(p - side * w + n * (w * fold)); b.n.Add((n + side * (fold * 0.8f)).normalized); b.uv.Add(tip); b.col.Add(c);
                b.v.Add(p); b.n.Add(n); b.uv.Add(tip); b.col.Add(rib);
                b.v.Add(p + side * w + n * (w * fold)); b.n.Add((n - side * (fold * 0.8f)).normalized); b.uv.Add(tip); b.col.Add(c * new Color(0.88f, 0.88f, 0.88f, 1f));
            }
            for (int i = 0; i < segs; i++) { int r = at + i * 3; bool point = i == segs - 1 && wide(1f) <= 0f; for (int j = 0; j < 2; j++) { int a = r + j; if (point) { b.t.Add(a); b.t.Add(r + 4); b.t.Add(a + 1); continue; } b.t.Add(a); b.t.Add(a + 3); b.t.Add(a + 4); b.t.Add(a); b.t.Add(a + 4); b.t.Add(a + 1); } }
        }

        protected static float LeafShape(float t) { return t >= 1f ? 0f : 0.25f + 0.95f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) * (1f - 0.25f * t); }
        protected static float SwordShape(float t) { return t >= 1f ? 0f : (0.75f + 0.6f * t) * (1f - t * t * t); }
        protected static float FeatherShape(float t) { return t >= 1f ? 0.34f : 0.34f + 0.80f * t * (1f - Mathf.Pow(t, 5f)) + 0.1f; }

        static Vector3 Times(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        protected static Color Lit01(Color c, float light) { c.a = light; return c; }

        /// <summary>A rosette of stiff pointed leaves, as an agave grows.</summary>
        protected static void Rosette(StageMesh.Builder b, Vector3 foot, float h, int leaves, int seed, Color low, Color high)
        {
            for (int i = 0; i < leaves; i++)
            {
                float a = i * 2.39996f + seed, u = i / (float)leaves, lean = Mathf.Lerp(1.15f, 0.22f, u), len = h * (0.78f + 0.3f * Hash(seed + i * 1.7f)); var outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var c0 = Color.Lerp(low, high, 0.25f * Hash(seed * 3f + i)); var c1 = Color.Lerp(low, high, 0.75f + 0.25f * u);
                Blade(b, foot + outward * (h * 0.05f), outward * lean + Vector3.up, outward * (0.20f * lean) - Vector3.up * (0.16f * lean), len, h * 0.085f, SwordShape, 3, Vector3.up * 0.8f - outward * 0.25f, 0.45f, t => Lit01(Color.Lerp(c0, c1, t), 0.42f + 0.58f * t));
            }
        }

        /// <summary>A flower head of two rings of petals round a boss, facing dir.</summary>
        protected static void Bloom(StageMesh.Builder b, Vector3 at, Vector3 dir, float r, Color petal, Color heart, int petals, int rings = 2)
        {
            dir.Normalize(); var x = Vector3.Cross(dir, Vector3.right); if (x.sqrMagnitude < 0.01f) x = Vector3.Cross(dir, Vector3.forward); x.Normalize(); var y = Vector3.Cross(dir, x);
            for (int ring = 0; ring < rings; ring++) for (int i = 0; i < petals; i++) { float a = (i + ring * 0.5f) * Mathf.PI * 2f / petals; var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); var c = petal * (ring == 0 ? 0.86f : 1.08f); Blade(b, at + dir * (ring * r * 0.12f), o + dir * (ring == 0 ? 0.25f : 0.8f), Vector3.zero, r * (ring == 0 ? 1f : 0.72f), r * 0.34f, LeafShape, 2, dir, 0.25f, t => Lit01(c, 0.65f + 0.35f * t), true); }
            int k = b.Count; b.Frustum(at, r * 0.30f, r * 0.14f, r * 0.34f, rings == 1 ? 4 : 6, 1f, true, Quaternion.FromToRotation(Vector3.up, dir)); for (; k < b.Count; k++) b.col[k] = Lit01(heart, 1f);
        }

        /// <summary>A low clump of leaves with flowers on it.</summary>
        protected static void FlowerClump(StageMesh.Builder b, Vector3 foot, float h, float r, int flowers, int seed, Color petal, Color heart, Vector3 eye)
        {
            var low = new Color(0.16f, 0.30f, 0.13f); var high = new Color(0.46f, 0.62f, 0.24f); int leaves = flowers * 3;
            for (int i = 0; i < leaves; i++) { float a = i * 2.39996f + seed, d = r * Mathf.Sqrt((i + 0.5f) / leaves); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var hi = Color.Lerp(low, high, 0.6f + 0.4f * Hash(seed + i * 2.3f)); Blade(b, foot + o * (d * 0.7f), o * 0.9f + Vector3.up, -Vector3.up * 0.25f + o * 0.2f, h * (0.55f + 0.3f * Hash(i * 1.1f + seed)), h * 0.10f, LeafShape, 2, Vector3.up, 0.3f, t => Lit01(Color.Lerp(low, hi, t), 0.45f + 0.5f * t)); }
            for (int i = 0; i < flowers; i++) { float a = i * 2.39996f + seed * 1.7f, d = r * 0.85f * Mathf.Sqrt((i + 0.3f) / flowers); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var at = foot + o * d + Vector3.up * (h * (0.92f - 0.30f * d / r)); var see = (eye - at).normalized; Bloom(b, at, Vector3.up * 0.9f + o * 0.3f + see * 0.9f, h * 0.23f, petal * (0.88f + 0.2f * Hash(i * 3.1f + seed)), heart, 6, 1); }
        }

        /// <summary>A tuft of grass.</summary>
        protected static void Tuft(StageMesh.Builder b, Vector3 foot, float h, float r, int blades, int seed, Color low, Color high)
        {
            for (int i = 0; i < blades; i++) { float a = i * 2.39996f + seed, d = r * Mathf.Sqrt(Hash(i * 1.9f + seed)); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Blade(b, foot + o * d, o * (0.25f + 0.4f * Hash(i + seed * 2.1f)) + Vector3.up, o * 0.3f - Vector3.up * 0.12f, h * (0.5f + 0.4f * Hash(i * 2.7f + seed)), h * 0.035f, SwordShape, 2, Vector3.up + o * 0.4f, 0.2f, t => Lit01(Color.Lerp(low, high, t), 0.4f + 0.6f * t)); }
        }

        /// <summary>A bush of broad leaves.</summary>
        protected static void Broadleaf(StageMesh.Builder b, Vector3 foot, float h, int leaves, int seed, Color low, Color high)
        {
            for (int i = 0; i < leaves; i++)
            {
                float a = i * 2.39996f + seed, u = i / (float)leaves; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = Color.Lerp(low, high, 0.45f + 0.55f * Hash(i * 1.3f + seed));
                Blade(b, foot + Vector3.up * (h * (0.10f + 0.38f * u)) + o * (h * 0.07f), o * Mathf.Lerp(1.2f, 0.45f, u) + Vector3.up * (0.5f + 0.5f * u), o * 0.18f - Vector3.up * 0.34f, h * (0.56f + 0.16f * Hash(i * 2.9f + seed)), h * 0.17f, LeafShape, 3, Vector3.up, 0.32f, t => Lit01(Color.Lerp(low, c, 0.35f + 0.65f * t), 0.35f + 0.25f * u + 0.4f * t));
            }
        }

        /// <summary>A crown of leaves: a dark heart with leaves standing off it all round, lit as one round mass.</summary>
        protected static void Crown(StageMesh.Builder b, Vector3 mid, Vector3 size, int leaves, int seed, Color low, Color high, Vector3 eye)
        {
            const int Round = 9, Rows = 5; int at = b.Count; var see = eye - mid; see.y = 0f; see.Normalize();
            for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Round; i++) { float a = i * Mathf.PI * 2f / Round, e = Mathf.PI * (j / (float)Rows - 0.5f); var n = new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)); b.v.Add(mid + Times(n, size) * 0.80f); b.n.Add(n); b.uv.Add(Vector2.zero); b.col.Add(Lit01(Color.Lerp(low, high, 0.22f + 0.15f * n.y), 0.72f + 0.16f * n.y)); }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Round; i++) { int q = at + j * (Round + 1) + i, r = q + Round + 1; b.t.Add(q); b.t.Add(r); b.t.Add(r + 1); b.t.Add(q); b.t.Add(r + 1); b.t.Add(q + 1); }
            for (int i = 0; i < leaves; i++)
            {
                float y = 1f - 1.7f * (i + 0.5f) / leaves, a = i * 2.39996f + seed, s = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var n = new Vector3(s * Mathf.Sin(a), y, s * Mathf.Cos(a)); if (Vector3.Dot(n, see) < -0.35f) continue;      // nobody sees round the back
                var c = Color.Lerp(low, high, Mathf.Clamp01(0.62f + 0.3f * y + 0.35f * (Hash(i * 1.7f + seed) - 0.5f))); float len = (size.x + size.y) * (0.24f + 0.10f * Hash(i * 2.3f + seed));
                int k = b.Count; Blade(b, mid + Times(n, size) * 0.70f, n + Vector3.up * 0.25f + new Vector3(Hash(i + seed) - 0.5f, 0f, Hash(i * 3f + seed) - 0.5f) * 0.9f, -Vector3.up * 0.35f, len, len * 0.27f, LeafShape, 2, n + Vector3.up * 0.3f, 0.3f, t => Lit01(c, 0.72f + 0.14f * y + 0.14f * t));
                for (; k < b.Count; k++) b.n[k] = (b.n[k] * 0.6f + n * 0.7f).normalized;
            }
        }

        /// <summary>Creepers on a wall that faces n: strands that hang from the top edge, or (climbs) grow from its foot.</summary>
        protected static void Creeper(StageMesh.Builder b, Vector3 corner, Vector3 along, Vector3 n, float w, float h, int strands, int seed, bool climbs, Color low, Color high)
        {
            for (int s = 0; s < strands; s++)
            {
                float x = w * (s + 0.2f + 0.6f * Hash(s * 2.1f + seed)) / strands, mine = climbs ? 1f - Mathf.Abs(x / w - 0.5f) * 1.3f : 0.5f + 0.5f * Hash(s * 3.7f + seed), len = h * Mathf.Max(0.3f, mine); int leaves = Mathf.Max(3, Mathf.RoundToInt(len / 0.24f)); var c = Color.Lerp(low, high, 0.2f + 0.6f * Hash(s * 1.3f + seed));
                for (int i = 0; i < leaves; i++)
                {
                    float d = len * (i + 0.5f) / leaves; var p = corner + along * (x + 0.10f * Mathf.Sin(d * 3.1f + s * 2f)) + Vector3.up * (climbs ? d : -d) + n * 0.05f; float side = i % 2 == 0 ? 1f : -1f, size = 0.33f + 0.10f * Hash(i * 1.9f + s + seed);
                    Blade(b, p, along * (side * 0.9f) - Vector3.up * 0.55f + n * 0.55f, -Vector3.up * 0.2f, size, size * 0.36f, LeafShape, 2, n + Vector3.up * 0.5f, 0.3f, t => Lit01(Color.Lerp(low, c, 0.4f + 0.6f * t), 0.62f + 0.33f * t));
                }
            }
        }

        /// <summary>A great feather fan on its pole, facing the way it is turned: three layers of feathers, each curving forward, round a gold and jade boss.</summary>
        protected static void FeatherFan(StageMesh.Builder b, Vector3 foot, float h, Vector3 face, int feathers, int seed)
        {
            face.y = 0f; face.Normalize(); var right = Vector3.Cross(Vector3.up, face); var hub = foot + Vector3.up * (h * 0.46f); float r = h * 0.50f; int k = b.Count;
            b.Frustum(foot - face * 0.05f, h * 0.016f, h * 0.013f, h * 0.46f, 6, 1f, true, Quaternion.identity); b.Frustum(foot, h * 0.06f, h * 0.045f, h * 0.05f, 8, 1f, true, Quaternion.identity); for (; k < b.Count; k++) b.col[k] = new Color(0.50f, 0.31f, 0.17f, 0.85f);
            var teal = new Color(0.10f, 0.56f, 0.52f); var red = new Color(0.82f, 0.20f, 0.14f); var gold = new Color(0.98f, 0.68f, 0.18f); var cream = new Color(0.98f, 0.93f, 0.80f);
            for (int layer = 0; layer < 3; layer++)
            {
                int n = feathers - layer * 3; float len = r * (layer == 0 ? 1f : layer == 1 ? 0.70f : 0.42f), open = 104f * Mathf.Deg2Rad;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(-open, open, i / (n - 1f)), own = 0.94f + 0.10f * Hash(i * 2.3f + layer + seed); var o = right * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a); float twist = (i % 2 == 0 ? 1f : -1f) * 0.16f; var across = right * Mathf.Cos(a) - Vector3.up * Mathf.Sin(a);
                    Color body = layer == 0 ? (i % 2 == 0 ? teal : new Color(0.07f, 0.46f, 0.47f)) : layer == 1 ? (i % 2 == 0 ? red : new Color(0.72f, 0.15f, 0.12f)) : (i % 2 == 0 ? cream : new Color(0.93f, 0.85f, 0.68f)), tip = layer == 0 ? new Color(0.62f, 0.86f, 0.66f) : layer == 1 ? gold : teal; float covered = layer == 0 ? 0.68f : layer == 1 ? 0.60f : 0.35f;
                    Blade(b, hub + o * (r * 0.07f) + face * (0.03f + layer * r * 0.10f + (i % 2) * r * 0.025f), o + face * (0.05f + 0.10f * layer), face * (0.18f - 0.03f * layer), len * own, r * (layer == 0 ? 0.105f : layer == 1 ? 0.092f : 0.072f) * 17f / feathers, FeatherShape, layer == 2 ? 4 : 6, face + across * twist, 0.4f,
                        t => { var c = t > 0.97f ? tip : t > 0.80f ? Color.Lerp(body, tip, 0.85f) : body; return Lit01(c * (0.92f + 0.14f * Hash(i * 5.1f + seed + layer)), Mathf.Lerp(0.38f, 1f, Mathf.SmoothStep(0f, 1f, (t - covered + 0.16f) / 0.28f))); });
                }
            }
            var turn = Quaternion.FromToRotation(Vector3.up, face); var c0 = hub + face * (r * 0.16f); k = b.Count; b.Frustum(c0, r * 0.20f, r * 0.16f, r * 0.07f, 12, 1f, true, turn); for (; k < b.Count; k++) b.col[k] = new Color(1f, 0.74f, 0.22f, 1f);
            b.Frustum(c0 + face * (r * 0.07f), r * 0.115f, r * 0.06f, r * 0.06f, 10, 1f, true, turn); for (; k < b.Count; k++) b.col[k] = new Color(0.16f, 0.62f, 0.54f, 1f);
        }

        /// <summary>A painted clay pot of agave with flowers among it.</summary>
        protected static void Planter(StageMesh.Builder b, Vector3 foot, float h, int detail, int seed, Color petal)
        {
            float r = h * 0.27f, ph = h * 0.40f; int sides = detail == 0 ? 8 : 12, k = b.Count; b.Frustum(foot, r * 0.72f, r, ph, sides, 1f, false, Quaternion.identity); for (; k < b.Count; k++) b.col[k] = new Color(0.93f, 0.87f, 0.76f, b.v[k].y > foot.y + ph * 0.5f ? 1f : 0.62f);
            b.Frustum(foot + Vector3.up * (ph * 0.90f), r * 1.12f, r * 1.12f, ph * 0.16f, sides, 1f, false, Quaternion.identity); for (; k < b.Count; k++) b.col[k] = new Color(0.72f, 0.24f, 0.16f, 1f);
            b.Frustum(foot + Vector3.up * (ph * 0.98f), r * 1.12f, r * 0.55f, 0.01f, sides, 1f, true, Quaternion.identity); for (; k < b.Count; k++) b.col[k] = new Color(0.30f, 0.21f, 0.14f, 0.6f);
            for (int i = 0; i < 10; i++) { float a = (i + 0.5f) * Mathf.PI / 5f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = i % 2 == 0 ? new Color(0.78f, 0.26f, 0.17f) : new Color(0.13f, 0.50f, 0.48f); Blade(b, foot + o * (r * 0.845f) + Vector3.up * (ph * 0.28f), Vector3.up + o * 0.19f, Vector3.zero, ph * 0.50f, r * 0.24f, t => 1f - t, 1, o, 0f, t => Lit01(c, 0.95f), true); }
            var top = foot + Vector3.up * (ph * 0.96f); Rosette(b, top, h * 0.62f, detail == 0 ? 11 : 17, seed, new Color(0.14f, 0.32f, 0.20f), new Color(0.56f, 0.74f, 0.38f));
            for (int i = 0; i < 5; i++) { float a = i * 2.39996f + seed * 1.3f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Bloom(b, top + o * (r * 0.75f) + Vector3.up * (h * (0.14f + 0.06f * (i % 3))), Vector3.up + o * 0.6f - Vector3.forward * 0.6f, h * 0.085f, petal, new Color(1f, 0.82f, 0.30f), 5, 1); }
        }
    }
}
