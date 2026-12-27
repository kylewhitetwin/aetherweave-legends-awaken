using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The small pictures of Kemmet's Night of the Weighing, painted by code once and kept between fights: smooth heart
    /// shapes, the white feather, beds of marigolds, loose petals.</summary>
    public static class NetherArt
    {
        [AutoStaticsCleanup] static Texture2D hearts, feather, flowers, petals, shard;

        /// <summary>Left half: a heart with a wide soft glow round it. Right half: the heart alone, filling its half. Pale, to be tinted.</summary>
        public static Texture2D Hearts()
        {
            return hearts != null ? hearts : (hearts = FestivalArt.Make(256, 128, (x, y) => x < 1f ? Heart((x - 0.5f) * 5.2f, (y - 0.5f) * 5.2f, true) : Heart((x - 1.5f) * 2.5f, (y - 0.49f) * 2.5f, false)));
        }

        static Color Heart(float x, float y, bool glow)
        {
            y += 0.08f; float len = Mathf.Sqrt(x * x + y * y);
            // how far the outline lies in this direction: the curve (x² + y² - 1)³ = x² y³
            float ux = len > 0.001f ? x / len : 0f, uy = len > 0.001f ? y / len : 1f, lo = 0f, hi = 1.6f;
            for (int i = 0; i < 14; i++) { float r = (lo + hi) * 0.5f, q = r * r - 1f; if (q * q * q - ux * ux * uy * uy * uy * r * r * r * r * r > 0f) hi = r; else lo = r; }
            float d = len / Mathf.Max(0.2f, lo);
            // smooth and rounded, like polished stone lit from inside
            float shine = Mathf.Clamp01(1f - ((x + 0.42f) * (x + 0.42f) + (y - 0.42f) * (y - 0.42f)) / 0.10f), body = 0.62f + 0.38f * Mathf.Sqrt(Mathf.Clamp01(1f - d * d * 0.9f)) - 0.10f * Mathf.Clamp01(-y);
            body = Mathf.Min(1f, body + 0.25f * shine * shine);
            float cover = Mathf.Clamp01((1f - d) * (glow ? 9f : 20f) + 0.5f), halo = glow ? 0.55f * Mathf.Pow(Mathf.Clamp01(1f - len / 2.5f), 2f) : 0f;
            return new Color(body, body, body, Mathf.Max(cover, halo));
        }

        /// <summary>A tall white feather, curling over at its tip.</summary>
        public static Texture2D Feather() { return feather != null ? feather : (feather = FestivalArt.Make(128, 256, Plume)); }

        static Color Plume(float x, float y)
        {
            // x runs to 0.5, y to 1
            var c = new Color(0.95f, 0.95f, 1f, 0f); float bend = 0.22f + 0.10f * Mathf.Pow(y, 3f), s = x - bend, t = Mathf.Clamp01((y - 0.12f) / 0.86f);
            float w = 0.17f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)), 0.7f), barb = 0.012f * Mathf.Sin((y * 1.0f - Mathf.Abs(s) * 0.9f) * 95f);
            float shade = 0.84f + 0.16f * Mathf.Sin((y - Mathf.Abs(s) * 0.9f) * 95f) - 0.35f * Mathf.Abs(s) / 0.17f * (s > 0f ? 1f : 0.4f);
            if (t > 0f && t < 1f) FestivalArt.Over(ref c, new Color(shade, shade, Mathf.Min(1f, shade * 1.04f), 1f), (w + barb - Mathf.Abs(s)) * 90f);
            if (y < 0.93f) FestivalArt.Over(ref c, new Color(1f, 0.97f, 0.88f, 1f), (0.007f * (1.4f - y) - Mathf.Abs(s)) * 160f);
            return c;
        }

        /// <summary>A sliver of black glass lying along the picture: pointed at both ends, one cut face catching the light.</summary>
        public static Texture2D Shard() { return shard != null ? shard : (shard = FestivalArt.Make(128, 64, Sliver)); }

        static Color Sliver(float x, float y)
        {
            float t = x * 0.5f, s = y - 0.5f + 0.10f * (t - 0.5f), top = 0.34f * Mathf.Min(t / 0.62f, (1f - t) / 0.38f), low = -0.24f * Mathf.Min(t / 0.30f, (1f - t) / 0.70f), ridge = 0.10f * Mathf.Min(t / 0.45f, (1f - t) / 0.55f);
            float l = s > ridge ? 0.42f + 0.5f * t : 0.10f; if (Mathf.Abs(s - ridge) < 0.03f || top - s < 0.045f) l = 1f;
            return new Color(l * 0.82f, l * 0.92f, l, Mathf.Clamp01(Mathf.Min(top - s, s - low) * 40f));
        }

        /// <summary>A bed of marigolds from the side: leaves below, flowers crowding over them.</summary>
        public static Texture2D Flowers() { return flowers != null ? flowers : (flowers = FestivalArt.Make(256, 128, Bed, true)); }

        static float Hash(float n) { float x = Mathf.Sin(n * 12.9898f + 78.233f) * 43758.5453f; return x - Mathf.Floor(x); }

        static Color Bed(float x, float y)
        {
            var c = new Color(0.80f, 0.36f, 0.05f, 0f); float mound = 0.30f + 0.36f * Mathf.Sqrt(Mathf.Clamp01(1f - (x - 1f) * (x - 1f)));
            FestivalArt.Over(ref c, new Color(0.13f, 0.17f, 0.08f, 1f), (mound - 0.10f + 0.05f * Mathf.Sin(x * 31f) - y) * 24f);
            // four rows, the back ones first
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 11; i++)
                {
                    float e = row * 17f + i, cx = 0.10f + (i + 0.5f * (row % 2)) * 0.18f + 0.05f * (Hash(e) - 0.5f), top = 0.28f + 0.44f * Mathf.Sqrt(Mathf.Clamp01(1f - (cx - 1f) * (cx - 1f)));
                    float cy = top * (1f - row * 0.21f) + 0.06f * (Hash(e + 5f) - 0.5f), r = 0.085f + 0.025f * Hash(e + 9f);
                    if (Mathf.Abs(x - cx) < r * 1.2f && Mathf.Abs(y - cy) < r * 1.2f && cx < 1.93f) FestivalArt.Flower(ref c, x, y, cx, cy, r, Hash(e + 2f) < 0.42f, 1f - 0.09f * row);
                }
            return c;
        }

        /// <summary>Loose petals lying about, a tile that repeats.</summary>
        public static Texture2D Petals()
        {
            if (petals != null) return petals;
            petals = FestivalArt.Make(256, 256, Strewn, true); petals.name = "tile"; petals.wrapMode = TextureWrapMode.Repeat;
            return petals;
        }

        static Color Strewn(float x, float y)
        {
            var c = new Color(0.90f, 0.42f, 0.07f, 0f);
            for (int i = 0; i < 150; i++)
            {
                float a = Hash(i * 3.1f) * 6.283f, dx = x - Hash(i * 1.7f), dy = y - Hash(i * 2.3f); dx -= Mathf.Round(dx); dy -= Mathf.Round(dy);
                if (dx * dx + dy * dy > 0.0036f) continue;
                float u = (dx * Mathf.Cos(a) + dy * Mathf.Sin(a)) / 0.045f, v = (dy * Mathf.Cos(a) - dx * Mathf.Sin(a)) / 0.024f, lit = 0.62f + 0.38f * Hash(i * 5.3f) + 0.14f * v;
                var body = Hash(i * 7.7f) < 0.35f ? new Color(1f, 0.70f, 0.16f) : new Color(1f, 0.44f, 0.08f);
                FestivalArt.Over(ref c, new Color(Mathf.Min(1f, body.r * lit), body.g * lit, body.b * lit, 1f), (1f - Mathf.Sqrt(u * u + v * v)) * 7f);
            }
            return c;
        }
    }
}
