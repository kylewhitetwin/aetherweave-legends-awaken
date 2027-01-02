using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What a real battle is for and what happens when it ends: the campaign stage, event mission, tower floor, Depths
    /// floor or banner trial; its label and music; Leave and Retry; and the end (rewards, stars, first clears, the closing
    /// scene, the results screen and its buttons). Shared by the 2D battle (BattleScreen) and the 3D battle
    /// (Battle3DScreen), so both pay out the same way. Moved out of BattleScreen on 21 Dec when real fights went 3D.
    /// </summary>
    public class BattleOutcome
    {
        readonly StageData stage;
        readonly EventData ev;
        readonly EventMission mission;
        readonly TowerData tower;
        readonly int floor;
        readonly DungeonData dungeon;
        readonly BannerData trial;
        public BattleEngine eng;
        public RectTransform root;   // where the results screen goes
        /// <summary>Puts the fighters and the battle's buttons away, leaving the place itself behind the results (the battle screen sets it).</summary>
        public System.Func<bool> clearStage;
        BattleConfig Cfg { get { return Game.DB.battle; } }

        public BattleOutcome(BattleRequest r) { stage = r.stage; ev = r.ev; mission = r.mission; tower = r.tower; floor = r.floor; dungeon = r.dungeon; trial = r.trial; }

        public StageData Stage { get { return stage; } }
        public bool IsTrial { get { return trial != null; } }
        public bool IsEvent { get { return ev != null && mission != null; } }
        public bool IsTower { get { return tower != null; } }
        public bool IsDungeon { get { return dungeon != null; } }
        public string StageLabel { get { return IsTrial ? "Trial battle · " + trial.name : IsDungeon ? dungeon.displayName + " · Floor " + (floor + 1) + " / " + dungeon.floors.Count : IsTower ? tower.displayName + " · Floor " + (floor + 1) : IsEvent ? ev.displayName + " · " + mission.displayName : stage.Mission.id + " · " + stage.displayName; } }
        /// <summary>The label on the battle's small tablet: an event fight goes by its own name, without the event's.</summary>
        public string ShortLabel { get { return IsEvent ? mission.displayName : StageLabel; } }
        public AudioClip MusicClip { get { return IsTrial ? Game.DB.BossMusic : IsDungeon ? dungeon.music : IsTower ? tower.music : IsEvent ? ev.music : Game.DB.StageMusic(stage); } }

        /// <summary>The fighters: a trial's guests, the Depths' run, or your team.</summary>
        public List<HeroEntry> Team()
        {
            if (IsTrial) return Trials.Entries(trial);
            if (IsDungeon) return DungeonSys.Entries();
            if (!IsTower && stage != null) return Game.StageEntries(stage);   // campaign: guests, duels, split teams; an event fight may lend a hero
            return Game.TeamEntries(stage);
        }
        public Formation Formation { get { return IsTrial ? Formation.ShieldWall : Game.Formation; } }

        /// <summary>The tutorial's coached first fight (its lessons point at the 2D battle's buttons).</summary>
        public bool NeedsCoach { get { return !IsEvent && !IsTower && !IsDungeon && !IsTrial && stage != null && stage.id == "1-1" && Tutorial.Active && !Tutorial.Done("battle"); } }

        /// <summary>The opening market battle of the tutorial: no retreating from it.</summary>
        public bool StoryOpeningBattle { get { return !IsEvent && !IsTower && !IsDungeon && !IsTrial && stage != null && stage.id == "1-1" && Tutorial.Active && !Game.Save.cleared.Contains("1-1"); } }

        public void Leave()
        {
            if (IsTrial) GameRoot.I.Navigate(ScreenId.Summon);
            else if (IsDungeon) GameRoot.I.Navigate(ScreenId.Dungeon);
            else if (IsTower) GameRoot.I.Navigate(ScreenId.Tower, tower);
            else if (IsEvent) { EventScreen.StartTab = 0; GameRoot.I.Navigate(ScreenId.Event, ev); }
            else GameRoot.I.Navigate(ScreenId.Campaign);
        }

        public void Retry()
        {
            if (IsTrial) { Trials.Start(trial); return; }
            if (IsDungeon) { DungeonSys.Fight(); return; }
            if (IsTower) { TowerSys.Start(tower, floor); return; }
            if (IsEvent) { EventSys.Start(ev, mission); return; }
            GameRoot.I.Navigate(ScreenId.Battle, stage.Mission);   // a mission of two fights starts again from its first
        }

        /// <summary>The retreat question (the Depths end the run; event stamina isn't returned).</summary>
        public void AskRetreat()
        {
            if (IsDungeon) GameRoot.I.Confirm("Retreat?", "This ends today's run. You keep the relic for the floors already cleared.", "End run", () => { DungeonSys.Lose(eng.heroes); Leave(); }, "Keep fighting");
            else GameRoot.I.Confirm("Retreat?", "You will leave this battle without rewards" + (IsEvent && !IsTower ? " and the stamina is not returned." : "."), "Retreat", Leave, "Keep fighting");
        }

        /// <summary>After the Victory/Defeat banner: rewards, the closing scene and the results screen.</summary>
        public IEnumerator Finish(bool won)
        {
            if (IsTrial) { EndTrial(won); yield break; }
            if (IsDungeon) { EndDungeon(won); yield break; }
            if (won && IsTower) { EndTower(); yield break; }
            if (!won && IsTower) { TowerDefeat(); yield break; }
            if (won && IsEvent) { yield return EndEvent(); yield break; }
            if (!won && IsEvent) { EventDefeat(); yield break; }
            if (won && stage.secondFight != null) { yield return GoOn(); yield break; }
            if (won)
            {
                var cfg = Cfg;
                var main = stage.Mission;   // a second fight clears, and pays for, the mission it ends
                Game.Save.battlesWon++;
                bool first = !Game.Save.cleared.Contains(main.id);
                int accXp = first ? 20 + stage.level * 2 : 0;   // first wins only: each account level fills the stamina bar, so repeats would farm stamina (Kyle, 31 Dec)
                int levelsUp = Account.AddXp(accXp);
                if (first) Game.Save.cleared.Add(main.id);
                int threads = first ? BeyondShop.OnStageCleared(main) : 0;   // Bound from Beyond: a chapter's last stage pays once
                StageRules.RecordWin(main, StageRules.Fought(eng.heroes));   // a split team's pair remembers who fought
                int gems = first ? cfg.firstClearGems : Game.RepeatGems();
                int fangs = first ? cfg.firstClearFangs : Game.RepeatFangs();   // a part of the gems became Fang Crystals (Kyle, 30 Dec)
                // the campaign doesn't grade its fights (Kyle, 27 Dec): every win counts as three stars, so the first one always pays
                // the three-star gems too. A win from before the change that had fewer pays the rest the next time. Stars are kept
                // for events (ResultsUI still draws them when it is given some).
                bool quiet = eng.Yielded;   // the story took over (11-27): nothing to cheer
                int starGems = Game.SetStars(main.id, 3) < 3 ? cfg.threeStarGems : 0;
                gems += starGems;
                int gold = first || cfg.repeatBeans ? cfg.goldBase + stage.level * cfg.goldPerLevel : 0;   // repeats pay none: the daily missions do (Kyle, 31 Dec)
                int xp = first || Game.RepeatXp() ? cfg.xpRewardBase + stage.level * cfg.xpRewardPerLevel : 0;   // ten repeats a day (Kyle, 31 Dec)
                if (first) xp = Mathf.RoundToInt(xp * Mathf.Max(1f, cfg.firstClearXpMultiplier));
                Game.Save.gems += gems; Game.Save.gold += gold; Game.Save.fangCrystals += fangs;
                var levelled = new List<string>();
                var bonds = new List<string>();
                HeroesEarn(eng.heroes, xp, cfg.bondPerBattle, levelled, bonds);
                var joined = first ? MissionHeroes.Grant(main) : new List<MissionHeroes.Joined>();
                if (first) Act1Gift.Grant();   // Ari's oar comes with him (11-11)
                Game.Commit();
                if (!quiet) AudioManager.I.Sfx("coin");
                // a stage's closing scene plays on the first clear only (replays skip it)
                if (stage.outroScene != null && first)
                {
                    bool done = false;
                    GameRoot.I.Story.Play(stage.outroScene, () => done = true, -1, null, "Stage " + main.id);
                    while (!done && GameRoot.I.Story.IsOpen) yield return null;
                }
                // who joined, one at a time, after the story and before the results
                if (joined.Exists(j => j.dupLabel == null))
                {
                    bool shown = false;
                    MissionHeroes.Show(main, joined, () => shown = true);
                    while (!shown) yield return null;
                }
                // the results layer: banner, party EXP, rewards, then Home / Retry / Next
                var rewards = new List<ResultsUI.Reward>();
                foreach (var j in joined) rewards.Add(ResultsUI.Reward.Of(j));
                if (gems > 0)
                {
                    rewards.Add(new ResultsUI.Reward(UI.GemIcon, new Color32(122, 216, 255, 255), "×" + gems, "Aether Gems"));
                }
                if (fangs > 0) rewards.Add(new ResultsUI.Reward(Game.DB.fangIcon != null ? Game.DB.fangIcon : UI.Diamond, Color.white, "×" + fangs, "Fang Crystals"));
                if (gold > 0) rewards.Add(new ResultsUI.Reward(UI.GoldIcon, UI.Gold, "×" + gold.ToString("N0"), "Beans"));
                if (threads > 0) rewards.Add(new ResultsUI.Reward(UI.Diamond, new Color32(196, 160, 255, 255), "×" + threads, "Beyond Threads"));
                if (!quiet)
                {
                    if (xp > 0) rewards.Add(new ResultsUI.Reward(UI.StarFilled, UI.Gold, "+" + xp, "Hero EXP each"));
                    rewards.Add(new ResultsUI.Reward(UI.HeartFilled, UI.Pink, "+" + cfg.bondPerBattle, "Bond each"));
                }
                if (accXp > 0) rewards.Add(new ResultsUI.Reward(null, new Color32(111, 211, 198, 255), "+" + accXp, "Account EXP"));
                var notes = new List<string>();
                int gemsLeft = Game.RepeatGemsLeft();
                // owner, 20 Dec: "First clear!" is a tag on the stage plaque, Account EXP a reward; only what's left stays as a (bigger) note
                if (!first && gemsLeft >= 0) notes.Add(gems == 0 ? "Daily repeat gems used up" : gemsLeft + " gem repeats left today");
                int xpLeft = Game.RepeatXpLeft();
                if (!first && xpLeft >= 0) notes.Add(xp == 0 ? "No more EXP from practice today. Come back tomorrow" : xpLeft == 0 ? "That was today's last practice win with EXP" : "Practice wins with EXP left today: " + xpLeft);
                var seedNote = Farm.StageSeeds(stage.isBoss, first);   // the Chinampa Fields' seeds
                if (seedNote != null) notes.Add("<color=#9fe08a>" + seedNote + "</color>");
                if (levelsUp > 0) notes.Add("<color=#35c48d>Account level " + Account.Level + "! Stamina refilled</color>");
                if (first) foreach (var bs in Game.DB.bonusStories)
                    if (bs != null && bs.stage == main.id && bs.hero != null && bs.story != null)
                        notes.Add("<color=#ffc54a>Bonus story unlocked: " + bs.hero.ShortName + " · " + bs.story.title + "</color>");
                // during the tutorial, a clear that unlocks something sends you to see it before the next stage
                var opened = new List<string>();
                if (Tutorial.Active) foreach (var r in Unlocks.Rules) if (r.stage == main.id && !Game.Save.unlockSeen.Contains(r.feature.ToString())) opened.Add(r.name);
                // (what's new is the main button's second line now, not a note)
                int idx = Game.DB.stages.IndexOf(main);
                ResultsUI.Btn nextBtn;
                if (opened.Count > 0) { nextBtn = new ResultsUI.Btn("See what's new", () => GameRoot.I.Navigate(ScreenId.Campaign)); nextBtn.caption = "New: " + string.Join(", ", opened.ToArray()); }
                else if (idx >= 0 && idx + 1 < Game.DB.stages.Count && Game.DB.stages[idx + 1] != null && Game.DB.stages[idx + 1].InCampaign)
                {
                    var next = Game.DB.stages[idx + 1];
                    nextBtn = new ResultsUI.Btn("Next stage", () =>
                    {
                        if (StageRules.Required(next) != null) CampaignScreen.ShowCard(next);   // the story picks a fighter there: say so before the fight
                        else CampaignScreen.StartStage(next, next.introScene != null && !Game.Save.seenIntros.Contains(next.id));
                    });
                }
                else nextBtn = new ResultsUI.Btn("Story", () => GameRoot.I.Navigate(ScreenId.Campaign));
                if (quiet)
                {
                    // the muted page, without the fighter's card or "First clear!"
                    ResultsUI.Show(root, false, "The story goes on", main.id + "  ·  " + stage.displayName, null, rewards, notes,
                        new ResultsUI.Btn("Home", () => GameRoot.I.Navigate(ScreenId.Home)), new ResultsUI.Btn("Again", Retry), nextBtn);
                    yield break;
                }
                ShowResults(true, main.id + "  ·  " + stage.displayName, Party(levelled, bonds), rewards, notes,
                    new ResultsUI.Btn("Home", () => GameRoot.I.Navigate(ScreenId.Home)), new ResultsUI.Btn("Again", Retry), nextBtn, null, -1, null, first ? "First clear!" : null);
            }
            else
            {
                var lentHero = StageRules.SoloHero(stage);
                var notes = lentHero != null && lentHero.lendOnly
                    ? new List<string> { lentHero.ShortName + " is lent for this fight, so training won't change it. Time his Skill and Ultimate, and try again." }
                    : new List<string> { "Train your heroes, equip gear, or summon new allies, then try again. Elemental advantage deals " + Mathf.RoundToInt(Cfg.advantageMultiplier * 100) + "% damage." };
                ShowResults(false, stage.Mission.id + "  ·  " + stage.displayName, Party(null, null), null, notes,
                    new ResultsUI.Btn("Story", () => GameRoot.I.Navigate(ScreenId.Campaign)), new ResultsUI.Btn("Team", () => GameRoot.I.Navigate(ScreenId.Team)),
                    new ResultsUI.Btn("Try again", () => GameRoot.I.Navigate(ScreenId.Battle, stage)));
            }
        }

        /// <summary>The first of a mission's two fights is won: its closing scene (until the mission has been cleared), then the
        /// second fight. Nothing is paid or saved yet; losing the second fight tries that one again.</summary>
        IEnumerator GoOn()
        {
            if (stage.outroScene != null && !Game.Save.cleared.Contains(stage.Mission.id))
            {
                bool done = false;
                GameRoot.I.Story.Play(stage.outroScene, () => done = true, -1, null, "Stage " + stage.Mission.id);
                while (!done && GameRoot.I.Story.IsOpen) yield return null;
            }
            GameRoot.I.Navigate(ScreenId.Battle, stage.secondFight);
        }

        /// <summary>EXP and bond for everyone who fought. A lent hero's go to the player's own copy (Kyle, 27 Dec), so a weak one
        /// catches up; one the player doesn't own earns nothing and doesn't join.</summary>
        public static void HeroesEarn(List<BattleUnit> heroes, int xp, int bond, List<string> levelled, List<string> bonds)
        {
            foreach (var hu in heroes)
            {
                var h = Game.Owned(hu.hero.id);
                if (h == null) continue;
                int before = h.level; h.fights++;
                Game.AddXp(h, xp);
                if (h.level > before) levelled.Add(hu.hero.ShortName);
                if (Game.AddBond(hu.hero.id, bond)) bonds.Add(hu.hero.ShortName);
            }
        }

        /// <summary>Hero EXP, bond and beans, shared by event and tower wins. With pays false (a tower floor cleared before) only bond.</summary>
        void HeroRewards(out int gold, out int xp, List<string> levelled, List<string> bonds, bool pays = true)
        {
            var cfg = Cfg;
            gold = pays ? cfg.goldBase + stage.level * cfg.goldPerLevel : 0;
            xp = pays ? cfg.xpRewardBase + stage.level * cfg.xpRewardPerLevel : 0;
            Game.Save.gold += gold;
            HeroesEarn(eng.heroes, xp, cfg.bondPerBattle, levelled, bonds);
        }

        IEnumerator EndEvent()
        {
            Game.Save.battlesWon++;
            var lines = EventSys.Win(ev, mission, eng);
            int gold, xp;
            var levelled = new List<string>();
            var bonds = new List<string>();
            HeroRewards(out gold, out xp, levelled, bonds);
            Game.Commit();
            AudioManager.I.Sfx("coin");
            if (stage.outroScene != null && !Game.Save.seenIntros.Contains("evout:" + ev.id + ":" + mission.id))
            {
                Game.Save.seenIntros.Add("evout:" + ev.id + ":" + mission.id); Game.Commit();
                bool done = false;
                GameRoot.I.Story.Play(stage.outroScene, () => done = true, -1, null, ev.displayName);
                while (!done && GameRoot.I.Story.IsOpen) yield return null;
            }
            var rewards = new List<ResultsUI.Reward>();
            rewards.Add(new ResultsUI.Reward(UI.GoldIcon, UI.Gold, "×" + gold.ToString("N0"), "Beans"));
            rewards.Add(new ResultsUI.Reward(UI.StarFilled, UI.Gold, "+" + xp, "Hero EXP each"));
            var notes = new List<string>(lines);   // the event's own rewards, in its own words
            notes.Add("Stamina " + Account.Stamina + " / " + Account.MaxStamina);
            var next = EventSys.Next(ev, mission);
            ResultsUI.Btn nextBtn = next != null
                ? new ResultsUI.Btn(next.kind == EventMissionKind.Story ? "Next: story" : "Next  (" + EventSys.Cost(next) + ")", () => EventSys.Start(ev, next))
                : new ResultsUI.Btn("Event", Leave);
            ShowResults(true, StageLabel, Party(levelled, bonds), rewards, notes,
                new ResultsUI.Btn("Event", Leave), new ResultsUI.Btn("Again  (" + EventSys.Cost(mission) + ")", Retry), nextBtn,
                mission.kind == EventMissionKind.Trial ? "Trial cleared" : "Victory",
                EventGoals.Has(mission) ? 0 : -1, EventGoals.Has(mission) ? GoalLabels() : null, null, EventGoals.Has(mission) ? EventGoals.Check(mission, eng) : null);
        }

        string[] GoalLabels()
        {
            var l = new string[EventGoals.Count];
            for (int i = 0; i < l.Length; i++) l[i] = EventGoals.Label(mission, i);
            return l;
        }

        void EndTrial(bool won)
        {
            int gems = Trials.Finish(trial, won);
            if (won) AudioManager.I.Sfx("coin");
            var names = new List<string>();
            foreach (var c in Trials.Team(trial)) if (Trials.IsGuest(trial, c)) names.Add(c.ShortName);
            var notes = new List<string> { "You fought with " + string.Join(", ", names.ToArray()) + " at level " + Trials.Level + "." };
            var rewards = new List<ResultsUI.Reward>();
            if (gems > 0) { rewards.Add(new ResultsUI.Reward(UI.GemIcon, new Color32(122, 216, 255, 255), "×" + gems, "Aether Gems")); notes.Add("<color=#ffc54a>First trial win!</color>"); }
            else if (won) notes.Add("The first-win gems for this trial were already claimed.");
            else notes.Add("Trials give no other rewards and cost nothing, so try again any time.");
            var guests = Party(null, null);
            foreach (var g in guests) g.fill = -1f;   // a trial gives no EXP
            if (won) ShowResults(true, trial.name, guests, rewards, notes,
                default(ResultsUI.Btn), new ResultsUI.Btn("Again", Retry), new ResultsUI.Btn("Summon", Leave), "Trial won");
            else ShowResults(false, trial.name, guests, rewards, notes,
                new ResultsUI.Btn("Summon", Leave), default(ResultsUI.Btn), new ResultsUI.Btn("Try again", Retry), "Defeat");
        }

        void EndTower()
        {
            Game.Save.battlesWon++;
            bool pays = TowerSys.Pays(tower, floor);
            var lines = TowerSys.Win(tower, floor);
            int gold, xp;
            var levelled = new List<string>();
            var bonds = new List<string>();
            HeroRewards(out gold, out xp, levelled, bonds, pays);
            Game.Commit();
            AudioManager.I.Sfx("coin");
            var rewards = new List<ResultsUI.Reward>();
            if (gold > 0) rewards.Add(new ResultsUI.Reward(UI.GoldIcon, UI.Gold, "×" + gold.ToString("N0"), "Beans"));
            if (xp > 0) rewards.Add(new ResultsUI.Reward(UI.StarFilled, UI.Gold, "+" + xp, "Hero EXP each"));
            var notes = new List<string>(lines);   // the tower's own floor rewards
            int next = floor + 1;
            // Next floor when it can be fought; otherwise back to the tower (with Team, if the team is the problem)
            ResultsUI.Btn left = default(ResultsUI.Btn), main = new ResultsUI.Btn("Tower", Leave);
            if (next < tower.floors.Count)
            {
                string why = TowerSys.TeamProblem(tower, next);
                if (why != null) { notes.Add("<color=#ff9a8a>Floor " + (next + 1) + ": " + why + "</color>"); left = new ResultsUI.Btn("Team", () => GameRoot.I.Navigate(ScreenId.Team)); }
                else { left = new ResultsUI.Btn("Tower", Leave); main = new ResultsUI.Btn("Next floor", () => TowerSys.Start(tower, next)); }
            }
            ShowResults(true, tower.displayName + "  ·  Floor " + (floor + 1), Party(levelled, bonds), rewards, notes,
                left, default(ResultsUI.Btn), main, "Floor " + (floor + 1) + " cleared");
        }

        void EndDungeon(bool won)
        {
            if (won) Game.Save.battlesWon++;
            bool goOn = won ? DungeonSys.Win(eng.heroes) : false;
            if (!won) DungeonSys.Lose(eng.heroes);
            if (goOn) { DungeonScreen.ShowBlessings(true); return; }
            DungeonScreen.ShowResult(Party(null, null), FightInfo(DungeonSys.State.cleared > 0));
        }

        void TowerDefeat()
        {
            var notes = new List<string> { "Later floors expect well-trained heroes: high levels, ascension, weapons, relics and levelled moves (Hero > Skills)." };
            ShowResults(false, tower.displayName + "  ·  Floor " + (floor + 1), Party(null, null), null, notes,
                new ResultsUI.Btn("Tower", Leave), new ResultsUI.Btn("Team", () => GameRoot.I.Navigate(ScreenId.Team)), new ResultsUI.Btn("Try again", Retry));
        }

        void EventDefeat()
        {
            var notes = new List<string> { mission.kind == EventMissionKind.Trial
                ? "Trials are meant to be hard. Level your heroes, ascend them with Totems, equip weapons and relics, and bring elemental advantage."
                : "Train your heroes or change your team, then try again." };
            ShowResults(false, StageLabel, Party(null, null), null, notes,
                new ResultsUI.Btn("Event", Leave), new ResultsUI.Btn("Team", () => GameRoot.I.Navigate(ScreenId.Team)),
                new ResultsUI.Btn("Try again  (" + EventSys.Cost(mission) + " stamina)", Retry));
        }

            // ---------- results (shared layout in ResultsUI) ----------

        public List<ResultsUI.Hero> Party(List<string> levelled, List<string> bonds)
        {
            var list = new List<ResultsUI.Hero>();
            var cfg = Cfg;
            foreach (var hu in eng.heroes)
            {
                if (hu == null || hu.hero == null) continue;
                var h = Game.Owned(hu.hero.id);
                string pose = hu.dead ? (list.Count % 2 == 0 ? "hurt" : "downed") : hu.HpRatio < 0.5f ? "hurt" : "guard";   // after a loss
                if (h == null)
                {
                    // lent, and not owned: shown at his battle level, without an EXP bar
                    list.Add(new ResultsUI.Hero { c = hu.hero, costume = hu.costume, level = hu.level, fill = -1f, loan = true, pose = pose });
                    continue;
                }
                // a loan standing in for your own copy: the level is the loan's, the bar your copy's (who earned the EXP)
                bool cap = h.level >= Game.LevelCap;
                list.Add(new ResultsUI.Hero
                {
                    c = hu.hero, costume = h.costume, level = hu.loan ? hu.level : h.level, max = cap && !hu.loan, loan = hu.loan, pose = pose,
                    fill = cap ? 1f : h.xp / (float)Mathf.Max(1, cfg.XpNeed(h.level)),
                    levelUp = levelled != null && levelled.Contains(hu.hero.ShortName),
                    bondUp = bonds != null && bonds.Contains(hu.hero.ShortName)
                });
            }
            return list;
        }

        void ShowResults(bool won, string stageLabel, List<ResultsUI.Hero> party, List<ResultsUI.Reward> rewards, List<string> notes,
            ResultsUI.Btn left, ResultsUI.Btn middle, ResultsUI.Btn main, string headline = null, int stars = -1, string[] starLabels = null, string stageTag = null, bool[] lit = null)
        {
            var fight = FightInfo(won);
            // the Change team card does what the Team button would
            if (!won && middle.label == "Team" && fight.tips.Exists(t => t.action == "Change team")) middle = default(ResultsUI.Btn);
            ResultsUI.Show(root, won, headline, stageLabel, party, rewards, notes, left, middle, main, stars, starLabels, stageTag, lit, fight);
        }

        /// <summary>What the results show about the fight: the best hero of a boss or trial, or what would help after a loss.</summary>
        public ResultsUI.Fight FightInfo(bool won)
        {
            var f = new ResultsUI.Fight { clearStage = clearStage, place = stage != null ? stage.background : null };
            if (eng == null) return f;
            if (won)
            {
                f.big = IsTrial || (stage != null && (stage.isBoss || stage.HasBoss)) || (IsEvent && mission.kind == EventMissionKind.Trial);
                BattleUnit best = null;
                foreach (var h in eng.heroes) if (h != null && h.hero != null && (best == null || h.damageDealt + h.helped > best.damageDealt + best.helped)) best = h;
                if (best != null) { f.best = best.hero; f.bestCostume = best.costume; f.line = WinLines.For(best.hero); }
                return f;
            }
            if (eng.WaveCount > 1) f.reached = "you reached wave " + Mathf.Clamp(eng.wave + 1, 1, eng.WaveCount) + " of " + eng.WaveCount;
            Tips(f.tips);
            return f;
        }

        static Element Counter(Element foe)
        {
            foreach (Element e in System.Enum.GetValues(typeof(Element))) if (ElementInfo.Beats(e, foe)) return e;
            return foe;
        }

        /// <summary>The enemy's trick that hurt most in this fight, and how to beat it (Kyle, 1 Jan 2027). It comes first: it's about what he just saw.</summary>
        void TrickTip(List<ResultsUI.Tip> tips, bool own)
        {
            var tr = eng.WorstTrick(); if (tr == MonsterTrait.None) return;
            var tip = new ResultsUI.Tip { icon = StageHud.TrickPic(tr) };
            switch (tr)
            {
                case MonsterTrait.Lure: tip.title = "Moths eat Ultimates"; tip.text = "They fly at the fullest one. Use it as soon as it's ready."; break;
                case MonsterTrait.Shell: tip.title = "Leave a shut crab"; tip.text = "Hit somebody else until it opens. Poison and burn still get in."; break;
                case MonsterTrait.Quills: tip.title = "Mind the quills"; tip.text = "The Thornback Boar pricks whoever strikes it up close. Use ranged heroes."; break;
                case MonsterTrait.Sunblast:
                    tip.title = "Put out the golem's light"; tip.text = "An Arcane hit stops the burst before it comes.";
                    if (own && !eng.heroes.Exists(h => h != null && h.element == Element.Arcane) && Game.Save.heroes.Exists(h => { var c = Game.DB.Character(h.id); return c != null && c.element == Element.Arcane; }))
                    { tip.action = "Change team"; tip.onClick = () => GameRoot.I.Navigate(ScreenId.Team); }
                    break;
                case MonsterTrait.Scent: tip.title = "Shake off the hounds"; tip.text = "They all go for the hero with the paw mark. Guard with him to lose them."; break;
                default: tip.title = "Watch for the raised sword"; tip.text = "The big swing comes on his next turn. Guard, or stun him first."; break;
            }
            tips.Add(tip);
        }

        /// <summary>Up to three things that would help most, read from the fight that was just lost (Kyle, 29 Dec).</summary>
        void Tips(List<ResultsUI.Tip> tips)
        {
            var solo = stage != null && !IsTrial && !IsTower && !IsDungeon ? StageRules.SoloHero(stage) : null;
            bool own = !IsTrial && !IsDungeon && solo == null;   // a team the player can change before trying again
            TrickTip(tips, own);
            // the enemies' most common element, against what the team brought
            if (own && stage != null && !(IsTower && tower.rule == TowerRule.SingleElement))
            {
                var count = new Dictionary<Element, int>(); int all = 0;
                for (int w = 0; w < stage.waves.Count; w++) if (stage.waves[w] != null) foreach (var e in stage.waves[w].enemies) if (e != null) { int n; count.TryGetValue(e.element, out n); count[e.element] = n + 1; all++; }
                Element top = Element.Ember; int most = 0;
                foreach (var kv in count) if (kv.Value > most) { top = kv.Key; most = kv.Value; }
                var beat = Counter(top);
                int have = eng.heroes.FindAll(h => h != null && h.element == beat).Count;
                bool more = Game.Save.heroes.Exists(h => { var c = Game.DB.Character(h.id); return c != null && c.element == beat && !Game.Save.team.Contains(h.id); });
                if (most * 2 >= all && have < 2 && more && !tips.Exists(t => t.action == "Change team"))
                    tips.Add(new ResultsUI.Tip { element = beat, title = "Bring " + ElementInfo.Name(beat) + " heroes", text = (most == all ? "Every enemy is " : most + " of the " + all + " enemies are ") + ElementInfo.Name(top) + ".", action = "Change team", onClick = () => GameRoot.I.Navigate(ScreenId.Team) });
            }
            var mine = new List<HeroSave>();
            foreach (var h in eng.heroes) if (h != null && h.hero != null && !h.loan) { var o = Game.Owned(h.hero.id); if (o != null) mine.Add(o); }
            if (mine.Count > 0)
            {
                int bare = Unlocks.Has(Feature.Weapons) ? mine.FindAll(h => string.IsNullOrEmpty(h.weapon)).Count : 0;
                if (bare > 0) tips.Add(new ResultsUI.Tip { icon = Game.DB.MenuIcon("shop_armory"), title = "Give them weapons", text = mine.Count == 1 ? "He fought without one." : bare == 1 ? "One hero fought without one." : bare + " heroes fought without one.", action = "Armory", onClick = () => GameRoot.I.Navigate(ScreenId.Armory) });
                HeroSave low = mine[0]; float sum = 0;
                foreach (var h in mine) { sum += h.level; if (h.level < low.level) low = h; }
                int behind = stage != null ? Mathf.RoundToInt(stage.level - sum / mine.Count) : 0;
                var lowest = Game.DB.Character(low.id);
                if (behind >= 1 && low.level < Game.LevelCap && lowest != null && Unlocks.Has(Feature.LevelUp))
                    tips.Add(new ResultsUI.Tip { icon = Game.DB.MenuIcon("heroes"), title = mine.Count == 1 ? "Raise his level" : "Raise your levels", text = (mine.Count == 1 ? "He is " : "Your team is ") + (behind == 1 ? "a level" : behind + " levels") + " under theirs. " + (mine.Count > 1 ? "Start with " + lowest.ShortName + "." : ""), action = "Train", onClick = () => GameRoot.I.Navigate(ScreenId.HeroDetail, lowest) });
                if (tips.Count < 3 && Unlocks.Has(Feature.Ascend))
                    foreach (var h in mine)
                    {
                        var c = Game.DB.Character(h.id); int cost; string why;
                        if (c == null || !Ascension.CanAscend(c, out cost, out why)) continue;
                        tips.Add(new ResultsUI.Tip { icon = Game.DB.MenuIcon("shop_totems"), title = c.ShortName + " can ascend", text = "You already have the Totems for it.", action = "Ascend", onClick = () => GameRoot.I.Navigate(ScreenId.HeroDetail, c) });
                        break;
                    }
                if (own && tips.Count < 3 && !eng.heroes.Exists(h => h != null && h.cls == Role.Healer) && Game.Save.heroes.Exists(h => { var c = Game.DB.Character(h.id); return c != null && c.Class == Role.Healer; }))
                    tips.Add(new ResultsUI.Tip { icon = UI.HeartFilled, title = "Bring a healer", text = "Nobody on the team could heal.", action = tips.Exists(t => t.action == "Change team") ? null : "Change team", onClick = () => GameRoot.I.Navigate(ScreenId.Team) });
            }
            // advice for the next try, when the team itself can't be changed or needs nothing
            if (tips.Count < 2 && eng.WorstTrick() != MonsterTrait.BigSwing) tips.Add(new ResultsUI.Tip { icon = Resources.Load<Sprite>("UI/Relic/stat_def"), title = "Guard before a big hit", text = "A guarding hero takes much less damage until his next turn." });
            if (tips.Count < 2 && eng.WorstTrick() != MonsterTrait.Lure) tips.Add(new ResultsUI.Tip { icon = Resources.Load<Sprite>("UI/Relic/sun_medallion"), title = "Save an Ultimate", text = "Keep one ready for the last wave, where the strongest enemies stand." });
            if (tips.Count > 3) tips.RemoveRange(3, tips.Count - 3);
        }
    }
}
