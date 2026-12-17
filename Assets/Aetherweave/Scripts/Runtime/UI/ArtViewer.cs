using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Full-screen art viewer for a hero (the "model viewer" of gacha games): pinch or scroll to zoom,
    /// drag to move, double-tap to zoom in or out, tap to hide the controls. Switch unlocked outfits,
    /// change the backdrop, and hear the hero say a line. Back or Close shuts it.
    /// </summary>
    public static class ArtViewer
    {
        static readonly string[] BackdropNames = { "Dark", "Element glow", "Home backdrop" };
        static int backdrop = 1;

        public static void Show(CharacterData c, int costume)
        {
            var h = Game.Owned(c.id);
            var unlocked = new List<int> { 0 };
            for (int i = 1; i < c.CostumeCount; i++)
                if (h != null && h.bond >= c.costumes[i - 1].bondRequired) unlocked.Add(i);
            int ci = Mathf.Max(0, unlocked.IndexOf(costume));

            var sheet = GameRoot.I.Sheet(Color.black);
            var bgDark = UI.Image(sheet, new Color32(10, 6, 18, 255), UI.White, "Dark");
            UI.Fill(bgDark.rectTransform);
            var bgHome = UI.Cover(sheet, HomeScreen.HomeBackground(), new Color(0.45f, 0.4f, 0.52f, 1f));
            var bgGlow = UI.Image(sheet, ElementInfo.Color(c.element) * new Color(1, 1, 1, 0.55f), UI.Soft, "Glow");
            UI.Place(bgGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 1500));

            // the stage catches gestures; the art sits inside it
            var stage = UI.Image(sheet, new Color(0, 0, 0, 0), UI.White, "Stage");
            UI.Fill(stage.rectTransform);
            stage.raycastTarget = true;
            var art = UI.Image(stage.transform, c.GetTint(unlocked[ci]), c.GetPortrait(unlocked[ci]), "Art");
            art.preserveAspect = true;
            art.raycastTarget = false;
            UI.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 960));
            var zoom = stage.gameObject.AddComponent<ZoomPan>();
            zoom.target = art.rectTransform;

            // controls (tap the art to hide them)
            var chrome = UI.Fill(UI.Node("Controls", sheet));
            var cg = chrome.gameObject.AddComponent<CanvasGroup>();
            zoom.chrome = cg;

            var name = UI.Text(chrome, "<b>" + c.displayName + "</b>\n<size=26><color=#e8c46c><i>" + c.title + "</i></color></size>", 44, UI.Ink, TextAnchor.UpperLeft, true);
            UI.Shadow(name, 3);
            UI.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(900, 110));
            var stars = AscensionUI.Stars(chrome, c, 34);
            UI.Place(stars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -146), new Vector2(c.rarity * 35, 34));
            var close = UI.Button(chrome, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 26);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(160, 72));

            // a caption for voice lines
            var cap = UI.Image(chrome, new Color32(255, 248, 234, 235), UI.Rounded, "Caption");
            UI.Place(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(900, 90));
            var capText = UI.Text(cap.transform, "", 26, new Color32(42, 26, 16, 255), TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UI.Fill(capText.rectTransform, 20, 6, 20, 6);
            cap.gameObject.SetActive(false);

            var bar = UI.Node("Bar", chrome);
            UI.Place(bar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1500, 90));
            UI.HLayout(bar, 14, 0, TextAnchor.MiddleCenter);

            Text outfitLabel = null;
            System.Action applyOutfit = () =>
            {
                int cos = unlocked[ci];
                art.sprite = c.GetPortrait(cos);
                art.color = c.GetTint(cos);
                if (outfitLabel != null) outfitLabel.text = cos == 0 ? "Default outfit" : c.costumes[cos - 1].name;
            };
            if (unlocked.Count > 1)
            {
                UI.Size(UI.Button(bar, "‹", () => { ci = (ci + unlocked.Count - 1) % unlocked.Count; applyOutfit(); }, BtnStyle.Dark, 36), 70, 70);
                var ol = UI.Image(bar, new Color(0, 0, 0, 0.45f), UI.Pill, "Outfit");
                UI.Size(ol, 300, 70);
                outfitLabel = UI.Text(ol.transform, "", 24, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(outfitLabel.rectTransform, 10, 0, 10, 0);
                UI.Size(UI.Button(bar, "›", () => { ci = (ci + 1) % unlocked.Count; applyOutfit(); }, BtnStyle.Dark, 36), 70, 70);
                applyOutfit();
            }

            Button bgBtn = null;
            System.Action applyBackdrop = () =>
            {
                bgDark.gameObject.SetActive(true);
                bgHome.gameObject.SetActive(backdrop == 2);
                bgGlow.gameObject.SetActive(backdrop == 1);
                if (bgBtn != null) bgBtn.GetComponentsInChildren<Text>(true)[0].text = "Backdrop: " + BackdropNames[backdrop];
            };
            bgBtn = UI.Button(bar, "", () => { backdrop = (backdrop + 1) % BackdropNames.Length; applyBackdrop(); }, BtnStyle.Dark, 22);
            UI.Size(bgBtn, 290, 70);
            applyBackdrop();

            UI.Size(UI.Button(bar, "Voice", () =>
            {
                string line = c.tapLines != null && c.tapLines.Count > 0 ? c.tapLines[Random.Range(0, c.tapLines.Count)] : c.quote;
                cap.gameObject.SetActive(true);
                capText.text = "“" + line + "”";
                Voice.Speak(c, line, VoiceMood.Happy);
            }, BtnStyle.Dark, 22), 140, 70);
            UI.Size(UI.Button(bar, "Reset view", zoom.ResetView, BtnStyle.Dark, 22), 190, 70);
            UI.Size(UI.Button(bar, "Hide controls", zoom.ToggleChrome, BtnStyle.Dark, 22), 210, 70);

            var hint = UI.Text(chrome, UI.ByDevice("Pinch to zoom · drag to move · double-tap to zoom · tap to hide controls", "Scroll to zoom · drag to move · double-click to zoom · click to hide controls"), 20, UI.Mute, TextAnchor.MiddleCenter);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 124), new Vector2(1200, 26));
        }
    }

    /// <summary>Zoom and pan for the art viewer. Pinch (two fingers) or mouse wheel zooms; one finger drags.</summary>
    public class ZoomPan : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        public RectTransform target;
        public CanvasGroup chrome;
        const float MinZoom = 1f, MaxZoom = 3.5f;
        float zoom = 1f;
        float lastPinch = -1f;
        bool dragged;

        public void ResetView() { zoom = 1f; if (target != null) { target.localScale = Vector3.one; target.anchoredPosition = Vector2.zero; } }

        public void ToggleChrome()
        {
            if (chrome == null) return;
            bool show = chrome.alpha < 0.5f;
            chrome.alpha = show ? 1f : 0f;
            chrome.blocksRaycasts = show;
        }

        public void OnDrag(PointerEventData e)
        {
            if (target == null || Input.touchCount > 1) return;
            dragged = true;
            var rt = (RectTransform)transform;
            Vector2 a, b;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, null, out a) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position - e.delta, null, out b))
                Pan(a - b);
        }

        public void OnScroll(PointerEventData e) { SetZoom(zoom * (1f + e.scrollDelta.y * 0.12f)); }

        public void OnPointerClick(PointerEventData e)
        {
            if (dragged) { dragged = false; return; }
            if (e.clickCount >= 2) { SetZoom(zoom > 1.2f ? 1f : 2.2f); ToggleChrome(); } // the first click of the pair already toggled
            else ToggleChrome();
        }

        void Update()
        {
            if (target == null) return;
            try
            {
                if (Input.touchCount == 2)
                {
                    var t0 = Input.GetTouch(0); var t1 = Input.GetTouch(1);
                    float d = (t0.position - t1.position).magnitude;
                    if (lastPinch > 0) SetZoom(zoom * d / lastPinch);
                    lastPinch = d;
                    dragged = true;
                }
                else lastPinch = -1f;
            }
            catch (System.InvalidOperationException) { enabled = false; }
        }

        void SetZoom(float z)
        {
            zoom = Mathf.Clamp(z, MinZoom, MaxZoom);
            target.localScale = Vector3.one * zoom;
            Pan(Vector2.zero);
        }

        void Pan(Vector2 delta)
        {
            var area = ((RectTransform)transform).rect.size;
            var size = target.rect.size * zoom;
            var p = target.anchoredPosition + delta;
            float mx = Mathf.Max(0, (size.x - area.x) * 0.5f), my = Mathf.Max(0, (size.y - area.y) * 0.5f);
            if (zoom <= 1.001f) { mx = 0; my = 0; }
            p.x = Mathf.Clamp(p.x, -mx - 200, mx + 200);
            p.y = Mathf.Clamp(p.y, -my - 200, my + 200);
            if (zoom <= 1.001f) p = Vector2.zero;
            target.anchoredPosition = p;
        }
    }
}
