using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Lettering like polished gold: pale at the top, a dark line across the middle where the ground is mirrored, light again
    /// below. Each letter is cut into bands so the colours can change part-way down (UIGradient only has the two ends). Add it before
    /// an outline, so the outline keeps its own colour.</summary>
    [DisallowMultipleComponent]
    public class GoldText : BaseMeshEffect
    {
        // from the top (0) to the bottom (1) of the line
        static readonly float[] At = { 0f, 0.30f, 0.46f, 0.53f, 0.62f, 0.78f, 1f };
        static readonly Color32[] Tone =
        {
            new Color32(255, 252, 226, 255), new Color32(255, 246, 200, 255), new Color32(255, 222, 120, 255), new Color32(224, 150, 48, 255),
            new Color32(246, 190, 84, 255), new Color32(255, 232, 150, 255), new Color32(255, 240, 180, 255),
        };
        readonly List<UIVertex> from = new List<UIVertex>();

        public static Color At01(float d)
        {
            d = Mathf.Clamp01(d);
            for (int i = 1; i < At.Length; i++) if (d <= At[i]) return Color.Lerp(Tone[i - 1], Tone[i], (d - At[i - 1]) / (At[i] - At[i - 1]));
            return Tone[Tone.Length - 1];
        }

        static UIVertex Mix(UIVertex a, UIVertex b, float k, Color c)
        {
            UIVertex v = a; v.position = Vector3.Lerp(a.position, b.position, k); v.uv0 = Vector4.Lerp(a.uv0, b.uv0, k); v.color = c; return v;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            from.Clear(); vh.GetUIVertexStream(from);   // six to a letter: top left, top right, bottom right, bottom right, bottom left, top left
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < from.Count; i++) { lo = Mathf.Min(lo, from[i].position.y); hi = Mathf.Max(hi, from[i].position.y); }
            float h = Mathf.Max(0.001f, hi - lo); int n = 0;
            vh.Clear();
            for (int q = 0; q + 5 < from.Count; q += 6)
            {
                UIVertex tl = from[q], tr = from[q + 1], br = from[q + 2], bl = from[q + 4];
                float d0 = (hi - tl.position.y) / h, d1 = (hi - bl.position.y) / h; if (d1 - d0 < 0.0001f) continue;
                float alpha = tl.color.a / 255f; int rows = 0;
                for (int s = -1; s < At.Length; s++)
                {
                    // his top edge, then every band line inside him, then his bottom edge
                    float d = s < 0 ? d0 : At[s]; if (s >= 0 && (d <= d0 || d >= d1)) continue;
                    Row(vh, tl, tr, br, bl, (d - d0) / (d1 - d0), d, alpha); rows++;
                }
                Row(vh, tl, tr, br, bl, 1f, d1, alpha); rows++;
                for (int r = 0; r < rows - 1; r++) { int v = n + r * 2; vh.AddTriangle(v, v + 1, v + 3); vh.AddTriangle(v + 3, v + 2, v); }
                n += rows * 2;
            }
        }

        static void Row(VertexHelper vh, UIVertex tl, UIVertex tr, UIVertex br, UIVertex bl, float k, float d, float alpha)
        {
            Color c = At01(d); c.a = alpha; vh.AddVert(Mix(tl, bl, k, c)); vh.AddVert(Mix(tr, br, k, c));
        }
    }
}
