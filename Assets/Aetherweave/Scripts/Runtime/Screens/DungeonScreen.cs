using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The daily roguelike dungeon: floors on the left, the run on the right.</summary>
    public class DungeonScreen : GameScreen
    {
        public override AudioClip MusicClip { get { var d = DungeonSys.Dungeon; return d != null ? d.music : null; } }

        public override void Build()
        {
            var d = DungeonSys.Dungeon;
            if (d == null || d.floors.Count == 0) { GameRoot.I.Navigate(ScreenId.Events); return; }
            var st = DungeonSys.State;
            UI.Cover(root, d.background, new Color(0.5f, 0.56f, 0.5f, 1f));
            var dim = UI.Image(root, new Color(0.01f, 0.04f, 0.02f, 0.55f), UI.White, "Dim");
            UI.Fill(dim.rectTransform);
            var title = UI.Text(root, d.displayName, 54, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(title, 3);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(276, -16), new Vector2(Mathf.Min(1100f, GameRoot.Room(276 + 620)), 66));
            var sub = UI.Text(root, d.subtitle + "   ·   One run a day · No stamina · Floors change daily", 24, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(276, -90), new Vector2(1400, 34));
            var back = UI.Button(root, "‹ Towers", EventsScreen.OpenTowers, BtnStyle.Dark, 28);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -20), new Vector2(210, 100));   // top left (27 Dec): the currencies cover the right corner

            // floors
            var colBox = UI.Image(root, new Color(0.03f, 0.06f, 0.04f, 0.85f), UI.Rounded, "Floors");
            UI.Outline(colBox, d.accent, 2);
            var rt = colBox.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = new Vector2(40, 30); rt.offsetMax = new Vector2(520, -136);
            var col = UI.Scroll(rt, 8, 12);
            for (int i = d.floors.Count - 1; i >= 0; i--)
            {
                var stg = DungeonSys.Floor(i);
                bool done = i < st.cleared, current = st.started && !st.finished && i == st.cleared, boss = d.floors[i].boss != null;
                Color bg = current ? new Color(d.accent.r * 0.4f, d.accent.g * 0.4f, d.accent.b * 0.4f, 0.95f) : done ? new Color(0.12f, 0.2f, 0.16f, 0.9f) : new Color(0.07f, 0.08f, 0.08f, 0.9f);
                var plate = UI.Image(col, bg, UI.Rounded, "Floor" + (i + 1));
                UI.Size(plate, -1, boss ? 84 : 68);
                if (current) UI.Outline(plate, d.accent, 3); else if (boss) UI.Outline(plate, new Color32(232, 84, 64, 200), 2);
                var num = UI.Text(plate.transform, (i + 1).ToString(), 32, done || current ? UI.Gold : UI.Mute, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(num.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(64, 60));
                var nm = UI.Text(plate.transform, "Floor " + (i + 1) + (boss ? "  ·  <color=#ff8a7a>Guardian</color>" : "") + "\n<size=17><color=#cbb99e>Enemy level " + (stg != null ? stg.level : 0) + " · relic " + OddsShort(d, i + 1) + "</color></size>", 21, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Fill(nm.rectTransform, 78, 4, 110, 4);
                var s2 = UI.Text(plate.transform, done ? "Cleared" : current ? "Next" : "", 19, done ? UI.Green : UI.Gold, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Fill(s2.rectTransform, 0, 0, 14, 0);
            }

            // run panel
            var panel = UI.Image(root, new Color(0.03f, 0.05f, 0.04f, 0.88f), UI.Rounded, "Run");
            UI.Outline(panel, d.accent, 2);
            var pr = panel.rectTransform;
            pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 1);
            pr.offsetMin = new Vector2(550, 30); pr.offsetMax = new Vector2(-40, -136);
            var body = UI.Scroll(pr, 12, 24);
            if (!st.started) BuildIntro(body, d);
            else BuildRun(body, d, st);
        }

        static string OddsShort(DungeonData d, int cleared)
        {
            if (cleared >= d.floors.Count) return "5★";
            if (cleared <= 5) return "3★";
            int c5 = cleared < d.chance5.Length ? Mathf.RoundToInt(d.chance5[cleared] * 100) : 0, c4 = cleared < d.chance4.Length ? Mathf.RoundToInt(d.chance4[cleared] * 100) : 0;
            return "5★ " + c5 + "% · 4★ " + c4 + "%";
        }

        void BuildIntro(RectTransform body, DungeonData d)
        {
            var h = UI.Text(body, "Today's descent", 38, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(h, -1, 54);
            var t = UI.Text(body, d.description + "\n\n• Fight " + d.floors.Count + " battles back to back. HP and energy carry over; fallen heroes stay down.\n• After each floor, choose 1 of " + d.choices + " blessings.\n• When the run ends you get one relic: 3★ for floors 1–5, rising 4★/5★ odds after floor 5, a guaranteed 5★ for clearing all " + d.floors.Count + ". Its type (Charm, Talisman, Idol or Locket) usually suits your team's classes.\n• One run a day. Floors reset at midnight.", 23, UI.Ink);
            UI.Size(t, -1, 260);
            var th = UI.Text(body, "Team for this run", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(th, -1, 44);
            Widgets.MiniTeam(body, Rebuild);
            var row = Widgets.Row(body, 104, 16);
            var b = UI.Button(row, "Begin the descent", () => { if (DungeonSys.Start()) { AudioManager.I.Sfx("buff"); DungeonSys.Fight(); } }, BtnStyle.Gold, 32);
            UI.Size(b, 460, 104);
            b.interactable = Game.Team().Count > 0;
        }

        void BuildRun(RectTransform body, DungeonData d, DungeonSave st)
        {
            string head = st.finished ? (st.cleared >= d.floors.Count ? "Dungeon conquered!" : "Run over · " + st.cleared + " / " + d.floors.Count + " floors") : "Floor " + (st.cleared + 1) + " of " + d.floors.Count;
            var h = UI.Text(body, head, 40, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(h, -1, 56);
            // team status
            var tr = Widgets.Row(body, 230, 14);
            for (int i = 0; i < st.team.Count; i++)
            {
                var c = Game.DB.Character(st.team[i]);
                if (c == null) continue;
                var box = UI.Node("Hero", tr); UI.Size(box, 180, 230); UI.VLayout(box, 6);
                // HeroCard returns null when the card isn't tappable, so take the card from the box
                Widgets.HeroCard(box, c, null);
                var card = (RectTransform)box.GetChild(box.childCount - 1);
                UI.Size(card, 170, 190);
                if (st.hp[i] <= 0) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.35f; }
                var bh = UI.Node("Bar", box); UI.Size(bh, 170, 12);
                var bar = Widgets.Bar(bh, st.hp[i], st.hp[i] > 0.5f ? UI.Green : st.hp[i] > 0 ? UI.Gold : UI.Red, 12);
                UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
                var ht = UI.Text(box, st.hp[i] <= 0 ? "Fallen" : Mathf.RoundToInt(st.hp[i] * 100) + "% HP", 18, st.hp[i] <= 0 ? UI.Red : UI.Ink, TextAnchor.MiddleCenter);
                UI.Size(ht, 170, 22);
            }
            // blessings
            var bl = UI.Text(body, "Blessings", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(bl, -1, 42);
            var counts = new Dictionary<int, int>();
            foreach (var x in st.blessings) { int n; counts.TryGetValue(x, out n); counts[x] = n + 1; }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add(DungeonSys.Describe((Blessing)kv.Key).Split('|')[0] + (kv.Value > 1 ? " ×" + kv.Value : ""));
            var bt = UI.Text(body, parts.Count > 0 ? string.Join("  ·  ", parts.ToArray()) + "  ›" : "None yet.", 23, UI.Ink); UI.Size(bt, -1, 40);
            if (counts.Count > 0)
            {
                // tap: what each blessing does (owner, 22 Dec)
                var lines = new List<string>();
                foreach (var kv in counts) { var d2 = DungeonSys.Describe((Blessing)kv.Key).Split('|'); lines.Add("<b>" + d2[0] + (kv.Value > 1 ? " ×" + kv.Value : "") + "</b>  <size=20>" + (d2.Length > 1 ? d2[1] : "") + "</size>"); }
                HeroInfoPopups.TapArea(bt, () => HeroInfoPopups.Card("Blessings", UI.GoldBright, "This run", string.Join("\n", lines.ToArray()), "They last until the run ends. A blessing taken twice stacks.", 40 + 44 * lines.Count));
            }

            if (st.finished)
            {
                // the result: today's relic as a card (or why there isn't one)
                var r = Relics.Item(st.relicUid);
                var rc = UI.Panel(body, new Color32(33, 27, 23, 240));
                UI.Size(rc, -1, 140);
                if (r != null)
                {
                    UI.Outline(rc, UI.RarityColor(r.rarity), 3);
                    var glow = UI.Image(rc.transform, UI.RarityColor(r.rarity) * new Color(1, 1, 1, 0.3f), UI.Soft, "Glow");
                    UI.Place(glow.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80, 0), new Vector2(200, 200));
                    var ic = UI.Image(rc.transform, Relics.Tint(r), Relics.Icon(r), "Relic"); ic.preserveAspect = true;
                    UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80, 0), new Vector2(110, 110));
                    var rt = UI.Text(rc.transform, "<size=20><color=#cbb99e>Today's relic</color></size>\n" + HeroDetailScreen.RelicLine(r), 26, UI.Ink, TextAnchor.MiddleLeft);
                    UI.Fill(rt.rectTransform, 160, 8, 16, 8);
                    UI.Hold(rc, () => GameRoot.I.Info(r.name, Relics.Icon(r), Relics.Tint(r), HeroDetailScreen.RelicLine(r) + "\n\nEquip it from the Relic dropdown on any hero's Stats tab."));
                }
                else
                {
                    var rt = UI.Text(rc.transform, "<b>No relic today</b>\n<size=22><color=#cbb99e>A relic needs at least one cleared floor. Level up your team or try a Healer or Guardian, then come back tomorrow.</color></size>", 26, UI.Ink, TextAnchor.MiddleLeft);
                    UI.Fill(rt.rectTransform, 24, 8, 16, 8);
                }
                var nt = UI.Text(body, "The dungeon reshapes itself at midnight.", 22, UI.Mute); UI.Size(nt, -1, 34);
                var frow = Widgets.Row(body, 104, 16);
                if (r != null) UI.Size(UI.Button(frow, "Equip it on a hero", () => GameRoot.I.Navigate(ScreenId.Heroes), BtnStyle.Dark, 28), 380, 104);
                return;
            }
            var odds = UI.Text(body, "If the run ended now: " + (st.cleared == 0 ? "no relic" : OddsShort(d, st.cleared) + " relic") + ".", 22, UI.Mute); UI.Size(odds, -1, 34);
            var row = Widgets.Row(body, 104, 16);
            if (st.offer.Count > 0)
                UI.Size(UI.Button(row, "Choose a blessing", () => ShowBlessings(false), BtnStyle.Gold, 30), 420, 104);
            else
            {
                var b = UI.Button(row, "Fight floor " + (st.cleared + 1), DungeonSys.Fight, BtnStyle.Gold, 30);
                UI.Size(b, 380, 104);
                b.interactable = DungeonSys.Alive > 0;
            }
            UI.Size(UI.Button(row, "End run", () => GameRoot.I.Confirm("End today's run?", "You keep the relic for " + st.cleared + " cleared floor" + (st.cleared == 1 ? "" : "s") + ". You can't start again until tomorrow.", "End run", () => { DungeonSys.Finish(); ShowResult(); }), BtnStyle.Dark, 28), 240, 104);
        }

        /// <summary>The pick-one-of-three blessing modal. After a battle it leads on to the next floor.</summary>
        public static void ShowBlessings(bool fromBattle)
        {
            var st = DungeonSys.State;
            if (st.offer.Count == 0) { GameRoot.I.Navigate(ScreenId.Dungeon); return; }
            var d = DungeonSys.Dungeon;
            var m = GameRoot.I.Modal(1300);
            var t = GameRoot.ModalTitle(m, "Floor " + st.cleared + " cleared");
            if (fromBattle) t.fontSize = 58;
            GameRoot.ModalText(m, "Choose a blessing for the rest of the run.  Heroes standing: " + DungeonSys.Alive + " / " + st.team.Count, 24, UI.Mute);
            var row = UI.Node("Choices", m); UI.Size(row, -1, 380);
            UI.HLayout(row, 20);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            foreach (var b in st.offer)
            {
                int pick = b;
                var parts = DungeonSys.Describe((Blessing)b).Split('|');
                var card = UI.Image(row, new Color32(22, 34, 26, 255), UI.Rounded, "Blessing");
                UI.Size(card, 380, 376);
                UI.Outline(card, d.accent, 3);
                var glow = UI.Image(card.transform, d.accent * new Color(1, 1, 1, 0.3f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(240, 160));
                var ic = UI.Image(card.transform, d.accent, UI.Diamond, "Icon");
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(70, 70));
                var nm = UI.Text(card.transform, parts[0], 32, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(330, 44));
                var ds = UI.Text(card.transform, parts.Length > 1 ? parts[1] : "", 22, UI.Ink, TextAnchor.UpperCenter);
                UI.Place(ds.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(320, 70));
                var bb = UI.Button(card.transform, "Take", () =>
                {
                    DungeonSys.Choose(pick);
                    AudioManager.I.Sfx("buff");
                    GameRoot.I.CloseAllModals();
                    if (fromBattle) NextPrompt(); else GameRoot.I.RefreshScreen();
                }, BtnStyle.Gold, 30);
                UI.Place(bb.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(300, 100));
            }
        }

        static void NextPrompt()
        {
            var st = DungeonSys.State;
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, "Onward?");
            GameRoot.ModalText(m, "Floor " + (st.cleared + 1) + " awaits. Heroes standing: " + DungeonSys.Alive + " / " + st.team.Count + ".", 26);
            var row = GameRoot.ButtonRow(m);
            var b = UI.Button(row, "Next floor", DungeonSys.Fight);
            UI.Size(b, 260, 68);
            b.interactable = DungeonSys.Alive > 0;
            UI.Size(UI.Button(row, "Catch a breath", () => GameRoot.I.Navigate(ScreenId.Dungeon), BtnStyle.Dark), 260, 68);
        }

        public static void ShowResult(List<ResultsUI.Hero> party = null, ResultsUI.Fight fight = null)
        {
            var st = DungeonSys.State;
            var d = DungeonSys.Dungeon;
            var r = Relics.Item(st.relicUid);
            bool conquered = st.cleared >= d.floors.Count;
            var rewards = new List<ResultsUI.Reward>();
            var notes = new List<string>();
            if (r != null)
            {
                rewards.Add(new ResultsUI.Reward(Relics.Icon(r), Color.white, r.rarity + "★ relic", "Kept"));
                notes.Add(HeroDetailScreen.RelicLine(r));
                AudioManager.I.Sfx(r.rarity >= 5 ? "reveal5" : "buff");
            }
            else notes.Add("No relic today. Clear at least one floor to earn one.");
            notes.Add("A new descent opens at midnight.");
            if (fight != null && st.cleared == 0)
            {
                // the day's news goes first among the cards of a loss
                if (fight.tips.Count > 2) fight.tips.RemoveRange(2, fight.tips.Count - 2);
                fight.tips.Insert(0, new ResultsUI.Tip { icon = Resources.Load<Sprite>("UI/Relic/sym_lock"), title = "No relic today", text = "Clear at least one floor to earn one. A new descent opens at midnight." });
            }
            var parent = GameRoot.I.Current != null ? GameRoot.I.Current.root : null;
            if (parent == null) { GameRoot.I.Navigate(ScreenId.Dungeon); return; }
            ResultsUI.Show(parent, conquered || st.cleared > 0, conquered ? "Conquered" : "Descent ends",
                d.displayName + "  ·  " + st.cleared + " / " + d.floors.Count + " floors cleared", party, rewards, notes,
                default(ResultsUI.Btn), default(ResultsUI.Btn), new ResultsUI.Btn("Continue", () => GameRoot.I.Navigate(ScreenId.Dungeon)), -1, null, null, null, fight);
        }
    }
}
