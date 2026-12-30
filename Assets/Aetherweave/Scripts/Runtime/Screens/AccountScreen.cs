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
                var b = UI.Button(tabsCol, Tabs[i], () => { tab = k; StartTab = k; Rebuild(); if (k == 3) GameRoot.I.ShowSettings(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 28);   // Settings opens its window at once (Kyle, 29 Dec: it left the side menu)
                UI.Size(b, -1, 100);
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
            // Kyle, 29 Dec: all of it on one screen; the titles have a window of their own
            const float High = 936f;
            var row = Widgets.Row(content, High, 20);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var left = UI.Node("Card", row);
            float cw = CardW;
            UI.Size(left, cw, High);
            UI.VLayout(left, 14);
            BuildCard(left);

            int lvl, into, need;
            Account.Progress(out lvl, out into, out need);
            bool top = lvl >= Game.DB.maxAccountLevel;
            var lp = Box(left, "Level"); UI.Size(lp, -1, 140);
            UI.Place(UI.Text(lp.transform, "Account level " + lvl, 28, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold).rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -20), new Vector2(400, 36));
            UI.Place(UI.Text(lp.transform, top ? "Highest level" : into + " / " + need + " EXP", 26, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold).rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -20), new Vector2(360, 36));
            var barHolder = UI.Node("Xp", lp.transform);
            barHolder.anchorMin = new Vector2(0, 1); barHolder.anchorMax = Vector2.one; barHolder.pivot = new Vector2(0.5f, 1);
            barHolder.offsetMin = new Vector2(32, -82); barHolder.offsetMax = new Vector2(-32, -62);
            UI.Fill(Widgets.Bar(barHolder, top ? 1 : into / (float)Mathf.Max(1, need), UI.Gold, 20).transform.parent.GetComponent<RectTransform>());
            var how = UI.Text(lp.transform, "Earned by spending stamina and winning battles. Each level: +" + Game.DB.staminaPerLevel + " max stamina, and it fills up.", 22, UI.Parchment, TextAnchor.MiddleLeft);
            UI.Fill(how.rectTransform, 32, 86, 32, 20);
            how.resizeTextForBestFit = true; how.resizeTextMinSize = 16; how.resizeTextMaxSize = 22; how.verticalOverflow = VerticalWrapMode.Truncate;

            float half = Mathf.Floor((cw - 14f) / 2f);
            var quick = Widgets.Row(left, 104, 14);
            UI.Size(UI.Button(quick, "Copy player ID", () => { GUIUtility.systemCopyBuffer = Account.PlayerId; GameRoot.I.Toast("Player ID " + Account.PlayerId + " copied"); }, BtnStyle.Dark, 30), half, 104);
            // (owner, 21 Dec: no Home companion button here; it is chosen on Home)
            UI.Size(UI.Button(quick, "Weaver's Codex", TutorialCoach.ShowCodex, BtnStyle.Gold, 30), half, 104);
            UI.Size(UI.Button(left, "Titles  ·  " + Game.Save.title + "  ›", PickTitle, BtnStyle.Dark, 30), -1, 104);

            var right = UI.Panel(row);
            UI.Size(right, 520, High);
            UI.VLayout(right, 7, 28);
            Customize(right.transform);
        }

        /// <summary>A dark box with the small carved rim, for things that sit beside a large panel.</summary>
        static Image Box(Transform parent, string name)
        {
            var b = UI.Image(parent, new Color(0.075f, 0.055f, 0.042f, 0.95f), UI.RoundedSmall, name);
            UI.Trim(b, UI.SandstoneDark);
            return b;
        }

        void PickTitle()
        {
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Titles");
            var holder = UI.Node("Titles", m); UI.Size(holder, -1, 620);
            var content = UI.Scroll(holder, 10, 4);
            var titles = Account.Titles();
            var grid = Widgets.GridCols(content, new Vector2(676, 124), titles.Count, 2, 14);
            UI.AddScrollBar(content);
            foreach (var t in titles)
            {
                var ti = t;
                bool on = Game.Save.title == t.name;
                var tc = UI.Image(grid, on ? new Color32(70, 48, 20, 250) : t.unlocked ? new Color32(37, 30, 26, 250) : new Color32(16, 12, 14, 235), UI.RoundedSmall, "Title");
                UI.Trim(tc, on ? Color.white : UI.SandstoneDark);
                var tn = UI.Text(tc.transform, t.name, 30, t.unlocked ? UI.Gold : UI.Mute, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Fill(tn.rectTransform, 30, 18, on ? 160 : 30, 62);
                if (on) UI.Fill(UI.Text(tc.transform, "Equipped", 22, UI.Green, TextAnchor.MiddleRight, false, FontStyle.Bold).rectTransform, 400, 18, 30, 62);
                var tw = UI.Text(tc.transform, t.unlocked ? t.how : "Locked: " + t.how, 22, UI.Parchment, TextAnchor.MiddleLeft);
                UI.Fill(tw.rectTransform, 30, 62, 30, 18);
                tw.resizeTextForBestFit = true; tw.resizeTextMinSize = 16; tw.resizeTextMaxSize = 22; tw.verticalOverflow = VerticalWrapMode.Truncate;
                if (t.unlocked && !on) UI.Click(tc, () => { Game.Save.title = ti.name; Picked(); });
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 100);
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
            UI.TrimToFront(card);   // the gold rim over the picture
            int fi = Mathf.Clamp(s.frame, 0, Account.FrameColors.Length - 1);
            AvatarFrame(card.transform, new Vector2(40, -40), 200, fi, Account.AvatarHero());

            var nm = UI.Text(card.transform, s.playerName, 50, accent, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(nm, 3);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -36), new Vector2(444, 62));
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 28; nm.resizeTextMaxSize = 50; nm.verticalOverflow = VerticalWrapMode.Truncate;
            var rn = UI.Button(card.transform, "Rename", Rename, BtnStyle.Dark, 30);
            UI.Place(rn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-34, -34), new Vector2(200, 112));
            var tl = UI.Text(card.transform, "<i>" + s.title + "</i>", 28, UI.Ink, TextAnchor.UpperLeft, true);
            UI.Shadow(tl, 2);
            UI.Place(tl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -100), new Vector2(444, 38));
            string meta = "Lv " + Account.Level + "   ·   ID " + Account.PlayerId;
            if (s.showBirthday && !string.IsNullOrEmpty(s.birthday)) meta += "   ·   Birthday " + BirthdayText(s.birthday);
            var mt = UI.Text(card.transform, meta, 21, new Color32(220, 210, 235, 255), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Shadow(mt, 2);
            UI.Place(mt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -142), new Vector2(444, 30));
            mt.resizeTextForBestFit = true; mt.resizeTextMinSize = 16; mt.resizeTextMaxSize = 21; mt.verticalOverflow = VerticalWrapMode.Truncate;
            var sigBox = UI.Image(card.transform, new Color(0.03f, 0.02f, 0.015f, 0.6f), UI.White, "Signature");
            UI.Place(sigBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -180), new Vector2(656, 62));
            UI.Click(sigBox, WriteSignature);
            var sig = UI.Text(sigBox.transform, string.IsNullOrEmpty(s.signature) ? "<color=#d8c8ac>Tap to write a signature</color>" : "“" + s.signature + "”", 22, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Italic);
            UI.Fill(sig.rectTransform, 16, 4, 16, 4);

            if (s.showRecords)
            {
                var rec = UI.Node("Records", card.transform);
                UI.Place(rec, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -258), new Vector2(888, 88));
                UI.HLayout(rec, 12);
                int owned, heroes; HeroCount(out owned, out heroes);
                Stat(rec, "Heroes", owned + "/" + heroes);
                Stat(rec, "Battles won", s.battlesWon.ToString("N0"));
                Stat(rec, "Story", s.cleared.Count + "/" + Game.DB.stages.Count);
                Stat(rec, "Tower best", Account.BestTowerFloor().ToString());
                Stat(rec, "Power", Game.TeamPower().ToString("N0"));
            }

            if (s.showFavorites)
            {
                var favs = UI.Node("Favorites", card.transform);
                UI.Place(favs, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -356), new Vector2(888, 220));
                UI.HLayout(favs, 12);
                while (s.favorites.Count < 5) s.favorites.Add("");
                for (int i = 0; i < 5; i++)
                {
                    int idx = i;
                    var c = string.IsNullOrEmpty(s.favorites[i]) ? null : Game.DB.Character(s.favorites[i]);
                    var h = c != null ? Game.Owned(c.id) : null;
                    var cell = UI.Node("Fav" + i, favs);
                    UI.Size(cell, 168, 220);
                    var fr = UI.Image(cell, c != null ? UI.RarityColor(c.rarity) : new Color(1, 1, 1, 0.12f), UI.Rounded, "Frame");
                    UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(168, 188));
                    if (c != null && h != null)
                    {
                        var pb = Widgets.PortraitBox(fr.transform, c.GetPortrait(h.costume), c.GetTint(h.costume));
                        UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                        var ei = UI.ElementIcon(fr.transform, c.element, 30);
                        UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(30, 30));
                        var lv = UI.Text(fr.transform, "Lv " + h.level, 18, Color.white, TextAnchor.LowerRight, false, FontStyle.Bold);
                        UI.Shadow(lv, 2);
                        UI.Fill(lv.rectTransform, 6, 6, 8, 4);
                        var n = UI.Text(cell, c.ShortName, 23, UI.Ink, TextAnchor.LowerCenter, false, FontStyle.Bold);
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

        /// <summary>One number on the card: large, with what it counts under it.</summary>
        static void Stat(Transform row, string what, string value)
        {
            var b = Box(row, "Stat"); UI.Size(b, 168, 88);
            var v = UI.Text(b.transform, value, 27, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(v.rectTransform, 14, 12, 14, 40);
            v.resizeTextForBestFit = true; v.resizeTextMinSize = 16; v.resizeTextMaxSize = 27; v.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Fill(UI.Text(b.transform, what, 21, UI.Ink, TextAnchor.MiddleCenter).rectTransform, 10, 46, 10, 12);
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
            if (c != null) Widgets.FrameFace(UI.Image(mask.transform, Color.white, null, "Avatar"), c, size - 24f);   // the whole head shows (Kyle, 29 Dec)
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

        /// <summary>How the card looks: a button for each choice, and its own window with big swatches (27 Dec: they were all on
        /// this panel at once, 3 mm each).</summary>
        void Customize(Transform p)
        {
            var s = Game.Save;
            var h = UI.Text(p, "Customize", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h, -1, 46);
            var av = Account.AvatarHero();
            Choice(p, "Avatar", av != null ? av.ShortName : "None", () => PickHero("Choose your avatar", c => { Game.Save.avatar = c.id; Game.Commit(); }));
            Choice(p, "Frame", Account.FrameNames[Mathf.Clamp(s.frame, 0, Account.FrameNames.Length - 1)], PickFrame);
            Choice(p, "Background", "", PickCardBackground);
            Choice(p, "Accent colour", "", PickAccent, Account.AccentColors[Mathf.Clamp(s.accent, 0, Account.AccentColors.Length - 1)]);
            Choice(p, "Birthday", string.IsNullOrEmpty(s.birthday) ? "Not set" : BirthdayText(s.birthday), PickBirthday);
            var t = UI.Text(p, "Show on my card", 26, UI.GoldLight, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Size(t, -1, 40);
            var tg = Widgets.Row(p, 132, 8);
            Toggle(tg, "Birthday", s.showBirthday, v => Game.Save.showBirthday = v);
            Toggle(tg, "Records", s.showRecords, v => Game.Save.showRecords = v);
            Toggle(tg, "Heroes", s.showFavorites, v => Game.Save.showFavorites = v);
        }

        /// <summary>One choice: its name on the left, what's picked on the right.</summary>
        static void Choice(Transform p, string label, string now, Action open, Color? dot = null)
        {
            var b = UI.Button(p, label, open, BtnStyle.Dark, 28);
            UI.Size(b, -1, 108);
            var t = b.GetComponentInChildren<Text>(true);
            t.alignment = TextAnchor.MiddleLeft; UI.Fill(t.rectTransform, 30, 4, 200, 4);
            var v = UI.Text(b.transform, (now.Length > 0 ? now + "  " : "") + "›", 24, UI.GoldLight, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(v.rectTransform, 230, 4, 28, 4);
            if (!dot.HasValue) return;
            var d = UI.Image(b.transform, dot.Value, UI.Circle, "Dot"); d.raycastTarget = false;
            UI.Place(d.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(38, 38));
        }

        void Toggle(Transform row, string label, bool on, Action<bool> set)
        {
            var b = Box(row, "Toggle_" + label);
            UI.Size(b, 149, 132);
            var t = UI.Text(b.transform, label, 23, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 8, 20, 8, 78);
            var sw = UI.Image(b.transform, on ? (Color)UI.Green : new Color(0.3f, 0.26f, 0.23f, 1f), UI.Circle, "Left"); sw.raycastTarget = false;
            UI.Place(sw.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-20, 24), new Vector2(44, 44));
            var sr = UI.Image(b.transform, sw.color, UI.Circle, "Right"); sr.raycastTarget = false;
            UI.Place(sr.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(20, 24), new Vector2(44, 44));
            var mid = UI.Image(b.transform, sw.color, UI.White, "Middle"); mid.raycastTarget = false;
            UI.Place(mid.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(40, 44));
            var knob = UI.Image(b.transform, on ? Color.white : new Color(0.75f, 0.7f, 0.64f, 1f), UI.Circle, "Knob"); knob.raycastTarget = false;
            UI.Place(knob.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(on ? 20 : -20, 28), new Vector2(36, 36));
            UI.Click(b, () => { set(!on); Game.Commit(); Rebuild(); });
        }

        void PickFrame()
        {
            var m = GameRoot.I.Modal(1240);
            GameRoot.ModalTitle(m, "Avatar frame");
            var grid = Widgets.GridCols(m, new Vector2(270, 190), Account.FrameColors.Length, 4, 20);
            for (int i = 0; i < Account.FrameColors.Length; i++)
            {
                int k = i; string how;
                bool ok = Account.FrameUnlocked(i, out how);
                var cell = UI.Image(grid, new Color(0, 0, 0, 0.35f), UI.Rounded, "Frame" + i);
                if (Game.Save.frame == i) UI.Outline(cell, UI.Gold, 4);
                var sw = UI.Image(cell.transform, ok ? Account.FrameColors[i] : new Color(0.46f, 0.38f, 0.32f, 1f), i >= 5 ? UI.Star : UI.Circle, "Swatch"); sw.raycastTarget = false;
                UI.Place(sw.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(104, 104));
                var t = UI.Text(cell.transform, Account.FrameNames[Mathf.Min(i, Account.FrameNames.Length - 1)] + (ok ? "" : "\n<size=20>Locked</size>"), 24, ok ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform, 6, 120, 6, 6);
                UI.Click(cell, () => { if (!ok) { GameRoot.I.Toast("Locked: " + how); return; } Game.Save.frame = k; Picked(); });
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 100);
        }

        void PickCardBackground()
        {
            var keys = new List<string> { "keyart" };
            foreach (var b in Game.DB.backgrounds) if (b != null && b.sprite != null) keys.Add(b.key);
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Card background");
            var holder = UI.Node("Backgrounds", m); UI.Size(holder, -1, 600);
            var content = UI.Scroll(holder, 10, 4);
            var grid = Widgets.GridOf(content, new Vector2(340, 191), keys.Count, 1410);
            foreach (var k in keys)
            {
                string kk = k;
                var th = Widgets.PortraitBox(grid, k == "keyart" ? Game.DB.keyArt : Game.DB.Background(k), Color.white, "Bg_" + k);
                if (Game.Save.cardBg == k) UI.Outline(th, UI.Gold, 5);
                UI.Click(th, () => { Game.Save.cardBg = kk; Picked(); });
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 100);
        }

        void PickAccent()
        {
            var m = GameRoot.I.Modal(1000);
            GameRoot.ModalTitle(m, "Accent colour");
            var grid = Widgets.GridCols(m, new Vector2(210, 130), Account.AccentColors.Length, 4, 20);
            for (int i = 0; i < Account.AccentColors.Length; i++)
            {
                int k = i;
                var sw = UI.Image(grid, Account.AccentColors[i], UI.Rounded, "Accent" + i);
                if (Game.Save.accent == i) UI.Outline(sw, Color.white, 5);
                UI.Click(sw, () => { Game.Save.accent = k; Picked(); });
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 100);
        }

        void WriteSignature()
        {
            var m = GameRoot.I.Modal(1000);
            GameRoot.ModalTitle(m, "Your signature");
            var field = TextField(m, Game.Save.signature, "Say something...", 60);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Save", () => { Game.Save.signature = field.text.Trim(); Picked(); }, BtnStyle.Gold, 28), 240, 100);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 100);
        }

        void PickBirthday()
        {
            int bm = 1, bd = 1;
            var parts = (Game.Save.birthday ?? "").Split('-');
            if (parts.Length == 2) { int.TryParse(parts[0], out bm); int.TryParse(parts[1], out bd); if (bm < 1) bm = 1; if (bd < 1) bd = 1; }
            int[] days = { 31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Your birthday");
            Text shown = null;
            Action<int, int> move = (dm, dd) =>
            {
                bm = (bm + dm + 11) % 12 + 1; bd += dd;
                if (bd < 1) bd = days[bm - 1]; else if (bd > days[bm - 1]) bd = dd > 0 ? 1 : days[bm - 1];
                shown.text = BirthdayText(bm.ToString("00") + "-" + bd.ToString("00"));
            };
            shown = UI.Text(m, "", 56, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Size(shown, -1, 80);
            foreach (bool month in new[] { true, false })
            {
                bool mo = month;
                var row = Widgets.Row(m, 110, 18); row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                UI.Size(UI.Button(row, "‹", () => move(mo ? -1 : 0, mo ? 0 : -1), BtnStyle.Dark, 44), 150, 110);
                UI.Size(UI.Text(row, mo ? "Month" : "Day", 32, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold), 220, 110);
                UI.Size(UI.Button(row, "›", () => move(mo ? 1 : 0, mo ? 0 : 1), BtnStyle.Dark, 44), 150, 110);
            }
            move(0, 0);
            var ends = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(ends, "Save", () => { Game.Save.birthday = bm.ToString("00") + "-" + bd.ToString("00"); Picked(); }, BtnStyle.Gold, 28), 200, 100);
            UI.Size(UI.Button(ends, "Clear", () => { Game.Save.birthday = ""; Picked(); }, BtnStyle.Dark, 28), 200, 100);
            UI.Size(UI.Button(ends, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 200, 100);
        }

        void Picked() { Game.Commit(); GameRoot.I.CloseModal(); Rebuild(); }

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
            if (k == ShopItemKind.XpTonic) { var atole = Farm.Art("dish_atole"); if (atole != null) return atole; }   // not the old potion bottle (Kyle, 29 Dec)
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
            var sub = Widgets.Row(content, 100, 10);
            for (int i = 0; i < InvTabs.Length; i++)
            {
                int k = i;
                string label = InvTabs[i] + (i == 1 ? "  (" + s.weapons.Count + ")" : i == 2 ? "  (" + s.relics.Count + ")" : "");
                UI.Size(UI.Button(sub, label, () => { invTab = k; Rebuild(); }, i == invTab ? BtnStyle.Gold : BtnStyle.Dark, 28), 270, 100);
            }
            if (invTab == 1)
            {
                UI.Size(UI.Node("Gap", sub), Mathf.Max(10f, Inner - 270f * 3f - 340f - 40f), 10);
                UI.Size(UI.Button(sub, "Forge weapons ›", () => { SummonScreen.OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }, BtnStyle.Dark, 28), 340, 100);
            }
            if (invTab == 1) { WeaponsInv(content); return; }
            if (invTab == 2) { RelicsInv(content); return; }
            var ch = UI.Node("CurrencyHead", content); UI.Size(ch, -1, 46);
            UI.Fill(UI.Text(ch, "Currencies", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold).rectTransform);
            UI.Fill(UI.Text(ch, UI.ByDevice("Hold anything for details", "Hold the mouse on anything for details"), 23, UI.Parchment, TextAnchor.MiddleRight).rectTransform);
            // events are permanent (owner, 22 Dec), so several can be open at once: each has its own currency; a small event has none
            var evs = new List<EventData>();
            foreach (var oe in Game.DB.events) if (oe != null && oe.active && !string.IsNullOrEmpty(oe.currencyName) && !oe.IsSmall && EventSys.Open(oe)) evs.Add(oe);
            var cur = Widgets.GridCols(content, new Vector2(Mathf.Floor((Inner - 42f) / 4f), 112), 6 + evs.Count, 4, 14);
            Currency(cur, UI.GemIcon != null ? UI.GemIcon : IconFor(ShopItemKind.Gems), "Aether Gems", s.gems.ToString("N0"), new Color32(122, 216, 255, 255));
            Currency(cur, UI.GoldIcon != null ? UI.GoldIcon : IconFor(ShopItemKind.Gold), "Cacao Beans", s.gold.ToString("N0"), new Color32(240, 192, 80, 255));
            Currency(cur, UI.StaminaIcon != null ? UI.StaminaIcon : IconFor(ShopItemKind.StaminaDrink), "Stamina", Account.Stamina + " / " + Account.MaxStamina, new Color32(127, 224, 122, 255));
            Currency(cur, Game.DB.fangIcon, "Fang Crystals", s.fangCrystals.ToString("N0"), new Color32(255, 120, 90, 255));
            Currency(cur, Game.DB.moonglintIcon, "Moonglints", s.moonglints.ToString("N0"), new Color32(190, 200, 255, 255));
            Currency(cur, Resources.Load<Sprite>("Rail/item_forge_rebate"), "Forge rebate", s.forgeRebate + " / " + Game.DB.gacha.forgeRebatePerTicket, new Color32(255, 160, 90, 255));
            foreach (var oe in evs) Currency(cur, oe.currencyIcon, oe.currencyName + "s", EventSys.Currency(oe).ToString("N0"), UI.Gold);

            var h2 = UI.Text(content, "Items", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(h2, -1, 46);
            var grid = Widgets.GridCols(content, new Vector2(Mathf.Floor((Inner - 28f) / 3f), 224), s.selectors4 > 0 ? 11 : 10, 3, 14);
            Item(grid, ShopItemKind.Selector, "5-Star Selector", s.selectors, "Choose any 5-star hero from the standard banner.", "Choose", ShowSelector);
            if (s.selectors4 > 0) Item(grid, ShopItemKind.Selector4, "4-Star Selector", s.selectors4, "Choose any 4-star hero from the standard banner.", "Choose", ShowSelector4);
            Item(grid, ShopItemKind.SummonTicket, "Summon Ticket", s.tickets, "Pays for one summon on any banner.", "Summon", () => GameRoot.I.Navigate(ScreenId.Summon));
            Item(grid, ShopItemKind.StaminaDrink, "Stamina Drink", s.staminaDrinks, "Restores " + (Game.DB.shop != null ? Game.DB.shop.staminaDrink : 60) + " stamina.", "Drink", () => { if (Account.UseDrink()) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast("Stamina restored"); Rebuild(); } });
            Item(grid, ShopItemKind.XpTonic, "Dishes", FarmUI.DishCount(), "Cooked at the Chinampa Fields: EXP and bond for one hero.", "Feed", () => PickHero("Feed a dish to", c => FarmUI.Feed(Game.Owned(c.id), Rebuild)));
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

        /// <summary>The weapons, copies as one card with their number. The long words are in the pop-up (hold a card).</summary>
        void WeaponsInv(RectTransform content)
        {
            var s = Game.Save;
            if (s.weapons.Count == 0) { var e = UI.Text(content, "No weapons yet. Forge them with Fang Crystals from the daily " + LoginUI.Title.ToLowerInvariant() + ".", 26, UI.Parchment); UI.Size(e, -1, 70); return; }
            var list = new List<WeaponItem>(); var copies = new Dictionary<string, int>();
            foreach (var w in s.weapons)
            {
                if (Weapons.Data(w) == null) continue;
                // one a hero holds keeps a card of its own; the spare ones of one kind and rank share one
                string key = Weapons.EquippedBy(w.uid) != null ? w.uid : w.id + "+" + w.asc;
                int n; copies.TryGetValue(key, out n);
                copies[key] = n + 1;
                if (n == 0) list.Add(w);
            }
            list.Sort((a, b) =>
            {
                int ra = Weapons.Data(a).rarity, rb = Weapons.Data(b).rarity;
                return ra != rb ? rb.CompareTo(ra) : a.asc != b.asc ? b.asc.CompareTo(a.asc) : string.CompareOrdinal(a.id + a.uid, b.id + b.uid);
            });
            var grid = Widgets.GridOf(content, new Vector2(Half, 196), list.Count, Inner);
            foreach (var w in list)
            {
                var d = Weapons.Data(w);
                var by = Weapons.EquippedBy(w.uid);
                var bc = by != null ? Game.DB.Character(by.id) : null;
                int many = copies[bc != null ? w.uid : w.id + "+" + w.asc];
                var row = Box(grid, "Weapon_" + w.id);
                var glow = UI.Image(row.transform, new Color(1f, 0.8f, 0.35f, 0.28f), UI.Soft, "Glow"); glow.raycastTarget = false;
                UI.Place(glow.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(170, 170));
                var ic = UI.Image(row.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(32, 0), new Vector2(132, 132));
                if (many > 1)
                {
                    var tag = UI.Image(row.transform, new Color32(178, 38, 44, 255), UI.Pill, "Copies"); tag.raycastTarget = false;
                    UI.Place(tag.rectTransform, Vector2.zero, Vector2.zero, new Vector2(118, 26), new Vector2(62, 40));
                    UI.Fill(UI.Text(tag.transform, "×" + many, 25, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold).rectTransform);
                }
                const float L = 190f, R = 158f;
                var nm = UI.Text(row.transform, d.displayName + (w.asc > 0 ? "  <color=#ffffff>+" + w.asc + "</color>" : ""), 28, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                OneLine(nm, 18, L, 26, R, 38);
                var st = UI.Stars(row.transform, d.rarity, 24);
                UI.Place((RectTransform)st.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(L, -68), new Vector2(d.rarity * 25f, 26));
                OneLine(UI.Text(row.transform, "ATK +" + d.Atk(w.asc), 27, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold), 18, L, 98, R, 34);
                var parts = new List<string>();
                foreach (var m in d.mods) parts.Add(ModInfo.Text(m.kind, m.value * d.Scale(w.asc)));
                OneLine(UI.Text(row.transform, string.Join("  ·  ", parts.ToArray()), 24, UI.Ink, TextAnchor.MiddleLeft), 15, L, 134, R, 36);
                // whose it is: the hero wearing it, else the one it was made for, else its class
                var who = bc != null ? bc : d.IsSignature ? d.signatureOwner : null;
                if (who != null)
                {
                    var face = Widgets.RoundFace(row.transform, who, 104);
                    UI.Place(face, new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-88, -26), new Vector2(104, 104));
                }
                else
                {
                    var ci = UI.PersonalityIcon(row.transform, ClassInfo.Archetype(d.forClass), 96); ci.raycastTarget = false;
                    UI.Place(ci.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-88, -30), new Vector2(96, 96));
                }
                var wn = UI.Text(row.transform, bc != null ? "Equipped" : who != null ? who.ShortName : d.anyClass ? "Any class" : ClassInfo.Name(d.forClass), 23, bc != null ? UI.Green : UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Place(wn.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-88, -134), new Vector2(136, 34));
                var wi = w;
                UI.Hold(row, () => GameRoot.I.Info(d.displayName, d.icon, Color.white,
                    HeroDetailScreen.WeaponLine(d, wi.asc) +
                    (!string.IsNullOrEmpty(d.description) ? "\n\n" + d.description : "") +
                    (!string.IsNullOrEmpty(d.bestFor) ? "\n\n<color=#e3b341><b>Best for</b></color>\n" + d.bestFor : "") +
                    "\n\n<color=#e3b341><b>How it works</b></color>\nEquip it from the Weapon dropdown on a hero's Stats tab. " + (d.anyClass ? "Any class can wield it." : "Any " + ClassInfo.Name(d.forClass) + " (and any Specialist) can wield it." + (d.IsSignature ? " It's " + d.signatureOwner.ShortName + "'s signature weapon." : "")) + " Forge duplicates into it in the Armory (Home) to raise it to +" + WeaponData.MaxAscension + ", strengthening its ATK and effects." +
                    (bc != null ? "\n\nEquipped by " + bc.ShortName + "." : "")));
            }
        }

        /// <summary>One line across a card: left, down from the top, right, height; it shrinks to fit.</summary>
        static void OneLine(Text t, int least, float l, float top, float r, float h)
        {
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0, 1);
            rt.offsetMin = new Vector2(l, -top - h); rt.offsetMax = new Vector2(-r, -top);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate;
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
                UI.Fill(t.rectTransform, 136, 6, 196, 6);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 15; t.resizeTextMaxSize = t.fontSize;
                UI.Hold(row, () => HeroInfoPopups.ShowRelic(x));   // type, level and each effect (relics overhaul)
                if (by == null)
                {
                    var b = UI.Button(row.transform, "Salvage", () =>
                    {
                        int e = Relics.Salvage(x);   // melts into Forge Embers now (was gold)
                        if (e > 0) { GameRoot.I.Toast("+" + e + " Forge Embers"); AudioManager.I.Sfx("coin"); Rebuild(); }
                    }, BtnStyle.Dark, 26);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(170, 100));
                }
            }
        }

        static void Currency(Transform row, Sprite icon, string name, string value, Color c)
        {
            var p = Box(row, "Currency");
            if (icon != null) { var ic = UI.Image(p.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(72, 72)); }
            else { var d = UI.Image(p.transform, c, UI.Diamond, "Icon"); UI.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(46, 46)); }
            var v = UI.Text(p.transform, value, 31, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(v.rectTransform, 112, 16, 20, 52);
            v.resizeTextForBestFit = true; v.resizeTextMinSize = 18; v.resizeTextMaxSize = 31; v.verticalOverflow = VerticalWrapMode.Truncate;
            var t = UI.Text(p.transform, name, 23, UI.Parchment, TextAnchor.MiddleLeft);
            UI.Fill(t.rectTransform, 112, 58, 16, 18);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 23; t.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Hold(p, () => ItemInfo.ShowCurrency(name, icon, value));
        }

        void Item(Transform grid, ShopItemKind kind, string name, int count, string desc, string verb, Action use)
        {
            var card = Box(grid, "Item_" + kind);
            if ((kind == ShopItemKind.Selector || kind == ShopItemKind.Selector4) && count > 0) UI.Trim(card, Color.white);
            UI.Hold(card, () => ItemInfo.Show(kind, count));
            var icon = IconFor(kind);
            if (icon != null)
            {
                var ic = UI.Image(card.transform, count > 0 ? Color.white : new Color(0.6f, 0.58f, 0.56f, 1f), icon, "Icon");
                ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -24), new Vector2(100, 100));
            }
            var nm = UI.Text(card.transform, name, 29, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 142, 20, 24, 168);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 20; nm.resizeTextMaxSize = 29; nm.verticalOverflow = VerticalWrapMode.Truncate;
            var d = UI.Text(card.transform, desc, 21, UI.Parchment, TextAnchor.UpperLeft);
            UI.Fill(d.rectTransform, 142, 56, 24, 118);
            d.resizeTextForBestFit = true; d.resizeTextMinSize = 16; d.resizeTextMaxSize = 21; d.verticalOverflow = VerticalWrapMode.Truncate;
            var cnt = UI.Text(card.transform, "×" + GameRoot.Short(count), 32, count > 0 ? UI.Ink : UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(cnt.rectTransform, Vector2.zero, Vector2.zero, new Vector2(30, 40), new Vector2(150, 50));
            var b = UI.Button(card.transform, count > 0 ? verb : "Get more", () => { if (count > 0) use(); else GameRoot.I.Navigate(ScreenId.Shop); }, count > 0 ? BtnStyle.Gold : BtnStyle.Dark, 28);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 16), new Vector2(236, 100));
        }

        /// <summary>A modal grid of owned heroes. The action runs on the picked hero, then the screen refreshes.</summary>
        internal static void PickHero(string title, Action<CharacterData> act, Func<CharacterData, bool> filter = null, bool refresh = true)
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
                Widgets.HeroCard(grid, c, () => { GameRoot.I.CloseModal(); act(ch); if (refresh) GameRoot.I.RefreshScreen(); });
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

        /// <summary>Heroes you have, and heroes there are: a hero's other forms count as him (Kyle, 29 Dec: Records counted them once
        /// among yours but each on its own in the total, so it could never be full).</summary>
        static void HeroCount(out int owned, out int all)
        {
            var mine = new HashSet<string>(); var every = new HashSet<string>();
            foreach (var c in Game.DB.characters) if (c != null) every.Add(c.FormGroup);
            foreach (var h in Game.Save.heroes) { var c = Game.DB.Character(h.id); if (c != null) mine.Add(c.FormGroup); }
            owned = mine.Count; all = every.Count;
        }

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
            int owned, heroes; HeroCount(out owned, out heroes);
            int fives = fiveCards.Count, maxBond = maxCards.Count;
            int read = 0, episodes = 0;
            var cardsSeen = new HashSet<string>();   // forms share their card's stories: count each card once
            foreach (var c in db.characters) if (c != null && cardsSeen.Add(c.FormGroup)) for (int i = 0; i < c.episodes.Count; i++) { episodes++; if (s.readStories.Contains(Game.EpisodeKey(c, i))) read++; }
            Func<int, int, string> of = (n, all) => n + " / " + all;
            float half = Half, h4 = RecordsHigh(4);
            var a = Widgets.Row(content, h4, 16);
            RecordBox(a, half, h4, 1, "Collection", new List<Rec>
            {
                new Rec("Heroes collected", of(owned, heroes), owned, heroes),
                new Rec("5-star heroes", fives.ToString()),
                new Rec("Weapons owned", s.weapons.Count.ToString()),
                new Rec("Relics owned", s.relics.Count.ToString()),
            });
            RecordBox(a, half, h4, 1, "Story", new List<Rec>
            {
                new Rec("Stages cleared", of(s.cleared.Count, db.stages.Count), s.cleared.Count, db.stages.Count),
                new Rec("Hero stories read", of(read, episodes), read, episodes),
                new Rec("Heroes at max bond", maxBond.ToString()),
                new Rec("Team power", Game.TeamPower().ToString("N0")),
            });
            // every event has a line, and its game once it has been played; past four lines the panel takes the full width
            var ev = new List<Rec>();
            foreach (var e in db.events) if (e != null) ev.Add(new Rec(e.displayName, of(EventSys.ClearedCount(e), e.missions.Count), EventSys.ClearedCount(e), e.missions.Count));
            foreach (var e in db.events) if (e != null && EventSys.Save(e).bestScore > 0) ev.Add(new Rec(e.miniGameName + ", best", EventSys.Save(e).bestScore.ToString("N0")));
            var bt = new List<Rec>
            {
                new Rec("Battles won", s.battlesWon.ToString("N0")),
                new Rec("Stamina spent", s.staminaSpent.ToString("N0")),
                new Rec("Summons", s.summons.ToString("N0")),
                new Rec("Tower best", "Floor " + Account.BestTowerFloor()),
            };
            if (ev.Count <= 4)
            {
                var b = Widgets.Row(content, h4, 16);
                RecordBox(b, half, h4, 1, "Battles", bt);
                RecordBox(b, half, h4, 1, "Events and games", ev);
                return;
            }
            float full = half * 2f + 16f, h2 = RecordsHigh(2), hv = RecordsHigh((ev.Count + 1) / 2);
            RecordBox(Widgets.Row(content, h2, 16), full, h2, 2, "Battles", bt);
            RecordBox(Widgets.Row(content, hv, 16), full, hv, 2, "Events and games", ev);
        }

        /// <summary>One line of the records: its name, its number, and a bar when it counts toward a total.</summary>
        class Rec
        {
            public readonly string what, value; public readonly float share;
            public Rec(string what, string value, int n = 0, int all = 0) { this.what = what; this.value = value; share = all > 0 ? n / (float)all : -1f; }
        }

        const float RecH = 84f;
        static float RecordsHigh(int lines) { return 96f + lines * RecH + 30f; }

        static void RecordBox(Transform parent, float w, float h, int cols, string title, List<Rec> recs)
        {
            var p = UI.Panel(parent, new Color32(28, 21, 17, 244));
            UI.Size(p, w, h);
            const float In = 42f;
            UI.Place(UI.Text(p.transform, title, 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold).rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In, -34), new Vector2(w - In * 2f, 48));
            int lines = Mathf.CeilToInt(recs.Count / (float)cols);
            float cw = (w - In * 2f - (cols - 1) * 48f) / cols;
            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i]; int line = i % lines, col = i / lines;
                var box = UI.Node("Rec" + i, p.transform);
                UI.Place(box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In + col * (cw + 48f), -96f - line * RecH), new Vector2(cw, RecH));
                bool bar = r.share >= 0f;
                var l = UI.Text(box, r.what, 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Fill(l.rectTransform, 0, bar ? 10 : 0, 190, bar ? 32 : 2);
                l.resizeTextForBestFit = true; l.resizeTextMinSize = 18; l.resizeTextMaxSize = 28; l.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Fill(UI.Text(box, r.value, 30, UI.GoldLight, TextAnchor.MiddleRight, false, FontStyle.Bold).rectTransform, cw - 186f, bar ? 10 : 0, 0, bar ? 32 : 2);
                if (bar)
                {
                    var bh = UI.Node("Bar", box); UI.Fill(bh, 0, 56, 0, 12);
                    UI.Fill(Widgets.Bar(bh, r.share, UI.Gold, 16).transform.parent.GetComponent<RectTransform>());
                }
                if (line == lines - 1) continue;
                var rule = UI.Image(box, new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.28f), UI.White, "Rule"); rule.raycastTarget = false;
                rule.rectTransform.anchorMin = Vector2.zero; rule.rectTransform.anchorMax = new Vector2(1, 0); rule.rectTransform.pivot = new Vector2(0.5f, 0);
                rule.rectTransform.anchoredPosition = Vector2.zero; rule.rectTransform.sizeDelta = new Vector2(0, 2);
            }
        }

        // ---------- settings ----------

        void Settings(RectTransform content)
        {
            var row = Widgets.Row(content, 500, 16);
            var p = UI.Panel(row);
            UI.Size(p, Half, 500);
            UI.VLayout(p, 14, 40);
            UI.Size(UI.Text(p.transform, "Game", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 50);
            UI.Size(UI.Button(p.transform, "Sound, text and more", GameRoot.I.ShowSettings, BtnStyle.Dark, 28), -1, 108);
            var intro = UI.Button(p.transform, IntroLabel(), null, BtnStyle.Dark, 28);
            intro.onClick.AddListener(() => { CampaignScreen.playIntro = !CampaignScreen.playIntro; intro.GetComponentsInChildren<Text>(true)[0].text = IntroLabel(); });
            UI.Size(intro, -1, 108);
            UI.Size(UI.Button(p.transform, "Refill stamina", () => StaminaUI.ShowRefill(), BtnStyle.Dark, 28), -1, 108);

            var rp = UI.Panel(row);
            UI.Size(rp, Half, 500);
            UI.VLayout(rp, 18, 40);
            UI.Size(UI.Text(rp.transform, "Redeem a code", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 50);
            UI.Size(UI.Text(rp.transform, "Type a gift code to claim its rewards.", 25, UI.Parchment, TextAnchor.MiddleLeft), -1, 40);
            var field = TextField(rp.transform, "", "Type a code", 24);
            UI.Size(field, -1, 100);
            var rb = UI.Button(rp.transform, "Redeem", () => { string msg = Account.Redeem(field.text); GameRoot.I.Toast(msg); if (msg.StartsWith("Code redeemed")) { AudioManager.I.Sfx("coin"); field.text = ""; } }, BtnStyle.Gold, 30);
            UI.Size(rb, -1, 108);

            // set apart, so it isn't pressed by mistake (Kyle, 29 Dec)
            var gap = UI.Node("Gap", content); UI.Size(gap, -1, 60);
            var dz = UI.Node("Data", content); UI.Size(dz, -1, 108);
            var reset = UI.Button(dz, "Reset progress", () => GameRoot.I.Confirm("Reset progress?", "This erases heroes, gems, events and campaign progress on this device.", "Reset", () => { Game.Reset(); GameRoot.I.Navigate(ScreenId.Home); }, "Keep playing"), BtnStyle.Dark, 26);
            UI.Place(reset.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(360, 108));
            reset.GetComponentsInChildren<Text>(true)[0].color = new Color32(255, 154, 138, 255);
            UI.Fill(UI.Text(dz, "Erases everything on this device: heroes, gems, events and story progress.", 24, UI.Parchment, TextAnchor.MiddleLeft).rectTransform, 390, 0, 0, 0);
        }

        static string IntroLabel() { return "Stage cutscenes before battles: " + (CampaignScreen.playIntro ? "On" : "Off"); }
    }
}
