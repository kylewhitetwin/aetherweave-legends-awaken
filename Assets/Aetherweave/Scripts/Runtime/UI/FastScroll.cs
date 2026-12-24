using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A carved scrollbar down the right edge of a long list (owner, 23 Dec: "a scroll wheel bar to go through the
    /// characters faster"): drag the gold handle and the list follows at full speed, tap the track to jump there.
    /// While dragging, a bubble beside the handle says where you are (the label callback: rarity, letter, level...).
    /// Shown only when the list is taller than the screen; ordinary swiping still works.
    /// </summary>
    public class FastScroll : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        ScrollRect sr;
        RectTransform track, handle, bubble;
        Text bubbleText;
        Func<string> label;
        CanvasGroup group;
        bool held;
        float handleH;

        /// <summary>Adds the bar to the scroll view that holds <paramref name="content"/> (what UI.Scroll returned).</summary>
        public static FastScroll Add(RectTransform content, Func<string> label)
        {
            var sr = content != null ? content.GetComponentInParent<ScrollRect>() : null;
            if (sr == null) return null;
            bool phone = UI.Phone;
            float w = phone ? 26f : 18f;
            var bg = UI.Image(sr.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.78f), UI.Pill, "FastScroll");
            bg.raycastTarget = true;
            UI.Trim(bg, UI.GoldDark);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-w - 8f, 20f); rt.offsetMax = new Vector2(-8f, -20f);
            var fs = bg.gameObject.AddComponent<FastScroll>();
            fs.sr = sr; fs.track = rt; fs.label = label;
            fs.group = bg.gameObject.AddComponent<CanvasGroup>();

            fs.handleH = phone ? 96f : 70f;
            var h = UI.Image(rt, Color.white, UI.Pill, "Handle");
            var g = h.gameObject.AddComponent<UIGradient>(); g.top = UI.GoldBright; g.bottom = UI.GoldDark;
            UI.Trim(h, UI.Gold);
            h.raycastTarget = false;
            fs.handle = h.rectTransform;
            fs.handle.anchorMin = new Vector2(0, 1); fs.handle.anchorMax = new Vector2(1, 1); fs.handle.pivot = new Vector2(0.5f, 0.5f);
            fs.handle.sizeDelta = new Vector2(phone ? 10f : 8f, fs.handleH);
            var sun = Relic.Sun(fs.handle, w + 14f, 0f);
            sun.anchorMin = sun.anchorMax = new Vector2(0.5f, 0.5f); sun.anchoredPosition = Vector2.zero;

            var b = UI.Image(rt, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.95f), UI.RoundedSmall, "Bubble");
            UI.Trim(b, UI.Gold);
            b.raycastTarget = false;
            fs.bubble = b.rectTransform;
            fs.bubble.anchorMin = fs.bubble.anchorMax = new Vector2(0, 1); fs.bubble.pivot = new Vector2(1, 0.5f);
            fs.bubble.sizeDelta = new Vector2(phone ? 210f : 170f, phone ? 72f : 56f);
            fs.bubbleText = UI.Text(fs.bubble, "", phone ? 30 : 24, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(fs.bubbleText.rectTransform, 8, 4, 8, 4);
            fs.bubbleText.resizeTextForBestFit = true; fs.bubbleText.resizeTextMinSize = 14; fs.bubbleText.resizeTextMaxSize = phone ? 30 : 24;
            fs.bubble.gameObject.SetActive(false);
            return fs;
        }

        void LateUpdate()
        {
            if (sr == null || sr.content == null || sr.viewport == null) return;
            bool longList = sr.content.rect.height > sr.viewport.rect.height + 10f;
            group.alpha = longList ? 1f : 0f;
            group.blocksRaycasts = longList;
            if (!longList) return;
            float travel = Mathf.Max(1f, track.rect.height - handleH);
            float t = 1f - Mathf.Clamp01(sr.verticalNormalizedPosition);   // 0 at the top
            handle.anchoredPosition = new Vector2(0, -handleH * 0.5f - t * travel);
            if (held && bubble != null)
            {
                bubble.anchoredPosition = new Vector2(-14f, handle.anchoredPosition.y);
                string s = label != null ? label() : "";
                if (bubbleText.text != s) bubbleText.text = s;
                bubble.gameObject.SetActive(!string.IsNullOrEmpty(s));
            }
        }

        void Jump(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local)) return;
            float travel = Mathf.Max(1f, track.rect.height - handleH);
            float fromTop = track.rect.yMax - local.y - handleH * 0.5f;
            float t = Mathf.Clamp01(fromTop / travel);
            sr.velocity = Vector2.zero;
            sr.verticalNormalizedPosition = 1f - t;
        }

        public void OnPointerDown(PointerEventData e) { held = true; Jump(e); }
        public void OnPointerUp(PointerEventData e) { held = false; if (bubble != null) bubble.gameObject.SetActive(false); }
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnBeginDrag(PointerEventData e) { held = true; }   // swallowed here, so the list doesn't drag too
        public void OnDrag(PointerEventData e) { Jump(e); }
        public void OnEndDrag(PointerEventData e) { }
    }

    /// <summary>Keeps a scroll view's top just under a pinned header (owner, 23 Dec: the hero search stays on screen).</summary>
    public class PinBelow : MonoBehaviour
    {
        public RectTransform header;
        float last = -1f;
        void LateUpdate()
        {
            if (header == null) return;
            float h = header.rect.height;
            if (Mathf.Abs(h - last) < 0.5f) return;
            last = h;
            var rt = (RectTransform)transform;
            rt.offsetMax = new Vector2(rt.offsetMax.x, -h);
        }
    }
}
