using System;
using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// What the Home companion suggests: the most useful thing to do right now, picked from the save.
    /// Each tip has a line and, where it makes sense, a place to go when the bubble is tapped.
    /// </summary>
    public static class CompanionTips
    {
        public class Tip
        {
            public string key, text;
            public Action go;
        }

        static SaveData S { get { return Game.Save; } }

        /// <summary>Every tip that applies now, most useful first.</summary>
        public static List<Tip> All()
        {
            var list = new List<Tip>();
            if (S == null || Game.DB == null) return list;
            Action<string, string, Action> add = (k, t, g) => list.Add(new Tip { key = k, text = t, go = g });

            int path = WeaversPath.Claimable();
            if (path > 0) add("path", "The Weaver's Path has " + Plural(path, "reward") + " waiting for you. Open the Codex on the right.", () => CodexUI.Show(CodexUI.Tab.Path));   // owner approved, 23 Dec (the Path is a Codex tab now)
            int mail = MailSys.Waiting;
            if (mail > 0) add("mail", "There's " + Plural(mail, "letter") + " in your mailbox. Gifts, maybe?", MailUI.Show);

            var next = NextStage();
            if (next != null && S.cleared.Count < 30)
                add("stage", "Stage " + next.id + ", " + next.displayName + ", is next on the campaign. Shall we?", () => GameRoot.I.Navigate(ScreenId.Campaign));

            foreach (var bs in Game.DB.bonusStories)
                if (bs != null && bs.hero != null && Game.BonusOpen(bs.hero) && !Game.BonusRead(bs.hero))
                {
                    var hero = bs.hero;
                    add("bonus", hero.ShortName + " has a free bonus story waiting. It's on his page, under Bonds.", () => { HeroDetailScreen.StartTab = 3; GameRoot.I.Navigate(ScreenId.HeroDetail, hero); });
                    break;
                }

            if (Unlocks.Has(Feature.Depths) && DungeonSys.CanStart)
                add("depths", "Today's descent into the Serpent Roots is still waiting. There's a relic at the bottom.", () => GameRoot.I.Navigate(ScreenId.Dungeon));

            if (Unlocks.Has(Feature.Events) && Game.DB.ActiveEvent != null && Account.Stamina >= Account.MaxStamina + (Account.StaminaTop - Account.MaxStamina) * 3 / 4)
                add("stamina", "Your stamina is nearly overflowing. Spend it on " + Game.DB.ActiveEvent.displayName + " before it goes to waste.", () => GameRoot.I.Navigate(ScreenId.Event, Game.DB.ActiveEvent));

            foreach (var b in Game.DB.gacha.OpenBanners())
                if (b != null && Unlocks.Has(Feature.Summon) && Trials.Has(b) && !Trials.Done(b))
                {
                    add("trial", "Try the trial battle on " + b.name + ". It's free, and the first win pays " + Trials.FirstWinGems + " gems.", () => GameRoot.I.Navigate(ScreenId.Summon));
                    break;
                }

            if (Unlocks.Has(Feature.Interact) && Game.HeartsLeftToday() > 0)
                add("hearts", "You still have " + Plural(Game.HeartsLeftToday(), "heart") + " to give today. Everyone loves a visit.", () => GameRoot.I.Navigate(ScreenId.Interact));

            if (string.IsNullOrEmpty(S.birthday) && Unlocks.Has(Feature.Login))
                add("birthday", "When's your birthday, Weaver? Tell us on your Account page. We'd all like to write to you.", () => GameRoot.I.Navigate(ScreenId.Account));

            if (Unlocks.Has(Feature.Summon) && S.tickets > 0)
                add("tickets", "You're holding " + Plural(S.tickets, "Summon Ticket") + ". Who knows who's waiting on the banner?", () => GameRoot.I.Navigate(ScreenId.Summon));

            if (Unlocks.Has(Feature.Ascend))
                foreach (var c in Game.Team())
                {
                    int cost; string why;
                    if (c != null && Ascension.CanAscend(c, out cost, out why))
                    {
                        var hero = c;
                        add("ascend", hero.ShortName + " can ascend now. Stronger in a single step!", () => GameRoot.I.Navigate(ScreenId.HeroDetail, hero));
                        break;
                    }
                }
            return list;
        }

        /// <summary>The most useful tip, or null.</summary>
        public static Tip Best()
        {
            var all = All();
            return all.Count > 0 ? all[0] : null;
        }

        /// <summary>The first campaign stage not yet cleared.</summary>
        public static StageData NextStage()
        {
            foreach (var st in Game.DB.stages) if (st != null && st.InCampaign && !S.cleared.Contains(st.id)) return st;
            return null;
        }

        static string Plural(int n, string word) { return n + " " + word + (n == 1 ? "" : "s"); }

        // ---------- the "previously on" recap ----------

        /// <summary>Days away before Home shows the recap.</summary>
        public const int RecapAfterDays = 3;

        /// <summary>True when the player has been away long enough and has some story to recap. Call before <see cref="MarkSeen"/>.</summary>
        public static bool RecapDue()
        {
            if (S == null || S.cleared.Count == 0 || string.IsNullOrEmpty(S.lastSeen)) return false;
            DateTime last, today;
            if (!DateTime.TryParse(S.lastSeen, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out last) || !DateTime.TryParse(Game.Today, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out today)) return false;
            return (today.Date - last.Date).TotalDays >= RecapAfterDays;
        }

        public static void MarkSeen()
        {
            if (S == null || S.lastSeen == Game.Today) return;
            S.lastSeen = Game.Today;
            Game.Commit();
        }

        /// <summary>The story so far: before the chapter of the next stage, or the ending once all are cleared.</summary>
        public static string RecapText()
        {
            var r = Game.DB.chapterRecaps;
            if (r == null || r.Count == 0) return "";
            var next = NextStage();
            int i = next != null ? next.chapter : r.Count - 1;
            return r[UnityEngine.Mathf.Clamp(i, 0, r.Count - 1)];
        }

        public static string RecapTitle()
        {
            var next = NextStage();
            return next != null ? Game.DB.ChapterName(next.chapter) : "The story continues soon";
        }
    }
}
