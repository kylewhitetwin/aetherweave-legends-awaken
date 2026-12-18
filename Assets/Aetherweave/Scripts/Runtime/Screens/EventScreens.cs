using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Events tab: running events, each opening its own event screen.</summary>
    public class EventsScreen : GameScreen
    {
        public override void Build()
        {
            var content = UI.Scroll(root, 20, 36);
            Widgets.Header(content, "Events", "Limited-time stories with their own missions, store and mini-game. Event missions use stamina.");
            MissionsPanel(content);
            int shown = 0;
            foreach (var e in Game.DB.events)
            {
                if (e == null || !e.active) continue;
                shown++;
                Card(content, e);
            }
            var towers = new List<TowerData>();
            foreach (var t in Game.DB.towers) if (t != null && t.active) towers.Add(t);
            if (towers.Count > 0)
            {
                var th = UI.Text(content, "Battle Towers", 38, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(th, -1, 56);
                var tg = Widgets.GridCols(content, new Vector2(880, 300), towers.Count, 2, 20);
                foreach (var t in towers) TowerCard(tg, t);
                shown += towers.Count;
            }
            var dg = DungeonSys.Dungeon;
            if (dg != null)
            {
                var dh = UI.Text(content, "Daily Dungeon", 38, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(dh, -1, 56);
                DungeonCard(content, dg);
                shown++;
            }
            if (shown == 0) { var t = UI.Text(content, "No events are running right now. Add one in Aetherweave > Labs > Event Lab.", 28, UI.Mute); UI.Size(t, -1, 60); }
        }

        /// <summary>Today's three daily missions: icon, task, progress, gem reward, and Claim / Done / Go.</summary>
        void MissionsPanel(Transform content)
        {
            var list = DailyMissions.All;
            var panel = UI.Panel(content, new Color(0.07f, 0.058f, 0.049f, 0.92f));
            UI.Size(panel, -1, 96 + list.Count * 92);
            UI.VLayout(panel, 8, 18);
            var head = Widgets.Row(panel.transform, 54, 14);
            var ht = UI.Text(head, "Daily Missions", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(ht, 420, 54);
            var sp = UI.Node("Spacer", head); UI.Size(sp, -1, -1, 1);
            var rs = UI.Text(head, "Resets in " + DailyMissions.ResetsIn, 22, UI.Mute, TextAnchor.MiddleRight); UI.Size(rs, 300, 54);
            foreach (var m in list)
            {
                var mm = m;
                var row = UI.Image(panel.transform, new Color(0.12f, 0.1f, 0.085f, 0.95f), UI.RoundedSmall, "Mission_" + m.id);
                UI.Size(row, -1, 84);
                UI.Trim(row, UI.SandstoneDark);
                var icon = m.id == "login" ? Game.DB.MenuIcon("login") : m.id == "wins" ? UI.StatAtk : UI.StaminaIcon;
                var ic = UI.Image(row.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(60, 60));
                int prog = DailyMissions.Progress(m);
                var t = UI.Text(row.transform, "<b>" + m.title + "</b>\n<size=22><color=#cbb99e>" + prog + " / " + m.goal + "</color></size>", 28, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 96, 4, 560, 4);
                // the gem reward
                var gi = UI.Image(row.transform, Color.white, UI.GemIcon != null ? UI.GemIcon : UI.Diamond, "Gem"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-400, 0), new Vector2(40, 40));
                var gt = UI.Text(row.transform, "×" + DailyMissions.Reward, 26, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Place(gt.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(-372, 0), new Vector2(100, 40));
                Button b;
                if (DailyMissions.Claimed(m)) { b = UI.Button(row.transform, "Done", null, BtnStyle.Dark, 24); b.interactable = false; if (UI.CtlCheck != null) UI.IconLabel(b, UI.CtlCheck, 30); }
                else if (DailyMissions.Done(m)) b = UI.Button(row.transform, "Claim", () =>
                {
                    if (!DailyMissions.Claim(mm)) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast("+" + DailyMissions.Reward + " Aether Gems");
                    GameRoot.I.RefreshTopBar();
                    Rebuild();
                }, BtnStyle.Free, 26);
                else b = UI.Button(row.transform, "Go", () => GameRoot.I.Navigate(mm.target), BtnStyle.Dark, 26);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(220, 62));
            }
        }

        static void DungeonCard(Transform parent, DungeonData d)
        {
            var card = UI.Image(parent, new Color32(14, 22, 18, 255), UI.Rounded, "Dungeon_" + d.id);
            UI.Size(card, -1, 300);
            UI.Outline(card, d.accent, 3);
            card.gameObject.AddComponent<Mask>();
            var bg = UI.Image(card.transform, new Color(0.6f, 0.65f, 0.6f, 1f), d.background, "Bg");
            UI.Fill(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var shade = UI.Image(card.transform, new Color(0.02f, 0.05f, 0.03f, 0.72f), UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            var st = DungeonSys.State;
            var title = UI.Text(card.transform, d.displayName, 48, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(title, 3);
            UI.Fill(title.rectTransform, 30, 22, 30, 210);
            var sub = UI.Text(card.transform, d.subtitle + "\n<color=#cbb99e>" + d.description + "</color>", 22, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Fill(sub.rectTransform, 30, 90, 560, 70);
            string status = !st.started ? "Today's run is ready" : st.finished ? "Today's run is done · " + st.cleared + " / " + d.floors.Count + " floors" : "Run in progress · floor " + (st.cleared + 1) + " / " + d.floors.Count;
            var prog = UI.Text(card.transform, status, 28, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(prog.rectTransform, 30, 220, 500, 22);
            var go = UI.Button(card.transform, st.finished ? "View" : st.started ? "Continue" : "Enter", () => GameRoot.I.Navigate(ScreenId.Dungeon), BtnStyle.Gold, 26);
            UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(220, 64));
            UI.Click(card, () => GameRoot.I.Navigate(ScreenId.Dungeon));
            Unlocks.Cover(card.rectTransform, Feature.Depths);
        }

        static void TowerCard(Transform parent, TowerData t)
        {
            var card = UI.Image(parent, new Color32(25, 20, 17, 255), UI.Rounded, "Tower_" + t.id);
            UI.Outline(card, t.accent, 3);
            card.gameObject.AddComponent<Mask>();
            var bg = UI.Image(card.transform, new Color(0.55f, 0.5f, 0.6f, 1f), t.background, "Bg");
            UI.Fill(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var shade = UI.Image(card.transform, new Color(0.036f, 0.029f, 0.025f, 0.7f), UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            int cleared = TowerSys.Cleared(t);
            var title = UI.Text(card.transform, t.displayName, 44, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(title, 3);
            UI.Fill(title.rectTransform, 30, 22, 30, 210);
            var sub = UI.Text(card.transform, t.subtitle + "\n<color=#cbb99e>" + t.description + "</color>", 22, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Fill(sub.rectTransform, 30, 86, 30, 90);
            var prog = UI.Text(card.transform, "Floor " + cleared + " / " + t.floors.Count, 30, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Fill(prog.rectTransform, 30, 200, 300, 26);
            var holder = UI.Node("Bar", card.transform);
            UI.Place(holder, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 16), new Vector2(500, 10));
            var bar = Widgets.Bar(holder, t.floors.Count > 0 ? cleared / (float)t.floors.Count : 0, t.accent, 10);
            UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
            var go = UI.Button(card.transform, cleared >= t.floors.Count ? "Conquered" : "Climb", () => GameRoot.I.Navigate(ScreenId.Tower, t), BtnStyle.Gold, 26);
            UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(220, 64));
            UI.Click(card, () => GameRoot.I.Navigate(ScreenId.Tower, t));
            Unlocks.Cover(card.rectTransform, t.id == "prism" ? Feature.Prism : Feature.Towers);
        }

        static void Card(Transform parent, EventData e)
        {
            var card = UI.Image(parent, new Color32(25, 20, 17, 255), UI.Rounded, "Event_" + e.id);
            UI.Size(card, -1, 470);
            UI.Outline(card, UI.Gold, 3);
            card.gameObject.AddComponent<Mask>();
            var bg = UI.Image(card.transform, Color.white, e.background, "Bg");
            bg.preserveAspect = false;
            UI.Fill(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var shade = UI.Image(card.transform, new Color(0.057f, 0.047f, 0.04f, 0.88f), UI.Soft, "Shade");
            UI.Place(shade.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(180, 0), new Vector2(1900, 1100));
            if (e.featuredHero != null)
            {
                var art = UI.FadedArt(card.transform, e.featuredHero.portrait, Color.white);
                UI.Place(art.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-60, -40), new Vector2(560, 560));
            }
            var col = UI.Node("Text", card.transform);
            UI.Place(col, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(900, 400));
            UI.VLayout(col, 10);
            var tag = UI.Text(col, "LIMITED EVENT" + (e.DaysLeft >= 0 ? "  ·  " + e.DaysLeft + " days left" : ""), 22, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(tag, -1, 30);
            var t = UI.Text(col, e.displayName, 64, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Shadow(t, 3);
            UI.Size(t, -1, 80);
            var st = UI.Text(col, e.subtitle, 28, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Size(st, -1, 40);
            var d = UI.Text(col, e.description, 23, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(d, -1, 96);
            var prog = UI.Text(col, "Missions cleared " + EventSys.ClearedCount(e) + " / " + e.missions.Count + "    ·    " + EventSys.Currency(e).ToString("N0") + " " + e.currencyName + "s", 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(prog, -1, 36);
            var row = Widgets.Row(col, 64, 14);
            UI.Size(UI.Button(row, "Enter event", () => { EventScreen.StartTab = 0; GameRoot.I.Navigate(ScreenId.Event, e); }, BtnStyle.Gold, 28), 280, 64);
            UI.Size(UI.Button(row, "Rate-up summon", () => GameRoot.I.Navigate(ScreenId.Summon), BtnStyle.Dark, 24), 260, 64);
            UI.Click(card, () => { EventScreen.StartTab = 0; GameRoot.I.Navigate(ScreenId.Event, e); });
            Unlocks.Cover(card.rectTransform, Feature.Events);
        }
    }

    /// <summary>One event: Event Story, Event Store and the mini-game.</summary>
    public class EventScreen : GameScreen
    {
        public static int StartTab;
        readonly EventData e;
        int tab;
        static readonly string[] Tabs = { "Event Story", "Event Store", "Mini-game" };
        static readonly string[] TabIcons = { "ev_story", "ev_store", "ev_minigame" };

        // mini-game state
        class Drop { public RectTransform rt; public Image img; public int kind; public float speed, spin; }
        RectTransform play, player;
        DragPad tracker;
        Text[] dragHints;
        Text scoreText, timeText, readyText;
        Image timeFill;
        readonly List<Drop> drops = new List<Drop>();
        bool playing;
        float timeLeft, spawnAcc, playerX, flash;
        int score;
        Image flashImg;

        public EventScreen(EventData e) { this.e = e; tab = StartTab; }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        public override void Build()
        {
            if (e == null) { GameRoot.I.Navigate(ScreenId.Events); return; }
            playing = false; drops.Clear(); play = null;
            UI.Cover(root, e.background, new Color(0.55f, 0.5f, 0.55f, 1f));
            var dim = UI.Image(root, new Color(0.032f, 0.027f, 0.023f, 0.45f), UI.White, "Dim");
            UI.Fill(dim.rectTransform);
            BuildHeader();
            var tabsRow = UI.Node("Tabs", root);
            UI.Place(tabsRow, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -188), new Vector2(1000, 62));
            UI.HLayout(tabsRow, 12);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                var b = UI.Button(tabsRow, Tabs[i], () => { if (tab == k) return; tab = k; StartTab = k; Rebuild(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 26);
                UI.Size(b, 300, 62);
                UI.IconLabel(b, Game.DB.MenuIcon(TabIcons[i]), 46);
            }
            var area = UI.Node("Content", root);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(30, 20); area.offsetMax = new Vector2(-30, -264);
            if (tab == 0) StoryTab(area);
            else if (tab == 1) StoreTab(area);
            else MiniGameTab(area);
        }

        void BuildHeader()
        {
            var head = UI.Node("Header", root);
            UI.Place(head, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -14), new Vector2(1860, 160));
            var t = UI.Text(head, e.displayName, 58, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(t, 3);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1100, 72));
            var st = UI.Text(head, e.subtitle + (e.DaysLeft >= 0 ? "   ·   Ends in " + e.DaysLeft + " days" : ""), 26, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Place(st.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -76), new Vector2(1100, 36));
            var back = UI.Button(head, "‹ Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Ghost, 22);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(-10, -112), new Vector2(160, 46));
            var chip = UI.Image(head, new Color(0, 0, 0, 0.55f), UI.Pill, "Currency");
            UI.Outline(chip, UI.Gold, 2);
            UI.Place(chip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(360, 70));
            var ic = UI.Image(chip.transform, Color.white, e.currencyIcon, "Icon");
            ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(58, 58));
            var ct = UI.Text(chip.transform, EventSys.Currency(e).ToString("N0") + " <size=20>" + e.currencyName + "s</size>", 32, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(ct.rectTransform, 74, 0, 22, 0);
            var stam = UI.Button(head, "Stamina " + Account.Stamina + " / " + Account.MaxStamina + "  +", () => StaminaUI.ShowRefill(), BtnStyle.Dark, 22);
            UI.Place(stam.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -86), new Vector2(360, 54));
        }

        // ---------- story ----------

        void StoryTab(RectTransform area)
        {
            if (e.featuredHero != null)
            {
                var art = UI.FadedArt(area, e.featuredHero.portrait, Color.white);
                UI.Place(art.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(-40, -30), new Vector2(560, 560));
                var bub = UI.Image(area, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble");
                UI.Place(bub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -6), new Vector2(440, 120));
                int done = EventSys.ClearedCount(e);
                string line = done == 0 ? "The festival's almost here! Help me get ready, Weaver?"
                    : done < 15 ? "Every mission gets us closer to the Plume. Don't slow down now!"
                    : done < e.missions.Count ? "The Trials... I can do this. With you, I can."
                    : "You and me, we're the Heralds of Dawn now. Forever!";
                var bt = UI.Text(bub.transform, "<b>" + e.featuredHero.ShortName + "</b>\n" + line, 22, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft);
                UI.Fill(bt.rectTransform, 18, 10, 14, 8);
            }
            var right = UI.Node("Missions", area);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(480, 0); right.offsetMax = Vector2.zero;
            var content = UI.Scroll(right, 12, 6);
            var normal = new List<EventMission>();
            var trials = new List<EventMission>();
            foreach (var m in e.missions) if (m != null) (m.kind == EventMissionKind.Trial ? trials : normal).Add(m);
            var hd = UI.Text(content, "Story missions  ·  battles give " + e.currencyName + "s every time you win", 24, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(hd, -1, 34);
            var grid = Widgets.GridCols(content, new Vector2(262, 200), normal.Count, 5, 10);
            int battleNo = 0;
            for (int i = 0; i < normal.Count; i++) { if (normal[i].kind == EventMissionKind.Battle) battleNo++; MissionCard(grid, normal[i], battleNo); }
            if (trials.Count > 0)
            {
                var th = UI.Text(content, "Trials  ·  hard bosses with one-time summon rewards", 24, new Color32(255, 150, 130, 255), TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Size(th, -1, 40);
                var tg = Widgets.GridCols(content, new Vector2(446, 230), trials.Count, 3, 10);
                foreach (var m in trials) TrialCard(tg, m);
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
            string reward = story ? "Cutscene · no stamina" : "+" + m.currencyReward + " " + e.currencyName + "s";
            var rw = UI.Text(card.transform, reward, 19, story ? UI.Pink : UI.GoldLight, TextAnchor.LowerLeft);
            UI.Fill(rw.rectTransform, 16, 120, 16, 44);
            if (!story)
            {
                var cost = UI.Image(card.transform, new Color(0, 0, 0, 0.5f), UI.Pill, "Cost");
                UI.Place(cost.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 10), new Vector2(120, 32));
                var cd = UI.Image(cost.transform, UI.StaminaIcon != null ? Color.white : (Color)new Color32(127, 224, 122, 255), UI.StaminaIcon != null ? UI.StaminaIcon : UI.Diamond, "Icon");
                cd.preserveAspect = true;
                UI.Place(cd.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(24, 24));
                var ctx = UI.Text(cost.transform, m.staminaCost + " stamina", 17, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(ctx.rectTransform, 32, 0, 6, 0);
            }
            if (!open)
            {
                var lk = UI.Text(card.transform, "Locked", 20, UI.Mute, TextAnchor.LowerRight, false, FontStyle.Bold);
                UI.Fill(lk.rectTransform, 16, 0, 16, 14);
                var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f;
            }
            else UI.Click(card, () => MissionModal(m));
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
            rw += "\n+" + m.currencyReward + " " + e.currencyName + "s per win";
            var rt = UI.Text(card.transform, rw, 19, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(rt.rectTransform, 182, 118, 14, 50);
            var cost = UI.Text(card.transform, (open ? "" : "Locked  ·  ") + m.staminaCost + " stamina" + (cleared ? (EventSys.CanSkip(e, m) ? "  ·  Cleared · Skip" : "  ·  Cleared") : ""), 19, open ? (Color)new Color32(127, 224, 122, 255) : UI.Mute, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Fill(cost.rectTransform, 182, 0, 14, 14);
            if (!open) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f; }
            else UI.Click(card, () => MissionModal(m));
        }

        static EnemyData Boss(EventMission m)
        {
            if (m.stage == null) return null;
            EnemyData best = null;
            foreach (var w in m.stage.waves) foreach (var en in w.enemies) if (en != null && (best == null || (en.isBoss && !best.isBoss))) best = en;
            return best;
        }

        void MissionModal(EventMission m)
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
                        var ei = UI.ElementIcon(fr.transform, en.element, 26);
                        UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(26, 26));
                        var nt = UI.Text(cell, (en.isBoss ? "<color=#ff8a7a>BOSS</color> " : "") + en.displayName, 16, UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                        UI.Place(nt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(en.isBoss ? 150 : 116, 40));
                    }
            }
            bool claimed = EventSys.Save(e).firstClaimed.Contains(m.id);
            string rewards = "+" + m.currencyReward + " " + e.currencyName + "s every win, plus gold and hero EXP";
            if (m.firstClearTickets > 0) rewards += "\n" + (claimed ? "<color=#35c48d>Claimed</color> " : "<color=#ffc54a>First clear:</color> ") + m.firstClearTickets + " Summon Tickets";
            if (m.firstClearGems > 0) rewards += "\n" + (claimed ? "<color=#35c48d>Claimed</color> " : "<color=#ffc54a>First clear:</color> ") + m.firstClearGems + " Aether Gems";
            GameRoot.ModalText(md, rewards, 24);
            Widgets.MiniTeam(md, () => { GameRoot.I.CloseModal(); MissionModal(m); });
            int st = Account.Stamina;
            GameRoot.ModalText(md, "Costs <b>" + m.staminaCost + "</b> stamina   ·   you have " + st + " / " + Account.MaxStamina + "   ·   team power " + Game.TeamPower().ToString("N0") + (m.stage != null ? "  (recommended " + m.stage.RecommendedPower.ToString("N0") + ")" : ""), 22, st >= m.staminaCost ? UI.Mute : (Color)new Color32(255, 154, 138, 255));
            if (EventSys.CanSkip(e, m)) SkipRow(md, m);
            var r = GameRoot.ButtonRow(md);
            UI.Size(UI.Button(r, "Start", () => EventSys.Start(e, m)), 240, 66);
            UI.Size(UI.Button(r, "Team", () => GameRoot.I.Navigate(ScreenId.Team), BtnStyle.Dark), 180, 66);
            UI.Size(UI.Button(r, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 180, 66);
        }

        /// <summary>Skip controls for a cleared mission: choose a count, then take the rewards without a battle.</summary>
        void SkipRow(RectTransform md, EventMission m)
        {
            int max = EventSys.MaxSkips(m);
            int count = Mathf.Clamp(1, 1, Mathf.Max(1, max));
            var panel = UI.Image(md, new Color(0, 0, 0, 0.35f), UI.Rounded, "Skip");
            UI.Size(panel, -1, 96);
            var row = UI.Node("Row", panel.transform);
            UI.Fill(row, 20, 0, 20, 0);
            UI.HLayout(row, 12, 0, TextAnchor.MiddleCenter);
            var label = UI.Text(row, "Skip", 26, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(label, 70, 60);
            Button go = null;
            Text countText = null;
            Action refresh = () =>
            {
                countText.text = "×" + count;
                go.GetComponentsInChildren<Text>(true)[0].text = "Skip ×" + count + "  (" + (EventSys.Cost(m) * count) + " stamina)";
                go.interactable = max > 0 && count <= max;
            };
            UI.Size(UI.Button(row, "−", () => { count = Mathf.Max(1, count - 1); refresh(); }, BtnStyle.Dark, 30), 60, 60);
            countText = UI.Text(row, "", 28, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Size(countText, 70, 60);
            UI.Size(UI.Button(row, "+", () => { count = Mathf.Min(Mathf.Max(1, max), count + 1); refresh(); }, BtnStyle.Dark, 30), 60, 60);
            UI.Size(UI.Button(row, "Max", () => { count = Mathf.Max(1, max); refresh(); }, BtnStyle.Dark, 22), 90, 60);
            go = UI.Button(row, "", () =>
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
                UI.Size(UI.Button(br, "Again", () => { GameRoot.I.CloseModal(); MissionModal(m); }, BtnStyle.Dark), 200, 64);
                UI.Size(UI.Button(br, "Done", () => { GameRoot.I.CloseModal(); Rebuild(); }), 200, 64);
                Rebuild();
            }, BtnStyle.Gold, 22);
            UI.Size(go, 420, 60);
            refresh();
            if (max <= 0) GameRoot.ModalText(md, "Not enough stamina to skip.", 20, new Color32(255, 154, 138, 255));
        }

        // ---------- store ----------

        void StoreTab(RectTransform area)
        {
            var content = UI.Scroll(area, 14, 6);
            var hd = UI.Text(content, "Spend " + e.currencyName + "s from event battles, trials and Feather Catch. Stock lasts for the whole event.", 24, UI.Mute);
            UI.Size(hd, -1, 40);
            var list = new List<ShopItem>();
            foreach (var i in e.store) if (i != null && i.enabled) list.Add(i);
            var grid = Widgets.GridOf(content, new Vector2(330, 430), list.Count, 1840);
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
            if (it.icon != null) { var ic = UI.Image(m, Color.white, it.icon, "Icon"); ic.preserveAspect = true; UI.Size(ic, 140, 140); }
            GameRoot.ModalText(m, it.description, 24, UI.Mute);
            GameRoot.ModalText(m, "Exchange for <b>" + it.price.ToString("N0") + " " + e.currencyName + "s</b>?  You have " + EventSys.Currency(e).ToString("N0") + ".", 26);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Exchange", () =>
            {
                GameRoot.I.CloseModal();
                string got = EventSys.Buy(e, it);
                if (got == null) { GameRoot.I.Toast("Not enough " + e.currencyName + "s"); return; }
                AudioManager.I.Sfx("coin"); GameRoot.I.Toast(got);
                Rebuild();
                if (it.kind == ShopItemKind.Selector) AccountScreen.ShowSelector();
            }), 240, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 240, 64);
        }

        // ---------- mini-game: Feather Catch ----------

        void MiniGameTab(RectTransform area)
        {
            var box = UI.Image(area, new Color(0.049f, 0.041f, 0.034f, 0.8f), UI.Rounded, "PlayArea");
            UI.Outline(box, UI.Gold, 3);
            UI.Place(box.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(1180, 700));
            box.gameObject.AddComponent<Mask>();
            var sky = UI.Image(box.transform, Color.white, e.background, "Sky");
            UI.Fill(sky.rectTransform);
            sky.color = new Color(0.75f, 0.7f, 0.75f, 1);
            play = UI.Fill(UI.Node("Play", box.transform));
            var hit = UI.Image(play, new Color(0, 0, 0, 0.001f), UI.White, "Hit");
            UI.Fill(hit.rectTransform);
            hit.raycastTarget = true; // UI.Image ignores touches by default; the drag pad needs them
            tracker = hit.gameObject.AddComponent<DragPad>();

            player = UI.Node("Player", play);
            player.anchorMin = player.anchorMax = new Vector2(0.5f, 0); player.pivot = new Vector2(0.5f, 0);
            player.sizeDelta = new Vector2(130, 130); player.anchoredPosition = new Vector2(0, 14);
            var basket = UI.Image(player, UI.Gold, UI.Circle, "Ring");
            UI.Fill(basket.rectTransform);
            var mask = UI.Image(basket.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(mask.rectTransform, 5, 5, 5, 5);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var face = UI.Image(mask.transform, Color.white, e.featuredHero != null ? e.featuredHero.portrait : null, "Face");
            UI.Fill(face.rectTransform, -6, -14, -6, 2);
            basket.raycastTarget = false; mask.raycastTarget = false; face.raycastTarget = false;
            // ‹ › either side of the icon until the first drag: "move me sideways"
            dragHints = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                var ht = UI.Text(player, i == 0 ? "‹" : "›", 72, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                ht.raycastTarget = false;
                UI.Shadow(ht, 3);
                UI.Place(ht.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -100 : 100, 6), new Vector2(60, 90));
                dragHints[i] = ht;
            }
            playerX = 0;

            scoreText = UI.Text(play, "", 40, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            scoreText.raycastTarget = false;
            UI.Shadow(scoreText, 3);
            UI.Place(scoreText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -16), new Vector2(400, 56));
            timeText = UI.Text(play, "", 30, UI.Ink, TextAnchor.UpperRight, false, FontStyle.Bold);
            timeText.raycastTarget = false;
            UI.Shadow(timeText, 2);
            UI.Place(timeText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(300, 44));
            var barHolder = UI.Node("Time", play);
            UI.Place(barHolder, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(1100, 10));
            timeFill = Widgets.Bar(barHolder, 1, UI.Gold, 10);
            foreach (var g in barHolder.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            UI.Fill(timeFill.transform.parent.GetComponent<RectTransform>());
            flashImg = UI.Image(play, new Color(1, 0.2f, 0.2f, 0), UI.White, "Flash");
            UI.Fill(flashImg.rectTransform);
            flashImg.raycastTarget = false;
            // touch-first instructions on every device (the arrow keys still work on PC, unlisted)
            readyText = UI.Text(play, "Slide your finger left and right to move " + (e.featuredHero != null ? e.featuredHero.ShortName : "the catcher") + ".\nTouch anywhere in the field, no need to cover the icon.\nCatch golden feathers (+1) and rainbow feathers (+3).\nDodge the thorn seeds (−3).", 28, UI.Ink, TextAnchor.MiddleCenter, true);
            readyText.raycastTarget = false;
            UI.Shadow(readyText, 3);
            UI.Place(readyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1000, 200));
            UpdateHud();

            var side = UI.Panel(area);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0); srt.anchorMax = new Vector2(1, 1); srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(640, 0); srt.anchoredPosition = Vector2.zero;
            UI.VLayout(side, 12, 26);
            var t = UI.Text(side.transform, e.miniGameName, 44, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 56);
            var s = EventSys.Save(e);
            var d = UI.Text(side.transform, e.featuredHero != null ? e.featuredHero.ShortName + " is catching the festival feathers before they hit the ground. " + Mathf.RoundToInt(e.miniGameSeconds) + " seconds a round, free to play." : Mathf.RoundToInt(e.miniGameSeconds) + " seconds a round, free to play.", 22, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(d, -1, 66);
            var best = UI.Text(side.transform, "Best score  <b>" + s.bestScore + "</b>", 28, UI.Ink);
            UI.Size(best, -1, 40);
            var rh = UI.Text(side.transform, "One-time rewards", 26, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(rh, -1, 36);
            foreach (var r in e.miniGameRewards)
            {
                if (r == null) continue;
                bool got = s.miniClaimed.Contains(r.score);
                var row = UI.Image(side.transform, got ? new Color(0.2f, 0.45f, 0.3f, 0.5f) : new Color(0, 0, 0, 0.35f), UI.Rounded, "Reward");
                UI.Size(row, -1, 62);
                var rt = UI.Text(row.transform, "Score " + r.score + "   ·   " + EventSys.RewardText(e, r.kind, r.amount), 23, got ? UI.Green : UI.Ink, TextAnchor.MiddleLeft, false, got ? FontStyle.Normal : FontStyle.Bold);
                UI.Fill(rt.rectTransform, 18, 0, 120, 0);
                var st = UI.Text(row.transform, got ? "Claimed" : s.bestScore >= r.score ? "Ready" : "", 21, got ? UI.Green : UI.Gold, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Fill(st.rectTransform, 18, 0, 18, 0);
            }
            var go = UI.Button(side.transform, "Play", StartRound, BtnStyle.Gold, 32);
            UI.Size(go, -1, 76);
        }

        void StartRound()
        {
            if (play == null || playing) return;
            foreach (var dd in drops) if (dd.rt != null) UnityEngine.Object.Destroy(dd.rt.gameObject);
            drops.Clear();
            score = 0; timeLeft = e.miniGameSeconds; spawnAcc = 0; playing = true;
            readyText.gameObject.SetActive(false);
            AudioManager.I.Sfx("click");
            UpdateHud();
        }

        void UpdateHud()
        {
            if (scoreText == null) return;
            scoreText.text = "Score " + score;
            timeText.text = playing ? Mathf.CeilToInt(timeLeft) + "s" : "Best " + EventSys.Save(e).bestScore;
            timeFill.fillAmount = playing ? timeLeft / e.miniGameSeconds : 1;
        }

        static bool Key(KeyCode k) { try { return Input.GetKey(k); } catch (InvalidOperationException) { return false; } }

        public override void Update()
        {
            if (play == null || player == null) return;
            float dt = Time.unscaledDeltaTime;
            float half = play.rect.width / 2f - 70f;
            if (flash > 0) { flash -= dt * 2.5f; flashImg.color = new Color(1, 0.2f, 0.2f, Mathf.Max(0, flash) * 0.35f); }
            float dragged = tracker != null ? tracker.TakeDelta() : 0;
            if (dragHints != null)
            {
                float a = playing ? 0 : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                for (int i = 0; i < dragHints.Length; i++) if (dragHints[i] != null)
                {
                    dragHints[i].color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, a);
                    dragHints[i].rectTransform.anchoredPosition = new Vector2((i == 0 ? -1 : 1) * (100 + 8 * Mathf.Sin(Time.unscaledTime * 4f)), 6);
                }
            }
            if (!playing) return;

            // move: the icon follows the finger's drag 1:1; arrow keys or A/D on a keyboard
            float dir = (Key(KeyCode.LeftArrow) || Key(KeyCode.A) ? -1 : 0) + (Key(KeyCode.RightArrow) || Key(KeyCode.D) ? 1 : 0);
            playerX += dragged + dir * 900f * dt;
            playerX = Mathf.Clamp(playerX, -half, half);
            player.anchoredPosition = new Vector2(playerX, 14);

            float k = 1f - timeLeft / e.miniGameSeconds;
            spawnAcc += dt * Mathf.Lerp(e.spawnRate.x, e.spawnRate.y, k);
            while (spawnAcc >= 1f) { spawnAcc -= 1f; Spawn(Mathf.Lerp(e.fallSpeed.x, e.fallSpeed.y, k), half); }

            float h = play.rect.height;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                var p = d.rt.anchoredPosition;
                p.y -= d.speed * dt;
                d.rt.anchoredPosition = p;
                d.rt.localEulerAngles = new Vector3(0, 0, d.rt.localEulerAngles.z + d.spin * dt);
                if (d.kind == 2) d.img.color = Color.HSVToRGB((Time.unscaledTime * 0.8f + i * 0.1f) % 1f, 0.55f, 1f);
                // the player catches around y 14..144 (bottom-anchored); drops are bottom-anchored too
                if (p.y < 140 && p.y > 20 && Mathf.Abs(p.x - playerX) < 80)
                {
                    Catch(d);
                    UnityEngine.Object.Destroy(d.rt.gameObject);
                    drops.RemoveAt(i);
                }
                else if (p.y < -60)
                {
                    UnityEngine.Object.Destroy(d.rt.gameObject);
                    drops.RemoveAt(i);
                }
            }
            timeLeft -= dt;
            if (timeLeft <= 0) { timeLeft = 0; EndRound(); }
            UpdateHud();
        }

        void Spawn(float speed, float half)
        {
            float r = UnityEngine.Random.value;
            int kind = r < e.thornChance ? 1 : r < e.thornChance + e.rainbowChance ? 2 : 0;
            Image img;
            if (kind == 1)
            {
                img = UI.Image(play, new Color32(120, 40, 50, 255), UI.Star, "Thorn");
                var core = UI.Image(img.transform, new Color32(40, 14, 20, 255), UI.Circle, "Core");
                UI.Place(core.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            }
            else
            {
                img = UI.Image(play, Color.white, e.currencyIcon, kind == 2 ? "Rainbow" : "Feather");
                img.preserveAspect = true;
            }
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
            float size = kind == 2 ? 84 : kind == 1 ? 62 : 70;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-half, half), play.rect.height + 40);
            drops.Add(new Drop { rt = rt, img = img, kind = kind, speed = speed * UnityEngine.Random.Range(0.85f, 1.2f) * (kind == 2 ? 1.15f : 1f), spin = UnityEngine.Random.Range(-120f, 120f) });
        }

        void Catch(Drop d)
        {
            int pts = d.kind == 1 ? -3 : d.kind == 2 ? 3 : 1;
            score = Mathf.Max(0, score + pts);
            AudioManager.I.Sfx(d.kind == 1 ? "hurt" : d.kind == 2 ? "heart" : "coin");
            if (d.kind == 1) flash = 1f;
            var pop = UI.Text(play, (pts > 0 ? "+" : "") + pts, 34, d.kind == 1 ? UI.Red : d.kind == 2 ? UI.Pink : UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            pop.raycastTarget = false;
            UI.Shadow(pop, 2);
            var rt = pop.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(120, 50);
            var start = new Vector2(playerX, 160);
            rt.anchoredPosition = start;
            UI.Tween(0.6f, k => { if (pop == null) return; rt.anchoredPosition = start + new Vector2(0, 70 * k); pop.color = new Color(pop.color.r, pop.color.g, pop.color.b, 1 - k); }, () => { if (pop != null) UnityEngine.Object.Destroy(pop.gameObject); });
            var pr = player;
            UI.Tween(0.18f, k => { if (pr != null) pr.localScale = Vector3.one * (1.12f - 0.12f * k); });
        }

        void EndRound()
        {
            playing = false;
            foreach (var dd in drops) if (dd.rt != null) UnityEngine.Object.Destroy(dd.rt.gameObject);
            drops.Clear();
            int before = EventSys.Save(e).bestScore;
            var lines = EventSys.SubmitScore(e, score);
            AudioManager.I.Sfx(lines.Count > 0 ? "victory" : "coin");
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "Score " + score);
            GameRoot.ModalText(m, score > before ? "New best!" : "Best " + EventSys.Save(e).bestScore, 28, score > before ? UI.Gold : UI.Mute);
            if (lines.Count > 0) GameRoot.ModalText(m, "<b>Rewards</b>\n" + string.Join("\n", lines.ToArray()), 26, UI.Green);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Play again", () => { GameRoot.I.CloseModal(); Rebuild(); StartRound(); }), 240, 64);
            UI.Size(UI.Button(row, "Done", () => { GameRoot.I.CloseModal(); Rebuild(); }, BtnStyle.Dark), 200, 64);
        }

        public override void OnClose() { playing = false; }
    }
}
