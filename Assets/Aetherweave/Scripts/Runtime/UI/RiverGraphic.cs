using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A river seen from a canoe, drawn as one flat UI mesh (Fast Water): banks, water in bands that rush toward you, foam at the
    /// edges and streaks on the current. Everything on it is placed with <see cref="At"/>, so the pictures and the water agree.
    /// Coordinates are canvas pixels, x from the middle, y up from the bottom of the parent.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]   // without it Unity draws nothing (28 Dec: the river was invisible)
    public class RiverGraphic : MaskableGraphic
    {
        /// <summary>Metres already behind, how hard the river bends (-1 to 1), and how far the view tips up (0 to 1).</summary>
        public float dist, curve, tip;
        public Color near = new Color(0.10f, 0.42f, 0.50f), far = new Color(0.45f, 0.72f, 0.74f), bank = new Color(0.30f, 0.48f, 0.22f), bankFar = new Color(0.45f, 0.58f, 0.40f);
        public const float Horizon = 690f, Bow = 170f, Focal = 7.5f, Half = 640f, Far = 115f;

        /// <summary>How big a thing z metres ahead looks (1 at the bow).</summary>
        public static float Scale(float z) { return Focal / Mathf.Max(0.8f, z + Focal); }

        /// <summary>Where a point on the river lies on the screen.</summary>
        public Vector2 At(float x, float z)
        {
            float s = Scale(z), bend = curve * 620f * (1f - s) * (1f - s), high = Horizon + tip * 190f;
            return new Vector2((x * Half) * s + bend, high - (high - Bow) * s);
        }

        void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 low, Color32 high)
        {
            int i = vh.currentVertCount; var r = rectTransform.rect; var o = new Vector3(r.center.x, r.yMin, 0f);
            vh.AddVert(o + (Vector3)a, low, Vector4.zero); vh.AddVert(o + (Vector3)b, low, Vector4.zero);
            vh.AddVert(o + (Vector3)c, high, Vector4.zero); vh.AddVert(o + (Vector3)d, high, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const float side = 9f; const int rows = 34;
            float z0 = -5.4f, phase = dist * 0.5f;
            for (int i = 0; i < rows; i++)
            {
                float k = (i + 1f) / rows, z1 = Mathf.Lerp(-5.4f, Far, k * k * 0.92f + k * 0.08f);
                float f = Mathf.Clamp01(z0 / Far), g = Mathf.Clamp01(z1 / Far); f = Mathf.Sqrt(f); g = Mathf.Sqrt(g);
                var bl = At(-1f, z0); var br = At(1f, z0); var tl = At(-1f, z1); var tr = At(1f, z1);
                Color b0 = Color.Lerp(bank, bankFar, f), b1 = Color.Lerp(bank, bankFar, g), w0 = Color.Lerp(near, far, f), w1 = Color.Lerp(near, far, g);
                Quad(vh, At(-side, z0), bl, tl, At(-side, z1), b0, b1);
                Quad(vh, br, At(side, z0), At(side, z1), tr, b0, b1);
                Quad(vh, bl, br, tr, tl, w0, w1);
                z0 = z1;
            }
            // bands of light and foam, tied to the water so that they rush past
            float step = 5.5f, first = -(dist % step);
            for (float z = first + step * 19f; z > -5f; z -= step)
            {
                int n = Mathf.RoundToInt((z + dist) / step); float fade = Mathf.Clamp01(1f - z / 100f) * Mathf.Clamp01((z + 5f) / 3f);
                var foam = new Color(0.92f, 0.98f, 1f, 0.75f * fade); var none = new Color(0.92f, 0.98f, 1f, 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float w = 0.05f + 0.05f * Hash(n * 1.7f + s);   // the edge
                    Quad(vh, At(s * 1f, z), At(s * (1f - w), z), At(s * (1f - w * 0.4f), z + step * 0.9f), At(s * 1f, z + step * 0.9f), foam, foam);
                }
                for (int j = 0; j < 4; j++)
                {
                    float x = Hash(n * 3.1f + j * 7.7f) * 1.8f - 0.9f, len = 1.2f + 2.6f * Hash(n + j * 2.3f), hw = 0.012f + 0.02f * Hash(n * 2f + j), zz = z + step * Hash(n * 5f + j);
                    Quad(vh, At(x - hw, zz), At(x + hw, zz), At(x + hw * 0.4f, zz + len), At(x - hw * 0.4f, zz + len), new Color(0.92f, 0.98f, 1f, 0.42f * fade), none);
                }
            }
        }

        static float Hash(float n) { float v = Mathf.Sin(n * 12.9898f) * 43758.547f; return v - Mathf.Floor(v); }
        public void Redraw() { SetVerticesDirty(); }
    }
}
