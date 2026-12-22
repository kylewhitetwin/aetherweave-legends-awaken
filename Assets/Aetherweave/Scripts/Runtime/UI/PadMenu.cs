using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A controller cursor over the buttons of one open panel (a modal, the ball court's hero list, a scene's choices, the
    /// talk buttons). The d-pad (or the stick) moves a gold outline to the nearest button that way; A presses it.
    /// With autoFirst the first button is picked as the panel opens; otherwise nothing is picked until the d-pad is used.
    /// Built for the city's controller support (20 Dec); any screen can use it the same way.
    /// </summary>
    public class PadMenu
    {
        Transform root;
        bool autoFirst;
        Button cur;
        Outline mark;
        Vector3 curScale = Vector3.one;
        readonly List<Button> found = new List<Button>();

        public Transform Root { get { return root; } }
        public bool HasFocus { get { return Alive(cur); } }

        public void Track(Transform r, bool autoFirst)
        {
            if (r == root) return;
            Clear();
            root = r; this.autoFirst = autoFirst;
        }

        public void Clear()
        {
            Unmark();
            root = null; cur = null;
        }

        /// <summary>Call once a frame after Track: drops a button that vanished and picks the first when it should.</summary>
        public void Update()
        {
            if (root == null || !root.gameObject.activeInHierarchy) { Clear(); return; }
            if (!Alive(cur))
            {
                Unmark(); cur = null;
                if (autoFirst) { Collect(); if (found.Count > 0) Select(found[0]); }
            }
            if (!Pad.Active && mark != null) Unmark();             // touching the screen hides the outline...
            else if (Pad.Active && mark == null && Alive(cur)) Mark(cur);   // ...and the pad brings it back
        }

        /// <summary>Moves to the nearest button in that direction (up is +1). Returns false when nothing lies that way.</summary>
        public bool Step(int dx, int dy)
        {
            if (root == null || (dx == 0 && dy == 0)) return false;
            Collect();
            if (found.Count == 0) return false;
            if (!Alive(cur)) { Select(found[0]); return true; }
            var from = Centre(cur);
            var dir = new Vector2(dx, dy);
            Button best = null; float bestScore = float.MaxValue;
            foreach (var b in found)
            {
                if (b == cur) continue;
                Vector2 d = (Vector2)(Centre(b) - from);
                float along = d.x * dir.x + d.y * dir.y;
                if (along < 4f) continue;
                float across = Mathf.Abs(d.x * dir.y - d.y * dir.x);
                float score = along + across * 2.5f;
                if (score < bestScore) { bestScore = score; best = b; }
            }
            if (best == null) return false;
            Select(best);
            return true;
        }

        public bool Press()
        {
            if (!Alive(cur)) return false;
            var b = cur;
            b.onClick.Invoke();
            return true;
        }

        static bool Alive(Button b) { return b != null && b.gameObject.activeInHierarchy && b.interactable; }

        static Vector3 Centre(Button b)
        {
            var rt = b.transform as RectTransform;
            if (rt == null) return b.transform.position;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }

        void Collect()
        {
            found.Clear();
            if (root == null) return;
            foreach (var b in root.GetComponentsInChildren<Button>(false))
                if (Alive(b)) found.Add(b);
            // reading order: top to bottom, then left to right
            found.Sort((p, q) =>
            {
                Vector3 a = Centre(p), c = Centre(q);
                if (Mathf.Abs(a.y - c.y) > 12f) return c.y.CompareTo(a.y);
                return a.x.CompareTo(c.x);
            });
        }

        void Select(Button b)
        {
            Unmark();
            cur = b;
            if (Pad.Active) Mark(b);
            ScrollTo(b);
        }

        void Mark(Button b)
        {
            mark = b.gameObject.AddComponent<Outline>();
            mark.effectColor = new Color(1f, 0.86f, 0.4f, 1f);
            mark.effectDistance = new Vector2(5f, -5f);
            mark.useGraphicAlpha = false;
            curScale = b.transform.localScale;
            b.transform.localScale = curScale * 1.06f;
        }

        void Unmark()
        {
            if (mark != null)
            {
                if (cur != null) cur.transform.localScale = curScale;
                Object.Destroy(mark);
            }
            mark = null;
        }

        /// <summary>Keeps the picked button in view inside a scrolling list.</summary>
        static void ScrollTo(Button b)
        {
            var sr = b.GetComponentInParent<ScrollRect>();
            if (sr == null || sr.content == null || !sr.vertical) return;
            var view = sr.viewport != null ? sr.viewport : sr.transform as RectTransform;
            if (view == null) return;
            var vc = new Vector3[4]; view.GetWorldCorners(vc);
            var bc = new Vector3[4]; ((RectTransform)b.transform).GetWorldCorners(bc);
            float over = bc[1].y - vc[1].y, under = vc[0].y - bc[0].y;   // above the top, below the bottom
            float shift = over > 0f ? -over - 12f : under > 0f ? under + 12f : 0f;
            if (shift == 0f) return;
            var p = sr.content.anchoredPosition;
            float scale = sr.content.lossyScale.y > 0f ? sr.content.lossyScale.y : 1f;
            sr.content.anchoredPosition = new Vector2(p.x, p.y + shift / scale);
        }
    }
}
