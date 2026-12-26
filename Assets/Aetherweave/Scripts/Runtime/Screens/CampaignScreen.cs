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
            var evRow = Widgets.Row(content, 96, 18);
            var ev = UI.Button(evRow, "Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Banner, 30);
            UI.Size(ev, 420, 92);
            var evIcon = Game.DB.MenuIcon("nav_events");
            if (evIcon != null) UI.IconLabel(ev, evIcon, 76);
            var evText = ev.GetComponentInChildren<Text>(true);
            if (evText != null) evText.color = UI.Parchment;   // light on the red banner
            Unlocks.Badge(ev, Feature.Events);
            // owner, 21 Dec: the 3D mission select, built beside this one: the war room map. (The patolli board moved to
            // the event's missions as "Event map beta".)
            var betas = Widgets.Row(content, 76, 18);
            UI.Size(UI.Button(betas, "Story menu 3D beta", () => GameRoot.I.Navigate(ScreenId.CampaignMap3D), BtnStyle.Gold, 26), 420, 70);
            // owner, 21 Dec: the Fire Emblem-style tactics prototype (one map)
            UI.Size(UI.Button(betas, "Tactics (Beta)", () => GameRoot.I.Navigate(ScreenId.Tactics), BtnStyle.Gold, 26), 300, 70);
            Widgets.Header(content, "Story", "Team power " + power.ToString("N0") + ". First clears award " + Game.DB.battle.firstClearGems + " Aether Gems and double hero EXP, and can unlock new features.");
            var stages = Game.DB.stages;
            int chapters = 0;
            foreach (var s in stages) if (s != null) chapters = Mathf.Max(chapters, s.chapter + 1);
            for (int ch = 0; ch < chapters; ch++)
            {
                var list = new List<int>();
                for (int i = 0; i < stages.Count; i++) if (stages[i] != null && stages[i].chapter == ch) list.Add(i);
                if (list.Count == 0) continue;
                var ht = UI.Text(content, Game.DB.ChapterName(ch), 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(ht, -1, 50);
                var grid = Widgets.GridCols(content, new Vector2(344, 214), list.Count, 5, 18);
                foreach (int i in list) StageCard(grid, i, power);
            }
        }

        void StageCard(Transform grid, int index, int power)
        {
            var s = Game.DB.stages[index];
            bool open = Game.IsStageOpen(index);
            bool cleared = Game.Save.cleared.Contains(s.id);
            var card = UI.Panel(grid, open ? UI.PanelColor : new Color(0.1f, 0.083f, 0.07f, 0.8f));
            if (s.isBoss) UI.Outline(card, new Color(0.91f, 0.25f, 0.23f, 0.9f), 3);
            UI.VLayout(card, 4, 16);
            var id = UI.Text(card.transform, s.id + (s.isBoss ? "  ·  Boss" : ""), 24, open ? UI.Gold : UI.Mute, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(id, -1, 30);
            var n = UI.Text(card.transform, s.displayName, 30, open ? UI.Ink : UI.Mute, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(n, -1, 38);
            var els = Widgets.Row(card.transform, 30, 6);
            var seen = new HashSet<Element>();
            foreach (var w in s.waves) foreach (var e in w.enemies) if (e != null && seen.Add(e.element)) UI.ElementIcon(els, e.element, 28);
            string status = cleared ? "<color=#35c48d><b>Cleared</b></color>" : open ? "" : "Locked";
            var info = UI.Text(card.transform, (s.waves.Count == 0 ? "<color=#cbb99e>Story</color>" : "<color=" + (power >= s.RecommendedPower ? "#cbb99e" : "#ff9a8a") + ">Power " + s.RecommendedPower.ToString("N0") + "  ·  " + s.waves.Count + " waves</color>") + "\n" + (status == "" ? "<color=#ffc54a>Next</color>" : status), 19, UI.Mute);
            UI.Size(info, -1, 50);
            if (open) TutorialCoach.Mark("stage_" + s.id, UI.Click(card, () =>
            {
                // during the tutorial, new features are shown before the next stage
                if (TutorialCoach.I != null && TutorialCoach.I.Pending()) { GameRoot.I.Toast("Tezca has something new to show you first"); return; }
                Prepare(s);
            }));
        }

        [AutoStaticsCleanup] public static bool playIntro = true;

        /// <summary>Set when a stage is started from a 3D campaign screen (the war room or the patolli board); the game's
        /// "back to the Campaign" then goes back there. Cleared on leaving it yourself or going anywhere but a battle.</summary>
        [AutoStaticsCleanup] public static ScreenId Return3D = ScreenId.Campaign, Return3DFor = ScreenId.Campaign;

        /// <summary>From now until you go elsewhere, the game's way back to <paramref name="from"/> leads to <paramref name="map"/>.</summary>
        public static void ReturnTo(ScreenId map, ScreenId from) { Return3D = map; Return3DFor = from; }

        public static void Prepare(StageData s)   // also the war room's stage card
        {
            if (s.waves.Count == 0) { PrepareStory(s); return; }
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, s.id + " · " + s.displayName);
            GameRoot.ModalText(m, s.waves.Count + " waves · enemy level " + s.level, 24, UI.Mute);
            var enemies = Widgets.Row(m, 150, 14);
            var seen = new HashSet<EnemyData>();
            foreach (var w in s.waves)
                foreach (var e in w.enemies)
                {
                    if (e == null || !seen.Add(e)) continue;
                    var cell = UI.Node(e.id, enemies);
                    UI.Size(cell, e.isBoss ? 150 : 116, 150);
                    float sz = e.isBoss ? 118 : 92;
                    var fr = UI.Image(cell, e.isBoss ? (Color)new Color32(232, 64, 58, 255) : ElementInfo.Color(e.element), UI.Rounded, "Frame");
                    UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(sz, sz));
                    var pb = Widgets.PortraitBox(fr.transform, e.portrait, e.tint);
                    UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                    var ei = UI.ElementIcon(fr.transform, e.element, 26);
                    UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(26, 26));
                    var nt = UI.Text(cell, (e.isBoss ? "<color=#ff8a7a>BOSS</color> " : "") + e.displayName, 16, UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                    UI.Place(nt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(e.isBoss ? 150 : 116, 40));
                    var en = e;
                    HeroInfoPopups.TapArea(fr, () => HeroInfoPopups.ShowEnemy(en)); // tap: its weakness, trait and special
                }
            // your team's power against the stage's recommended power: green when ready, amber when close, red when under
            var solo = StageRules.SoloHero(s);   // Chapter XI's duels: one hero alone, the team isn't used
            int tp = solo != null ? StageRules.SoloPower(s) : Game.TeamPower(), rp = s.RecommendedPower;
            float ratio = rp > 0 ? tp / (float)rp : 1f;
            string col = ratio >= 1f ? "#7fe08a" : ratio >= 0.8f ? "#ffc54a" : "#ff8a7a";
            var tt = UI.Text(m, (solo != null ? solo.ShortName : "Your team") + "  ·  power <color=" + col + ">" + tp.ToString("N0") + "</color>   <size=22><color=#cbb99e>/  recommended " + rp.ToString("N0") + "</color></size>", 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(tt, -1, 38);
            string advice = ratio >= 1f ? "Your team is ready for this fight."
                          : ratio >= 0.8f ? "A close fight: it can be won, but levels, ascension or a better weapon would make it safer."
                          : "Your team is under-powered here. Train or ascend your heroes, equip weapons, or swap in stronger heroes first.";
            var adv = UI.Text(m, advice, 21, ratio >= 1f ? UI.Mute : (Color)new Color32(255, 200, 150, 255), TextAnchor.MiddleLeft);
            UI.Size(adv, -1, 30);
            var team = Game.Team();
            string problem = StageRules.TeamProblem(s);   // a split team: who fought its pair can't fight here
            if (solo != null)
            {
                var du = UI.Text(m, "A duel: " + solo.ShortName + " fights alone." + (StageRules.SoloLoaned(s) ? " He fights on loan at level " + StageRules.LoanLevel(s) + "." : " Your team stays as it is."), 24, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(du, -1, 40);
            }
            else
            {
                Widgets.MiniTeam(m, () => { GameRoot.I.CloseModal(); Prepare(s); }, c => StageRules.Allowed(s, c), "Fought " + s.excludeTeamOf);
                if (problem != null) { var pt = UI.Text(m, problem, 21, new Color32(255, 154, 138, 255), TextAnchor.MiddleLeft); UI.Size(pt, -1, 30); }
            }
            bool seenIntro = Game.Save.seenIntros.Contains(s.id);
            if (s.introScene != null)
            {
                playIntro = !seenIntro;
                var toggle = UI.Button(m, IntroLabel(s), null, BtnStyle.Dark, 22);
                UI.Size(toggle, -1, 54);
                toggle.onClick.AddListener(() => { playIntro = !playIntro; toggle.GetComponentsInChildren<Text>(true)[0].text = IntroLabel(s); });
            }
            var br = GameRoot.ButtonRow(m);
            var go = UI.Button(br, "Battle", () => { GameRoot.I.CloseModal(); StartStage(s, s.introScene != null && playIntro); }, BtnStyle.Gold, 30);
            UI.Size(go, 260, 70);
            go.interactable = solo != null || (team.Count > 0 && problem == null);
            TutorialCoach.Mark("stage_battle", go);
            if (solo == null) UI.Size(UI.Button(br, "Edit team", () => GameRoot.I.Navigate(ScreenId.Team), BtnStyle.Dark), 220, 64);
            UI.Size(UI.Button(br, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 64);
        }

        static string IntroLabel(StageData s)
        {
            return "Story intro: " + (playIntro ? "On" : "Off") + "   (" + s.introScene.title + ")";
        }

        /// <summary>A story stage (no waves; the new campaign, 25 Dec): its card offers only the scene.</summary>
        static void PrepareStory(StageData s)
        {
            var m = GameRoot.I.Modal(1000);
            GameRoot.ModalTitle(m, s.id + " · " + s.displayName);
            GameRoot.ModalText(m, "A story stage: no battle." + (Game.Save.cleared.Contains(s.id) ? "" : " First viewing awards " + Game.DB.battle.firstClearGems + " Aether Gems."), 24, UI.Mute);
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Play", () => { GameRoot.I.CloseModal(); PlayStory(s); }, BtnStyle.Gold, 30), 260, 70);
            UI.Size(UI.Button(br, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 64);
        }

        /// <summary>Plays a story stage's scene (and its closing scene, the first time), clears it and goes back to the campaign.
        /// The first clear pays the usual first-clear gems; a story stage always rates three stars (no fight to grade).</summary>
        public static void PlayStory(StageData s)
        {
            GameRoot.I.CloseAllModals();
            if (!Game.Save.seenIntros.Contains(s.id)) Game.Save.seenIntros.Add(s.id);
            System.Action done = () =>
            {
                bool first = !Game.Save.cleared.Contains(s.id);
                if (first) { Game.Save.cleared.Add(s.id); Game.Save.gems += Game.DB.battle.firstClearGems; }
                // Garrick's blades (3-17, owner 26 Dec): Fang Crystals for one forge pull
                if (first && s.id == "3-17") { Game.Save.fangCrystals += Mathf.Max(1, Game.DB.gacha.weaponCost); GameRoot.I.Toast("Garrick's gift: Fang Crystals +" + Mathf.Max(1, Game.DB.gacha.weaponCost)); }
                // the end of Act 1 (11-30, owner 26 Dec): Lin Yunshan joins, and his reward screen follows the story's title card
                bool gift = first && Act1Gift.Grant();
                // Bound from Beyond (26 Dec): a chapter's last stage pays Beyond Threads the first time
                int threads = first ? BeyondShop.OnStageCleared(s) : 0;
                if (threads > 0) GameRoot.I.Toast("Beyond Threads +" + threads);
                Game.SetStars(s.id, 3);
                Game.Commit();
                System.Action back = () => GameRoot.I.Navigate(Return3DFor == ScreenId.Campaign && Return3D != ScreenId.Campaign ? Return3D : ScreenId.Campaign);
                if (gift) { var toCampaign = back; back = () => GachaSequence.Gift(Game.DB.Character(Act1Gift.HeroId), Act1Gift.Text, toCampaign); }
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
