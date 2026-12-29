using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// An event's store and its mini-game's page (Kyle, 29 Dec, from the pictures he approved). The store: the event's hero keeps
    /// it, and every thing is a big picture with its price; a tap tells what it does. The game: its painted place across the whole
    /// page, the prizes as pictures along a score track, and Play. HowTo is the card before a round: pictures with their points.
    /// </summary>
    public partial class EventScreen
    {
        // ---------- store ----------

        const float KeeperW = 540f;
        string thanks;      // what the keeper says after an exchange (the page is rebuilt)
        int sayAt;

        static readonly Dictionary<string, string[]> StoreLines = new Dictionary<string, string[]>
        {
            { "tezca", new[] { "Get the gold one! It's shiny. That's how you know it's good.", "I picked everything myself. Well, I pointed.", "The honey treats are not for me. Mostly." } },
            { "kemmet", new[] { "Take your time. Everybody does, in the end.", "All of it has been weighed. Twice.", "I'm on holiday. This is what I do on holiday." } },
        };
        static readonly Dictionary<string, string> Thanks = new Dictionary<string, string>
        {
            { "tezca", "Good pick! I would have picked that. I would have picked two." },
            { "kemmet", "A fair trade. I would know." },
        };

        string KeeperLine()
        {
            if (thanks != null) { string t = thanks; thanks = null; return t; }
            string[] l;
            if (e.featuredHero != null && StoreLines.TryGetValue(e.featuredHero.id, out l)) return l[sayAt++ % l.Length];
            return Talk(e);
        }

        void StoreTab(RectTransform area)
        {
            var who = e.featuredHero;
            if (who != null)
            {
                var cut = who.portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + who.portrait.name) : null;
                var art = cut != null ? HomeScreen.CutoutArt(area, cut, Color.white) : UI.FadedArt(area, who.portrait, Color.white);
                UI.Place(art.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(KeeperW * 0.5f - 6, -24), new Vector2(640, 640));
                var bub = UI.Image(area, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Bubble");
                ResultsUI.At(bub.rectTransform, 4, 8, KeeperW - 30, 150);
                UI.BubblePaper(bub, 150);
                UI.Trim(bub, UI.Sandstone, true);
                ResultsUI.Line(bub.transform, who.ShortName, 27, new Color32(138, 74, 26, 255), 28, 14, 440, 34, false, TextAnchor.MiddleLeft, 0).fontStyle = FontStyle.Bold;
                var says = ResultsUI.Line(bub.transform, KeeperLine(), 29, new Color32(42, 26, 16, 255), 28, 50, KeeperW - 86, 84, false, TextAnchor.UpperLeft, 0);
                art.raycastTarget = true;
                var hop = art.gameObject.AddComponent<HappyHop>();
                UI.Click(art, () => { says.text = KeeperLine(); hop.Hop(22f); }, false);
            }
            var list = new List<ShopItem>();
            foreach (var i in e.store) if (i != null && i.enabled) list.Add(i);
            int gold = list.FindIndex(i => i.kind == ShopItemKind.Totem5);   // the finest thing first
            if (gold > 0) { var g = list[gold]; list.RemoveAt(gold); list.Insert(0, g); }

            var right = UI.Node("Items", area);
            UI.Fill(right, KeeperW, 0, 0, 0);
            var content = UI.Scroll(right, 14, 6);
            const float gap = 14f, tall = 258f;
            float margins = 60f + KeeperW + 12f;
            int cols = Mathf.Max(3, Widgets.Across(256, gap, margins));
            float wide = Mathf.Floor((GameRoot.Room(margins) - (cols - 1) * gap) / cols);
            bool note = list.Count % cols != 0;
            var grid = Widgets.GridCols(content, new Vector2(wide, tall), list.Count + (note ? 1 : 0), cols, gap);
            foreach (var it in list) StoreTile(grid, it, wide, tall);
            if (!note) return;
            var tip = UI.Text(UI.Node("Note", grid), "Tap an item to see what it does.\n\nStock lasts the whole event.", 27, UI.Parchment, TextAnchor.MiddleCenter);
            UI.Shadow(tip, 3); UI.Fill(tip.rectTransform, 12, 10, 12, 10);
        }

        void StoreTile(Transform grid, ShopItem it, float w, float h)
        {
            int left = EventSys.Left(e, it);
            bool gone = left == 0, best = it.kind == ShopItemKind.Totem5 && !gone, can = EventSys.Currency(e) >= it.price;
            var tile = UI.Image(grid, new Color(0.095f, 0.067f, 0.047f, 0.95f), UI.RoundedSmall, "Item_" + it.id);
            UI.Trim(tile, best ? Color.white : UI.SandstoneDark);
            UI.Click(tile, () => Buy(it));
            if (best)
            {
                var glow = UI.Image(tile.transform, new Color(1f, 0.8f, 0.4f, 0.35f), UI.Soft, "Glow"); glow.raycastTarget = false;
                ResultsUI.At(glow.rectTransform, w * 0.5f - 110, 0, 220, 170);
            }
            var pic = Shop.Icon(it);
            var icon = UI.Image(tile.transform, pic != null ? Color.white : UI.Gold, pic != null ? pic : UI.Diamond, "Icon"); icon.preserveAspect = true; icon.raycastTarget = false;
            ResultsUI.At(icon.rectTransform, w * 0.5f - 62, 20, 124, 118);
            if (left >= 0) ResultsUI.Line(tile.transform, gone ? "None left" : left + " left", 24, gone ? UI.Red : UI.Parchment, 18, 14, 110, 32, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            if (it.amount > 1 && !it.displayName.Contains("×")) ResultsUI.Line(tile.transform, "×" + it.amount.ToString("N0"), 28, UI.GoldLight, w - 118, 104, 100, 36, false, TextAnchor.MiddleRight).fontStyle = FontStyle.Bold;
            ResultsUI.Line(tile.transform, it.displayName, 28, best ? UI.GoldBright : UI.Ink, 14, 142, w - 28, 38, false).fontStyle = FontStyle.Bold;
            // the price on a gold tablet (the whole tile is the button); dull when you can't pay it yet
            var tag = UI.Image(tile.transform, gone ? new Color(0.2f, 0.17f, 0.15f, 1f) : can ? (Color)UI.Gold : new Color(0.34f, 0.27f, 0.17f, 1f), UI.RoundedSmall, "Price"); tag.raycastTarget = false;
            ResultsUI.At(tag.rectTransform, 34, 186, w - 68, 52);
            if (gone) { ResultsUI.Line(tag.transform, "Sold out", 28, UI.Mute, 8, 4, w - 84, 44, false); tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f; return; }
            var coin = UI.Image(tag.transform, Color.white, e.currencyIcon, "Coin"); coin.preserveAspect = true; coin.raycastTarget = false;
            ResultsUI.At(coin.rectTransform, (w - 68) * 0.5f - 62, 3, 46, 46);
            ResultsUI.Line(tag.transform, it.price.ToString("N0"), 34, can ? UI.DarkText : UI.Parchment, (w - 68) * 0.5f - 10, 3, 100, 46, false, TextAnchor.MiddleLeft, 0).fontStyle = FontStyle.Bold;
        }

        void Buy(ShopItem it)
        {
            int left = EventSys.Left(e, it), have = EventSys.Currency(e);
            var m = GameRoot.I.Modal(860);
            GameRoot.ModalTitle(m, it.displayName);
            var art = Shop.Icon(it);
            if (art != null) { var ic = UI.Image(m, Color.white, art, "Icon"); ic.preserveAspect = true; UI.Size(ic, it.kind == ShopItemKind.Costume ? 220 : 170, it.kind == ShopItemKind.Costume ? 220 : 170); }
            GameRoot.ModalText(m, it.description, 28, UI.Parchment);
            GameRoot.ModalText(m, left == 0 ? "None left in this event." : have < it.price ? "Costs <b>" + it.price.ToString("N0") + " " + e.currencyName + "s</b>. You need " + (it.price - have).ToString("N0") + " more."
                : "Exchange for <b>" + it.price.ToString("N0") + " " + e.currencyName + "s</b>?  You have " + have.ToString("N0") + ".", 28);
            var row = GameRoot.ButtonRow(m);
            var go = UI.Button(row, "Exchange", () =>
            {
                GameRoot.I.CloseModal();
                string got = EventSys.Buy(e, it);
                if (got == null) { GameRoot.I.Toast("Not enough " + e.currencyName + "s"); return; }
                AudioManager.I.Sfx("coin"); GameRoot.I.Toast(got);
                if (e.featuredHero != null) Thanks.TryGetValue(e.featuredHero.id, out thanks);
                Rebuild();
                if (it.kind == ShopItemKind.Selector) AccountScreen.ShowSelector();
            }, BtnStyle.Gold, 32);
            go.interactable = left != 0 && have >= it.price;
            UI.Size(go, 300, 104);
            UI.Size(UI.Button(row, "Back", GameRoot.I.CloseModal, BtnStyle.Dark, 32), 240, 104);
        }

        // ---------- mini-game ----------

        static Sprite GameArt(string name) { return Resources.Load<Sprite>("EventGame/" + name); }

        /// <summary>The game's own place behind the whole page: its poster or its painted stage, dark at the foot for the prizes.</summary>
        void GamePlace()
        {
            bool feathers = e.miniGame == MiniGameKind.FeatherCatch;
            var art = GameArt(feathers ? "terrace_storm" : "scales_hall");
            UI.Cover(root, art != null ? art : e.background, art != null ? new Color(0.95f, 0.95f, 0.95f, 1f) : new Color(0.8f, 0.76f, 0.8f, 1f));
            Shade(new Vector2(0, 0), new Vector2(1, 0.42f), new Color(0.03f, 0.025f, 0.035f, 0f), new Color(0.03f, 0.025f, 0.035f, 1f));
            Shade(new Vector2(0, 0), new Vector2(1, 0.24f), new Color(0.03f, 0.025f, 0.035f, 0f), new Color(0.03f, 0.025f, 0.035f, 0.8f));
            Shade(new Vector2(0, 0.7f), new Vector2(1, 1), new Color(0.03f, 0.025f, 0.035f, 0.85f), new Color(0.03f, 0.025f, 0.035f, 0f));
        }

        void Shade(Vector2 from, Vector2 to, Color top, Color bottom)
        {
            var s = UI.Image(root, Color.white, UI.White, "Shade"); s.raycastTarget = false;
            s.rectTransform.anchorMin = from; s.rectTransform.anchorMax = to; s.rectTransform.offsetMin = s.rectTransform.offsetMax = Vector2.zero;
            var g = s.gameObject.AddComponent<UIGradient>(); g.top = top; g.bottom = bottom;
        }

        void MiniGameTab(RectTransform area)
        {
            const float playW = 446f;
            var s = EventSys.Save(e);
            float w = GameRoot.Room(60);
            bool feathers = e.miniGame == MiniGameKind.FeatherCatch;
            // a small event starts with its first scene: that is where the game is explained
            var first = e.IsSmall && e.missions.Count > 0 && !EventSys.Cleared(e, e.missions[0]) ? e.missions[0] : null;
            Action play = () => { if (first != null) EventSys.Start(e, first); else GameRoot.I.Navigate(ScreenId.EventGame, e); };

            // the scene: the event's hero at his game
            var stage = UI.Node("Scene", area);
            UI.Place(stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(1500, 640));
            if (feathers) FeatherScene(stage); else ScalesScene(stage);

            var head = ResultsUI.Line(area, feathers ? "Catch the falling feathers!" : e.miniGame == MiniGameKind.Scales ? "Keep the great scale level!" : e.miniGameName, 44, UI.GoldBright, 6, 6, 760, 58, true, TextAnchor.MiddleLeft, 3);
            head.fontStyle = FontStyle.Bold;
            ResultsUI.Line(area, Mathf.RoundToInt(e.miniGameSeconds) + " seconds a round. Free, as often as you like.", 29, UI.Parchment, 8, 66, 760, 40, false, TextAnchor.MiddleLeft, 3);

            var go = UI.Button(area, first != null ? "Begin" : "Play", () => play(), BtnStyle.Gold, 54);
            UI.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 24), new Vector2(playW, 140));
            if (e.IsSmall)
            {
                var col = UI.Node("Scenes", area);
                UI.Place(col, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 190), new Vector2(playW, 400));
                UI.VLayout(col, 12, 0, TextAnchor.LowerCenter);
                int n = 0; foreach (var m in e.missions) if (m != null) SceneRow(col, m, ++n);
            }
            ScoreTrack(area, s, w - playW - 60f);
        }

        /// <summary>The prizes along the way to the best score: a tick on what you have, the score each of the others needs.</summary>
        void ScoreTrack(RectTransform area, EventSave s, float w)
        {
            var row = UI.Node("Track", area);
            UI.Place(row, Vector2.zero, Vector2.zero, new Vector2(0, 4), new Vector2(w, 236));
            var best = ResultsUI.Line(row, "Your best: " + s.bestScore, 34, UI.Ink, 8, 0, 300, 46, false, TextAnchor.MiddleLeft, 3); best.fontStyle = FontStyle.Bold;
            int top = 1;
            foreach (var r in e.miniGameRewards) if (r != null) top = Mathf.Max(top, r.score);
            const float x0 = 10f, y = 136f, ring = 100f;
            float len = w - x0 - 10f, end = len - ring * 0.8f;   // the last prize sits a little before the line's end
            var bed = UI.Image(row, UI.GoldDeep, UI.Pill, "Bed"); bed.raycastTarget = false; ResultsUI.At(bed.rectTransform, x0 - 5, y - 15, len + 10, 30);
            var well = UI.Image(row, new Color32(20, 14, 10, 255), UI.Pill, "Well"); well.raycastTarget = false; ResultsUI.At(well.rectTransform, x0 - 2, y - 12, len + 4, 24);
            var line = UI.Node("Line", row);
            ResultsUI.At(line, x0, y - 10, len, 20);
            var fill = Widgets.Bar(line, Mathf.Clamp01(s.bestScore / (float)top * end / len), UI.JadeBright, 20);
            UI.Fill((RectTransform)fill.transform.parent);
            foreach (var r in e.miniGameRewards)
            {
                if (r == null) continue;
                bool got = s.miniClaimed.Contains(r.score);
                float cx = x0 + end * r.score / top;
                string text = EventSys.RewardText(e, r.kind, r.amount); int score = r.score;
                var cell = UI.Node("Prize" + r.score, row);
                ResultsUI.At(cell, cx - 90, y - 90, 180, 190);
                HeroInfoPopups.TapArea(cell, () => GameRoot.I.Toast(got ? "You have this one: " + text : "Score " + score + " in one round: " + text));
                var rim = UI.Image(cell, got ? UI.JadeBright : UI.Gold, UI.Circle, "Rim"); rim.raycastTarget = false; ResultsUI.At(rim.rectTransform, 40, 40, ring, ring);
                var disc = UI.Image(cell, got ? (Color)new Color32(16, 56, 44, 255) : (Color)new Color32(26, 18, 12, 255), UI.Circle, "Disc"); disc.raycastTarget = false; ResultsUI.At(disc.rectTransform, 45, 45, ring - 10, ring - 10);
                var pic = r.kind == ShopItemKind.EventCurrency ? e.currencyIcon : AccountScreen.IconFor(r.kind);
                var icon = UI.Image(cell, got ? new Color(0.5f, 0.5f, 0.5f, 1f) : Color.white, pic != null ? pic : UI.Diamond, "Icon"); icon.preserveAspect = true; icon.raycastTarget = false; ResultsUI.At(icon.rectTransform, 56, 56, ring - 32, ring - 32);
                if (got) { var tick = UI.Text(cell, "✓", 62, UI.JadeBright, TextAnchor.MiddleCenter, false, FontStyle.Bold); tick.raycastTarget = false; UI.Shadow(tick, 4); ResultsUI.At(tick.rectTransform, 40, 40, ring, ring); }
                ResultsUI.Line(cell, "×" + r.amount, 29, UI.Ink, 10, 0, 160, 38, false, TextAnchor.MiddleCenter, 3).fontStyle = FontStyle.Bold;
                ResultsUI.Line(cell, got ? "Got it" : "Score " + r.score, 27, got ? UI.JadeBright : UI.GoldBright, 0, 146, 180, 38, false, TextAnchor.MiddleCenter, 3).fontStyle = FontStyle.Bold;
            }
        }

        static Image Pic(RectTransform p, Sprite s, float cx, float cy, float size, float turn = 0f)
        {
            if (s == null) return null;
            var i = UI.Image(p, Color.white, s, "Pic"); i.preserveAspect = true; i.raycastTarget = false;
            UI.Place(i.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(cx, -cy), new Vector2(size, size));
            i.rectTransform.localEulerAngles = new Vector3(0, 0, turn);
            return i;
        }

        void FeatherScene(RectTransform st)
        {
            var sun = e.currencyIcon; Sprite leaf = GameArt("feather_long"), gold = GameArt("feather_golden");
            // where, how big, how it hangs; none over the words on the left or the hero's face
            var at = new[] { new Vector4(330, 300, 84, 50), new Vector4(520, 190, 116, -20), new Vector4(905, 90, 92, 30), new Vector4(1130, 210, 108, -40), new Vector4(1390, 80, 126, 10), new Vector4(1290, 380, 146, -10) };
            for (int i = 0; i < at.Length; i++)
            {
                var p = Pic(st, i == 5 ? gold : i == 1 || i == 4 ? leaf : sun, at[i].x, at[i].y, at[i].z, at[i].w);
                if (p != null) p.gameObject.AddComponent<FeatherDrift>().seed = i * 1.7f;
            }
            var wasp = Pic(st, GameArt("wasp"), 1080, 60, 96);
            if (wasp != null) wasp.gameObject.AddComponent<FeatherDrift>().seed = 9f;
            if (e.featuredHero == null) return;
            ResultsUI.Figure(st, new ResultsUI.Hero { c = e.featuredHero }, "victory", 750, 610, 450, 0, false, Color.white);
            Pic(st, GameArt("basket"), 750, 540, 230);
        }

        void ScalesScene(RectTransform st)
        {
            ScalesScreen.Drawn(st, 750, 250, 1.25f, 0f);
            for (int i = 0; i < 3; i++) Pic(st, e.currencyIcon, 311 + i * 64, i == 1 ? 452 : 478, i == 1 ? 84 : 68);   // hearts in one pan, Kesh "helping" in the other
            var kesh = Game.DB.Character("kesh");
            if (e.featuredHero != null) ResultsUI.Figure(st, new ResultsUI.Hero { c = e.featuredHero }, "idle", 580, 622, 330, 0, false, Color.white);
            if (kesh != null && kesh != e.featuredHero) ResultsUI.Figure(st, new ResultsUI.Hero { c = kesh }, "victory", 1125, 520, 250, 1, false, Color.white);
        }

        // ---------- the card before a round ----------

        /// <summary>One thing on the card: its points, what it is, and its picture drawn into a 200x200 ring.</summary>
        internal struct Sign
        {
            public string points, name; public bool bad; public Action<RectTransform> draw;
            public Sign(string points, string name, bool bad, Action<RectTransform> draw) { this.points = points; this.name = name; this.bad = bad; this.draw = draw; }
            public Sign(string points, string name, bool bad, Sprite pic) : this(points, name, bad, rt => Pic(rt, pic, 100, 100, 140)) { }
        }

        /// <summary>How to play, in pictures (Kyle, 29 Dec). Returns the card, to take away when the round starts.</summary>
        internal static RectTransform HowTo(RectTransform root, string title, string how, Sign[] signs, string foot, Action begin)
        {
            var frame = ResultsUI.Frame(root, "HowTo");
            var card = UI.Image(frame, new Color(0.098f, 0.078f, 0.066f, 0.96f), UI.Rounded, "Card");
            ResultsUI.At(card.rectTransform, 260, 150, 1400, 790);
            UI.Trim(card, Color.white);
            ResultsUI.Line(card.transform, title, 58, UI.GoldBright, 60, 34, 1280, 76, true).fontStyle = FontStyle.Bold;
            ResultsUI.Line(card.transform, how, 33, UI.Parchment, 60, 116, 1280, 46, false);
            float step = 1320f / signs.Length;
            for (int i = 0; i < signs.Length; i++)
            {
                var g = signs[i]; float x = 40 + step * i, cx = x + step * 0.5f;
                var rim = UI.Image(card.transform, g.bad ? UI.Red : UI.GoldDeep, UI.Circle, "Rim"); rim.raycastTarget = false; ResultsUI.At(rim.rectTransform, cx - 105, 196, 210, 210);
                var disc = UI.Image(card.transform, new Color32(18, 12, 8, 255), UI.Circle, "Disc"); disc.raycastTarget = false; ResultsUI.At(disc.rectTransform, cx - 100, 201, 200, 200);
                var art = UI.Node("Art", card.transform); ResultsUI.At(art, cx - 100, 201, 200, 200);
                g.draw(art);
                ResultsUI.Line(card.transform, g.points, 52, g.bad ? (Color)new Color32(255, 138, 122, 255) : UI.GoldBright, x, 418, step, 66, true).fontStyle = FontStyle.Bold;
                ResultsUI.Line(card.transform, g.name, 28, UI.Ink, x + 4, 486, step - 8, 42, false).fontStyle = FontStyle.Bold;
            }
            ResultsUI.Line(card.transform, foot, 29, UI.Parchment, 60, 552, 1280, 44, false);
            var b = UI.Button(card.transform, "Start", () => begin(), BtnStyle.Gold, 46);
            ResultsUI.At((RectTransform)b.transform, 500, 624, 400, 120);
            return frame;
        }
    }

    /// <summary>A picture that hangs in the air: it sways and bobs a little.</summary>
    public class FeatherDrift : MonoBehaviour
    {
        public float seed;
        Vector2 home; float turn; bool set;
        void Update()
        {
            if (Settings.ReduceMotion) return;
            var rt = (RectTransform)transform;
            if (!set) { set = true; home = rt.anchoredPosition; turn = rt.localEulerAngles.z; }
            float t = Time.unscaledTime + seed;
            rt.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.9f) * 16f, Mathf.Sin(t * 1.3f + seed) * 12f);
            rt.localEulerAngles = new Vector3(0, 0, turn + Mathf.Sin(t * 0.9f + 0.6f) * 9f);
        }
    }
}
