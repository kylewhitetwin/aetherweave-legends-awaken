using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Vertical two-colour gradient applied to a UI graphic's vertex colours.</summary>
    [DisallowMultipleComponent]
    public class UIGradient : BaseMeshEffect
    {
        public Color top = Color.white;
        public Color bottom = Color.white;
        readonly List<UIVertex> verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                UIVertex v = new UIVertex();
                vh.PopulateUIVertex(ref v, i);
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float h = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                UIVertex v = new UIVertex();
                vh.PopulateUIVertex(ref v, i);
                Color g = Color.Lerp(bottom, top, (v.position.y - min) / h);
                Color baseColor = v.color;
                v.color = baseColor * g;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
