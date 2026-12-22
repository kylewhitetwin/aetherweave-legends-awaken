using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Map labels that would overlap on screen: the most important is shown, the others fade out until the camera
    /// zooms in far enough to part them. Add each label every frame (after placing it), then Apply.
    /// Used by the war room and the patolli board.
    /// </summary>
    public class LabelDeclutter
    {
        struct Item { public RectTransform rt; public CanvasGroup g; public bool visible; public int priority; }
        readonly List<Item> items = new List<Item>();
        readonly List<Rect> shown = new List<Rect>();

        public void Clear() { items.Clear(); }

        /// <summary>A lower priority number wins a place first.</summary>
        public void Add(RectTransform rt, CanvasGroup g, bool visible, int priority)
        {
            if (rt != null && g != null) items.Add(new Item { rt = rt, g = g, visible = visible, priority = priority });
        }

        public void Apply(float fadeStep)
        {
            items.Sort((a, b) => a.priority.CompareTo(b.priority));
            shown.Clear();
            foreach (var it in items)
            {
                bool on = it.visible;
                if (on)
                {
                    var size = it.rt.sizeDelta * it.rt.localScale.x;
                    var r = new Rect(it.rt.anchoredPosition - size * 0.5f, size);
                    foreach (var o in shown) if (o.Overlaps(r)) { on = false; break; }
                    // a label still fading out keeps no room; one shown (or fading in) does
                    if (on) shown.Add(r);
                }
                it.g.alpha = Mathf.MoveTowards(it.g.alpha, on ? 1f : 0f, fadeStep);
            }
        }
    }
}
