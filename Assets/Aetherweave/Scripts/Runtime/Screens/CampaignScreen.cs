using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public partial class CampaignScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return Game.DB.CampaignMusic; } }

        public override void Build()
        {
            var content = UI.Scroll(root, 18, 36);
            int power = Game.TeamPower();
            // owner, 23 Dec: Events left the top bar and opens from here, at the very top (the red woven banner it wore there)
            var evRow = Widgets.Row(content, 100, 14);
            var ev = UI.Button(evRow, "Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Banner, 30);
            UI.Size(ev, 300, 100);
            var evIcon = Game.DB.MenuIcon("nav_events");
            if (evIcon != null) UI.IconLabel(ev, evIcon, 76);
            var evText = ev.GetComponentInChildren<Text>(true);
            if (evText != null) evText.color = UI.Parchment;   // light on the red banner
            Unlocks.Badge(ev, Feature.Events);
            // owner, 27 Dec: Story opens on the 3D map; this list is the map's "Mission list" button, and leads back to it
            FromList = true;
            UI.Size(UI.Button(evRow, "3D map", () => GameRoot.I.Navigate(ScreenId.CampaignMap3D), BtnStyle.Dark, 30), 280, 100);
            UI.Size(UI.Text(content, "Team power " + power.ToString("N0") + ". The first win of each battle awards " + (Game.DB.battle.firstClearGems + Game.DB.battle.threeStarGems) + " Aether Gems and double hero EXP, and can unlock new features.", 24, UI.Mute), -1, GameRoot.Room(72) < 1900f ? 68 : 36);
            var stages = Game.DB.stages;
            int chapters = 0;
            foreach (var s in stages) if (s != null) chapters = Mathf.Max(chapters, s.chapter + 1);
            // one chapter at a time, opening on the one you are in (Kyle, 27 Dec: easier on a phone than one very long list)
            int now = Current(stages);
            if (chapter < 0 || chapterFor != now || Tutorial.Active) { chapter = now; chapterFor = now; }
            chapter = Mathf.Clamp(chapter, 0, Mathf.Max(0, chapters - 1));
            var pick = Widgets.Row(content, 108, 12);
            var prev = UI.Button(pick, "‹", () => { chapter--; Rebuild(); }, BtnStyle.Dark, 44); UI.Size(prev, 120, 108); prev.interactable = chapter > 0;
            var all = UI.Button(pick, Game.DB.ChapterName(chapter), () => Chapters(chapters, now), BtnStyle.Dark, 34); UI.Size(all, -1, 108, 1);
            var next = UI.Button(pick, "›", () => { chapter++; Rebuild(); }, BtnStyle.Dark, 44); UI.Size(next, 120, 108); next.interactable = chapter < chapters - 1;
            var list = new List<int>();
            for (int i = 0; i < stages.Count; i++) if (stages[i] != null && stages[i].chapter == chapter) list.Add(i);
            int cols = Widgets.Across(344, 18, 96);
            float cardW = Mathf.Floor((GameRoot.Room(96) - (cols - 1) * 18f) / cols);
            var grid = Widgets.GridCols(content, new Vector2(cardW, 226), list.Count, cols, 18);
            foreach (int i in list) StageCard(grid, i, power, cardW);
        }

        [AutoStaticsCleanup] static int chapter = -1, chapterFor = -1;   // the chapter shown, and the one you were in when it was picked

        /// <summary>The chapter you are in: the first open stage not won yet, else the last open one.</summary>
        static int Current(List<StageData> stages)
        {
            int last = 0;
            for (int i = 0; i < stages.Count; i++)
            {
                if (stages[i] == null || !Game.IsStageOpen(i)) continue;
                last = stages[i].chapter;
                if (!Game.Save.cleared.Contains(stages[i].id)) return last;
            }
            return last;
        }

        /// <summary>Every chapter as a big button, with how far you are in it.</summary>
        void Chapters(int count, int now)
        {
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Chapters");
            int rows = (count + 1) / 2;
            var holder = UI.Node("List", m); UI.Size(holder, -1, Mathf.Min(690f, rows * 112f));
            var content = UI.Scroll(holder, 10, 0);
            var grid = Widgets.GridCols(content, new Vector2(700, 100), count, 2, 12);
            for (int ch = 0; ch < count; ch++)
            {
                int k = ch, done = 0, of = 0;
                foreach (var s in Game.DB.stages) if (s != null && s.chapter == ch) { of++; if (Game.Save.cleared.Contains(s.id)) done++; }
                var b = UI.Button(grid, Game.DB.ChapterName(ch) + "   <size=22>" + (done == 0 && ch > now ? "locked" : done + " / " + of) + "</size>", () => { chapter = k; chapterFor = now; GameRoot.I.CloseModal(); Rebuild(); }, ch == chapter ? BtnStyle.Gold : BtnStyle.Dark, 28);
                if (ch > now) { var cg = b.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f; }
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 260, 100);
        }

        /// <summary>One stage of the list (Kyle, 29 Dec: the words sat on the gold frame). Three lines well inside the frame:
        /// its number and how it stands, its name, then the enemies' elements and the power it asks for.</summary>
        void StageCard(Transform grid, int index, int power, float w)
        {
            const float padX = 34f;
            var s = Game.DB.stages[index];
            bool open = Game.IsStageOpen(index), cleared = Game.Save.cleared.Contains(s.id), isNext = index == NextIndex();
            float room = w - padX * 2f;
            var card = UI.Panel(grid, open ? UI.PanelColor : new Color(0.1f, 0.083f, 0.07f, 0.8f));
            if (isNext) UI.Trim(card, UI.GoldBright);   // the one to play now glows
            ResultsUI.Line(card.transform, s.id + (s.isBoss ? "  ·  <color=#ff8a78>Boss</color>" : ""), 32, open ? UI.Gold : UI.Mute, padX, 30, room * 0.6f, 40, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            string status = cleared ? "<color=#35c48d>Cleared</color>" : !open ? "Locked" : isNext ? "<color=#ffc54a>Next</color>" : "";
            if (status != "") ResultsUI.Line(card.transform, status, 28, UI.Mute, padX + room * 0.6f, 30, room * 0.4f, 40, false, TextAnchor.MiddleRight).fontStyle = FontStyle.Bold;
            ResultsUI.Line(card.transform, s.displayName, 34, open ? UI.Ink : UI.Mute, padX, 74, room, 74, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            var seen = new HashSet<Element>();
            float x = padX;
            foreach (var wave in s.waves) foreach (var e in wave.enemies)
                if (e != null && seen.Add(e.element))
                {
                    var ic = UI.ElementIcon(card.transform, e.element, 38); ic.raycastTarget = false;
                    ResultsUI.At(ic.rectTransform, x, 155, 38, 38); x += 44;
                }
            bool duel = StageRules.IsSolo(s);   // one hero against his own mark, not the team's
            int need = duel ? StageRules.SoloRecommended(s) : s.RecommendedPower;
            if (duel) power = StageRules.SoloPower(s);
            ResultsUI.Line(card.transform, s.waves.Count == 0 ? "Story" : "Power " + need.ToString("N0"), 28, s.waves.Count == 0 || power >= need ? UI.Mute : (Color)new Color32(255, 154, 138, 255),
                x, 152, w - padX - x, 44, false, s.waves.Count == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            if (open) TutorialCoach.Mark("stage_" + s.id, UI.Click(card, () =>
            {
                if (Waiting()) return;
                Prepare(s);
            }));
        }

        [AutoStaticsCleanup] public static bool playIntro = true;

        /// <summary>The mission list was the last Story view open: a battle or scene started from it comes back to it.</summary>
        [AutoStaticsCleanup] public static bool FromList;

        /// <summary>Whether a way to the Story screen leads to the 3D map (owner, 27 Dec: the map is the standard): not when the
        /// list is asked for (arg "list"), when Settings > 3D story map is off, or when coming back to the list it left from.</summary>
        public static bool OpensMap(object arg, ScreenId from)
        {
            if (!Settings.StoryMap || arg as string == "list") return false;
            return !(FromList && (from == ScreenId.Campaign || from == ScreenId.Battle));
        }

        /// <summary>The map's "Mission list" button.</summary>
        public static void OpenList() { Return3D = Return3DFor = ScreenId.Campaign; GameRoot.I.Navigate(ScreenId.Campaign, "list"); }

        /// <summary>The first open stage not won yet (its place in the list, -1: every one is won).</summary>
        public static int NextIndex()
        {
            var st = Game.DB.stages;
            for (int i = 0; i < st.Count; i++) if (st[i] != null && Game.IsStageOpen(i) && !Game.Save.cleared.Contains(st[i].id)) return i;
            return -1;
        }

        /// <summary>During the tutorial, new features are shown before the next stage: says so, and true while one waits.</summary>
        public static bool Waiting()
        {
            if (TutorialCoach.I == null || !TutorialCoach.I.Pending()) return false;
            GameRoot.I.Toast("Tezca has something new to show you first");
            return true;
        }

        /// <summary>Set when a stage is started from a 3D campaign screen (the war room or the patolli board); the game's
        /// "back to the Campaign" then goes back there. Cleared on leaving it yourself or going anywhere but a battle.</summary>
        [AutoStaticsCleanup] public static ScreenId Return3D = ScreenId.Campaign, Return3DFor = ScreenId.Campaign;

        /// <summary>From now until you go elsewhere, the game's way back to <paramref name="from"/> leads to <paramref name="map"/>.</summary>
        public static void ReturnTo(ScreenId map, ScreenId from) { Return3D = map; Return3DFor = from; }

        public static void Prepare(StageData s)   // also the war room's stage card
        {
            if (s.waves.Count == 0) { PrepareStory(s); return; }
            StageRules.Focus(s);   // a trial fighter picked for another stage is forgotten
            // Kyle, 28 Dec, from the picture he approved: enemies with their weakness, who joins, the team as cards, a big Battle
            bool extras = StageRules.RequiredLine(s) != null || StageRules.Offers(s).Count > 0 || StageRules.GoalLine(s) != null;   // more rows to come: the smaller team strip
            const float CardW = 1520f;
            var m = GameRoot.I.Modal(CardW);
            { var ml = m.GetComponent<VerticalLayoutGroup>(); if (ml != null) ml.spacing = 12; }
            GameRoot.ModalTitle(m, s.id + " · " + s.displayName);
            GameRoot.ModalText(m, s.waves.Count + (s.waves.Count == 1 ? " wave" : " waves") + " · enemy level " + s.level, 24, UI.Mute);
            EnemyRow(m, s, CardW - 80f);
            // your team's power against the stage's recommended power: green when ready, amber when close, red when under
            var solo = StageRules.SoloHero(s);   // Chapter XI's duels: one hero alone, the team isn't used
            int tp = solo != null ? StageRules.SoloPower(s) : StageRules.TeamPower(s), rp = solo != null ? StageRules.SoloRecommended(s) : s.RecommendedPower;
            float ratio = rp > 0 ? tp / (float)rp : 1f;
            string col = ratio >= 1f ? "#7fe08a" : ratio >= 0.8f ? "#ffc54a" : "#ff8a7a";
            var headRow = Widgets.Row(m, 42, 12);
            UI.Size(UI.Text(headRow, solo != null ? solo.ShortName : "Your team", 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), 440, 42);
            var tt = UI.Text(headRow, "Power <color=" + col + ">" + tp.ToString("N0") + "</color>  <color=#cbb99e>·  recommended " + rp.ToString("N0") + "</color>  <color=" + col + ">" + (ratio >= 1f ? "✓ Ready" : ratio >= 0.8f ? "Close fight" : "Too weak") + "</color>", 29, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Size(tt, 0, 42, 1);
            tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 20; tt.resizeTextMaxSize = 29; tt.verticalOverflow = VerticalWrapMode.Truncate;
            if (ratio < 1f)
            {
                string advice = ratio >= 0.8f ? "A close fight: it can be won, but levels, ascension or a better weapon would make it safer."
                              : "Your team is under-powered here. Train or ascend your heroes, equip weapons, or swap in stronger heroes first.";
                var adv = UI.Text(m, advice, 24, new Color32(255, 200, 150, 255), TextAnchor.MiddleLeft);
                UI.Size(adv, -1, 34); adv.resizeTextForBestFit = true; adv.resizeTextMinSize = 17; adv.resizeTextMaxSize = adv.fontSize; adv.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var team = Game.Team();
            string problem = StageRules.TeamProblem(s);   // a split team: who fought its pair can't fight here
            string story = StageRules.RequiredLine(s);   // the story's own fighter: which copy of him fights, and why
            var offers = StageRules.Offers(s);
            if (story != null || offers.Count > 0)
            {
                var vl = m.GetComponent<VerticalLayoutGroup>();
                if (vl != null) vl.spacing = 10;   // one row more: the card still fits a short screen
            }
            if (story != null)
            {
                var du = UI.Text(m, story, 24, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Size(du, -1, 40);
            }
            string goal = StageRules.GoalLine(s);   // a fight that is won before the boss falls says so
            if (goal != null) UI.Size(UI.Text(m, goal, 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 36);
            if (solo == null)
            {
                System.Action again = () => { GameRoot.I.CloseModal(); Prepare(s); };
                var mini = Widgets.MiniTeam(m, again, c => StageRules.Allowed(s, c), "Fought " + s.excludeTeamOf, s, !extras);
                if (offers.Count > 0) LoanRow(m, s, offers, again, mini);
                else if (story != null) { var so = SitsOutLine(s); if (so != null) UI.Size(UI.Text(m, so, 20, UI.Mute, TextAnchor.MiddleLeft), -1, 30); }
                if (problem != null) { var pt = UI.Text(m, problem, 21, new Color32(255, 154, 138, 255), TextAnchor.MiddleLeft); UI.Size(pt, -1, 30); }
            }
            if (s.introScene != null) playIntro = !Game.Save.seenIntros.Contains(s.id);
            var br = GameRoot.ButtonRow(m);
            UI.Size(br, -1, 124);
            UI.Size(UI.Button(br, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 32), 290, 112);
            Button toggle = null;
            if (s.introScene != null)
            {
                // the scene before the fight: on the first time, off after that (Edit team is in the team strip above)
                toggle = UI.Button(br, IntroLabel(s), null, BtnStyle.Dark, 28);
                UI.Size(toggle, 380, 112);
                toggle.onClick.AddListener(() => { playIntro = !playIntro; toggle.GetComponentsInChildren<Text>(true)[0].text = IntroLabel(s); });
            }
            UI.Size(UI.Node("Gap", br), 0, 10, 1);
            var go = UI.Button(br, "Battle", () => { GameRoot.I.CloseModal(); StartStage(s, s.introScene != null && playIntro); }, BtnStyle.Gold, 48);
            UI.Size(go, 560, 124);
            go.interactable = solo != null || (team.Count > 0 && problem == null);
            TutorialCoach.Mark("stage_battle", go);
        }

        /// <summary>The enemies, each with its picture, name and weakness (tap for more), and beside them who joins on the first clear.</summary>
        static void EnemyRow(RectTransform m, StageData s, float width)
        {
            const float H = 176f, Gap = 14f;
            var seen = new List<EnemyData>();
            foreach (var w in s.waves) foreach (var e in w.enemies) if (e != null && !seen.Contains(e)) seen.Add(e);
            string line = MissionHeroes.Line(s);
            float joinW = line != null ? (seen.Count > 3 ? 360f : 520f) : 0f;
            float cell = Mathf.Min(350f, (width - (line != null ? joinW + Gap : 0f) - Gap * Mathf.Max(0, seen.Count - 1)) / Mathf.Max(1, seen.Count));
            bool wide = cell >= 290f;   // room for the name and weakness beside the picture; else under it
            var row = Widgets.Row(m, H, Gap);
            foreach (var e in seen)
            {
                var en = e;
                var card = UI.Image(row, UI.PanelColor, UI.RoundedSmall, e.id);
                UI.Trim(card, e.isBoss ? (Color)UI.Red : UI.SandstoneDark);
                UI.Size(card, cell, H);
                float p = wide ? 136f : 96f;
                var fr = UI.Image(card.transform, e.isBoss ? (Color)new Color32(232, 64, 58, 255) : ElementInfo.Color(e.element), UI.White, "Frame"); fr.raycastTarget = false;
                if (wide) UI.Place(fr.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(p, p));
                else UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(p, p));
                var pb = Widgets.PortraitBox(fr.transform, e.portrait, e.tint);
                UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                var ei = UI.ElementIcon(fr.transform, e.element, wide ? 40 : 32);
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), wide ? new Vector2(40, 40) : new Vector2(32, 32));
                var weak = new List<string>();
                foreach (Element a in System.Enum.GetValues(typeof(Element))) if (ElementInfo.Beats(a, e.element)) weak.Add(ElementInfo.Name(a));
                string name = (e.isBoss ? "<color=#ff8a7a>Boss</color>  " : "") + "<b>" + e.displayName + "</b>";
                var nt = UI.Text(card.transform, wide ? name + (weak.Count > 0 ? "\n<size=24><color=#35c48d>Weak to " + string.Join(", ", weak.ToArray()) + "</color></size>" : "") : name, 28, UI.Ink, wide ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                if (wide) UI.Fill(nt.rectTransform, 20 + p + 16, 14, 18, 14);
                else { nt.rectTransform.anchorMin = Vector2.zero; nt.rectTransform.anchorMax = new Vector2(1, 0); nt.rectTransform.offsetMin = new Vector2(12, 12); nt.rectTransform.offsetMax = new Vector2(-12, 60); }
                nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 15; nt.resizeTextMaxSize = 28; nt.verticalOverflow = VerticalWrapMode.Truncate;
                HeroInfoPopups.TapArea(card, () => HeroInfoPopups.ShowEnemy(en)); // tap: its weakness, trait and special
            }
            if (line == null) return;
            UI.Size(UI.Node("Gap", row), 0, 10, 1);
            var join = UI.Image(row, UI.Panel2, UI.RoundedSmall, "Joins");
            UI.Trim(join, Color.white);
            UI.Size(join, joinW, H);
            var who = MissionHeroes.For(s); float x = 20f; int faces = Mathf.Min(who.Count, seen.Count > 3 ? 1 : 2);
            for (int i = 0; i < faces; i++)
            {
                if (who[i].portrait == null) continue;
                var c = who[i];
                var fr = UI.Image(join.transform, UI.RarityColor(c.rarity), UI.White, "Face");
                UI.Place(fr.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(112, 136));
                UI.Fill(Widgets.PortraitBox(fr.transform, c.portrait, Color.white).rectTransform, 3, 3, 3, 3);
                HeroInfoPopups.TapArea(fr, () => HeroInfoPopups.ShowHero(c));
                x += 122f;
            }
            var jt = UI.Text(join.transform, "<color=#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + "><b>First clear</b></color>\n" + line.Replace("First clear: ", "") + "!", 28, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(jt.rectTransform, x + 6f, 14, 20, 14);
            jt.resizeTextForBestFit = true; jt.resizeTextMinSize = 17; jt.resizeTextMaxSize = 28; jt.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Who joins on the first clear (MissionHeroes), on the mission's card.</summary>
        static void JoinLine(RectTransform m, StageData s)
        {
            var line = MissionHeroes.Line(s);
            if (line != null) UI.Size(UI.Text(m, line, 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 36);
        }

        /// <summary>Who gives up his place to the lent or required hero, and how to change it (null: nobody has to).</summary>
        static string SitsOutLine(StageData s)
        {
            CharacterData sitsOut;
            StageRules.Lineup(s, out sitsOut);
            return sitsOut == null ? null : sitsOut.ShortName + " sits out. Tap a hero to swap.";
        }

        /// <summary>Who sits out for the borrowed heroes: "Cuica and Renzo sit out." (null: nobody).</summary>
        static string OutsLine(StageData s)
        {
            var outs = new List<CharacterData>();
            StageRules.Lineup(s, outs);
            if (outs.Count == 0) return null;
            string names = outs[0].ShortName;
            for (int i = 1; i < outs.Count; i++) names += (i == outs.Count - 1 ? " and " : ", ") + outs[i].ShortName;
            return names + (outs.Count == 1 ? " sits out." : " sit out.");
        }

        /// <summary>The trial fighters on offer (several at once since 28 Dec, Kyle): tap one to borrow him for this fight, again to send
        /// him back, or hold his portrait and drag it onto the team above (Widgets.MiniTeam, the row built just before this one).</summary>
        public static void LoanRow(RectTransform m, StageData s, List<CharacterData> offers, System.Action again, RectTransform team = null)
        {
            var picked = StageRules.AllPicked(s);
            var row = Widgets.Row(m, 100, 12);
            var head = UI.Text(row, "<b>Trial fighters</b>\n<size=18><color=#cbb99e>" + (picked.Count == 0 ? "Tap to borrow, or hold and drag onto your team." : OutsLine(s) ?? (picked.Count == 1 ? "He joins your team." : "They join your team.")) + "</color></size>", 26, UI.GoldLight, TextAnchor.MiddleLeft);
            UI.Size(head, 270, 100);
            var drop = team != null ? team.GetComponent<MiniTeamDrop>() : null;
            foreach (var o in offers)
            {
                var c = o; bool on = picked.Contains(c);
                var card = UI.Image(row, on ? UI.Panel2 : UI.Obsidian, UI.RoundedSmall, "Loan_" + c.id);
                UI.Size(card, 250, 100);
                UI.Trim(card, on ? UI.Gold : UI.SandstoneDark, true);
                var pb = Widgets.PortraitBox(card.transform, c.GetPortrait(0), c.GetTint(0));
                UI.Place(pb.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(70, 80));
                var ei = UI.ElementIcon(card.transform, c.element, 24);
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(24, 24));
                var t = UI.Text(card.transform, "<b>" + c.ShortName + "</b>\n<size=18><color=#cbb99e>On loan, Lv " + StageRules.LoanLevel(s) + "</color></size>", 22, on ? UI.GoldLight : UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 90, 6, 8, 6);
                UI.Click(card, () => { if (on) StageRules.Unpick(s, c); else StageRules.Pick(s, c); again(); });
                if (drop != null) drop.Drag(card.gameObject, c.id, -1, pb.rectTransform, 1.7f, slot => { if (slot < 0) return; StageRules.PlaceLoan(s, c, slot); AudioManager.I.Sfx("click"); again(); });
            }
            if (picked.Count > 0) UI.Size(UI.Button(row, picked.Count == 1 ? "None" : "Clear all", () => { StageRules.Pick(s, null); again(); }, BtnStyle.Dark, picked.Count == 1 ? 28 : 24), 130, 100);
        }

        /// <summary>Leaves a finished battle for the Story screen with a stage's card open. After a fight from the war room the
        /// next battle still goes back there.</summary>
        public static void ShowCard(StageData s)
        {
            var map = Return3D; var from = Return3DFor;
            // from the 3D map the next stage's card opens on the map again (owner, 27 Dec)
            if (map == ScreenId.CampaignMap3D && s != null && Game.DB.stages.IndexOf(s) == NextIndex())
            {
                CampaignMapScreen.OpenNextOnArrival();
                GameRoot.I.Navigate(ScreenId.Campaign);
                return;
            }
            Return3D = Return3DFor = ScreenId.Campaign;   // the Story list: the map would build behind a loading card and close this one
            if (s != null) { chapter = s.chapter; chapterFor = Current(Game.DB.stages); }
            GameRoot.I.Navigate(ScreenId.Campaign, "list");
            Return3D = map; Return3DFor = from;
            Prepare(s);
        }

        static string IntroLabel(StageData s)
        {
            return "Story scene: " + (playIntro ? "On" : "Off");
        }

        /// <summary>A story stage (no waves; the new campaign, 25 Dec): its card offers only the scene.</summary>
        static void PrepareStory(StageData s)
        {
            var m = GameRoot.I.Modal(1000);
            GameRoot.ModalTitle(m, s.id + " · " + s.displayName);
            GameRoot.ModalText(m, "A story stage: no battle." + (Game.Save.cleared.Contains(s.id) ? "" : " First viewing awards " + Game.DB.battle.firstClearGems + " Aether Gems."), 24, UI.Mute);
            JoinLine(m, s);
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Play", () => { GameRoot.I.CloseModal(); PlayStory(s); }, BtnStyle.Gold, 30), 260, 70);
            UI.Size(UI.Button(br, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 64);
        }

        /// <summary>Plays a story stage's scene (and its closing scene, the first time), clears it and goes back to the campaign.
        /// The first clear pays the usual first-clear gems; like every campaign stage it counts as three stars.</summary>
        public static void PlayStory(StageData s)
        {
            GameRoot.I.CloseAllModals();
            if (!Game.Save.seenIntros.Contains(s.id)) Game.Save.seenIntros.Add(s.id);
            System.Action done = () =>
            {
                bool first = !Game.Save.cleared.Contains(s.id);
                if (first) { Game.Save.cleared.Add(s.id); Game.Save.gems += Game.DB.battle.firstClearGems; }
                // Garrick's blades (3-12, owner 26 Dec): Fang Crystals for one forge pull
                if (first && s.id == "3-12") { Game.Save.fangCrystals += Mathf.Max(1, Game.DB.gacha.weaponCost); GameRoot.I.Toast("Garrick's gift: Fang Crystals +" + Mathf.Max(1, Game.DB.gacha.weaponCost)); }
                // the end of Act 1 (11-30, owner 26 Dec): Ari joins (Lin until 27 Dec), and his reward screen follows the story's title card
                bool gift = first && Act1Gift.Grant();
                // Bound from Beyond (26 Dec): a chapter's last stage pays Beyond Threads the first time
                int threads = first ? BeyondShop.OnStageCleared(s) : 0;
                if (threads > 0) GameRoot.I.Toast("Beyond Threads +" + threads);
                var joined = first ? MissionHeroes.Grant(s) : new List<MissionHeroes.Joined>();
                Game.SetStars(s.id, 3);
                Game.Commit();
                System.Action back = () => GameRoot.I.Navigate(Return3DFor == ScreenId.Campaign && Return3D != ScreenId.Campaign ? Return3D : ScreenId.Campaign);
                if (gift) { var toCampaign = back; back = () => GachaSequence.Gift(Game.DB.Character(Act1Gift.HeroId), Act1Gift.Text, toCampaign); }
                if (joined.Count > 0) { var after = back; back = () => MissionHeroes.Show(s, joined, after); }
                if (first && s.outroScene != null) GameRoot.I.Story.Play(s.outroScene, back, -1, null, "Stage " + s.id);
                else back();
            };
            Game.Commit();
            if (s.introScene != null) GameRoot.I.Story.Play(s.introScene, done, -1, null, "Stage " + s.id);
            else done();
        }

        /// <summary>Plays the stage's intro cutscene (if asked), then starts the battle.</summary>
        public static void StartStage(StageData s, bool withIntro)
        {
            if (s.waves.Count == 0) { PlayStory(s); return; }
            bool solo = StageRules.IsSolo(s);   // a duel needs no team
            if (!solo && Game.Team().Count == 0) { GameRoot.I.Toast("Add heroes to your team first"); return; }
            string problem = StageRules.TeamProblem(s);
            if (problem != null) { GameRoot.I.Toast(problem); GameRoot.I.CloseAllModals(); Prepare(s); return; }   // a split team: swap who fought its pair first
            GameRoot.I.CloseAllModals();
            if (withIntro && s.introScene != null)
            {
                if (!Game.Save.seenIntros.Contains(s.id)) { Game.Save.seenIntros.Add(s.id); Game.Commit(); }
                GameRoot.I.Story.Play(s.introScene, () => GameRoot.I.Navigate(ScreenId.Battle, s), -1, null, "Stage " + s.id);
            }
            else GameRoot.I.Navigate(ScreenId.Battle, s);
        }
    }
}
