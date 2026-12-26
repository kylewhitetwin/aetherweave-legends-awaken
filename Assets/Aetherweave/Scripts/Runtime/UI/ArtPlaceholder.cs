using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// A stand-in picture for a hero whose art isn't in yet (Lin Yunshan, 26 Dec: Muse is drawing it): a dark card with a
    /// soft head-and-shoulders shape, made in code once. CharacterData.GetBattleSprite falls back to it, so battle cards,
    /// turn-order faces, cut-ins and the summon splash show a quiet shape instead of an empty white box. Menu cards keep
    /// their own brown fill (Widgets.PortraitBox). The real art replaces it as soon as the hero's portrait is linked.
    /// </summary>
    public static class ArtPlaceholder
    {
        static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite != null) return sprite;
                const int W = 192, H = 256;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.name = "ArtPlaceholder";
                var px = new Color32[W * H];
                Color bg = new Color(0.273f, 0.226f, 0.19f, 1f), fig = new Color(0.39f, 0.33f, 0.27f, 1f);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float fx = (x - W * 0.5f) / W, fy = (float)y / H;
                        // head: a circle; shoulders: a wide ellipse cut off at the bottom edge
                        float head = fx * fx / 0.016f + (fy - 0.62f) * (fy - 0.62f) / 0.016f;
                        float body = fx * fx / 0.12f + (fy - 0.05f) * (fy - 0.05f) / 0.12f;
                        float k = Mathf.Clamp01(Mathf.Max(1f - (head - 1f) * 6f, 1f - (body - 1f) * 6f));
                        px[y * W + x] = Color.Lerp(bg, fig, Mathf.Min(1f, k));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
                if (sprite != null) sprite.name = "ArtPlaceholder";
                return sprite;
            }
        }
    }
}
