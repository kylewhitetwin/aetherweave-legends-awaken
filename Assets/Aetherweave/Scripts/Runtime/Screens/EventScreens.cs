using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Events tab (rebuilt 27 Dec 2026: "fit and organize multiple menus and the battle towers so they fit well together").
    /// On top the events: one large, the others as small cards beside it (tap one to bring it up; four or more scroll). Under
    /// them the row that is always there: the towers and the daily dungeon, as cards of one size. All of it fits a phone's
    /// screen without scrolling.
    /// </summary>
    public class EventsScreen : GameScreen
    {
        /// <summary>The event shown large, by id (the last one looked at).</summary>
        [AutoStaticsCleanup] static string shown;
        const float Gap = 18f, RowH = 252f, HeadH = 46f, SideW = 540f;

        /// <summary>The events on the tab: running ones that are open first (limited ones before story events), then those still waiting for a stage.</summary>
        public static List<EventData> Listed()
        {
            var l = new List<EventData>();
            foreach (var e in Game.DB.events) if (e != null && e.active && e.DaysLeft != 0) l.Add(e);
            var order = new List<EventData>(l);
            l.Sort((x, y) => { int d = Rank(x).CompareTo(Rank(y)); return d != 0 ? d : order.IndexOf(x).CompareTo(order.IndexOf(y)); });
            return l;
        }
        static int Rank(EventData e) { return !EventSys.Open(e) ? 2 : e.DaysLeft > 0 ? 0 : 1; }

        public override void Build()
        {
            var page = UI.Fill(UI.Node("Page", root), 36, 20, 36, 22);
            var events = Listed();
            const float under = 88f;   // the column on the right starts below the currencies; the large card stands beside them, full height
            var row = UI.Node("Events", page);
            UI.Fill(row, 0, events.Count > 1 ? 0 : under, 0, RowH + HeadH + Gap);
            if (events.Count == 0)
            {
                var none = UI.Panel(row, new Color32(25, 20, 17, 235));
                UI.Fill(none.rectTransform);
                UI.Fill(UI.Text(none.transform, "No events are running right now.\nThe towers and the Depths below never close.", 30, UI.Mute, TextAnchor.MiddleCenter).rectTransform);
            }
            else
            {
                var main = events.Find(e => e.id == shown) ?? events[0];
                bool side = events.Count > 1;
                var big = UI.Node("Main", row);
                UI.Fill(big, 0, 0, side ? SideW + Gap : 0, 0);
                BigCard(big, main);
                if (side)
                {
                    var col = UI.Node("Others", row);
                    col.anchorMin = new Vector2(1, 0); col.anchorMax = Vector2.one; col.pivot = new Vector2(1, 0.5f);
                    col.offsetMin = new Vector2(-SideW, 0); col.offsetMax = new Vector2(0, -under);
                    var list = UI.Scroll(col, 14, 0);
                    foreach (var e in events) if (e != main) SmallCard(list, e);
                }
            }

            var head = UI.Text(page, "Always open", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(head.rectTransform, Vector2.zero, Vector2.zero, new Vector2(4, RowH + 4), new Vector2(700, HeadH - 6));
            var always = UI.Node("AlwaysOpen", page);
            always.anchorMin = Vector2.zero; always.anchorMax = new Vector2(1, 0); always.pivot = new Vector2(0.5f, 0);
            always.sizeDelta = new Vector2(0, RowH); always.anchoredPosition = Vector2.zero;
            var towers = new List<TowerData>();
            foreach (var t in Game.DB.towers) if (t != null && t.active) towers.Add(t);
            var dg = DungeonSys.Dungeon;
            int n = towers.Count + (dg != null ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                var slot = UI.Node("Slot" + i, always);   // equal shares of the row
                slot.anchorMin = new Vector2(i / (float)n, 0); slot.anchorMax = new Vector2((i + 1) / (float)n, 1);
                slot.offsetMin = new Vector2(i == 0 ? 0 : Gap / 2f, 0); slot.offsetMax = new Vector2(i == n - 1 ? 0 : -Gap / 2f, 0);
                if (i < towers.Count) TowerCard(slot, towers[i]); else DungeonCard(slot, dg);
            }
        }

        /// <summary>The frame every card here shares: a picture that fills it, darkened for the words.</summary>
        static Image Card(RectTransform parent, string name, Sprite art, Color line, float shade)
        {
            var card = UI.Image(parent, new Color32(25, 20, 17, 255), UI.Rounded, name);
            UI.Fill(card.rectTransform);
            UI.Outline(card, line, 3);
            card.gameObject.AddComponent<Mask>();
            if (art != null)
            {
                var bg = UI.Image(card.transform, Color.white, art, "Bg");
                UI.Fill(bg.rectTransform);
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.rect.height > 0 ? art.rect.width / art.rect.height : 16f / 9f;
            }
            UI.Fill(UI.Image(card.transform, new Color(0.04f, 0.032f, 0.027f, shade), UI.White, "Shade").rectTransform);
            return card;
        }

        static string Kind(EventData e) { return e.DaysLeft > 0 ? "LIMITED EVENT  ·  " + e.DaysLeft + (e.DaysLeft == 1 ? " day left" : " days left") : "STORY EVENT"; }

        static string Progress(EventData e)
        {
            int all, done = EventGoals.Done(e, out all);
            if (e.IsSmall) return "Scenes " + EventSys.ClearedCount(e) + " / " + e.missions.Count + "   ·   " + e.miniGameName + (e.HasLevels ? " " + Mathf.Min(3, EventSys.Save(e).miniLevel) + " / 3" : " best " + EventSys.Save(e).bestScore);
            return "Missions " + EventSys.ClearedCount(e) + " / " + e.missions.Count + (all > 0 ? "   ·   Goals " + done + " / " + all : "") + "   ·   " + EventSys.Currency(e).ToString("N0") + " " + e.CurrencyNames + "";
        }

        static void Enter(EventData e, int tab) { EventScreen.StartTab = tab; GameRoot.I.Navigate(ScreenId.Event, e); }

        static void BigCard(RectTransform parent, EventData e)
        {
            bool open = EventSys.Open(e);
            var card = Card(parent, "Event_" + e.id, e.background, UI.Gold, open ? 0.12f : 0.55f);
            var shade = UI.Image(card.transform, new Color(0.057f, 0.047f, 0.04f, 0.9f), UI.Soft, "TextShade");
            UI.Place(shade.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(180, 0), new Vector2(1900, 1300));
            if (e.featuredHero != null)
            {
                var art = UI.FadedArt(card.transform, e.featuredHero.portrait, open ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f));
                UI.Place(art.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, -30), new Vector2(600, 600));
            }
            var col = UI.Node("Text", card.transform);
            UI.Place(col, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(820, 460));
            UI.VLayout(col, 10, 0, TextAnchor.MiddleLeft);
            UI.Size(UI.Text(col, Kind(e), 22, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 30);
            var t = UI.Text(col, e.displayName, 60, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Shadow(t, 3); UI.Size(t, -1, 78);
            UI.Size(UI.Text(col, e.subtitle, 28, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Italic), -1, 38);
            UI.Size(UI.Text(col, open || !string.IsNullOrEmpty(e.startDate) ? e.description : "This story continues from the campaign. Win stage " + e.needStage + " to open it.", 24, UI.Parchment, TextAnchor.UpperLeft), -1, 128);
            if (open)
            {
                UI.Size(UI.Text(col, Progress(e), 23, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 36);
                var btns = Widgets.Row(col, 100, 14);
                UI.Size(UI.Button(btns, "Enter", () => Enter(e, 0), BtnStyle.Gold, 34), 270, 100);
                if (e.HasStore) UI.Size(UI.Button(btns, "Store", () => Enter(e, 1), BtnStyle.Dark, 30), 210, 100);
                if (BannerFor(e)) UI.Size(UI.Button(btns, "Summon", () => GameRoot.I.Navigate(ScreenId.Summon), BtnStyle.Dark, 30), 240, 100);
                UI.Click(card, () => Enter(e, 0));
            }
            else
            {
                UI.Size(UI.Text(col, EventSys.Opens(e), 28, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 40);
                UI.Click(card, () => GameRoot.I.Toast(EventSys.Opens(e)));
            }
            Unlocks.Cover(card.rectTransform, Feature.Events);
        }

        /// <summary>Whether a banner for the event's own hero is open now (the button used to stay after it ended).</summary>
        static bool BannerFor(EventData e)
        {
            if (e.featuredHero == null || Game.DB.gacha == null) return false;
            foreach (var b in Game.DB.gacha.OpenBanners()) if (b != null && b.featured5 == e.featuredHero) return true;
            return false;
        }

        static void SmallCard(Transform list, EventData e)
        {
            bool open = EventSys.Open(e);
            var slot = UI.Node("Small_" + e.id, list);
            UI.Size(slot, -1, 148);   // three fit beside the large card on a phone
            var card = Card(slot, "Card", e.background, UI.Line, open ? 0.5f : 0.72f);
            if (e.featuredHero != null)
            {
                var art = UI.FadedArt(card.transform, e.featuredHero.portrait, open ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f));
                UI.Place(art.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, -20), new Vector2(178, 178));
            }
            UI.Fill(UI.Text(card.transform, Kind(e), 18, UI.GoldLight, TextAnchor.UpperLeft, false, FontStyle.Bold).rectTransform, 22, 14, 180, 100);
            var t = UI.Text(card.transform, e.displayName, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Shadow(t, 2);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = 32;
            UI.Fill(t.rectTransform, 22, 38, 176, 44);
            UI.Fill(UI.Text(card.transform, open ? (e.IsSmall ? "Scenes " : "Missions ") + EventSys.ClearedCount(e) + " / " + e.missions.Count : EventSys.Opens(e), 21, UI.Ink, TextAnchor.LowerLeft).rectTransform, 22, 100, 180, 14);
            UI.Click(card, () => { shown = e.id; AudioManager.I.Sfx("click"); GameRoot.I.RefreshScreen(); });
        }

        /// <summary>The words of an "Always open" card: name, one line, how far, and its button.</summary>
        static void AlwaysCard(Image card, string name, string line, string status, float share, Color accent, string button, Action go)
        {
            var t = UI.Text(card.transform, name, 34, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(t, 3);
            UI.Fill(t.rectTransform, 24, 16, 20, 170);
            UI.Fill(UI.Text(card.transform, line, 21, UI.Parchment, TextAnchor.UpperLeft).rectTransform, 24, 66, 20, 122);
            UI.Fill(UI.Text(card.transform, status, 24, UI.Ink, TextAnchor.LowerLeft, false, FontStyle.Bold).rectTransform, 24, 160, 236, 40);
            var holder = UI.Node("Bar", card.transform);
            holder.anchorMin = Vector2.zero; holder.anchorMax = new Vector2(1, 0); holder.pivot = Vector2.zero;
            holder.offsetMin = new Vector2(24, 18); holder.offsetMax = new Vector2(-236, 28);
            UI.Fill(Widgets.Bar(holder, share, accent, 10).transform.parent.GetComponent<RectTransform>());
            var b = UI.Button(card.transform, button, () => go(), BtnStyle.Gold, 30);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 16), new Vector2(204, 100));
            UI.Click(card, () => go());
        }

        static void TowerCard(RectTransform slot, TowerData t)
        {
            int cleared = TowerSys.Cleared(t), all = t.floors.Count;
            var card = Card(slot, "Tower_" + t.id, t.background, t.accent, 0.6f);
            AlwaysCard(card, t.displayName, t.subtitle, "Floor " + cleared + " / " + all, all > 0 ? cleared / (float)all : 0f, t.accent,
                all > 0 && cleared >= all ? "Done" : "Climb", () => GameRoot.I.Navigate(ScreenId.Tower, t));
            Unlocks.Cover(card.rectTransform, t.id == "prism" ? Feature.Prism : Feature.Towers);
        }

        static void DungeonCard(RectTransform slot, DungeonData d)
        {
            var st = DungeonSys.State; int all = d.floors.Count;
            var card = Card(slot, "Dungeon_" + d.id, d.background, d.accent, 0.6f);
            AlwaysCard(card, d.displayName, d.subtitle, !st.started ? "Today's run is ready" : st.finished ? "Done today  ·  " + st.cleared + " / " + all : "Floor " + (st.cleared + 1) + " / " + all,
                all > 0 ? st.cleared / (float)all : 0f, d.accent, st.finished ? "View" : st.started ? "Continue" : "Enter", () => GameRoot.I.Navigate(ScreenId.Dungeon));
            Unlocks.Cover(card.rectTransform, Feature.Depths);
        }
    }

    /// <summary>One event: Event Story, Event Store and the mini-game.</summary>
    public partial class EventScreen : GameScreen
    {
        [AutoStaticsCleanup] public static int StartTab;
        readonly EventData e;
        int tab;
        static readonly string[] Tabs = { "Story", "Store", "Mini-game" };
        static readonly string[] TabIcons = { "ev_story", "ev_store", "ev_minigame" };

        public EventScreen(EventData e) { this.e = e; tab = HasTab(StartTab) ? StartTab : 0; }
        /// <summary>A small event may have no store or no game: those tabs aren't shown.</summary>
        bool HasTab(int i) { return e == null || i == 0 || (i == 1 ? e.HasStore : e.HasGame); }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        public override void Build()
        {
            if (!EventSys.Open(e)) { GameRoot.I.Navigate(ScreenId.Events); return; }
            UI.Cover(root, e.background, new Color(0.55f, 0.5f, 0.55f, 1f));
            var dim = UI.Image(root, new Color(0.032f, 0.027f, 0.023f, 0.45f), UI.White, "Dim");
            UI.Fill(dim.rectTransform);
            BuildHeader();
            if (e.IsSmall) { SmallPage(); return; }
            var tabsRow = UI.Node("Tabs", root);
            UI.Place(tabsRow, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -126), new Vector2(1000, 100));
            UI.HLayout(tabsRow, 12);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                if (!HasTab(i)) continue;
                var b = UI.Button(tabsRow, Tabs[i], () => { if (tab == k) return; tab = k; StartTab = k; Rebuild(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 30);
                UI.Size(b, 280, 100);
                UI.IconLabel(b, Game.DB.MenuIcon(TabIcons[i]), 58);
            }
            var area = UI.Node("Content", root);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(30, 20); area.offsetMax = new Vector2(-30, -238);
            if (tab == 0) StoryTab(area);
            else if (tab == 1) StoreTab(area);
            else if (e.HasLevels) LevelsPage(area);
            else MiniGameTab(area);
        }

        void BuildHeader()
        {
            var head = UI.Node("Header", root);
            head.anchorMin = new Vector2(0, 1); head.anchorMax = Vector2.one; head.pivot = new Vector2(0.5f, 1);
            head.offsetMin = new Vector2(30, -250); head.offsetMax = new Vector2(-30, -14);
            var t = UI.Text(head, e.displayName, 58, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(t, 3);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(236, 0), new Vector2(GameRoot.Room(60 + 236 + 580), 66));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 32; t.resizeTextMaxSize = 58; t.verticalOverflow = VerticalWrapMode.Truncate;
            var st = UI.Text(head, e.subtitle + (e.DaysLeft >= 0 ? "   ·   Ends in " + e.DaysLeft + " days" : ""), 26, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Place(st.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(236, -66), new Vector2(GameRoot.Room(60 + 236 + 580), 36));
            var back = UI.Button(head, "‹ Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Dark, 28);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(214, 100));
            if (e.IsSmall) return;   // no currency
            var chip = UI.Image(head, new Color(0, 0, 0, 0.55f), UI.Pill, "Currency");
            UI.Outline(chip, UI.Gold, 2);
            UI.Place(chip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -112), new Vector2(430, 100));
            var ic = UI.Image(chip.transform, Color.white, e.currencyIcon, "Icon");
            ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(70, 70));
            var ct = UI.Text(chip.transform, EventSys.Currency(e).ToString("N0") + " <size=20>" + e.CurrencyNames + "</size>", 32, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(ct.rectTransform, 92, 0, 26, 0);
            UI.Hold(chip, () => ItemInfo.Show(ShopItemKind.EventCurrency, EventSys.Currency(e))); // hold: what it buys, where it comes from
            // (27 Dec: no Stamina button here; the currencies above it show it, and tapping them refills it)
        }

        // ---------- story ----------

        void StoryTab(RectTransform area)
        {
            if (e.featuredHero != null)
            {
                var art = UI.FadedArt(area, e.featuredHero.portrait, Color.white);
                UI.Place(art.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(-40, -30), new Vector2(560, 560));
                var bub = UI.Image(area, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble");
                UI.Place(bub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -6), new Vector2(440, 150));
                string line = Talk(e);
                var bt = UI.Text(bub.transform, "<b>" + e.featuredHero.ShortName + "</b>\n" + line, 22, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft);
                UI.Fill(bt.rectTransform, 18, 10, 14, 8);
            }
            var right = UI.Node("Missions", area);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(480, 0); right.offsetMax = Vector2.zero;
            var content = UI.Scroll(right, 12, 6);
            // owner, 21 Dec: the patolli board, moved here from the Campaign as the event's map (beta)
            var mapRow = Widgets.Row(content, 100, 18);
            if (e.HasFights) UI.Size(UI.Button(mapRow, "Event map", () => GameRoot.I.Navigate(ScreenId.CampaignBoard3D, e), BtnStyle.Gold, 30), 330, 100);
            int allGoals, goals = EventGoals.Done(e, out allGoals);
            if (allGoals > 0) UI.Size(UI.Text(mapRow, "Goals  <b>" + goals + " / " + allGoals + "</b>   ·   each one pays " + e.CurrencyNames + " once", 26, UI.GoldLight, TextAnchor.MiddleLeft), Mathf.Min(760f, GameRoot.Room(480 + 60 + 24 + 350)), 80);
            var normal = new List<EventMission>();
            var trials = new List<EventMission>();
            foreach (var m in e.missions) if (m != null) (m.kind == EventMissionKind.Trial ? trials : normal).Add(m);
            var hd = UI.Text(content, e.HasFights ? "Story missions  ·  battles give " + e.CurrencyNames + " every time you win" : "The story  ·  no stamina needed", 24, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(hd, -1, 34);
            int across = Widgets.Across(272, 12, Beside);
            var grid = Widgets.GridCols(content, new Vector2(Share(across), 216), normal.Count, across, 12);
            int battleNo = 0;
            for (int i = 0; i < normal.Count; i++) { if (normal[i].kind == EventMissionKind.Battle) battleNo++; MissionCard(grid, normal[i], battleNo); }
            if (trials.Count > 0)
            {
                var th = UI.Text(content, "Trials  ·  hard bosses with one-time summon rewards", 24, new Color32(255, 150, 130, 255), TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Size(th, -1, 40);
                int wide = Widgets.Across(446, 12, Beside);
                var tg = Widgets.GridCols(content, new Vector2(Share(wide), 240), trials.Count, wide, 12);
                foreach (var m in trials) TrialCard(tg, m);
            }
        }

        const float Beside = 480 + 60 + 24;   // the hero's column, the page's margins and the list's own
        /// <summary>The width of one of n cards that fill the list's line.</summary>
        static float Share(int n) { return Mathf.Floor((GameRoot.Room(Beside) - (n - 1) * 12f) / n); }

        /// <summary>What the featured hero says beside the missions, by how far the player is (EventData.talk).</summary>
        static string Talk(EventData e)
        {
            int battles = 0, open = 0;
            foreach (var m in e.missions) if (m != null && m.kind != EventMissionKind.Trial) { battles++; if (EventSys.Cleared(e, m)) open++; }
            int at = EventSys.ClearedCount(e) == 0 ? 0 : open < battles ? 1 : EventSys.ClearedCount(e) < e.missions.Count ? 2 : 3;
            if (e.talk != null && at < e.talk.Count && !string.IsNullOrEmpty(e.talk[at])) return e.talk[at];
            return at == 3 ? "We did it, Weaver. All of it!" : "Ready when you are, Weaver.";
        }

        static Sprite GoalStar(bool on) { var a = on ? UI.StarFilled : UI.StarEmpty; return a != null ? a : UI.Star; }

        /// <summary>Three small stars: this fight's goals, lit for each one reached.</summary>
        static void GoalStars(Transform parent, EventData e, EventMission m, Vector2 anchor, Vector2 pos, float size)
        {
            if (!EventGoals.Has(m)) return;
            for (int i = 0; i < EventGoals.Count; i++)
            {
                bool on = EventGoals.Claimed(e, m, i);
                var st = UI.Image(parent, on ? (Color)UI.Gold : new Color(1f, 1f, 1f, 0.28f), GoalStar(on), "Goal" + i);
                st.preserveAspect = true; st.raycastTarget = false;
                UI.Place(st.rectTransform, anchor, anchor, pos + new Vector2(anchor.x > 0.5f ? -(2 - i) * size : i * size, 0f), new Vector2(size, size));
            }
        }

        void MissionCard(Transform grid, EventMission m, int number)
        {
            bool open = EventSys.Unlocked(e, m), cleared = EventSys.Cleared(e, m);
            bool story = m.kind == EventMissionKind.Story;
            var card = UI.Panel(grid, open ? (story ? new Color32(48, 22, 44, 240) : new Color32(33, 27, 23, 240)) : new Color32(14, 9, 20, 220));
            if (story) UI.Outline(card, UI.Pink, 2);
            else if (open && !cleared) UI.Outline(card, UI.Gold, 2);
            var num = UI.Text(card.transform, story ? "Story" : "Mission " + number, 19, open ? UI.GoldLight : UI.Mute, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Fill(num.rectTransform, 16, 12, 16, 150);
            if (cleared)
            {
                var ok = UI.Text(card.transform, EventSys.CanSkip(e, m) ? "Cleared · Skip" : "Cleared", 18, UI.Green, TextAnchor.UpperRight, false, FontStyle.Bold);
                UI.Fill(ok.rectTransform, 16, 12, 16, 150);
            }
            var nm = UI.Text(card.transform, m.displayName, 25, open ? UI.Ink : UI.Mute, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 16, 40, 16, 70);
            string reward = story ? "Cutscene · no stamina" : "+" + m.currencyReward + " " + e.CurrencyNames + "";
            var rw = UI.Text(card.transform, reward, 19, story ? UI.Pink : UI.GoldLight, TextAnchor.LowerLeft);
            UI.Fill(rw.rectTransform, 16, 120, 16, 56);
            if (!story)
            {
                var cost = UI.Image(card.transform, new Color(0, 0, 0, 0.5f), UI.Pill, "Cost");
                UI.Place(cost.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 10), new Vector2(150, 40));
                var cd = UI.Image(cost.transform, UI.StaminaIcon != null ? Color.white : (Color)new Color32(127, 224, 122, 255), UI.StaminaIcon != null ? UI.StaminaIcon : UI.Diamond, "Icon");
                cd.preserveAspect = true;
                UI.Place(cd.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(30, 30));
                var ctx = UI.Text(cost.transform, m.staminaCost + " stamina", 17, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(ctx.rectTransform, 40, 0, 6, 0);
                if (open) GoalStars(card.transform, e, m, new Vector2(1, 0), new Vector2(-12, 12), 36);
            }
            if (!open)
            {
                var lk = UI.Text(card.transform, "Locked", 20, UI.Mute, TextAnchor.LowerRight, false, FontStyle.Bold);
                UI.Fill(lk.rectTransform, 16, 0, 16, 14);
                var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f;
            }
            else UI.Click(card, () => MissionModal(e, m, Rebuild));
        }

        void TrialCard(Transform grid, EventMission m)
        {
            bool open = EventSys.Unlocked(e, m), cleared = EventSys.Cleared(e, m);
            bool claimed = EventSys.Save(e).firstClaimed.Contains(m.id);
            var card = UI.Panel(grid, open ? new Color32(46, 14, 22, 245) : new Color32(14, 9, 20, 220));
            UI.Outline(card, open ? (Color)new Color32(232, 84, 64, 255) : UI.Line, 3);
            var boss = Boss(m);
            if (boss != null)
            {
                var fr = UI.Image(card.transform, new Color32(232, 64, 58, 255), UI.Rounded, "Frame");
                UI.Place(fr.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(150, 196));
                var pb = Widgets.PortraitBox(fr.transform, boss.portrait, boss.tint);
                UI.Fill(pb.rectTransform, 3, 3, 3, 3);
            }
            var nm = UI.Text(card.transform, m.displayName, 30, open ? UI.Gold : UI.Mute, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 182, 16, 14, 170);
            var bn = UI.Text(card.transform, (boss != null ? "Boss: " + boss.displayName : "") + (m.stage != null ? "\nEnemy level " + m.stage.level : ""), 19, UI.Mute, TextAnchor.UpperLeft);
            UI.Fill(bn.rectTransform, 182, 58, 14, 110);
            string rw = m.firstClearTickets > 0 ? (claimed ? "<color=#35c48d>Claimed: " : "<color=#ffc54a>First clear: ") + m.firstClearTickets + " Summon Tickets</color>" : "";
            rw += "\n+" + m.currencyReward + " " + e.CurrencyNames + " per win";
            var rt = UI.Text(card.transform, rw, 19, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(rt.rectTransform, 182, 118, 14, 50);
            var cost = UI.Text(card.transform, (open ? "" : "Locked  ·  ") + m.staminaCost + " stamina" + (cleared ? (EventSys.CanSkip(e, m) ? "  ·  Cleared · Skip" : "  ·  Cleared") : ""), 19, open ? (Color)new Color32(127, 224, 122, 255) : UI.Mute, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Fill(cost.rectTransform, 182, 0, 14, 14);
            if (open) GoalStars(card.transform, e, m, new Vector2(1, 0), new Vector2(-14, 12), 34);
            if (!open) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f; }
            else UI.Click(card, () => MissionModal(e, m, Rebuild));
        }

        static EnemyData Boss(EventMission m)
        {
            if (m.stage == null) return null;
            EnemyData best = null;
            foreach (var w in m.stage.waves) foreach (var en in w.enemies) if (en != null && (best == null || (en.isBoss && !best.isBoss))) best = en;
            return best;
        }

        /// <summary>The mission card (story: Read; battle: enemies, rewards, team, stamina, Skip, Start), from outside the
        /// event screen too (the event map). rebuild redraws whatever screen opened it after a skip.</summary>
        public static void ShowMission(EventData e, EventMission m, Action rebuild) { MissionModal(e, m, rebuild); }

        static void MissionModal(EventData e, EventMission m, Action rebuild)
        {
            var md = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(md, m.displayName);
            if (!string.IsNullOrEmpty(m.description)) GameRoot.ModalText(md, m.description, 24, UI.Mute);
            if (m.kind == EventMissionKind.Story)
            {
                GameRoot.ModalText(md, "A story mission: no battle and no stamina.", 24, UI.Pink);
                var r0 = GameRoot.ButtonRow(md);
                UI.Size(UI.Button(r0, EventSys.Cleared(e, m) ? "Read again" : "Read", () => EventSys.Start(e, m)), 240, 66);
                UI.Size(UI.Button(r0, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 66);
                return;
            }
            if (m.stage != null)
            {
                GameRoot.ModalText(md, m.stage.waves.Count + " waves · enemy level " + m.stage.level, 22, UI.Mute);
                var row = Widgets.Row(md, 150, 14);
                var seen = new HashSet<EnemyData>();
                foreach (var w in m.stage.waves)
                    foreach (var en in w.enemies)
                    {
                        if (en == null || !seen.Add(en)) continue;
                        var cell = UI.Node(en.id, row);
                        UI.Size(cell, en.isBoss ? 150 : 116, 150);
                        float sz = en.isBoss ? 118 : 92;
                        var fr = UI.Image(cell, en.isBoss ? (Color)new Color32(232, 64, 58, 255) : ElementInfo.Color(en.element), UI.Rounded, "Frame");
                        UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(sz, sz));
                        var pb = Widgets.PortraitBox(fr.transform, en.portrait, en.tint);
                        UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                        var tapEn = en;
                        HeroInfoPopups.TapArea(fr, () => HeroInfoPopups.ShowEnemy(tapEn)); // tap: weakness, trait, special
                        var ei = UI.ElementIcon(fr.transform, en.element, 26);
                        UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(26, 26));
                        var nt = UI.Text(cell, (en.isBoss ? "<color=#ff8a7a>BOSS</color> " : "") + en.displayName, 16, UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                        UI.Place(nt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(en.isBoss ? 150 : 116, 40));
                    }
            }
            if (EventGoals.Has(m)) GoalRow(e, md, m);
            bool claimed = EventSys.Save(e).firstClaimed.Contains(m.id);
            string rewards = "+" + m.currencyReward + " " + e.CurrencyNames + " every win, plus beans and hero EXP";
            if (m.firstClearTickets > 0) rewards += "\n" + (claimed ? "<color=#35c48d>Claimed</color> " : "<color=#ffc54a>First clear:</color> ") + m.firstClearTickets + " Summon Tickets";
            if (m.firstClearGems > 0) rewards += "\n" + (claimed ? "<color=#35c48d>Claimed</color> " : "<color=#ffc54a>First clear:</color> ") + m.firstClearGems + " Aether Gems";
            GameRoot.ModalText(md, rewards, 24);
            Action again = () => { GameRoot.I.CloseModal(); MissionModal(e, m, rebuild); };
            StageRules.Focus(m.stage);   // a fighter borrowed for another fight is forgotten
            var offers = StageRules.Offers(m.stage);
            string duel = StageRules.RequiredLine(m.stage), mark = StageRules.GoalLine(m.stage);   // a duel: one hero, no team
            if (duel != null) UI.Size(UI.Text(md, duel, 24, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 40);
            if (mark != null) UI.Size(UI.Text(md, mark, 22, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 34);
            var mini = StageRules.IsSolo(m.stage) ? null : Widgets.MiniTeam(md, again, null, null, m.stage);
            if (offers.Count > 0) CampaignScreen.LoanRow(md, m.stage, offers, again, mini);
            int st = Account.Stamina;
            GameRoot.ModalText(md, "Costs <b>" + m.staminaCost + "</b> stamina   ·   you have " + st + " / " + Account.MaxStamina + "   ·   team power " + (m.stage != null ? StageRules.TeamPower(m.stage) : Game.TeamPower()).ToString("N0") + (m.stage != null ? "  (recommended " + m.stage.RecommendedPower.ToString("N0") + ")" : ""), 22, st >= m.staminaCost ? UI.Mute : (Color)new Color32(255, 154, 138, 255));
            var r = GameRoot.ButtonRow(md);
            UI.Size(UI.Button(r, "Start", () => EventSys.Start(e, m), BtnStyle.Gold, 30), 280, 100);
            if (EventSys.CanSkip(e, m)) UI.Size(UI.Button(r, "Skip…", () => SkipWindow(e, m, rebuild), BtnStyle.Dark, 30), 220, 100);
            UI.Size(UI.Button(r, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 30), 220, 100);
        }

        /// <summary>The fight's three goals: reached ones lit, and whether the team in use fits a goal about who comes.</summary>
        static void GoalRow(EventData e, RectTransform md, EventMission m)
        {
            var row = Widgets.Row(md, 92, 12);
            for (int i = 0; i < EventGoals.Count; i++)
            {
                bool got = EventGoals.Claimed(e, m, i);
                var box = UI.Image(row, new Color(0, 0, 0, 0.35f), UI.Rounded, "Goal" + i);
                UI.Size(box, 400, 92);
                if (got) UI.Outline(box, UI.Gold, 2);
                var st = UI.Image(box.transform, got ? (Color)UI.Gold : new Color(1f, 1f, 1f, 0.35f), GoalStar(got), "Star");
                st.preserveAspect = true;
                UI.Place(st.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(48, 48));
                var fits = i == 2 && !got ? EventGoals.TeamFits(m.goal, m.stage != null ? Game.StageEntries(m.stage).ConvertAll(x => x.character) : Game.Team()) : null;
                string under = got ? "<color=#35c48d>Done</color>" : fits == true ? "<color=#35c48d>Your team fits</color>  ·  +" + m.goalReward : fits == false ? "<color=#ff9a8a>Not with this team</color>  ·  +" + m.goalReward : "+" + m.goalReward + " " + e.CurrencyNames + "";
                var tx = UI.Text(box.transform, "<b>" + EventGoals.Label(m, i) + "</b>\n" + under, 21, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(tx.rectTransform, 70, 4, 8, 4);
            }
        }

        /// <summary>Skipping a cleared mission: how many times, then its rewards without a battle. A window of its own (27 Dec), so
        /// its buttons can be thumb-sized.</summary>
        static void SkipWindow(EventData e, EventMission m, Action rebuild)
        {
            int max = EventSys.MaxSkips(m), count = 1;
            var md = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(md, "Skip fights");
            var label = GameRoot.ModalText(md, " ", 28);
            var row = Widgets.Row(md, 110, 16);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Button go = null;
            Text countText = null;
            Action refresh = () =>
            {
                countText.text = "×" + count;
                label.text = max <= 0 ? "<color=#ff9a8a>Not enough stamina to skip.</color>" : "Costs <b>" + (EventSys.Cost(m) * count) + "</b> stamina   ·   you have " + Account.Stamina;
                go.interactable = max > 0 && count <= max;
            };
            UI.Size(UI.Button(row, "−", () => { count = Mathf.Max(1, count - 1); refresh(); }, BtnStyle.Dark, 44), 130, 110);
            countText = UI.Text(row, "", 48, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Size(countText, 140, 110);
            UI.Size(UI.Button(row, "+", () => { count = Mathf.Min(Mathf.Max(1, max), count + 1); refresh(); }, BtnStyle.Dark, 44), 130, 110);
            UI.Size(UI.Button(row, "Max", () => { count = Mathf.Max(1, max); refresh(); }, BtnStyle.Dark, 30), 150, 110);
            var ends = GameRoot.ButtonRow(md);
            go = UI.Button(ends, "Skip", () =>
            {
                var lines = EventSys.Skip(e, m, count);
                GameRoot.I.CloseAllModals();
                if (lines.Count == 0) { StaminaUI.ShowRefill("You need " + (EventSys.Cost(m) * count) + " stamina to skip " + count + " time" + (count > 1 ? "s" : "") + "."); return; }
                AudioManager.I.Sfx("coin");
                var rm = GameRoot.I.Modal(820);
                GameRoot.ModalTitle(rm, "Skipped ×" + count);
                GameRoot.ModalText(rm, m.displayName, 24, UI.Mute);
                GameRoot.ModalText(rm, string.Join("\n", lines.ToArray()), 28);
                GameRoot.ModalText(rm, "Stamina " + Account.Stamina + " / " + Account.MaxStamina, 22, UI.Mute);
                var br = GameRoot.ButtonRow(rm);
                UI.Size(UI.Button(br, "Again", () => { GameRoot.I.CloseModal(); MissionModal(e, m, rebuild); }, BtnStyle.Dark), 200, 64);
                UI.Size(UI.Button(br, "Done", () => { GameRoot.I.CloseModal(); if (rebuild != null) rebuild(); }), 200, 64);
                if (rebuild != null) rebuild();
            }, BtnStyle.Gold, 30);
            UI.Size(go, 260, 100);
            UI.Size(UI.Button(ends, "Back", GameRoot.I.CloseModal, BtnStyle.Dark, 30), 220, 100);
            refresh();
        }

        // ---------- store ----------

        void StoreTab(RectTransform area)
        {
            var content = UI.Scroll(area, 14, 6);
            var hd = UI.Text(content, "Spend " + e.CurrencyNames + " from event battles, trials" + (e.HasGame ? " and " + e.miniGameName : "") + ". Stock lasts for the whole event.", 24, UI.Mute);
            UI.Size(hd, -1, 40);
            var list = new List<ShopItem>();
            foreach (var i in e.store) if (i != null && i.enabled) list.Add(i);
            var grid = Widgets.GridOf(content, new Vector2(330, ShopScreen.CardH), list.Count, GameRoot.Room(60 + 24));
            int have = EventSys.Currency(e);
            foreach (var item in list)
            {
                var it = item;
                int left = EventSys.Left(e, it);
                string stock = left < 0 ? "" : left + " / " + it.lifetimeLimit + " left";
                ShopScreen.ItemCard(grid, it, left, stock, it.price.ToString("N0"), e.currencyIcon, Color.white, have >= it.price, () => Buy(it));
            }
        }

        void Buy(ShopItem it)
        {
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, it.displayName);
            var art = Shop.Icon(it);
            if (art != null) { var ic = UI.Image(m, Color.white, art, "Icon"); ic.preserveAspect = true; UI.Size(ic, it.kind == ShopItemKind.Costume ? 220 : 140, it.kind == ShopItemKind.Costume ? 220 : 140); }
            GameRoot.ModalText(m, it.description, 24, UI.Mute);
            GameRoot.ModalText(m, "Exchange for <b>" + it.price.ToString("N0") + " " + e.CurrencyNames + "</b>?  You have " + EventSys.Currency(e).ToString("N0") + ".", 26);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Exchange", () =>
            {
                GameRoot.I.CloseModal();
                string got = EventSys.Buy(e, it);
                if (got == null) { GameRoot.I.Toast("Not enough " + e.CurrencyNames + ""); return; }
                AudioManager.I.Sfx("coin"); GameRoot.I.Toast(got);
                Rebuild();
                if (it.kind == ShopItemKind.Selector) AccountScreen.ShowSelector();
            }), 240, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 240, 64);
        }

        // ---------- mini-game ----------

        /// <summary>A small event's one page.</summary>
        void SmallPage()
        {
            var area = UI.Node("Content", root);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(30, 20); area.offsetMax = new Vector2(-30, -126);
            if (e.HasLevels) LevelsPage(area); else MiniGameTab(area);
        }

        /// <summary>A game with levels: a tall card for each, and the event's scenes beside them.</summary>
        void LevelsPage(RectTransform area)
        {
            const float side = 560f;
            var first = e.IsSmall && !EventSys.Cleared(e, e.missions[0]) ? e.missions[0] : null;   // a small event: the scene that explains the game
            var cards = UI.Node("Levels", area); UI.Fill(cards, 0, 0, side + 20, 0);
            for (int i = 0; i < 3; i++)
            {
                var slot = UI.Node("Level" + i, cards);
                slot.anchorMin = new Vector2(i / 3f, 0); slot.anchorMax = new Vector2((i + 1) / 3f, 1);
                slot.offsetMin = new Vector2(i == 0 ? 0 : 8, 0); slot.offsetMax = new Vector2(i == 2 ? 0 : -8, 0);
                LevelCard(slot, i, first);
            }
            var panel = UI.Panel(area);
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = Vector2.one; rt.pivot = new Vector2(1, 0.5f); rt.sizeDelta = new Vector2(side, 0); rt.anchoredPosition = Vector2.zero;
            UI.VLayout(panel, 14, 28);
            if (e.IsSmall)
            {
                UI.Size(UI.Text(panel.transform, "The story", 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 44);
                int n = 0;
                foreach (var m in e.missions) if (m != null) SceneRow(panel.transform, m, ++n);
            }
            UI.Size(UI.Text(panel.transform, e.miniGameName, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 60);
            UI.Size(UI.Text(panel.transform, MiniLevel.HowTo(e.miniGame) + "\nPlay as often as you like: it's free.\nEach prize is given once.", 26, UI.Parchment, TextAnchor.UpperLeft), -1, e.IsSmall ? 210 : 420);
        }

        void LevelCard(RectTransform slot, int i, EventMission first)
        {
            var l = MiniLevel.Of(e.miniGame)[i];
            bool open = EventSys.LevelOpen(e, i);
            var card = UI.Image(slot, new Color32(25, 20, 17, 255), UI.Rounded, "Card"); UI.Fill(card.rectTransform);
            UI.Outline(card, open ? UI.Gold : UI.Line, 3); card.gameObject.AddComponent<Mask>();
            var art = Resources.Load<Sprite>(MiniLevel.Art(e.miniGame) + (i + 1));
            if (art != null)
            {
                var bg = UI.Image(card.transform, open ? Color.white : new Color(0.4f, 0.4f, 0.42f, 1f), art, "Bg"); UI.Fill(bg.rectTransform);
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.rect.height > 0 ? art.rect.width / art.rect.height : 0.6f;
            }
            var foot = UI.Image(card.transform, new Color(0.04f, 0.032f, 0.027f, 0.84f), UI.White, "Foot"); var f = foot.rectTransform;
            f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(1, 0); f.pivot = new Vector2(0.5f, 0); f.sizeDelta = new Vector2(0, 540); f.anchoredPosition = Vector2.zero;
            UI.VLayout(foot, 10, 22, TextAnchor.UpperCenter);
            var nm = UI.Text(f, l.name, 46, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Shadow(nm, 3); UI.Size(nm, -1, 56);
            UI.Size(UI.Text(f, "\"" + l.line + "\"", 28, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Italic), -1, 36);
            int best = EventSys.LevelBest(e, i);
            UI.Size(UI.Text(f, "About " + l.seconds + " seconds   ·   Best " + (best > 0 ? best.ToString() : "-"), 24, UI.Parchment, TextAnchor.MiddleCenter), -1, 34);
            PrizeRow(f, i, false, MiniLevel.Finish(e.miniGame)); PrizeRow(f, i, true, l.clean);
            Action play = () =>
            {
                if (!open) { GameRoot.I.Toast("Win " + MiniLevel.Of(e.miniGame)[i - 1].name + " first"); return; }
                if (first != null) { EventSys.Start(e, first); return; }
                RapidsScreen.Level = OneCutScreen.Level = i; GameRoot.I.Navigate(ScreenId.EventGame, e);
            };
            var b = UI.Button(f, !open ? "Locked" : first != null ? "Begin" : "Play", () => play(), open ? BtnStyle.Gold : BtnStyle.Dark, 34);
            UI.Size(b, -1, 108);
            UI.Click(card, () => play());
        }

        void PrizeRow(Transform parent, int level, bool clean, string what)
        {
            bool got = EventSys.PrizeTaken(e, level, clean);
            var row = UI.Image(parent, got ? new Color(0.2f, 0.45f, 0.3f, 0.5f) : new Color(0, 0, 0, 0.4f), UI.RoundedSmall, "Prize"); UI.Size(row, -1, 92); row.raycastTarget = false;
            var t = UI.Text(row.transform, (got ? "<color=#ffd36a>✓</color>  " : "") + what + "\n<b>" + EventSys.PrizeText(e, level, clean) + "</b>", 25, got ? UI.Green : UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 12, 4, 12, 4); t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 27; t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>One scene of a small event: play it, or why it's still shut.</summary>
        void SceneRow(Transform parent, EventMission m, int number)
        {
            bool open = EventSys.Unlocked(e, m), seen = EventSys.Cleared(e, m);
            string under = seen ? "Watch it again" : !open ? (m.afterGame ? "Reach the lake, or try " + EventSys.Tries + " times" : "Watch the scene before it") : m.firstClearGems > 0 ? "+" + m.firstClearGems + " Aether Gems" : "New";
            var b = UI.Button(parent, "Scene " + number + "  ·  " + m.displayName + "\n<size=24>" + under + "</size>", () => EventSys.Start(e, m), open && !seen ? BtnStyle.Gold : BtnStyle.Dark, 30);
            UI.Size(b, -1, 112);
            b.interactable = open;
        }

        /// <summary>The mini-game's page: a picture with Play on the left, the prizes on the right. The game itself is a full
        /// screen of its own (FeatherCatchScreen, ScalesScreen, RapidsScreen). A small event has this page only, with its scenes over the prizes.</summary>
        void MiniGameTab(RectTransform area)
        {
            const float side = 640f;
            var s = EventSys.Save(e);
            var box = UI.Image(area, Color.white, UI.Rounded, "Poster");
            UI.Fill(box.rectTransform, 0, 0, side + 20, 0);
            UI.Outline(box, UI.Gold, 3);
            box.gameObject.AddComponent<Mask>();
            bool other = e.miniGame != MiniGameKind.FeatherCatch;
            var art = Resources.Load<Sprite>(e.miniGame == MiniGameKind.Scales ? "EventGame/scales_poster" : e.miniGame == MiniGameKind.FastWater ? "EventGame/rapids_poster" : "EventGame/poster");
            var sky = other ? null : Game.DB.Background("dawn");
            var bg = UI.Image(box.transform, Color.white, art != null ? art : sky != null ? sky : e.background, "Bg");
            UI.Fill(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            if (art == null && e.featuredHero != null)
            {
                var hero = UI.FadedArt(box.transform, e.featuredHero.portrait, Color.white);
                UI.Place(hero.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -30), new Vector2(620, 620));
            }
            var foot = UI.Image(box.transform, new Color(0.04f, 0.032f, 0.027f, 0.78f), UI.White, "Foot");
            foot.rectTransform.anchorMin = Vector2.zero; foot.rectTransform.anchorMax = new Vector2(1, 0); foot.rectTransform.pivot = new Vector2(0.5f, 0);
            foot.rectTransform.sizeDelta = new Vector2(0, 150); foot.rectTransform.anchoredPosition = Vector2.zero;
            var title = UI.Text(foot.transform, e.miniGameName, 48, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(title, 3);
            UI.Fill(title.rectTransform, 30, 16, 340, 66);
            UI.Fill(UI.Text(foot.transform, Mathf.RoundToInt(e.miniGameSeconds) + " seconds a round, free to play as often as you like.", 24, UI.Parchment, TextAnchor.LowerLeft).rectTransform, 30, 80, 340, 22);
            // a small event starts with its first scene: that is where the game is explained
            var first = e.IsSmall && e.missions.Count > 0 && !EventSys.Cleared(e, e.missions[0]) ? e.missions[0] : null;
            Action play = () => { if (first != null) EventSys.Start(e, first); else GameRoot.I.Navigate(ScreenId.EventGame, e); };
            var go = UI.Button(foot.transform, first != null ? "Begin" : "Play", () => play(), BtnStyle.Gold, 38);
            UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(290, 110));
            UI.Click(box, () => play());

            var panel = UI.Panel(area);
            var srt = panel.rectTransform;
            srt.anchorMin = new Vector2(1, 0); srt.anchorMax = Vector2.one; srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(side, 0); srt.anchoredPosition = Vector2.zero;
            UI.VLayout(panel, 12, 26);
            if (e.IsSmall) { int n = 0; foreach (var m in e.missions) if (m != null) SceneRow(panel.transform, m, ++n); }
            UI.Size(UI.Text(panel.transform, "Best score  <b>" + s.bestScore + "</b>", 34, UI.Ink), -1, 48);
            UI.Size(UI.Text(panel.transform, "Prizes, one time each", 26, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 36);
            foreach (var r in e.miniGameRewards)
            {
                if (r == null) continue;
                bool got = s.miniClaimed.Contains(r.score);
                var row = UI.Image(panel.transform, got ? new Color(0.2f, 0.45f, 0.3f, 0.5f) : new Color(0, 0, 0, 0.35f), UI.Rounded, "Reward");
                UI.Size(row, -1, 72);
                UI.Fill(UI.Text(row.transform, "Score " + r.score + "   ·   " + EventSys.RewardText(e, r.kind, r.amount), 24, got ? UI.Green : UI.Ink, TextAnchor.MiddleLeft, false, got ? FontStyle.Normal : FontStyle.Bold).rectTransform, 18, 0, 120, 0);
                UI.Fill(UI.Text(row.transform, got ? "Claimed" : "", 22, UI.Green, TextAnchor.MiddleRight, false, FontStyle.Bold).rectTransform, 18, 0, 18, 0);
            }
        }
    }
}
