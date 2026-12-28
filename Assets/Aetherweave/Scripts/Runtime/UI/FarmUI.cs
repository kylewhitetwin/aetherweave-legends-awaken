using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The farm's windows shared by every screen: the palace kitchen (cook), the Tianguis (sell crops, buy
    /// seeds) and feeding a hero a dish (the hero's Stats tab and Account > Inventory, in place of Wild Tonics).</summary>
    public static class FarmUI
    {
        static Text Line(RectTransform m, string s, int size = 22, Color? c = null)
        {
            var t = UI.Text(m, s, size, c ?? UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(t, -1, size + 14);
            return t;
        }

        static void Close(RectTransform m)
        {
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        public static string Ingredients(Farm.DishDef d)
        {
            var parts = new List<string>();
            for (int k = 0; k < d.need.Length; k++) parts.Add(d.count[k] + " " + Farm.Crop(d.need[k]).name.ToLowerInvariant());
            return string.Join(", ", parts.ToArray());
        }

        public static string Effect(Farm.DishDef d)
        {
            if (d.stamina > 0) return "+" + d.stamina + " stamina";
            if (d.gift) return "bond gift";
            return "+" + d.exp.ToString("N0") + " EXP · +" + d.bond + " bond";
        }

        // ---------- the kitchen ----------

        public static void Kitchen()
        {
            var m = GameRoot.I.Modal(1640);
            GameRoot.ModalTitle(m, "Palace Kitchen");
            GameRoot.ModalText(m, "Cook what the Chinampa Fields grow. " + (Farm.CookBatch > 1 ? "Up to " + Farm.CookBatch + " at a time." : "One at a time (bigger batches at account level 10)."), 24, UI.Mute);
            // two dishes across, so every one shows without scrolling and each Cook button is thumb-sized (Kyle, 27 Dec)
            const float cw = 772f, ch = 136f;
            var grid = Widgets.GridCols(m, new Vector2(cw, ch), Farm.Dishes.Length, 2, 12);
            foreach (var d in Farm.Dishes)
            {
                var dd = d;
                var card = UI.Panel(grid, new Color(0.07f, 0.058f, 0.049f, 0.94f));
                int can = Farm.CanCook(d);
                var kp = Pic(card.rectTransform, Farm.DishArt(d), 104);
                if (kp != null) { UI.Place(kp.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(104, 104)); HeroInfoPopups.TapArea(kp, () => ShowDish(dd)); }
                var t = UI.Text(card.transform, "<b>" + d.name + "</b>  ×" + Farm.Count(Farm.DishId(d.id)) + "\n<size=22>" + Ingredients(d) + "\n" + Effect(d) + "</size>", 27, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 130, 6, 226, 6);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 28; t.verticalOverflow = VerticalWrapMode.Truncate;
                HeroInfoPopups.TapArea(t, () => ShowDish(dd));
                int n = Mathf.Min(can, Farm.CookBatch);
                var b = UI.Button(card.transform, n > 1 ? "Cook ×" + n : "Cook", () =>
                {
                    int made = Farm.Cook(dd, Farm.CookBatch);
                    if (made <= 0) return;
                    AudioManager.I.Sfx("buff");
                    GameRoot.I.Toast("Cooked " + made + " " + dd.name + ".");
                    GameRoot.I.CloseModal(); Kitchen();
                }, can > 0 ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(200, 104));
                b.interactable = can > 0;
            }
            GameRoot.ModalText(m, Pantry(), 22, UI.Mute);
            Close(m);
        }

        /// <summary>What's in the stores: crops you hold.</summary>
        public static string Pantry()
        {
            var parts = new List<string>();
            foreach (var c in Farm.Crops) { int n = Farm.Count(Farm.CropId(c.id)); if (n > 0) parts.Add(c.name + " " + n); }
            return parts.Count == 0 ? "The stores are empty. Grow crops in the Chinampa Fields." : "In the stores: " + string.Join(" · ", parts.ToArray());
        }

        // ---------- the Tianguis ----------

        public static void Tianguis(bool buying = false)
        {
            var m = GameRoot.I.Modal(1100);
            GameRoot.ModalTitle(m, "Tianguis");
            var tabs = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(tabs, "Sell crops", () => { GameRoot.I.CloseModal(); Tianguis(false); }, buying ? BtnStyle.Dark : BtnStyle.Gold, 22), 260, 58);
            UI.Size(UI.Button(tabs, "Buy seeds", () => { GameRoot.I.CloseModal(); Tianguis(true); }, buying ? BtnStyle.Gold : BtnStyle.Dark, 22), 260, 58);
            GameRoot.ModalText(m, "Cacao beans: " + Game.Save.gold.ToString("N0"), 22, UI.Mute);
            var holder = UI.Node("Rows", m); UI.Size(holder, -1, 600);   // scrolls: ten crops are taller than the screen
            var list = UI.Scroll(holder, 10, 0);
            if (!buying) SellRows(list, UI.Ink, () => { GameRoot.I.CloseModal(); Tianguis(false); });
            else BuySeedRows(list, UI.Ink, () => { GameRoot.I.CloseModal(); Tianguis(true); });
            Close(m);
        }

        /// <summary>A row per crop held, with Sell 1 / Sell all. Used by the Lodge stall and the Market's Tianguis tab.</summary>
        public static void SellRows(RectTransform parent, Color ink, Action refresh)
        {
            int shown = 0;
            foreach (var c in Farm.Crops)
            {
                int have = Farm.Count(Farm.CropId(c.id));
                if (have <= 0) continue;
                shown++;
                var cc = c;
                var row = Widgets.Row(parent, 96, 14);
                var sp = Pic(row, Farm.CropArt(c), 80);
                var stx = UI.Text(row, "<b>" + c.name + "</b>  ×" + have + "  ·  " + Farm.SellPrice(c) + " cacao beans each  ›", 24, ink, TextAnchor.MiddleLeft);
                UI.Size(stx, 560, 96);
                HeroInfoPopups.TapArea(stx, () => ShowCrop(cc)); if (sp != null) HeroInfoPopups.TapArea(sp, () => ShowCrop(cc));
                UI.Size(UI.Button(row, "Sell 1", () => Sell(cc, 1, refresh), BtnStyle.Dark, 28), 160, 96);
                UI.Size(UI.Button(row, "Sell all", () => Sell(cc, have, refresh), BtnStyle.Gold, 28), 180, 96);
            }
            if (shown == 0) UI.Size(UI.Text(parent, "You have no crops to sell. The Chinampa Fields grow them.", 22, UI.Mute), -1, 40);
        }

        /// <summary>A row per everyday seed, with Buy 1 / Buy 5.</summary>
        public static void BuySeedRows(RectTransform parent, Color ink, Action refresh)
        {
            foreach (var c in Farm.Crops)
            {
                if (c.rare) continue;
                var cc = c;
                var row = Widgets.Row(parent, 96, 14);
                bool sale = Farm.SeedOnSale(c);
                int price = Farm.SeedPrice(c);
                string label = "<b>" + c.name + " seed</b>  (" + Farm.Count(Farm.SeedId(c.id)) + ")  ·  " + (sale ? price + " cacao beans" : "from account level " + c.seedLevel);
                var bp = Pic(row, Farm.CropArt(c), 80);
                var btx = UI.Text(row, label + "  ›", 24, sale ? ink : UI.Mute, TextAnchor.MiddleLeft);
                UI.Size(btx, 560, 96);
                HeroInfoPopups.TapArea(btx, () => ShowCrop(cc)); if (bp != null) HeroInfoPopups.TapArea(bp, () => ShowCrop(cc));
                foreach (int n in new[] { 1, 5 })
                {
                    int count = n;
                    var b = UI.Button(row, "Buy " + n, () =>
                    {
                        if (!Farm.BuySeeds(cc.id, count)) return;
                        AudioManager.I.Sfx("click");
                        GameRoot.I.RefreshTopBar();
                        refresh();
                    }, n == 1 ? BtnStyle.Dark : BtnStyle.Gold, 28);
                    UI.Size(b, 160, 96);
                    b.interactable = sale && Game.Save.gold >= price * n;
                }
            }
            UI.Size(UI.Text(parent, "Cacao, maguey and Metzxochitl seeds aren't sold: they come from bosses and events.", 20, UI.Mute), -1, 36);
        }

        static void Sell(Farm.CropDef c, int n, Action refresh)
        {
            int g = Farm.Sell(c.id, n);
            if (g <= 0) return;
            AudioManager.I.Sfx("coin");
            GameRoot.I.RefreshTopBar();
            GameRoot.I.Toast("+" + g.ToString("N0") + " cacao beans");
            refresh();
        }

        // ---------- feeding a hero ----------

        /// <summary>A small picture at the start of a row (nothing when the art isn't there).</summary>
        public static Image Pic(RectTransform row, Sprite s, float size)
        {
            if (s == null) return null;
            var im = UI.Image(row, Color.white, s, "Pic");
            im.preserveAspect = true; im.raycastTarget = false;
            UI.Size(im, size, size);
            return im;
        }

        // ---------- details pop-ups (owner, 22 Dec) ----------

        static string Hrs(float h) { return h >= 1f ? h.ToString("0.#") + (h == 1f ? " hour" : " hours") : Mathf.RoundToInt(h * 60) + " minutes"; }

        /// <summary>A crop (or its seed): growing, harvest, price, where seeds come from, what it cooks into.</summary>
        public static void ShowCrop(Farm.CropDef c)
        {
            if (c == null) return;
            var uses = new List<string>();
            foreach (var d in Farm.Dishes) for (int k = 0; k < d.need.Length; k++) if (d.need[k] == c.id) uses.Add(d.name + " (" + d.count[k] + ")");
            string box = "You have <b>" + Farm.Count(Farm.CropId(c.id)) + "</b> " + c.name.ToLowerInvariant() + " and <b>" + Farm.Count(Farm.SeedId(c.id)) + "</b> seed" + (Farm.Count(Farm.SeedId(c.id)) == 1 ? "" : "s") + "\n"
                + "Grows in " + Hrs(c.hours) + (c.night ? " of darkness (only after dark)" : "") + " · " + c.yield + " per harvest\n"
                + "Sells for " + Farm.SellPrice(c) + " cacao beans at the Tianguis\n"
                + "Cooks into: " + (uses.Count > 0 ? string.Join(", ", uses.ToArray()) : "nothing yet; sell it");
            string seeds = c.rare ? "Rare seeds aren't sold: a boss stage's first clear gives 2 (a repeat sometimes gives 1), and events give more."
                : c.seedLevel > 0 ? "Seeds: " + Farm.SeedPrice(c) + " cacao beans at the Tianguis from account level " + c.seedLevel + "; any campaign win may drop one."
                : "Seeds: " + Farm.SeedPrice(c) + " cacao beans at the Tianguis.";
            HeroInfoPopups.Card(c.name, c.color, ElementInfo.Name(c.element) + " crop" + (c.rare ? " · rare" : ""), box, seeds + " Tenders can make it grow faster or give more.", 200);
        }

        /// <summary>A dish: what it's made of, what it does, and how to use it.</summary>
        public static void ShowDish(Farm.DishDef d)
        {
            if (d == null) return;
            string does = d.stamina > 0 ? "+" + d.stamina + " stamina when you drink it (counts toward the 3 stamina items a day)."
                : d.gift ? "A bond gift: give it to a hero." : "+" + d.exp.ToString("N0") + " EXP and +" + d.bond + " bond for one hero.";
            string box = "You have <b>" + Farm.Count(Farm.DishId(d.id)) + "</b>\n" + does + "\nCook with: " + Ingredients(d);
            HeroInfoPopups.Card(d.name, UI.GoldBright, d.desc, box, "Cook it in the Palace Kitchen. Use it from Inventory or a hero's Stats tab (Feed).", 170);
        }

        public static int DishCount()
        {
            int n = 0;
            foreach (var d in Farm.Dishes) n += Farm.Count(Farm.DishId(d.id));
            return n;
        }

        /// <summary>Feeds one Atole straight away (the tutorial's levelup step). False when there's none.</summary>
        public static bool FeedAtole(HeroSave h)
        {
            var c = h != null ? Game.DB.Character(h.id) : null;
            var d = Farm.Dish("atole");
            if (c == null || d == null || Farm.Count(Farm.DishId(d.id)) <= 0) return false;
            int before = h.level;
            var res = Farm.Feed(h, d);
            if (res == null) return false;
            AudioManager.I.Sfx("buff");
            GameRoot.I.Toast(res + (h.level > before ? "\n" + c.ShortName + " reached level " + h.level + "!" : ""));
            GameRoot.I.RefreshTopBar();
            return true;
        }

        public static void Feed(HeroSave h, Action after)
        {
            var c = h != null ? Game.DB.Character(h.id) : null;
            if (c == null) return;
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Feed " + c.ShortName);
            string fav; Farm.Favourite.TryGetValue(h.id, out fav);
            var fd = Farm.Dish(fav);
            GameRoot.ModalText(m, fd != null ? "His favourite: " + fd.name + " (double bond)." : "Pick a dish.", 22, UI.Mute);
            int shown = 0;
            foreach (var d in Farm.Dishes) if (Farm.Count(Farm.DishId(d.id)) > 0) shown++;
            var grid = shown > 0 ? Widgets.GridCols(m, new Vector2(698, 110), shown, 2, 12) : null;   // two across: all seven fit
            foreach (var d in Farm.Dishes)
            {
                int have = Farm.Count(Farm.DishId(d.id));
                if (have <= 0) continue;
                var dd = d;
                bool isFav = d.id == fav;
                var b = UI.Button(grid, (isFav ? "★ " : "") + d.name + "  ×" + have + "\n<size=23>" + Effect(d) + "</size>", () =>
                {
                    int before = h.level;
                    var res = Farm.Feed(h, dd);
                    if (res == null)
                    {
                        GameRoot.I.Toast(dd.stamina > 0 ? "No more stamina items today (3 a day)." : c.ShortName + " can't take more of that.");
                        return;
                    }
                    AudioManager.I.Sfx(isFav ? "heart" : "buff");
                    GameRoot.I.Toast(res + (h.level > before ? "\n" + c.ShortName + " reached level " + h.level + "!" : ""));
                    GameRoot.I.RefreshTopBar();
                    GameRoot.I.CloseModal();
                    if (after != null) after();
                }, isFav ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.IconLabel(b, Farm.DishArt(d), 84);
            }
            if (shown == 0) GameRoot.ModalText(m, "You have no dishes. Grow crops in the Chinampa Fields and cook them in the Kitchen.", 22, UI.Ink);
            Close(m);
        }
    }
}
