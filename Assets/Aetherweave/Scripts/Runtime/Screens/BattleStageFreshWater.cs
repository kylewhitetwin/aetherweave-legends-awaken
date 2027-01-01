using UnityEngine;

namespace Aetherweave
{
    /// <summary>The water's edge rebuilt: a fishing shore (palms, drying nets, a jetty, a reed hut) and the causeway (a cut bridged with timber, garden islands, the lake city).</summary>
    public partial class FreshStage
    {
        static float Line(float side) { float o = Mathf.Clamp01((Mathf.Abs(side - 1f) - 11f) / 6f); return 7.7f + 0.55f * Mathf.Sin(side * 0.42f + 0.6f) + 0.3f * Mathf.Sin(side * 1.07f + 2f) + o * 1.7f; }

        void Canoes(Transform root, float[,] at, float level)
        {
            // each on the water, rocking; side, depth, length, heading, 1 = loaded
            var b = new StageMesh.Builder(); int n = at.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                var wood = Color.Lerp(new Color(0.52f, 0.33f, 0.20f), new Color(0.66f, 0.46f, 0.28f), Hash(i * 3f)); var m = At(at[i, 0], level, at[i, 1]); float len = at[i, 2]; Canoe(b, m, len, at[i, 3], wood); var q = StageDraw.Facing * Quaternion.Euler(0f, at[i, 3], 0f);
                if (at[i, 4] > 0.5f) for (int j = 0; j < 3; j++) { var p = m + q * new Vector3((j - 1) * len * 0.17f, len * 0.05f, 0f); if (j == 1) Sack(b, p, 0.55f, 8, new Color(0.84f, 0.74f, 0.54f)); else Basket(b, p, 0.30f, 8, i + j, j == 0 ? new Color(0.62f, 0.70f, 0.76f) : new Color(0.94f, 0.56f, 0.18f)); }
                Beam(b, m + q * new Vector3(len * 0.1f, len * 0.11f, 0.1f), m + q * new Vector3(len * 0.62f, len * 0.03f, -0.35f), 0.03f, 0.05f, 5, Shaded(Timber, 1.1f, 1f), Shaded(Timber, 1.1f, 1f));
            }
            afloat.Add(Piece("Canoes", b.ToMesh("Canoes"), solid, root, false).transform);
        }

        /// <summary>A far shore of round trees, two deep, with low hills behind.</summary>
        void FarShore(float s0, float s1, float depth, float h, int seed)
        {
            int n = Few ? 15 : 27; for (int i = 0; i < n; i++) { float u = i / (n - 1f), s = Mathf.Lerp(s0, s1, u); var hi = Color.Lerp(GreenHigh, new Color(0.62f, 0.66f, 0.30f), Hash(i * 2f + seed)); Crown(G, At(s, h * 0.35f, depth + 3f * Hash(i * 3f + seed)), new Vector3((s1 - s0) / n * 0.95f, h * (0.75f + 0.5f * Hash(i + seed)), 2.4f), Few ? 12 : 22, i + seed, GreenLow, hi, Eye); }
            for (int i = 0; i < 7; i++) { int c = S.Count; float s = Mathf.Lerp(s0 - 10f, s1 + 10f, (i + Hash(i + seed)) / 7f); Stone(S, At(s, -1f, depth + 26f + 8f * Hash(i * 5f)), 17f + 7f * Hash(i * 3f), h * (2.1f + 1.3f * Hash(i * 7f + seed)), i + seed); for (; c < S.Count; c++) { S.col[c] = Shaded(new Color(0.42f, 0.54f, 0.44f), 1f, 0.9f); S.n[c] = (S.n[c] + Vector3.up).normalized; } }
        }

        // ================================================================ the shore

