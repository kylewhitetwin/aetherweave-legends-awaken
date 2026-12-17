using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Account: profile, inventory, records and settings.</summary>
    public class AccountScreen : GameScreen
    {
        public static int StartTab;
        int tab;
        static readonly string[] Tabs = { "Profile", "Inventory", "Records", "Settings" };

        public AccountScreen() { tab = StartTab; }

        public override void Build()
        {
            var bg = UI.Cover(root, Game.DB.keyArt, new Color(0.25f, 0.2f, 0.3f, 1f));
            var tabsCol = UI.Node("Tabs", root);
            UI.Place(tabsCol, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(300, 600));
            UI.VLayout(tabsCol, 12);
            var title = UI.Text(tabsCol, "Account", 48, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(title, -1, 66);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                var b = UI.Button(tabsCol, Tabs[i], () => { tab = k; StartTab = k; Rebuild(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Size(b, -1, 70);
            }
            var area = UI.Node("Content", root);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(370, 20); area.offsetMax = new Vector2(-30, -20);
            var content = UI.Scroll(area, 16, 10);
            switch (tab)
            {
                case 0: Profile(content); break;
                case 1: Inventory(content); break;
                case 2: Records(content); break;
                default: Settings(content); break;
            }
        }

        // ---------- profile ----------

        void Profile(RectTransform content)
        {
            var s = Game.Save;
            var card = UI.Panel(content);
            UI.Size(card, -1, 360);
            var comp = Game.Companion();
            var ring = UI.Image(card.transform, UI.Gold, UI.Circle, "Ring");
            UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(260, 260));
            var mask = UI.Image(ring.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(mask.rectTransform, 8, 8, 8, 8);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            if (comp != null) { var av = UI.Image(mask.transform, Color.white, comp.portrait, "Avatar"); UI.Fill(av.rectTransform, -10, -24, -10, 4); }
            var col = UI.Node("Info", card.transform);
            UI.Place(col, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(340, 0), new Vector2(1100, 310));
            UI.VLayout(col, 8);
            var nameRow = Widgets.Row(col, 70, 16);
            var nm = UI.Text(nameRow, s.playerName, 52, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(nm, 560, 70);
            UI.Size(UI.Button(nameRow, "Rename", Rename, BtnStyle.Dark, 22), 150, 54);
            var tl = UI.Text(col, "<i>" + s.title + "</i>", 30, UI.GoldLight, TextAnchor.MiddleLeft, true);
            UI.Size(tl, -1, 40);
            int lvl, into, need;
            Account.Progress(out lvl, out into, out need);
            var lv = UI.Text(col, "Account level <b>" + lvl + "</b>    <color=#bdb0c9>" + into + " / " + need + " EXP to the next level</color>", 26, UI.Ink);
            UI.Size(lv, -1, 38);
            var barHolder = UI.Node("Xp", col); UI.Size(barHolder, -1, 14);
            var fill = Widgets.Bar(barHolder, lvl >= Game.DB.maxAccountLevel ? 1 : into / (float)need, UI.Gold, 14);
            UI.Fill(fill.transform.parent.GetComponent<RectTransform>());
            var st = UI.Text(col, "Stamina <b>" + Account.Stamina + " / " + Account.MaxStamina + "</b>   ·   " + Account.NextText + "\nPlayer ID " + Account.PlayerId + "   ·   Playing since " + s.created, 22, UI.Mute);
            UI.Size(st, -1, 66);
            var how = UI.Text(col, "Account EXP comes from spending stamina and winning campaign battles. Each level raises max stamina by " + Game.DB.staminaPerLevel + " and fills it.", 20, UI.Mute);
            UI.Size(how, -1, 50);

            var th = UI.Text(content, "Titles", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(th, -1, 50);
            var grid = Widgets.GridOf(content, new Vector2(500, 110), Account.Titles().Count, 1500);
            foreach (var t in Account.Titles())
            {
                var ti = t;
                bool on = s.title == t.name;
                var tc = UI.Panel(grid, on ? new Color32(70, 48, 20, 240) : t.unlocked ? new Color32(30, 18, 44, 240) : new Color32(14, 9, 20, 200));
                if (on) UI.Outline(tc, UI.Gold, 3);
                var tn = UI.Text(tc.transform, t.name + (on ? "   <size=18><color=#7ee0a0>Equipped</color></size>" : ""), 28, t.unlocked ? UI.Gold : UI.Mute, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UI.Fill(tn.rectTransform, 18, 12, 18, 50);
                var tw = UI.Text(tc.transform, t.unlocked ? t.how : "Locked: " + t.how, 20, UI.Mute, TextAnchor.LowerLeft);
                UI.Fill(tw.rectTransform, 18, 56, 18, 12);
                if (t.unlocked && !on) UI.Click(tc, () => { Game.Save.title = ti.name; Game.Commit(); Rebuild(); });
            }
            var cr = Widgets.Row(content, 64, 14);
            UI.Size(UI.Button(cr, "Change home companion", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 22), 360, 60);
        }

        void Rename()
        {
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "Your name");
            var field = TextField(m, Game.Save.playerName, "Weaver", 16);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Save", () =>
            {
                string n = field.text.Trim();
                if (n.Length == 0) { GameRoot.I.Toast("Type a name first"); return; }
                Game.Save.playerName = n; Game.Commit(); GameRoot.I.CloseModal(); Rebuild();
            }), 220, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 64);
        }

        /// <summary>A single-line text box built from code.</summary>
        public static InputField TextField(Transform parent, string value, string placeholder, int limit)
        {
            var bg = UI.Image(parent, new Color(0, 0, 0, 0.45f), UI.Rounded, "Field");
            UI.Outline(bg, UI.Line, 2);
            UI.Size(bg, -1, 70);
            var text = UI.Text(bg.transform, "", 30, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(text.rectTransform, 20, 6, 20, 6);
            text.supportRichText = false;
            var ph = UI.Text(bg.transform, placeholder, 30, new Color(1, 1, 1, 0.3f), TextAnchor.MiddleLeft, false, FontStyle.Italic);
            UI.Fill(ph.rectTransform, 20, 6, 20, 6);
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.characterLimit = limit; f.lineType = InputField.LineType.SingleLine;
            f.targetGraphic = bg;
            f.text = value;
            return f;
        }

        // ---------- inventory ----------

        static Sprite IconFor(ShopItemKind k)
        {
            var shop = Game.DB.shop;
            if (shop != null) foreach (var i in shop.items) if (i != null && i.kind == k && i.icon != null) return i.icon;
            var ev = Game.DB.ActiveEvent;
            if (ev != null) foreach (var i in ev.store) if (i != null && i.kind == k && i.icon != null) return i.icon;
            return null;
        }

        void Inventory(RectTransform content)
        {
            var s = Game.Save;
            var h1 = UI.Text(content, "Currencies", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h1, -1, 50);
            var ev = Game.DB.ActiveEvent;
            var cur = Widgets.Row(content, 110, 14);
            Currency(cur, IconFor(ShopItemKind.Gems), "Aether Gems", s.gems.ToString("N0"), new Color32(122, 216, 255, 255));
            Currency(cur, IconFor(ShopItemKind.Gold), "Gold", s.gold.ToString("N0"), new Color32(240, 192, 80, 255));
            Currency(cur, IconFor(ShopItemKind.StaminaDrink), "Stamina", Account.Stamina + " / " + Account.MaxStamina, new Color32(127, 224, 122, 255));
            if (ev != null) Currency(cur, ev.currencyIcon, ev.currencyName + "s", EventSys.Currency(ev).ToString("N0"), UI.Gold);

            var h2 = UI.Text(content, "Items", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h2, -1, 50);
            var grid = Widgets.GridOf(content, new Vector2(250, 330), 6, 1500);
            Item(grid, ShopItemKind.Selector, "5-Star Selector", s.selectors, "Choose any 5-star hero from the standard banner.", "Choose", ShowSelector);
            Item(grid, ShopItemKind.SummonTicket, "Summon Ticket", s.tickets, "Pays for one summon on any banner.", "Summon", () => GameRoot.I.Navigate(ScreenId.Summon));
            Item(grid, ShopItemKind.StaminaDrink, "Stamina Drink", s.staminaDrinks, "Restores " + (Game.DB.shop != null ? Game.DB.shop.staminaDrink : 60) + " stamina.", "Drink", () => { if (Account.UseDrink()) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast("Stamina restored"); Rebuild(); } });
            Item(grid, ShopItemKind.XpTonic, "Wild Tonic", s.tonics, "+" + (Game.DB.shop != null ? Game.DB.shop.tonicXp : 400) + " EXP for one hero.", "Use", () => PickHero("Give a Wild Tonic to", c =>
            {
                var h = Game.Owned(c.id); int before = h.level;
                if (Shop.UseTonic(h)) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast(c.ShortName + " +EXP" + (h.level > before ? ", now level " + h.level : "")); }
                else GameRoot.I.Toast(c.ShortName + " is already at max level");
            }));
            Item(grid, ShopItemKind.BondTreat, "Honey Treat", s.treats, "+" + (Game.DB.shop != null ? Game.DB.shop.treatBond : 60) + " bond with one hero.", "Give", () => PickHero("Give a Honey Treat to", c =>
            {
                bool used; bool up = Shop.UseTreat(c.id, out used);
                if (used) { AudioManager.I.Sfx("heart"); GameRoot.I.Toast(c.ShortName + " loved it!" + (up ? " Bond " + Game.Owned(c.id).bond + "!" : "")); }
                else GameRoot.I.Toast(c.ShortName + " is already at max bond");
            }));
            Item(grid, ShopItemKind.AwakeningShard, "Awakening Shard", s.shards, "Awakens one hero by one level.", "Use", () => PickHero("Awaken", c =>
            {
                if (Shop.UseShard(Game.Owned(c.id))) { AudioManager.I.Sfx("reveal5"); GameRoot.I.Toast(c.ShortName + " awakened!"); }
                else GameRoot.I.Toast(c.ShortName + " is fully awakened");
            }));

            var h3 = UI.Text(content, "Gear  (" + s.gear.Count + ")", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h3, -1, 50);
            if (s.gear.Count == 0) { var e = UI.Text(content, "No gear yet. Win battles or visit the Armory in the Shop.", 24, UI.Mute); UI.Size(e, -1, 40); }
            var sorted = new List<GearItem>(s.gear);
            sorted.Sort((a, b) => b.rarity != a.rarity ? b.rarity - a.rarity : b.value - a.value);
            var gg = Widgets.GridOf(content, new Vector2(490, 74), sorted.Count, 1500);
            foreach (var g in sorted)
            {
                var row = UI.Panel(gg, new Color32(26, 16, 40, 230));
                UI.Outline(row, UI.RarityColor(g.rarity), 2);
                string by = "";
                foreach (var h in s.heroes) if (h.weapon == g.id || h.relic == g.id) { var c = Game.DB.Character(h.id); if (c != null) by = c.ShortName; }
                var t = UI.Text(row.transform, "<color=#" + SummonScreen.ColorUtilityHex(UI.RarityColor(g.rarity)) + "><b>" + g.name + "</b></color>  " + g.rarity + "-star" + "\n<color=#bdb0c9>" + g.slot + " · +" + g.value + " " + g.stat + (by != "" ? " · equipped by " + by : "") + "</color>", 20, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 16, 4, 12, 4);
            }
        }

        static void Currency(Transform row, Sprite icon, string name, string value, Color c)
        {
            var p = UI.Panel(row);
            UI.Size(p, 360, 110);
            if (icon != null) { var ic = UI.Image(p.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(80, 80)); }
            else { var d = UI.Image(p.transform, c, UI.Diamond, "Icon"); UI.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(50, 50)); }
            var t = UI.Text(p.transform, "<size=20><color=#bdb0c9>" + name + "</color></size>\n" + value, 34, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 104, 6, 12, 6);
        }

        void Item(Transform grid, ShopItemKind kind, string name, int count, string desc, string verb, Action use)
        {
            var card = UI.Panel(grid, new Color32(26, 16, 40, 240));
            if (kind == ShopItemKind.Selector && count > 0) UI.Outline(card, UI.Gold, 3);
            var icon = IconFor(kind);
            if (icon != null)
            {
                var ic = UI.Image(card.transform, Color.white, icon, "Icon");
                ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(120, 120));
            }
            var cnt = UI.Text(card.transform, "×" + count, 30, count > 0 ? UI.GoldLight : UI.Mute, TextAnchor.UpperRight, true, FontStyle.Bold);
            UI.Shadow(cnt, 2);
            UI.Fill(cnt.rectTransform, 12, 108, 16, 182);
            var nm = UI.Text(card.transform, name, 24, UI.Ink, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(236, 32));
            var d = UI.Text(card.transform, desc, 18, UI.Mute, TextAnchor.UpperCenter);
            UI.Place(d.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(226, 66));
            var b = UI.Button(card.transform, count > 0 ? verb : "Get more", () => { if (count > 0) use(); else GameRoot.I.Navigate(ScreenId.Shop); }, count > 0 ? BtnStyle.Gold : BtnStyle.Dark, 22);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(210, 54));
        }

        /// <summary>A modal grid of owned heroes. The action runs on the picked hero, then the screen refreshes.</summary>
        static void PickHero(string title, Action<CharacterData> act)
        {
            var m = GameRoot.I.Modal(1560);
            GameRoot.ModalTitle(m, title + "...");
            var owned = Game.OwnedCharacters();
            var holder = UI.Node("Heroes", m);
            UI.Size(holder, -1, 640);
            var content = UI.Scroll(holder, 10, 4);
            var grid = Widgets.GridOf(content, new Vector2(170, 228), owned.Count, 1460);
            foreach (var c in owned)
            {
                var ch = c;
                Widgets.HeroCard(grid, c, () => { GameRoot.I.CloseModal(); act(ch); GameRoot.I.RefreshScreen(); });
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        /// <summary>The 5-Star Selector: pick any 5-star from the standard banner. Owned heroes awaken instead.</summary>
        public static void ShowSelector()
        {
            if (Game.Save.selectors <= 0) { GameRoot.I.Toast("You don't have a 5-Star Selector"); return; }
            var pool = Shop.SelectorPool();
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Choose a 5-star hero");
            GameRoot.ModalText(m, "Any 5-star from the standard banner. A hero you already own awakens by one level instead.", 24, UI.Mute);
            var grid = Widgets.GridOf(m, new Vector2(200, 268), pool.Count, 1400);
            foreach (var c in pool)
            {
                var ch = c;
                bool owned = Game.Owned(c.id) != null;
                Widgets.HeroCard(grid, c, () => ConfirmSelect(ch), false, false, false, false);
                var card = grid.GetChild(grid.childCount - 1);
                var tag = UI.Text(card, owned ? "Owned: awakens" : "New", 18, owned ? UI.Mute : UI.Green, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Shadow(tag, 2);
                UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(190, 26));
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Later", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        static void ConfirmSelect(CharacterData c)
        {
            GameRoot.I.Confirm("Choose " + c.displayName + "?", c.title + ". This uses your 5-Star Selector and can't be undone.", "Choose", () =>
            {
                if (!Shop.UseSelector(c)) { GameRoot.I.Toast("Couldn't use the selector"); return; }
                AudioManager.I.Sfx("reveal5");
                GameRoot.I.CloseAllModals();
                GameRoot.I.Toast(c.displayName + " joined your roster!");
                GameRoot.I.Navigate(ScreenId.HeroDetail, c);
            }, "Back");
        }

        // ---------- records ----------

        void Records(RectTransform content)
        {
            var s = Game.Save;
            var db = Game.DB;
            int owned = 0, fives = 0, maxBond = 0, totalBond = 0;
            foreach (var h in s.heroes)
            {
                var c = db.Character(h.id);
                if (c == null) continue;
                owned++; totalBond += h.bond;
                if (c.rarity == 5) fives++;
                if (h.bond >= 5) maxBond++;
            }
            int read = 0, episodes = 0;
            foreach (var c in db.characters) if (c != null) for (int i = 0; i < c.episodes.Count; i++) { episodes++; if (s.readStories.Contains(Game.EpisodeKey(c, i))) read++; }
            var rows = new List<string[]>
            {
                new[] { "Heroes collected", owned + " / " + db.characters.Count },
                new[] { "5-star heroes", fives.ToString() },
                new[] { "Heroes at max bond", maxBond.ToString() },
                new[] { "Hero stories read", read + " / " + episodes },
                new[] { "Campaign stages cleared", s.cleared.Count + " / " + db.stages.Count },
                new[] { "Battles won", s.battlesWon.ToString("N0") },
                new[] { "Summons", s.summons.ToString("N0") },
                new[] { "Stamina spent", s.staminaSpent.ToString("N0") },
                new[] { "Gear owned", s.gear.Count.ToString() },
                new[] { "Team power", Game.TeamPower().ToString("N0") },
            };
            foreach (var e in db.events)
            {
                if (e == null) continue;
                rows.Add(new[] { e.displayName + " missions", EventSys.ClearedCount(e) + " / " + e.missions.Count });
                rows.Add(new[] { e.miniGameName + " best score", EventSys.Save(e).bestScore.ToString() });
            }
            var h1 = UI.Text(content, "Records", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h1, -1, 50);
            var grid = Widgets.GridOf(content, new Vector2(740, 78), rows.Count, 1500);
            foreach (var r in rows)
            {
                var p = UI.Panel(grid, new Color32(26, 16, 40, 230));
                var l = UI.Text(p.transform, r[0], 26, UI.Mute);
                UI.Fill(l.rectTransform, 24, 0, 200, 0);
                var v = UI.Text(p.transform, r[1], 30, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Fill(v.rectTransform, 300, 0, 24, 0);
            }
        }

        // ---------- settings ----------

        void Settings(RectTransform content)
        {
            var h1 = UI.Text(content, "Settings", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h1, -1, 50);
            var p = UI.Panel(content);
            UI.Size(p, 900, 330);
            UI.VLayout(p, 14, 26);
            UI.Size(UI.Button(p.transform, "Sound and music", GameRoot.I.ShowSoundSettings, BtnStyle.Dark, 26), -1, 66);
            var intro = UI.Button(p.transform, IntroLabel(), null, BtnStyle.Dark, 26);
            intro.onClick.AddListener(() => { CampaignScreen.playIntro = !CampaignScreen.playIntro; intro.GetComponentsInChildren<Text>(true)[0].text = IntroLabel(); });
            UI.Size(intro, -1, 66);
            UI.Size(UI.Button(p.transform, "Stamina", () => StaminaUI.ShowRefill(), BtnStyle.Dark, 26), -1, 66);

            var h2 = UI.Text(content, "Redeem a code", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h2, -1, 50);
            var rp = UI.Panel(content);
            UI.Size(rp, 900, 190);
            UI.VLayout(rp, 14, 26);
            var field = TextField(rp.transform, "", "Type a code", 24);
            var rb = UI.Button(rp.transform, "Redeem", () => { string msg = Account.Redeem(field.text); GameRoot.I.Toast(msg); if (msg.StartsWith("Code redeemed")) { AudioManager.I.Sfx("coin"); field.text = ""; } }, BtnStyle.Gold, 26);
            UI.Size(rb, 240, 60);

            var h3 = UI.Text(content, "Data", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h3, -1, 50);
            var reset = UI.Button(content, "Reset progress", () => GameRoot.I.Confirm("Reset progress?", "This erases heroes, gems, events and campaign progress on this device.", "Reset", () => { Game.Reset(); GameRoot.I.Navigate(ScreenId.Home); }, "Keep playing"), BtnStyle.Dark, 24);
            UI.Size(reset, 400, 60);
        }

        static string IntroLabel() { return "Stage cutscenes before battles: " + (CampaignScreen.playIntro ? "On" : "Off"); }
    }
}
