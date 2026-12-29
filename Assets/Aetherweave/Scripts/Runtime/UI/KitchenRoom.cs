using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The palace kitchen (Kyle, 29 Dec, from two pictures): one full page in the painted kitchen, with two sides. Kitchen: Renzo
    /// by the fire, every dish as a big picture, and the chosen one with its ingredients, how many to cook, and feeding it to a
    /// hero. Stores: crops, seeds and dishes, and what the chosen one is for, with selling, planting and seed buying there.
    /// It lies over the farm (or the Hearth) as a window, so Back closes it and the hero list can open on top.
    /// Rules and numbers: Farm.cs. Laid out on a 1920x1080 frame from its top-left corner, like the results.
    /// </summary>
    public class KitchenRoom : MonoBehaviour
    {
        [AutoStaticsCleanup] static KitchenRoom open;
        [AutoStaticsCleanup] static string dish = "", crop = "", stored = "";
        [AutoStaticsCleanup] static int tab;   // Stores: 0 crops, 1 seeds, 2 dishes
        static readonly string[] Tabs = { "Crops", "Seeds", "Dishes" };

        RectTransform frame;
        bool stores;
        int many = 1;
        string said;        // what Renzo has just said about the cooking
        bool cheer;

        public static void Open(bool stores)
        {
            if (open != null) { open.stores = stores; open.Draw(); return; }
            var m = GameRoot.I.Modal(900);
            var page = (RectTransform)m.parent;
            m.gameObject.SetActive(false);   // a page of its own in place of the window's tablet
            var bg = UI.Image(page, new Color(0.62f, 0.6f, 0.58f, 1f), Resources.Load<Sprite>("Hearth/bg_kitchens"), "Room");
            bg.type = Image.Type.Simple; bg.raycastTarget = true;
            if (bg.sprite != null) { var cs = bg.gameObject.AddComponent<CoverScreen>(); cs.aspect = bg.sprite.rect.width / Mathf.Max(1f, bg.sprite.rect.height); cs.Apply(); }
            else { bg.color = new Color(0.09f, 0.065f, 0.05f, 1f); CoverScreen.On(bg); }
            var k = page.gameObject.AddComponent<KitchenRoom>();
            k.frame = ResultsUI.Frame(page, "Kitchen"); k.stores = stores;
            open = k;
            if (Farm.Dish(dish) == null) { dish = Farm.Dishes[0].id; foreach (var d in Farm.Dishes) if (Farm.CanCook(d) > 0) dish = d.id; }   // the best he can make now
            k.Draw();
        }

        void OnDestroy() { if (open == this) open = null; }

        // ------------------------------------------------------------------ drawing

        static void At(RectTransform rt, float x, float y, float w, float h) { ResultsUI.At(rt, x, y, w, h); }
        static Text Line(Transform p, string s, int size, Color c, float x, float y, float w, float h, bool title = false, TextAnchor a = TextAnchor.MiddleCenter) { return ResultsUI.Line(p, s, size, c, x, y, w, h, title, a); }

        static Image Tablet(Transform p, float x, float y, float w, float h, bool on, Sprite shape = null)
        {
            var im = UI.Image(p, new Color(0.095f, 0.067f, 0.047f, 0.95f), shape != null ? shape : UI.RoundedSmall, "Tablet");
            At(im.rectTransform, x, y, w, h);
            UI.Trim(im, on ? Color.white : UI.SandstoneDark);
            return im;
        }

        static Image Picture(Transform p, Sprite s, float x, float y, float size, bool have = true)
        {
            var im = UI.Image(p, s == null ? Color.clear : have ? Color.white : new Color(0.42f, 0.4f, 0.38f, 1f), s, "Picture");
            im.type = Image.Type.Simple; im.preserveAspect = true; im.raycastTarget = false;
            At(im.rectTransform, x, y, size, size);
            return im;
        }

        Button Press(Transform p, string label, Action act, BtnStyle style, int size, float x, float y, float w, float h, bool can = true)
        {
            var b = UI.Button(p, label, act, style, size);
            At((RectTransform)b.transform, x, y, w, h);
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = size; t.verticalOverflow = VerticalWrapMode.Truncate; }
            b.interactable = can;
            return b;
        }

        static void Rule(Transform p, float y)
        {
            var r = UI.Image(p, new Color(0.66f, 0.48f, 0.14f, 0.6f), UI.White, "Rule"); r.raycastTarget = false;
            At(r.rectTransform, 36, y, 708, 2);
        }

        void Draw()
        {
            UI.Clear(frame);
            Press(frame, "‹ Back", () => GameRoot.I.CloseModal(), BtnStyle.Dark, 34, 40, 26, 250, 110);
            Press(frame, "Kitchen", () => { stores = false; Draw(); }, stores ? BtnStyle.Dark : BtnStyle.Gold, 36, 690, 26, 262, 110);
            Press(frame, "Stores", () => { stores = true; Draw(); }, stores ? BtnStyle.Gold : BtnStyle.Dark, 36, 970, 26, 262, 110);
            var purse = Tablet(frame, 1564, 36, 320, 88, false);
            if (UI.GoldIcon != null) Picture(purse.transform, UI.GoldIcon, 22, 16, 56);
            Line(purse.transform, Game.Save.gold.ToString("N0"), 33, UI.Ink, 88, 16, 212, 56, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            var panel = Tablet(frame, 1104, 158, 780, 890, true, UI.Rounded);
            panel.raycastTarget = true;
            if (stores) DrawStores(panel.transform); else DrawKitchen(panel.transform);
        }

        void DrawKitchen(Transform panel)
        {
            var d = Farm.Dish(dish) ?? Farm.Dishes[0];
            // Renzo by the fire
            var cook = Game.DB.Character("renzo");
            if (cook != null)
            {
                ResultsUI.Figure(frame, new ResultsUI.Hero { c = cook }, cheer ? "victory" : "idle", 226, 1030, 560, 0, cheer, Color.white);
                var say = UI.Image(frame, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Says"); say.raycastTarget = false;
                At(say.rectTransform, 40, 262, 410, 168); UI.BubblePaper(say, 168); UI.Trim(say, UI.Sandstone, true);
                var nm = ResultsUI.Line(say.transform, cook.ShortName, 26, new Color32(138, 74, 26, 255), 30, 14, 350, 36, false, TextAnchor.MiddleLeft, 0); nm.fontStyle = FontStyle.Bold;
                ResultsUI.Line(say.transform, said ?? Asks(d), 31, new Color32(42, 26, 16, 255), 30, 50, 350, 102, false, TextAnchor.MiddleLeft, 0);
            }
            // every dish, two across
            for (int i = 0; i < Farm.Dishes.Length; i++)
            {
                var x = Farm.Dishes[i]; int can = Farm.CanCook(x), have = Farm.Count(Farm.DishId(x.id));
                bool on = x.id == d.id;
                var t = Tablet(frame, 476 + (i % 2) * 306, 170 + (i / 2) * 222, 290, 206, on);
                UI.Click(t, () => { dish = x.id; many = 1; said = null; cheer = false; Draw(); });
                Picture(t.transform, Farm.DishArt(x), 70, 12, 146, can > 0 || have > 0);
                Line(t.transform, x.name, 30, on ? UI.GoldBright : can > 0 ? UI.Parchment : UI.Mute, 14, 154, 262, 40).fontStyle = FontStyle.Bold;
                Line(t.transform, "×" + GameRoot.Short(have), 28, UI.Parchment, 20, 14, 96, 36, false, TextAnchor.MiddleLeft);
                if (can > 0) Count(t.transform, GameRoot.Short(can), 200, 16, true);
            }

            // the chosen one
            Picture(panel, Farm.DishArt(d), 42, 28, 270);
            Line(panel, d.name, 46, UI.Gold, 332, 36, 416, 62, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Line(panel, d.desc, 29, UI.Parchment, 332, 104, 416, 82, false, TextAnchor.UpperLeft);
            Line(panel, d.stamina > 0 ? "+" + d.stamina + " stamina" : d.gift ? "A bond gift for a hero" : "+" + d.exp.ToString("N0") + " EXP  ·  +" + d.bond + " bond", 31, UI.JadeBright, 332, 196, 416, 44, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Line(panel, "You have " + Farm.Count(Farm.DishId(d.id)).ToString("N0"), 28, UI.Mute, 332, 242, 416, 40, false, TextAnchor.MiddleLeft);
            Rule(panel, 320);
            int most = Mathf.Min(Farm.CanCook(d), Farm.CookBatch);
            many = Mathf.Clamp(many, 1, Mathf.Max(1, most));
            float step = 708f / d.need.Length;
            for (int k = 0; k < d.need.Length; k++)
            {
                var c = Farm.Crop(d.need[k]); int need = d.count[k] * many, have = Farm.Count(Farm.CropId(c.id));
                float cx = 36 + step * (k + 0.5f);
                var disc = UI.Image(panel, new Color(0.05f, 0.035f, 0.025f, 1f), UI.Circle, "Bowl"); At(disc.rectTransform, cx - 70, 342, 140, 140);
                UI.Click(disc, () => { stores = true; tab = 0; crop = c.id; Draw(); });   // to that crop in the stores
                Picture(disc.transform, Farm.CropArt(c), 17, 17, 106, have >= need);
                var ring = UI.Image(panel, UI.GoldDeep, UI.Ring, "Ring"); ring.raycastTarget = false; At(ring.rectTransform, cx - 72, 340, 144, 144);
                Line(panel, c.name, 28, UI.Parchment, cx - step * 0.5f, 488, step, 38);
                Line(panel, "<color=" + (have >= need ? "#5fe0a0" : "#ff8a7a") + ">" + GameRoot.Short(have) + "</color> / " + need, 32, UI.Ink, cx - step * 0.5f, 526, step, 42).fontStyle = FontStyle.Bold;
            }
            Rule(panel, 586);
            if (Farm.CookBatch > 1)
            {
                Line(panel, "How many", 30, UI.Parchment, 52, 626, 180, 44, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                Press(panel, "−", () => { many--; Draw(); }, BtnStyle.Dark, 46, 250, 602, 112, 104, many > 1);
                Line(panel, many.ToString(), 52, UI.Ink, 366, 614, 126, 80, true).fontStyle = FontStyle.Bold;
                Press(panel, "+", () => { many++; Draw(); }, BtnStyle.Dark, 46, 496, 602, 112, 104, many < most);
                Press(panel, "Max", () => { many = Mathf.Max(1, most); Draw(); }, BtnStyle.Dark, 30, 620, 602, 124, 104, many < most);
            }
            else Line(panel, "One at a time for now. From account level 10 you can cook ten at once.", 28, UI.Mute, 60, 604, 660, 100);
            Press(panel, d.stamina > 0 ? "Drink" : d.gift ? "Give" : "Feed a hero", () => Serve(d), BtnStyle.Dark, 32, 36, 738, 280, 116, Farm.Count(Farm.DishId(d.id)) > 0);
            Press(panel, many > 1 ? "Cook ×" + many : "Cook", () => Cook(d), BtnStyle.Gold, 46, 334, 738, 410, 116, most > 0);
        }

        /// <summary>Renzo's line about the dish picked: what's short, or that it can be made.</summary>
        static string Asks(Farm.DishDef d)
        {
            for (int k = 0; k < d.need.Length; k++)
                if (Farm.Count(Farm.CropId(d.need[k])) < d.count[k]) { var c = Farm.Crop(d.need[k]); return "We're short on " + c.name.ToLowerInvariant() + " for that one."; }
            return d.name + "? Good pick. Pot's already hot.";
        }

        void Cook(Farm.DishDef d)
        {
            int made = Farm.Cook(d, Mathf.Min(many, Farm.CookBatch));
            if (made <= 0) return;
            AudioManager.I.Sfx("buff"); Haptics.Tick();
            said = made > 1 ? made + " " + d.name + ", ready to eat!" : d.name + ", ready to eat!"; cheer = true;
            Draw();
        }

        void Serve(Farm.DishDef d)
        {
            if (d.stamina > 0) { Give(Game.Owned("tezca") ?? (Game.Save.heroes.Count > 0 ? Game.Save.heroes[0] : null), d); return; }   // stamina is yours, whoever pours it
            AccountScreen.PickHero(d.gift ? "Give " + d.name + " to" : "Feed " + d.name + " to", c => Give(Game.Owned(c.id), d), null, false);
        }

        void Give(HeroSave h, Farm.DishDef d)
        {
            if (h == null) return;
            var c = Game.DB.Character(h.id);
            int before = h.level;
            var res = Farm.Feed(h, d);
            if (res == null) { GameRoot.I.Toast(d.stamina > 0 ? "No more stamina items today (3 a day)." : (c != null ? c.ShortName : "He") + " can't take more of that."); return; }
            AudioManager.I.Sfx(Farm.IsFavourite(h.id, d.id) ? "heart" : "buff");
            GameRoot.I.Toast(res + (h.level > before && c != null ? "\n" + c.ShortName + " reached level " + h.level + "!" : ""));
            GameRoot.I.RefreshTopBar();
            Draw();
        }

        // ------------------------------------------------------------------ the stores

        void DrawStores(Transform panel)
        {
            for (int i = 0; i < 3; i++) { int k = i; Press(frame, Tabs[i], () => { tab = k; Draw(); }, tab == i ? BtnStyle.Gold : BtnStyle.Dark, 32, 40 + i * 250, 168, 236, 104); }
            if (tab == 2) { StoredDishes(panel); return; }
            var c = Farm.Crop(crop);
            if (c == null)
            {
                c = Farm.Crops[0];
                foreach (var x in Farm.Crops) if (Farm.Count(tab == 0 ? Farm.CropId(x.id) : Farm.SeedId(x.id)) > 0) { c = x; break; }
                crop = c.id;
            }
            for (int i = 0; i < Farm.Crops.Length; i++)
            {
                var x = Farm.Crops[i]; int n = Farm.Count(tab == 0 ? Farm.CropId(x.id) : Farm.SeedId(x.id));
                var t = Tile(i, x.name, Farm.CropArt(x), n, x.id == c.id, () => { crop = x.id; Draw(); });
                if (tab == 1) Picture(t, Farm.Art(x.rare ? "seed_rare" : "seed_bag"), 18, 108, 64, n > 0);
            }
            int have = Farm.Count(Farm.CropId(c.id)), seeds = Farm.Count(Farm.SeedId(c.id));
            Picture(panel, Farm.CropArt(c), 40, 30, 256);
            Line(panel, c.name, 48, UI.Gold, 320, 36, 428, 64, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            At(UI.ElementIcon(panel, c.element, 46).rectTransform, 320, 112, 46, 46);
            Line(panel, ElementInfo.Name(c.element) + " crop" + (c.rare ? "  ·  rare" : ""), 29, UI.Parchment, 378, 112, 370, 46, false, TextAnchor.MiddleLeft);
            Line(panel, "You have " + have.ToString("N0") + ", and " + seeds.ToString("N0") + (seeds == 1 ? " seed" : " seeds"), 31, UI.Ink, 320, 176, 428, 46, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Line(panel, From(c), 26, UI.Mute, 320, 224, 428, 68, false, TextAnchor.UpperLeft);
            Rule(panel, 308);
            var facts = new[] { "Grows in", Mathf.RoundToInt(c.hours) + (c.night ? " dark hours" : " hours"), "One harvest", c.yield + " " + c.name.ToLowerInvariant(), "Sells for", Farm.SellPrice(c) + " beans each" };
            for (int i = 0; i < 3; i++)
            {
                Line(panel, facts[i * 2], 27, UI.Mute, 36 + i * 236, 324, 236, 38);
                Line(panel, facts[i * 2 + 1], 30, UI.Parchment, 40 + i * 236, 362, 228, 42).fontStyle = FontStyle.Bold;
            }
            Rule(panel, 424);
            var uses = new List<Farm.DishDef>();
            foreach (var d in Farm.Dishes) if (Array.IndexOf(d.need, c.id) >= 0) uses.Add(d);
            Line(panel, uses.Count > 0 ? "Cooks into" : "Not for cooking", 30, UI.GoldBright, 52, 438, 500, 42, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            if (uses.Count == 0) Line(panel, "Nobody eats this one. Sell it for cacao beans.", 29, UI.Parchment, 52, 500, 660, 60, false, TextAnchor.MiddleLeft);
            float st = uses.Count > 0 ? Mathf.Min(236f, 708f / uses.Count) : 0;
            for (int i = 0; i < uses.Count; i++)
            {
                var d = uses[i];
                var hit = UI.Image(panel, new Color(1, 1, 1, 0.001f), null, "Dish"); At(hit.rectTransform, 36 + i * st, 484, st, 170);
                UI.Click(hit, () => { stores = false; dish = d.id; many = 1; said = null; cheer = false; Draw(); });
                Picture(hit.transform, Farm.DishArt(d), st * 0.5f - 60, 2, 120);
                Line(hit.transform, d.name, 27, UI.Parchment, 2, 126, st - 4, 38).fontStyle = FontStyle.Bold;
            }
            Rule(panel, 670);
            bool sale = Farm.SeedOnSale(c); int plot = FreePlot();
            Line(panel, uses.Count > 0 ? "Tap a dish to cook it." : "", 25, UI.Mute, 36, 682, 708, 42);
            if (tab == 0) Press(panel, "Sell", () => SellWindow(c), BtnStyle.Dark, 36, 36, 738, 330, 116, have > 0);
            else Press(panel, sale ? "Buy 5  ·  " + Farm.SeedPrice(c) * 5 + " beans" : "Not on sale", () => Buy(c, 5), BtnStyle.Dark, 30, 36, 738, 330, 116, sale && Game.Save.gold >= Farm.SeedPrice(c) * 5);
            Press(panel, plot < 0 ? "No empty plot" : "Plant it", () => Plant(c), BtnStyle.Gold, 40, 384, 738, 360, 116, plot >= 0 && seeds > 0);
        }

        static string From(Farm.CropDef c)
        {
            return c.rare ? "Seeds come from bosses and events." : Farm.SeedOnSale(c) ? "Seeds: " + Farm.SeedPrice(c) + " beans each." : "Seeds on sale from account level " + c.seedLevel + ".";
        }

        /// <summary>A goods tile on the shelves, four across. Returns it.</summary>
        Transform Tile(int i, string name, Sprite art, int n, bool on, Action pick)
        {
            var t = Tablet(frame, 40 + (i % 4) * 262, 292 + (i / 4) * 256, 248, 240, on);
            UI.Click(t, pick);
            Picture(t.transform, art, 46, 18, 156, n > 0);
            Line(t.transform, name, 30, on ? UI.GoldBright : n > 0 ? UI.Parchment : UI.Mute, 14, 182, 220, 42).fontStyle = FontStyle.Bold;
            Count(t.transform, GameRoot.Short(n), 158, 16, false);
            return t.transform;
        }

        static void Count(Transform p, string n, float x, float y, bool green)
        {
            var b = UI.Image(p, green ? UI.Jade : new Color(0.07f, 0.047f, 0.03f, 0.96f), UI.Pill, "Count"); b.raycastTarget = false;
            At(b.rectTransform, x, y, 74, 42);
            UI.Trim(b, UI.Gold, true);
            Line(b.transform, n, 28, Color.white, 6, 2, 62, 38).fontStyle = FontStyle.Bold;
        }

        void StoredDishes(Transform panel)
        {
            var d = Farm.Dish(stored);
            if (d == null) { d = Farm.Dishes[0]; foreach (var x in Farm.Dishes) if (Farm.Count(Farm.DishId(x.id)) > 0) { d = x; break; } stored = d.id; }
            for (int i = 0; i < Farm.Dishes.Length; i++) { var x = Farm.Dishes[i]; Tile(i, x.name, Farm.DishArt(x), Farm.Count(Farm.DishId(x.id)), x.id == d.id, () => { stored = x.id; Draw(); }); }
            int have = Farm.Count(Farm.DishId(d.id));
            Picture(panel, Farm.DishArt(d), 225, 24, 330);
            Line(panel, d.name, 48, UI.Gold, 40, 366, 700, 66, true).fontStyle = FontStyle.Bold;
            Line(panel, d.desc, 30, UI.Parchment, 60, 434, 660, 48);
            Line(panel, d.stamina > 0 ? "+" + d.stamina + " stamina" : d.gift ? "A bond gift for a hero" : "+" + d.exp.ToString("N0") + " EXP  ·  +" + d.bond + " bond for one hero", 33, UI.JadeBright, 60, 492, 660, 50).fontStyle = FontStyle.Bold;
            Rule(panel, 562);
            var fans = new List<CharacterData>();
            foreach (var c in Game.OwnedCharacters()) if (c != null && fans.Count < 5 && Farm.IsFavourite(c.id, d.id)) fans.Add(c);
            Line(panel, fans.Count > 0 ? "Their favourite: double bond" : "You have " + have.ToString("N0"), 28, UI.Mute, 60, 574, 660, 40);
            for (int i = 0; i < fans.Count; i++) At(Widgets.RoundFace(panel, fans[i], 96), 390 - fans.Count * 58 + i * 116 + 10, 620, 96, 96);
            Press(panel, "Cook more", () => { stores = false; dish = d.id; many = 1; said = null; cheer = false; Draw(); }, BtnStyle.Dark, 34, 36, 738, 300, 116);
            Press(panel, d.stamina > 0 ? "Drink" : d.gift ? "Give" : "Feed a hero", () => Serve(d), BtnStyle.Gold, 40, 354, 738, 390, 116, have > 0);
        }

        static int FreePlot() { for (int i = 0; i < Farm.PlotSlots; i++) if (Farm.Unlocked(i) && !Farm.Growing(i)) return i; return -1; }

        void Plant(Farm.CropDef c)
        {
            int i = FreePlot();
            if (i < 0 || !Farm.Plant(i, c.id)) return;
            AudioManager.I.Sfx("click");
            GameRoot.I.Toast(c.name + " planted.");
            Draw();
        }

        void Buy(Farm.CropDef c, int n)
        {
            if (!Farm.BuySeeds(c.id, n)) return;
            AudioManager.I.Sfx("click"); GameRoot.I.RefreshTopBar(); Draw();
        }

        void SellWindow(Farm.CropDef c)
        {
            int have = Farm.Count(Farm.CropId(c.id)), each = Farm.SellPrice(c);
            var m = GameRoot.I.Modal(1040);
            GameRoot.ModalTitle(m, "Sell " + c.name.ToLowerInvariant());
            GameRoot.ModalText(m, "You have " + have.ToString("N0") + ". The Tianguis pays " + each + " cacao beans each.", 28, UI.Parchment);
            var row = GameRoot.ButtonRow(m);
            var amounts = new List<int>(); foreach (int n in new[] { 1, 10, have }) if (n <= have && !amounts.Contains(n)) amounts.Add(n);
            foreach (int n in amounts)
            {
                int k = n;
                UI.Size(UI.Button(row, (n == have ? "All" : "Sell " + n) + "\n<size=25>+" + (n * each).ToString("N0") + "</size>", () =>
                {
                    int g = Farm.Sell(c.id, k);
                    GameRoot.I.CloseModal();
                    if (g > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.RefreshTopBar(); GameRoot.I.Toast("+" + g.ToString("N0") + " cacao beans"); }
                    Draw();
                }, n == have ? BtnStyle.Gold : BtnStyle.Dark, 32), 280, 116);
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 30), 280, 104);
        }
    }
}