        void Shore(Transform root, int quality)
        {
            OpenAir(root, quality, 38f, 84f, new Color(0.80f, 0.90f, 0.92f), At(-8.2f, 1.8f, 6.3f), At(5.6f, 1.8f, 6.4f), At(13.6f, 1.8f, 5.9f));
            System.Func<float, float, float> high = (s, d) => { float l = Line(s); return d < l - 2.4f ? 0.05f * Wob(s, d, 0.5f, 7f) * Ramp(d, 9f, 4f) : Mathf.Lerp(0f, -0.95f, Ramp(d, l - 2.4f, l + 4f)); };
            // what stands on the sand leaves its shade
            float[,] feet = { { -13.2f, 5.9f, 1.3f }, { 14.9f, 5.4f, 1.4f }, { -4.6f, 6.4f, 2.5f }, { 8.9f, 6.1f, 1.6f }, { 19f, 5f, 3.4f }, { -18f, 4.6f, 2f }, { 2.3f, 6.5f, 0.9f }, { -8.2f, 6.3f, 0.7f }, { 5.6f, 6.4f, 0.7f }, { 13.6f, 5.9f, 0.7f } }; for (int i = 0; i < 10; i++) Darken(feet[i, 0] + 0.5f, feet[i, 1], feet[i, 2], feet[i, 2] * 0.55f, 0.45f);
            var sand = GroundMat(ProtoTextures.Sand(), null, ProtoTextures.Sand(), new Color(0.84f, 0.71f, 0.52f), 0f, new Color(0.56f, 0.45f, 0.32f), new Vector4(0.5f, 0f, 1f, 0f), overhead); k.flat.Add(sand);
            System.Func<float, float, Color> paint = (s, d) => { float l = Line(s), wet = Ramp(d, l - 2.6f, l - 0.7f); return new Color(FloorLight(s, d) * Mathf.Lerp(1f, 0.70f, wet), Mathf.Clamp01(0.12f + 0.9f * Wob(s, d, 0.22f, 9f) + 0.7f * Mathf.Max(0f, Wob(s, d, 1.1f, 3f)) + 0.6f * wet), 0.75f * Ramp(d, l - 1.7f, l - 0.5f), 1f); };
            Terrain(k[sand], -34f, 40f, -14f, 15f, Few ? 1.05f : 0.72f, 3.1f, high, paint); Terrain(k[sand], -90f, -34f, -14f, 15f, 6f, 3.1f, high, paint); Terrain(k[sand], 40f, 100f, -14f, 15f, 6f, 3.1f, high, paint);
            var w = new StageMesh.Builder(); PaintedFloor(w, -36f, 42f, 5.6f, 20f, 1.1f, 5f, (s, d) => new Color(1f, Mathf.Clamp01(1f - (d - Line(s) + 0.6f) / 3.6f), 0f, 1f), -0.17f); PaintedFloor(w, -160f, -36f, 5.6f, 20f, 20f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), -0.17f); PaintedFloor(w, 42f, 170f, 5.6f, 20f, 20f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), -0.17f); PaintedFloor(w, -160f, 170f, 20f, 180f, 20f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), -0.17f);
            Piece("Lake", w.ToMesh("Lake"), Lake(new Color(0.06f, 0.36f, 0.42f), new Color(0.62f, 0.72f, 0.56f)), root, false); Foam(root, Line, -0.13f);
            // palms leaning out over the water, with bushes at their feet
            Palm(S, G, At(-13.6f, 0f, 6.3f), 5.3f, 0.8f, 2, lod); Palm(S, G, At(-15.4f, 0f, 8.2f), 4.6f, -0.8f, 5, lod); Palm(S, G, At(15.4f, 0f, 5.9f), 5.2f, -0.9f, 7, lod); Palm(S, G, At(17.9f, -0.1f, 8.4f), 4.7f, 0.8f, 9, lod); if (!Few) Palm(S, G, At(-20.5f, 0f, 6.5f), 6.6f, 1.2f, 12, lod);
            Fern(G, At(-13.9f, 0f, 4.7f), 1.3f, 9, 3, lod, GreenLow, GreenHigh); Broadleaf(G, At(-12.3f, 0f, 3.1f), 1.4f, 15, 4, GreenLow, GreenHigh); FlowerClump(G, At(-11.9f, 0f, 5.1f), 0.9f, 0.7f, 7, 2, new Color(0.96f, 0.36f, 0.42f), new Color(1f, 0.84f, 0.36f), Eye); Broadleaf(G, At(15.9f, 0f, 3.9f), 1.6f, 15, 9, GreenLow, GreenHigh); Fern(G, At(14.0f, 0f, 4.1f), 1.2f, 9, 8, lod, GreenLow, GreenHigh); FlowerClump(G, At(13.9f, 0f, 2.6f), 0.8f, 0.6f, 6, 7, new Color(1f, 0.72f, 0.22f), new Color(0.84f, 0.36f, 0.12f), Eye); Rosette(G, At(-13.2f, 0f, 0.9f), 1.1f, 14, 6, new Color(0.14f, 0.32f, 0.24f), new Color(0.52f, 0.72f, 0.48f));
            // reeds in beds along the line
            float[,] beds = { { -10.6f, 1.6f }, { -2.0f, 1.0f }, { 4.0f, 1.4f }, { 11.4f, 1.5f }, { 21f, 2.2f }, { -23f, 2.2f }, { 0.9f, 0.9f } }; for (int i = 0; i < 7; i++) for (int j = 0; j < (Few ? 2 : 4); j++) { float s = beds[i, 0] + (Hash(i * 3f + j) - 0.5f) * 2f * beds[i, 1]; Reeds(G, At(s, -0.35f, Line(s) + 0.5f + 1.5f * Hash(i + j * 2.3f)), 1.7f + 0.6f * Hash(j + i * 1.9f), 0.55f, Few ? 9 : 14, i * 5 + j, new Color(0.24f, 0.34f, 0.14f), new Color(0.68f, 0.72f, 0.34f)); }
            Lilies(4.6f, -0.17f, 11.6f, 1.9f, Few ? 7 : 12, 3); Lilies(-7.2f, -0.17f, 11.2f, 1.7f, Few ? 6 : 11, 8);
            for (int i = 0; i < 9; i++) { float s = new[] { -9.0f, -8.1f, 6.9f, 7.8f, 12.6f, -11.8f, 1.9f, 16.9f, -16.4f }[i]; Boulder(S, At(s, -0.25f, Line(s) + 0.1f + 0.8f * Hash(i)), 0.5f + 0.6f * Hash(i * 3f), 0.55f + 0.6f * Hash(i * 2f), i, Rock, 0.45f); }
            // a boat drawn up, with its catch; nets and fish hung to dry; a log; the jetty and the hut beyond
            Canoe(S, At(-4.6f, 0.02f, 6.5f), 5.4f, 12f, new Color(0.58f, 0.37f, 0.22f)); Basket(S, At(-6.9f, 0f, 5.95f), 0.48f, Few ? 8 : 11, 2, new Color(0.62f, 0.72f, 0.80f)); Basket(S, At(-1.3f, 0f, 6.2f), 0.44f, Few ? 8 : 11, 5, new Color(0.62f, 0.72f, 0.80f)); Jar(S, At(-0.5f, 0f, 6.7f), 0.95f, 10, Clay, new Color(0.18f, 0.48f, 0.50f));
            Rack(At(8.9f, 0f, 6.2f), 3.4f, 2.3f, true); Rack(At(-18f, 0f, 4.9f), 3.6f, 2.4f, false); Beam(S, At(1.0f, 0.22f, 6.3f), At(3.6f, 0.26f, 6.8f), 0.25f, 0.16f, 9, Shaded(Timber, 0.8f, 0.8f), Shaded(Timber, 1.1f, 1f)); Basket(S, At(11.5f, 0f, 5.9f), 0.5f, Few ? 8 : 11, 9, new Color(0.96f, 0.60f, 0.42f)); Crate(S, At(12.4f, 0f, 6.3f), 0.85f, 0.7f, 20f, new Color(0.62f, 0.43f, 0.27f)); Jar(S, At(10.6f, 0f, 6.6f), 1.15f, 10, Clay, Cream);
            Jetty(-5.8f, 9.2f, 10f, -0.17f); Hut(At(20.5f, 0f, 8.6f), 3.1f, 2.5f); Canoes(root, new[,] { { 9.6f, 14.2f, 5.2f, 16f, 1f }, { -12.2f, 16.5f, 5.0f, -14f, 0f }, { 1.5f, 21f, 5.0f, 8f, 1f } }, -0.20f);
            Heron(At(2.9f, -0.3f, 9.9f), 1.5f, 1f); Heron(At(12.6f, -0.3f, 10.9f), 1.4f, -1f); if (!Few) Heron(At(-9.4f, -0.3f, 10.4f), 1.35f, 1f);
            FarShore(-60f, 64f, 52f, 4.2f, 3); Crown(G, At(-26f, 0.8f, 30f), new Vector3(4.6f, 2.6f, 2.4f), Few ? 16 : 28, 5, GreenLow, GreenHigh, Eye); Crown(G, At(-20.5f, 0.5f, 31f), new Vector3(3.4f, 2f, 2f), Few ? 12 : 22, 6, GreenLow, GreenHigh, Eye); Palm(S, G, At(-22.5f, -0.2f, 29f), 5.5f, 1.4f, 20, 0);
            // shells, starfish, pebbles; a line of footprints up from the boat
            for (int i = 0; i < (Few ? 26 : 60); i++) { float s = Roll(-15f, 18f), d = Roll(-6.5f, 6f), z = Roll(0.05f, 0.11f); int q = i % 4; if (q == 0) { var c = i % 8 == 0 ? new Color(0.94f, 0.46f, 0.28f) : new Color(0.96f, 0.70f, 0.36f); for (int j = 0; j < 5; j++) { float a = j * 1.2566f + i; Blade(G, At(s, 0.03f, d), new Vector3(Mathf.Sin(a), 0.05f, Mathf.Cos(a)), Vector3.zero, z * 2.2f, z * 0.7f, t => 1f - t * 0.8f, 1, Vector3.up, 0.1f, t => Lit01(c, 0.95f), true); } } else if (q == 1) Ball(S, At(s, z * 0.3f, d), z, 5, new Color(0.99f, 0.94f, 0.88f), 0.5f); else Ball(S, At(s, z * 0.25f, d), z * 1.1f, 5, Rock * (0.8f + 0.4f * Hash(i)), 0.5f); }
            Near8(); if (Ashen) { Smoke(root, 12, -26f, 30f, 18f, 30f, 0f); Blaze(At(-12.2f, 0.3f, 16.4f), 2.4f, 1f); Blaze(At(24f, 1.5f, 27f), 3.4f, 2f); Rubble(S, At(3.2f, 0f, 6.5f), 1.1f, Few ? 6 : 10, 3, new Color(0.30f, 0.24f, 0.21f)); } if (Dark) { Bowl(root, -8.2f, 0f, 6.3f, 0.72f); Bowl(root, 5.6f, 0f, 6.5f, 0.72f); Bowl(root, 13.6f, 0f, 5.9f, 0.72f); }
            SkyPanel(root, Color.white); if (look.mood == StageMood.Mist || look.hour == StageHour.Dawn) LowMist(root, Few ? 5 : 9, 10f, 30f, 0.5f, dice); if (!Night && !Ashen) { SunGlow(root, -22f, 5f, 44f, 22f, 0.36f); Sunbeams(root, new[,] { { -8f, 9f, 2.6f }, { 9f, 11f, 2.8f } }, 0.09f); }
        }

        /// <summary>Dark leaves low in the near corners, so the picture is framed.</summary>
        void Near8() { var lo = new Color(0.08f, 0.17f, 0.10f); var hi = new Color(0.27f, 0.42f, 0.22f); if (Night) { lo = lo * 0.8f; hi = hi * 0.75f; } float[,] c = { { -9.6f, -6.0f, 0f }, { -8.2f, -6.6f, 1f }, { -6.7f, -6.9f, 2f }, { 5.1f, -6.9f, 2f }, { 6.5f, -6.8f, 0f }, { 7.9f, -6.5f, 1f }, { 9.5f, -6.0f, 0f } }; for (int i = 0; i < 7; i++) { var p = At(c[i, 0], 0f, c[i, 1]); float h = FrontHeight(c[i, 1]); if (c[i, 2] < 0.5f) Fern(G, p, h * 0.95f, 8, i, 0, lo, hi); else if (c[i, 2] < 1.5f) Broadleaf(G, p, h * 1.15f, 13, i, lo, hi); else Tuft(G, p, h, 0.6f, 16, i, lo, hi); } }

        /// <summary>The foam where the water ends, and a fainter line behind it.</summary>
        void Foam(Transform root, System.Func<float, float> line, float y)
        {
            var b = new StageMesh.Builder(); var c = new Color(Mathf.Min(1f, AmbientSky.r + Sun.color.r * 0.7f), Mathf.Min(1f, AmbientSky.g + Sun.color.g * 0.7f), Mathf.Min(1f, AmbientSky.b + Sun.color.b * 0.7f), Night ? 0.35f : 0.7f); var solid2 = new Vector2(0.5f, 0.5f);
            for (int q = 0; q < 2; q++) for (float s = -36f; s < 40f; s += 0.55f) { System.Func<float, float> at = x => line(x) - 0.30f + q * 1.35f + 0.16f * Mathf.Sin(x * 2.3f + q * 2f); float w = (q == 0 ? 0.24f : 0.12f) * (0.5f + Hash(s * 1.7f + q)); var c1 = c; c1.a *= q == 0 ? 1f : 0.45f; var c2 = c1; c2.a = 0f; b.ColoredQuad(At(s, y, at(s)), At(s, y, at(s) + w), At(s + 0.55f, y, at(s + 0.55f) + w), At(s + 0.55f, y, at(s + 0.55f)), c1, c2, c2, c1, solid2); }
            Piece("Foam", b.ToMesh("Foam"), Unlit(SoftDotTexture(), Color.white, 2962), root, false);
        }

        /// <summary>A frame of poles: fish hung in rows, or a net thrown over.</summary>
        void Rack(Vector3 mid, float w, float h, bool fish)
        {
            var r = StageDraw.Right * (w * 0.5f); var a = StageDraw.Away * 0.45f; var t0 = Shaded(Timber, 0.75f, 0.6f); var t1 = Shaded(Timber, 1.2f, 1f); for (int e = -1; e <= 1; e += 2) { Beam(S, mid + r * e - a, mid + r * e + a * 0.2f + Vector3.up * h, 0.07f, 0.05f, 6, t0, t1); Beam(S, mid + r * e + a, mid + r * e - a * 0.2f + Vector3.up * h, 0.07f, 0.05f, 6, t0, t1); } Beam(S, mid - r * 1.1f + Vector3.up * (h * 0.96f), mid + r * 1.1f + Vector3.up * (h * 0.96f), 0.05f, 0.05f, 6, t1, t1);
            if (fish) { Beam(S, mid - r + Vector3.up * (h * 0.55f), mid + r + Vector3.up * (h * 0.55f), 0.04f, 0.04f, 5, t1, t1); for (int q = 0; q < 2; q++) for (int i = 0; i < 8; i++) { var p = mid + r * ((i + 0.5f) / 4f - 1f) * 0.94f + Vector3.up * (h * (q == 0 ? 0.94f : 0.53f)); var c = i % 3 == 0 ? new Color(0.96f, 0.62f, 0.44f) : new Color(0.66f, 0.76f, 0.82f); Blade(G, p, -Vector3.up, Vector3.zero, h * 0.27f, h * 0.05f, t => t < 0.2f ? 0.9f - 3f * t : 0.25f + 1.1f * Mathf.Sin(Mathf.PI * (t - 0.15f)), 4, -StageDraw.Away, 0.5f, t => Lit01(c * (0.85f + 0.3f * t), 0.95f)); } return; }
            for (int i = 0; i <= 9; i++) { float u = i / 9f * 2f - 1f; Rope(S, mid + r * (u * 0.95f) + Vector3.up * (h * 0.96f), mid + r * (u * 0.8f) + Vector3.up * (h * 0.24f) - a * 0.8f, -0.06f, 0.014f, 3, Shaded(Straw, 0.9f, 0.9f)); } for (int j = 1; j < 6; j++) { float v = j / 6f; Rope(S, mid - r * (0.95f - 0.15f * v) + Vector3.up * (h * (0.96f - 0.72f * v)) - a * 0.8f * v, mid + r * (0.95f - 0.15f * v) + Vector3.up * (h * (0.96f - 0.72f * v)) - a * 0.8f * v, 0.10f, 0.014f, 6, Shaded(Straw, 0.9f, 0.9f)); } for (int i = 0; i < 6; i++) Ball(S, mid + r * (i / 2.5f - 1f) * 0.8f + Vector3.up * (h * 0.22f) - a * 0.8f, 0.08f, 6, new Color(0.84f, 0.40f, 0.20f));
        }

        void Jetty(float s, float d0, float len, float level)
        {
            for (int i = 0; i < len / 0.42f; i++) Ashlar(S, s + 0.03f * (i % 3 - 1), level + 0.42f, d0 + i * 0.42f, 1.7f, 0.08f, 0.37f, 1f, new Color(0.60f, 0.44f, 0.30f, 1f) * (0.86f + 0.24f * Hash(i * 1.7f)), 2f * Hash(i) - 1f);
            for (int i = 0; i <= 4; i++) for (int e = -1; e <= 1; e += 2) Beam(S, At(s + e * 0.85f, level - 0.8f, d0 + i * len / 4.2f), At(s + e * 0.85f, level + (i % 2 == 0 ? 1.15f : 0.5f), d0 + i * len / 4.2f), 0.10f, 0.09f, 7, Shaded(Timber, 0.5f, 0.5f), Shaded(Timber, 1.1f, 1f)); Basket(S, At(s + 0.3f, level + 0.5f, d0 + 3.4f), 0.36f, 8, 4, new Color(0.62f, 0.72f, 0.80f)); Jar(S, At(s - 0.4f, level + 0.5f, d0 + 6f), 0.8f, 8, Clay, Cream);
        }

        /// <summary>A reed house under a deep thatch.</summary>
        void Hut(Vector3 foot, float r, float h)
        {
            var wall = new Color(0.80f, 0.64f, 0.40f); int i = S.Count; Turned(S, foot, 1f, 14, Shaded(wall, 0.72f, 0.5f), Shaded(wall, 1f, 0.75f), r * 0.86f, 0f, r * 0.84f, h); for (int j = 0; j < 14; j++) { float a = j * Mathf.PI / 7f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (r * 0.87f); Beam(S, foot + o, foot + o + Vector3.up * h, 0.06f, 0.05f, 5, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1f, 0.8f)); }
            var dir = (Eye - foot); dir.y = 0f; dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir); var q = Quaternion.LookRotation(dir); i = S.Count; S.Box(foot + dir * (r * 0.83f) + Vector3.up * (h * 0.40f), new Vector3(1.1f, h * 0.80f, 0.25f), q, 1f); for (; i < S.Count; i++) S.col[i] = new Color(0.13f, 0.09f, 0.07f, 0.6f);
            int rows = Few ? 4 : 6, per = Few ? 16 : 24; Turned(S, foot + Vector3.up * (h * 0.94f), 1f, 14, Shaded(Straw, 0.5f, 0.5f), Shaded(Straw, 0.8f, 0.9f), r * 1.16f, -0.1f, r * 0.62f, r * 0.55f, 0.1f, r * 1.02f);
            for (int j = 0; j < rows; j++) for (int p = 0; p < per; p++) { float a = (p + 0.5f * (j % 2)) * Mathf.PI * 2f / per, u = j / (float)rows; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); if (Vector3.Dot(o, dir) < -0.45f) continue; float rr = r * Mathf.Lerp(0.92f, 0.10f, u); var c = Color.Lerp(new Color(0.70f, 0.54f, 0.28f), new Color(0.98f, 0.82f, 0.48f), Hash(p * 1.9f + j)); Blade(G, foot + o * rr + Vector3.up * (h * 0.94f + r * Mathf.Lerp(0.26f, 1.06f, u)), o * 0.86f - Vector3.up, -Vector3.up * 0.1f, r * 0.56f, r * 0.16f, t => 1f - 0.45f * t, 1, o + Vector3.up, 0.1f, t => Lit01(c * (1.08f - 0.2f * t), 1f - 0.22f * t), true); }
        }

        // ================================================================ the causeway

        void CausewayPlace(Transform root, int quality)
        {
            bool torches = Dark || look.mood == StageMood.Storm; OpenAir(root, quality, 38f, 80f, new Color(0.80f, 0.89f, 0.92f), At(-9.6f, 2.0f, 6.9f), At(-4.3f, 2.0f, 6.9f), At(4.8f, 2.0f, 6.9f), At(10.4f, 2.0f, 6.9f), At(16.6f, 2f, 6.9f), At(-15.8f, 2f, 6.9f));
            const float L = -3.1f, R = 3.6f, N = -5.9f, F = 7.2f, Y = -0.85f; float mid = (N + F) * 0.5f, deep = F - N; var wall = Aged("stone_block_wall", new Color(0.90f, 0.92f, 0.94f), 1f, 0.2f, 0.25f); var plank = Aged("wood_planks", new Color(0.92f, 0.80f, 0.66f), 0.9f, 0.1f, 0.1f); var paving = GroundMat(CityTex.Load("stone_paving"), CityTex.LoadNormal("stone_paving"), ProtoTextures.Dirt(), new Color(1.02f, 1.0f, 1.08f), 1f, new Color(0.66f, 0.62f, 0.44f), new Vector4(0.34f, 0f, 1f, 0f), overhead); k.flat.Add(paving);
            float[] posts = { -28.5f, -22f, -15.8f, -9.6f, -4.3f, 4.8f, 10.4f, 16.6f, 23f, 29.5f }; foreach (var s in posts) Darken(s + 0.3f, 6.8f, 0.9f, 0.7f, 0.45f);
            System.Func<float, float, Color> paint = (s, d) => { float e = Mathf.Clamp01((Mathf.Abs(d - mid) - 4.6f) / 1.7f), cut = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(s - L), Mathf.Abs(s - R)) / 1.1f); return new Color(FloorLight(s, d) * (1f - 0.25f * e), Mathf.Clamp01(0.16f + 0.55f * e + 0.9f * Wob(s, d, 0.3f, 4f) + 0.5f * Wob(s, d, 0.9f, 2f) + 0.2f * cut), look.mood == StageMood.Storm || look.mood == StageMood.Mist ? Mathf.Clamp01(1.6f * Wob(s, d, 0.4f, 17f)) : 0f, 1f); };
            PaintedFloor(k[paving], -34f, L, N, F, Few ? 0.95f : 0.68f, 2.3f, paint); PaintedFloor(k[paving], R, 40f, N, F, Few ? 0.95f : 0.68f, 2.3f, paint); PaintedFloor(k[paving], -90f, -34f, N, F, 6f, 2.3f, paint); PaintedFloor(k[paving], 40f, 100f, N, F, 6f, 2.3f, paint);
            for (int e = 0; e < 2; e++)
            {
                float s0 = e == 0 ? -90f : R, s1 = e == 0 ? L : 100f, c = (s0 + s1) * 0.5f, w = s1 - s0; var lo = new Color(0.50f, 0.56f, 0.46f, 0.4f); var hi = new Color(1f, 0.98f, 0.94f, 1f); Ashlar(k[wall], c, -1.5f, N + 0.3f, w, 1.58f, 0.7f, 2f, lo, hi); Ashlar(k[wall], c, -1.5f, F - 0.3f, w, 1.9f, 0.8f, 2f, lo, hi); Ashlar(k[wall], e == 0 ? L - 0.5f : R + 0.5f, -1.6f, mid, 1.15f, 1.66f, deep + 0.9f, 2f, lo, hi);
                // kerb stones, some of them gone, grass in the joints
                for (int i = 0; i < 24; i++) { float s = e == 0 ? L - 0.9f - i * 1.28f : R + 0.9f + i * 1.28f; if (Hash(i * 3f + e) < 0.84f) Ashlar(k[wall], s, 0.38f, F - 0.3f, 1.2f, 0.20f + 0.05f * Hash(i), 0.86f, 2f, Shaded(hi, 0.9f, 0.8f), hi, 2f * Hash(i * 2f) - 1f); if (Hash(i * 5f + e) < 0.35f) Tuft(G, At(s + 0.5f, 0f, F - 0.95f), 0.42f, 0.25f, Few ? 7 : 12, i, new Color(0.24f, 0.34f, 0.13f), new Color(0.64f, 0.70f, 0.32f)); if (i < 12 && i % 3 == 1) Creeper(G, At(s - 0.8f, 0.05f, N - 0.08f), StageDraw.Right, -StageDraw.Away, 1.8f, 0.7f, 5, i + e * 7, false, GreenLow, GreenHigh); }
            }
            // the bridge over the cut
            float at = L + 0.02f; for (int i = 0; at < R - 0.2f; i++) { float w = Mathf.Min(0.46f, R - at); var c = new Color(1f, 0.97f, 0.92f, 1f) * (0.80f + 0.34f * Hash(i * 2.7f)); c.a = 1f; int q = k[plank].Count; k[plank].Box(At(at + w * 0.5f, -0.06f + 0.012f * (i * 7 % 4), mid + 0.07f * (i * 5 % 3 - 1)), new Vector3(w - 0.045f, 0.12f, deep - 0.2f), StageDraw.Facing, 1.7f); for (; q < k[plank].Count; q++) { var v = k[plank].v[q]; float d = v.x * 0.5f + (v.z - 0.7f) * 0.8660254f; k[plank].col[q] = Shaded(c, 1f, FloorLight(at, d)); } at += w; }
            for (int i = 0; i < 3; i++) Ashlar(k[plank], (L + R) * 0.5f, -0.42f, N + 1f + i * (deep - 2f) * 0.5f, R - L + 0.6f, 0.24f, 0.32f, 1.5f, new Color(0.6f, 0.55f, 0.5f, 0.6f)); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) Beam(S, At((L + R) * 0.5f + e * 1.6f, -1.9f, N + 1f + i * (deep - 2f) * 0.5f), At((L + R) * 0.5f + e * 1.6f, -0.3f, N + 1f + i * (deep - 2f) * 0.5f), 0.17f, 0.15f, 7, Shaded(Timber, 0.4f, 0.4f), Shaded(Timber, 0.8f, 0.7f));
            for (int i = 0; i < 5; i++) { float s = L + 0.2f + i * (R - L - 0.4f) / 4f; Beam(S, At(s, 0f, F - 0.35f), At(s, 1.15f, F - 0.35f), 0.09f, 0.08f, 7, Shaded(Timber, 0.8f, 0.7f), Shaded(Timber, 1.2f, 1f)); Ball(S, At(s, 1.2f, F - 0.35f), 0.12f, 7, new Color(0.80f, 0.30f, 0.20f)); if (i < 4) { Rope(S, At(s, 1.0f, F - 0.35f), At(s + (R - L - 0.4f) / 4f, 1.0f, F - 0.35f), 0.14f, 0.035f, 4, Shaded(Straw, 1f, 1f)); Rope(S, At(s, 0.55f, F - 0.35f), At(s + (R - L - 0.4f) / 4f, 0.55f, F - 0.35f), 0.10f, 0.03f, 4, Shaded(Straw, 0.9f, 0.95f)); } }
            // posts along the far edge: fires after dark, flags and flower pots by day; travellers' loads set down between them
            bowlStone = wall; for (int i = 0; i < posts.Length; i++) { if (torches && i > 1 && i < 8) Bowl(root, posts[i], 0f, 6.55f, 0.78f); else { Ashlar(k[wall], posts[i], 0f, 6.7f, 0.95f, 0.3f, 0.95f, 1.6f, Color.white); Ashlar(k[wall], posts[i], 0.3f, 6.7f, 0.66f, 1.1f, 0.66f, 1.6f, Color.white); Ashlar(k[wall], posts[i], 1.4f, 6.7f, 0.95f, 0.22f, 0.95f, 1.6f, Color.white); if (i % 2 == 0) Ball(S, At(posts[i], 1.95f, 6.7f), 0.34f, 10, new Color(0.84f, 0.33f, 0.22f)); else FlowerClump(G, At(posts[i], 1.6f, 6.7f), 0.55f, 0.36f, Few ? 4 : 6, i, new Color(1f, 0.62f, 0.16f), new Color(0.8f, 0.3f, 0.1f), Eye); } }
            Cloths(root, new[,] { { -12.7f, 3.9f, 6.9f, 2.4f, 0f }, { -6.9f, 3.9f, 6.9f, 2.4f, 1f }, { 7.6f, 3.9f, 6.9f, 2.4f, 0f }, { 13.5f, 3.9f, 6.9f, 2.4f, 1f }, { 19.8f, 3.9f, 6.9f, 2.4f, 0f }, { -18.9f, 3.9f, 6.9f, 2.4f, 1f } }); for (int i = 0; i < 6; i++) { float s = flags[i, 0]; Beam(S, At(s, 0f, 7.05f), At(s, 4.2f, 7.05f), 0.08f, 0.06f, 7, Shaded(Timber, 0.8f, 0.7f), Shaded(Timber, 1.2f, 1f)); Beam(S, At(s - 0.85f, 3.95f, 7.0f), At(s + 0.85f, 3.95f, 7.0f), 0.045f, 0.045f, 6, new Color(0.94f, 0.72f, 0.30f, 1f), new Color(0.94f, 0.72f, 0.30f, 1f)); Ball(S, At(s, 4.3f, 7.05f), 0.13f, 8, new Color(0.96f, 0.74f, 0.30f)); }
            if (!War) { Basket(S, At(-7.9f, 0f, 6.3f), 0.5f, Few ? 8 : 11, 1, new Color(0.96f, 0.58f, 0.18f)); Sack(S, At(-11.2f, 0f, 6.3f), 0.85f, 9, new Color(0.86f, 0.76f, 0.56f)); Sack(S, At(-11.9f, 0f, 6.1f), 0.7f, 9, new Color(0.80f, 0.68f, 0.50f)); Jar(S, At(6.1f, 0f, 6.3f), 1.0f, 10, Clay, Cream); Jar(S, At(6.9f, 0f, 6.5f), 0.8f, 10, Clay, new Color(0.20f, 0.50f, 0.52f)); Crate(S, At(12.0f, 0f, 6.3f), 0.85f, 0.75f, 14f, new Color(0.62f, 0.44f, 0.28f)); Basket(S, At(12.0f, 0.75f, 6.3f), 0.38f, 8, 7, new Color(0.84f, 0.24f, 0.18f)); Basket(S, At(14.9f, 0f, 6.2f), 0.5f, 9, 9, new Color(0.52f, 0.66f, 0.26f)); }
            else { Stakes(-7.2f, 6.2f); Stakes(-12.4f, 6.1f); Stakes(7.6f, 6.2f); Stakes(13.4f, 6.1f); Rubble(S, At(-5.6f, 0f, 6.5f), 0.9f, Few ? 6 : 10, 2, Rock); Rubble(S, At(18.4f, 0f, 5.6f), 1.5f, Few ? 7 : 12, 7, Rock); }
            // our end corners: reeds and lilies below the near wall
            for (int i = 0; i < 6; i++) { float s = new[] { -9.9f, -8.5f, -7.0f, 5.6f, 7.2f, 8.9f }[i]; Reeds(G, At(s, -1.0f, -6.6f), 1.55f, 0.5f, Few ? 9 : 14, i * 3, new Color(0.10f, 0.20f, 0.10f), new Color(0.36f, 0.46f, 0.22f)); } Lilies(0.3f, Y, -7.3f, 1.4f, 7, 2);
            // the lake: garden islands with their willows, maize and flowers; canoes; the city on its isles
            var w2 = new StageMesh.Builder(); PaintedFloor(w2, -60f, 70f, -14f, 34f, Few ? 3f : 2f, 5f, (s, d) => { float n = Mathf.Max(1f - Mathf.Abs(d - F) / 1.6f, 1f - Mathf.Abs(d - N) / 1.3f); return new Color(d > N && d < F ? 0.45f : 1f, Mathf.Clamp01(n) * 0.6f, 0f, 1f); }, Y); PaintedFloor(w2, -190f, 200f, 34f, 200f, 30f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), Y); PaintedFloor(w2, -190f, -60f, -14f, 34f, 40f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), Y); PaintedFloor(w2, 70f, 200f, -14f, 34f, 40f, 5f, (s, d) => new Color(1f, 0f, 0f, 1f), Y); Piece("Lake", w2.ToMesh("Lake"), Lake(new Color(0.07f, 0.31f, 0.40f), new Color(0.40f, 0.48f, 0.34f)), root, false);
            float[,] isle = { { -13.5f, 15.2f, 5.6f }, { 1.2f, 17.5f, 4.6f }, { 14.2f, 15.8f, 5.6f }, { 27f, 19f, 5f }, { -27.5f, 19f, 5f } }; var soil = new Color(0.42f, 0.29f, 0.19f, 1f);
            for (int i = 0; i < 5; i++)
            {
                float s = isle[i, 0], d = isle[i, 1], r = isle[i, 2]; Ashlar(S, s, Y - 0.3f, d, r * 2f, 0.86f, 3.8f, 1f, soil); for (int j = 0; j < (Few ? 9 : 16); j++) { float x = s - r + (j + 0.5f) * 2f * r / (Few ? 9 : 16); Beam(S, At(x, Y - 0.4f, d - 1.98f), At(x, -0.10f + 0.2f * Hash(j + i), d - 1.98f), 0.07f, 0.06f, 5, Shaded(Timber, 0.5f, 0.5f), Shaded(Timber, 1.1f, 1f)); } Creeper(G, At(s - r, -0.25f, d - 2.05f), StageDraw.Right, -StageDraw.Away, r * 2f, 0.55f, Few ? 9 : 16, i, false, GreenLow, GreenHigh);
                for (int j = 0; j < (Few ? 5 : 9); j++) { float x = s - r + 0.7f + j * (2f * r - 1.4f) / (Few ? 4f : 8f); int q = (i * 2 + j) % 5; if (q < 2) Maize(G, At(x, -0.28f, d - 0.4f + 0.7f * Hash(j)), 2.0f, Few ? 5 : 7, i * 9 + j, GreenLow, GreenHigh); else if (q == 2) FlowerClump(G, At(x, -0.28f, d - 1.1f), 0.9f, 0.6f, Few ? 4 : 7, j + i, new Color(1f, 0.60f, 0.14f), new Color(0.82f, 0.32f, 0.10f), Eye); else if (q == 3) Broadleaf(G, At(x, -0.28f, d - 0.9f), 1.1f, Few ? 9 : 14, j, GreenLow, GreenHigh); else FlowerClump(G, At(x, -0.28f, d - 1f), 0.85f, 0.55f, Few ? 4 : 6, j * 3, new Color(0.90f, 0.26f, 0.40f), new Color(1f, 0.82f, 0.30f), Eye); }
                if (i != 1) Tree(S, G, At(s + (i % 2 == 0 ? -0.5f : 0.6f) * r, -0.3f, d + 1f), 5.2f, 3.2f, i * 3 + 1, 0, GreenLow, new Color(0.60f, 0.72f, 0.30f), new Color(0.52f, 0.38f, 0.26f), Eye);
            }
            Canoes(root, new[,] { { -7.2f, 10.2f, 5.2f, 6f, 1f }, { 8.4f, 11.0f, 5.2f, -9f, 1f }, { 20.5f, 12.4f, 5f, 12f, 0f }, { -19.5f, 12f, 5f, -6f, 0f } }, Y - 0.05f); Heron(At(5.1f, -0.28f, 16.6f), 1.35f, -1f); Heron(At(-9.4f, -0.28f, 14f), 1.3f, 1f); Lilies(-1.8f, Y, 10.6f, 2.0f, Few ? 7 : 12, 4); Lilies(15f, Y, 10.4f, 1.8f, Few ? 6 : 10, 6);
            LakeCity(root, wall, Y);
            if (War) { Smoke(root, 18, -30f, 36f, 24f, 44f, 1f); float[,] f = { { -24f, 2.6f, 33f, 3.8f }, { -9f, 2.2f, 36f, 3.2f }, { 12f, 2.6f, 34f, 4f }, { 29f, 2.4f, 35f, 3.4f }, { -6.6f, -0.5f, 10.3f, 1.8f } }; for (int i = 0; i < 5; i++) Blaze(At(f[i, 0], f[i, 1], f[i, 2]), f[i, 3], i * 1.3f); }
            SkyPanel(root, Color.white); if (look.mood == StageMood.Mist || look.hour == StageHour.Dawn) LowMist(root, Few ? 5 : 9, 10f, 30f, 0.1f, dice); if (!Night && !Ashen) { SunGlow(root, -24f, 5f, 44f, 22f, 0.36f); wings = Few ? null : MakeWings(root, new[,] { { -8f, 8f }, { 7f, 9f } }, 1.4f, 0.24f, new[] { new Color(1f, 0.70f, 0.2f), new Color(0.5f, 0.8f, 1f) }); }
        }

        /// <summary>Crossed stakes with a bar.</summary>
        void Stakes(float s, float d) { for (int j = -1; j <= 1; j++) for (int e = -1; e <= 1; e += 2) Beam(S, At(s + j * 0.7f - e * 0.45f, 0f, d), At(s + j * 0.7f + e * 0.40f, 1.6f, d + 0.15f), 0.10f, 0.03f, 6, Shaded(Timber, 0.7f, 0.6f), Shaded(Timber, 1.25f, 1f)); Beam(S, At(s - 1.3f, 0.85f, d + 0.1f), At(s + 1.3f, 0.82f, d + 0.1f), 0.08f, 0.08f, 6, Shaded(Timber, 0.9f, 0.9f), Shaded(Timber, 0.9f, 0.9f)); }

        /// <summary>The lake city on its isles behind the water: real houses, its great temple, trees.</summary>
        void LakeCity(Transform root, Material stone, float level)
        {
            var wall = Aged("plaster_wall", new Color(1.02f, 1.10f, 1.20f), 0f, 0.3f, 0.14f); var trim = Aged("roof_red", new Color(0.92f, 0.92f, 0.92f), 0f, 0.1f, 0.1f); var pane = WornMat(CityTex.Load("window"), null, new Color(0.86f, 0.82f, 0.78f), 0f, Vector4.zero, Color.white, overhead); var town = new HousePaint { wallA = wall, wallB = wall, trim = trim, wood = solid, window = pane, door = pane, lit = Night ? 0.6f : Dusk ? 0.35f : 0f, reach = 120f }; if (town.lit > 0f) { var t = CityTex.Load("window_night"); town.night = Unlit(t != null ? (Texture)t : SoftDotTexture(), new Color(1f, 0.92f, 0.80f), 2003); }
            var far = new Near(); float[,] isles = { { -14f, 46f, 26f, 12f }, { 20f, 34f, 22f, 11f }, { 44f, 24f, 22f, 11f }, { 2f, 62f, 28f, 13f }, { 38f, 48f, 26f, 12f }, { 64f, 34f, 24f, 12f }, { -42f, 54f, 24f, 12f }, { -24f, 72f, 26f, 12f } }; if (Few) { var few = new float[5, 4]; for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) few[i, j] = isles[i, j]; isles = few; } TownOnIsles(far, stone, sprung, isles, new[,] { { 20f, 30f, 2f, 56f, 3f } }, 77, 2.4f, 4.2f, town); { var q = far[sprung]; for (int i = 0; i < q.Count; i++) q.col[i] = Shaded(new Color(0.50f, 0.62f, 0.34f), 0.8f + 0.3f * Hash(i / 4), 0.9f); } far.Shift(new Vector3(0f, level + 0.2f, 0f)); far.flat.Add(stone);
            SmallTemple(far, stone, town, At(-6f, level, 58f), 6f, 18f, 6, 2.2f); SmallTemple(far, stone, town, At(30f, level, 64f), -6f, 15f, 5, 2f); var g = far[sprung]; for (int i = 0; i < (Few ? 9 : 18); i++) { float s = -44f + i * (Few ? 11f : 5.4f); Crown(g, At(s, level + 1.5f, 38f + 7f * Hash(i * 2f)), new Vector3(1.9f + Hash(i), 1.9f, 1.6f), Few ? 8 : 12, i, GreenLow, GreenHigh, Eye); } far.Emit(this, "LakeCity", root);
        }
    }
}
