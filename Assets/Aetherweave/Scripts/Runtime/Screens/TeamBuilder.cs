using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Build Team's mini hero cards (owner, 23 Dec): the hero's left-facing bust (Resources/Sides/&lt;id&gt;_bust_l, else his
    /// portrait) over a backdrop in his element's colour, element and class stacked top-left, a slim name strip with his
    /// level, and a rim in his rarity colour. Many fit on screen; they are dragged onto the formation slots.
    /// </summary>
    public static class MiniCards
    {
        public static Image Make(Transform parent, CharacterData c, float w, float h, bool dim = false)
        {
            var owned = Game.Owned(c.id);
            var ec = ElementInfo.Color(c.element);
            var root = UI.Image(parent, new Color(ec.r * 0.3f, ec.g * 0.3f, ec.b * 0.3f, 1f), UI.White, "Mini_" + c.id);
            root.raycastTarget = true;
            var rt = root.rectTransform;
            rt.sizeDelta = new Vector2(w, h);
            root.gameObject.AddComponent<RectMask2D>();
            // a soft glow behind the bust
            var glow = UI.Image(rt, new Color(ec.r, ec.g, ec.b, 0.35f), UI.Soft, "Glow");
            glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w * 1.4f, w * 1.4f));
            int costume = owned != null ? owned.costume : 0;
            var bust = Resources.Load<Sprite>("Sides/" + c.id + "_bust_l");
            var art = UI.Image(rt, c.GetTint(costume), bust != null ? bust : c.GetPortrait(costume), "Bust");
            art.raycastTarget = false; art.preserveAspect = true;
            var sp = art.sprite;
            float aw = w * (bust != null ? 1.25f : 1.05f);
            float ah = sp != null ? aw * sp.rect.height / Mathf.Max(1f, sp.rect.width) : h;
            var art_rt = art.rectTransform;
            art_rt.anchorMin = art_rt.anchorMax = new Vector2(0, 1); art_rt.pivot = new Vector2(0, 1);
            art_rt.sizeDelta = new Vector2(aw, ah);
            // head and shoulders: a left-facing bust's face sits left of centre, about a third down
            art_rt.anchoredPosition = bust != null ? new Vector2(-w * 0.1f, ah * 0.06f) : new Vector2(-w * 0.025f, 0);
            // element above class, top-left
            float ic = Mathf.Round(w * 0.2f);
            var el = UI.ElementIcon(rt, c.element, ic); el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -3), new Vector2(ic, ic));
            var pi = UI.PersonalityIcon(rt, ClassInfo.Archetype(c.Class), ic); pi.raycastTarget = false;
            UI.Place(pi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -5 - ic), new Vector2(ic, ic));
            // name strip
            var strip = UI.Image(rt, new Color(0.05f, 0.04f, 0.035f, 0.88f), UI.White, "Name");
            strip.raycastTarget = false;
            var srt = strip.rectTransform; srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0.5f, 0);
            srt.sizeDelta = new Vector2(0, h * 0.24f); srt.anchoredPosition = Vector2.zero;
            var nm = UI.Text(srt, c.displayName.Length > 12 ? c.ShortName : c.displayName, Mathf.RoundToInt(h * 0.1f), UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
            nm.rectTransform.anchorMin = new Vector2(0, 0.4f); nm.rectTransform.anchorMax = new Vector2(1, 1);
            nm.rectTransform.offsetMin = new Vector2(3, 0); nm.rectTransform.offsetMax = new Vector2(-3, 0);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 9; nm.resizeTextMaxSize = nm.fontSize;
            if (owned != null)
            {
                var lv = UI.Text(srt, "Lv " + owned.level, Mathf.RoundToInt(h * 0.08f), UI.Mute, TextAnchor.LowerCenter, false, FontStyle.Bold);
                lv.rectTransform.anchorMin = new Vector2(0, 0); lv.rectTransform.anchorMax = new Vector2(1, 0.45f);
                lv.rectTransform.offsetMin = lv.rectTransform.offsetMax = Vector2.zero;
            }
            // the rarity rim
            var rim = UI.Image(rt, new Color(0, 0, 0, 0.004f), UI.White, "Rim");
            rim.raycastTarget = false; UI.Fill(rim.rectTransform);
            var ol = rim.gameObject.AddComponent<Outline>(); ol.effectColor = UI.RarityColor(c.rarity); ol.effectDistance = new Vector2(2.5f, -2.5f);
            var ol2 = rim.gameObject.AddComponent<Outline>(); ol2.effectColor = UI.RarityColor(c.rarity); ol2.effectDistance = new Vector2(-2.5f, 2.5f);
            if (dim)
            {
                var d = UI.Image(rt, new Color(0, 0, 0, 0.5f), UI.White, "InTeam"); d.raycastTarget = false; UI.Fill(d.rectTransform);
                var tick = UI.Text(rt, "✓", Mathf.RoundToInt(h * 0.2f), UI.GoldBright, TextAnchor.UpperRight, false, FontStyle.Bold);
                UI.Fill(tick.rectTransform, 4, 2, 6, 2); UI.Shadow(tick, 2);
            }
            return root;
        }
    }

    /// <summary>
    /// Hold a mini card (0.25 s) and it lifts and follows the finger; drop it on a formation slot. A quick drag scrolls the
    /// list instead (the events go to the ScrollRect). Released in place after the hold: onHoldRelease (his page).
    /// </summary>
    public class TeamDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string heroId;
        public int fromSlot = -1;           // the slot it was in (dragged out of the bar), or -1 from the list
        public RectTransform layer;         // the screen root, where the lifted copy floats
        public Func<Vector2, int> slotAt;   // the slot under a screen point, or -1
        public Action<int> onHover;         // the slot under the finger while dragging (-1 none)
        public Action<TeamDrag, int> onDrop; // dropped: the slot, or -1 (off the bar)
        public Action onHoldRelease;
        public float hold = 0.25f;

        ScrollRect sr;
        bool down, picked, dragging, scrolling;
        float downAt;
        Vector2 downPos;
        RectTransform ghost;
        PointerEventData press;

        void Awake() { sr = GetComponentInParent<ScrollRect>(); }

        public void OnPointerDown(PointerEventData e) { press = e; down = true; picked = false; dragging = false; downAt = Time.unscaledTime; downPos = e.position; }

        void Update()
        {
            if (!down || picked || scrolling) return;
            if (Time.unscaledTime - downAt >= hold) Pick(downPos);
        }

        void Pick(Vector2 at)
        {
            picked = true;
            if (press != null) press.eligibleForClick = false;   // letting go now won't also tap
            Haptics.Tick();
            if (layer == null) return;
            // the lifted copy: this card, a little bigger, following the finger
            var copy = Instantiate(gameObject, layer, false);
            foreach (var d in copy.GetComponentsInChildren<TeamDrag>(true)) Destroy(d);
            foreach (var b in copy.GetComponentsInChildren<Button>(true)) Destroy(b);
            foreach (var g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var le = copy.GetComponent<LayoutElement>(); if (le == null) le = copy.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            ghost = copy.GetComponent<RectTransform>();
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f); ghost.pivot = new Vector2(0.5f, 0.5f);
            ghost.sizeDelta = ((RectTransform)transform).rect.size;
            ghost.localScale = Vector3.one * 1.12f;
            var cg = copy.AddComponent<CanvasGroup>(); cg.alpha = 0.92f; cg.blocksRaycasts = false;
            ghost.SetAsLastSibling();
            Follow(at);
        }

        void Follow(Vector2 screen)
        {
            if (ghost == null || layer == null) return;
            Vector2 lp;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out lp);
            ghost.localPosition = new Vector3(lp.x, lp.y + 20f, 0f);
        }

        public void OnInitializePotentialDrag(PointerEventData e) { if (sr != null) sr.OnInitializePotentialDrag(e); }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!picked)
            {
                // a quick drag: it's a scroll
                scrolling = true;
                if (sr != null) sr.OnBeginDrag(e);
                return;
            }
            dragging = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (scrolling) { if (sr != null) sr.OnDrag(e); return; }
            if (!picked) return;
            Follow(e.position);
            if (onHover != null && slotAt != null) onHover(slotAt(e.position));
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (scrolling) { if (sr != null) sr.OnEndDrag(e); scrolling = false; return; }
            if (!picked) return;
            int slot = slotAt != null ? slotAt(e.position) : -1;
            Finish();
            if (onHover != null) onHover(-1);
            if (onDrop != null) onDrop(this, slot);
        }

        public void OnPointerUp(PointerEventData e)
        {
            down = false;
            if (picked && !dragging)
            {
                // held and let go without moving: his page
                Finish();
                if (onHoldRelease != null) onHoldRelease();
            }
            if (!dragging) picked = false;
        }

        void Finish()
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
            picked = false; dragging = false;
        }

        void OnDisable() { if (ghost != null) Destroy(ghost.gameObject); ghost = null; }
    }
}
