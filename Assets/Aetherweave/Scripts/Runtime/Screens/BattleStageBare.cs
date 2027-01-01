using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Places whose scene painting is bare and quiet, so the fight keeps its mood (Kyle, 1 Jan: scene, battle and map as one):
    /// the heralds' dark passages (3-4, 6-6), Tetzcatlan's black sanctuary (3-6), the sealed jade door and the golem's chamber (7-6, 7-7),
    /// the Cloud King's grey throne room (8-8), and the village on the river after the fire (9-3).
    /// </summary>
    public partial class FreshStage
    {
        bool Bare { get { return Has(StageDress.Bare); } }

        /// <summary>A soft light standing on the floor: no flame, a small cup that glows.</summary>
        void GlowCups(Transform root, float[,] at, Color c)
        {
            var g = new StageMesh.Builder();
            for (int i = 0; i < at.GetLength(0); i++)
            {
                float s = at[i, 0], y = at[i, 1], d = at[i, 2], r = at[i, 3]; int q = S.Count; S.Frustum(At(s, y, d), 0.16f, 0.24f, 0.2f, 8, 1f, true, Quaternion.identity); for (; q < S.Count; q++) S.col[q] = Shaded(Rock, 0.7f, 0.8f);
                Ball(S, At(s, y + 0.24f, d), 0.11f, 7, new Color(c.r * 2f, c.g * 2f, c.b * 2f), 0.9f);
                g.color = new Color(c.r, c.g, c.b, 0.42f * r); g.Card(At(s, y - 1.3f * r + 0.25f, d - 0.25f), 3.4f * r, 2.6f * r, StageDraw.Right, Vector2.zero, Vector2.one); StageDraw.Lie(g, s, y + 0.03f, d - 0.5f, 4.4f * r, 2.8f * r, new Color(c.r, c.g, c.b, 0.26f * r));
            }
            g.color = Color.white; Piece("CupLight", g.ToMesh("CupLight"), Unlit(SoftDotTexture(), Color.white, 2886), root, false);
        }

        /// <summary>A stepped fret cut into the stone in a long line, the way the passages are marked.</summary>
        void Fret(StageMesh.Builder b, float s0, float s1, float y, float d, float h, Color c)
        {
            float w = h * 1.5f; int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / w)); w = (s1 - s0) / n; float t = h * 0.15f; var lo = Shaded(c, 0.8f, 0.7f);
            Ashlar(b, (s0 + s1) * 0.5f, y, d, s1 - s0, t, 0.05f, 1f, lo, c); Ashlar(b, (s0 + s1) * 0.5f, y + h - t, d, s1 - s0, t, 0.05f, 1f, lo, c);
            for (int i = 0; i < n; i++)
            {
                float s = s0 + w * i; System.Action<float, float, float, float> bar = (x0, x1, y0, y1) => Ashlar(b, s + w * (x0 + x1) * 0.5f, y + h * y0, d, w * (x1 - x0), h * (y1 - y0), 0.05f, 1f, lo, c);
                bar(0.06f, 0.16f, 0.15f, 0.70f); bar(0.06f, 0.62f, 0.60f, 0.72f); bar(0.52f, 0.62f, 0.32f, 0.72f); bar(0.30f, 0.62f, 0.30f, 0.42f); bar(0.76f, 0.88f, 0.15f, 0.44f);
            }
        }

        /// <summary>A dark doorway with stone jambs, standing a little out of the wall.</summary>
        void DarkDoor(Material wall, Material trim, float s, float w, float h)
        {
            Ashlar(S, s, 0f, Back - 0.03f, w, h, 0.1f, 1f, new Color(0.02f, 0.02f, 0.025f, 0.5f), new Color(0.012f, 0.012f, 0.016f, 0.5f));
            for (int j = 0; j < 2; j++) { for (int e = -1; e <= 1; e += 2) Ashlar(k[j == 0 ? trim : wall], s + e * (w * 0.5f + 0.2f + 0.42f * j), 0f, Back - 0.22f - 0.16f * (1 - j), 0.44f, h + 0.2f, 0.5f, 2f, Shaded(Color.white, 0.85f, 0.6f), Color.white); Ashlar(k[j == 0 ? trim : wall], s, h + 0.2f + 0.36f * j, Back - 0.22f - 0.16f * (1 - j), w + 1.3f + 0.5f * j, 0.38f, 0.5f, 2f, Color.white); }
            Darken(s, Back - 0.9f, w, 1.1f, 0.5f);
        }

        /// <summary>A red and white chequered cloth on the wall, as they weave them in the mountains.</summary>
        void Chequers(float s, float top, float d, float w, float h)
        {
            var red = new Color(0.62f, 0.13f, 0.10f); var pale = new Color(0.80f, 0.74f, 0.66f); Ashlar(S, s, top - h, d, w, h, 0.05f, 1f, Shaded(red, 0.72f, 0.7f), Shaded(red, 1f, 0.8f)); const int nx = 5; int ny = Mathf.RoundToInt(nx * h * 0.72f / (w * 0.6f)); float cw = w * 0.6f / nx, ch = h * 0.72f / ny;
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) if ((i + j) % 2 == 0) Ashlar(S, s - w * 0.3f + cw * (i + 0.5f), top - h * 0.86f + ch * j, d - 0.035f, cw, ch, 0.02f, 1f, Shaded(pale, 0.72f + 0.25f * j / ny, 0.8f));
            for (int e = 0; e < 2; e++) Ashlar(S, s, top - h * (e == 0 ? 0.07f : 0.96f), d - 0.035f, w * 0.8f, h * 0.022f, 0.02f, 1f, Shaded(pale, 0.85f, 0.8f)); Beam(S, At(s - w * 0.58f, top + 0.03f, d - 0.05f), At(s + w * 0.58f, top + 0.03f, d - 0.05f), 0.05f, 0.05f, 6, Shaded(Timber, 0.8f, 0.8f), Shaded(Timber, 0.9f, 0.8f));
        }

        void BareRoom(Transform root, int quality)
        {
            bool cloud = look.kind == StageKind.Throne && !Has(StageDress.BlackSun), sun = Has(StageDress.BlackSun), jade = Has(StageDress.Moss), open = !cloud && look.hour == StageHour.Day, passage = !cloud && !sun && !jade && !open; const float M = 2.0f;
            // the light: one torch in the passages; a green hush in the old places; grey daylight and cloud in the king's hall
            var cups = new Color(0.46f, 0.88f, 0.66f); if (!passage && !cloud) hearthTint = cups;
            if (passage) Indoors(root, quality, new Color(0.56f, 0.64f, 0.86f), Dusk ? 0.60f : 0.54f, new Color(0.03f, 0.034f, 0.045f), new Color(0.205f, 0.220f, 0.275f), 1.55f, At(-7.6f, 3.0f, 9.0f), At(12.6f, 3.0f, 9.0f));
            else if (cloud) Indoors(root, quality, new Color(0.86f, 0.93f, 1f), 1.20f, new Color(0.20f, 0.22f, 0.25f), new Color(0.335f, 0.355f, 0.395f), 0.4f, At(M, 2f, 30f));
            else Indoors(root, quality, new Color(0.66f, 0.90f, 0.82f), open ? 0.86f : 0.50f, open ? new Color(0.10f, 0.13f, 0.12f) : new Color(0.03f, 0.045f, 0.042f), open ? new Color(0.27f, 0.32f, 0.30f) : new Color(0.160f, 0.200f, 0.190f), 1.15f, At(-3.4f, 1.0f, 7.4f), At(7.4f, 1.0f, 7.4f), At(-10.4f, 1.0f, 8.4f), At(14.2f, 1.0f, 8.4f));
            Grade.saturation = cloud ? 0f : 2f; Grade.temperature = -3f; Grade.splitHighlights = cloud ? new Color(0.52f, 0.53f, 0.54f) : passage ? new Color(0.58f, 0.53f, 0.47f) : new Color(0.49f, 0.55f, 0.52f); moteTint = cloud ? new Color(0.9f, 0.95f, 1f) : passage ? new Color(0.8f, 0.72f, 0.6f) : cups; FighterRim = cloud ? new Color(0.80f, 0.90f, 1f, 0.45f) : passage ? new Color(1f, 0.70f, 0.42f, 0.36f) : new Color(0.50f, 0.92f, 0.76f, 0.42f); if (cloud) Grade.exposure = 0.30f; else if (!open) Grade.exposure += passage ? 0.30f : 0.20f;   // a phone outdoors still has to show the floor (seen dim in Unity, 1 Jan)
            var tint = cloud ? new Color(0.78f, 0.83f, 0.88f) : passage ? new Color(0.58f, 0.61f, 0.70f) : new Color(0.60f, 0.64f, 0.585f); bool vine = jade || open;
            // the block texture is a warm brown: this takes it to true grey before the tint
            System.Func<float, Color> grey = f0 => new Color(tint.r * 0.84f * f0, tint.g * 1.20f * f0, tint.b * 1.56f * f0); var wall = Aged("stone_block_wall", grey(1f), 1f, 1.7f, vine ? 0.34f : 0.2f); var trim = Aged("temple_stone_dark", grey(cloud ? 1.7f : 1.15f), 1f, 1.2f, 0.16f); bowlStone = trim; CarveMat(grey(0.92f));
            // plaza_stone is red: this turns it to plain grey slabs; the damp takes a shine
            var floor = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), ProtoTextures.Dirt(), new Color(1.5f * tint.r, 2.05f * tint.g, 4.0f * tint.b) * 0.96f, 1f, new Color(0.36f, 0.37f, 0.36f), new Vector4(0.34f, 0f, 1f, 0f), overhead); Room(floor, wall, trim, Worn0(cloud ? 0.04f : 0.22f, cloud ? 0.12f : 0.26f));

            if (passage)
            {
                // blank walls with a fret cut along them, two black doorways, a stair going down between, one torch each side
                var red = new Color(0.36f, 0.20f, 0.19f); foreach (float y in new[] { 0.62f, 4.35f }) { Fret(S, -16.4f, -12.1f, y, Back - 0.04f, 0.72f, red); Fret(S, -8.0f, -1.4f, y, Back - 0.04f, 0.72f, red); Fret(S, 5.4f, 9.0f, y, Back - 0.04f, 0.72f, red); Fret(S, 13.0f, 18.6f, y, Back - 0.04f, 0.72f, red); }
                DarkDoor(wall, trim, -10.1f, 2.1f, 3.9f); DarkDoor(wall, trim, 11.0f, 2.1f, 3.9f); DarkDoor(wall, trim, M, 3.6f, 3.5f); for (int i = 0; i < 5; i++) Ashlar(k[wall], M, 0.34f * i, Back - 0.12f - 0.05f * (5 - i), 3.5f - 0.1f * i, 0.34f, 0.12f, 2f, Shaded(Color.white, 0.62f - 0.11f * i, 0.8f)); foreach (float s in new[] { -3.9f, 7.6f }) Pilaster(wall, trim, s, 1.1f, 6.2f, 0.8f);
                foreach (float s in new[] { -7.6f, 12.6f }) { Beam(S, At(s, 1.9f, Back - 0.1f), At(s, 2.35f, Back - 0.75f), 0.06f, 0.07f, 6, Shaded(Timber, 0.6f, 0.7f), Shaded(Timber, 0.8f, 0.8f)); Beam(S, At(s, 1.75f, Back - 0.75f), At(s, 2.65f, Back - 0.85f), 0.07f, 0.11f, 7, Shaded(Timber, 0.5f, 0.6f), Shaded(Timber, 0.9f, 0.9f)); Blaze(At(s, 2.6f, Back - 0.85f), 0.62f, s); }
                var g = new StageMesh.Builder(); foreach (float s in new[] { -7.6f, 12.6f }) { g.color = new Color(1f, 0.58f, 0.26f, 0.30f); g.Card(At(s, -0.2f, Back - 0.2f), 6.4f, 5.6f, StageDraw.Right, Vector2.zero, Vector2.one); StageDraw.Lie(g, s, 0.03f, 7.6f, 7f, 4.6f, new Color(1f, 0.58f, 0.26f, 0.18f)); } g.color = Color.white; Piece("TorchLight", g.ToMesh("TorchLight"), Unlit(SoftDotTexture(), Color.white, 2886), root, false);
                Jars(-13.6f, 8.8f, 2, 3); Jars(15.6f, 8.8f, 2, 6); Rubble(S, At(8.4f, 0f, 9.0f), 0.5f, Few ? 4 : 7, 2, Rock);
            }
            else if (cloud)
            {
                // tall openings on the cloud, all down the left; their light lies across the floor in bars
                var sky = new Color(0.90f, 0.95f, 1f); var g = new StageMesh.Builder(); for (int i = 0; i < 4; i++) { float s = -15.4f + i * 3.15f; Ashlar(S, s, 1.35f, Back - 0.02f, 1.35f, 4.7f, 0.08f, 1f, new Color(1.05f, 1.15f, 1.25f, 1.3f), new Color(1.5f, 1.6f, 1.72f, 1.6f)); for (int e = -1; e <= 1; e += 2) Ashlar(k[wall], s + e * 0.86f, 0.9f, Back - 0.32f, 0.38f, 5.5f, 0.6f, 2f, Shaded(Color.white, 0.9f, 0.9f), Color.white); Ashlar(k[trim], s, 1.05f, Back - 0.4f, 2.1f, 0.3f, 0.76f, 2f, Color.white); Ashlar(k[trim], s, 6.05f, Back - 0.36f, 2.1f, 0.36f, 0.68f, 2f, Color.white);
                    g.color = new Color(sky.r, sky.g, sky.b, 0.34f); g.Card(At(s, 0.2f, Back - 0.5f), 4.4f, 7.4f, StageDraw.Right, Vector2.zero, Vector2.one); for (int j = 0; j < 2; j++) StageDraw.Lie(g, s + 3.6f + 2.6f * j, 0.03f, 6.4f - 4.4f * j, 5.2f, 1.5f, new Color(sky.r, sky.g, sky.b, 0.30f - 0.08f * j)); } g.color = Color.white; Piece("WindowLight", g.ToMesh("WindowLight"), Unlit(SoftDotTexture(), Color.white, 2888), root, false); Shaft(root, -9.4f, 7.2f, 3.4f, sky, 0.24f); Shaft(root, -3.6f, 7.6f, 3.0f, sky, 0.18f);
                // the seat: a plain block on three long steps, one red cloth behind it
                for (int i = 0; i < 3; i++) Ashlar(k[wall], M + 1.2f, 0.26f * i, 9.3f + 0.45f * i, 8.4f - 0.9f * i, 0.26f, 2.6f, 2.4f, Shaded(Color.white, 0.86f, 0.8f), Color.white); float y0 = 0.78f; Ashlar(k[wall], M + 1.2f, y0, 9.7f, 1.7f, 0.75f, 1.1f, 2f, Shaded(Color.white, 0.9f, 0.8f), Color.white); Ashlar(k[wall], M + 1.2f, y0 + 0.75f, 10.1f, 1.7f, 1.65f, 0.34f, 2f, Color.white); for (int e = -1; e <= 1; e += 2) Ashlar(k[wall], M + 1.2f + e * 0.98f, y0, 9.65f, 0.28f, 1.25f, 1.2f, 2f, Color.white);
                var cloth = new Color(0.60f, 0.12f, 0.10f); Ashlar(S, M + 1.2f, 2.5f, Back - 0.1f, 2.6f, 3.3f, 0.06f, 1f, Shaded(cloth, 0.7f, 0.7f), Shaded(cloth, 1.05f, 0.85f)); for (int i = 0; i < 9; i++) Ashlar(S, M + 0.05f + i * 0.29f, 2.75f, Back - 0.15f, 0.12f, 0.9f, 0.02f, 1f, Shaded(new Color(0.80f, 0.74f, 0.66f), 0.8f, 0.8f)); for (int i = 0; i < 10; i++) Beam(S, At(M - 0.02f + i * 0.27f, 2.5f, Back - 0.12f), At(M - 0.02f + i * 0.27f, 2.22f, Back - 0.12f), 0.03f, 0.02f, 4, Shaded(cloth, 0.8f, 0.8f), Shaded(cloth, 0.6f, 0.7f));
                foreach (float s in new[] { -2.9f, 0.1f, 6.5f, 9.6f, 14.0f, 18.2f }) Pilaster(wall, trim, s, 1.1f, 6.4f, 0.9f); foreach (float s in new[] { 8.05f, 11.8f, 16.1f }) Chequers(s, 5.3f, Back - 0.08f, 1.7f, 3.6f); Chequers(-1.4f, 5.3f, Back - 0.08f, 1.3f, 3.6f);
                var beam = Aged("wood_planks", new Color(1.15f, 1.15f, 1.15f), 0.9f, 0.6f, 0.1f); for (int i = 0; i < 8; i++) Ashlar(k[beam], -15f + i * 4.7f, 6.15f, 9.3f, 0.42f, 0.46f, 2.8f, 1.6f, Shaded(Color.white, 0.8f, 0.6f)); Ashlar(k[beam], 1.5f, 6.5f, 8.6f, 60f, 0.5f, 0.5f, 1.6f, Color.white); foreach (float d in new[] { 1.6f, 6.2f }) foreach (float s in new[] { -14.6f, 16.8f }) { Ashlar(k[wall], s, 0f, d, 1.2f, 7f, 1.2f, 2.2f, Shaded(Color.white, 0.9f, 0.7f), Color.white); Darken(s, d, 1.3f, 1.0f, 0.4f); }
                Stander(k, Who.Puma, -4.6f, 0f, 8.0f, 2.5f, false, 0.9f); Stander(k, Who.Puma, 9.0f, 0f, 8.0f, 2.5f, true, 0.9f); Stander(k, Who.Coyote, 13.2f, 0f, 7.2f, 2.5f, true, 0.86f);
            }
            else
            {
                foreach (float s in new[] { -14.6f, -8.6f, 12.8f, 18.4f }) Pilaster(wall, trim, s, 1.4f, 6.4f, 1.1f); foreach (float s in new[] { -4.0f, 8.0f }) { Pilaster(wall, trim, s, 1.5f, 6.4f, 1.3f); Fret(S, s - 0.6f, s + 0.6f, 4.4f, Back - 1.33f, 0.5f, tint * 0.62f); } foreach (float s in new[] { -11.6f, 15.6f }) { Fret(S, s - 2.1f, s + 2.1f, 0.8f, Back - 0.04f, 0.6f, tint * 0.5f); if (!sun) Relief(5, s, 1.9f, Back - 0.08f, 2.3f, 2.3f, 0.78f); } if (!sun) for (int e = -1; e <= 1; e += 2) Relief(5, M + e * 8.3f, 2.0f, Back - 0.08f, 2.0f, 2.0f, 0.74f);
                for (int i = 0; i < 4; i++) Ashlar(k[wall], M, 0.26f * i, 8.5f + 0.5f * i, 10.4f - 0.8f * i, 0.26f, 2.6f, 2.4f, Shaded(Color.white, 0.82f, 0.7f), Color.white);
                var slab = Aged("temple_stone_dark", sun ? grey(1.0f) : new Color(0.50f, 0.98f, 0.76f), 1.2f, 0.5f, 0.06f); var b = k[slab]; var f = -StageDraw.Away; var q = Quaternion.FromToRotation(Vector3.up, f); int i0;
                if (sun)
                {
                    // the black sun, carved in the standing slab: a plain boss and long uneven rays, no gold anywhere
                    Ashlar(k[wall], M, 1.04f, Back - 0.5f, 6.0f, 5.4f, 0.5f, 2.6f, Shaded(Color.white, 0.80f, 0.8f), Color.white); var c = At(M, 3.9f, Back - 0.78f); i0 = b.Count; b.Frustum(c, 1.16f, 1.08f, 0.18f, 36, 2f, true, q); b.Frustum(c + f * 0.17f, 0.92f, 0.86f, 0.06f, 32, 2f, true, q); for (; i0 < b.Count; i0++) b.col[i0] = new Color(0.94f, 0.94f, 0.94f, 1f);
                    for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14f; var d = StageDraw.Right * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a); Blade(b, c + d * 1.22f + f * 0.03f, d, Vector3.zero, i % 2 == 0 ? 1.34f : 0.72f, 0.12f, t => 1f - 0.55f * t, 1, f, 0.5f, t => Color.white); }
                    // the overturned bench he leaps, and a fallen carved slab
                    Ashlar(k[trim], -6.6f, 0f, 6.6f, 2.5f, 0.42f, 0.7f, 1.4f, Shaded(Color.white, 0.8f, 0.8f), Color.white, 22f, 0f, 24f); Ashlar(k[trim], 11.0f, 0.34f, 7.2f, 2.4f, 0.2f, 0.8f, 1.4f, Color.white); foreach (float s in new[] { 10.2f, 11.8f }) Ashlar(k[trim], s, 0f, 7.2f, 0.3f, 0.34f, 0.7f, 1.4f, Shaded(Color.white, 0.8f, 0.7f)); Ashlar(k[wall], 15.4f, 0f, 5.2f, 2.2f, 1.7f, 0.3f, 1.8f, Shaded(Color.white, 0.8f, 0.8f), Color.white, -24f, -34f, 8f);
                }
                else
                {
                    // the round door of jade with its jaguar's face (7-6); in the golem's chamber it has rolled aside and the hole behind is dark
                    Ashlar(k[wall], M, 1.04f, Back - 0.35f, 6.4f, 5.5f, 0.5f, 2.6f, Shaded(Color.white, 0.80f, 0.8f), Color.white); var c = At(M, 3.44f, Back - 0.62f); i0 = S.Count; S.Frustum(c, 2.45f, 2.45f, 0.02f, 40, 2f, true, q); for (; i0 < S.Count; i0++) S.col[i0] = new Color(0.015f, 0.022f, 0.020f, 0.6f); c += StageDraw.Right * (open ? 3.3f : 0f) + Vector3.up * 0f; i0 = b.Count; b.Frustum(c + f * (open ? 0.3f : 0.02f), 2.3f, 2.2f, 0.34f, 40, 1.4f, true, q); b.Frustum(c + f * (open ? 0.64f : 0.36f), 1.75f, 1.7f, 0.08f, 36, 1.4f, true, q); for (; i0 < b.Count; i0++) b.col[i0] = Color.white; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; Ball(b, c + (StageDraw.Right * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a)) * 1.98f + f * (open ? 0.66f : 0.38f), 0.14f, 7, Color.white); } if (!open && carve != null) Relief(5, M, 2.2f, Back - 1.16f, 2.7f, 2.7f, 0.66f);
                    // a great many stone eyes
                    foreach (float s in new[] { -11.6f, 15.6f, M - 8.3f, M + 8.3f }) { float mid = s == M - 8.3f || s == M + 8.3f ? 3.12f : 3.16f; for (int e = -1; e <= 1; e += 2) Ball(S, At(s + e * 0.40f, mid, Back - 0.14f), 0.075f, 6, new Color(0.6f, 2.1f, 1.3f), 0.9f); }
                    for (int i = 0; i < (Few ? 7 : 13); i++) { float s = -14f + i * (Few ? 4.8f : 2.45f); Creeper(G, At(s, 6.6f, Back - 1.0f + 0.3f * Hash(i)), StageDraw.Right, -StageDraw.Away, 1.0f, 1.6f + 1.8f * Hash(i * 3f), 3, i, false, GreenLow, GreenHigh); } for (int i = 0; i < 8; i++) Fern(G, At(new[] { -12.6f, -7.2f, -5.4f, 9.4f, 10.8f, 14.2f, -10.0f, 16.8f }[i], 0f, 8.3f + 0.6f * Hash(i)), 0.9f, 8, i, lod, GreenLow, GreenHigh);
                    Rubble(S, At(-6.4f, 0f, 8.0f), 0.7f, Few ? 5 : 9, 2, Rock); Rubble(S, At(11.8f, 0f, 7.6f), 0.8f, Few ? 5 : 10, 7, Rock); Rubble(S, At(-13.2f, 0f, 3.2f), 0.7f, Few ? 4 : 8, 4, Rock);
                }
                GlowCups(root, new[,] { { -3.9f, 0f, 7.7f, 1f }, { 7.9f, 0f, 7.7f, 1f }, { -9.9f, 0f, 8.7f, 0.9f }, { 13.9f, 0f, 8.7f, 0.9f }, { M - 4.0f, 0.78f, 9.6f, 0.7f }, { M + 4.0f, 0.78f, 9.6f, 0.7f } }, cups);
                if (open) { Shaft(root, 1.0f, 4.6f, 6.0f, new Color(0.92f, 1f, 0.94f), 0.40f); Shaft(root, -5.4f, 7.4f, 2.6f, new Color(0.92f, 1f, 0.94f), 0.22f); } else Shaft(root, M + 1.4f, 7.6f, sun ? 4.2f : 2.6f, new Color(0.56f, 0.86f, 0.76f), sun ? 0.22f : 0.12f);
            }
            foreach (float s in new[] { -13.6f, 16.4f }) if (!cloud) { Ashlar(k[wall], s, 0f, 3.2f, 1.3f, 7f, 1.3f, 2.2f, Shaded(Color.white, 0.8f, 0.6f), Color.white); Darken(s, 3.2f, 1.4f, 1.1f, 0.45f); }
            Scuffed(root, 1, 0.3f); if (!cloud) { Rubble(S, At(14.2f, 0f, 1.0f), 0.6f, Few ? 4 : 7, 3, Rock); Rubble(S, At(-11.4f, 0f, 1.2f), 0.5f, Few ? 4 : 7, 5, Rock); }
        }

        /// <summary>The village on the river the morning after (9-3): black posts standing where the houses were, one hut half left, ash, a little smoke, and what nobody came back for.</summary>
        void BurnedOut(Transform root)
        {
            var coal = new Color(0.085f, 0.07f, 0.065f); int n = Few ? 26 : 44;
            for (int i = 0; i < n; i++) { float s = -12.5f + 25f * i / (n - 1f) + 0.5f * (Hash(i) - 0.5f), d = 6.9f + 5.6f * Hash(i * 3.1f), h = 0.7f + 2.3f * Hash(i * 1.7f); if (s > 8.2f && d > 7.6f) continue; var p = At(s, -0.5f, d); Beam(S, p, p + Vector3.up * (h + 0.5f) + StageDraw.Right * 0.24f * (Hash(i * 5f) - 0.5f), 0.12f, 0.06f, 6, Shaded(coal, 0.9f, 0.7f), Shaded(coal, 2.0f, 1f)); if (i % 5 == 2) Beam(S, p + Vector3.up * (0.5f + h * 0.8f), p + Vector3.up * (0.5f + h * 0.86f) + StageDraw.Right * 1.7f, 0.07f, 0.06f, 5, Shaded(coal, 1f, 0.8f), Shaded(coal, 1.7f, 0.9f)); }
            var cane = Aged("farm_wattle", new Color(0.72f, 0.60f, 0.46f), 1f, 1.2f, 0.3f); var roofs = Aged("farm_thatch", new Color(0.40f, 0.42f, 0.42f), 1f, 1.5f, 0.3f); CaneHouse(k, cane, roofs, 10.6f, 0.2f, 9.6f, 4.0f, 1.9f, 5, 0.6f, 0.9f); for (int i = 0; i < 9; i++) { float s = 12.6f + 0.36f * i; Beam(S, At(s, 2.0f, 8.6f), At(s - 0.5f, 3.7f - 0.08f * i, 10.0f), 0.07f, 0.05f, 5, Shaded(coal, 1f, 0.8f), Shaded(coal, 1.8f, 1f)); } for (int i = 0; i < 4; i++) Beam(S, At(12.8f + 0.9f * i, -0.3f, 8.5f), At(12.7f + 0.9f * i, 2.1f, 8.5f), 0.10f, 0.07f, 6, Shaded(coal, 0.9f, 0.7f), Shaded(coal, 1.7f, 1f));
            // ash and charred ends on the bank
            foreach (var q in new[] { new Vector3(-9.6f, 6.1f, 2.0f), new Vector3(4.6f, 5.9f, 1.9f), new Vector3(15.2f, 5.6f, 1.9f), new Vector3(-2.2f, 6.2f, 1.5f) }) { Darken(q.x, q.y, q.z, q.z * 0.55f, 0.62f); for (int i = 0; i < (Few ? 7 : 14); i++) { float a = i * 2.4f, r = q.z * 0.8f * Hash(i * 3f + q.x); Boulder(S, At(q.x + Mathf.Sin(a) * r, -0.03f, q.y + Mathf.Cos(a) * r * 0.5f), 0.12f + 0.14f * Hash(i), 0.10f + 0.10f * Hash(i * 2f), i, i % 3 == 0 ? new Color(0.50f, 0.48f, 0.46f) : coal * 1.6f, 0.2f); } for (int i = 0; i < 3; i++) { float a = i * 1.9f + q.x; Beam(S, At(q.x - Mathf.Sin(a), 0.06f, q.y - 0.4f * Mathf.Cos(a)), At(q.x + Mathf.Sin(a), 0.16f, q.y + 0.4f * Mathf.Cos(a)), 0.09f, 0.05f, 6, Shaded(coal, 1f, 0.8f), Shaded(coal, 1.8f, 0.9f)); } }
            // a coil of rope, a pot on its side, the last canoe they were taking
            for (int i = 0; i < 42; i++) { float a = i * 0.6f, r = 0.16f + 0.0115f * i, a1 = a + 0.6f, r1 = r + 0.0115f; Beam(S, At(-5.6f + Mathf.Sin(a) * r, 0.05f, 4.9f + Mathf.Cos(a) * r), At(-5.6f + Mathf.Sin(a1) * r1, 0.05f, 4.9f + Mathf.Cos(a1) * r1), 0.045f, 0.045f, 4, Shaded(Straw, 0.7f, 0.8f), Shaded(Straw, 0.8f, 0.9f)); } Put(k, Goods.Shards, -12.2f, 0f, 4.4f, 0.9f); Put(k, OwnCrop.Pot, 7.0f, 0f, 5.6f, 0.9f); Canoe(S, At(1.6f, 0.02f, 6.5f), 4.8f, 10f, new Color(0.50f, 0.34f, 0.22f));
            Smoke(root, 7, -9f, 14f, 8f, 12f, 1.0f);
        }
    }
}
