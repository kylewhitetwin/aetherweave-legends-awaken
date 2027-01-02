using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>A minigame's ladder (Follow the Bean, Drum Circle): a card for each hero, in order, with what to expect of him.</summary>
    public static class LadderCards
    {
        public class Rung { public CharacterData hero; public string about, tag, shut = "Beat {0} first."; public bool open; public Action play; }

        public static void Draw(RectTransform stage, float W, float H, List<Rung> l)
        {
            if (l.Count == 0) return; float gap = 18f, w = Mathf.Min(344f, (W - 72f - gap * (l.Count - 1)) / l.Count), x0 = W * 0.5f - ((w + gap) * l.Count - gap) * 0.5f;
            for (int i = 0; i < l.Count; i++)
            {
                var r = l[i]; bool beaten = !string.IsNullOrEmpty(r.tag), next = r.open && !beaten, last = i == l.Count - 1;
                var card = UI.Image(stage, next ? new Color(0.2f, 0.14f, 0.08f, 0.97f) : new Color(0.11f, 0.08f, 0.055f, 0.95f), UI.Rounded, "Card_" + r.hero.id); UI.Trim(card, next || last ? UI.GoldBright : UI.SandstoneDark, true); UI.Place(card.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x0 + i * (w + gap), H * 0.5f - 330f), new Vector2(w, 600));
                var window = UI.Node("Window", card.transform); window.gameObject.AddComponent<RectMask2D>(); UI.Place(window, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(w - 44f, 300));
                var art = UI.Image(window, r.open ? Color.white : new Color(0.1f, 0.075f, 0.06f, 1f), r.hero.Expression(Emotion.Neutral) ?? r.hero.GetPortrait(0), "Art"); art.raycastTarget = false; art.preserveAspect = true; UI.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(w * 0.96f, w * 1.36f));
                Line(card.transform, r.hero.ShortName, 34, 22, r.open ? UI.Gold : UI.Mute, -330f, w - 30f, 50f, true); var about = Line(card.transform, r.open ? r.about : string.Format(r.shut, l[i - 1].hero.ShortName), 26, 20, r.open ? UI.Ink : UI.Mute, -386f, w - 48f, 108f, false); about.alignment = TextAnchor.UpperCenter;
                if (!r.open) continue;
                var b = UI.Button(card.transform, beaten ? "Again" : "Play", r.play, beaten ? BtnStyle.Dark : BtnStyle.Gold, 30); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(w - 60f, 100)); UI.Click(card, r.play);
                if (!beaten) continue;
                var tag = UI.Image(card.transform, UI.Jade, UI.Pill, "Tag"); tag.raycastTarget = false; UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -312), new Vector2(w - 90f, 40)); var t = UI.Text(tag.transform, r.tag, 23, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(t.rectTransform, 6, 0, 6, 2); Fit(t, 17, 23);
            }
        }

        static Text Line(Transform p, string s, int size, int least, Color c, float y, float w, float h, bool title)
        {
            var t = UI.Text(p, s, size, c, TextAnchor.MiddleCenter, title, title ? FontStyle.Bold : FontStyle.Normal); UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(w, h)); Fit(t, least, size); return t;
        }
        static void Fit(Text t, int least, int most) { t.raycastTarget = false; t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = most; }

        /// <summary>A name and a row of dots that fill up; returns their insides.</summary>
        public static List<Image> Dots(Transform p, string name, int n, float y, float gap = 44f)
        {
            var t = UI.Text(p, name, 27, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); t.raycastTarget = false; UI.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, y), new Vector2(130, 40)); var into = new List<Image>();
            for (int i = 0; i < n; i++) { var ring = UI.Image(p, UI.Sandstone, UI.Circle, "Dot"); ring.raycastTarget = false; UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190 + i * gap, y), new Vector2(30, 30)); var d = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "In"); UI.Fill(d.rectTransform, 3, 3, 3, 3); into.Add(d); }
            return into;
        }
    }
}
