using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Account: profile, inventory, records and settings.</summary>
    public partial class AccountScreen : GameScreen
    {
        [AutoStaticsCleanup] public static int StartTab;
        int tab;
        static readonly string[] Tabs = { "Profile", "Inventory", "Records", "Settings" };

        public AccountScreen() { tab = StartTab; }

        public override void Build()
        {
            var bg = UI.Cover(root, HomeScreen.HomeBackground(), new Color(0.34f, 0.281f, 0.237f, 1f));   // owner screenshot: the key art's printed names read as broken UI behind the tabs; now your Home backdrop, dimmed
            var tabsCol = UI.Node("Tabs", root);
            UI.Place(tabsCol, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -30), new Vector2(260, 600));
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
            area.offsetMin = new Vector2(300, 20); area.offsetMax = new Vector2(-24, -GameRoot.PillClear);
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

        /// <summary>The page's width inside its margins (1500 at most), half of it for two columns, and the player card's.</summary>
        static float Inner { get { return Mathf.Min(1500f, GameRoot.Room(300 + 24 + 20 + 4)); } }
        static float Half { get { return Mathf.Floor((Inner - 16f) / 2f); } }
        static float CardW { get { return Mathf.Min(960f, Inner - 20f - 520f); } }

        void Profile(RectTransform content)
        {
            var row = Widgets.Row(content, 920, 20);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var left = UI.Node("Card", row);
            float cw = CardW;
            UI.Size(left, cw, 920);
            UI.VLayout(left, 14);
            BuildCard(left);
            var quick = Widgets.Row(left, 62, 12);
            UI.Size(UI.Button(quick, "Rename", Rename, BtnStyle.Dark, 22), 170, 58);
            UI.Size(UI.Button(quick, "Copy player ID", () => { GUIUtility.systemCopyBuffer = Account.PlayerId; GameRoot.I.Toast("Player ID " + Account.PlayerId + " copied"); }, BtnStyle.Dark, 22), 230, 58);
            // (owner, 21 Dec: no Home companion button here; it is chosen on Home)
            UI.Size(UI.Button(quick, "Weaver's Codex", TutorialCoach.ShowCodex, BtnStyle.Gold, 22), 240, 58);
            int lvl, into, need;
            Account.Progress(out lvl, out into, out need);
            var lv = UI.Text(left, "Account level <b>" + lvl + "</b>   <color=#cbb99e>" + into + " / " + need + " EXP · stamina " + Account.Stamina + " / " + Account.MaxStamina + " · " + Account.NextText + "</color>", 22, UI.Ink);
            UI.Size(lv, -1, 34);
            var barHolder = UI.Node("Xp", left); UI.Size(barHolder, -1, 12);
            var fill = Widgets.Bar(barHolder, lvl >= Game.DB.maxAccountLevel ? 1 : into / (float)need, UI.Gold, 12);
            UI.Fill(fill.transform.parent.GetComponent<RectTransform>());
            var how = UI.Text(left, "Account EXP comes from spending stamina and winning campaign battles. Each level raises max stamina by " + Game.DB.staminaPerLevel + " and fills it.", 19, UI.Mute);
            UI.Size(how, -1, 60);   // two full lines (the second was cut)

            var right = UI.Panel(row);
            UI.Size(right, 520, 920);
            UI.VLayout(right, 4, 16);
            Customize(right.transform);

            var th = UI.Text(content, "Titles", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(th, -1, 50);
            var titles = Account.Titles();
            var grid = Widgets.GridCols(content, new Vector2(Mathf.Min(486f, (Inner - 28f) / 3f), 104), titles.Count, 3, 14);
            foreach (var t in titles)
            {
                var ti = t;
                bool on = Game.Save.title == t.name;
                var tc = UI.Panel(grid, on ? new Color32(70, 48, 20, 240) : t.unlocked ? new Color32(37, 30, 26, 240) : new Color32(14, 9, 20, 200));
                if (on) UI.Outline(tc, UI.Gold, 3);
                var tn = UI.Text(tc.transform, t.name + (on ? "   <size=18><color=#35c48d>Equipped</color></size>" : ""), 27, t.unlocked ? UI.Gold : UI.Mute, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UI.Fill(tn.rectTransform, 18, 12, 18, 48);
                var tw = UI.Text(tc.transform, t.unlocked ? t.how : "Locked: " + t.how, 19, UI.Mute, TextAnchor.LowerLeft);
                UI.Fill(tw.rectTransform, 18, 54, 18, 10);
                if (t.unlocked && !on) UI.Click(tc, () => { Game.Save.title = ti.name; Game.Commit(); Rebuild(); });
            }
        }

        /// <summary>The player card as others would see it.</summary>
        void BuildCard(Transform parent)
        {
            var s = Game.Save;
            Color accent = Account.AccentColors[Mathf.Clamp(s.accent, 0, Account.AccentColors.Length - 1)];
            // drawn at 960 x 600, and smaller where the screen has less room beside the side menu (27 Dec)
            float k = CardW / 960f;
            var holder = UI.Node("CardHolder", parent); UI.Size(holder, CardW, 600f * k);
            var card = UI.Image(holder, new Color32(20, 17, 14, 255), UI.Rounded, "PlayerCard");
            UI.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(960, 600));
            card.rectTransform.localScale = new Vector3(k, k, 1f);
            UI.Outline(card, accent, 4);
            card.gameObject.AddComponent<Mask>();
            var bg = UI.Image(card.transform, Color.white, Account.CardBackground(), "Bg");
            UI.Fill(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var shade = UI.Image(card.transform, Color.white, UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.049f, 0.041f, 0.034f, 0.35f); g.bottom = new Color(0.049f, 0.041f, 0.034f, 0.92f);
            var strip = UI.Image(card.transform, accent, UI.White, "Strip");
            UI.Place(strip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(960, 8));

            // avatar in its frame
            int fi = Mathf.Clamp(s.frame, 0, Account.FrameColors.Length - 1);
            AvatarFrame(card.transform, new Vector2(40, -40), 200, fi, Account.AvatarHero());

            var nm = UI.Text(card.transform, s.playerName, 50, accent, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(nm, 3);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -40), new Vector2(660, 62));
            var tl = UI.Text(card.transform, "<i>" + s.title + "</i>", 28, UI.Ink, TextAnchor.UpperLeft, true);
            UI.Shadow(tl, 2);
            UI.Place(tl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -104), new Vector2(660, 38));
            string meta = "Lv " + Account.Level + "   ·   ID " + Account.PlayerId;
            if (s.showBirthday && !string.IsNullOrEmpty(s.birthday)) meta += "   ·   Birthday " + BirthdayText(s.birthday);
            var mt = UI.Text(card.transform, meta, 21, new Color32(220, 210, 235, 255), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Shadow(mt, 2);
            UI.Place(mt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -146), new Vector2(660, 30));
            var sigBox = UI.Image(card.transform, new Color(0, 0, 0, 0.45f), UI.Rounded, "Signature");
            UI.Place(sigBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -184), new Vector2(650, 64));
            var sig = UI.Text(sigBox.transform, string.IsNullOrEmpty(s.signature) ? "<color=#8a7f99>Write a signature in Customize ›</color>" : "“" + s.signature + "”", 22, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Italic);
            UI.Fill(sig.rectTransform, 16, 4, 16, 4);

            if (s.showRecords)
            {
                var rec = UI.Node("Records", card.transform);
                UI.Place(rec, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -262), new Vector2(880, 44));
                UI.HLayout(rec, 10);
                int owned = 0;
                foreach (var h in s.heroes) if (Game.DB.Character(h.id) != null) owned++;
                UI.Tag(rec, "Heroes " + owned + "/" + Game.DB.characters.Count, accent);
                UI.Tag(rec, "Battles won " + s.battlesWon.ToString("N0"), accent);
                UI.Tag(rec, "Story " + s.cleared.Count + "/" + Game.DB.stages.Count, accent);
                UI.Tag(rec, "Tower best " + Account.BestTowerFloor(), accent);
                UI.Tag(rec, "Power " + Game.TeamPower().ToString("N0"), accent);
            }

            if (s.showFavorites)
            {
                var fl = UI.Text(card.transform, "Favourite heroes", 22, accent, TextAnchor.UpperLeft, false, FontStyle.Bold);
                UI.Shadow(fl, 2);
                UI.Place(fl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -318), new Vector2(400, 30));
                var favs = UI.Node("Favorites", card.transform);
                UI.Place(favs, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -352), new Vector2(880, 230));
                UI.HLayout(favs, 16);
                while (s.favorites.Count < 5) s.favorites.Add("");
                for (int i = 0; i < 5; i++)
                {
                    int idx = i;
                    var c = string.IsNullOrEmpty(s.favorites[i]) ? null : Game.DB.Character(s.favorites[i]);
                    var h = c != null ? Game.Owned(c.id) : null;
                    var cell = UI.Node("Fav" + i, favs);
                    UI.Size(cell, 160, 230);
                    var fr = UI.Image(cell, c != null ? UI.RarityColor(c.rarity) : new Color(1, 1, 1, 0.12f), UI.Rounded, "Frame");
                    UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(160, 196));
                    if (c != null && h != null)
                    {
                        var pb = Widgets.PortraitBox(fr.transform, c.GetPortrait(h.costume), c.GetTint(h.costume));
                        UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                        var ei = UI.ElementIcon(fr.transform, c.element, 30);
                        UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(30, 30));
                        var lv = UI.Text(fr.transform, "Lv " + h.level, 18, Color.white, TextAnchor.LowerRight, false, FontStyle.Bold);
                        UI.Shadow(lv, 2);
                        UI.Fill(lv.rectTransform, 6, 6, 8, 4);
                        var n = UI.Text(cell, c.ShortName, 19, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
                        UI.Shadow(n, 2);
                        UI.Fill(n.rectTransform, 0, 0, 0, 0);
                    }
                    else
                    {
                        var plus = UI.Text(fr.transform, "+", 64, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, true);
                        UI.Fill(plus.rectTransform);
                    }
                    UI.Click(fr, () => PickHero("Choose favourite #" + (idx + 1), ch =>
                    {
                        var list = Game.Save.favorites;
                        int already = list.IndexOf(ch.id);
                        if (already >= 0) list[already] = list[idx];
                        list[idx] = ch.id;
                        Game.Commit();
                    }));
                }
            }
        }

        static string BirthdayText(string b)
        {
            var parts = b.Split('-');
            int m, d;
            if (parts.Length != 2 || !int.TryParse(parts[0], out m) || !int.TryParse(parts[1], out d)) return b;
            string[] months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            return months[Mathf.Clamp(m, 1, 12) - 1] + " " + d;
        }

        static void AvatarFrame(Transform parent, Vector2 topLeft, float size, int frame, CharacterData c)
        {
            Color fc = Account.FrameColors[frame];
            var outer = UI.Image(parent, fc, UI.Circle, "Frame");
            UI.Place(outer.rectTransform, new Vector2(0, 1), new Vector2(0, 1), topLeft, new Vector2(size, size));
            var inner = UI.Image(outer.transform, new Color32(20, 17, 14, 255), UI.Circle, "Inner");
            UI.Fill(inner.rectTransform, 8, 8, 8, 8);
            var mask = UI.Image(inner.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(mask.rectTransform, 4, 4, 4, 4);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            if (c != null) { var av = UI.Image(mask.transform, Color.white, c.GetPortrait(0), "Avatar"); UI.Fill(av.rectTransform, -10, -24, -10, 4); }
            var ring = UI.Image(outer.transform, new Color(1, 1, 1, 0.5f), UI.Ring, "Ring");
            UI.Fill(ring.rectTransform, -6, -6, -6, -6);
            ring.color = new Color(fc.r, fc.g, fc.b, 0.7f);
            // four ornaments; the special frames get stars
            Vector2[] at = { new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(0.5f, 0), new Vector2(0, 0.5f) };
            foreach (var a in at)
            {
                var o = UI.Image(outer.transform, fc, frame >= 5 ? UI.Star : UI.Diamond, "Gem");
                UI.Place(o.rectTransform, a, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(frame >= 5 ? 40 : 26, frame >= 5 ? 40 : 26));
                o.raycastTarget = false;
            }
        }

        void Customize(Transform p)
        {
            var s = Game.Save;
            var h = UI.Text(p, "Customize", 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h, -1, 42);

            Section(p, "Avatar");
            var ar = Widgets.Row(p, 48, 10);
            var av = Account.AvatarHero();
            var al = UI.Text(ar, av != null ? av.displayName : "None", 22, UI.Ink);
            UI.Size(al, 300, 48);
            UI.Size(UI.Button(ar, "Change", () => PickHero("Choose your avatar", c => { Game.Save.avatar = c.id; Game.Commit(); }), BtnStyle.Dark, 20), 150, 48);

            Section(p, "Avatar frame  ·  " + Account.FrameNames[Mathf.Clamp(s.frame, 0, Account.FrameNames.Length - 1)]);
            var fr = Widgets.Row(p, 48, 8);
            for (int i = 0; i < Account.FrameColors.Length; i++)
            {
                int k = i;
                string how;
                bool ok = Account.FrameUnlocked(i, out how);
                var sw = UI.Image(fr, ok ? Account.FrameColors[i] : new Color(0.46f, 0.38f, 0.32f, 1f), i >= 5 ? UI.Star : UI.Circle, "Frame" + i);
                UI.Size(sw, 46, 46);
                if (s.frame == i) UI.Outline(sw, Color.white, 3);
                UI.Click(sw, () => { if (!ok) { GameRoot.I.Toast("Locked: " + how); return; } Game.Save.frame = k; Game.Commit(); Rebuild(); });
            }

            Section(p, "Card background");
            var keys = new List<string> { "keyart" };
            foreach (var b in Game.DB.backgrounds) if (b != null && b.sprite != null) keys.Add(b.key);
            var bg = Widgets.GridCols(p, new Vector2(74, 42), keys.Count, 6, 6);
            foreach (var k in keys)
            {
                string kk = k;
                var spr = k == "keyart" ? Game.DB.keyArt : Game.DB.Background(k);
                var th = Widgets.PortraitBox(bg, spr, Color.white, "Bg_" + k);
                if (s.cardBg == k) UI.Outline(th, UI.Gold, 3);
                UI.Click(th, () => { Game.Save.cardBg = kk; Game.Commit(); Rebuild(); });
            }

            Section(p, "Accent colour");
            var ac = Widgets.Row(p, 44, 10);
            for (int i = 0; i < Account.AccentColors.Length; i++)
            {
                int k = i;
                var sw = UI.Image(ac, Account.AccentColors[i], UI.Rounded, "Accent" + i);
                UI.Size(sw, 60, 40);
                if (s.accent == i) UI.Outline(sw, Color.white, 3);
                UI.Click(sw, () => { Game.Save.accent = k; Game.Commit(); Rebuild(); });
            }

            Section(p, "Signature");
            var sr = Widgets.Row(p, 58, 8);
            var field = TextField(sr, s.signature, "Say something...", 60);
            UI.Size(field, 340, 56);
            UI.Size(UI.Button(sr, "Save", () => { Game.Save.signature = field.text.Trim(); Game.Commit(); Rebuild(); }, BtnStyle.Gold, 20), 120, 54);

            Section(p, "Birthday");
            var br = Widgets.Row(p, 48, 6);
            int bm = 0, bd = 0;
            if (!string.IsNullOrEmpty(s.birthday)) { var parts = s.birthday.Split('-'); if (parts.Length == 2) { int.TryParse(parts[0], out bm); int.TryParse(parts[1], out bd); } }
            if (bm < 1) { bm = 1; bd = 1; }
            int[] days = { 31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
            Action<int, int> set = (m, d) =>
            {
                m = (m + 11) % 12 + 1;
                d = Mathf.Clamp(d, 1, days[m - 1]);
                Game.Save.birthday = m.ToString("00") + "-" + d.ToString("00"); Game.Commit(); Rebuild();
            };
            UI.Size(UI.Button(br, "‹", () => set(bm - 1, bd), BtnStyle.Dark, 24), 44, 48);
            var bt = UI.Text(br, string.IsNullOrEmpty(s.birthday) ? "Not set" : BirthdayText(s.birthday), 22, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Size(bt, 120, 48);
            UI.Size(UI.Button(br, "›", () => set(bm + 1, bd), BtnStyle.Dark, 24), 44, 48);
            UI.Size(UI.Button(br, "−", () => set(bm, bd - 1), BtnStyle.Dark, 24), 44, 48);
            UI.Size(UI.Button(br, "+", () => set(bm, bd + 1), BtnStyle.Dark, 24), 44, 48);
            UI.Size(UI.Button(br, "Clear", () => { Game.Save.birthday = ""; Game.Commit(); Rebuild(); }, BtnStyle.Ghost, 18), 104, 48);   // 80 broke it into "Clea / r"

            Section(p, "Show on my card");
            var tg = Widgets.Row(p, 46, 8);
            Toggle(tg, "Birthday", s.showBirthday, v => Game.Save.showBirthday = v);
            Toggle(tg, "Records", s.showRecords, v => Game.Save.showRecords = v);
            Toggle(tg, "Favourites", s.showFavorites, v => Game.Save.showFavorites = v);
            var tip = UI.Text(p, "Tap a favourite slot on the card to choose up to 5 heroes.", 18, UI.Mute);
            UI.Size(tip, -1, 26);
        }

        static void Section(Transform p, string label)
        {
            var t = UI.Text(p, label, 20, UI.GoldLight, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Size(t, -1, 25);
        }

        void Toggle(Transform row, string label, bool on, Action<bool> set)
        {
            var b = UI.Button(row, label + (on ? ": on" : ": off"), () => { set(!on); Game.Commit(); Rebuild(); }, on ? BtnStyle.ChipOn : BtnStyle.Chip, 18);
            UI.Size(b, 152, 46);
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
            bg.raycastTarget = true; // images ignore clicks by default; the box must take them to get focus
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

        public static Sprite IconFor(ShopItemKind k)
        {
            if (k == ShopItemKind.SkillScroll) return Game.DB.scrollIcon;
            if (k == ShopItemKind.ElderTome) return Game.DB.tomeIcon;
            if (k == ShopItemKind.FangCrystal) return Game.DB.fangIcon;
            if (k == ShopItemKind.Moonglint) return Game.DB.moonglintIcon;
            if (k == ShopItemKind.Totem3) return Game.DB.totem3Icon;
            if (k == ShopItemKind.Totem4) return Game.DB.totem4Icon;
            if (k == ShopItemKind.Totem5) return Game.DB.totem5Icon;
            if (k == ShopItemKind.Selector4) return IconFor(ShopItemKind.Selector); // same token as the 5-Star Selector
            var shop = Game.DB.shop;
            if (shop != null) foreach (var i in shop.items) if (i != null && i.kind == k && i.icon != null) return i.icon;
            var ev = Game.DB.ActiveEvent;
            if (ev != null) foreach (var i in ev.store) if (i != null && i.kind == k && i.icon != null) return i.icon;
            return null;
        }

        [AutoStaticsCleanup] static int invTab;
        static readonly string[] InvTabs = { "Items", "Weapons", "Relics" };

        void Inventory(RectTransform content)
        {
            var s = Game.Save;
            var sub = Widgets.Row(content, 60, 10);
            for (int i = 0; i < InvTabs.Length; i++)
            {
                int k = i;
                string label = InvTabs[i] + (i == 1 ? "  (" + s.weapons.Count + ")" : i == 2 ? "  (" + s.relics.Count + ")" : "");
                UI.Size(UI.Button(sub, label, () => { invTab = k; Rebuild(); }, i == invTab ? BtnStyle.Gold : BtnStyle.Dark, 24), 240, 56);
            }
            if (invTab == 1) { WeaponsInv(content); return; }
            if (invTab == 2) { RelicsInv(content); return; }
            var h1 = UI.Text(content, "Currencies   <size=20><color=#cbb99e>" + UI.ByDevice("Hold anything for details", "Hold the mouse on anything for details") + "</color></size>", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h1, -1, 50);
            var cur = Widgets.Row(content, 110, 14);
            Currency(cur, UI.GemIcon != null ? UI.GemIcon : IconFor(ShopItemKind.Gems), "Aether Gems", s.gems.ToString("N0"), new Color32(122, 216, 255, 255));
            Currency(cur, UI.GoldIcon != null ? UI.GoldIcon : IconFor(ShopItemKind.Gold), "Cacao Beans", s.gold.ToString("N0"), new Color32(240, 192, 80, 255));
            Currency(cur, UI.StaminaIcon != null ? UI.StaminaIcon : IconFor(ShopItemKind.StaminaDrink), "Stamina", Account.Stamina + " / " + Account.MaxStamina, new Color32(127, 224, 122, 255));
            var cur2 = Widgets.Row(content, 110, 14);
            Currency(cur2, Game.DB.fangIcon, "Fang Crystals", s.fangCrystals.ToString("N0"), new Color32(255, 120, 90, 255));
            Currency(cur2, Game.DB.moonglintIcon, "Moonglints", s.moonglints.ToString("N0"), new Color32(190, 200, 255, 255));
            Currency(cur2, null, "Forge rebate", s.forgeRebate + " / " + Game.DB.gacha.forgeRebatePerTicket, new Color32(255, 160, 90, 255));
            // events are permanent (owner, 22 Dec), so several can be open at once: each has its own currency
            RectTransform evRow = null; int evShown = 0;
            foreach (var oe in Game.DB.events)
            {
                if (oe == null || !oe.active || !EventSys.Open(oe)) continue;
                if (evShown++ % 4 == 0) evRow = Widgets.Row(content, 110, 14);
                Currency(evRow, oe.currencyIcon, oe.currencyName + "s", EventSys.Currency(oe).ToString("N0"), UI.Gold);
            }

            var h2 = UI.Text(content, "Items", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h2, -1, 50);
            var grid = Widgets.GridCols(content, new Vector2(240, 330), 10, Mathf.Min(6, Mathf.FloorToInt((Inner + 10f) / 250f)), 10);
            Item(grid, ShopItemKind.Selector, "5-Star Selector", s.selectors, "Choose any 5-star hero from the standard banner.", "Choose", ShowSelector);
            if (s.selectors4 > 0) Item(grid, ShopItemKind.Selector4, "4-Star Selector", s.selectors4, "Choose any 4-star hero from the standard banner.", "Choose", ShowSelector4);
            Item(grid, ShopItemKind.SummonTicket, "Summon Ticket", s.tickets, "Pays for one summon on any banner.", "Summon", () => GameRoot.I.Navigate(ScreenId.Summon));
            Item(grid, ShopItemKind.StaminaDrink, "Stamina Drink", s.staminaDrinks, "Restores " + (Game.DB.shop != null ? Game.DB.shop.staminaDrink : 60) + " stamina.", "Drink", () => { if (Account.UseDrink()) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast("Stamina restored"); Rebuild(); } });
            Item(grid, ShopItemKind.XpTonic, "Dishes", FarmUI.DishCount(), "Atole, Tamales and more from the Chinampa Fields: EXP and bond for one hero.", "Feed", () => PickHero("Feed a dish to", c => FarmUI.Feed(Game.Owned(c.id), Rebuild)));
            Item(grid, ShopItemKind.BondTreat, "Honey Treat", s.treats, "+" + (Game.DB.shop != null ? Game.DB.shop.treatBond : 60) + " bond with one hero.", "Give", () => PickHero("Give a Honey Treat to", c =>
            {
                bool used; bool up = Shop.UseTreat(c.id, out used);
                if (used) { AudioManager.I.Sfx("heart"); GameRoot.I.Toast(c.ShortName + " loved it!" + (up ? " Bond " + Game.Owned(c.id).bond + "!" : "")); }
                else GameRoot.I.Toast(c.ShortName + " is already at max bond");
            }));
            Item(grid, ShopItemKind.SkillScroll, "Painted Codex", s.scrolls, "Levels moves 1 to " + Game.DB.battle.moveTomeFromLevel + ".", "Use", () => PickHero("Level a move for", c => { HeroDetailScreen.StartTab = 2; HeroDetailScreen.BackTo = ScreenId.Account; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }));
            Item(grid, ShopItemKind.ElderTome, "Old Codex", s.tomes, "Levels moves " + Game.DB.battle.moveTomeFromLevel + " to " + Game.DB.battle.moveMaxLevel + ".", "Use", () => PickHero("Level a move for", c => { HeroDetailScreen.StartTab = 2; HeroDetailScreen.BackTo = ScreenId.Account; GameRoot.I.Navigate(ScreenId.HeroDetail, c); }));
            Item(grid, ShopItemKind.Totem5, "Gold Totem", s.totem5, "Ascends any 5-star hero.", "Ascend", () => PickAscend(5));
            Item(grid, ShopItemKind.Totem4, "Silver Totem", s.totem4, "Ascends any 4-star hero.", "Ascend", () => PickAscend(4));
            Item(grid, ShopItemKind.Totem3, "Bronze Totem", s.totem3, "Ascends any 3-star hero.", "Ascend", () => PickAscend(3));

            int heroTotems = 0;
            foreach (var t in s.totems) heroTotems += t.count;
            if (heroTotems > 0)
            {
                var h3 = UI.Text(content, "Hero Totems", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(h3, -1, 50);
                var list = new List<PurchaseCount>();
                foreach (var t in s.totems) if (t.count > 0 && Game.DB.Character(t.id) != null) list.Add(t);
                var tg = Widgets.GridOf(content, new Vector2(300, 90), list.Count, Inner);
                foreach (var t in list)
                {
                    var c = Game.DB.Character(t.id);
                    var row = UI.Panel(tg, new Color32(33, 27, 23, 230));
                    UI.Outline(row, UI.RarityColor(c.rarity), 2);
                    UI.Click(row, () => { HeroDetailScreen.StartTab = 1; HeroDetailScreen.BackTo = ScreenId.Account; GameRoot.I.Navigate(ScreenId.HeroDetail, c); });
                    var tc = t.count;
                    UI.Hold(row, () => GameRoot.I.Info(c.ShortName + " Totem", c.GetPortrait(0), Color.white,
                        "<color=#cbb99e>You have</color> <b>" + tc + "</b>\n\n<color=#e3b341><b>What it does</b></color>\nAscends " + c.ShortName + ". Each rank adds about 1.5% to all stats, up to +" + (c.rarity >= 5 ? 15 : c.rarity == 4 ? 12 : 9) + ". Tap the card to open " + c.ShortName + "'s Ascension tab.\n\n<color=#e3b341><b>How to get it</b></color>\nSummoning " + c.ShortName + " again: each duplicate gives " + Game.DB.gacha.DupTotems(c.rarity) + ", one rank. The Totem Hall sells " + Ascension.GeneralName(c.rarity) + "s, which work the same."));
                    var pb = Widgets.PortraitBox(row.transform, c.GetPortrait(0), c.GetTint(0));
                    UI.Place(pb.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(74, 74));
                    var tx = UI.Text(row.transform, "<b>" + c.ShortName + " Totem</b>\n<color=#ffc54a>×" + t.count + "</color>", 22, UI.Ink);
                    UI.Fill(tx.rectTransform, 92, 4, 8, 4);
                }
            }
        }

        static void PickAscend(int rarity)
        {
            PickHero("Ascend a " + rarity + "-star hero", c =>
            {
                HeroDetailScreen.StartTab = 1; HeroDetailScreen.BackTo = ScreenId.Account; GameRoot.I.Navigate(ScreenId.HeroDetail, c);
            }, c => c.rarity == rarity);
        }

        void WeaponsInv(RectTransform content)
        {
            var s = Game.Save;
            var head = Widgets.Row(content, 64, 16);
            var h = UI.Text(head, "Weapons", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(h, 300, 60);
            UI.Size(UI.Button(head, "Fangforge banner", () => { SummonScreen.OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }, BtnStyle.Dark, 22), 280, 56);
            if (s.weapons.Count == 0) { var e = UI.Text(content, "No weapons yet. Summon on the Fangforge weapon banner with Fang Crystals from the daily login calendar.", 24, UI.Mute); UI.Size(e, -1, 70); return; }
            var list = new List<WeaponItem>(s.weapons);
            list.Sort((a, b) =>
            {
                var da = Weapons.Data(a); var db = Weapons.Data(b);
                int ra = da != null ? da.rarity : 0, rb = db != null ? db.rarity : 0;
                return ra != rb ? rb.CompareTo(ra) : b.asc.CompareTo(a.asc);
            });
            var grid = Widgets.GridOf(content, new Vector2(Half, 170), list.Count, Inner);
            foreach (var w in list)
            {
                var d = Weapons.Data(w);
                if (d == null) continue;
                var row = UI.Panel(grid, new Color32(33, 27, 23, 230));
                UI.Outline(row, UI.RarityColor(d.rarity), 2);
                var ic = UI.Image(row.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(130, 130));
                var by = Weapons.EquippedBy(w.uid);
                var bc = by != null ? Game.DB.Character(by.id) : null;
                // who can wield it, as a picture on the right: the hero's faded portrait for a signature, else the class icon
                float rightPad = HeroDetailScreen.WielderMark(row.transform, d, 166f);
                var t = UI.Text(row.transform, HeroDetailScreen.WeaponLine(d, w.asc, false) + "\n<size=18><color=#cbb99e><i>" + d.bestFor + "</i>" + (bc != null ? "  ·  equipped by " + bc.ShortName : "") + "</color></size>", 22, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 156, 8, rightPad, 8);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = t.fontSize;
                var wi = w;
                UI.Hold(row, () => GameRoot.I.Info(d.displayName, d.icon, Color.white,
                    HeroDetailScreen.WeaponLine(d, wi.asc) +
                    (!string.IsNullOrEmpty(d.description) ? "\n\n" + d.description : "") +
                    (!string.IsNullOrEmpty(d.bestFor) ? "\n\n<color=#e3b341><b>Best for</b></color>\n" + d.bestFor : "") +
                    "\n\n<color=#e3b341><b>How it works</b></color>\nEquip it from the Weapon dropdown on a hero's Stats tab. " + (d.anyClass ? "Any class can wield it." : "Any " + ClassInfo.Name(d.forClass) + " (and any Specialist) can wield it." + (d.IsSignature ? " It's " + d.signatureOwner.ShortName + "'s signature weapon." : "")) + " Forge duplicates into it in the Armory (Home) to raise it to +" + WeaponData.MaxAscension + ", strengthening its ATK and effects." +
                    (bc != null ? "\n\nEquipped by " + bc.ShortName + "." : "")));
            }
        }

        void RelicsInv(RectTransform content)
        {
            var s = Game.Save;
            var h = UI.Text(content, "Relics", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(h, -1, 50);
            var n = UI.Text(content, "One relic a day from the " + (DungeonSys.Dungeon != null ? DungeonSys.Dungeon.displayName : "daily dungeon") + " in Events; its type leans toward your team's classes. Upgrade, reroll or salvage them in the Armory; equip from the Relic dropdown on a hero's Stats tab.", 22, UI.Mute); UI.Size(n, -1, 40);
            if (s.relics.Count == 0) return;
            var list = new List<RelicItem>(s.relics);
            list.Sort((a, b) => b.rarity.CompareTo(a.rarity));
            var grid = Widgets.GridOf(content, new Vector2(Half, 150), list.Count, Inner);
            foreach (var r in list)
            {
                var x = r;
                var row = UI.Panel(grid, new Color32(33, 27, 23, 230));
                UI.Outline(row, UI.RarityColor(r.rarity), 2);
                var ic = UI.Image(row.transform, Relics.Tint(r), Relics.Icon(r), "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(110, 110));
                var by = Relics.EquippedBy(r.uid);
                var bc = by != null ? Game.DB.Character(by.id) : null;
                var t = UI.Text(row.transform, HeroDetailScreen.RelicLine(r) + (bc != null ? "\n<size=18><color=#cbb99e>equipped by " + bc.ShortName + "</color></size>" : ""), 22, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 136, 6, 190, 6);
                UI.Hold(row, () => HeroInfoPopups.ShowRelic(x));   // type, level and each effect (relics overhaul)
                if (by == null)
                {
                    var b = UI.Button(row.transform, "Salvage", () =>
                    {
                        int e = Relics.Salvage(x);   // melts into Forge Embers now (was gold)
                        if (e > 0) { GameRoot.I.Toast("+" + e + " Forge Embers"); AudioManager.I.Sfx("coin"); Rebuild(); }
                    }, BtnStyle.Dark, 20);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(160, 50));
                }
            }
        }

        static void Currency(Transform row, Sprite icon, string name, string value, Color c)
        {
            var p = UI.Panel(row);
            UI.Size(p, 360, 110);
            if (icon != null) { var ic = UI.Image(p.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(80, 80)); }
            else { var d = UI.Image(p.transform, c, UI.Diamond, "Icon"); UI.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(50, 50)); }
            var t = UI.Text(p.transform, "<size=20><color=#cbb99e>" + name + "</color></size>\n" + value, 34, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 104, 6, 12, 6);
            UI.Hold(p, () => ItemInfo.ShowCurrency(name, icon, value));
        }

        void Item(Transform grid, ShopItemKind kind, string name, int count, string desc, string verb, Action use)
        {
            var card = UI.Panel(grid, new Color32(33, 27, 23, 240));
            if ((kind == ShopItemKind.Selector || kind == ShopItemKind.Selector4) && count > 0) UI.Outline(card, UI.Gold, 3);
            UI.Hold(card, () => ItemInfo.Show(kind, count));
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
        static void PickHero(string title, Action<CharacterData> act, Func<CharacterData, bool> filter = null)
        {
            var m = GameRoot.I.Modal(1560);
            GameRoot.ModalTitle(m, title + "...");
            var owned = Game.OwnedCharacters();
            if (filter != null) owned = owned.FindAll(c => filter(c));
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
            GameRoot.ModalText(m, "Any 5-star from the standard banner. A hero you already own gets their duplicate Totems instead.", 24, UI.Mute);
            var grid = Widgets.GridOf(m, new Vector2(200, 268), pool.Count, 1400);
            foreach (var c in pool)
            {
                var ch = c;
                bool owned = Game.Owned(c.id) != null;
                Widgets.HeroCard(grid, c, () => ConfirmSelect(ch), false, false, false, false);
                var card = grid.GetChild(grid.childCount - 1);
                var tag = UI.Text(card, owned ? "Owned: +Totems" : "New", 18, owned ? UI.Mute : UI.Green, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UI.Shadow(tag, 2);
                UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(190, 26));
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Later", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        /// <summary>The 4-Star Selector (from the Weaver's Path): pick any 4-star from the standard banner.</summary>
        public static void ShowSelector4()
        {
            if (Game.Save.selectors4 <= 0) { GameRoot.I.Toast("You don't have a 4-Star Selector"); return; }
            var pool = Shop.Selector4Pool();
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Choose a 4-star hero");
            GameRoot.ModalText(m, "Any 4-star from the standard banner. A hero you already own gets his duplicate Totems instead.", 24, UI.Mute);
            var grid = Widgets.GridOf(m, new Vector2(200, 268), pool.Count, 1400);
            foreach (var c in pool)
            {
                var ch = c;
                bool owned = Game.Owned(c.id) != null;
                Widgets.HeroCard(grid, c, () => GameRoot.I.Confirm("Choose " + ch.displayName + "?", ch.title + ". This uses your 4-Star Selector and can't be undone.", "Choose", () =>
                {
                    if (!Shop.UseSelector4(ch)) { GameRoot.I.Toast("Couldn't use the selector"); return; }
                    AudioManager.I.Sfx("reveal4");
                    GameRoot.I.CloseAllModals();
                    GameRoot.I.Toast(ch.displayName + " joined your roster!");
                    GameRoot.I.Navigate(ScreenId.HeroDetail, ch);
                }, "Back"), false, false, false, false);
                var card = grid.GetChild(grid.childCount - 1);
                var tag = UI.Text(card, owned ? "Owned: +Totems" : "New", 18, owned ? UI.Mute : UI.Green, TextAnchor.UpperCenter, false, FontStyle.Bold);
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
            // counted per hero card: a hero's forms are one hero, sharing one bond
            var cards = new HashSet<string>(); var fiveCards = new HashSet<string>(); var maxCards = new HashSet<string>();
            int totalBond = 0;
            foreach (var h in s.heroes)
            {
                var c = db.Character(h.id);
                if (c == null) continue;
                if (cards.Add(c.FormGroup)) totalBond += h.bond;
                if (c.rarity == 5) fiveCards.Add(c.FormGroup);
                if (h.bond >= 5) maxCards.Add(c.FormGroup);
            }
            int owned = cards.Count, fives = fiveCards.Count, maxBond = maxCards.Count;
            int read = 0, episodes = 0;
            var cardsSeen = new HashSet<string>();   // forms share their card's stories: count each card once
            foreach (var c in db.characters) if (c != null && cardsSeen.Add(c.FormGroup)) for (int i = 0; i < c.episodes.Count; i++) { episodes++; if (s.readStories.Contains(Game.EpisodeKey(c, i))) read++; }
            var rows = new List<string[]>
            {
                new[] { "Heroes collected", owned + " / " + db.characters.Count },
                new[] { "5-star heroes", fives.ToString() },
                new[] { "Heroes at max bond", maxBond.ToString() },
                new[] { "Hero stories read", read + " / " + episodes },
                new[] { "Story stages cleared", s.cleared.Count + " / " + db.stages.Count },
                new[] { "Battles won", s.battlesWon.ToString("N0") },
                new[] { "Summons", s.summons.ToString("N0") },
                new[] { "Stamina spent", s.staminaSpent.ToString("N0") },
                new[] { "Weapons owned", s.weapons.Count.ToString() },
                new[] { "Relics owned", s.relics.Count.ToString() },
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
            var grid = Widgets.GridOf(content, new Vector2(Half, 78), rows.Count, Inner);
            foreach (var r in rows)
            {
                var p = UI.Panel(grid, new Color32(33, 27, 23, 230));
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
            UI.Size(UI.Button(p.transform, "Settings", GameRoot.I.ShowSettings, BtnStyle.Dark, 26), -1, 66);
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
