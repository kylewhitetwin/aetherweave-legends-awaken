using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Reusable pieces: hero cards, portrait boxes, bars.</summary>
    public static class Widgets
    {
        public static Image PortraitBox(Transform parent, Sprite art, Color tint, string name = "Portrait")
        {
            var mask = UI.Image(parent, Color.white, UI.Rounded, name);
            var m = mask.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = false;
            var img = UI.Image(mask.transform, art != null ? tint : new Color(0.2f, 0.15f, 0.3f, 1), art, "Art");
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            UI.Fill(img.rectTransform);
            if (art != null)
            {
                // crop to fill the frame instead of stretching
                var f = img.gameObject.AddComponent<AspectRatioFitter>();
                f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                f.aspectRatio = art.rect.width / Mathf.Max(1f, art.rect.height);
            }
            return mask;
        }

        public static Button HeroCard(Transform parent, CharacterData c, Action onClick, bool locked = false, bool selected = false, bool isNew = false, bool showLevel = true)
        {
            var root = UI.Image(parent, new Color32(26, 16, 40, 255), UI.Rounded, "Card_" + c.id);
            root.raycastTarget = true;
            UI.Outline(root, UI.RarityColor(c.rarity), 3);
            var owned = Game.Owned(c.id);
            int costume = owned != null ? owned.costume : 0;
            var pb = PortraitBox(root.transform, c.GetPortrait(costume), locked ? new Color(0.25f, 0.25f, 0.25f) : c.GetTint(costume));
            pb.rectTransform.anchorMin = new Vector2(0, 1); pb.rectTransform.anchorMax = new Vector2(1, 1); pb.rectTransform.pivot = new Vector2(0.5f, 1);
            pb.rectTransform.offsetMin = new Vector2(4, 0); pb.rectTransform.offsetMax = new Vector2(-4, -4);
            var fitter = pb.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = 1;
            var el = UI.ElementIcon(root.transform, c.element, 36);
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(36, 36));
            if (owned != null && showLevel)
            {
                var lv = UI.Image(root.transform, new Color(0, 0, 0, 0.65f), UI.Pill, "Level");
                UI.Place(lv.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -10), new Vector2(76, 30));
                var lt = UI.Text(lv.transform, "Lv " + owned.level, 18, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(lt.rectTransform);
            }
            if (owned != null && Game.Unread(c) > 0)
            {
                var dot = UI.Image(root.transform, UI.Red, UI.Circle, "Story");
                UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-18, -56), new Vector2(18, 18));
                UI.Outline(dot, Color.white, 2);
            }
            if (isNew)
            {
                var n = UI.Image(root.transform, UI.Red, UI.RoundedSmall, "New");
                UI.Place(n.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -48), new Vector2(70, 28));
                var nt = UI.Text(n.transform, "NEW", 17, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(nt.rectTransform);
            }
            var name = UI.Text(root.transform, c.displayName, 20, locked ? UI.Mute : UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Place(name.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 30), new Vector2(180, 28));
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 12; name.resizeTextMaxSize = 20; name.horizontalOverflow = HorizontalWrapMode.Wrap;
            var stars = UI.Stars(root.transform, c.rarity, 16);
            UI.Place(stars, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 8), new Vector2(c.rarity * 17, 16));
            if (locked)
            {
                var lt = UI.Text(root.transform, "Not recruited", 18, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(lt.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190, 30));
            }
            if (selected)
            {
                var sel = UI.Image(root.transform, new Color(1, 1, 1, 0), UI.Rounded, "Selected");
                UI.Fill(sel.rectTransform, -4, -4, -4, -4);
                UI.Outline(sel, Color.white, 4);
                var check = UI.Image(root.transform, UI.Gold, UI.Circle, "Check");
                UI.Place(check.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(26, 26));
            }
            return onClick != null ? UI.Click(root, onClick) : null;
        }

        public static Image Bar(Transform parent, float value, Color color, float height = 10)
        {
            var bg = UI.Image(parent, new Color(0, 0, 0, 0.6f), UI.Pill, "Bar");
            var fill = UI.Image(bg.transform, color, UI.White, "Fill");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(value);
            UI.Fill(fill.rectTransform, 2, 2, 2, 2);
            UI.Size(bg, -1, height);
            return fill;
        }

        public static Text Header(Transform parent, string title, string sub)
        {
            var t = UI.Text(parent, title, 46, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 60);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = UI.Text(parent, sub, 24, UI.Mute);
                UI.Size(s, -1, 34);
            }
            return t;
        }

        public static RectTransform Row(Transform parent, float height, float spacing = 12)
        {
            var r = UI.Node("Row", parent);
            UI.HLayout(r, spacing);
            UI.Size(r, -1, height);
            return r;
        }

        public static RectTransform GridOf(Transform parent, Vector2 cell, int count, float width = 1760)
        {
            var g = UI.Node("Grid", parent);
            var grid = UI.Grid(g, cell, new Vector2(16, 16));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            int cols = Mathf.Max(1, Mathf.FloorToInt((width + 16) / (cell.x + 16)));
            grid.constraintCount = cols;
            int rows = Mathf.CeilToInt(count / (float)cols);
            UI.Size(g, -1, Mathf.Max(0, rows * (cell.y + 16) - 16));
            return g;
        }
    }
}
